using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShopThuCung.Models
{
    [Table("ServiceBill")]
    public class ServiceBill
    {
        [Key]
        public int ServiceBillId { get; set; }

        [Required]
        public int BookingId { get; set; }

        [Required]
        public int UserId { get; set; }

        public DateTime? PaymentDate { get; set; }

        [StringLength(50)]
        public string PaymentMethod { get; set; }

        [Required]
        public int Amount { get; set; } // = Booking.Price

        [Required]
        [StringLength(50)]
        public string Status { get; set; } // Chưa thanh toán / Đã thanh toán

        /* ===== Navigation ===== */

        [ForeignKey("BookingId")]
        public virtual PetServiceBooking Booking { get; set; }

        [ForeignKey("UserId")]
        public virtual Users User { get; set; }
    }
}
