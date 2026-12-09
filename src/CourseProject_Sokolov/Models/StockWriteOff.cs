using System;
using System.Collections.Generic;

namespace CourseProject_Sokolov.Models
{
    internal sealed class StockWriteOff
    {
        public long Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public string OperatorName { get; set; }
        public string OperatorLogin { get; set; }
        public decimal Total { get; set; }
        public List<StockWriteOffLine> Lines { get; } = new List<StockWriteOffLine>();
    }

    internal sealed class StockWriteOffLine
    {
        public string Article { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public string Reason { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Total { get { return Quantity * UnitPrice; } }
    }
}
