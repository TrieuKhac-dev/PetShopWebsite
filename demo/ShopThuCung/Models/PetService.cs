using ShopThuCung.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace ShopThuCung.Models
{
    [Table("PetService")]
    public class PetService
    {
        [Key]
        public int ServiceId { get; set; }

        [Required]
        public string ServiceName { get; set; }

        public string Description { get; set; }

        public int Price { get; set; }

        public int DurationMinutes { get; set; }

        public bool IsActive { get; set; }

        public virtual ICollection<PetServiceBooking> Bookings { get; set; }
    }
}