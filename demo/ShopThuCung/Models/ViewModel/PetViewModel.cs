using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models.ViewModel
{
    public class PetViewModel
    {
        public int PetId { get; set; }

        [Display(Name = "Tên Pet")]
        public string PetName { get; set; }

        [Display(Name = "Loại Pet")]
        public string Type { get; set; }

        [Display(Name = "Mô tả ngắn")]
        public string ShortDecription { get; set; }

        [Display(Name = "Mô tả dài")]
        public string LongDecription { get; set; }

        [Display(Name = "Giá")]
        public decimal Price { get; set; }

        [Display(Name = "Trạng thái hoạt động")]
        public bool IsActive { get; set; }

        [Display(Name = "Danh mục")]
        public string DanhMucPetName { get; set; }

        [Display(Name = "Ảnh")]
        public List<string> ImagePaths { get; set; } = new List<string>();

        [Display(Name = "Đánh giá")]
        public double Rating { get; set; }
    }

}