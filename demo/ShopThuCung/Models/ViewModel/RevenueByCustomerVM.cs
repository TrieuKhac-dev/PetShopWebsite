using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models.ViewModel
{
    public class RevenueByCustomerVM
    {
        public int UserId { get; set; }
        public string UserName { get; set; }
        public int SoDonHang { get; set; }
        public int TongTien { get; set; }
    }

}