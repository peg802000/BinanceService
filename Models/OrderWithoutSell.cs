using System;
using System.Collections.Generic;
using System.Text;

namespace BinanceService.Models
{
    public class OrderWithoutSell
    {
        public OrderWithoutSell()
        {

        }
        public string Symbol { get; set; }
        public decimal ListedPrice { get; set; }
        public decimal Quantity { get; set; }
        public int Id { get; set; }

    }
}
