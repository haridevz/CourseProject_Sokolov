using System;

namespace CourseProject_Sokolov.Models
{
    internal sealed class CartLine
    {
        public string Article { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }

        public int InStock { get; set; }

        public decimal Sum
        {
            get { return Price * Quantity; }
        }
    }

    internal sealed class DiscountInfo
    {
        public decimal Percent { get; set; }
        public bool ReturningClient { get; set; }
        public bool Saturday { get; set; }

        public string Explanation
        {
            get
            {
                if (Percent <= 0)
                    return "Скидка не предоставляется: клиент оформляет первый заказ, день — не суббота.";

                var parts = new System.Text.StringBuilder();
                if (ReturningClient) parts.Append("постоянный клиент — 5 %");
                if (Saturday)
                {
                    if (parts.Length > 0) parts.Append("; ");
                    parts.Append("суббота — 10 %");
                }
                return "Скидка " + Percent.ToString("0.#") + " %: " + parts + ".";
            }
        }
    }
}
