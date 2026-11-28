using Microsoft.EntityFrameworkCore;
using TutorBookingApp.Api.Models;

namespace TutorBookingApp.Api.Data
{
    // EF Core DbContext єдина точка входу до SQLite
    public sealed class TutorBookingDbContext : DbContext
    {
        public TutorBookingDbContext(DbContextOptions<TutorBookingDbContext> options) : base(options) { }

        public DbSet<Student> Students => Set<Student>();
        public DbSet<Consultation> Consultations => Set<Consultation>();
        public DbSet<Payment> Payments => Set<Payment>();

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

                e.Property(c => c.Status).HasConversion<string>();

                // один студент багато консультацій
                e.HasOne<Student>()
                    .WithMany()
                    .HasForeignKey(c => c.StudentId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Payment>(e =>
            {
                e.ToTable("Payments");
                e.HasKey(p => p.Id);

                // один запис одна оплата захищає від подвійного нарахування
                e.HasIndex(p => p.ConsultationId).IsUnique();

                e.HasOne<Consultation>()
                    .WithMany()
                    .HasForeignKey(p => p.ConsultationId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
