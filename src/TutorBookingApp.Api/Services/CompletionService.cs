using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TutorBookingApp.Api.Contracts;
using TutorBookingApp.Api.Data;
using TutorBookingApp.Api.Models;
using TutorBookingApp.Api.Rules;

namespace TutorBookingApp.Api.Services
{
    //доступ до даних напряму через dbcontext
    public sealed class CompletionService : ICompletionService
    {
        private readonly TutorBookingDbContext _db;
        private readonly decimal _ratePerHour;

        public CompletionService(TutorBookingDbContext db, IConfiguration configuration)
        {
            _db = db;
            _ratePerHour = configuration.GetValue<decimal?>("Pricing:RatePerHour") ?? 300m;
        }

        public async Task<CompletionResult> CompleteAsync(int consultationId, string topic)
        {
            if (string.IsNullOrWhiteSpace(topic))
                return new CompletionResult(CompletionOutcome.InvalidTopic, null, null);

            var consultation = await _db.Consultations.FirstOrDefaultAsync(c => c.Id == consultationId);
            if (consultation is null)
                return new CompletionResult(CompletionOutcome.NotFound, null, null);

            if (consultation.Status != ConsultationStatus.Scheduled)
                return new CompletionResult(CompletionOutcome.NotScheduled, null, null);

            var amount = PaymentRule.CalculateAmount(consultation.DurationMinutes, _ratePerHour);

            consultation.Status = ConsultationStatus.Completed;
            consultation.Topic = topic.Trim();

            var payment = new Payment
            {
                ConsultationId = consultation.Id,
                Amount = amount,
                CreatedAt = DateTime.UtcNow,
            };
            _db.Payments.Add(payment);

            // Один SaveChangesAsync на статус і оплату разом
            await _db.SaveChangesAsync();

            var consultationDto = new ConsultationDto(
                consultation.Id, consultation.StudentId, consultation.StartDateTime,
                consultation.DurationMinutes, consultation.Status, consultation.Topic, consultation.Notes);
            var paymentDto = new PaymentDto(payment.Id, payment.ConsultationId, payment.Amount, payment.CreatedAt);

            return new CompletionResult(CompletionOutcome.Ok, consultationDto, paymentDto);
        }
    }
}
