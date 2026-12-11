using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using TutorBookingApp.Api.Contracts;
using TutorBookingApp.Api.Data;
using TutorBookingApp.Api.Models;
using TutorBookingApp.Api.Repositories;
using TutorBookingApp.Api.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

//EF Core
builder.Services.AddDbContext<TutorBookingDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=tutorbooking.db"));
builder.Services.AddScoped<IStudentRepository, EfStudentRepository>();
builder.Services.AddScoped<IConsultationRepository, EfConsultationRepository>();
builder.Services.AddScoped<ICompletionService, CompletionService>();

var app = builder.Build();

// ЛР8: без цього будь-яка непередбачена помилка (наприклад, порушення
// унікального індексу Payments.ConsultationId при повторній оплаті) повертає
// клієнту голий 500 без тіла — на відміну від усіх інших відмов, які завжди
// віддають ApiError. Цей обробник вирівнює формат для будь-якого збою.
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new ApiError("internal_error", "Сталася неочікувана помилка на сервері."));
    });
});

//  міграції при старті щоб база завжди була актуальна без ручних команд
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TutorBookingDbContext>();
    await db.Database.MigrateAsync();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// списки учнів і записів  показуються при створенні чи завершенні запису
app.MapGet("/api/students", async (IStudentRepository repo) =>
    Results.Ok((await repo.GetAllAsync()).Select(ToStudentDto)));

app.MapGet("/api/consultations", async (IConsultationRepository repo) =>
    Results.Ok((await repo.GetAllAsync()).Select(ToConsultationDto)));

// UC-01 (Максим): зареєструвати учня. FR-01, AC-01
app.MapPost("/api/students", async (RegisterStudentRequest request, IStudentRepository repo) =>
{
    if (string.IsNullOrWhiteSpace(request.FullName))
        return Results.BadRequest(new ApiError("full_name_required", "Вкажіть ім'я учня."));

    var student = new Student
    {
        FullName = request.FullName.Trim(),
        Phone = request.Phone,
        Notes = request.Notes,
    };
    await repo.AddAsync(student);
    return Results.Created($"/api/students/{student.Id}", ToStudentDto(student));
});

// UC-03 (Вадим): створити запис на консультацію. FR-03, FR-04, AC-03, AC-04.
app.MapPost("/api/consultations", async (
    CreateConsultationRequest request, IStudentRepository students, IConsultationRepository consultations) =>
{
    if (request.DurationMinutes <= 0)
        return Results.BadRequest(new ApiError("invalid_duration", "Тривалість має бути більшою за нуль."));

    if (await students.GetByIdAsync(request.StudentId) is null)
        return Results.BadRequest(new ApiError("student_not_found", "Учня не знайдено."));

    // межі нового інтервалу
    var newStart = request.StartDateTime;
    var newEnd = request.StartDateTime.AddMinutes(request.DurationMinutes);

    // FR-04: перетин перевіряємо тільки серед Scheduled — скасований запис звільняє час.
    var existing = await consultations.GetAllAsync();
    var overlaps = existing.Any(c =>
        c.Status == ConsultationStatus.Scheduled &&
        newStart < c.StartDateTime.AddMinutes(c.DurationMinutes) &&
        c.StartDateTime < newEnd);

    if (overlaps)
        return Results.Conflict(new ApiError("schedule_conflict", "Час перетинається з іншим активним записом."));

    var consultation = new Consultation
    {
        StudentId = request.StudentId,
        StartDateTime = request.StartDateTime,
        DurationMinutes = request.DurationMinutes,
        Status = ConsultationStatus.Scheduled,
        Topic = request.Topic,
        Notes = request.Notes,
    };
    await consultations.AddAsync(consultation);

    return Results.Created($"/api/consultations/{consultation.Id}", ToConsultationDto(consultation));
});

// UC-05 (Олександр, Вадим): позначити заняття проведеним і нарахувати оплату. FR-06, FR-09, AC-06, AC-09.
app.MapPost("/api/consultations/{id:int}/complete", async (
    int id, CompleteConsultationRequest request, ICompletionService completion) =>
{
    var result = await completion.CompleteAsync(id, request.Topic);

    return result.Outcome switch
    {
        CompletionOutcome.InvalidTopic => Results.BadRequest(new ApiError("topic_required", "Вкажіть тему консультації.")),
        CompletionOutcome.NotFound => Results.NotFound(new ApiError("consultation_not_found", "Запис не знайдено.")),
        CompletionOutcome.NotScheduled => Results.BadRequest(new ApiError("already_completed", "Запис уже завершено або скасовано.")),
        _ => Results.Ok(new CompleteConsultationResponse(result.Consultation!, result.Payment!)),
    };
});

// UC-04: скасувати запис. FR-05, AC-05.
app.MapPost("/api/consultations/{id:int}/cancel", async (int id, IConsultationRepository repo) =>
{
    var consultation = await repo.GetByIdAsync(id);
    if (consultation is null)
        return Results.NotFound(new ApiError("consultation_not_found", "Запис не знайдено."));

    if (consultation.Status != ConsultationStatus.Scheduled)
        return Results.BadRequest(new ApiError("cannot_cancel", "Скасувати можна лише запис у статусі Scheduled."));

    consultation.Status = ConsultationStatus.Cancelled;
    await repo.SaveChangesAsync();
    return Results.Ok(ToConsultationDto(consultation));
});

app.Run();

static StudentDto ToStudentDto(Student s) => new(s.Id, s.FullName, s.Phone, s.Notes);
static ConsultationDto ToConsultationDto(Consultation c) =>
    new(c.Id, c.StudentId, c.StartDateTime, c.DurationMinutes, c.Status, c.Topic, c.Notes);

public partial class Program { }
