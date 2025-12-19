using System;
using System.Collections.Generic;
using System.Web.Mvc;

namespace ShopThuCung.Models.ViewModel
{
    public class ServiceBookingViewModel
    {
        public int PetId { get; set; }
        public int ServiceId { get; set; }
        public int? StaffId { get; set; }

        public DateTime BookingDate { get; set; }
        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }
        public int Price { get; set; }

        public IEnumerable<SelectListItem> Pets { get; set; }
        public IEnumerable<SelectListItem> Services { get; set; }
        public IEnumerable<SelectListItem> Staffs { get; set; }
    }
}
