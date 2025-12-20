using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models
{
    [Table("Accessory")]
    public class Accessory
    {
        [Key]
        public int AccessoryId { get; set; }
        public string AccessoryName { get; set; }
        public string Description { get; set; }
        public int StockQuantity { get; set; }
        public int Price { get; set; }
        public int DanhMucAccessoryId { get; set; }
        public bool IsActive { get; set; }

        public virtual DanhMucAccessory DanhMucAccessory { get; set; }
        public virtual ICollection<AccessoryImage> AccessoryImage { get; set; }
        public virtual ICollection<OrderDetail> OrderDetail { get; set; }

        public virtual ICollection<Review> Review { get; set; }
        public virtual ICollection<PetAccessoryMapping> PetAccessoryMapping { get; set; }
        public virtual ICollection<Favorite> Favorites { get; set; }

    }

    [Table("AccessoryStock")]
    public class AccessoryStock
    {
        [Key]
        public int AccessoryStockId { get; set; }

        [Required]
        public int AccessoryId { get; set; }

        [Required]
        public int WarehouseId { get; set; }

        [Required]
        public int Quantity { get; set; } = 0;

        // Navigation properties
        [ForeignKey("AccessoryId")]
        public virtual Accessory Accessory { get; set; }

        [ForeignKey("WarehouseId")]
        public virtual Warehouse Warehouse { get; set; }
    }
}