using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TutorBookingApp.Client;

var baseUrl = Environment.GetEnvironmentVariable("TUTORBOOKING_API_URL") ?? "http://localhost:5080";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };
var json = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    Converters = { new JsonStringEnumConverter() },
};

// ЛР7 (Фасад): http і json і далі тут потрібні — ApiClient сам ними
// користується всередині, Program.cs просто передає їх один раз.
var apiClient = new ApiClient(http, json);

Console.WriteLine($"TutorBookingApp — консольний клієнт. Сервер: {baseUrl}");

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1 - Зареєструвати учня (UC-01)");
    Console.WriteLine("2 - Створити запис на консультацію (UC-03)");
    Console.WriteLine("3 - Позначити запис проведеним (UC-05)");
    Console.WriteLine("4 - Список учнів");
    Console.WriteLine("5 - Список записів");
    Console.WriteLine("6 - Скасувати запис (UC-04)");
    Console.WriteLine("7 - Історія занять учня (FR-07)");
    Console.WriteLine("0 - Вийти");
    Console.Write("> ");

    var choice = Console.ReadLine();
    try
    {
        switch (choice)
        {
            case "1": await RegisterStudentAsync(); break;
            case "2": await CreateConsultationAsync(); break;
            case "3": await CompleteConsultationAsync(); break;
            case "4": await ListStudentsAsync(); break;
            case "5": await ListConsultationsAsync(); break;
            case "6": await CancelConsultationAsync(); break;
            case "7": await ShowStudentHistoryAsync(); break;
            case "0": return;
            default: Console.WriteLine("Не зрозумів, спробуй ще раз."); break;
        }
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Сервер недоступний: {ex.Message}");
    }
}

async Task RegisterStudentAsync()
{
    Console.Write("Повне ім'я: ");
    var fullName = Console.ReadLine();
    Console.Write("Телефон (можна пропустити): ");
    var phone = Console.ReadLine();

    // ЛР7 рефакторинг (Фасад): раніше тут напряму викликали http.PostAsJsonAsync —
    // деталь побудови запиту тепер ховає ApiClient.
    // var response = await http.PostAsJsonAsync("/api/students", new { fullName, phone }, json);
    var response = await apiClient.RegisterStudentAsync(fullName, phone);
    await PrintResultAsync(response);
}

async Task CreateConsultationAsync()
{
    Console.Write("Id учня: ");
    if (!int.TryParse(Console.ReadLine(), out var studentId))
    {
        Console.WriteLine("Некоректний Id.");
        return;
    }

    Console.Write("Початок (yyyy-MM-dd HH:mm): ");
    if (!DateTime.TryParse(Console.ReadLine(), out var start))
    {
        Console.WriteLine("Некоректна дата/час.");
        return;
    }

    Console.Write("Тривалість, хв: ");
    if (!int.TryParse(Console.ReadLine(), out var duration))
    {
        Console.WriteLine("Некоректна тривалість.");
        return;
    }

    // ЛР7 рефакторинг (Фасад): було так само напряму через http.PostAsJsonAsync —
    // var response = await http.PostAsJsonAsync(
    //     "/api/consultations",
    //     new { studentId, startDateTime = start, durationMinutes = duration, topic = (string?)null, notes = (string?)null },
    //     json);
    var response = await apiClient.CreateConsultationAsync(studentId, start, duration);
    await PrintResultAsync(response);
}

async Task CompleteConsultationAsync()
{
    Console.Write("Id запису: ");
    if (!int.TryParse(Console.ReadLine(), out var id))
    {
        Console.WriteLine("Некоректний Id.");
        return;
    }

    Console.Write("Тема консультації: ");
    var topic = Console.ReadLine();

    // ЛР7 рефакторинг (Фасад): було
    // var response = await http.PostAsJsonAsync($"/api/consultations/{id}/complete", new { topic }, json);
    var response = await apiClient.CompleteConsultationAsync(id, topic);
    var body = await PrintResultAsync(response);

    // oкремим рядком показуємо нараховану оплату 
    if (response.IsSuccessStatusCode)
    {
        var parsed = JsonSerializer.Deserialize<JsonElement>(body, json);
        if (parsed.TryGetProperty("payment", out var payment) && payment.TryGetProperty("amount", out var amount))
            Console.WriteLine($"Нараховано оплату: {amount} грн");
    }
}

async Task CancelConsultationAsync()
{
    Console.Write("Id запису: ");
    if (!int.TryParse(Console.ReadLine(), out var id))
    {
        Console.WriteLine("Некоректний Id.");
        return;
    }

    // ЛР7 рефакторинг (Фасад): було
    // var response = await http.PostAsync($"/api/consultations/{id}/cancel", null);
    var response = await apiClient.CancelConsultationAsync(id);
    await PrintResultAsync(response);
}

async Task ListStudentsAsync()
{
    // ЛР7 рефакторинг (Фасад): було var response = await http.GetAsync("/api/students");
    var response = await apiClient.GetStudentsAsync();
    await PrintResultAsync(response);
}

async Task ListConsultationsAsync()
{
    // ЛР7 рефакторинг (Фасад): було var response = await http.GetAsync("/api/consultations");
    var response = await apiClient.GetConsultationsAsync();
    await PrintResultAsync(response);
}

// ЛР7, нова операція (FR-07, UC-06): історія занять одного учня,
// хронологічно, з необов'язковим фільтром за статусом. Побудована на тій
// самій ApiClient — нового ендпоінта на сервері не знадобилось, бо
// /api/consultations і так віддає всі записи, а решту робить
// ConsultationHistory.ForStudent (чиста функція, перевірена тестами окремо).
async Task ShowStudentHistoryAsync()
{
    Console.Write("Id учня: ");
    if (!int.TryParse(Console.ReadLine(), out var studentId))
    {
        Console.WriteLine("Некоректний Id.");
        return;
    }

    Console.Write("Фільтр за статусом (Scheduled/Completed/Cancelled, можна пропустити): ");
    var statusFilter = Console.ReadLine();

    var response = await apiClient.GetConsultationsAsync();
    if (!response.IsSuccessStatusCode)
    {
        await PrintResultAsync(response);
        return;
    }

    var all = await response.Content.ReadFromJsonAsync<List<ConsultationSummary>>(json) ?? new List<ConsultationSummary>();
    var history = ConsultationHistory.ForStudent(all, studentId, statusFilter);

    if (history.Count == 0)
    {
        Console.WriteLine("Записів не знайдено.");
        return;
    }

    foreach (var c in history)
        Console.WriteLine($"{c.StartDateTime:yyyy-MM-dd HH:mm} ({c.DurationMinutes} хв) — {c.Status} — {c.Topic ?? "без теми"}");
}

static async Task<string> PrintResultAsync(HttpResponseMessage response)
{
    var body = await response.Content.ReadAsStringAsync();
    if (response.IsSuccessStatusCode)
        Console.WriteLine($"OK ({(int)response.StatusCode}): {body}");
    else
        Console.WriteLine($"Відмова ({(int)response.StatusCode}): {body}");
    return body;
}
