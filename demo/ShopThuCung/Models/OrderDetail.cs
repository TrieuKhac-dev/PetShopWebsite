using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web;
using ShopThuCung.Models.ViewModel;

namespace ShopThuCung.Models
{
    [Table("OrderDetail")]
    public class OrderDetail
    {

        [Key]
        public int OrderDetailId { get; set; }
        public int OrderId { get; set; }
        public int? PetId { get; set; }
        public int? AccessoryId { get; set; }
        public int Quantity { get; set; }
        public int Price { get; set; }

        public virtual Orders Orders { get; set; }
        public virtual Pets Pet { get; set; }
        public virtual Accessory Accessory { get; set; }
    }
}