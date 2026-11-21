using TutorBookingApp.Api.Models;

namespace TutorBookingApp.Api.Repositories
{
    // Контракт: як дістати учня, без прив'язки до того, де він лежить.
    // Program.cs знає лише цей інтерфейс, а яку реалізацію підставити — вирішує DI.
    public interface IStudentRepository
    {
        Task<Student> AddAsync(Student student, CancellationToken ct = default);
        Task<Student?> GetByIdAsync(int id, CancellationToken ct = default);
        Task<IReadOnlyList<Student>> GetAllAsync(CancellationToken ct = default);
    }
}
