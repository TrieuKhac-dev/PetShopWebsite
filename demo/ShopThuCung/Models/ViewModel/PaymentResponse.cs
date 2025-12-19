using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models.ViewModel
{
    public class PaymentResponse
    {
        public string code { get; set; }
        public string desc { get; set; }
        public bool success { get; set; }
        public PaymentResponseData data { get; set; }
    }

    public class PaymentResponseData
    {
        public string paymentLinkId { get; set; }
        public int orderCode { get; set; }
        public string status { get; set; }
        public string checkoutUrl { get; set; }
    }

}