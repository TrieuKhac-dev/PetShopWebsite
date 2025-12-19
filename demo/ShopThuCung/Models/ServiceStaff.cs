using ShopThuCung.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShopThuCung.Models
{
[Table("ServiceStaff")]
public class ServiceStaff
{
    [Key]
    public int StaffId { get; set; }

    public string StaffName { get; set; }

    public string Phone { get; set; }

    public string Role { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<PetServiceBooking> Bookings { get; set; }
    }

}