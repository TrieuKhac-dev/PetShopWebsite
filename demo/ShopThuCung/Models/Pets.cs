using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShopThuCung.Models
{
    [Table("Pet")]
    public class Pets
    {
        [Key]
        public int PetId { get; set; }

        [Required]
        [StringLength(100)]
        public string PetName { get; set; }

        [Required]
        [StringLength(50)]
        public string Type { get; set; }

        public string ShortDecription { get; set; }
        public string LongDecription { get; set; }

        [Required]
        public int DanhMucPetId { get; set; }

        [Required]
        public int Price { get; set; }

        // Tổng số lượng hiện có (cập nhật từ PetStock)
        public int StockQuantity { get; set; } = 0;

        public bool IsActive { get; set; }

        // Navigation properties
        public virtual DanhMucPet DanhMucPet { get; set; }
        public virtual ICollection<PetImage> PetImage { get; set; }
        public virtual ICollection<Review> Review { get; set; }
        public virtual ICollection<PetAccessoryMapping> PetAccessoryMapping { get; set; }
        public virtual ICollection<Favorite> Favorites { get; set; }
        public virtual ICollection<PetStock> PetStocks { get; set; } // Số lượng ở các kho
    }

    [Table("Warehouse")]
    public class Warehouse
    {
        [Key]
        public int WarehouseId { get; set; }

        [Required]
        [StringLength(100)]
        public string WarehouseName { get; set; }

        [StringLength(255)]
        public string Location { get; set; }
    }

    
}
