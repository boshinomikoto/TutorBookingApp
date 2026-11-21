namespace TutorBookingApp.Api.Contracts
{
    //Повідомлення про відмову код причини та текст для користувача
    public sealed record ApiError(string Code, string Message);
}
