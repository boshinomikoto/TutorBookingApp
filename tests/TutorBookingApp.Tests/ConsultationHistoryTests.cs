using TutorBookingApp.Client;
using Xunit;

namespace TutorBookingApp.Tests
{
    // FR-07 / AC-07: список хронологічний і фільтр за статусом звужує його
    // коректно. Чиста функція — тестується без HTTP і без бази.
    public class ConsultationHistoryTests
    {
        private static ConsultationSummary Make(int id, int studentId, DateTime start, string status) =>
            new(id, studentId, start, 45, status, Topic: null);

        [Fact]
        public void ForStudent_ReturnsOnlyThatStudentsRecords_SortedChronologically()
        {
            var all = new[]
            {
                Make(1, 10, new DateTime(2026, 12, 5, 9, 0, 0), "Completed"),
                Make(2, 11, new DateTime(2026, 12, 1, 9, 0, 0), "Scheduled"),
                Make(3, 10, new DateTime(2026, 12, 1, 9, 0, 0), "Scheduled"),
            };

            var result = ConsultationHistory.ForStudent(all, studentId: 10);

            Assert.Equal(new[] { 3, 1 }, result.Select(c => c.Id));
        }

        [Fact]
        public void ForStudent_WithStatusFilter_NarrowsResult()
        {
            var all = new[]
            {
                Make(1, 10, new DateTime(2026, 12, 5, 9, 0, 0), "Completed"),
                Make(2, 10, new DateTime(2026, 12, 6, 9, 0, 0), "Scheduled"),
            };

            var result = ConsultationHistory.ForStudent(all, studentId: 10, statusFilter: "Scheduled");

            Assert.Equal(new[] { 2 }, result.Select(c => c.Id));
        }

        [Fact]
        public void ForStudent_FilterIsCaseInsensitive()
        {
            var all = new[] { Make(1, 10, new DateTime(2026, 12, 5, 9, 0, 0), "Scheduled") };

            var result = ConsultationHistory.ForStudent(all, studentId: 10, statusFilter: "scheduled");

            Assert.Single(result);
        }

        [Fact]
        public void ForStudent_WhenNoRecordsMatch_ReturnsEmpty()
        {
            var all = new[] { Make(1, 11, new DateTime(2026, 12, 5, 9, 0, 0), "Scheduled") };

            var result = ConsultationHistory.ForStudent(all, studentId: 10);

            Assert.Empty(result);
        }
    }
}
