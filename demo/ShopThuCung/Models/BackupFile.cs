using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models
{
    public class BackupFile
    {
        public string FileName { get; set; }
        public double SizeMB { get; set; }
        public DateTime Created { get; set; }
    }
}