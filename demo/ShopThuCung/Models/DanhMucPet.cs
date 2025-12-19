using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models
{
    [Table("DanhMucPet")]
    public class DanhMucPet
    {
        [Key]
        public int DanhMucPetId { get; set; }
        public string TenDanhMuc { get; set; }

        public virtual ICollection<Pets> Pet { get; set; }
    }
}