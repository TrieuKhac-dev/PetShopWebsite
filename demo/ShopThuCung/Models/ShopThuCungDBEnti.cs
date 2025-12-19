using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;

namespace ShopThuCung.Models
{
    public class ShopThuCungDBEnti:DbContext
    {
        public ShopThuCungDBEnti() : base("name=ShopThuCungDBEntities")
        {
           
        }
        // ========= PET =========
        public DbSet<DanhMucPet> DanhMucPet { get; set; }
        public DbSet<Pets> Pets { get; set; }
        public DbSet<PetImage> PetImage { get; set; }

        // ========= ACCESSORY =========
        public DbSet<DanhMucAccessory> DanhMucAccessory { get; set; }
        public DbSet<Accessory> Accessory { get; set; }
        public DbSet<AccessoryImage> AccessoryImage { get; set; }
        public DbSet<PetAccessoryMapping> PetAccessoryMapping { get; set; }

        // ========= USER =========
        public DbSet<Users> Users { get; set; }

        // ========= ORDER =========
        public DbSet<Orders> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetail { get; set; }

        // ========= BILL =========
        public DbSet<Bill> Bill { get; set; }

        // ========= REVIEW =========
        public DbSet<Review> Review { get; set; }
        public DbSet<Favorite> Favorites { get; set; }
        public DbSet<Warehouse> Warehouse { get; set; }
        public DbSet<PetStock> PetStock { get; set; }
        public DbSet<AccessoryStock> AccessoryStock { get; set; }
        public DbSet<PetService> PetServices { get; set; }
        public DbSet<ServiceStaff> ServiceStaffs { get; set; }
        public  DbSet<PetServiceBooking> PetServiceBookings { get; set; }
        public DbSet<ServiceBill> ServiceBills { get; set; }
        public DbSet<StockIncreaseLog> StockIncreaseLogs { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Conventions.Remove<System.Data.Entity.ModelConfiguration.Conventions.OneToManyCascadeDeleteConvention>();

        }
    }
}