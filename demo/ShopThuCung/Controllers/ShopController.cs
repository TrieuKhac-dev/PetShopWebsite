    using System;
    using System.Collections.Generic;
    using System.Configuration;
    using System.Linq;
    using System.Web;
    using System.Web.Mvc;
    using ShopThuCung.Models;
    using ShopThuCung.Models.ViewModel;
    using System.Data.Entity;
    using System.Net.Http;
    using System.Text;
    using System.Threading.Tasks;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;

    namespace ShopThuCung.Controllers
    {
        public class ShopController : Controller
        {

            private ShopThuCungDBEnti db = new ShopThuCungDBEnti();

        public ActionResult Pets(string search = "", string sort = "name-asc", int page = 1, int pageSize = 12)
        {
            var petsQuery = db.Pets
                              .Include(p => p.DanhMucPet)
                              .Include(p => p.PetImage)
                              .Where(p => p.IsActive)
                              .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                petsQuery = petsQuery.Where(p => p.PetName.Contains(search));
            }

            switch (sort)
            {
                case "name-asc":
                    petsQuery = petsQuery.OrderBy(p => p.PetName);
                    break;
                case "name-desc":
                    petsQuery = petsQuery.OrderByDescending(p => p.PetName);
                    break;
                case "price-asc":
                    petsQuery = petsQuery.OrderBy(p => p.Price);
                    break;
                case "price-desc":
                    petsQuery = petsQuery.OrderByDescending(p => p.Price);
                    break;
                default:
                    petsQuery = petsQuery.OrderBy(p => p.PetName);
                    break;
            }

            int totalPets = petsQuery.Count();
            int totalPages = (int)Math.Ceiling((double)totalPets / pageSize);

            var petsPage = petsQuery
                            .Skip((page - 1) * pageSize)
                            .Take(pageSize)
                            .ToList();

            var petVMList = petsPage.Select(p => new PetViewModel
            {
                PetId = p.PetId,
                PetName = p.PetName,
                Type = p.Type,
                ShortDecription = p.ShortDecription,
                LongDecription = p.LongDecription,
                Price = p.Price,
                IsActive = p.IsActive,
                DanhMucPetName = p.DanhMucPet?.TenDanhMuc ?? "",
                ImagePaths = p.PetImage.Any() ? p.PetImage.Select(img => img.ImagePath).ToList() : new List<string> { "no-image.png" }
            }).ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.Search = search;
            ViewBag.Sort = sort;

            return View(petVMList);
        }


        public ActionResult PetDetail(int id)
            {
                var petDetail = db.Pets
                    .Where(p => p.PetId == id)
                    .Select(p => new PetDetailVM
                    {
                        PetId = p.PetId,
                        PetName = p.PetName,
                        Type = p.Type,
                        ShortDecription = p.ShortDecription,
                        LongDecription = p.LongDecription,
                        Price = p.Price,
                        DanhMucPetName = p.DanhMucPet.TenDanhMuc,
                        ImagePaths = p.PetImage.Select(pi => pi.ImagePath).ToList(),
                        Reviews = p.Review.Select(r => new ReviewVM
                        {
                            ReviewId = r.ReviewId,
                            UserName = r.Users.UserName,
                            Rating = r.Rating,
                            Comment = r.Comment,
                            ReviewDate = r.ReviewDate
                        }).ToList()
                    }).FirstOrDefault();

                return View(petDetail);
            }

        /// <summary>
        /// Gọi API kiểm duyệt bình luận tại http://localhost:8000/predict/
        /// </summary>
        private async Task<double?> GetViolationProbabilityAsync(string comment)
        {
            if (string.IsNullOrWhiteSpace(comment))
                return 0.0;

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri("http://localhost:8000");

                // Body dạng:
                // { "comments": { "1": "noi dung" } }
                var payload = new
                {
                    comments = new Dictionary<string, string>
                    {
                        { "1", comment }
                    }
                };

                string json = JsonConvert.SerializeObject(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                HttpResponseMessage response;
                try
                {
                    response = await client.PostAsync("/predict/", content);
                }
                catch
                {
                    // Nếu API không gọi được thì cho qua, không chặn review
                    return null;
                }

                if (!response.IsSuccessStatusCode)
                    return null;

                var responseJson = await response.Content.ReadAsStringAsync();
                try
                {
                    var obj = JObject.Parse(responseJson);
                    var token = obj["results"]?["1"]?["violation_probability"];
                    if (token == null)
                        return null;
                    return token.Value<double>();
                }
                catch
                {
                    return null;
                }
            }
        }

        [HttpPost]
        public async Task<ActionResult> SubmitReview(int? PetId, int? AccessoryId, int Rating, string Comment)
        {
            // Kiểm tra người dùng đã đăng nhập
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "User");

            // Kiểm tra ít nhất phải có PetId hoặc AccessoryId
            if (PetId == null && AccessoryId == null)
                return new HttpStatusCodeResult(400, "Phải có PetId hoặc AccessoryId");

            // Gọi API kiểm duyệt comment
            var probability = await GetViolationProbabilityAsync(Comment);
            if (probability.HasValue && probability.Value > 0.85)
            {
                TempData["ReviewError"] = "Đánh giá của bạn có chứa nội dung không phù hợp, vui lòng chỉnh sửa lại.";

                if (PetId != null)
                    return RedirectToAction("PetDetail", new { id = PetId });
                if (AccessoryId != null)
                    return RedirectToAction("AccessoryDetail", new { id = AccessoryId });

                return RedirectToAction("Index", "Home");
            }

            int userId = (int)Session["UserId"];

            Review review = new Review
            {
                PetId = PetId,
                AccessoryId = AccessoryId,
                UserId = userId,
                Rating = Rating,
                Comment = Comment,
                ReviewDate = DateTime.Now
            };

            db.Review.Add(review);
            db.SaveChanges();

            // Redirect về trang chi tiết tương ứng
            if (PetId != null)
                return RedirectToAction("PetDetail", new { id = PetId });
            else
                return RedirectToAction("AccessoryDetail", new { id = AccessoryId });
        }

        public ActionResult Accessories(string search = "", string sort = "name-asc", int page = 1, int pageSize = 12)
            {
                var accessoriesQuery = db.Accessory
                                        .Include(a => a.PetAccessoryMapping.Select(m => m.Pet))
                                        .Include(a => a.AccessoryImage)
                                        .AsQueryable();

                // 1. Tìm kiếm theo tên
                if (!string.IsNullOrEmpty(search))
                {
                    accessoriesQuery = accessoriesQuery.Where(a => a.AccessoryName.Contains(search));
                }

                // 2. Sắp xếp
                switch (sort)
                {
                    case "name-asc":
                        accessoriesQuery = accessoriesQuery.OrderBy(a => a.AccessoryName);
                        break;
                    case "name-desc":
                        accessoriesQuery = accessoriesQuery.OrderByDescending(a => a.AccessoryName);
                        break;
                    case "price-asc":
                        accessoriesQuery = accessoriesQuery.OrderBy(a => a.Price);
                        break;
                    case "price-desc":
                        accessoriesQuery = accessoriesQuery.OrderByDescending(a => a.Price);
                        break;
                    default:
                        accessoriesQuery = accessoriesQuery.OrderBy(a => a.AccessoryName);
                        break;
                }

                // 3. Phân trang
                int totalItems = accessoriesQuery.Count();
                int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

                var accessoriesPage = accessoriesQuery
                                       .Skip((page - 1) * pageSize)
                                       .Take(pageSize)
                                       .ToList();

                // 4. Map sang ViewModel
                var accessoryVMList = accessoriesPage.Select(a => new AccessoryVM
                {
                    AccessoryId = a.AccessoryId,
                    AccessoryName = a.AccessoryName,
                    Description = a.Description,
                    Price = a.Price,
                    PetNames = a.PetAccessoryMapping.Select(m => m.Pet.PetName).ToList(),
                    ImagePaths = a.AccessoryImage.Any()
                        ? a.AccessoryImage.Select(img => img.ImagePath).ToList()
                        : new List<string> { "default_accessory.jpg" }
                }).ToList();

                // 5. Truyền dữ liệu ra View
                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = totalPages;
                ViewBag.Search = search;
                ViewBag.Sort = sort;

                return View(accessoryVMList);
            }



        public ActionResult AccessoryDetail(int id)
        {
            // Lấy UserId từ Session để kiểm tra trạng thái yêu thích
            int? userId = Session["UserId"] as int?;

            var accessoryDetail = db.Accessory
                // 1. Dữ liệu liên quan đến thú cưng và hình ảnh (giữ nguyên)
                .Include(a => a.PetAccessoryMapping.Select(m => m.Pet))
                .Include(a => a.AccessoryImage)

                // 2. THÊM BAO GỒM DỮ LIỆU ĐÁNH GIÁ (Review) và TÊN NGƯỜI DÙNG
                .Include(a => a.Review.Select(r => r.Users))

                .Where(a => a.AccessoryId == id)
                .Select(a => new AccessoryVM
                {
                    AccessoryId = a.AccessoryId,
                    AccessoryName = a.AccessoryName,
                    Description = a.Description,
                    Price = a.Price,
                    PetNames = a.PetAccessoryMapping.Select(m => m.Pet.PetName).ToList(),
                    ImagePaths = a.AccessoryImage.Select(pi => pi.ImagePath).ToList(),

                    // 3. THÊM DỮ LIỆU ĐÁNH GIÁ
                    Review = a.Review.ToList(),

                    // 4. (TÙY CHỌN): Thêm logic kiểm tra yêu thích, nếu ViewModel có IsFavorite
                    IsFavorite = userId.HasValue && a.Favorites.Any(f => f.UserId == userId.Value && f.AccessoryId == a.AccessoryId)
                })
                .FirstOrDefault();

            if (accessoryDetail == null)
            {
                return HttpNotFound(); // Xử lý nếu không tìm thấy phụ kiện
            }

            return View(accessoryDetail);
        }
        public ActionResult DanhMucPets(int id, string search = "", string sort = "name-asc", int page = 1)
            {
                int pageSize = 9;

                // 1. Truy vấn theo danh mục
                var petsQuery = db.Pets
                    .Where(p => p.DanhMucPetId == id)
                    .AsQueryable();

                // 2. Tìm kiếm theo tên Pet
                if (!string.IsNullOrEmpty(search))
                {
                    petsQuery = petsQuery.Where(p => p.PetName.Contains(search));
                }

                // 3. Sắp xếp
                switch (sort)
                {
                    case "name-asc":
                        petsQuery = petsQuery.OrderBy(p => p.PetName);
                        break;
                    case "name-desc":
                        petsQuery = petsQuery.OrderByDescending(p => p.PetName);
                        break;
                    case "price-asc":
                        petsQuery = petsQuery.OrderBy(p => p.Price);
                        break;
                    case "price-desc":
                        petsQuery = petsQuery.OrderByDescending(p => p.Price);
                        break;
                    default:
                        petsQuery = petsQuery.OrderBy(p => p.PetName);
                        break;
                }

                // 4. Phân trang
                int totalItems = petsQuery.Count();
                int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

                var petsPage = petsQuery
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                // 5. Map sang ViewModel
                var petVMList = petsPage.Select(p => new PetViewModel
                {
                    PetId = p.PetId,
                    PetName = p.PetName,
                    Type = p.Type,
                    ShortDecription = p.ShortDecription,
                    LongDecription = p.LongDecription,
                    Price = p.Price,
                    DanhMucPetName = p.DanhMucPet?.TenDanhMuc ?? "",
                    ImagePaths = p.PetImage.Any() ? p.PetImage.Select(i => i.ImagePath).ToList() : new List<string> { "no-image.png" }
                }).ToList();

                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = totalPages;
                ViewBag.Search = search;
                ViewBag.Sort = sort;
                ViewBag.CategoryId = id;
                ViewBag.CategoryName = db.DanhMucPet.Find(id)?.TenDanhMuc ?? "Danh mục";

                return View(petVMList);
            }



            public ActionResult DanhMucAccessory(int id, string search = "", string sort = "name-asc", int page = 1)
            {
                int pageSize = 9;

                // Truy vấn cơ bản theo danh mục
                var accessoryQuery = db.Accessory
                    .Where(a => a.DanhMucAccessoryId == id)
                    .AsQueryable();

                // 1. Tìm kiếm theo tên phụ kiện
                if (!string.IsNullOrEmpty(search))
                {
                    accessoryQuery = accessoryQuery.Where(a => a.AccessoryName.Contains(search));
                }

                // 2. Sắp xếp
                switch (sort)
                {
                    case "name-asc":
                        accessoryQuery = accessoryQuery.OrderBy(a => a.AccessoryName);
                        break;
                    case "name-desc":
                        accessoryQuery = accessoryQuery.OrderByDescending(a => a.AccessoryName);
                        break;
                    case "price-asc":
                        accessoryQuery = accessoryQuery.OrderBy(a => a.Price);
                        break;
                    case "price-desc":
                        accessoryQuery = accessoryQuery.OrderByDescending(a => a.Price);
                        break;
                    default:
                        accessoryQuery = accessoryQuery.OrderBy(a => a.AccessoryName);
                        break;
                }

                // 3. Phân trang
                int totalItems = accessoryQuery.Count();
                int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

                var listAccessoryPage = accessoryQuery
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                // 4. Map sang ViewModel
                var accessoryVMList = listAccessoryPage.Select(a => new AccessoryVM
                {
                    AccessoryId = a.AccessoryId,
                    AccessoryName = a.AccessoryName,
                    Description = a.Description,
                    Price = a.Price,
                    PetNames = a.PetAccessoryMapping.Select(m => m.Pet.PetName).ToList(),
                    ImagePaths = a.AccessoryImage.Any() ? a.AccessoryImage.Select(img => img.ImagePath).ToList() : new List<string> { "no-image.png" }
                }).ToList();

                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = totalPages;
                ViewBag.Search = search;
                ViewBag.Sort = sort;
                ViewBag.CategoryId = id;
                ViewBag.CategoryName = db.DanhMucAccessory.Find(id)?.TenDanhMuc ?? "Danh mục phụ kiện";

                return View(accessoryVMList);
            }



        }
    }