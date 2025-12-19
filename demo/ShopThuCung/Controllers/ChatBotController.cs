using System;
using System.Linq;
using System.Web.Mvc;
using ShopThuCung.Models;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Data.Entity;

namespace ShopThuCung.Controllers
{
    public class ChatBotController : Controller
    {
        private readonly ShopThuCungDBEnti db = new ShopThuCungDBEnti();

        [HttpGet]
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public JsonResult Ask(string message)
        {
            string authority = Request.Url.GetLeftPart(UriPartial.Authority);
            string reply = GenerateReply(message, authority);
            return Json(new { response = reply }, JsonRequestBehavior.AllowGet);
        }

        private string GenerateReply(string message, string authority)
        {
            // --- Hàm cục bộ (Local Function) helper để tạo phản hồi chuẩn Markdown và gợi ý ---
            // Chỉ có một định nghĩa để tránh lỗi trùng tên/overload trong C# 7.3, sử dụng suggestions = null khi không cần.
            string FormatReply(string text, string[] suggestions)
            {
                string result = text.Trim();
                // Chỉ thêm gợi ý nếu suggestions khác null và có phần tử
                if (suggestions != null && suggestions.Length > 0)
                {
                    // Dùng ký tự đặc biệt '|||' để Front-end tách chuỗi gợi ý (Quick Replies)
                    // Lọc bỏ các phần tử rỗng
                    result += "\n\n|||" + string.Join("|", suggestions.Where(s => !string.IsNullOrWhiteSpace(s)));
                }
                return result;
            }

            // --- BẮT ĐẦU LOGIC CHATBOT ---

            if (string.IsNullOrWhiteSpace(message))
                return FormatReply("Xin chào! Bạn có thể hỏi tôi về thú cưng, phụ kiện hoặc danh mục.", new[] { "Danh mục Pet", "Danh mục Phụ kiện", "Hỏi về giá" });

            message = message.ToLower().Trim();

            // --- Tải dữ liệu an toàn và tối ưu (Eager Loading) ---
            var pets = db.Pets
                .Include(p => p.DanhMucPet)
                .Include(p => p.PetImage)
                .ToList();
            var accessories = db.Accessory
                .Include(a => a.DanhMucAccessory)
                .Include(a => a.AccessoryImage)
                .ToList();
            var petCategories = db.DanhMucPet.ToList();
            var accessoryCategories = db.DanhMucAccessory.ToList();

            string[] defaultSuggestions = { "Danh mục Pet", "Danh mục Phụ kiện", "Dịch vụ Grooming" };

            // 1. Chào hỏi
            if (message.Contains("xin chào") || message.Contains("hello") || message.Contains("chào"))
                return FormatReply("Xin chào! Tôi là trợ lý của ShopPet. Bạn muốn mua thú cưng hay xem phụ kiện nào?", defaultSuggestions);

            // 2. Xử lý danh mục chung
            if (message.Contains("danh mục") || message.Contains("loại pet") || message.Contains("loại phụ kiện"))
            {
                var petCats = petCategories.Select(d => d.TenDanhMuc).ToList();
                var accCats = accessoryCategories.Select(d => d.TenDanhMuc).ToList();

                string petList = string.Join(", ", petCats.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => $"**{c}**"));
                string accList = string.Join(", ", accCats.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => $"**{c}**"));

                string reply = $"Hiện tại chúng tôi có:\n" +
                               $"- Danh mục Thú Cưng: {petList}\n" +
                               $"- Danh mục Phụ Kiện: {accList}\n" +
                               "Bạn muốn xem danh sách sản phẩm thuộc loại nào?";

                string[] catSuggestions = petCats.Take(2).Concat(accCats.Take(2)).Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();

                return FormatReply(reply, catSuggestions.Length > 0 ? catSuggestions : defaultSuggestions);
            }

            // 3. Xử lý tìm kiếm theo Danh mục/Loại
            foreach (var cat in petCategories.Where(c => !string.IsNullOrWhiteSpace(c.TenDanhMuc)))
            {
                if (message.Contains(cat.TenDanhMuc.ToLower()))
                {
                    var petsByType = pets.Where(p => p.DanhMucPet?.TenDanhMuc == cat.TenDanhMuc).ToList();
                    if (petsByType.Any())
                    {
                        string categoryUrl = Url.Action("Pets", "Shop", new { categoryId = cat.DanhMucPetId }) ?? "/Shop/Pets";
                        string fullCategoryUrl = authority + categoryUrl;

                        string list = string.Join("\n* ", petsByType.Select(p => $"{p.PetName} (**{p.Price:N0} VNĐ**)"));

                        string reply = $"Chúng tôi có **{petsByType.Count}** loại **{cat.TenDanhMuc}** hiện có:\n* {list}";

                        string[] catSuggestions = { $"Chi tiết {petsByType.First().PetName}", "Tìm Pet dưới 5 triệu" };

                        return FormatReply(reply + $"\n\n[Xem tất cả {cat.TenDanhMuc}]({fullCategoryUrl})", catSuggestions);
                    }
                    else
                    {
                        return FormatReply($"Xin lỗi, hiện tại chúng tôi chưa có thú cưng loại **{cat.TenDanhMuc}** nào.", defaultSuggestions);
                    }
                }
            }

