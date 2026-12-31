using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Source.Models.AI;

namespace Source.Services
{
    /// <summary>
    /// Cấu hình Gemini, đọc từ mục "Gemini" (appsettings / User Secrets).
    /// API key KHÔNG để trong appsettings.json: đặt bằng `dotnet user-secrets set "Gemini:ApiKey" "..."`
    /// hoặc biến môi trường GEMINI_API_KEY.
    /// </summary>
    public class GeminiOptions
    {
        public string? ApiKey { get; set; }

        // Mã model Gemini, ví dụ "gemini-3.8-flash". Đổi được trong cấu hình mà không cần sửa code.
        public string Model { get; set; } = "gemini-3.8-flash";

        public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta";

        public int TimeoutSeconds { get; set; } = 120;
    }

    /// <summary>
    /// Client dùng chung để gọi Gemini API (REST generateContent) và nhận về JSON theo schema.
    /// Lỗi được đổi thành CvAiAnalysisException với thông báo tiếng Việt.
    /// </summary>
    public class GeminiJsonClient
    {
        private const int MaxOutputTokens = 16_384;

        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

        private readonly HttpClient _httpClient;
        private readonly GeminiOptions _options;
        private readonly ILogger<GeminiJsonClient> _logger;

        public GeminiJsonClient(HttpClient httpClient, IOptions<GeminiOptions> options, ILogger<GeminiJsonClient> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;
            _httpClient.Timeout = TimeSpan.FromSeconds(Math.Clamp(_options.TimeoutSeconds, 10, 600));
        }

        // Tiền tố ModelVersion của mọi kết quả do Gemini tạo (dùng để nhận ra kết quả AI).
        public const string ModelVersionPrefix = "gemini:";

        // Tên model, ghi vào cột ModelVersion (tối đa 50 ký tự).
        public string ModelVersion
        {
            get
            {
                string version = ModelVersionPrefix + _options.Model.Trim();
                return version.Length <= 50 ? version : version[..50];
            }
        }

        // Gửi yêu cầu và đọc kết quả JSON thành T. Ném CvAiAnalysisException khi thất bại.
        public async Task<T> GenerateJsonAsync<T>(string systemPrompt, string userText, JsonObject schema, CancellationToken cancellationToken = default)
            where T : class
        {
            string apiKey = ResolveApiKey();

            // Gửi theo cú pháp structured output hiện tại; nếu API không nhận trường mới thì gửi lại theo cú pháp cũ.
            using HttpResponseMessage response = await SendAsync(apiKey, BuildRequest(systemPrompt, userText, schema, legacyFormat: false), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.StatusCode == HttpStatusCode.BadRequest && body.Contains("responseFormat", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation("Gemini không nhận generationConfig.responseFormat, gửi lại bằng responseMimeType/responseJsonSchema.");
                using HttpResponseMessage legacyResponse = await SendAsync(apiKey, BuildRequest(systemPrompt, userText, schema, legacyFormat: true), cancellationToken);
                string legacyBody = await legacyResponse.Content.ReadAsStringAsync(cancellationToken);
                return ParseResponse<T>(legacyResponse.StatusCode, legacyBody);
            }

            return ParseResponse<T>(response.StatusCode, body);
        }

        // ===== Hàm tạo schema (kiểu viết thường theo JSON Schema) =====

        public static JsonObject Str() => new JsonObject { ["type"] = "string" };

        // Khai báo schema: mảng chuỗi.
        public static JsonObject StrArray() => new JsonObject { ["type"] = "array", ["items"] = Str() };

        // Khai báo schema: số nguyên trong khoảng.
        public static JsonObject Int(int min, int max) => new JsonObject { ["type"] = "integer", ["minimum"] = min, ["maximum"] = max };

        // Khai báo schema: số thực trong khoảng.
        public static JsonObject Num(double min, double max) => new JsonObject { ["type"] = "number", ["minimum"] = min, ["maximum"] = max };

        // Khai báo schema: mảng của một kiểu phần tử.
        public static JsonObject ArrayOf(JsonObject item) => new JsonObject { ["type"] = "array", ["items"] = item };

        // Đối tượng với mọi thuộc tính đều bắt buộc.
        public static JsonObject Obj(JsonObject properties) => new JsonObject
        {
            ["type"] = "object",
            ["properties"] = properties,
            ["required"] = new JsonArray(properties.Select(p => (JsonNode)JsonValue.Create(p.Key)!).ToArray())
        };

        // ===== Gửi yêu cầu =====

        private async Task<HttpResponseMessage> SendAsync(string apiKey, JsonObject requestBody, CancellationToken cancellationToken)
        {
            string url = $"{_options.BaseUrl.TrimEnd('/')}/models/{Uri.EscapeDataString(_options.Model.Trim())}:generateContent";
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Add("x-goog-api-key", apiKey);
            request.Content = new StringContent(requestBody.ToJsonString(), Encoding.UTF8, "application/json");

            try
            {
                return await _httpClient.SendAsync(request, cancellationToken);
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new CvAiAnalysisException("Gemini phản hồi quá lâu, vui lòng thử lại sau.", ex);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "Không kết nối được tới Gemini API");
                throw new CvAiAnalysisException("Không kết nối được tới Gemini. Kiểm tra kết nối mạng của máy chủ.", ex);
            }
        }

