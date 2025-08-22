using System;
using System.Collections.Generic;
using System.Text;

namespace BinanceService.Models
{
    public class Balance
    {
        public string asset { get; set; }
        public string free { get; set; }
        public string locked { get; set; }
    }

    public class Account
    {
        public Int64 makerCommission { get; set; }
        public Int64 takerCommission { get; set; }
        public Int64 buyerCommission { get; set; }
        public Int64 sellerCommission { get; set; }
        public bool canTrade { get; set; }
        public bool canWithdraw { get; set; }
        public bool canDeposit { get; set; }
        public Int64 updateTime { get; set; }
        public string accountType { get; set; }
        public List<Balance> balances { get; set; }
        public List<string> permissions { get; set; }
    }
}
