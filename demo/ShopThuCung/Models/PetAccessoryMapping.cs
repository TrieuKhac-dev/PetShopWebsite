using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models
{
    [Table("PetAccessoryMapping")]
    public class PetAccessoryMapping
    {
        [Key]
        public int PetAccessoryMappingId { get; set; }
        public int PetId { get; set; }
        public int AccessoryId { get; set; }
        public int Quantity { get; set; }

        public virtual Pets Pet { get; set; }
        public virtual Accessory Accessory { get; set; }
    }

}