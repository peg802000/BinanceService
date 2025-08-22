using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;

namespace BinanceService
{
    public class ApiPool
    {
        public ApiPool()
        {
            string url = @"https://api.binance.com";
            Client = new HttpClient()
            {
                BaseAddress = new Uri(url)
            };
        }
        public HttpClient Client { get; }


    }
}
