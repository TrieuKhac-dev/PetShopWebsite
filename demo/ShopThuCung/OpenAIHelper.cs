using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RestSharp;

namespace ShopThuCung
{
    public class OpenAIHelper
    {

        private readonly string apiKey;
        private readonly HttpClient client;

        public OpenAIHelper()
        {
            apiKey = System.Configuration.ConfigurationManager.AppSettings["OpenAIKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new Exception("OpenAI API key chưa được cấu hình.");

            client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("Authorization", "Bearer " + apiKey);
        }

        public async Task<string> AskChatGPTAsync(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt))
                return "Vui lòng nhập câu hỏi.";

            int retries = 3;
            int delay = 2000;

            for (int i = 0; i < retries; i++)
            {
                try
                {
                    var body = new
                    {
                        model = "gpt-4o-mini",
                        messages = new[]
                        {
                            new { role = "user", content = prompt }
                        }
                    };

                    var jsonBody = JsonConvert.SerializeObject(body);
                    var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                    var response = await client.PostAsync("https://api.openai.com/v1/chat/completions", content);

                    if (response.StatusCode == (System.Net.HttpStatusCode)429)
                    {
                        await Task.Delay(2000);
                        continue;
                    }


                    if (!response.IsSuccessStatusCode)
                        return $"OpenAI trả về lỗi: {response.StatusCode}";

                    var respContent = await response.Content.ReadAsStringAsync();
                    var json = JObject.Parse(respContent);

                    if (json["error"] != null)
                        return $"OpenAI trả về lỗi: {json["error"]?["message"]?.ToString()}";

                    var answer = json["choices"]?[0]?["message"]?["content"]?.ToString();
                    if (string.IsNullOrWhiteSpace(answer))
                        return "OpenAI không trả về câu trả lời.";

                    return answer.Trim();
                }
                catch (Exception ex)
                {
                    if (i == retries - 1)
                        return $"Có lỗi xảy ra khi gọi OpenAI: {ex.Message}";
                    await Task.Delay(delay);
                }
            }

            return "OpenAI đang quá tải, vui lòng thử lại sau.";
        }
    }
    
}