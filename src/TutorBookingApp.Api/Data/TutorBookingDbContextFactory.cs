using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TutorBookingApp.Api.Data
{
    // Потрібна лише dotnet ef, щоб генерувати міграції — піднімати весь застосунок заради цього зайве,
    // тож інструмент просто бере готовий DbContext звідси.
    public sealed class TutorBookingDbContextFactory : IDesignTimeDbContextFactory<TutorBookingDbContext>
    {
        public TutorBookingDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<TutorBookingDbContext>();
            optionsBuilder.UseSqlite("Data Source=tutorbooking.db");
            return new TutorBookingDbContext(optionsBuilder.Options);
        }
    }
}
