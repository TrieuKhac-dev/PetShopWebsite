using ShopThuCung.Models;
using System.ComponentModel.DataAnnotations;
using System;

namespace ShopThuCung.Models
{
    public class Favorite
    {
        [Key]
        public int FavoriteId { get; set; }

        public int UserId { get; set; }

        // Có thể là PetId hoặc AccessoryId
        public int? PetId { get; set; }
        public int? AccessoryId { get; set; }

        public DateTime CreatedAt { get; set; }

        public virtual Users User { get; set; }
        public virtual Pets Pet { get; set; }
        public virtual Accessory Accessory { get; set; }
    }
}