using System;
using System.Collections.Generic;
using System.Text;

namespace BinanceService.Models
{
    public class UnsoldOrders
    {
        public UnsoldOrders()
        {

        }
        public int Id { get; set; }
        public string Symbol { get; set; }
        public decimal Price { get; set; }
        public decimal SellPrice { get; set; }
        public decimal ListedPrice { get; set; }
        public decimal SellLimit { get; set; }
        public decimal SellStopLimit { get; set; }
        public bool IsOrderCreated { get; set; }
        public decimal Quantity { get; set; }
        public DateTime Timestamp { get; set; }
        public string StepSize { get; set; }
        public bool IsOnLimit { get; set; }
    }
}
