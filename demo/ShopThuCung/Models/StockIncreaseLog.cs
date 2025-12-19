using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShopThuCung.Models
{
    [Table("StockIncreaseLog")]
    public class StockIncreaseLog
    {
        [Key]
        public int LogId { get; set; }

        [StringLength(50)]
        public string TableName { get; set; }   // Pet / Accessory

        public int ItemId { get; set; }

        [StringLength(255)]
        public string ItemName { get; set; }

        public int OldQuantity { get; set; }

        public int NewQuantity { get; set; }

        public int IncreasedAmount { get; set; }

        public int Price { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
