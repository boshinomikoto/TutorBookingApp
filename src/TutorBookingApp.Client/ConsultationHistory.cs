namespace TutorBookingApp.Client
{
    // Мінімальний "знімок" консультації для клієнта — лише поля, потрібні
    // цій операції. Клієнт свідомо не ділить DTO з сервером (ЛР №5
    // розводила їх навмисно), тому тип свій, клієнтський.
    public sealed record ConsultationSummary(
        int Id, int StudentId, DateTime StartDateTime, int DurationMinutes, string Status, string? Topic);

    // Чиста функція (як PaymentRule у ЛР №6): тільки параметри на вході й
    // результат на виході — ніяких HTTP-викликів чи звернень до консолі.
    // Завдяки цьому FR-07 (хронологія + фільтр за статусом) перевіряється
    // модульним тестом без підняття сервера.
    public static class ConsultationHistory
    {
        public static IReadOnlyList<ConsultationSummary> ForStudent(
            IEnumerable<ConsultationSummary> all, int studentId, string? statusFilter = null)
        {
            var filtered = all.Where(c => c.StudentId == studentId);

            if (!string.IsNullOrWhiteSpace(statusFilter))
                filtered = filtered.Where(c => string.Equals(c.Status, statusFilter, StringComparison.OrdinalIgnoreCase));

            return filtered.OrderBy(c => c.StartDateTime).ToList();
        }
    }
}
