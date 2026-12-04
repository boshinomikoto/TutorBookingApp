using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TutorBookingApp.Api.Contracts;
using TutorBookingApp.Api.Data;
using TutorBookingApp.Api.Models;
using Xunit;

namespace TutorBookingApp.Tests
{
    internal static class TestJson
    {
        public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };
    }

    internal sealed class TutorBookingApiFactory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection _connection = new("DataSource=:memory:");

        public TutorBookingApiFactory() => _connection.Open();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<TutorBookingDbContext>>();
                services.AddDbContext<TutorBookingDbContext>(options => options.UseSqlite(_connection));
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            _connection.Dispose();
        }
    }

    // UC-01 (Максим): реєстрація учня. FR-01, AC-01.
    public class RegisterStudentTests
    {
        [Fact]
        public async Task ReturnsCreated_WhenFullNameProvided()
        {
            using var factory = new TutorBookingApiFactory();
            using var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync("/api/students",
                new RegisterStudentRequest("Іван Петренко", "0671234567", null));

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var student = await response.Content.ReadFromJsonAsync<StudentDto>();
            Assert.NotNull(student);
            Assert.Equal("Іван Петренко", student!.FullName);
        }

        [Fact]
        public async Task ReturnsBadRequest_WhenFullNameMissing()
        {
            using var factory = new TutorBookingApiFactory();
            using var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync("/api/students",
                new RegisterStudentRequest("   ", null, null));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var error = await response.Content.ReadFromJsonAsync<ApiError>();
            Assert.Equal("full_name_required", error!.Code);
        }
    }

    // UC-03 (Вадим): створення запису і перевірка перетину часу. FR-03, FR-04, AC-03, AC-04.
    public class CreateConsultationTests
    {
        [Fact]
        public async Task ReturnsCreated_WithScheduledStatus_WhenNoOverlap()
        {
            using var factory = new TutorBookingApiFactory();
            using var client = factory.CreateClient();
            var studentId = await RegisterStudentAsync(client, "Олена Коваль");

            var response = await client.PostAsJsonAsync("/api/consultations",
                new CreateConsultationRequest(studentId, new DateTime(2026, 11, 12, 9, 0, 0), 45, null, null));

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var consultation = await response.Content.ReadFromJsonAsync<ConsultationDto>(TestJson.Options);
            Assert.Equal(ConsultationStatus.Scheduled, consultation!.Status);
        }

        [Fact]
        public async Task ReturnsConflict_WhenTimeOverlapsAnotherScheduledRecord()
        {
            using var factory = new TutorBookingApiFactory();
            using var client = factory.CreateClient();
            var studentId = await RegisterStudentAsync(client, "Олена Коваль");

            await client.PostAsJsonAsync("/api/consultations",
                new CreateConsultationRequest(studentId, new DateTime(2026, 11, 12, 9, 0, 0), 60, null, null));

            // Перетинається з попереднім записом: 10:00 потрапляє в проміжок 09:00-10:00.
            var response = await client.PostAsJsonAsync("/api/consultations",
                new CreateConsultationRequest(studentId, new DateTime(2026, 11, 12, 9, 30, 0), 30, null, null));

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            var error = await response.Content.ReadFromJsonAsync<ApiError>();
            Assert.Equal("schedule_conflict", error!.Code);

            // Другий запис не зберігся — стан бази не змінився.
            var all = await client.GetFromJsonAsync<ConsultationDto[]>("/api/consultations", TestJson.Options);
            Assert.Single(all!);
        }

        private static async Task<int> RegisterStudentAsync(HttpClient client, string fullName)
        {
            var response = await client.PostAsJsonAsync("/api/students", new RegisterStudentRequest(fullName, null, null));
            var student = await response.Content.ReadFromJsonAsync<StudentDto>();
            return student!.Id;
        }
    }

    // UC-05 (Олександр, Вадим): позначення заняття проведеним і нарахування оплати. FR-06, FR-09, AC-06, AC-09.
    public class CompleteConsultationTests
    {
        [Fact]
        public async Task ReturnsOk_AndSetsCompleted_WhenTopicProvided()
        {
            using var factory = new TutorBookingApiFactory();
            using var client = factory.CreateClient();
            var consultationId = await CreateScheduledConsultationAsync(client);

            var response = await client.PostAsJsonAsync(
                $"/api/consultations/{consultationId}/complete",
                new CompleteConsultationRequest("Похідні та інтеграли"));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var result = await response.Content.ReadFromJsonAsync<CompleteConsultationResponse>(TestJson.Options);
            Assert.Equal(ConsultationStatus.Completed, result!.Consultation.Status);
            Assert.Equal("Похідні та інтеграли", result.Consultation.Topic);

            // FR-09: 45 хв консультації при ставці 300/год через PaymentRule дають 225.
            Assert.Equal(225m, result.Payment.Amount);
            Assert.Equal(consultationId, result.Payment.ConsultationId);
        }

        [Fact]
        public async Task RollsBackStatusChange_WhenPaymentInsertConflicts()
        {
            using var factory = new TutorBookingApiFactory();
            using var client = factory.CreateClient();
            var consultationId = await CreateScheduledConsultationAsync(client);

            using (var conflictScope = factory.Services.CreateScope())
            {
                var db = conflictScope.ServiceProvider.GetRequiredService<TutorBookingDbContext>();
                db.Payments.Add(new Payment
                {
                    ConsultationId = consultationId,
                    Amount = 1m,
                    CreatedAt = DateTime.UtcNow,
                });
                await db.SaveChangesAsync();
            }

            var response = await client.PostAsJsonAsync(
                $"/api/consultations/{consultationId}/complete",
                new CompleteConsultationRequest("Похідні та інтеграли"));

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

            // ЛР8: навіть неочікувана помилка повинна повертати ApiError, як і решта відмов.
            var error = await response.Content.ReadFromJsonAsync<ApiError>();
            Assert.NotNull(error);
            Assert.Equal("internal_error", error!.Code);

            using var verifyScope = factory.Services.CreateScope();
            var verifyDb = verifyScope.ServiceProvider.GetRequiredService<TutorBookingDbContext>();
            var consultation = await verifyDb.Consultations.FindAsync(consultationId);
            Assert.Equal(ConsultationStatus.Scheduled, consultation!.Status);
        }

        [Fact]
        public async Task ReturnsBadRequest_WhenTopicMissing()
        {
            using var factory = new TutorBookingApiFactory();
            using var client = factory.CreateClient();
            var consultationId = await CreateScheduledConsultationAsync(client);

            var response = await client.PostAsJsonAsync(
                $"/api/consultations/{consultationId}/complete",
                new CompleteConsultationRequest(""));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var error = await response.Content.ReadFromJsonAsync<ApiError>();
            Assert.Equal("topic_required", error!.Code);

            // Запис лишився Scheduled — нічого не зламалось.
            var all = await client.GetFromJsonAsync<ConsultationDto[]>("/api/consultations", TestJson.Options);
            Assert.Equal(ConsultationStatus.Scheduled, all!.Single().Status);
        }

        [Fact]
        public async Task ReturnsBadRequest_WhenAlreadyCompleted()
        {
            using var factory = new TutorBookingApiFactory();
            using var client = factory.CreateClient();
            var consultationId = await CreateScheduledConsultationAsync(client);

            await client.PostAsJsonAsync(
                $"/api/consultations/{consultationId}/complete",
                new CompleteConsultationRequest("Перша тема"));

            var response = await client.PostAsJsonAsync(
                $"/api/consultations/{consultationId}/complete",
                new CompleteConsultationRequest("Друга тема"));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var error = await response.Content.ReadFromJsonAsync<ApiError>();
            Assert.Equal("already_completed", error!.Code);
        }

        [Fact]
        public async Task ReturnsNotFound_WhenConsultationDoesNotExist()
        {
            using var factory = new TutorBookingApiFactory();
            using var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync(
                "/api/consultations/999/complete",
                new CompleteConsultationRequest("Тема"));

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var error = await response.Content.ReadFromJsonAsync<ApiError>();
            Assert.Equal("consultation_not_found", error!.Code);
        }

        internal static async Task<int> CreateScheduledConsultationAsync(HttpClient client)
        {
            var studentResponse = await client.PostAsJsonAsync(
                "/api/students", new RegisterStudentRequest("Тестовий учень", null, null));
            var student = await studentResponse.Content.ReadFromJsonAsync<StudentDto>();

            var consultationResponse = await client.PostAsJsonAsync("/api/consultations",
                new CreateConsultationRequest(student!.Id, new DateTime(2026, 11, 12, 9, 0, 0), 45, null, null));
            var consultation = await consultationResponse.Content.ReadFromJsonAsync<ConsultationDto>(TestJson.Options);
            return consultation!.Id;
        }
    }

    // UC-04 (новий цього спринту): скасування запису. FR-05, AC-05.
    public class CancelConsultationTests
    {
        [Fact]
        public async Task ReturnsOk_AndSetsCancelled_WhenScheduled()
        {
            using var factory = new TutorBookingApiFactory();
            using var client = factory.CreateClient();
            var consultationId = await CompleteConsultationTests.CreateScheduledConsultationAsync(client);

            var response = await client.PostAsync($"/api/consultations/{consultationId}/cancel", null);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var consultation = await response.Content.ReadFromJsonAsync<ConsultationDto>(TestJson.Options);
            Assert.Equal(ConsultationStatus.Cancelled, consultation!.Status);
        }

        [Fact]
        public async Task FreesUpTheTimeSlot_ForANewOverlappingRecord()
        {
            // AC-05: скасований запис уже не заважає перевірці перетину (FR-04).
            using var factory = new TutorBookingApiFactory();
            using var client = factory.CreateClient();
            var consultationId = await CompleteConsultationTests.CreateScheduledConsultationAsync(client);

            var cancelResponse = await client.PostAsync($"/api/consultations/{consultationId}/cancel", null);
            Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);

            var students = await client.GetFromJsonAsync<StudentDto[]>("/api/students", TestJson.Options);
            var sameSlotResponse = await client.PostAsJsonAsync("/api/consultations",
                new CreateConsultationRequest(students!.Single().Id, new DateTime(2026, 11, 12, 9, 0, 0), 45, null, null));

            Assert.Equal(HttpStatusCode.Created, sameSlotResponse.StatusCode);
        }

        [Fact]
        public async Task ReturnsBadRequest_WhenAlreadyCancelled()
        {
            using var factory = new TutorBookingApiFactory();
            using var client = factory.CreateClient();
            var consultationId = await CompleteConsultationTests.CreateScheduledConsultationAsync(client);

            await client.PostAsync($"/api/consultations/{consultationId}/cancel", null);
            var response = await client.PostAsync($"/api/consultations/{consultationId}/cancel", null);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var error = await response.Content.ReadFromJsonAsync<ApiError>();
            Assert.Equal("cannot_cancel", error!.Code);
        }

        [Fact]
        public async Task ReturnsBadRequest_WhenAlreadyCompleted()
        {
            using var factory = new TutorBookingApiFactory();
            using var client = factory.CreateClient();
            var consultationId = await CompleteConsultationTests.CreateScheduledConsultationAsync(client);

            await client.PostAsJsonAsync(
                $"/api/consultations/{consultationId}/complete",
                new CompleteConsultationRequest("Тема"));
            var response = await client.PostAsync($"/api/consultations/{consultationId}/cancel", null);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var error = await response.Content.ReadFromJsonAsync<ApiError>();
            Assert.Equal("cannot_cancel", error!.Code);
        }

        [Fact]
        public async Task ReturnsNotFound_WhenConsultationDoesNotExist()
        {
            using var factory = new TutorBookingApiFactory();
            using var client = factory.CreateClient();

            var response = await client.PostAsync("/api/consultations/999/cancel", null);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var error = await response.Content.ReadFromJsonAsync<ApiError>();
            Assert.Equal("consultation_not_found", error!.Code);
        }
    }
}
