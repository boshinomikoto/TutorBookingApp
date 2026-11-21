using Microsoft.EntityFrameworkCore;
using TutorBookingApp.Api.Data;
using TutorBookingApp.Api.Models;

namespace TutorBookingApp.Api.Repositories
{
    public sealed class EfConsultationRepository : IConsultationRepository
    {
        private readonly TutorBookingDbContext _db;

        public EfConsultationRepository(TutorBookingDbContext db) => _db = db;

        public async Task<Consultation> AddAsync(Consultation consultation, CancellationToken ct = default)
        {
            _db.Consultations.Add(consultation);
            await _db.SaveChangesAsync(ct);
            return consultation;
        }

        public Task<Consultation?> GetByIdAsync(int id, CancellationToken ct = default) =>
            _db.Consultations.FirstOrDefaultAsync(c => c.Id == id, ct);

        public async Task<IReadOnlyList<Consultation>> GetAllAsync(CancellationToken ct = default) =>
            await _db.Consultations.AsNoTracking().ToListAsync(ct);

        public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
    }
}