            foreach (var cat in accessoryCategories.Where(c => !string.IsNullOrWhiteSpace(c.TenDanhMuc)))
            {
                if (message.Contains(cat.TenDanhMuc.ToLower()))
                {
                    var accsByType = accessories.Where(a => a.DanhMucAccessory?.TenDanhMuc == cat.TenDanhMuc).ToList();
                    if (accsByType.Any())
                    {
                        string categoryUrl = Url.Action("Accessories", "Shop", new { categoryId = cat.DanhMucAccessoryId }) ?? "/Shop/Accessories";
                        string fullCategoryUrl = authority + categoryUrl;

                        string list = string.Join("\n* ", accsByType.Select(a => $"{a.AccessoryName} (**{a.Price:N0} VNĐ**)"));

                        string reply = $"Chúng tôi có **{accsByType.Count}** loại phụ kiện **{cat.TenDanhMuc}** hiện có:\n* {list}";

                        string[] catSuggestions = { $"Chi tiết {accsByType.First().AccessoryName}", "Phụ kiện cho Mèo" };

                        return FormatReply(reply + $"\n\n[Xem tất cả {cat.TenDanhMuc}]({fullCategoryUrl})", catSuggestions);
                    }
                    else
                    {
                        return FormatReply($"Xin lỗi, hiện tại chúng tôi chưa có phụ kiện loại **{cat.TenDanhMuc}** nào.", defaultSuggestions);
                    }
                }
            }

            bool isSimple = message.Contains("mô tả đơn giản");
            bool isMedium = message.Contains("mô tả trung bình");
            bool isComplex = message.Contains("mô tả phức tạp");

            // 4. Xử lý thông tin Pet/Accessory (Tra cứu từng sản phẩm)
            var foundPet = pets.FirstOrDefault(p =>
                (p.PetName != null && message.Contains(p.PetName.ToLower())) ||
                (p.Type != null && message.Contains(p.Type.ToLower()))
            );

            if (foundPet != null)
            {
                string priceFormatted = $"{foundPet.Price:N0} VNĐ";
                string petUrl = Url.Action("PetDetail", "Shop", new { id = foundPet.PetId }) ?? "/Shop/PetDetail/";
                string fullPetUrl = authority + petUrl;

                string reply;
                string shortDesc = foundPet.ShortDecription ?? "Đang cập nhật mô tả ngắn.";
                string longDesc = foundPet.LongDecription ?? "Đang cập nhật mô tả chi tiết.";

                if (isSimple || (!isMedium && !isComplex))
                {
                    reply = $"**{foundPet.PetName}** - {shortDesc}. Giá: **{priceFormatted}**.";
                }
                else if (isMedium)
                {
                    var image = foundPet.PetImage.FirstOrDefault()?.ImagePath ?? "không có hình ảnh";
                    reply = $"**{foundPet.PetName}** ({foundPet.Type})\n" +
                            $"- Mô tả: {shortDesc}\n" +
                            $"- Giá: **{priceFormatted}**\n" +
                            $"- Hình ảnh nổi bật: {image}\n" +
                            $"- Tính cách: thân thiện, phù hợp với gia đình.";
                }
                else
                {
                    var images = foundPet.PetImage.Any() ? "Có sẵn nhiều hình ảnh" : "không có hình ảnh";
                    reply = $"**{foundPet.PetName}** ({foundPet.Type}) - **{foundPet.DanhMucPet?.TenDanhMuc ?? "Chưa rõ"}**\n" +
                            $"- Mô tả: {longDesc}\n" +
                            $"- Giá: **{priceFormatted}**\n" +
                            $"- Hình ảnh: {images}\n" +
                            $"- Ưu điểm: dễ huấn luyện, khỏe mạnh.";
                }

                string[] petSuggestions = { "Mua Pet này", "Dịch vụ tiêm phòng", $"Tất cả {foundPet.DanhMucPet?.TenDanhMuc ?? "Pet"}" };
                return FormatReply(reply + $"\n\n[Xem chi tiết sản phẩm]({fullPetUrl})", petSuggestions);
            }

            var foundAccessory = accessories.FirstOrDefault(a => a.AccessoryName != null && message.Contains(a.AccessoryName.ToLower()));