        // Dựng nội dung yêu cầu gửi Gemini. legacyFormat dùng tên trường của phiên bản API cũ.
        private static JsonObject BuildRequest(string systemPrompt, string userText, JsonObject schema, bool legacyFormat)
        {
            JsonObject generationConfig = new JsonObject { ["maxOutputTokens"] = MaxOutputTokens };
            JsonNode schemaCopy = schema.DeepClone();
            if (legacyFormat)
            {
                generationConfig["responseMimeType"] = "application/json";
                generationConfig["responseJsonSchema"] = schemaCopy;
            }
            else
            {
                generationConfig["responseFormat"] = new JsonObject
                {
                    ["text"] = new JsonObject
                    {
                        ["mimeType"] = "APPLICATION_JSON",
                        ["schema"] = schemaCopy
                    }
                };
            }

            return new JsonObject
            {
                ["systemInstruction"] = new JsonObject
                {
                    ["parts"] = new JsonArray(new JsonObject { ["text"] = systemPrompt })
                },
                ["contents"] = new JsonArray(new JsonObject
                {
                    ["role"] = "user",
                    ["parts"] = new JsonArray(new JsonObject { ["text"] = userText })
                }),
                ["generationConfig"] = generationConfig
            };
        }

        // ===== Đọc phản hồi =====

