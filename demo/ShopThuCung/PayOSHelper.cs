// Trong PayOSHelper.cs

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using ShopThuCung.Models.ViewModel;

namespace ShopThuCung
{
    public static class PayOSHelper
    {
        public static string CreateSignature(string raw, string key)
        {
            if (raw == null) raw = "";
            if (key == null) key = "";

            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key)))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(raw));
                return BitConverter.ToString(hash).Replace("-", "").ToLower();
            }
        }

        public static string CreateWebhookSignature(WebhookData d, string checksumKey)
        {
            if (d == null) return CreateSignature(string.Empty, checksumKey);

            // PayOS yêu cầu sắp xếp các trường theo thứ tự ABC (a-z)
            // Lưu ý: Các trường có giá trị null phải được coi là chuỗi rỗng ("")

            var fields = new Dictionary<string, object>
            {
                { "amount", d.amount },
                { "code", d.code },
                { "counterAccountBankId", d.counterAccountBankId },
                { "counterAccountBankName", d.counterAccountBankName },
                { "counterAccountName", d.counterAccountName },
                { "counterAccountNumber", d.counterAccountNumber },
                { "currency", d.currency },
                { "description", d.description },
                { "orderCode", d.orderCode },
                { "paymentLinkId", d.paymentLinkId },
                { "reference", d.reference },
                { "transactionDateTime", d.transactionDateTime },
                { "virtualAccountName", d.virtualAccountName },
                { "virtualAccountNumber", d.virtualAccountNumber }
            };

            // Sắp xếp theo khóa (tên trường)
            var sortedFields = fields.OrderBy(f => f.Key);

            // Tạo chuỗi raw theo định dạng VALUE1|VALUE2|...
            var values = sortedFields.Select(f => (f.Value ?? "").ToString());

            string raw = string.Join("|", values);

            // Debug: Bạn nên ghi log 'raw' và 'checksumKey' để kiểm tra
            // System.IO.File.WriteAllText("webhook_raw.txt", raw);

            return CreateSignature(raw, checksumKey);
        }
    }
}