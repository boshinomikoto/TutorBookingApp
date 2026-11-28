using System;

namespace TutorBookingApp.Api.Rules
{

    // Предметне правило розрахунку оплати за проведену консультацію 
    // Чиста функція
    public static class PaymentRule
    {
—
        // захист викладача від занять на 5-10 хвилин
        public const int MinimumBillableMinutes = 30;

        // розраховує суму оплати за фактичною тривалістю заняття та погодинною ставкою.

        public static decimal CalculateAmount(int durationMinutes, decimal ratePerHour)
        {
            if (durationMinutes <= 0)
                throw new ArgumentException("Тривалість заняття має бути більшою за нуль.", nameof(durationMinutes));
            if (ratePerHour <= 0)
                throw new ArgumentException("Погодинна ставка має бути більшою за нуль.", nameof(ratePerHour));

            var billableMinutes = Math.Max(durationMinutes, MinimumBillableMinutes);
            return Math.Round(billableMinutes / 60m * ratePerHour, 2);
        }
    }
}
