using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace BinanceService.Models
{
    public class BinanceApiBuyer
    {
        public BinanceApiBuyer()
        {

        }

        public async Task<FreeAssets> GetAccountInfo(string apiSecret, string apiKey)
        {

            FreeAssets fa = new FreeAssets();
            HttpResponseMessage response = new HttpResponseMessage();
            ApiPool pool = new ApiPool();
            StringBuilder queryStringBuilder = new StringBuilder();


            pool.Client.DefaultRequestHeaders.Add("X-MBX-APIKEY", apiKey);



            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            queryStringBuilder.Append("timestamp=").Append(now);

            string signature = SignatureHelper.Sign(queryStringBuilder.ToString(), apiSecret);
            queryStringBuilder.Append("&signature=").Append(signature);
            string path = @"/api/v3/account?" + queryStringBuilder.ToString();
            response = await pool.Client.GetAsync(path);
            if (response.IsSuccessStatusCode)
            {
                fa = JsonConvert.DeserializeObject<FreeAssets>(await response.Content.ReadAsStringAsync());

            }
            else
            {
                ErrorMessage er = JsonConvert.DeserializeObject<ErrorMessage>(await response.Content.ReadAsStringAsync());

            }
            return fa;
        }

        public async Task<bool> Buy(string apiSecret, string apiKey, string symbol, decimal quantity, decimal price, string side, string type, string timeInForce, string pathLog)
        {
            if (quantity == 0)
                return false;

            bool result = false;
            string url = @"https://api.binance.com";
            HttpClient Client = new HttpClient()
            {
                BaseAddress = new Uri(url)
            };
            HttpResponseMessage response = new HttpResponseMessage();
            ApiPool pool = new ApiPool();
            StringBuilder queryStringBuilder = new StringBuilder();


            pool.Client.DefaultRequestHeaders.Add("X-MBX-APIKEY", apiKey);



            queryStringBuilder.Append("symbol=").Append(symbol);
            queryStringBuilder.Append("&quantity=").Append(quantity.ToString());

            queryStringBuilder.Append("&price=").Append(price.ToString());


            queryStringBuilder.Append("&side=").Append(side);
            queryStringBuilder.Append("&type=").Append(type);
            queryStringBuilder.Append("&timeInForce=").Append(timeInForce);
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            queryStringBuilder.Append("&timestamp=").Append(now);

            string signature = SignatureHelper.Sign(queryStringBuilder.ToString(), apiSecret);
            queryStringBuilder.Append("&signature=").Append(signature);
            string path = @"/api/v3/order?" + queryStringBuilder.ToString();
            response = await pool.Client.PostAsync(path, null);
            OrderResponse or = new OrderResponse();
            if (response.IsSuccessStatusCode)
            {
                or = JsonConvert.DeserializeObject<OrderResponse>(await response.Content.ReadAsStringAsync());
                result = true;
            }
            else
            {
                ErrorMessage er = JsonConvert.DeserializeObject<ErrorMessage>(await response.Content.ReadAsStringAsync());
                try
                {
                    string docPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

                    // Append text to an existing file named "WriteLines.txt".
                    using (StreamWriter outputFile = new StreamWriter(Path.Combine(pathLog, "OutputBS.txt"), true))
                    {
                        outputFile.WriteLine(DateTime.Now.ToString() + ": " + er.code + ": " + er.msg);
                        outputFile.WriteLine("Symbol: " + symbol + "; Quantity: " + quantity.ToString() + "; Price: " + price.ToString() + "; SIDE:" + side);
                    }
                }
                catch
                {

                }
            }
            return result;
        }

        public async Task<bool> Oco(string apiSecret, string apiKey, string symbol, decimal quantity, decimal price, string side, string stopLimitTimeInForce, decimal stopPrice, decimal stopLimitPrice, string pathLog)
        {

            bool result = false;


            string url = @"https://api.binance.com";
            HttpClient Client = new HttpClient()
            {
                BaseAddress = new Uri(url)
            };
            HttpResponseMessage response = new HttpResponseMessage();
            ApiPool pool = new ApiPool();
            StringBuilder queryStringBuilder = new StringBuilder();


            pool.Client.DefaultRequestHeaders.Add("X-MBX-APIKEY", apiKey);



            queryStringBuilder.Append("symbol=").Append(symbol);
            queryStringBuilder.Append("&quantity=").Append(quantity.ToString());
            queryStringBuilder.Append("&price=").Append(price.ToString());
            queryStringBuilder.Append("&side=").Append(side);
            queryStringBuilder.Append("&stopPrice=").Append(stopLimitPrice.ToString());
            queryStringBuilder.Append("&stopLimitPrice=").Append(stopPrice.ToString());
            queryStringBuilder.Append("&stopLimitTimeInForce=").Append(stopLimitTimeInForce);
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            queryStringBuilder.Append("&timestamp=").Append(now);

            string signature = SignatureHelper.Sign(queryStringBuilder.ToString(), apiSecret);
            queryStringBuilder.Append("&signature=").Append(signature);
            string path = @"/api/v3/order/oco?" + queryStringBuilder.ToString();
            response = await pool.Client.PostAsync(path, null);
            OcoResponse or = new OcoResponse();
            if (quantity > 0)
            {
                if (response.IsSuccessStatusCode)
                {
                    or = JsonConvert.DeserializeObject<OcoResponse>(await response.Content.ReadAsStringAsync());
                    result = true;
                }
                else
                {
                    ErrorMessage er = JsonConvert.DeserializeObject<ErrorMessage>(await response.Content.ReadAsStringAsync());
                    // Set a variable to the Documents path.
                    string docPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

                    // Append text to an existing file named "WriteLines.txt".
                    using (StreamWriter outputFile = new StreamWriter(Path.Combine(pathLog, "OutputBS.txt"), true))
                    {
                        outputFile.WriteLine(DateTime.Now.ToString() + ": " + er.code + ": " + er.msg);
                        outputFile.WriteLine("Symbol: " + symbol + "; Quantity: " + quantity.ToString() + "; Price: " + price.ToString() + "; StopPrice: " + stopLimitPrice.ToString() + "; StopLimitPrice: " + stopPrice.ToString());
                    }
                }
            }
            return result;
        }

        public async Task<CanceledOrder> DeleteOrder(string apiSecret, string apiKey, string symbol, Int64 orderId)
        {



            HttpResponseMessage response = new HttpResponseMessage();
            ApiPool pool = new ApiPool();
            StringBuilder queryStringBuilder = new StringBuilder();


            pool.Client.DefaultRequestHeaders.Add("X-MBX-APIKEY", apiKey);


            queryStringBuilder.Append("symbol=").Append(symbol);
            queryStringBuilder.Append("&orderId=").Append(orderId.ToString());
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            queryStringBuilder.Append("&timestamp=").Append(now);

            string signature = SignatureHelper.Sign(queryStringBuilder.ToString(), apiSecret);
            queryStringBuilder.Append("&signature=").Append(signature);
            string path = @"/api/v3/order?" + queryStringBuilder.ToString();
            response = await pool.Client.DeleteAsync(path);
            CanceledOrder co = new CanceledOrder();
            if (response.IsSuccessStatusCode)
            {
                co = JsonConvert.DeserializeObject<CanceledOrder>(await response.Content.ReadAsStringAsync());

            }
            else
            {
                ErrorMessage er = JsonConvert.DeserializeObject<ErrorMessage>(await response.Content.ReadAsStringAsync());

            }
            return co;
        }

        public async Task<List<OrderPlaced>> GetOrders(string apiSecret, string apiKey)
        {



            HttpResponseMessage response = new HttpResponseMessage();
            ApiPool pool = new ApiPool();
            StringBuilder queryStringBuilder = new StringBuilder();


            pool.Client.DefaultRequestHeaders.Add("X-MBX-APIKEY", apiKey);



            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            queryStringBuilder.Append("timestamp=").Append(now);

            string signature = SignatureHelper.Sign(queryStringBuilder.ToString(), apiSecret);
            queryStringBuilder.Append("&signature=").Append(signature);
            string path = @"/api/v3/openOrders?" + queryStringBuilder.ToString();
            response = await pool.Client.GetAsync(path);
            List<OrderPlaced> or = new List<OrderPlaced>();
            if (response.IsSuccessStatusCode)
            {
                or = JsonConvert.DeserializeObject<List<OrderPlaced>>(await response.Content.ReadAsStringAsync());

            }
            else
            {
                ErrorMessage er = JsonConvert.DeserializeObject<ErrorMessage>(await response.Content.ReadAsStringAsync());

            }
            return or;

        }

        public async Task<Account> GetAccountData(string apiSecret, string apiKey)
        {


            string url = @"https://api.binance.com";
            HttpClient Client = new HttpClient()
            {
                BaseAddress = new Uri(url)
            };
            HttpResponseMessage response = new HttpResponseMessage();
            ApiPool pool = new ApiPool();
            StringBuilder queryStringBuilder = new StringBuilder();


            pool.Client.DefaultRequestHeaders.Add("X-MBX-APIKEY", apiKey);
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            queryStringBuilder.Append("&timestamp=").Append(now);

            string signature = SignatureHelper.Sign(queryStringBuilder.ToString(), apiSecret);
            queryStringBuilder.Append("&signature=").Append(signature);
            string path = @"/api/v3/account?" + queryStringBuilder.ToString();
            response = await pool.Client.GetAsync(path);
            Account a = new Account();
            try
            {
                if (response.IsSuccessStatusCode)
                {

                    a = JsonConvert.DeserializeObject<Account>(await response.Content.ReadAsStringAsync());

                }
                else
                {


                    ErrorMessage er = JsonConvert.DeserializeObject<ErrorMessage>(await response.Content.ReadAsStringAsync());

                }
            }
            catch
            {

            }
            return a;
        }



    }
}
