using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models.ViewModel
{
    public class AccessoryReview
    {
        [Key]
        public int AccessoryReviewId { get; set; }
        public int AccessoryId { get; set; }
        public int UserId { get; set; }
        [Range(1, 5)]
        public int Rating { get; set; }
        public string Comment { get; set; }
        public DateTime ReviewDate { get; set; }

        public virtual Accessory Accessory { get; set; }
        public virtual Users Users { get; set; }
    }
}