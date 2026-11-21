using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TutorBookingApp.Api.Data
{
    // потрібна лише dotnet ef, щоб генерувати міграції
    // інструмент просто бере готовий DbContext отсюдак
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
