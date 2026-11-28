using TutorBookingApp.Api.Contracts;

namespace TutorBookingApp.Api.Services
{
    public enum CompletionOutcome
    {
        Ok,
        InvalidTopic,
        NotFound,
        NotScheduled,
    }

    public sealed record CompletionResult(CompletionOutcome Outcome, ConsultationDto? Consultation, PaymentDto? Payment);

    public interface ICompletionService
    {
        Task<CompletionResult> CompleteAsync(int consultationId, string topic);
    }
}
