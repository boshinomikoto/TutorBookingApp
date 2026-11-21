using TutorBookingApp.Api.Models;

namespace TutorBookingApp.Api.Repositories
{
    public interface IConsultationRepository
    {
        Task<Consultation> AddAsync(Consultation consultation, CancellationToken ct = default);

        // Об'єкт tracked — EF Core бачить зміни. Міняєш Status чи Topic і прямо кличеш SaveChangesAsync.
        Task<Consultation?> GetByIdAsync(int id, CancellationToken ct = default);

        Task<IReadOnlyList<Consultation>> GetAllAsync(CancellationToken ct = default);

        // Зберігає зміни, зроблені прямо на об'єкті з GetByIdAsync (UC-04 скасувати, UC-05 завершити).
        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
