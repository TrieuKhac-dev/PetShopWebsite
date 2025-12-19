using Newtonsoft.Json;
using ShopThuCung.Models;
using ShopThuCung.Models.ViewModel;
using System;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using QRCoder;
using System.Drawing;
using System.Drawing.Imaging;

namespace ShopThuCung.Controllers
{
    public class PayOSController : Controller
    {
        private readonly ShopThuCungDBEnti db = new ShopThuCungDBEnti();

        private string ClientId => ConfigurationManager.AppSettings["PAYOS_CLIENT_ID"];
        private string ApiKey => ConfigurationManager.AppSettings["PAYOS_API_KEY"];
        private string ChecksumKey => ConfigurationManager.AppSettings["PAYOS_CHECKSUM_KEY"];
        private string ReturnUrl => ConfigurationManager.AppSettings["PAYOS_RETURN_URL"];
        private string CancelUrl => ConfigurationManager.AppSettings["PAYOS_CANCEL_URL"];

        // Tạo Payment Link + redirect sang PayOS
        public ActionResult CreatePayment(int billId)
        {
            var bill = db.Bill.Find(billId);
            if (bill == null) return HttpNotFound();

            var body = new
            {
                orderCode = bill.BillId,
                amount = (int)bill.TotalAmount,
                description = $"Thanh toán hóa đơn #{bill.BillId}",
                returnUrl = ReturnUrl,
                cancelUrl = CancelUrl
            };

            string json = JsonConvert.SerializeObject(body);

            var request = (HttpWebRequest)WebRequest.Create("https://api-merchant.payos.vn/v2/payment-requests");
            request.Method = "POST";
            request.ContentType = "application/json";
            request.Headers.Add("x-client-id", ClientId);
            request.Headers.Add("x-api-key", ApiKey);

            using (var w = new StreamWriter(request.GetRequestStream()))
                w.Write(json);

            string responseText;
            using (var res = request.GetResponse())
            using (var reader = new StreamReader(res.GetResponseStream()))
                responseText = reader.ReadToEnd();

            var payRes = JsonConvert.DeserializeObject<PaymentResponse>(responseText);
            if (payRes?.data?.checkoutUrl == null)
                return Content("PayOS trả về lỗi: " + responseText);

            // redirect sang PayOS
            return Redirect(payRes.data.checkoutUrl);
        }

        // Sinh QR code từ Payment Link
        public ActionResult CreatePaymentQR(int billId)
        {
            var bill = db.Bill.Find(billId);
            if (bill == null) return HttpNotFound();

            var body = new
            {
                orderCode = bill.BillId,
                amount = (int)bill.TotalAmount,
                description = $"Thanh toán hóa đơn #{bill.BillId}",
                returnUrl = ReturnUrl,
                cancelUrl = CancelUrl
            };

            string json = JsonConvert.SerializeObject(body);

            var request = (HttpWebRequest)WebRequest.Create("https://api-merchant.payos.vn/v2/payment-requests");
            request.Method = "POST";
            request.ContentType = "application/json";
            request.Headers.Add("x-client-id", ClientId);
            request.Headers.Add("x-api-key", ApiKey);

            using (var w = new StreamWriter(request.GetRequestStream()))
                w.Write(json);

            string responseText;
            using (var res = request.GetResponse())
            using (var reader = new StreamReader(res.GetResponseStream()))
                responseText = reader.ReadToEnd();

            var payRes = JsonConvert.DeserializeObject<PaymentResponse>(responseText);
            if (payRes?.data?.checkoutUrl == null)
                return Content("PayOS trả về lỗi: " + responseText);

            // 🔥 Tạo QR code
            using (var qrGenerator = new QRCodeGenerator())
            using (var qrData = qrGenerator.CreateQrCode(payRes.data.checkoutUrl, QRCodeGenerator.ECCLevel.Q))
            using (var qrCode = new QRCode(qrData))
            using (var bitmap = qrCode.GetGraphic(20))
            using (var ms = new MemoryStream())
            {
                bitmap.Save(ms, ImageFormat.Png);
                return File(ms.ToArray(), "image/png");
            }
        }

        // Webhook nhận từ PayOS
        [HttpPost]
        [AllowAnonymous]
        [ValidateInput(false)]
        public ActionResult Webhook()
        {
            // 1. Đọc payload
            string json;
            using (var reader = new StreamReader(Request.InputStream))
            {
                json = reader.ReadToEnd();
            }

            // Ghi log dữ liệu thô để debug nếu cần
            // System.IO.File.WriteAllText(Server.MapPath("~/App_Data/PayOS_Webhook_Raw.txt"), json);

            var req = JsonConvert.DeserializeObject<WebhookRequest>(json);

            if (req == null || req.data == null)
                return new HttpStatusCodeResult(400, "Invalid payload");

            // 2. Xác thực chữ ký
            string mySign = PayOSHelper.CreateWebhookSignature(req.data, ChecksumKey);

            // Ghi log chữ ký để debug
            // System.IO.File.WriteAllText(Server.MapPath("~/App_Data/PayOS_Webhook_Signs.txt"), $"MySign: {mySign}\nReceived: {req.signature}");

            if (mySign != req.signature)
                return new HttpStatusCodeResult(400, "Invalid signature");

            // 3. Xử lý logic
            // Chuyển orderCode từ PayOS (kiểu int) thành OrderId/BillId
            var billId = req.data.orderCode;
            var bill = db.Bill.Include("Orders").FirstOrDefault(b => b.BillId == billId);

            if (bill == null)
                return new HttpStatusCodeResult(404, "Bill not found");

            // So sánh số tiền (dùng long cho chắc chắn)
            if ((long)bill.TotalAmount != req.data.amount)
                return new HttpStatusCodeResult(400, "Amount mismatch");

            // Cập nhật trạng thái
            bill.Status = "Đã thanh toán";
            bill.PaymentDate = DateTime.Now;

            // Cập nhật TotalAmount cho Orders (thực ra chỉ cần cập nhật trạng thái đơn hàng)
            if (bill.Orders != null)
                bill.Orders.TotalAmount = bill.TotalAmount; // Đánh dấu đơn hàng đã thanh toán

            // *Thêm: Nếu bạn có trường Status trong Orders, hãy cập nhật nó ở đây*

            db.SaveChanges();

            return new HttpStatusCodeResult(200);
        }

        public ActionResult Success() => View();
        public ActionResult Cancel() => View();
    }
}
