using System.Text;
using System.Text.Json;

namespace MiniService.Services;

public enum HmcOutcome { NotConfigured, Sent, Rejected, Unreachable }

/// <summary>Gửi báo cáo bảo hành sang HMC. Khóa chống trùng là số BCBH, khóa xác thực lấy từ biến HMC_API_KEY.</summary>
public static class HmcGateway
{
    public const string Sending = "SENDING";

    /// <summary>Đang có người gửi: chặn gửi lần hai. Quá 5 phút coi như lần trước đã chết giữa chừng.</summary>
    public static bool IsBusy(string? status, DateTime? lastUpdate) => status == Sending && lastUpdate > DateTime.Now.AddMinutes(-5);

    public static bool TryUrl(out Uri url) => Uri.TryCreate(Environment.GetEnvironmentVariable("HMC_API_URL")?.Trim(), UriKind.Absolute, out url!);

    public static async Task<(HmcOutcome outcome, string? clmRcptNo, string message)> SendAsync(Uri url, string reportNo, object payload)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json") };
            req.Headers.TryAddWithoutValidation("Idempotency-Key", Convert.ToHexString(Encoding.UTF8.GetBytes(reportNo)));
            if (Environment.GetEnvironmentVariable("HMC_API_KEY") is { Length: > 0 } key) req.Headers.Add("X-Api-Key", key);
            using var resp = await http.SendAsync(req);
            var body = await resp.Content.ReadAsStringAsync();
            if (!resp.IsSuccessStatusCode)
                return (HmcOutcome.Rejected, null, $"HMC trả lỗi HTTP {(int)resp.StatusCode}. BCBH được ghi nhận trạng thái gửi không thành công.");
            try
            {
                using var doc = JsonDocument.Parse(body);
                foreach (var prop in doc.RootElement.EnumerateObject())
                    if (string.Equals(prop.Name, "clmRcptNo", StringComparison.OrdinalIgnoreCase) && prop.Value.ValueKind == JsonValueKind.String)
                        return (HmcOutcome.Sent, prop.Value.GetString(), "Đã gửi BCBH sang HMC thành công.");
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException) { Serilog.Log.Debug(ex, "HmcGateway: phản hồi HMC không phải JSON chuẩn."); }
            return (HmcOutcome.Sent, null, "Đã gửi BCBH sang HMC thành công.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return (HmcOutcome.Unreachable, null, "Không kết nối được tới HMC. Vui lòng thử lại sau.");
        }
    }
}
