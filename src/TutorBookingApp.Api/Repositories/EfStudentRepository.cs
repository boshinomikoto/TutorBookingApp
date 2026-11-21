using Microsoft.EntityFrameworkCore;
using TutorBookingApp.Api.Data;
using TutorBookingApp.Api.Models;

namespace TutorBookingApp.Api.Repositories
{
    // Реалізація через EF Core і SQLite. Id учневі дає сама база (автоінкремент), рахувати вручну не треба.
    public sealed class EfStudentRepository : IStudentRepository
    {
        private readonly TutorBookingDbContext _db;

        public EfStudentRepository(TutorBookingDbContext db) => _db = db;

        public async Task<Student> AddAsync(Student student, CancellationToken ct = default)
        {
            _db.Students.Add(student);
            await _db.SaveChangesAsync(ct);
            return student;
        }

        public Task<Student?> GetByIdAsync(int id, CancellationToken ct = default) =>
            _db.Students.FirstOrDefaultAsync(s => s.Id == id, ct);

        public async Task<IReadOnlyList<Student>> GetAllAsync(CancellationToken ct = default) =>
            // AsNoTracking: просто показуємо список, міняти ці об'єкти не будемо.
            await _db.Students.AsNoTracking().ToListAsync(ct);
    }
}
