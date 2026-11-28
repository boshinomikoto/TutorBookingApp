using TutorBookingApp.Api.Models;

namespace TutorBookingApp.Api.Contracts
{
    //Запит на створення запису (UC-03) Перетин часу перевіряє сервер (FR-04)
    public sealed record CreateConsultationRequest(
        int StudentId, DateTime StartDateTime, int DurationMinutes, string? Topic, string? Notes);

    //Запит на завершення запису (UC-05) Topic обов'язкове (FR-06)
    public sealed record CompleteConsultationRequest(string Topic);

    //Запис на консультацію у відповіді сервера
    public sealed record ConsultationDto(
        int Id, int StudentId, DateTime StartDateTime, int DurationMinutes,
        ConsultationStatus Status, string? Topic, string? Notes);

    //Нарахована оплата за заняття (ЛР №6, FR-09) рахується один раз при завершенні
    public sealed record PaymentDto(int Id, int ConsultationId, decimal Amount, DateTime CreatedAt);

    //Відповідь на завершення запису запис і нарахована оплата разом
    public sealed record CompleteConsultationResponse(ConsultationDto Consultation, PaymentDto Payment);
}
