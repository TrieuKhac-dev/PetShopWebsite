using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models
{
    [Table("AccessoryImage")]
    public class AccessoryImage
    {

        [Key]
        public int AccessoryImageId { get; set; }
        public int AccessoryId { get; set; }
        public string ImagePath { get; set; }

        public virtual Accessory Accessory { get; set; }
    }

}