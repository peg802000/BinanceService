using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace BinanceService.Models
{
    public class PriceDif
    {
        public List<PriceDifElement> MainList { get; set; }
    }
    public class PriceDifElement
    {
        public string Volume { get; set; }
        public string Cap { get; set; }

        [Display(Name = "Previous price")]
        public string HistoryPrice { get; set; }

        [Display(Name = "Start price")]
        public string StartPrice { get; set; }

        [Display(Name = "Current price")]
        public string Price { get; set; }
        [Display(Name = "Ema difference")]
        public decimal EmaDifference { get; set; }
        [Display(Name = "Ema")]
        public decimal Ema { get; set; }

        [Display(Name = "Difference %")]
        public decimal Difference { get; set; }

        [Display(Name = "Symbol")]
        public string Symbol { get; set; }
        [Display(Name = "Ema factor")]
        public decimal EmaFactor { get; set; }
        [Display(Name = "Ema factor history")]
        public decimal EmaFactorHistory { get; set; }
        public DateTime Date { get; set; }

        public string StepSize { get; set; }
    }


}
