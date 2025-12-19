using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models.ViewModel
{
    public class CartItem
    {
        public int Id { get; set; }          // Dùng chung cho cả Pet/Accessory
        public string Name { get; set; }
        public string ImagePath { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string Type { get; set; }     // "Pet" hoặc "Accessory"

        public decimal TotalPrice => Price * Quantity;
    }

}