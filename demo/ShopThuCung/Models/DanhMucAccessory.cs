using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web;
using ShopThuCung.Models.ViewModel;

namespace ShopThuCung.Models
{
    [Table("DanhMucAccessory")]
    public class DanhMucAccessory
    {

        [Key]
        public int DanhMucAccessoryId { get; set; }
        public string TenDanhMuc { get; set; }

        public virtual ICollection<Accessory> Accessories { get; set; }
    }

}