using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models
{
    [Table("PetStock")]
    public class PetStock
    {
        [Key]
        public int PetStockId { get; set; }

        [Required]
        public int PetId { get; set; }

        [Required]
        public int WarehouseId { get; set; }

        [Required]
        public int Quantity { get; set; } = 0;

        // Navigation properties
        [ForeignKey("PetId")]
        public virtual Pets Pet { get; set; }

        [ForeignKey("WarehouseId")]
        public virtual Warehouse Warehouse { get; set; }
    }
}