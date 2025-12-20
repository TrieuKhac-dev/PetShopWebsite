using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models.ViewModel
{
    public class PetDetailVM
    {
        public int PetId { get; set; }
        public string PetName { get; set; }
        public string Type { get; set; }
        public string ShortDecription { get; set; }
        public string LongDecription { get; set; }
        public decimal Price { get; set; }
        public string DanhMucPetName { get; set; }
        public bool IsFavorite { get; set; }

        public List<string> ImagePaths { get; set; } = new List<string>();
        public List<ReviewVM> Reviews { get; set; } = new List<ReviewVM>();
        public List<PetDetailVM> RelatedPets { get; set; } = new List<PetDetailVM>();

        public int Rating => Reviews != null && Reviews.Count > 0 ? (int)Math.Round(Reviews.Average(r => r.Rating)) : 0;

        public int ReviewCount => Reviews?.Count ?? 0;
    }
    public class ReviewVM
    {
        public int ReviewId { get; set; }
        public string UserName { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; }
        public DateTime ReviewDate { get; set; }
    }

}