        // Cách chạy: mã lỗi HTTP đổi thành thông báo tiếng Việt -> kiểm tra bị chặn hoặc bị cắt giữa chừng
        // -> ghép phần chữ -> đọc JSON thành đối tượng.
        private T ParseResponse<T>(HttpStatusCode statusCode, string body) where T : class
        {
            if ((int)statusCode >= 400)
            {
                string apiMessage = ReadApiErrorMessage(body);
                _logger.LogWarning("Gemini API trả lỗi {StatusCode}: {Message}", (int)statusCode, apiMessage);
                throw new CvAiAnalysisException(statusCode switch
                {
                    HttpStatusCode.BadRequest when apiMessage.Contains("API key", StringComparison.OrdinalIgnoreCase)
                        => "API key Gemini không hợp lệ. Kiểm tra cấu hình Gemini:ApiKey.",
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                        => "API key Gemini không có quyền gọi model này. Kiểm tra lại key trong Google AI Studio.",
                    HttpStatusCode.NotFound
                        => $"Không tìm thấy model Gemini \"{_options.Model}\". Kiểm tra cấu hình Gemini:Model.",
                    HttpStatusCode.TooManyRequests
                        => "Đã vượt hạn mức gọi Gemini, vui lòng thử lại sau ít phút.",
                    >= HttpStatusCode.InternalServerError
                        => "Gemini đang gặp sự cố, vui lòng thử lại sau.",
                    _ => "Gemini từ chối yêu cầu: " + apiMessage
                });
            }

            using JsonDocument document = JsonDocument.Parse(body);
            JsonElement root = document.RootElement;

            if (root.TryGetProperty("promptFeedback", out JsonElement feedback)
                && feedback.TryGetProperty("blockReason", out JsonElement blockReason))
            {
                throw new CvAiAnalysisException($"Gemini từ chối xử lý nội dung này ({blockReason.GetString()}).");
            }

            if (!root.TryGetProperty("candidates", out JsonElement candidates) || candidates.GetArrayLength() == 0)
            {
                throw new CvAiAnalysisException("Gemini không trả về kết quả.");
            }

            JsonElement candidate = candidates[0];
            string finishReason = candidate.TryGetProperty("finishReason", out JsonElement reason) ? reason.GetString() ?? "" : "";
            if (finishReason == "MAX_TOKENS")
            {
                throw new CvAiAnalysisException("Kết quả của Gemini bị cắt giữa chừng do quá dài. Vui lòng thử lại.");
            }
            if (finishReason is not ("" or "STOP"))
            {
                throw new CvAiAnalysisException($"Gemini dừng xử lý ({finishReason}).");
            }

            // Ghép các phần chữ của câu trả lời, bỏ qua phần "suy nghĩ" (thought) nếu có.
            StringBuilder text = new StringBuilder();
            if (candidate.TryGetProperty("content", out JsonElement content) && content.TryGetProperty("parts", out JsonElement parts))
            {
                foreach (JsonElement part in parts.EnumerateArray())
                {
                    bool isThought = part.TryGetProperty("thought", out JsonElement thought) && thought.ValueKind == JsonValueKind.True;
                    if (!isThought && part.TryGetProperty("text", out JsonElement partText))
                    {
                        text.Append(partText.GetString());
                    }
                }
            }

            string json = StripCodeFence(text.ToString());
            try
            {
                T? result = JsonSerializer.Deserialize<T>(json, JsonOptions);
                return result ?? throw new CvAiAnalysisException("Kết quả của Gemini trống, vui lòng thử lại.");
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Không đọc được JSON từ Gemini: {Json}", json.Length > 500 ? json[..500] : json);
                throw new CvAiAnalysisException("Kết quả của Gemini không đúng định dạng, vui lòng thử lại.", ex);
            }
        }

        // Lấy API key từ cấu hình, không có thì từ biến môi trường; thiếu cả hai thì báo lỗi.
        private string ResolveApiKey()
        {
            string? apiKey = string.IsNullOrWhiteSpace(_options.ApiKey)
                ? Environment.GetEnvironmentVariable("GEMINI_API_KEY")
                : _options.ApiKey;
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new CvAiAnalysisException("Chưa cấu hình API key Gemini (Gemini:ApiKey trong User Secrets hoặc biến môi trường GEMINI_API_KEY).");
            }
            return apiKey.Trim();
        }

        // Lấy câu báo lỗi trong phản hồi của Gemini.
        private static string ReadApiErrorMessage(string body)
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(body);
                if (document.RootElement.TryGetProperty("error", out JsonElement error)
                    && error.TryGetProperty("message", out JsonElement message))
                {
                    return message.GetString() ?? body;
                }
            }
            catch (JsonException)
            {
                // Thân lỗi không phải JSON: trả nguyên văn (đã cắt ngắn) bên dưới.
            }
            return body.Length > 300 ? body[..300] : body;
        }

        // Một số model bọc JSON trong ```json ... ```; bỏ lớp bọc đó nếu có.
        private static string StripCodeFence(string text)
        {
            string trimmed = text.Trim();
            if (trimmed.StartsWith("```"))
            {
                int firstNewLine = trimmed.IndexOf('\n');
                int lastFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);
                if (firstNewLine > 0 && lastFence > firstNewLine)
                {
                    return trimmed[(firstNewLine + 1)..lastFence].Trim();
                }
            }
            return trimmed;
        }
    }
}
