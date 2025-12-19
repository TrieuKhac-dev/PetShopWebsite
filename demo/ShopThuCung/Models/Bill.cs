using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShopThuCung.Models
{
    [Table("Bill")]
    public class Bill
    {

        [Key]
        public int BillId { get; set; }

        [ForeignKey("Orders")]
        public int OrderId { get; set; }

        [ForeignKey("User")]
        public int UserId { get; set; }

        public DateTime? PaymentDate { get; set; }
        public string PaymentMethod { get; set; }
        public int TotalAmount { get; set; }
        public string Status { get; set; }

        public virtual Orders Orders { get; set; }
        public virtual Users User { get; set; }
    }
}
