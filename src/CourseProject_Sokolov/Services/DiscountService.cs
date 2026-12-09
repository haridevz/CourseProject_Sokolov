using System;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.Models;

namespace CourseProject_Sokolov.Services
{
    internal static class DiscountService
    {
        public const decimal ReturningClientPercent = 5m;
        public const decimal SaturdayPercent = 10m;

        public static int StockPercent(int quantity)
        {
            if (quantity > 1000) return 20;
            if (quantity > 500) return 15;
            if (quantity > 200) return 10;
            return 0;
        }

        public static DiscountInfo Calculate(string clientPhone, DateTime orderDate)
        {
            bool returning = !string.IsNullOrEmpty(clientPhone) && HasPreviousOrder(clientPhone);
            bool saturday = orderDate.DayOfWeek == DayOfWeek.Saturday;

            return new DiscountInfo
            {
                ReturningClient = returning,
                Saturday = saturday,
                Percent = (returning ? ReturningClientPercent : 0m) +
                          (saturday ? SaturdayPercent : 0m)
            };
        }

        public static bool HasPreviousOrder(string clientPhone)
        {
            return Db.ScalarLong(
                "SELECT COUNT(*) FROM orders WHERE client_phone = @phone AND status_id <> @cancelled;",
                Db.P("@phone", clientPhone),
                Db.P("@cancelled", StatusId.Cancelled)) > 0;
        }

        public static decimal ApplyDiscount(decimal subtotal, decimal percent)
        {
            return Math.Round(subtotal * (1m - percent / 100m), 2, MidpointRounding.AwayFromZero);
        }
    }
}
