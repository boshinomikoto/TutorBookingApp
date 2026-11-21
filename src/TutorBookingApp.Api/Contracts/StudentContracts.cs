namespace TutorBookingApp.Api.Contracts
{
    //Запит на реєстрацію учня (UC-01) FullName обов'язкове
    public sealed record RegisterStudentRequest(string FullName, string? Phone, string? Notes);

    //Учень у відповіді сервера
    public sealed record StudentDto(int Id, string FullName, string? Phone, string? Notes);
}
