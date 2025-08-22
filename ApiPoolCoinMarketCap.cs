using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;

namespace BinanceService
{
    public class ApiPoolCoinMarketCap
    {
        public ApiPoolCoinMarketCap()
        {
            string url = @"https://pro-api.coinmarketcap.com";
            Client = new HttpClient()
            {
                BaseAddress = new Uri(url)
            };
        }
        public HttpClient Client { get; }
    }
}