            if (foundAccessory != null)
            {
                string priceFormatted = $"{foundAccessory.Price:N0} VNĐ";
                string accessoryUrl = Url.Action("AccessoryDetail", "Shop", new { id = foundAccessory.AccessoryId }) ?? "/Shop/AccessoryDetail/";
                string fullAccessoryUrl = authority + accessoryUrl;

                string reply;
                string description = foundAccessory.Description ?? "Đang cập nhật mô tả.";

                if (isSimple || (!isMedium && !isComplex))
                {
                    reply = $"**{foundAccessory.AccessoryName}** - {description}. Giá: **{priceFormatted}**.";
                }
                else
                {
                    var images = foundAccessory.AccessoryImage.Any() ? "Có sẵn nhiều hình ảnh" : "không có hình ảnh";
                    reply = $"**{foundAccessory.AccessoryName}**\n" +
                            $"- Mô tả: {description}\n" +
                            $"- Giá: **{priceFormatted}**\n" +
                            $"- Hình ảnh: {images}\n" +
                            $"- Công dụng: Bền, an toàn, tiện lợi.";
                }

                string[] accSuggestions = { "Mua phụ kiện này", "Dịch vụ Grooming", $"Phụ kiện loại {foundAccessory.DanhMucAccessory?.TenDanhMuc ?? "khác"}" };
                return FormatReply(reply + $"\n\n[Xem chi tiết sản phẩm]({fullAccessoryUrl})", accSuggestions);
            }

            // 5. Xử lý tìm kiếm theo giá
            if (message.Contains("giá") || message.Contains("bao nhiêu") || message.Contains("dưới") || message.Contains("trên"))
            {
                decimal minPrice = 0, maxPrice = decimal.MaxValue;
                var priceMatches = Regex.Matches(message, @"(\d{3,})(tr|k)?").Cast<Match>().ToList();

                decimal val = 0;
                if (priceMatches.Any())
                {
                    string rawVal = priceMatches.Last().Groups[1].Value;
                    string unit = priceMatches.Last().Groups[2].Value;
                    if (decimal.TryParse(rawVal, out val))
                    {
                        if (unit == "tr") val *= 1000000;
                        else if (unit == "k" && val < 1000) val *= 1000;
                    }
                }

                if (val > 0)
                {
                    if (message.Contains("dưới")) maxPrice = val;
                    else if (message.Contains("trên")) minPrice = val;
                    else if (message.Contains("giá") && !message.Contains("bao nhiêu"))
                    {
                        maxPrice = val;
                        minPrice = 0;
                    }
                }

                if (val == 0 && (message.Contains("dưới") || message.Contains("trên")))
                {
                    return FormatReply("Bạn muốn tìm thú cưng hoặc phụ kiện có giá **dưới** bao nhiêu, hoặc **trên** bao nhiêu? (Ví dụ: dưới 5 triệu)", defaultSuggestions);
                }

                if (val > 0)
                {
                    var petsInRange = pets.Where(p => p.Price >= minPrice && p.Price <= maxPrice).ToList();
                    var accInRange = accessories.Where(a => a.Price >= minPrice && a.Price <= maxPrice).ToList();

                    string reply = "";
                    string range = (minPrice == 0 && maxPrice == decimal.MaxValue) ? "Tất cả" :
                                   (minPrice == 0) ? $"Dưới **{maxPrice:N0} VNĐ**" :
                                   (maxPrice == decimal.MaxValue) ? $"Trên **{minPrice:N0} VNĐ**" :
                                   $"Từ **{minPrice:N0} VNĐ** đến **{maxPrice:N0} VNĐ**";

                    if (petsInRange.Any())
                    {
                        string list = string.Join("\n* ", petsInRange.Select(p => $"{p.PetName} (**{p.Price:N0} VNĐ**)"));
                        reply += $"**[THÚ CƯNG]** Phù hợp ({range}):\n* {list}\n\n";
                    }

                    if (accInRange.Any())
                    {
                        string list = string.Join("\n* ", accInRange.Select(a => $"{a.AccessoryName} (**{a.Price:N0} VNĐ**)"));
                        reply += $"**[PHỤ KIỆN]** Phù hợp ({range}):\n* {list}";
                    }

                    if (string.IsNullOrWhiteSpace(reply))
                    {
                        return FormatReply($"Hiện không có thú cưng hoặc phụ kiện nào phù hợp với mức giá **{range}**.", defaultSuggestions);
                    }

                    return FormatReply(reply, new[] { "Tìm Pet dưới 3 triệu", "Phụ kiện cho chó" });
                }
            }

            // 6. Phản hồi mặc định cuối cùng
            string petListAll = string.Join(", ", pets.Select(p => $"{p.PetName}").Take(3));
            return FormatReply($"Xin lỗi, tôi chưa hiểu yêu cầu. Bạn có thể hỏi về các thú cưng hiện có như: {petListAll}. Hoặc hỏi: **Danh mục Pet**.", defaultSuggestions);
        }
    }
}