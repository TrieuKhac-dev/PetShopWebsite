using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models.ViewModel
{
    public class AccessoryVM
    {
        public int AccessoryId { get; set; }
        public string AccessoryName { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public List<string> PetNames { get; set; }
        public bool IsFavorite { get; set; }

        public List<string> ImagePaths { get; set; } = new List<string>();
        public virtual Users Users { get; set; }
        public virtual DanhMucAccessory DanhMucAccessory { get; set; }
        public virtual ICollection<AccessoryImage> AccessoryImage { get; set; }
        public virtual ICollection<OrderDetail> OrderDetail { get; set; }
        public virtual ICollection<Review> Review { get; set; }
        public List<AccessoryVM> RelatedAccessories { get; set; } = new List<AccessoryVM>();
        public double Rating { get; set; }
    }
}