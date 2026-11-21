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
}
