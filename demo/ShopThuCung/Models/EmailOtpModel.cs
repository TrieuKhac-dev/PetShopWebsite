using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models
{
    public class EmailOtpModel
    {
        public string OtpCode { get; set; }
        public DateTime ExpireTime { get; set; }
    }
}