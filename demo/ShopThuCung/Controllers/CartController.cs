using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using ShopThuCung.Models;
using ShopThuCung.Models.ViewModel;

namespace ShopThuCung.Controllers
{
    public class CartController : Controller
    {
        private readonly ShopThuCungDBEnti db = new ShopThuCungDBEnti();

        private int? GetCurrentUserId()
        {
            return Session["UserId"] as int?;
        }

        private Orders GetOrCreateCart(int userId)
        {
            var order = db.Orders
                          .Include("OrderDetail")
                          .FirstOrDefault(o => o.UserId == userId && o.TotalAmount == 0);

            if (order == null)
            {
                var vnTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
                order = new Orders
                {
                    UserId = userId,
                    OrderDate = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, vnTimeZone),
                    TotalAmount = 0,
                    Address = "",
                    Phone = ""
                };
                db.Orders.Add(order);
                db.SaveChanges();
            }

            return order;
        }

        // ====================== Pet ======================
        public ActionResult AddToCart(int id)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return RedirectToAction("Login", "Account");

            var pet = db.Pets.Include("PetImage").FirstOrDefault(p => p.PetId == id);
            if (pet == null) return HttpNotFound();

            if (pet.StockQuantity <= 0)
            {
                TempData["Message"] = "Sản phẩm này hiện đã hết hàng!";
                return RedirectToAction("Index");
            }

            var order = GetOrCreateCart(userId.Value);

            var detail = db.OrderDetail.FirstOrDefault(d => d.OrderId == order.OrderId && d.PetId == id);
            if (detail != null)
                detail.Quantity++;
            else
            {
                db.OrderDetail.Add(new OrderDetail
                {
                    OrderId = order.OrderId,
                    PetId = pet.PetId,
                    Quantity = 1,
                    Price = pet.Price
                });
            }

            db.SaveChanges(); // PetStock giảm tự động bằng trigger SQL

