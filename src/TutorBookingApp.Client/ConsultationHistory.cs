namespace TutorBookingApp.Client
{
    public sealed record ConsultationSummary(
        int Id, int StudentId, DateTime StartDateTime, int DurationMinutes, string Status, string? Topic);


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
