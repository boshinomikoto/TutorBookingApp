using System.Net.Http.Json;
using System.Text.Json;

namespace TutorBookingApp.Client
{
    // Фасад (ЛР №7): ховає побудову HTTP-запитів і налаштування JSON від
    // Program.cs — той лише викликає операції за назвою, не знаючи деталей
    // того, як саме формується запит чи яка адреса за ним стоїть.
    public sealed class ApiClient
    {
        private readonly HttpClient _http;
        private readonly JsonSerializerOptions _json;

        public ApiClient(HttpClient http, JsonSerializerOptions json)
        {
            _http = http;
            _json = json;
        }

        public Task<HttpResponseMessage> RegisterStudentAsync(string? fullName, string? phone) =>
            _http.PostAsJsonAsync("/api/students", new { fullName, phone }, _json);

        public Task<HttpResponseMessage> CreateConsultationAsync(int studentId, DateTime startDateTime, int durationMinutes) =>
            _http.PostAsJsonAsync(
                "/api/consultations",
                new { studentId, startDateTime, durationMinutes, topic = (string?)null, notes = (string?)null },
                _json);

        public Task<HttpResponseMessage> CompleteConsultationAsync(int id, string? topic) =>
            _http.PostAsJsonAsync($"/api/consultations/{id}/complete", new { topic }, _json);

        public Task<HttpResponseMessage> CancelConsultationAsync(int id) =>
            _http.PostAsync($"/api/consultations/{id}/cancel", null);

        public Task<HttpResponseMessage> GetStudentsAsync() => _http.GetAsync("/api/students");

        public Task<HttpResponseMessage> GetConsultationsAsync() => _http.GetAsync("/api/consultations");
    }
}