            return RedirectToAction("Index");
        }

        // ====================== Accessory ======================
        public ActionResult AddAccessoryToCart(int id)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                TempData["Message"] = "Vui lòng đăng nhập trước khi mua hàng.";
                return RedirectToAction("Login", "Account");
            }

            var accessory = db.Accessory.FirstOrDefault(a => a.AccessoryId == id);
            if (accessory == null) return HttpNotFound();

            if (accessory.StockQuantity <= 0)
            {
                TempData["Message"] = "Sản phẩm này hiện đã hết hàng!";
                return RedirectToAction("Index");
            }

            var order = GetOrCreateCart(userId.Value);

            var detail = db.OrderDetail.FirstOrDefault(d => d.OrderId == order.OrderId && d.AccessoryId == id);
            if (detail != null)
                detail.Quantity++;
            else
            {
                db.OrderDetail.Add(new OrderDetail
                {
                    OrderId = order.OrderId,
                    AccessoryId = accessory.AccessoryId,
                    Quantity = 1,
                    Price = accessory.Price
                });
            }

            db.SaveChanges();

            return RedirectToAction("Index");
        }

        // ====================== Update Quantity ======================
        [HttpPost]
        public ActionResult UpdateQuantity(int id, int quantity, string type)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return RedirectToAction("Login", "Account");

            var order = db.Orders.Include("OrderDetail.Pet")
                                 .Include("OrderDetail.Accessory")
                                 .FirstOrDefault(o => o.UserId == userId && o.TotalAmount == 0);
            if (order == null) return RedirectToAction("Index");

            OrderDetail detail = null;

            if (type == "Pet")
                detail = order.OrderDetail.FirstOrDefault(d => d.PetId == id);
            else if (type == "Accessory")
                detail = order.OrderDetail.FirstOrDefault(d => d.AccessoryId == id);

            if (detail != null)
            {
                int diff = quantity - detail.Quantity;

                if (type == "Pet")
                {
                    if (detail.Pet.StockQuantity < diff)
                    {
                        TempData["Message"] = "Số lượng trong kho không đủ!";
                        return RedirectToAction("Index");
                    }
                    detail.Pet.StockQuantity -= diff;
                }
                else if (type == "Accessory")
                {
                    if (detail.Accessory.StockQuantity < diff)
                    {
                        TempData["Message"] = "Số lượng trong kho không đủ!";
                        return RedirectToAction("Index");
                    }
                    detail.Accessory.StockQuantity -= diff;
                }

                detail.Quantity = quantity;
                db.SaveChanges();
            }

            return RedirectToAction("Index");
        }

        // ====================== Remove Item ======================
        public ActionResult RemoveItem(int id, string type)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return RedirectToAction("Login", "Account");

            var order = db.Orders.Include("OrderDetail.Pet")
                                 .Include("OrderDetail.Accessory")
                                 .FirstOrDefault(o => o.UserId == userId && o.TotalAmount == 0);
            if (order == null) return RedirectToAction("Index");

            OrderDetail detail = null;
            if (type == "Pet")
                detail = order.OrderDetail.FirstOrDefault(d => d.PetId == id);
            else if (type == "Accessory")
                detail = order.OrderDetail.FirstOrDefault(d => d.AccessoryId == id);

            if (detail != null)
            {
                // Trả lại tồn kho
                if (type == "Pet" && detail.Pet != null)
                    detail.Pet.StockQuantity += detail.Quantity;
                else if (type == "Accessory" && detail.Accessory != null)
                    detail.Accessory.StockQuantity += detail.Quantity;

                db.OrderDetail.Remove(detail);
                db.SaveChanges();
            }

            return RedirectToAction("Index");
        }

        // ====================== Index ======================
        public ActionResult Index()
        {
            var userId = GetCurrentUserId();
            if (userId == null) return RedirectToAction("Login", "Account");

            var order = db.Orders
                          .Include("OrderDetail.Pet.PetImage")
                          .Include("OrderDetail.Accessory.AccessoryImage")
                          .FirstOrDefault(o => o.UserId == userId && o.TotalAmount == 0);

            if (order == null) return View(new List<CartItem>());

            var cartItems = order.OrderDetail.Select(d =>
            {
                if (d.PetId != null && d.Pet != null)
                {
                    return new CartItem
                    {
                        Id = d.PetId ?? 0,
                        Name = d.Pet.PetName,
                        ImagePath = d.Pet.PetImage.FirstOrDefault()?.ImagePath ?? "no-image.png",
                        Price = d.Price,
                        Quantity = d.Quantity,
                        Type = "Pet"
                    };
                }
                else if (d.AccessoryId != null && d.Accessory != null)
                {
                    return new CartItem
                    {
                        Id = d.AccessoryId ?? 0,
                        Name = d.Accessory.AccessoryName,
                        ImagePath = d.Accessory.AccessoryImage.FirstOrDefault()?.ImagePath ?? "no-image.png",
                        Price = d.Price,
                        Quantity = d.Quantity,
                        Type = "Accessory"
                    };
                }
                return null;
            }).Where(x => x != null).ToList();

            ViewBag.Total = cartItems.Sum(x => x.TotalPrice);
            return View(cartItems);
        }

        // ====================== Checkout ======================
        [HttpPost]
        public ActionResult Checkout(string selectedIds)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return RedirectToAction("Login", "Account");

            var order = db.Orders.Include("OrderDetail")
                                 .FirstOrDefault(o => o.UserId == userId && o.TotalAmount == 0);
            if (order == null || !order.OrderDetail.Any())
            {
                TempData["Message"] = "Giỏ hàng trống!";
                return RedirectToAction("Index");
            }

            List<int> selectedIdList = new List<int>();
            if (!string.IsNullOrEmpty(selectedIds))
            {
                selectedIdList = selectedIds.Split(',').Select(int.Parse).ToList();
            }

            // Lọc các OrderDetail chỉ giữ lại sản phẩm được chọn
            var selectedDetails = order.OrderDetail.Where(d =>
                (d.PetId != null && selectedIdList.Contains(d.PetId.Value)) || (d.AccessoryId != null && selectedIdList.Contains(d.AccessoryId.Value))
            ).ToList();

            if (!selectedDetails.Any())
            {
                TempData["Message"] = "Vui lòng chọn ít nhất 1 sản phẩm để thanh toán!";
                return RedirectToAction("Index");
            }

            decimal totalAmount = selectedDetails.Sum(d => d.Price * d.Quantity);
            ViewBag.TotalAmount = totalAmount.ToString("N0");
            ViewBag.OrderId = order.OrderId;
            // Lưu danh sách id đã chọn vào TempData để dùng ở bước xác nhận thanh toán
            TempData["SelectedIds"] = selectedIds;
            return View();
        }

        [HttpPost]
        public ActionResult ConfirmPayment(int orderId, string paymentMethod, string address, string phone)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return RedirectToAction("Login", "Account");

            var order = db.Orders.Include("OrderDetail")
                                 .FirstOrDefault(o => o.OrderId == orderId && o.UserId == userId);
            if (order == null) return RedirectToAction("Index");

            // Lấy danh sách id đã chọn từ TempData
            List<int> selectedIdList = new List<int>();
            if (TempData["SelectedIds"] != null)
            {
                string selectedIds = TempData["SelectedIds"].ToString();
                if (!string.IsNullOrEmpty(selectedIds))
                {
                    selectedIdList = selectedIds.Split(',').Select(int.Parse).ToList();
                }
            }

            // Lọc các OrderDetail chỉ giữ lại sản phẩm được chọn
            var selectedDetails = order.OrderDetail.Where(d =>
                (d.PetId != null && selectedIdList.Contains(d.PetId.Value)) || (d.AccessoryId != null && selectedIdList.Contains(d.AccessoryId.Value))
            ).ToList();

            int totalAmount = selectedDetails.Sum(d => d.Price * d.Quantity);

            order.TotalAmount = totalAmount;
            order.Address = address;
            order.Phone = phone;

            Bill bill = new Bill
            {
                UserId = order.UserId,
                OrderId = order.OrderId,
                PaymentMethod = paymentMethod,
                TotalAmount = totalAmount,
                Status = paymentMethod == "COD" ? "Chờ thanh toán" : "Đã thanh toán",
                PaymentDate = paymentMethod == "COD" ? DateTime.Now : (DateTime?)null
            };
            db.Bill.Add(bill);
            db.SaveChanges();

            if (paymentMethod == "QR")
            {
                string accountName = "SHOP THU CUNG";
                string accountNumber = "123456789";
                string bankCode = "VCB";
                string description = $"Thanh toan don hang #{bill.BillId}";
                int amountInt = totalAmount;
                string vietQRUrl = $"https://img.vietqr.io/image/{bankCode}-{accountNumber}-compact2.png?amount={amountInt}&addInfo={Uri.EscapeDataString(description)}&accountName={Uri.EscapeDataString(accountName)}";

                ViewBag.QRCodeImage = vietQRUrl;
                ViewBag.BillId = bill.BillId;
                ViewBag.TotalAmount = totalAmount.ToString("N0");

                return View("QRCode");
            }

            return RedirectToAction("Index", "Home");
        }

        public ActionResult QRCode()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public ActionResult QRPaymentCallback(int billId, decimal amount, string transactionId)
        {
            var bill = db.Bill.Include("Orders").FirstOrDefault(b => b.BillId == billId);
            if (bill == null) return HttpNotFound();

            if (bill.TotalAmount != amount)
                return new HttpStatusCodeResult(400, "Amount mismatch");

            bill.Status = "Đã thanh toán";
            if (bill.PaymentDate == null)
            {
                bill.PaymentDate = DateTime.Now;
            }
            bill.Orders.TotalAmount = bill.TotalAmount;

            db.SaveChanges();
            return new HttpStatusCodeResult(200);
        }

        public ActionResult CheckBillStatus(int billId)
        {
            var bill = db.Bill.FirstOrDefault(b => b.BillId == billId);
            if (bill == null) return Json(new { status = "Không tìm thấy" }, JsonRequestBehavior.AllowGet);

            return Json(new { status = bill.Status }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public ActionResult UpdateBillStatus(int billId)
        {
            var bill = db.Bill.Include("Orders").FirstOrDefault(b => b.BillId == billId);
            if (bill == null)
                return Json(new { success = false, message = "Không tìm thấy hóa đơn." });

            bill.Status = "Đã thanh toán";
            bill.PaymentDate = DateTime.Now;

            if (bill.Orders != null)
                bill.Orders.TotalAmount = bill.TotalAmount;

            db.SaveChanges();

            return Json(new { success = true, message = "Cập nhật trạng thái thành công!" });
        }


        public ActionResult Success()
        {
            return View();
        }
    }
}
