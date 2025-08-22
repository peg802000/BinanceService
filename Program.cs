using BinanceService.Models;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;
using System.Web;

namespace BinanceService
{
    class Program
    {
        static void Main(string[] args)
        {



            bool on = Convert.ToBoolean(ConfigurationManager.AppSettings.Get("on"));
            string path = ConfigurationManager.AppSettings.Get("log");
            DateTime now = DateTime.Now;
            int minutes = now.Minute;
            if ((minutes >= 0 && minutes < 5) || (minutes >= 30 && minutes < 35))
            {
                bool done = FillMarketCapitalization().Result;
            }
            GetDataAndInsertMainElement();
            try
            {
                CheckDifferenceAndSendEmail();
                Thread.Sleep(10000);
                Sell();
                DeleteOrders();
                SellOrdersWithoutSell();
                SellRemaining();

            }

            catch (Exception ex)
            {
                using (StreamWriter outputFile = new StreamWriter(Path.Combine(path, "OutputBS.txt"), true))
                {
                    outputFile.WriteLine(DateTime.Now.ToString() + "Real: " + ex.Message);

                }
            }




        }

        private static List<MainElement> GetMainData()
        {
            Task<List<MainElement>> m;
            m = GetSymbols();
            return m.Result;
        }

        private static void CheckDifferenceAndSendEmail()
        {
            decimal dif = Convert.ToDecimal(ConfigurationManager.AppSettings.Get("difference"));
            decimal difSmall = Convert.ToDecimal(ConfigurationManager.AppSettings.Get("differenceSmall"));
            decimal difRise = Convert.ToDecimal(ConfigurationManager.AppSettings.Get("differenceRise"));
            string apiKey = ConfigurationManager.AppSettings.Get("apiKey");
            string apiSecret = ConfigurationManager.AppSettings.Get("apiSecret");
            string emails = ConfigurationManager.AppSettings.Get("emails").ToString();
            int userId = Convert.ToInt16(ConfigurationManager.AppSettings.Get("user"));
            int q = Convert.ToInt16(ConfigurationManager.AppSettings.Get("quantity"));
            string res = GetPriceDifElementsFromDB(dif, apiSecret, apiKey, q, userId);

            string apiKey1 = ConfigurationManager.AppSettings.Get("apiKey1");

            if (apiKey1 != String.Empty)
            {
                string apiSecret1 = ConfigurationManager.AppSettings.Get("apiSecret1");
                int q1 = Convert.ToInt16(ConfigurationManager.AppSettings.Get("quantity1"));
                int userId1 = Convert.ToInt16(ConfigurationManager.AppSettings.Get("user1"));
                string res1 = GetPriceDifElementsFromDB(dif, apiSecret1, apiKey1, q1, userId1);
            }

            /*  if (emails != String.Empty)
              {
                  if (res != String.Empty)
                  {
                      string body = res;
                      SendMail(emails, body, "U padu...");
                  }
              }*/

        }

        private static void SellRemaining()
        {
            string apiKey = ConfigurationManager.AppSettings.Get("apiKey");
            string apiSecret = ConfigurationManager.AppSettings.Get("apiSecret");
            int userId = Convert.ToInt16(ConfigurationManager.AppSettings.Get("user"));
            string path = ConfigurationManager.AppSettings.Get("log");
            string connectionString = ConfigurationManager.AppSettings.Get("DB");

            SellRemainingOfPartiallyBoughtForUser(apiKey, apiSecret, connectionString, userId, path);

            string apiKey1 = ConfigurationManager.AppSettings.Get("apiKey1");
            if (apiKey1 != String.Empty)
            {
                string apiSecret1 = ConfigurationManager.AppSettings.Get("apiSecret1");
                int userId1 = Convert.ToInt16(ConfigurationManager.AppSettings.Get("user1"));
                SellRemainingOfPartiallyBoughtForUser(apiKey1, apiSecret1, connectionString, userId1, path);
            }
        }


        private static void Sell()
        {
            string apiKey = ConfigurationManager.AppSettings.Get("apiKey");
            string apiSecret = ConfigurationManager.AppSettings.Get("apiSecret");
            int userId = Convert.ToInt16(ConfigurationManager.AppSettings.Get("user"));

            SellForUser(apiKey, apiSecret, userId);

            string apiKey1 = ConfigurationManager.AppSettings.Get("apiKey1");
            if (apiKey1 != String.Empty)
            {
                string apiSecret1 = ConfigurationManager.AppSettings.Get("apiSecret1");
                int userId1 = Convert.ToInt16(ConfigurationManager.AppSettings.Get("user1"));
                SellForUser(apiKey1, apiSecret1, userId1);
            }
        }

