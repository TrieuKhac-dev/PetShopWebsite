using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShopThuCung.Models
{
    [Table("PetServiceBooking")]
    public class PetServiceBooking
    {
        [Key]
        public int BookingId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int PetId { get; set; }

        [Required]
        public int ServiceId { get; set; }

        public int? StaffId { get; set; }

        [Required]
        public DateTime BookingDate { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        [Required]
        public int Price { get; set; }

        [StringLength(50)]
        public string Status { get; set; } // Chờ xác nhận / Hoàn thành / Đã hủy

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        /* ===== Navigation ===== */

        [ForeignKey("UserId")]
        public virtual Users User { get; set; }

        [ForeignKey("PetId")]
        public virtual Pets Pet { get; set; }

        [ForeignKey("ServiceId")]
        public virtual PetService Service { get; set; }

        [ForeignKey("StaffId")]
        public virtual ServiceStaff Staff { get; set; }

        public virtual ICollection<ServiceBill> ServiceBills { get; set; }
    }
}
