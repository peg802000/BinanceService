using System;
using System.Collections.Generic;
using System.Text;

namespace BinanceService
{
    public class Main
    {
        public List<MainElement> MainList { get; set; }
    }
    public class MainElement
    {
        public string Volume { get; set; }
        public string Cap { get; set; }

        public string ListedPrice { get; set; }

        public double CalculatedPrice { get; set; }

        public double Difference { get; set; }
        public string Symbol { get; set; } 

        public string StepSize { get; set; }
    }
}
