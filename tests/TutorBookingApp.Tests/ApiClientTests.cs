using System.Net;
using System.Text.Json;
using TutorBookingApp.Client;
using Xunit;

namespace TutorBookingApp.Tests
{
    // Характеризаційні тести (ЛР №7, п. 7.3.4): фіксують, який саме HTTP-запит
    // шле кожна операція ApiClient — та сама поведінка, що й до рефакторингу
    // (коли ці рядки писались напряму в Program.cs), тепер просто перевірена
    // автоматично.
    public class ApiClientTests
    {
        private static (ApiClient Client, FakeHttpHandler Handler) CreateClient(string responseBody = "{}")
        {
            var handler = new FakeHttpHandler(HttpStatusCode.OK, responseBody);
            var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5080") };
            var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            return (new ApiClient(http, json), handler);
        }

        [Fact]
        public async Task RegisterStudentAsync_SendsPostToStudentsEndpoint()
        {
            var (client, handler) = CreateClient();

            await client.RegisterStudentAsync("Іван Петренко", "0671234567");

            Assert.Equal(HttpMethod.Post, handler.RequestMethod);
            Assert.Equal("/api/students", handler.RequestUri!.AbsolutePath);
            // ЛР7, виправлення: JsonSerializer за замовчуванням екранує кирилицю як
            // \uXXXX, тому пошук підрядка "Іван Петренко" у сирому тілі не знаходив
            // його — порівнюємо розпарсоване значення, а не текстовий підрядок.
            var sentFullName = JsonDocument.Parse(handler.RequestBody!).RootElement.GetProperty("fullName").GetString();
            Assert.Equal("Іван Петренко", sentFullName);
        }

        [Fact]
        public async Task GetStudentsAsync_SendsGetToStudentsEndpoint()
        {
            var (client, handler) = CreateClient();

            await client.GetStudentsAsync();

            Assert.Equal(HttpMethod.Get, handler.RequestMethod);
            Assert.Equal("/api/students", handler.RequestUri!.AbsolutePath);
        }

        [Fact]
        public async Task CreateConsultationAsync_SendsPostToConsultationsEndpoint()
        {
            var (client, handler) = CreateClient();

            await client.CreateConsultationAsync(1, new DateTime(2026, 12, 12, 9, 0, 0), 45);

            Assert.Equal(HttpMethod.Post, handler.RequestMethod);
            Assert.Equal("/api/consultations", handler.RequestUri!.AbsolutePath);
            Assert.Contains("\"durationMinutes\":45", handler.RequestBody);
        }

        [Fact]
        public async Task CompleteConsultationAsync_SendsPostToCompleteEndpoint()
        {
            var (client, handler) = CreateClient();

            await client.CompleteConsultationAsync(7, "Похідні");

            Assert.Equal(HttpMethod.Post, handler.RequestMethod);
            Assert.Equal("/api/consultations/7/complete", handler.RequestUri!.AbsolutePath);
            // ЛР7, виправлення: та сама причина — порівнюємо розпарсоване значення.
            var sentTopic = JsonDocument.Parse(handler.RequestBody!).RootElement.GetProperty("topic").GetString();
            Assert.Equal("Похідні", sentTopic);
        }

        [Fact]
        public async Task CancelConsultationAsync_SendsPostToCancelEndpoint()
        {
            var (client, handler) = CreateClient();

            await client.CancelConsultationAsync(7);

            Assert.Equal(HttpMethod.Post, handler.RequestMethod);
            Assert.Equal("/api/consultations/7/cancel", handler.RequestUri!.AbsolutePath);
        }

        [Fact]
        public async Task GetConsultationsAsync_SendsGetToConsultationsEndpoint()
        {
            var (client, handler) = CreateClient();

            await client.GetConsultationsAsync();

            Assert.Equal(HttpMethod.Get, handler.RequestMethod);
            Assert.Equal("/api/consultations", handler.RequestUri!.AbsolutePath);
        }
    }
}
