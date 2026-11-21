namespace TutorBookingApp.Api.Models
{
    public sealed class Consultation
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public DateTime StartDateTime { get; set; }
        public int DurationMinutes { get; set; }

        // Новий запис завжди створюється як Scheduled
        public ConsultationStatus Status { get; set; } = ConsultationStatus.Scheduled;

        // Topic обов'язковий лише в момент переходу в Completed
        public string? Topic { get; set; }
        public string? Notes { get; set; }
    }
}
