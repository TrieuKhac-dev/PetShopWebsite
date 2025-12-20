using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using ShopThuCung.Models;
using System.IO;
using System.Web.Security;
using System.Data.Entity;
using ShopThuCung.Models.ViewModel;
using OfficeOpenXml; // Không dùng, nhưng giữ lại nếu bạn muốn chuyển sang EPPlus
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using System.Configuration;
using System.Data.SqlClient;
using System.Data;
using System.Diagnostics; // Dùng để ghi log/trace nếu cần

namespace ShopThuCung.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        // Khởi tạo DB Context mới cho mỗi request.
        private ShopThuCungDBEnti db = new ShopThuCungDBEnti();

        // SỬA: Đọc Connection String an toàn hơn.
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["ShopThuCungDBEntities"]?.ConnectionString;
        private readonly string masterConnectionString = ConfigurationManager.ConnectionStrings["MasterConnection"]?.ConnectionString;

        // --- Cập nhật đường dẫn Backup cho SQL Server (Quan trọng) ---
        // Lưu ý: SQL Server phải có quyền ghi vào thư mục này.
        private string backupFolder = @"C:\Users\HI\Desktop\Backup\";

        public class BackupFile
        {
            public string FileName { get; set; }
            public double SizeMB { get; set; }
            public DateTime Created { get; set; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }

        // ==================== BACKUP & RESTORE ====================

        public ActionResult BackUp(string actionType, string fileName)
        {
            ViewBag.Title = "Backup & Restore Database";
            ViewBag.Subtitle = "Quản lý sao lưu và phục hồi dữ liệu hệ thống.";
            TempData["Message"] = TempData["Message"] ?? null;
            TempData["Error"] = TempData["Error"] ?? null;

            // Đảm bảo thư mục tồn tại trên máy chủ WEB (để đọc/ghi/download)
            if (!Directory.Exists(backupFolder))
            {
                try
                {
                    Directory.CreateDirectory(backupFolder);
                    TempData["Message"] = TempData["Message"] ?? "Folder backup đã được tạo.";
                }
                catch (Exception ex)
                {
                    TempData["Error"] = TempData["Error"] ?? "Folder backup không tồn tại và không thể tạo: " + ex.Message;
                }
            }


            if (actionType == "backup")
            {
                try
                {
                    if (string.IsNullOrEmpty(connectionString)) throw new InvalidOperationException("Connection string không tồn tại.");

                    // 1. Sử dụng connectionString thuần SQL
                    using (var con = new SqlConnection(connectionString))
                    using (var cmd = new SqlCommand("sp_BackupDatabase", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // 2. Truyền đường dẫn thư mục SQL Server vào SP
                        cmd.Parameters.AddWithValue("@BackupFolderPath", backupFolder);

                        con.Open();
                        cmd.ExecuteNonQuery();
                    }
                    TempData["Message"] = "Backup thành công!";
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Lỗi backup: " + ex.Message;
                }
                return RedirectToAction("BackUp");
            }

            if (actionType == "restore" && !string.IsNullOrEmpty(fileName))
            {
                try
                {
                    if (string.IsNullOrEmpty(masterConnectionString)) throw new InvalidOperationException("Master Connection string không tồn tại.");

                    string fullPath = Path.Combine(backupFolder, fileName);
                    if (!System.IO.File.Exists(fullPath)) throw new FileNotFoundException("File backup không tồn tại: " + fullPath);


                    // ***** SỬA LỖI QUAN TRỌNG: NGẮT KẾT NỐI ENTITY FRAMEWORK *****
                    // Đóng Context để giải phóng kết nối đến ShopThuCungDB, 
                    // cho phép ALTER DATABASE SET SINGLE_USER thực hiện thành công.
                    // SỬA: Phải Dispose context đang dùng và tạo lại context mới nếu cần truy cập DB sau restore.
                    db.Dispose();


                    // 1. Sử dụng masterConnectionString để kết nối tới master DB
                    using (var con = new SqlConnection(masterConnectionString))
                    using (var cmd = new SqlCommand("sp_RestoreDatabase", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // 2. Truyền đường dẫn file backup vào SP
                        cmd.Parameters.AddWithValue("@BackupFile", fullPath);

                        con.Open();
                        cmd.ExecuteNonQuery();
                    }

                    // SỬA: Sau khi Restore thành công, Context cũ (db) đã bị Dispose, 
                    // nên cần tạo lại để đảm bảo các hành động tiếp theo hoạt động bình thường.
                    db = new ShopThuCungDBEnti();

                    TempData["Message"] = "Restore thành công! Hệ thống đã được phục hồi.";
                }
                catch (Exception ex)
                {
                    // Đảm bảo tạo lại Context nếu lỗi xảy ra trước khi commit/gán lại.
                    if (db == null) db = new ShopThuCungDBEnti();
                    TempData["Error"] = "Lỗi restore: " + ex.Message;
                }
                return RedirectToAction("BackUp");
            }


            var files = new List<BackupFile>();

            if (Directory.Exists(backupFolder))
            {
                // Đọc danh sách file .bak
                files = Directory.GetFiles(backupFolder, "*.bak")
                    .Select(f => new FileInfo(f))
                    .Select(f => new BackupFile
                    {
                        FileName = f.Name,
                        SizeMB = Math.Round((double)f.Length / 1024 / 1024, 2), // Tính theo MB
                        Created = f.CreationTime
                    })
                    .OrderByDescending(x => x.Created)
                    .ToList();
            }

            // Trả về danh sách file để hiển thị trong View
            return View(files);
        }

        public ActionResult Download(string fileName)
        {
            string fullPath = Path.Combine(backupFolder, fileName);

            if (!System.IO.File.Exists(fullPath))
                return HttpNotFound();

            // SỬA: Đảm bảo file được đóng sau khi đọc bằng cách sử dụng FileStreamResult hoặc đọc toàn bộ bytes
            try
            {
                byte[] fileBytes = System.IO.File.ReadAllBytes(fullPath);
                return File(fileBytes, "application/octet-stream", fileName);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi tải file: " + ex.Message;
                return RedirectToAction("BackUp");
            }
        }

        // ==================== DASHBOARD & INDEX ====================
        public ActionResult ServiceBills()
        {
            var bills = db.ServiceBills.ToList();
            return View(bills);
        }

        public ActionResult Index()
        {
            return View();
        }

        public ActionResult Dashboard()
        {
            // Tối ưu hóa: Chỉ nên gọi các stored procedure này nếu thực sự cần dữ liệu
            try
            {
                ViewBag.DoanhThuNgay = db.Database.SqlQuery<RevenueByDayVM>("EXEC sp_DoanhThu_TheoNgay").ToList();
                ViewBag.DoanhThuThang = db.Database.SqlQuery<RevenueByMonthVM>("EXEC sp_DoanhThu_TheoThang").ToList();
                ViewBag.DoanhThuQuy = db.Database.SqlQuery<RevenueByQuarterVM>("EXEC sp_DoanhThu_TheoQuy").ToList();
                ViewBag.DoanhThuNam = db.Database.SqlQuery<RevenueByYearVM>("EXEC sp_DoanhThu_TheoNam").ToList();
                ViewBag.DoanhThuSanPham = db.Database.SqlQuery<RevenueByProductVM>("EXEC sp_DoanhThu_TheoSanPham").ToList();
                ViewBag.DoanhThuKhachHang = db.Database.SqlQuery<RevenueByCustomerVM>("EXEC sp_DoanhThu_TheoKhachHang").ToList();
            }
            catch (Exception ex)
            {
                // Xử lý lỗi nếu stored procedure không tồn tại hoặc lỗi SQL
                Trace.TraceError("Lỗi khi chạy stored procedure: " + ex.Message);
                ViewBag.Error = "Lỗi khi lấy dữ liệu Dashboard: " + ex.Message;
                // Có thể gán List rỗng để View không bị lỗi
                ViewBag.DoanhThuNgay = new List<RevenueByDayVM>();
                //... và các ViewBag khác ...
            }
            return View();
        }

        // ==================== PET ====================

        public ActionResult PetList()
        {
            return View(db.Pets.ToList());
        }

        public ActionResult CreatePet()
        {
            ViewBag.DanhMucPetList = new SelectList(db.DanhMucPet, "DanhMucPetId", "TenDanhMuc");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreatePet(Pets model, IEnumerable<HttpPostedFileBase> images)
        {
            bool isExist = db.Pets.Any(p => p.PetName.ToLower() == model.PetName.ToLower());
            if (isExist)
            {
                ModelState.AddModelError("PetName", "Tên Pet đã tồn tại!");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    db.Pets.Add(model);
                    db.SaveChanges(); // Lấy PetId

                    if (images != null)
                    {
                        string folder = Server.MapPath("~/Images/Allproduct");
                        if (!Directory.Exists(folder))
                            Directory.CreateDirectory(folder);

                        foreach (var img in images.Where(i => i != null && i.ContentLength > 0))
                        {
                            string fileName = Path.GetFileName(img.FileName);
                            string path = Path.Combine(folder, fileName);

                            // tránh trùng tên file
                            if (System.IO.File.Exists(path))
                            {
                                fileName = Path.GetFileNameWithoutExtension(fileName)
                                         + "_" + DateTime.Now.Ticks
                                         + Path.GetExtension(fileName);
                                path = Path.Combine(folder, fileName);
                            }

                            img.SaveAs(path);

                            db.PetImage.Add(new PetImage
                            {
                                PetId = model.PetId,
                                ImagePath = fileName
                            });
                        }
                        db.SaveChanges();
                    }

                    TempData["Message"] = "Thêm Pet thành công!";
                    return RedirectToAction("PetList");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi khi tạo Pet: " + ex.Message);
                }
            }

            ViewBag.DanhMucPetList = new SelectList(
                db.DanhMucPet,
                "DanhMucPetId",
                "TenDanhMuc",
                model.DanhMucPetId
            );

            return View(model);
        }


        public ActionResult EditPet(int id)
        {
            var pet = db.Pets.Find(id);
            if (pet == null) return HttpNotFound();

            ViewBag.DanhMucPetList = new SelectList(db.DanhMucPet, "DanhMucPetId", "TenDanhMuc", pet.DanhMucPetId);
            return View(pet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken] 
        public ActionResult EditPet(Pets model, IEnumerable<HttpPostedFileBase> images)
        {
            var pet = db.Pets.Find(model.PetId);
            if (pet == null) return HttpNotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // Cập nhật các trường thủ công/hoặc dùng TryUpdateModel
                    pet.PetName = model.PetName;
                    pet.Type = model.Type;
                    pet.ShortDecription = model.ShortDecription;
                    pet.LongDecription = model.LongDecription;
                    pet.DanhMucPetId = model.DanhMucPetId;
                    pet.Price = model.Price;
                    pet.IsActive = model.IsActive;
                    db.SaveChanges();

                    if (images != null)
                    {
                        string folder = Server.MapPath("~/Images/Allproduct");
                        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                        foreach (var img in images.Where(i => i != null && i.ContentLength > 0))
                        {
                            string fileName = Path.GetFileName(img.FileName);
                            string path = Path.Combine(folder, fileName);
                            // SỬA: Xử lý trường hợp file trùng tên (giống Create)
                            if (System.IO.File.Exists(path))
                            {
                                fileName = Path.GetFileNameWithoutExtension(fileName)
                                         + "_" + DateTime.Now.Ticks.ToString()
                                         + Path.GetExtension(fileName);
                                path = Path.Combine(folder, fileName);
                            }

                            img.SaveAs(path);

                            db.PetImage.Add(new PetImage
                            {
                                PetId = model.PetId,
                                ImagePath = fileName
                            });
                        }
                        db.SaveChanges();
                    }
                    TempData["Message"] = "Cập nhật Pet thành công!";
                    return RedirectToAction("PetList");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi khi cập nhật Pet: " + ex.Message);
                }
            }
            ViewBag.DanhMucPetList = new SelectList(db.DanhMucPet, "DanhMucPetId", "TenDanhMuc", model.DanhMucPetId);
            return View(model);
        }

        // --- XÓA ẢNH RIÊNG LẺ ---
        public ActionResult DeletePetImage(int id)
        {
            var img = db.PetImage.Find(id);
            if (img == null) return HttpNotFound();

            var petId = img.PetId;
            try
            {
                // SỬA: Không xóa file trên ổ đĩa nếu logic cũ là KHÔNG xóa.
                // Nếu muốn xóa file: 
                /*
                string fullPath = Path.Combine(Server.MapPath("~/Images/Allproduct"), img.ImagePath);
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
                */
                db.PetImage.Remove(img);
                db.SaveChanges();
                TempData["Message"] = "Xóa ảnh thành công!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi xóa ảnh: " + ex.Message;
            }
            return RedirectToAction("EditPet", new { id = petId });
        }


        public ActionResult DeletePet(int id)
        {
            var pet = db.Pets.Find(id);
            if (pet == null) return HttpNotFound();

            try
            {
                // Xóa ảnh liên quan và file trên ổ đĩa
                var images = db.PetImage.Where(x => x.PetId == id).ToList();
                string imageFolder = Server.MapPath("~/Images/Allproduct");

                foreach (var img in images)
                {
                    string fullPath = Path.Combine(imageFolder, img.ImagePath);
                    if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
                    db.PetImage.Remove(img);
                }

                // Xóa Pet
                db.Pets.Remove(pet);
                db.SaveChanges();
                TempData["Message"] = "Xóa Pet thành công!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi xóa Pet: " + ex.Message;
            }

            return RedirectToAction("PetList");
        }

        // ==================== ACCESSORY ====================

        public ActionResult AccessoryList()
        {
            return View(db.Accessory.ToList());
        }

        public ActionResult CreateAccessory()
        {
            ViewBag.DanhMucAccessoryList = new SelectList(db.DanhMucAccessory, "DanhMucAccessoryId", "TenDanhMuc");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateAccessory(Accessory model, IEnumerable<HttpPostedFileBase> images)
        {
            string name = model.AccessoryName?.Trim().ToLower();

            if (string.IsNullOrEmpty(name))
            {
                ModelState.AddModelError("AccessoryName", "Tên phụ kiện không được để trống!");
            }
            else
            {
                bool isExist = db.Accessory.Any(a => a.AccessoryName.ToLower() == name);
                if (isExist)
                    ModelState.AddModelError("AccessoryName", "Tên phụ kiện đã tồn tại!");
            }

            if (ModelState.IsValid)
            {
                model.AccessoryName = model.AccessoryName.Trim();
                db.Accessory.Add(model);
                db.SaveChanges();
                // Bổ sung: upload ảnh phụ kiện
                if (images != null)
                {
                    string folder = Server.MapPath("~/Images/Accessory");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                    foreach (var img in images.Where(i => i != null && i.ContentLength > 0))
                    {
                        string fileName = Path.GetFileName(img.FileName);
                        string path = Path.Combine(folder, fileName);
                        // Tránh trùng tên file
                        if (System.IO.File.Exists(path))
                        {
                            fileName = Path.GetFileNameWithoutExtension(fileName)
                                     + "_" + DateTime.Now.Ticks
                                     + Path.GetExtension(fileName);
                            path = Path.Combine(folder, fileName);
                        }
                        img.SaveAs(path);
                        db.AccessoryImage.Add(new AccessoryImage
                        {
                            AccessoryId = model.AccessoryId,
                            ImagePath = fileName
                        });
                    }
                    db.SaveChanges();
                }
                TempData["Message"] = "Thêm Accessory thành công!";
                return RedirectToAction("AccessoryList");
            }

            ViewBag.DanhMucAccessoryList =
                new SelectList(db.DanhMucAccessory, "DanhMucAccessoryId", "TenDanhMuc", model.DanhMucAccessoryId);

            return View(model);
        }



        public ActionResult EditAccessory(int id)
        {
            var acc = db.Accessory.Include("AccessoryImage").FirstOrDefault(a => a.AccessoryId == id);
            if (acc == null) return HttpNotFound();
            ViewBag.DanhMucAccessoryList = new SelectList(db.DanhMucAccessory, "DanhMucAccessoryId", "TenDanhMuc", acc.DanhMucAccessoryId);
            return View(acc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditAccessory(Accessory model, IEnumerable<HttpPostedFileBase> images)
        {
            var acc = db.Accessory.Find(model.AccessoryId);
            if (acc == null) return HttpNotFound();

            string name = model.AccessoryName?.Trim().ToLower();

            if (string.IsNullOrEmpty(name))
            {
                ModelState.AddModelError("AccessoryName", "Tên phụ kiện không được để trống!");
            }
            else
            {
                bool isExist = db.Accessory.Any(a =>
                    a.AccessoryId != model.AccessoryId &&
                    a.AccessoryName.ToLower() == name);

                if (isExist)
                    ModelState.AddModelError("AccessoryName", "Tên phụ kiện đã tồn tại!");
            }

            if (ModelState.IsValid)
            {
                acc.AccessoryName = model.AccessoryName.Trim();
                acc.Description = model.Description;
                acc.Price = model.Price;
                acc.DanhMucAccessoryId = model.DanhMucAccessoryId;

                db.SaveChanges();
                // Bổ sung: upload ảnh phụ kiện khi chỉnh sửa
                if (images != null)
                {
                    string folder = Server.MapPath("~/Images/Accessory");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                    foreach (var img in images.Where(i => i != null && i.ContentLength > 0))
                    {
                        string fileName = Path.GetFileName(img.FileName);
                        string path = Path.Combine(folder, fileName);
                        // Tránh trùng tên file
                        if (System.IO.File.Exists(path))
                        {
                            fileName = Path.GetFileNameWithoutExtension(fileName)
                                     + "_" + DateTime.Now.Ticks
                                     + Path.GetExtension(fileName);
                            path = Path.Combine(folder, fileName);
                        }
                        img.SaveAs(path);
                        db.AccessoryImage.Add(new AccessoryImage
                        {
                            AccessoryId = acc.AccessoryId,
                            ImagePath = fileName
                        });
                    }
                    db.SaveChanges();
                }
                TempData["Message"] = "Cập nhật Accessory thành công!";
                return RedirectToAction("AccessoryList");
            }

            ViewBag.DanhMucAccessoryList =
                new SelectList(db.DanhMucAccessory, "DanhMucAccessoryId", "TenDanhMuc", model.DanhMucAccessoryId);

            return View(model);
        }



        // --- XÓA ẢNH RIÊNG LẺ CHO ACCESSORY ---
        public ActionResult DeleteAccessoryImage(int id)
        {
            var img = db.AccessoryImage.Find(id);
            if (img == null) return HttpNotFound();

            var accessoryId = img.AccessoryId;
            try
            {
                // SỬA: Tương tự PetImage, chỉ xóa bản ghi trong DB theo logic cũ.
                /*
                string fullPath = Path.Combine(Server.MapPath("~/Images/Allproduct"), img.ImagePath);
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
                */
                db.AccessoryImage.Remove(img);
                db.SaveChanges();
                TempData["Message"] = "Xóa ảnh thành công!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi xóa ảnh: " + ex.Message;
            }

            return RedirectToAction("EditAccessory", new { id = accessoryId });
        }

        public ActionResult DeleteAccessory(int id)
        {
            var acc = db.Accessory.Find(id);
            if (acc == null) return HttpNotFound();

            try
            {
                // Xóa ảnh liên quan và file trên ổ đĩa
                var images = db.AccessoryImage.Where(x => x.AccessoryId == id).ToList();
                string imageFolder = Server.MapPath("~/Images/Allproduct");

                foreach (var img in images)
                {
                    string fullPath = Path.Combine(imageFolder, img.ImagePath);
                    if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
                    db.AccessoryImage.Remove(img);
                }

                db.Accessory.Remove(acc);
                db.SaveChanges();
                TempData["Message"] = "Xóa Accessory thành công!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi xóa Accessory: " + ex.Message;
            }

            return RedirectToAction("AccessoryList");
        }

        // ==================== ORDERS & USERS ====================

        public ActionResult OrderList()
        {
            // SỬA: Đảm bảo Include Users để tránh lỗi N+1 và lấy thông tin khách hàng
            var orders = db.Orders.Include(o => o.Users).ToList().OrderByDescending(o => o.OrderId);
            return View(orders);
        }

        public ActionResult OrderDetail(int id)
        {
            // SỬA: Cần include rõ ràng Pet/Accessory cho OrderDetail
            var order = db.Orders
                .Where(o => o.OrderId == id)
                .Include(o => o.Users)
                .Include(o => o.OrderDetail.Select(d => d.Pet))
                .Include(o => o.OrderDetail.Select(d => d.Accessory))
                .FirstOrDefault();

            if (order == null) return HttpNotFound();
            return View(order);
        }

        public ActionResult GetListUser()
        {
            return View(db.Users.ToList());
        }

        public ActionResult DeleteUser(int id)
        {
            var userdelete = db.Users.Find(id);
            if (userdelete == null) return HttpNotFound();

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // Xóa Review liên quan
                    var listReview = db.Review.Where(r => r.UserId == id).ToList();
                    db.Review.RemoveRange(listReview);

                    // Xóa OrderDetail và Order liên quan
                    var listOrders = db.Orders.Where(o => o.UserId == id).ToList();
                    foreach (var order in listOrders)
                    {
                        var listOrderDetail = db.OrderDetail.Where(d => d.OrderId == order.OrderId).ToList();
                        db.OrderDetail.RemoveRange(listOrderDetail); // Sử dụng RemoveRange
                        db.Orders.Remove(order);
                    }

                    // Xóa User
                    db.Users.Remove(userdelete);
                    db.SaveChanges();
                    transaction.Commit();
                    TempData["Message"] = "Xóa User thành công!";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["Error"] = "Lỗi khi xóa User và dữ liệu liên quan: " + ex.Message;
                }
            }

            return RedirectToAction("UserList");
        }

        // ==================== IMPORT STOCK ====================

        [HttpGet]
        public ActionResult ImportStock()
        {
            // SỬA: Để thông báo ở đây
            ViewBag.Message = TempData["Message"];
            ViewBag.Error = TempData["Error"];
            ViewBag.Warning = TempData["Warning"];
            return View();
        }

        [HttpPost]
        public ActionResult ImportStock(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0)
            {
                TempData["Error"] = "Vui lòng chọn file Excel!";
                return RedirectToAction("ImportStock");
            }

            // SỬA: Kiểm tra file extension. NPOI.XSSF.UserModel chỉ hỗ trợ .xlsx
            string fileExtension = Path.GetExtension(file.FileName).ToLower();
            if (fileExtension != ".xlsx")
            {
                TempData["Error"] = "File không hợp lệ. Chỉ chấp nhận file Excel 2007+ (.xlsx)!";
                return RedirectToAction("ImportStock");
            }

            var warnings = new List<string>(); // Danh sách cảnh báo
            int importedCount = 0;

            // Bắt đầu Transaction
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    using (var stream = file.InputStream)
                    {
                        IWorkbook workbook = new XSSFWorkbook(stream); // XSSFWorkbook cho .xlsx
                        ISheet sheet = workbook.GetSheetAt(0); // Lấy sheet đầu tiên

                        // Hàm hỗ trợ đọc giá trị Cell an toàn hơn
                        Func<IRow, int, string> GetCellValue = (r, col) =>
                        {
                            var cell = r.GetCell(col);
                            if (cell == null) return string.Empty;

                            // Ép CellType thành String trước khi trả về
                            if (cell.CellType == CellType.Numeric)
                            {
                                return cell.NumericCellValue.ToString();
                            }
                            else if (cell.CellType == CellType.String)
                            {
                                return cell.StringCellValue.Trim();
                            }
                            else if (cell.CellType == CellType.Formula)
                            {
                                // Xử lý công thức (nếu có)
                                try
                                {
                                    return cell.NumericCellValue.ToString();
                                }
                                catch
                                {
                                    return cell.StringCellValue.Trim();
                                }
                            }
                            return string.Empty;
                        };

                        // Duyệt qua các dòng, bắt đầu từ dòng 2 (index 1)
                        for (int row = 1; row <= sheet.LastRowNum; row++)
                        {
                            IRow currentRow = sheet.GetRow(row);
                            if (currentRow == null) continue; // Bỏ qua dòng trống

                            string typeStr = GetCellValue(currentRow, 0); // Cột A: Type (Pet/Accessory)
                            string itemIdStr = GetCellValue(currentRow, 1); // Cột B: ItemId
                            string warehouseIdStr = GetCellValue(currentRow, 2); // Cột C: WarehouseId
                            string quantityStr = GetCellValue(currentRow, 3); // Cột D: Quantity

                            // --- Kiểm tra và chuyển đổi kiểu dữ liệu ---
                            if (string.IsNullOrEmpty(typeStr) || string.IsNullOrEmpty(itemIdStr) || string.IsNullOrEmpty(warehouseIdStr) || string.IsNullOrEmpty(quantityStr))
                            {
                                warnings.Add($"Dòng {row + 1} bị bỏ qua: Thiếu dữ liệu Type, ItemId, WarehouseId hoặc Quantity.");
                                continue;
                            }

                            if (!int.TryParse(itemIdStr, out int itemId) || itemId <= 0)
                            {
                                warnings.Add($"Dòng {row + 1} bị lỗi: ItemId '{itemIdStr}' không hợp lệ. Bỏ qua dòng này.");
                                continue;
                            }

                            if (!int.TryParse(warehouseIdStr, out int warehouseId) || warehouseId <= 0)
                            {
                                warnings.Add($"Dòng {row + 1} bị lỗi: WarehouseId '{warehouseIdStr}' không hợp lệ. Bỏ qua dòng này.");
                                continue;
                            }

                            if (!int.TryParse(quantityStr, out int quantity) || quantity <= 0)
                            {
                                warnings.Add($"Dòng {row + 1} bị lỗi: Số lượng '{quantityStr}' không hợp lệ. Bỏ qua dòng này.");
                                continue;
                            }

                            // --- Logic nhập kho ---

                            // 1. Kiểm tra Warehouse
                            var warehouse = db.Warehouse.Find(warehouseId);
                            if (warehouse == null)
                            {
                                warnings.Add($"Dòng {row + 1} bị lỗi: WarehouseId {warehouseId} không tồn tại. Bỏ qua dòng này.");
                                continue;
                            }

                            // 2. Xử lý Pet
                            if (typeStr.Equals("Pet", StringComparison.OrdinalIgnoreCase))
                            {
                                var pet = db.Pets.Find(itemId);
                                if (pet == null)
                                {
                                    warnings.Add($"Dòng {row + 1} bị lỗi: PetId {itemId} không tồn tại. Bỏ qua dòng này.");
                                    continue;
                                }

                                var petStock = db.PetStock.FirstOrDefault(p => p.PetId == itemId && p.WarehouseId == warehouseId);

                                if (petStock == null)
                                {
                                    db.PetStock.Add(new PetStock { PetId = itemId, WarehouseId = warehouseId, Quantity = quantity });
                                }
                                else
                                {
                                    petStock.Quantity += quantity;
                                    db.Entry(petStock).State = EntityState.Modified;
                                }
                                importedCount++;
                            }
                            // 3. Xử lý Accessory
                            else if (typeStr.Equals("Accessory", StringComparison.OrdinalIgnoreCase))
                            {
                                var accessory = db.Accessory.Find(itemId);
                                if (accessory == null)
                                {
                                    warnings.Add($"Dòng {row + 1} bị lỗi: AccessoryId {itemId} không tồn tại. Bỏ qua dòng này.");
                                    continue;
                                }

                                var accStock = db.AccessoryStock.FirstOrDefault(a => a.AccessoryId == itemId && a.WarehouseId == warehouseId);

                                if (accStock == null)
                                {
                                    db.AccessoryStock.Add(new AccessoryStock { AccessoryId = itemId, WarehouseId = warehouseId, Quantity = quantity });
                                }
                                else
                                {
                                    accStock.Quantity += quantity;
                                    db.Entry(accStock).State = EntityState.Modified;
                                }
                                importedCount++;
                            }
                            else
                            {
                                warnings.Add($"Dòng {row + 1} bị lỗi: Loại sản phẩm '{typeStr}' không hợp lệ. Chỉ chấp nhận 'Pet' hoặc 'Accessory'. Bỏ qua dòng này.");
                            }
                        }

                        db.SaveChanges(); // Lưu tất cả thay đổi PetStock/AccessoryStock
                        transaction.Commit(); // Hoàn tất giao dịch nếu mọi thứ thành công
                    }

                    if (warnings.Any())
                    {
                        TempData["Warning"] = $"Nhập kho hoàn tất với {importedCount} mục thành công. Tuy nhiên, có các lỗi sau: <ul>" + string.Join("", warnings.Select(w => $"<li>{w}</li>")) + "</ul>";
                    }
                    else
                    {
                        TempData["Message"] = "Nhập kho thành công! Tổng cộng " + importedCount + " mục đã được cập nhật/thêm mới.";
                    }
                }
                catch (Exception ex)
                {
                    transaction.Rollback(); // Hoàn tác nếu có lỗi
                    TempData["Error"] = "Lỗi nghiêm trọng khi nhập kho (Rollback): " + ex.Message;
                }
            }

            return RedirectToAction("ImportStock");
        }

        // ================== ADMIN: SERVICE LIST ==================
        public ActionResult ManageServices()
        {
            var services = db.PetServices
                .OrderBy(s => s.ServiceId)
                .ToList();

            return View(services);
        }
        // ================== CREATE SERVICE ==================
        public ActionResult CreateService()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateService(PetService model)
        {
            if (!ModelState.IsValid)
                return View(model);

            model.IsActive = true;

            db.PetServices.Add(model);
            db.SaveChanges();

            TempData["Success"] = "Thêm dịch vụ thành công!";
            return RedirectToAction("ManageServices");
        }
        // ================== EDIT SERVICE ==================
        public ActionResult EditService(int id)
        {
            var service = db.PetServices.Find(id);
            if (service == null)
                return HttpNotFound();

            return View(service);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditService(PetService model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var service = db.PetServices.Find(model.ServiceId);
            if (service == null)
                return HttpNotFound();

            service.ServiceName = model.ServiceName;
            service.Price = model.Price;
            service.DurationMinutes = model.DurationMinutes;
            service.Description = model.Description;
            service.IsActive = model.IsActive;

            db.SaveChanges();

            TempData["Success"] = "Cập nhật dịch vụ thành công!";
            return RedirectToAction("ManageServices");
        }
        // ================== DELETE SERVICE ==================
       
        public ActionResult DeleteService(int id)
        {
            var service = db.PetServices.Find(id);
            if (service == null)
                return HttpNotFound();

            service.IsActive = false;
            db.SaveChanges();

            TempData["Success"] = "Đã ngưng hoạt động dịch vụ!";
            return RedirectToAction("ManageServices");
        }

        public ActionResult ListSchedule()
        {
            var allBookings = db.PetServiceBookings
                .Include(b => b.User)
                .Include(b => b.Pet)
                .Include(b => b.Service)
                .Include(b => b.Staff)
                .OrderByDescending(b => b.BookingDate)
                .ThenByDescending(b => b.StartTime)
                .ToList();

            return View(allBookings);
        }
        public ActionResult UserList()
        {
            var users = db.Users.ToList();
            return View(users);
        }
        public ActionResult CreateUser()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateUser(Users model)
        {
            if (ModelState.IsValid)
            {
                try
                {

                    db.Users.Add(model);
                    db.SaveChanges();
                    TempData["Message"] = "Thêm User thành công!";
                    return RedirectToAction("UserList");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi khi thêm User: " + ex.Message);
                }
            }
            return View(model);
        }

        //// Hàm HashPassword
        //private string HashPassword(string password)
        //{
        //    using (var sha = System.Security.Cryptography.SHA256.Create())
        //    {
        //        var bytes = System.Text.Encoding.UTF8.GetBytes(password);
        //        var hash = sha.ComputeHash(bytes);
        //        return BitConverter.ToString(hash).Replace("-", "").ToLower();
        //    }
        //}
        public ActionResult EditUser(int id)
        {
            var user = db.Users.Find(id);
            if (user == null) return HttpNotFound();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditUser(Users model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var user = db.Users.Find(model.UserId);
                    if (user == null) return HttpNotFound();
                    if (db.Users.Any(u => u.PhoneNumber == model.PhoneNumber))
                    {
                        ModelState.AddModelError("PhoneNumber", "Số điện thoại đã được đăng ký");
                        return View(model);
                    }
                    if (db.Users.Any(u => u.Email == model.Email))
                    {
                        ModelState.AddModelError("PhoneNumber", "Số điện thoại đã được đăng ký");
                        return View(model);
                    }
                    user.UserName = model.UserName;
                    user.Email = model.Email;
                    user.PhoneNumber = model.PhoneNumber;
                    user.Role = model.Role;
                    user.Password = model.Password;
                    

                    db.SaveChanges();
                    TempData["Message"] = "Cập nhật User thành công!";
                    return RedirectToAction("UserList");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi khi cập nhật User: " + ex.Message);
                }
            }
            return View(model);
        }

        public ActionResult StockPets()
        {
            var listpet = db.Pets.ToList();
            return View(listpet);
        }
        public ActionResult StockAccessory()
        {
            var listAccessory = db.Accessory.ToList();
            return View(listAccessory);
        }
        
        public ActionResult StockIncreaseLog(string type)
        {
            ViewBag.Type = type;

            var query = db.StockIncreaseLogs.AsQueryable();

            if (!string.IsNullOrEmpty(type))
            {
                query = query.Where(x => x.TableName == type);
            }

            var logs = query
                .OrderByDescending(x => x.CreatedAt)
                .ToList();

            return View(logs);
        }
        public ActionResult ListBill()
        {
            var list = db.Bill.ToList();
            return View(list);
        }
        public ActionResult ListCart()
        {
            var list = db.Orders.ToList();
            return View(list);
        }
        public ActionResult ListBillService()
        {
            var list = db.ServiceBills.ToList();
            return View(list);
        }
        [AllowAnonymous]
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }
}