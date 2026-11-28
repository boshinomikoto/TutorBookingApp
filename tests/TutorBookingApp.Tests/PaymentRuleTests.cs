using TutorBookingApp.Api.Rules;
using Xunit;

namespace TutorBookingApp.Tests
{
    public class PaymentRuleTests
    {

        [Theory]
        [InlineData(15, 60, 30)]
        [InlineData(29, 60, 30)]
        [InlineData(30, 60, 30)]
        [InlineData(31, 60, 31)]
        [InlineData(45, 60, 45)]
        [InlineData(90, 60, 90)]
        public void CalculateAmount_AppliesMinimumFloor_ThenScalesByRate(int durationMinutes, decimal ratePerHour, decimal expected)
        {
            var amount = PaymentRule.CalculateAmount(durationMinutes, ratePerHour);

            Assert.Equal(expected, amount);
        }


        [Theory]
        [InlineData(90, 100, 150)]
        [InlineData(45, 100, 75)]
        [InlineData(120, 200, 400)]
        public void CalculateAmount_ScalesWithDifferentRate(int durationMinutes, decimal ratePerHour, decimal expected)
        {
            var amount = PaymentRule.CalculateAmount(durationMinutes, ratePerHour);

            Assert.Equal(expected, amount);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void CalculateAmount_ThrowsOnNonPositiveDuration(int durationMinutes)
        {
            Assert.Throws<ArgumentException>(() => PaymentRule.CalculateAmount(durationMinutes, 60));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-10)]
        public void CalculateAmount_ThrowsOnNonPositiveRate(decimal ratePerHour)
        {
            Assert.Throws<ArgumentException>(() => PaymentRule.CalculateAmount(45, ratePerHour));
        }
    }
}
