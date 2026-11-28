namespace TutorBookingApp.Api.Models
{
    public sealed class Payment
    {
        public int Id { get; set; }
        public int ConsultationId { get; set; }

        // рахується через PaymentRule у момент завершення заняття
        public decimal Amount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
