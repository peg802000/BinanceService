using System;
using System.Collections.Generic;
using System.Text;

namespace BinanceService.Models
{
    // Root myDeserializedClass = JsonConvert.DeserializeObject<Root>(myJsonResponse); 
    public class Order
    {
        public string symbol { get; set; }
        public int orderId { get; set; }
        public string clientOrderId { get; set; }
    }

    public class OrderReport
    {
        public string symbol { get; set; }
        public int orderId { get; set; }
        public int orderListId { get; set; }
        public string clientOrderId { get; set; }
        public object transactTime { get; set; }
        public string price { get; set; }
        public string origQty { get; set; }
        public string executedQty { get; set; }
        public string cummulativeQuoteQty { get; set; }
        public string status { get; set; }
        public string timeInForce { get; set; }
        public string type { get; set; }
        public string side { get; set; }
        public string stopPrice { get; set; }
    }

    public class OcoResponse
    {
        public int orderListId { get; set; }
        public string contingencyType { get; set; }
        public string listStatusType { get; set; }
        public string listOrderStatus { get; set; }
        public string listClientOrderId { get; set; }
        public long transactionTime { get; set; }
        public string symbol { get; set; }
        public List<Order> orders { get; set; }
        public List<OrderReport> orderReports { get; set; }
    }


}
