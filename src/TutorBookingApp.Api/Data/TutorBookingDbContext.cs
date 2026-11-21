using Microsoft.EntityFrameworkCore;
using TutorBookingApp.Api.Models;

namespace TutorBookingApp.Api.Data
{
    // EF Core DbContext — єдина точка входу до SQLite.
    // У DI він Scoped: новий екземпляр на кожен HTTP-запит.
    public sealed class TutorBookingDbContext : DbContext
    {
        public TutorBookingDbContext(DbContextOptions<TutorBookingDbContext> options) : base(options) { }

        public DbSet<Student> Students => Set<Student>();
        public DbSet<Consultation> Consultations => Set<Consultation>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Student>(e =>
            {
                e.ToTable("Students");
                e.HasKey(s => s.Id);
                e.Property(s => s.FullName).IsRequired();
            });

            modelBuilder.Entity<Consultation>(e =>
            {
                e.ToTable("Consultations");
                e.HasKey(c => c.Id);

                // Статус зберігаємо текстом ("Scheduled" тощо), а не числом — так у базі одразу видно, що там.
                e.Property(c => c.Status).HasConversion<string>();

                // Один студент — багато консультацій, як на Class Diagram з ЛР №3.
                e.HasOne<Student>()
                    .WithMany()
                    .HasForeignKey(c => c.StudentId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
