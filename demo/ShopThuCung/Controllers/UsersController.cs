using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using ShopThuCung.Models;

namespace ShopThuCung.Controllers
{
    public class UsersController : Controller
    {
        private ShopThuCungDBEnti db = new ShopThuCungDBEnti();
        public ActionResult ProfileUser()
        {
            var User = db.Users.Find(Session["UserId"]);
            if (User != null)
            {
                RedirectToAction("Login", "Account");
            }
            return View(User);
        }
        public ActionResult OrderHistory()
        {
            int? userId = Session["UserId"] as int?;

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var listOrder = db.Orders
                              .Where(o => o.UserId == userId)
                              .OrderByDescending(o => o.OrderDate)
                              .ToList();

            return View(listOrder);
        }
        public ActionResult OrderDetailHistory(int id)
        {
            var orderDetail = db.OrderDetail
                .Include("Pet")
                .Include("Pet.PetImage")
                .Include("Accessory")
                .Include("Accessory.AccessoryImage")
                .Where(x => x.OrderId == id)
                .ToList();

            return View(orderDetail);
        }
        public ActionResult BillHistory(int id)
        {
            var billhistory = db.Bill.Where(x => x.UserId == id).ToList();
            return View(billhistory);
        }
        [HttpPost]
        // SỬA: Hàm nhận `productId` chung và cờ `isAccessory`
        public JsonResult ToggleFavorite(int productId, bool isAccessory = false)
        {
            if (Session["UserId"] == null)
                return Json(new { success = false, message = "NOT_LOGIN" });

            int userId = (int)Session["UserId"];

            int? petId = null;
            int? accessoryId = null;

            // PHÂN LOẠI ID: Chỉ gán giá trị cho một trường
            if (isAccessory)
            {
                accessoryId = productId; // Nếu là phụ kiện, PetId sẽ là NULL
            }
            else
            {
                petId = productId;       // Nếu là thú cưng, AccessoryId sẽ là NULL
            }

            Favorite fav = null;

            // Tìm kiếm đối tượng yêu thích hiện tại trong DB
            if (petId.HasValue)
            {
                // Tìm kiếm theo PetId VÀ đảm bảo AccessoryId là NULL
                fav = db.Favorites.FirstOrDefault(f => f.UserId == userId && f.PetId == petId && f.AccessoryId == null);
            }
            else if (accessoryId.HasValue)
            {
                // Tìm kiếm theo AccessoryId VÀ đảm bảo PetId là NULL
                fav = db.Favorites.FirstOrDefault(f => f.UserId == userId && f.AccessoryId == accessoryId && f.PetId == null);
            }
            else
            {
                // Trường hợp cả hai ID đều là NULL (Không nên xảy ra nếu logic JS đúng)
                return Json(new { success = false, message = "Không xác định được loại sản phẩm." });
            }


            if (fav == null)
            {
                // THÊM MỚI (ADD): PetId hoặc AccessoryId sẽ là NULL, thỏa mãn CHECK constraint
                var newFav = new Favorite
                {
                    UserId = userId,
                    PetId = petId,
                    AccessoryId = accessoryId,
                    CreatedAt = DateTime.Now
                };
                db.Favorites.Add(newFav);
                db.SaveChanges();
                return Json(new { success = true, action = "added" });
            }
            else
            {
                // XÓA (REMOVE)
                db.Favorites.Remove(fav);
                db.SaveChanges();
                return Json(new { success = true, action = "removed" });
            }
        }


        // ... (Hàm MyFavorites giữ nguyên) ...
        public ActionResult MyFavorites()
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Users");

            int userId = (int)Session["UserId"];

            var favorites = db.Favorites
                .Where(f => f.UserId == userId)
                .ToList();

            return View(favorites);
        }

    }
}