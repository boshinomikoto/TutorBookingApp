namespace TutorBookingApp.Api.Models
{
    public sealed class Student
    {
        public int Id { get; set; }

        // Обов'язкове поле (FR-01, AC-01).
        public string FullName { get; set; } = string.Empty;

        public string? Phone { get; set; }
        public string? Notes { get; set; }
    }
}
