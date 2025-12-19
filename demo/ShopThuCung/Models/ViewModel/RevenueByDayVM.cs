using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models.ViewModel
{
    public class RevenueByDayVM
    {
        public DateTime? Ngay { get; set; }
        public int SoHoaDon { get; set; }
        public int TongDoanhThu { get; set; }
    }

}