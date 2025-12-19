using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models
{
    [Table("PetImage")]
    public class PetImage
    {
        [Key]
        public int ImagePetId { get; set; }
        public string ImagePath { get; set; }
        public int PetId { get; set; }

        public virtual Pets Pet { get; set; }
    }

}