using System;
using System.IO;
using System.Linq;
using System.Web.Mvc;
using iTextSharp.text;
using iTextSharp.text.pdf;
using ShopThuCung.Models;

namespace ShopThuCung.Controllers
{
    public class ExportOrderToPDFController : Controller
    {
        private ShopThuCungDBEnti db = new ShopThuCungDBEnti();

        public ActionResult ExportOrderToPDF(int id)
        {
            var order = db.Orders.FirstOrDefault(o => o.OrderId == id);
            var details = db.OrderDetail.Where(x => x.OrderId == id).ToList();
            var bill = db.Bill.FirstOrDefault(b => b.OrderId == id);

            if (order == null)
                return HttpNotFound();

            // Tạo MemoryStream
            MemoryStream workStream = new MemoryStream();
            Document document = new Document(PageSize.A4, 25, 25, 30, 30);

            PdfWriter writer = PdfWriter.GetInstance(document, workStream);
            writer.CloseStream = false;

            // --- FONT HỖ TRỢ TIẾNG VIỆT TỪ WINDOWS ---
            string fontPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
                "arial.ttf" // Font có sẵn trong Windows
            );

            BaseFont bf = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);

            Font titleFont = new Font(bf, 20, Font.BOLD);
            Font normalFont = new Font(bf, 12, Font.NORMAL);
            Font boldFont = new Font(bf, 12, Font.BOLD);

            document.Open();

            // ----------- TIÊU ĐỀ ------------
            Paragraph title = new Paragraph("HÓA ĐƠN THANH TOÁN", titleFont);
            title.Alignment = Element.ALIGN_CENTER;
            document.Add(title);

            document.Add(new Paragraph("\n"));

            // ----------- THÔNG TIN ĐƠN HÀNG ------------
            document.Add(new Paragraph($"Mã đơn hàng: {order.OrderId}", normalFont));
            document.Add(new Paragraph($"Ngày đặt: {order.OrderDate:dd/MM/yyyy HH:mm}", normalFont));
            document.Add(new Paragraph($"Khách hàng: {order.Users?.UserName}", normalFont));
            document.Add(new Paragraph($"Địa chỉ: {order.Address}", normalFont));
            document.Add(new Paragraph($"SĐT: {order.Phone}", normalFont));

            if (bill != null)
            {
                document.Add(new Paragraph($"Ngày thanh toán: {bill.PaymentDate:dd/MM/yyyy HH:mm}", normalFont));
                document.Add(new Paragraph($"Phương thức thanh toán: {bill.PaymentMethod}", normalFont));
                document.Add(new Paragraph($"Trạng thái: {bill.Status}", normalFont));
            }

            document.Add(new Paragraph("\n"));

            // ----------- BẢNG CHI TIẾT ------------
            PdfPTable table = new PdfPTable(4);
            table.WidthPercentage = 100;
            table.SetWidths(new float[] { 50, 15, 15, 20 });

            // Header
            string[] headers = { "Sản phẩm", "Số lượng", "Giá", "Thành tiền" };
            foreach (var h in headers)
            {
                PdfPCell c = new PdfPCell(new Phrase(h, boldFont));
                c.HorizontalAlignment = Element.ALIGN_CENTER;
                c.BackgroundColor = BaseColor.LIGHT_GRAY;
                table.AddCell(c);
            }

            // Dữ liệu
            foreach (var d in details)
            {
                string productName = d.PetId != null ? d.Pet.PetName :
                                     d.AccessoryId != null ? d.Accessory.AccessoryName :
                                     "Không xác định";

                table.AddCell(new Phrase(productName, normalFont));
                table.AddCell(new Phrase(d.Quantity.ToString(), normalFont));
                table.AddCell(new Phrase($"{d.Price:N0}₫", normalFont));
                table.AddCell(new Phrase($"{(d.Price * d.Quantity):N0}₫", normalFont));
            }

            document.Add(table);

            document.Add(new Paragraph("\n"));

            // ----------- TỔNG TIỀN ------------
            Paragraph total = new Paragraph($"Tổng tiền: {order.TotalAmount:N0}₫", new Font(bf, 14, Font.BOLD));
            total.Alignment = Element.ALIGN_RIGHT;
            document.Add(total);

            document.Close();

            byte[] bytes = workStream.ToArray();

            return File(bytes, "application/pdf", $"Order_{order.OrderId}.pdf");
        }
    }
}