        private static void SellForUser(string apiKey, string apiSecret, int userId)
        {
            string connectionString = ConfigurationManager.AppSettings.Get("DB");
            List<ActiveOrder> aol = new List<ActiveOrder>();
            aol = GetActiveOrders(userId);


            foreach (ActiveOrder ao in aol)
            {
                bool r = SellOco(apiKey, apiSecret, ao);
                if (r == true)
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();

                        SqlCommand cmd = new SqlCommand("sp_UpdateCreatedOrder", conn);
                        // 2. set the command object so it knows to execute a stored procedure
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = ao.Id;
                        cmd.ExecuteNonQuery();
                        conn.Close();
                    }
                }
            }
        }

        private static void SellRemainingOfPartiallyBoughtForUser(string apiKey, string apiSecret, string connectionString, int userId, string path)
        {
            BinanceApiBuyer bab = new BinanceApiBuyer();
            FreeAssets fa = bab.GetAccountInfo(apiSecret, apiKey).Result;
            bool found = false;
            if (fa.balances.Count > 0)
            {
                found = true;
            }
            if (found)
            {
                List<RemainingOrder> ros = new List<RemainingOrder>();
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    SqlCommand cmd = new SqlCommand("sp_GetPartiallyUnsoldOrders", conn);
                    // 2. set the command object so it knows to execute a stored procedure
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("@userId", SqlDbType.Int).Value = userId;
                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        // iterate through results, printing each to console
                        while (rdr.Read())
                        {
                            RemainingOrder ro = new RemainingOrder();
                            ro.Symbol = Convert.ToString(rdr["symbol"]).Replace("USDT", "");
                            ro.Price = Convert.ToDecimal(rdr["listedPrice"]);
                            ro.StepSize = Convert.ToString(rdr["stepSize"]);
                            ros.Add(ro);
                        }
                    }
                }
                foreach (BalanceAssets b in fa.balances)
                {
                    if (Convert.ToDecimal(b.free) > 0 && b.asset != "BNB" && b.asset != "USDT")
                    {


                        foreach (RemainingOrder ro in ros)
                        {
                            if (b.asset == ro.Symbol)
                            {

                                BinanceApiBuyer bab1 = new BinanceApiBuyer();

                                decimal q = Convert.ToDecimal(Math.Floor((Convert.ToDouble(b.free) / Convert.ToDouble(ro.StepSize))) * Convert.ToDouble(ro.StepSize));
                                bool r = bab1.Buy(apiSecret, apiKey, b.asset + "USDT", q, ro.Price, "SELL", "LIMIT", "GTC", path).Result;
                            }
                        }
                    }



                }
            }
        }

        private static void SellOrdersWithoutSell()
        {

            string path = ConfigurationManager.AppSettings.Get("log");
            string apiKey = ConfigurationManager.AppSettings.Get("apiKey");
            string apiSecret = ConfigurationManager.AppSettings.Get("apiSecret");
            int userId = Convert.ToInt16(ConfigurationManager.AppSettings.Get("user"));
            string connectionString = ConfigurationManager.AppSettings.Get("DB");

            SellOrdersWithoutSellForUser(apiKey, apiSecret, connectionString, path, userId);

            string apiKey1 = ConfigurationManager.AppSettings.Get("apiKey1");
            if (apiKey1 != String.Empty)
            {
                string apiSecret1 = ConfigurationManager.AppSettings.Get("apiSecret1");
                int userId1 = Convert.ToInt16(ConfigurationManager.AppSettings.Get("user1"));
                SellOrdersWithoutSellForUser(apiKey1, apiSecret1, connectionString, path, userId1);
            }
        }

        private static void SellOrdersWithoutSellForUser(string apiKey, string apiSecret, string connectionString, string path, int userId)
        {
            List<OrderWithoutSell> owss = new List<OrderWithoutSell>();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                SqlCommand cmd = new SqlCommand("sp_GetActiveOrdersWithoutSell", conn);
                // 2. set the command object so it knows to execute a stored procedure
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@userId", SqlDbType.Int).Value = userId;
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    // iterate through results, printing each to console
                    while (rdr.Read())
                    {
                        OrderWithoutSell ows = new OrderWithoutSell();

                        ows.Symbol = Convert.ToString(rdr["symbol"]);
                        ows.ListedPrice = Convert.ToDecimal(rdr["listedPrice"]);
                        ows.Quantity = Convert.ToDecimal(rdr["quantity"]);
                        ows.Id = Convert.ToInt32(rdr["id"]);
                    }

                }
                conn.Close();
            }

            foreach (OrderWithoutSell o in owss)
            {
                BinanceApiBuyer bab = new BinanceApiBuyer();
                bool r = bab.Buy(apiSecret, apiKey, o.Symbol, o.Quantity, o.ListedPrice, "SELL", "LIMIT", "GTC", path).Result;
                if (r == true)
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();

                        SqlCommand cmd = new SqlCommand("sp_UpdateCreatedOrder", conn);
                        // 2. set the command object so it knows to execute a stored procedure
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = o.Id;
                        cmd.ExecuteNonQuery();
                        conn.Close();
                    }
                }
            }
        }

        private static void DeleteOrders()
        {

            string connectionString = ConfigurationManager.AppSettings.Get("DB");
            string apiKey = ConfigurationManager.AppSettings.Get("apiKey");
            string apiSecret = ConfigurationManager.AppSettings.Get("apiSecret");
            DeleteOldOrders(apiKey, apiSecret, connectionString);
            string apiKey1 = ConfigurationManager.AppSettings.Get("apiKey1");
            if (apiKey1 != String.Empty)
            {
                string apiSecret1 = ConfigurationManager.AppSettings.Get("apiSecret1");
                DeleteOldOrders(apiKey1, apiSecret1, connectionString);
            }
        }

        private static void DeleteOldOrders(string apiKey, string apiSecret, string connectionString)
        {
            BinanceApiBuyer bab = new BinanceApiBuyer();
            List<OrderPlaced> orders = bab.GetOrders(apiSecret, apiKey).Result;

            foreach (OrderPlaced o in orders)
            {
                DateTime timePlaced = BinanceTimeStampToUtcDateTime(o.time);
                DateTime now = DateTime.Now;
                TimeSpan ts = now - timePlaced;
                if (ts.TotalMinutes > 5)
                {
                    if (o.side == "BUY")
                    {
                        CanceledOrder co = bab.DeleteOrder(apiSecret, apiKey, o.symbol, o.orderId).Result;
                    }
                }
                try
                {
                    if (o.side == "SELL")
                    {
                        string path = ConfigurationManager.AppSettings.Get("log");
                        using (SqlConnection conn = new SqlConnection(connectionString))
                        {
                            conn.Open();

                            SqlCommand cmd = new SqlCommand("sp_GetCurrentAndBottomForCurrency", conn);
                            // 2. set the command object so it knows to execute a stored procedure
                            cmd.CommandType = CommandType.StoredProcedure;
                            cmd.Parameters.Add("@symbol", SqlDbType.VarChar).Value = o.symbol;
                            decimal cPrice = 0;
                            decimal bPrice = 0;
                            using (SqlDataReader rdr = cmd.ExecuteReader())
                            {
                                // iterate through results, printing each to console
                                while (rdr.Read())
                                {

                                    cPrice = Convert.ToDecimal(rdr["currentPrice"]);
                                    bPrice = Convert.ToDecimal(rdr["bottomPrice"]);
                                }

                            }
                            conn.Close();
                            if (cPrice < bPrice)
                            {
                                CanceledOrder co = bab.DeleteOrder(apiSecret, apiKey, o.symbol, o.orderId).Result;


                                bool r = bab.Buy(apiSecret, apiKey, o.symbol, Convert.ToDecimal(o.origQty), cPrice, "SELL", "LIMIT", "GTC", path).Result;

                            }
                        }

                        /*using (SqlConnection conn = new SqlConnection(connectionString))
                        {
                            conn.Open();

                            SqlCommand cmd = new SqlCommand("sp_GetEmaData", conn);
                            // 2. set the command object so it knows to execute a stored procedure
                            cmd.CommandType = CommandType.StoredProcedure;
                            cmd.Parameters.Add("@symbol", SqlDbType.VarChar).Value = o.symbol;
                            using (SqlDataReader rdr = cmd.ExecuteReader())
                            {
                                // iterate through results, printing each to console
                                while (rdr.Read())
                                {
                                    OrderEma oe = new OrderEma();
                                    oe.Price = Convert.ToDecimal(rdr["priceNow"]);
                                    oe.EmaDifference = Convert.ToDecimal(rdr["emaDifference"]); BinanceApiBuyer bab1 = new BinanceApiBuyer();
                                    if (oe.EmaDifference < 0)
                                    {
                                        BinanceApiBuyer bab2 = new BinanceApiBuyer();
                                        CanceledOrder co = bab.DeleteOrder(apiSecret, apiKey, o.symbol, o.orderId).Result;
                                        bool r = bab2.Buy(apiSecret, apiKey, o.symbol, Convert.ToDecimal(o.origQty), oe.Price, "SELL", "LIMIT", "GTC", path).Result;
                                    }
                                }
                            }
                        }*/



                    }

                }
                catch
                {

                }

            }
        }
        private static DateTime BinanceTimeStampToUtcDateTime(double binanceTimeStamp)
        {
            // Binance timestamp is milliseconds past epoch
            var epoch = new DateTime(1970, 1, 1, 0, 0, 0, 0, System.DateTimeKind.Utc);
            epoch = epoch.AddHours(1);
            return epoch.AddMilliseconds(binanceTimeStamp);
        }

        private static List<ActiveOrder> GetActiveOrders(int userId)
        {
            List<ActiveOrder> aol = new List<ActiveOrder>();
            string connectionString = ConfigurationManager.AppSettings.Get("DB");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                SqlCommand cmd = new SqlCommand("sp_NonExecutedOrders", conn);
                // 2. set the command object so it knows to execute a stored procedure
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@userId", SqlDbType.Int).Value = userId;
                // 3. add parameter to command, which will be passed to the stored procedure


                // execute the command
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    // iterate through results, printing each to console
                    while (rdr.Read())
                    {
                        ActiveOrder ao = new ActiveOrder();
                        ao.Id = Convert.ToInt16(rdr["id"]);
                        ao.Symbol = rdr["symbol"].ToString();
                        ao.Price = Convert.ToDecimal(rdr["price"]);
                        ao.SellLimit = Convert.ToDecimal(rdr["sellLimit"]);
                        ao.SellPrice = Convert.ToDecimal(rdr["sellPrice"]);
                        ao.SellStopLimit = Convert.ToDecimal(rdr["sellStopLimit"]);
                        ao.Quantity = Convert.ToDecimal(rdr["quantity"]);
                        ao.Timestamp = Convert.ToDateTime(rdr["timestamp"]);
                        ao.StepSize = rdr["stepSize"].ToString();
                        aol.Add(ao);

                    }
                }
                conn.Close();
            }
            return aol;
        }



        private static string GetPriceDifElementsFromDB(decimal difFall, string apiSecret, string apiKey, int q, int userId)
        {

            bool on = Convert.ToBoolean(ConfigurationManager.AppSettings.Get("on"));
            decimal sell = Convert.ToDecimal(ConfigurationManager.AppSettings.Get("price"));
            decimal emaFactor = Convert.ToDecimal(ConfigurationManager.AppSettings.Get("emaFactor"));
            decimal emaRise = Convert.ToDecimal(ConfigurationManager.AppSettings.Get("emaRise"));
            decimal emaFactorDifference = Convert.ToDecimal(ConfigurationManager.AppSettings.Get("emaFactorDifference"));
            List<PriceDifElement> pFall = new List<PriceDifElement>();
            List<PriceDifElement> pFallEma = new List<PriceDifElement>();
            string result = String.Empty;

            string connectionString = ConfigurationManager.AppSettings.Get("DB");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // 1.  create a command object identifying the stored procedure
                SqlCommand cmd = new SqlCommand("sp_GetPriceDifferenceData", conn);
                cmd.Parameters.Add("@timeInSeconds", SqlDbType.Int).Value = 600;
                cmd.Parameters.Add("@timeInSecondsHistory", SqlDbType.Int).Value = 1500;
                // 2. set the command object so it knows to execute a stored procedure
                cmd.CommandType = CommandType.StoredProcedure;

                // 3. add parameter to command, which will be passed to the stored procedure


                // execute the command
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    // iterate through results, printing each to console
                    while (rdr.Read())
                    {
                        PriceDifElement pe = new PriceDifElement();
                        pe.HistoryPrice = Convert.ToDecimal(rdr["pricePrevious"]).ToString();
                        pe.StartPrice = Convert.ToDecimal(rdr["pricePreviousHistory"]).ToString();
                        pe.Price = Convert.ToDecimal(rdr["priceNow"]).ToString();
                        pe.Difference = Convert.ToDecimal(rdr["perc"]);
                        pe.Symbol = rdr["symbol"].ToString().Replace("USDT", "");
                        pe.EmaDifference = Convert.ToDecimal(rdr["emaDifference"]);
                        pe.Ema = Convert.ToDecimal(rdr["ema"]);
                        pe.EmaFactor = Convert.ToDecimal(rdr["emaFactor"]);
                        pe.EmaFactorHistory = Convert.ToDecimal(rdr["emaFactorHistory"]);

                        pe.StepSize = rdr["stepSize"].ToString();


                        double sp = Convert.ToDouble(Convert.ToDouble(pe.Price) / Convert.ToDouble(pe.EmaDifference));
                        //if (pe.EmaDifference > 0 && sp <= emaFactorDifference)
                        //{
                        if (pe.Difference <= (-1) * difFall)
                        {
                            result += pe.Symbol + "; " + pe.Difference + "%\n";
                            pFall.Add(pe);
                        }
                        // }
                        if (sp <= Convert.ToDouble(emaFactor) && (pe.EmaFactor > pe.EmaFactorHistory && pe.EmaDifference > 0) && pe.Difference < 0)
                        {
                            result += pe.Symbol + "; " + pe.Difference + "%\n";
                            pFallEma.Add(pe);
                        }

                    }
                }
                conn.Close();
            }


            bool sw = false;
            using (SqlConnection conn = new SqlConnection(connectionString))
            {

                conn.Open();

                SqlCommand cmd = new SqlCommand("sp_GetSwitchValue", conn);

                cmd.CommandType = CommandType.StoredProcedure;
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    // iterate through results, printing each to console
                    while (rdr.Read())
                    {
                        sw = Convert.ToBoolean(rdr["on"]);


                    }
                }

                conn.Close();
            }
            if (on)
            {
                if (sw)
                {


                    foreach (PriceDifElement p in pFall)
                    {

                        decimal price = Convert.ToDecimal(p.Price);
                        decimal quantity = Convert.ToDecimal(Math.Round(Convert.ToDouble(q / Convert.ToDouble(price)), 2));

                        int count = BitConverter.GetBytes(decimal.GetBits(price)[3])[2];

                        decimal stopLimit = Convert.ToDecimal(ConfigurationManager.AppSettings.Get("stopLimit"));
                        decimal bottomPriceFactor = Convert.ToDecimal(ConfigurationManager.AppSettings.Get("bottomPriceFactor"));
                        decimal stop = Convert.ToDecimal(ConfigurationManager.AppSettings.Get("stop"));
                        decimal stopPrice = Convert.ToDecimal(Math.Round(Convert.ToDouble(Convert.ToDouble(price) * (1 - Convert.ToDouble(stopLimit) / 100.0)), count));
                        decimal stopLimitPrice = Convert.ToDecimal(Math.Round(Convert.ToDouble(Convert.ToDouble(price) * (1 - Convert.ToDouble(stop) / 100.0)), count));
                        decimal sellPrice = Convert.ToDecimal(Math.Round(Convert.ToDouble(Convert.ToDouble(price) * (1 + Convert.ToDouble(sell) / 100.0)), count));
                        decimal bottomPrice = Convert.ToDecimal(Math.Round(Convert.ToDouble(Convert.ToDouble(price) * Convert.ToDouble(bottomPriceFactor)), count));
                        quantity = Convert.ToDecimal(Math.Round((Convert.ToDouble(quantity) / Convert.ToDouble(p.StepSize)), 0) * Convert.ToDouble(p.StepSize));
                        bool r = PlaceOrder(p.Symbol + "USDT", price, apiKey, apiSecret, quantity);

                        if (r)
                        {
                            using (SqlConnection conn = new SqlConnection(connectionString))
                            {
                                conn.Open();

                                // 1.  create a command object identifying the stored procedure
                                SqlCommand cmd = new SqlCommand("sp_OrdersInsert", conn);
                                cmd.Parameters.Add("@symbol", SqlDbType.VarChar).Value = p.Symbol + "USDT";
                                cmd.Parameters.Add("@price", SqlDbType.Float).Value = price;
                                cmd.Parameters.Add("@sellPrice", SqlDbType.Float).Value = sellPrice;
                                cmd.Parameters.Add("@sellLimit", SqlDbType.Float).Value = stopLimitPrice;
                                cmd.Parameters.Add("@sellStopLimit", SqlDbType.Float).Value = stopPrice;
                                cmd.Parameters.Add("@quantity", SqlDbType.Float).Value = quantity;
                                cmd.Parameters.Add("@userId", SqlDbType.Int).Value = userId;
                                cmd.Parameters.Add("@bottomPrice", SqlDbType.Float).Value = bottomPrice;
                                cmd.Parameters.Add("@emaFactor", SqlDbType.Float).Value = 0.0;
                                cmd.Parameters.Add("@emaValue", SqlDbType.Float).Value = p.Ema;
                                cmd.Parameters.Add("@priceDif", SqlDbType.Float).Value = p.Difference;
                                cmd.Parameters.Add("@emaCurrent", SqlDbType.Float).Value = 100.0 * (Convert.ToDouble(p.Price) - Convert.ToDouble(p.Ema)) / Convert.ToDouble(p.Price);
                                // 2. set the command object so it knows to execute a stored procedure
                                cmd.CommandType = CommandType.StoredProcedure;
                                cmd.ExecuteNonQuery();
                                // 3. add parameter to command, which will be passed to the stored procedure

                                conn.Close();
                            }
                        }
                    }
                }
                List<UnsoldOrders> los = GetOrders(connectionString, userId);

                if (false)
                {
                    foreach (PriceDifElement p in pFallEma)
                    {
                        bool found = false;
                        foreach (UnsoldOrders o in los)
                        {
                            if (o.Symbol == p.Symbol + "USDT")
                                found = true;
                        }
                        if (!found)
                        {

                            decimal price = Convert.ToDecimal(p.Price);
                            decimal quantity = Convert.ToDecimal(Math.Round(Convert.ToDouble(q / Convert.ToDouble(price)), 2));

                            int count = BitConverter.GetBytes(decimal.GetBits(price)[3])[2];

                            decimal stopLimit = Convert.ToDecimal(ConfigurationManager.AppSettings.Get("stopLimit"));
                            decimal bottomPriceFactor = Convert.ToDecimal(ConfigurationManager.AppSettings.Get("bottomPriceFactor"));
                            decimal stop = Convert.ToDecimal(ConfigurationManager.AppSettings.Get("stop"));
                            decimal stopPrice = Convert.ToDecimal(Math.Round(Convert.ToDouble(Convert.ToDouble(price) * (1 - Convert.ToDouble(stopLimit) / 100.0)), count));
                            decimal stopLimitPrice = Convert.ToDecimal(Math.Round(Convert.ToDouble(Convert.ToDouble(price) * (1 - Convert.ToDouble(stop) / 100.0)), count));
                            decimal sellPrice = Convert.ToDecimal(Math.Round(Convert.ToDouble(Convert.ToDouble(price) * (1 + Convert.ToDouble(emaRise) / 100.0)), count));
                            decimal bottomPrice = Convert.ToDecimal(Math.Round(Convert.ToDouble(Convert.ToDouble(price) * Convert.ToDouble(bottomPriceFactor)), count));
                            quantity = Convert.ToDecimal(Math.Round((Convert.ToDouble(quantity) / Convert.ToDouble(p.StepSize)), 0) * Convert.ToDouble(p.StepSize));
                            bool r = PlaceOrder(p.Symbol + "USDT", price, apiKey, apiSecret, quantity);

                            if (r)
                            {
                                using (SqlConnection conn = new SqlConnection(connectionString))
                                {
                                    conn.Open();

                                    // 1.  create a command object identifying the stored procedure
                                    SqlCommand cmd = new SqlCommand("sp_OrdersInsert", conn);
                                    cmd.Parameters.Add("@symbol", SqlDbType.VarChar).Value = p.Symbol + "USDT";
                                    cmd.Parameters.Add("@price", SqlDbType.Float).Value = price;
                                    cmd.Parameters.Add("@sellPrice", SqlDbType.Float).Value = sellPrice;
                                    cmd.Parameters.Add("@sellLimit", SqlDbType.Float).Value = stopLimitPrice;
                                    cmd.Parameters.Add("@sellStopLimit", SqlDbType.Float).Value = stopPrice;
                                    cmd.Parameters.Add("@quantity", SqlDbType.Float).Value = quantity;
                                    cmd.Parameters.Add("@userId", SqlDbType.Int).Value = userId;
                                    cmd.Parameters.Add("@bottomPrice", SqlDbType.Float).Value = bottomPrice;
                                    cmd.Parameters.Add("@emaFactor", SqlDbType.Float).Value = 0.0;
                                    cmd.Parameters.Add("@emaValue", SqlDbType.Float).Value = p.Ema;
                                    cmd.Parameters.Add("@priceDif", SqlDbType.Float).Value = p.Difference;
                                    cmd.Parameters.Add("@emaCurrent", SqlDbType.Float).Value = 100.0 * (Convert.ToDouble(p.Price) - Convert.ToDouble(p.Ema)) / Convert.ToDouble(p.Price);

                                    cmd.CommandType = CommandType.StoredProcedure;
                                    cmd.ExecuteNonQuery();
                                    // 3. add parameter to command, which will be passed to the stored procedure

                                    conn.Close();
                                }
                            }
                        }
                    }

                }

            }

            return result;

        }

        private static List<UnsoldOrders> GetOrders(string connectionString, int userId)
        {
            List<UnsoldOrders> los = new List<UnsoldOrders>();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                SqlCommand cmd = new SqlCommand("sp_GetOrder", conn);
                // 2. set the command object so it knows to execute a stored procedure
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@userId", SqlDbType.Int).Value = userId;
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    // iterate through results, printing each to console
                    while (rdr.Read())
                    {
                        UnsoldOrders uo = new UnsoldOrders();
                        uo.Id = Convert.ToInt32(rdr["id"]);
                        uo.Symbol = Convert.ToString(rdr["symbol"]);
                        uo.IsOnLimit = Convert.ToBoolean(rdr["isOnStopLimit"]);
                        uo.SellPrice = Convert.ToDecimal(rdr["sellPrice"]);
                        uo.SellLimit = Convert.ToDecimal(rdr["sellLimit"]);
                        uo.SellStopLimit = Convert.ToDecimal(rdr["sellStopLimit"]);
                        uo.ListedPrice = Convert.ToDecimal(rdr["listedPrice"]);
                        uo.Price = Convert.ToDecimal(rdr["price"]);
                        los.Add(uo);
                    }
                }
                conn.Close();
            }
            return los;
        }

        private static bool PlaceOrder(string symbol, decimal price, string apiKey, string apiSecret, decimal quantity)
        {

            BinanceApiBuyer bab = new BinanceApiBuyer();
            string path = ConfigurationManager.AppSettings.Get("log");
            bool r = bab.Buy(apiSecret, apiKey, symbol, quantity, price, "BUY", "LIMIT", "GTC", path).Result;
            return r;
        }

        private static bool SellOco(string apiKey, string apiSecret, ActiveOrder ao)
        {

            BinanceApiBuyer bab = new BinanceApiBuyer();


            Account a = bab.GetAccountData(apiSecret, apiKey).Result;
            foreach (Balance b in a.balances)
            {
                if (b.asset == ao.Symbol.Replace("USDT", ""))
                {
                    ao.Quantity = Convert.ToDecimal(b.free);

                    ao.Quantity = Convert.ToDecimal(Math.Floor((Convert.ToDouble(ao.Quantity) / Convert.ToDouble(ao.StepSize))) * Convert.ToDouble(ao.StepSize));
                }
            }

            string path = ConfigurationManager.AppSettings.Get("log");

            bool r = bab.Oco(apiSecret, apiKey, ao.Symbol, ao.Quantity, ao.SellPrice, "SELL", "GTC", ao.SellStopLimit, ao.SellLimit, path).Result;
            return r;
        }


        private static void SendMail(string to, string body, string subject)
        {
            SmtpClient client = new SmtpClient();
            client.DeliveryMethod = SmtpDeliveryMethod.Network;
            client.EnableSsl = true;
            client.Host = ConfigurationManager.AppSettings.Get("smtp").ToString();
            client.Port = Convert.ToInt32(ConfigurationManager.AppSettings.Get("port"));
            client.UseDefaultCredentials = false;

            // setup Smtp authentication
            System.Net.NetworkCredential credentials =
                new System.Net.NetworkCredential(ConfigurationManager.AppSettings.Get("sender").ToString(), ConfigurationManager.AppSettings.Get("password").ToString());
            client.Credentials = credentials;

            MailMessage msg = new MailMessage();
            msg.From = new MailAddress(ConfigurationManager.AppSettings.Get("sender").ToString());

            string[] receivers = to.Split(';');

            foreach (string receiver in receivers)

            {

                msg.To.Add(new MailAddress(receiver));
            }


            msg.Subject = subject;
            msg.IsBodyHtml = false;
            msg.Body = body;
            try
            {
                client.Send(msg);
            }
            catch (Exception ex)
            {
            }

        }

        private static void GetDataAndInsertMainElement()
        {
            List<MainElement> m = GetMainData();
            InsertImport();

            foreach (MainElement me in m)
            {

                InsertMainElement(me.Symbol, Convert.ToDouble(me.ListedPrice), me.StepSize);

            }
            UpdateImportTableStatus();
        }

        private static async Task<bool> FillMarketCapitalization()
        {

            HttpResponseMessage response = new HttpResponseMessage();
            ApiPoolCoinMarketCap pool = new ApiPoolCoinMarketCap();
            string apiKey = ConfigurationManager.AppSettings.Get("apiKeyMarketCap").ToString();
            pool.Client.DefaultRequestHeaders.Add("X-CMC_PRO_API_KEY", apiKey);
            response = await pool.Client.GetAsync("/v1/global-metrics/quotes/latest");

            MarketCapitalizaton m = JsonConvert.DeserializeObject<MarketCapitalizaton>(await response.Content.ReadAsStringAsync());

            string connectionString = ConfigurationManager.AppSettings.Get("DB");
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_insertIntoMarketCapitalization", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@value", SqlDbType.Float).Value = m.data.quote.USD.total_market_cap;

                    con.Open();
                    cmd.ExecuteNonQuery();
                    con.Close();
                }
            }


            return true;
        }

        private static async Task<List<MainElement>> GetSymbols()
        {
            List<MainElement> m = new List<MainElement>();
            string url = @"https://api.binance.com";
            HttpClient Client = new HttpClient()
            {
                BaseAddress = new Uri(url)
            };
            HttpResponseMessage response = new HttpResponseMessage();
            ApiPool pool = new ApiPool();

            response = await pool.Client.GetAsync("/api/v3/exchangeInfo");
            ExchangeInfo ei = JsonConvert.DeserializeObject<ExchangeInfo>(await response.Content.ReadAsStringAsync());
            foreach (Symbol s in ei.symbols)
            {
                bool isStable = false;
                if (s.symbol.StartsWith("SUSD") || s.symbol.StartsWith("EUR") || s.symbol.StartsWith("BUSD") || s.symbol.StartsWith("USDC") || s.symbol.StartsWith("TUSD") || s.symbol.StartsWith("USDP") || s.symbol.StartsWith("GBP"))
                {
                    isStable = true;
                }
                if (s.symbol.EndsWith("USDT") && s.isSpotTradingAllowed && s.status == "TRADING" && !isStable)
                {
                    string u = @"/api/v3/ticker/24hr?symbol=" + s.symbol;
                    HttpResponseMessage responseSymbol = new HttpResponseMessage();

                    responseSymbol = await pool.Client.GetAsync(u);
                    Volume24h v = JsonConvert.DeserializeObject<Volume24h>(await responseSymbol.Content.ReadAsStringAsync());
                    MainElement me = new MainElement();
                    me.Volume = v.volume;
                    me.ListedPrice = v.lastPrice;
                    me.Symbol = s.symbol;
                    foreach (Filter f in s.filters)
                    {
                        if (f.filterType == "LOT_SIZE")
                            me.StepSize = f.stepSize;
                    }
                    m.Add(me);
                }

            }
            m.Sort((x, y) => x.Difference.CompareTo(y.Difference));
            m.Reverse();

            return m;
        }

        private static void InsertMainElement(string symbol, double listedPrice, string stepSize)
        {

            string connectionString = ConfigurationManager.AppSettings.Get("DB");
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_InsertIntoMainElement", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@symbol", SqlDbType.VarChar).Value = symbol;
                    cmd.Parameters.Add("@listedPrice", SqlDbType.Float).Value = listedPrice;
                    cmd.Parameters.Add("@stepSize", SqlDbType.Float).Value = stepSize;

                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static void InsertImport()
        {

            string connectionString = ConfigurationManager.AppSettings.Get("DB");
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("[sp_InsertIntoImport]", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;



                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
        }
        private static void UpdateImportTableStatus()
        {
            string connectionString = ConfigurationManager.AppSettings.Get("DB");
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_UpdateValidImportId", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    con.Open();
                    cmd.ExecuteNonQuery();
                    con.Close();
                }
            }

        }

        private static async Task<string> Spot(BinanceServiceHelper binanceService)
        {
            /// Klines
            /* using (var response = binanceService.SendPublicAsync("/api/v3/klines", HttpMethod.Get, new Dictionary<string, object> {
                 { "symbol", "BTCUSDT" },
                 { "interval", "1d"}
             }))
             {
                 Console.WriteLine(await response);
             };*/

            /// Account Information
            /*  using (var response = binanceService.SendSignedAsync("/api/v3/account", HttpMethod.Get))
              {
                  Console.WriteLine(await response);
              };

              /// Place order
              using (var response = binanceService.SendSignedAsync("/api/v3/order", HttpMethod.Post, new Dictionary<string, object> {
                  {"symbol", "BNBUSDT" },
                  {"side", "BUY" },
                  {"type", "LIMIT" },
                  {"timeInForce", "GTC" },
                  {"quantity", 1 },
                  {"price", 200 }
              }))
              {
                  Console.WriteLine(await response);
              };

              /// User Universal Transfer
              using (var response = binanceService.SendSignedAsync("/sapi/v1/asset/transfer", HttpMethod.Post, new Dictionary<string, object> {
                  { "type", "MAIN_MARGIN" },
                  { "asset", "USDT" },
                  { "amount", 0.1 }
              }))
              {
                  Console.WriteLine(await response);
              };*/

            /// New Future Account Transfer (FUTURES)
            /*  using (var response = binanceService.SendSignedAsync("/sapi/v1/futures/transfer", HttpMethod.Post, new Dictionary<string, object> {
                  { "asset", "USDT" },
                  { "amount", 0.01 },
                  { "type", 2 }
              }))
              {*/
            var response = await binanceService.SendSignedAsync("/sapi/v1/futures/transfer", HttpMethod.Post, new Dictionary<string, object> {
                { "asset", "USDT" },
                { "amount", 0.01 },
                { "type", 2 } });
            //Console.WriteLine(await response);
            return response;
        }

        private static async Task Futures(BinanceServiceHelper binanceService)
        {
            /// Klines
            using (var response = binanceService.SendPublicAsync("/fapi/v1/klines", HttpMethod.Get, new Dictionary<string, object> {
                { "symbol", "BTCUSDT" },
                { "interval", "1d"}
            }))
            {
                Console.WriteLine(await response);
            };

            /// Get Account Information
            using (var response = binanceService.SendSignedAsync("/fapi/v2/account", HttpMethod.Get))
            {
                Console.WriteLine(await response);
            };

            /// Placed Order
            using (var response = binanceService.SendSignedAsync("/fapi/v1/order", HttpMethod.Post, new Dictionary<string, object> {
                { "symbol", "BNBUSDT" },
                { "side", "BUY" },
                { "type", "LIMIT" },
                { "timeInForce", "GTC" },
                { "quantity", 1 },
                { "price", 15 }
            }))
            {
                Console.WriteLine(await response);
            };

            /// Placed Batched Orders
            using (var response = binanceService.SendSignedAsync("/fapi/v1/batchOrders", HttpMethod.Post, new Dictionary<string, object> {
                { "batchOrders", new object[] {
                    new {
                        symbol = "BNBUSDT",
                        side = "BUY",
                        type = "STOP",
                        quantity = 1,
                        price = 9000,
                        timeInForce = "GTC",
                        stopPrice = 9100
                    },
                    new {
                        symbol = "BNBUSDT",
                        side = "BUY",
                        type = "LIMIT",
                        quantity = 1,
                        price = 15,
                        timeInForce = "GTC"
                    }}
                }
            }))
            {
                Console.WriteLine(await response);
            };
        }

        private static async Task DeliveryFutures(BinanceServiceHelper binanceService)
        {
            /// Server Time
            using (var response = binanceService.SendPublicAsync("/dapi/v1/time", HttpMethod.Get))
            {
                Console.WriteLine(await response);
            };

            /// Account Information
            using (var response = binanceService.SendSignedAsync("/dapi/v1/account", HttpMethod.Get))
            {
                Console.WriteLine(await response);
            };

            /// Place Order
            using (var response = binanceService.SendSignedAsync("/dapi/v1/order", HttpMethod.Post, new Dictionary<string, object> {
                { "symbol", "BTCUSD_200925" },
                { "side", "BUY" },
                { "type", "LIMIT" },
                { "timeInForce", "GTC" },
                { "quantity", 1 },
                { "price", 9000 }
            }))
            {
                Console.WriteLine(await response);
            };

            /// Placed Batched Orders
            using (var response = binanceService.SendSignedAsync("/dapi/v1/batchOrders", HttpMethod.Post, new Dictionary<string, object> {
                { "batchOrders", new object[] {
                    new {
                        symbol = "BTCUSD_200925",
                        side = "BUY",
                        type = "LIMIT",
                        timeInForce = "GTC",
                        quantity = 1,
                        price = 9000
                    },
                    new {
                        symbol = "BTCUSD_200925",
                        side = "BUY",
                        type = "LIMIT",
                        timeInForce = "GTC",
                        quantity = 1,
                        price = 9000
                    }}
                }
            }))
            {
                Console.WriteLine(await response);
            };
        }

        private static void Signature(string apiSecret)
        {
            // Basic 
            Dictionary<string, object> basicParameters = new Dictionary<string, object> {
                { "timestamp", 1578963600000 }
            };

            string basicQueryString = BuildQueryString(basicParameters);
            Console.WriteLine(basicQueryString);
            string basicSignature = SignatureHelper.Sign(basicQueryString, apiSecret);
            Console.WriteLine(basicSignature);

            // Complex
            Dictionary<string, object> complexParameters = new Dictionary<string, object> {
                { "symbol", "LTCBTC" },
                { "side", "BUY" },
                { "type", "LIMIT" },
                { "timeInForce", "GTC" },
                { "quantity", 1 },
                { "price", 0.1 },
                { "recvWindow", 5000 },
                { "timestamp", 1499827319559 },
            };

            string complexQueryString = BuildQueryString(complexParameters);
            Console.WriteLine(complexQueryString);
            string complexSignature = SignatureHelper.Sign(complexQueryString, apiSecret);
            Console.WriteLine(complexSignature);
        }

        /// <summary>Builds a URL encoded query string for the given parameters.</summary>
        private static string BuildQueryString(Dictionary<string, object> queryParameters)
        {
            return string.Join("&", queryParameters.Select(kvp =>
                string.Format("{0}={1}", kvp.Key, HttpUtility.UrlEncode(kvp.Value.ToString()))));
        }
    }
}
