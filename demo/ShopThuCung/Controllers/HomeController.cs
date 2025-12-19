using System;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Web.Mvc;
using ShopThuCung.Models;
using ShopThuCung.Models.ViewModel;

namespace ShopThuCung.Controllers
{
    public class HomeController : Controller
    {
        private ShopThuCungDBEnti db = new ShopThuCungDBEnti();
        public ActionResult Index()
        {
            return View();
        }
        public ActionResult About()
        {
            return View();
        }
        private int GetCurrentUserId()
        {
            return (int)Session["UserId"];
        }

        public ActionResult Service()
        {
            var services = db.PetServices.Where(s => s.IsActive).ToList();
            return View(services);
        }

        // ================== GET: BOOK ==================
        public ActionResult Book()
        {
            var model = new ServiceBookingViewModel
            {
                BookingDate = DateTime.Today,

                Pets = db.Pets.Select(p => new SelectListItem
                {
                    Value = p.PetId.ToString(),
                    Text = p.PetName
                }),

                Services = db.PetServices
                    .Where(s => s.IsActive)
                    .Select(s => new SelectListItem
                    {
                        Value = s.ServiceId.ToString(),
                        Text = s.ServiceName
                    }),

                Staffs = db.ServiceStaffs
                    .Where(s => s.IsActive)
                    .Select(s => new SelectListItem
                    {
                        Value = s.StaffId.ToString(),
                        Text = s.StaffName
                    })
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Book(ServiceBookingViewModel model)
        {
            // TẢI LẠI DROPDOWN LISTS ĐỂ TRÁNH LỖI NULL KHI TRẢ VỀ VIEW
            void ReLoadDropdowns(ServiceBookingViewModel m) => LoadBookingDropdowns(m);

            // Kiểm tra ModelState validation ban đầu
            if (!ModelState.IsValid)
            {
                ReLoadDropdowns(model);
                return View(model);
            }

            // Tính toán thời gian đặt lịch đầy đủ
            DateTime bookingDateTime = model.BookingDate.Date.Add(model.StartTime);

            // KIỂM TRA THỜI GIAN ĐẶT LỊCH (Business Logic Check)
            if (bookingDateTime < DateTime.Now)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Bạn không thể đặt lịch vào thời điểm đã qua. Vui lòng chọn ngày/giờ trong tương lai."
                );
                ReLoadDropdowns(model);
                return View(model);
            }

            // Lấy ID người dùng hiện tại
            int userId = GetCurrentUserId();

            // 1. TÌM DỊCH VỤ (Để lấy thông tin cần thiết, ví dụ: giá)
            var service = db.PetServices.Find(model.ServiceId);
            if (service == null)
            {
                ModelState.AddModelError(string.Empty, "Dịch vụ bạn chọn không hợp lệ hoặc không tồn tại.");
                ReLoadDropdowns(model);
                return View(model);
            }

            // 2. TẠO ĐỐI TƯỢNG ĐẶT LỊCH (PetServiceBooking)
            var booking = new PetServiceBooking
            {
                UserId = userId,
                PetId = model.PetId,
                ServiceId = model.ServiceId,
                StaffId = model.StaffId,
                BookingDate = bookingDateTime,

                Price = service.Price, // gán giá từ dịch vụ
                CreatedAt = DateTime.Now,
                Status = "Chưa xác nhận"
            };


            // 3. TẠO ĐỐI TƯỢNG HÓA ĐƠN (ServiceBill) CÙNG LÚC
            var bill = new ServiceBill
            {
                UserId = userId,
                Amount = service.Price, // Lấy giá từ dịch vụ đã tìm
                Booking = booking, // Thiết lập mối quan hệ
                Status = "Chưa thanh toán",
                PaymentDate = DateTime.Now
            };

            try
            {
                // 4. LƯU VÀO DATABASE
                db.PetServiceBookings.Add(booking);
                db.ServiceBills.Add(bill);
                db.SaveChanges();

                TempData["Success"] = "Đặt lịch thành công! Vui lòng thanh toán hóa đơn.";

                // Chuyển hướng đến trang hóa đơn (MyServiceBills)
                return RedirectToAction("MyServiceBills");
            }
            catch (Exception ex)
            {
                // Xử lý lỗi nếu việc lưu DB thất bại (ví dụ: lỗi kết nối, khóa ngoại,...)
                ModelState.AddModelError(string.Empty, "Lỗi hệ thống khi lưu đặt lịch. Vui lòng thử lại. Chi tiết: " + ex.Message);

                // Tải lại Dropdown Lists trước khi trả về View
                ReLoadDropdowns(model);
                return View(model);
            }
        }

        // HÀM HỖ TRỢ: Tải lại Dropdown Lists (để tránh lỗi NULL khi trả về View)
        private void LoadBookingDropdowns(ServiceBookingViewModel model)
        {
            model.Pets = db.Pets.Select(p => new SelectListItem
            {
                Value = p.PetId.ToString(),
                Text = p.PetName
            });

            model.Services = db.PetServices
                .Where(s => s.IsActive)
                .Select(s => new SelectListItem
                {
                    Value = s.ServiceId.ToString(),
                    Text = s.ServiceName
                });

            model.Staffs = db.ServiceStaffs
                .Where(s => s.IsActive)
                .Select(s => new SelectListItem
                {
                    Value = s.StaffId.ToString(),
                    Text = s.StaffName
                });
        }

        // ================== XEM LỊCH ==================
        public ActionResult MyBookings()
        {
            int userId = GetCurrentUserId();

            var bookings = db.PetServiceBookings
                .Include("Pet")
                .Include("Service")
                .Include("Staff")
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.BookingDate)
                .ToList();

            return View(bookings);
        }

        // ================== XEM BILL ==================
        public ActionResult MyServiceBills()
        {
            int userId = GetCurrentUserId();

            // EF6 dùng string để Include
            var bills = db.ServiceBills
                .Include("Booking")
                .Include("Booking.Service")
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.ServiceBillId)
                .ToList();

            return View(bills);
        }




        // ================== THANH TOÁN ==================
        public ActionResult Pay(int id)
        {
            var bill = db.ServiceBills
                .Include("Booking.Service")
                .FirstOrDefault(b => b.ServiceBillId == id);

            if (bill == null || bill.Status != "Chưa thanh toán")
                return HttpNotFound();

            string bankBin = "970415";        // Vietcombank
            string accountNo = "1040602759";  // STK nhận tiền
            string accountName = "SHOP THU CUNG";
            string template = "compact2";

            string qrUrl = $"https://api.vietqr.io/image/" +
                           $"{bankBin}-{accountNo}-{template}.png" +
                           $"?amount={(int)bill.Amount}" +
                           $"&addInfo=BILL_{bill.ServiceBillId}" +
                           $"&accountName={Uri.EscapeDataString(accountName)}";

            ViewBag.QrUrl = qrUrl;
            return View(bill);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmPay(int ServiceBillId, string paymentMethod)
        {
            db.Database.ExecuteSqlCommand(
                "EXEC sp_PayServiceBill @id, @method",
                new SqlParameter("@id", ServiceBillId),
                new SqlParameter("@method", paymentMethod)
            );

            TempData["Success"] = "Xác nhận thanh toán thành công!";
            return RedirectToAction("MyServiceBills");
        }
    }
}
