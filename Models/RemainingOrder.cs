using System;
using System.Collections.Generic;
using System.Text;

namespace BinanceService.Models
{

    public class RemainingOrder
    {
        public string Symbol { get; set; }
        public decimal Price { get; set; }
        public string StepSize { get; set; }
    }
}
