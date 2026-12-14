using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Text.Json.Nodes;

namespace Day6_Nông_Văn_Nguyên.Controllers
{
    [Authorize]
    public class AssistantController : Controller
    {
        private readonly IHttpClientFactory _clientFactory;
        private readonly IConfiguration _configuration;

        public AssistantController(IHttpClientFactory clientFactory, IConfiguration configuration)
        {
            _clientFactory = clientFactory;
            _configuration = configuration;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("Chat")]
        [RequestSizeLimit(65536)]
        public async Task<IActionResult> Ask([FromForm] string[] messages, CancellationToken cancellationToken)
        {
            // Tối đa 3 lượt hỏi đáp trước và câu hỏi hiện tại.
            if (messages.Length is < 1 or > 7 || messages.Length % 2 == 0 ||
                messages.Any(m => string.IsNullOrWhiteSpace(m) || m.Length > 2000))
            {
                return BadRequest("Mỗi tin nhắn cần từ 1 đến 2.000 ký tự.");
            }

            var key = _configuration["Gemini:ApiKey"];
            if (string.IsNullOrWhiteSpace(key))
            {
                return StatusCode(503, "Máy chủ chưa cấu hình khóa Gemini.");
            }

            var client = _clientFactory.CreateClient("Gemini");
            client.DefaultRequestHeaders.Add("x-goog-api-key", key);
            var model = _configuration["Gemini:Model"];
            if (string.IsNullOrWhiteSpace(model))
            {
                return StatusCode(503, "Máy chủ chưa cấu hình tên mô hình Gemini.");
            }

            // Tiền tố ./ giữ dấu hai chấm trong đường dẫn tương đối của HttpClient.
            var endpoint = $"./{Uri.EscapeDataString(model.Trim())}:generateContent";
            var request = new
            {
                systemInstruction = new { parts = new[] { new { text = _configuration["Gemini:Instruction"] } } },
                contents = messages.Select((message, index) => new
                {
                    role = index % 2 == 0 ? "user" : "model",
                    parts = new[] { new { text = message } }
                }),
                generationConfig = new { maxOutputTokens = 2048 }
            };

            try
            {
                using var response = await client.PostAsJsonAsync(endpoint, request, cancellationToken);
                if ((int)response.StatusCode == 429)
                {
                    return StatusCode(503, "Gemini đã đạt giới hạn sử dụng. Vui lòng thử lại sau.");
                }
                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(502, "Gemini từ chối yêu cầu. Hãy kiểm tra khóa API và tên mô hình.");
                }

                var data = await response.Content.ReadFromJsonAsync<JsonNode>(cancellationToken);
                if (data?["candidates"] is JsonArray { Count: > 0 } candidates &&
                    candidates[0]?["content"]?["parts"] is JsonArray parts)
                {
                    var answer = string.Concat(parts.Where(p => p?["thought"] == null)
                        .Select(p => p?["text"]?.ToString())).Trim();
                    if (answer.Length > 0)
                    {
                        return Json(new { answer });
                    }
                }
                return StatusCode(502, "Gemini chưa trả về câu trả lời. Hãy thử diễn đạt lại.");
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return StatusCode(504, "Gemini phản hồi quá lâu. Hãy thử lại.");
            }
            catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or InvalidOperationException)
            {
                return StatusCode(502, "Không nhận được phản hồi hợp lệ từ Gemini.");
            }
        }
    }
}
