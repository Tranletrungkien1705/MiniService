using System.Text;
using System.Text.Json;
using MiniService.Models;

namespace MiniService.Services;

public record EInvoiceResult(bool ok, string status, string? tctCode, string? error);

/// <summary>Tình trạng bảo hiểm + bảo hành 1 xe (tra khi xe vào xưởng) — quyết ai chịu chi phí.</summary>
public record VehicleStatus(
    bool InsuranceFound, bool Insured, string? PolicyCode, string? Insurer, string? InsuranceEnd,
    bool WarrantyFound, bool WarrantyActive, string? WarrantyEnd, int? WarrantyDaysLeft, string? Product);

public interface IIntegrationService
{
    // Đẩy hóa đơn điện tử sang MiniTVAN (phát hành + truyền cơ quan thuế).
    Task<EInvoiceResult> PushEInvoiceAsync(RepairOrder ro);
    // Gửi thông báo cho khách qua MiniNotify.
    Task NotifyCustomerAsync(RepairOrder ro);
    // Tra bảo hiểm (MiniInsurance theo biển số) + bảo hành (MiniStamp theo VIN) khi xe vào xưởng.
    Task<VehicleStatus> LookupVehicleAsync(string? plate, string? vin);
    // Lập yêu cầu bồi thường sang MiniInsurance cho xe còn bảo hiểm (sửa sau tai nạn).
    Task<ClaimResult> FileInsuranceClaimAsync(string? plate, decimal amount, string? description);
    // Tích điểm thân thiết (MiniLoyalty) khi quyết toán; trả chuỗi mô tả ngắn hoặc null.
    Task<string?> EarnLoyaltyAsync(string? phone, string? name, decimal amount, string? refNo);
}

public record ClaimResult(bool ok, string? code, string? status, string? error);

public class IntegrationService(IHttpClientFactory http, IConfiguration cfg) : IIntegrationService
{
    private static string Env(IConfiguration c, string key, string def) =>
        Environment.GetEnvironmentVariable(key) ?? c[key] ?? def;

    // Service URL bắt buộc cấu hình (env/config); KHÔNG có default onrender. Thiếu → "" để caller báo lỗi cấu hình rõ ràng.
    private static string Url(IConfiguration c, string key) => Env(c, key, "").Trim().TrimEnd('/');
    private static string MissingCfg(string key) => $"Thiếu cấu hình {key} (config hoặc biến môi trường).";

    public async Task<EInvoiceResult> PushEInvoiceAsync(RepairOrder ro)
    {
        var url = Url(cfg, "TVAN_URL");
        if (url.Length == 0) return new(false, "Error", null, MissingCfg("TVAN_URL"));
        var apiKey = Env(cfg, "TVAN_APIKEY", "");
        var sellerMst = Env(cfg, "SELLER_MST", "");
        var sellerName = Env(cfg, "SELLER_NAME", "");
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(sellerMst))
            return new(false, "Error", null, "Thiếu cấu hình TVAN_APIKEY / SELLER_MST (config hoặc biến môi trường).");

        // Chỉ xuất phần KH thực trả; VAT tính theo từng dòng (không hardcode thuế suất).
        var (before, vat, after) = RoService.CustomerPayable(ro);
        if (after <= 0)
            return new(false, "Error", null, "Không có phần khách hàng thanh toán để xuất hóa đơn.");
        var effectiveRate = before > 0 ? Math.Round(vat / before * 100m, 2) : 0m;
        var invLines = ro.Lines.Where(l => l.AfterVatAmount > 0).Select(l => new
        {
            name = l.Name, quantity = l.Type == LineType.Part ? l.Quantity : 1m,
            unitPrice = l.UnitPrice, factor = l.Factor, vatRate = l.VAT,
            expenseType = l.ExpenseType ?? "ROREPAIR"
        }).ToList();

        var payload = new
        {
            sellerMst,
            sellerName,
            buyerName = ro.CusName ?? ro.Customer?.Name ?? "Khách lẻ",
            buyerMst = string.IsNullOrWhiteSpace(ro.CusTaxCode) ? ro.Customer?.TaxCode : ro.CusTaxCode,
            buyerAddress = ro.CusAddress ?? ro.Customer?.Address,
            amount = before,
            vatAmount = vat,
            totalAmount = after,
            vatRate = effectiveRate,
            lines = invLines,
            docRef = ro.Code
        };
        try
        {
            var c = http.CreateClient();
            c.Timeout = TimeSpan.FromSeconds(30);
            var req = new HttpRequestMessage(HttpMethod.Post, $"{url}/api/invoices")
            { Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json") };
            req.Headers.Add("X-Api-Key", apiKey);
            var res = await c.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            var tct = root.TryGetProperty("tctCode", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() : null;
            var status = root.TryGetProperty("status", out var s) ? s.GetString() : null;
            if (res.IsSuccessStatusCode && !string.IsNullOrEmpty(tct))
                return new(true, status ?? "Accepted", tct, null);
            var err = root.TryGetProperty("error", out var e) ? e.GetString() : $"HTTP {(int)res.StatusCode}";
            return new(false, status ?? "Error", tct, err);
        }
        catch (Exception ex)
        {
            return new(false, "Error", null, "Không kết nối được MiniTVAN: " + ex.Message);
        }
    }

    public async Task<VehicleStatus> LookupVehicleAsync(string? plate, string? vin)
    {
        var insUrl = Url(cfg, "INSURANCE_URL");
        var stpUrl = Url(cfg, "STAMP_URL");
        bool insFound = false, insured = false, wFound = false, wActive = false;
        string? policy = null, insurer = null, insEnd = null, wEnd = null, product = null; int? wDays = null;

        var c = http.CreateClient();
        c.Timeout = TimeSpan.FromSeconds(10);

        // Bảo hiểm theo biển số
        if (!string.IsNullOrWhiteSpace(plate) && insUrl.Length > 0)
            try
            {
                var res = await c.GetAsync($"{insUrl}/api/policy?plate={Uri.EscapeDataString(plate)}");
                if (res.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                    var r = doc.RootElement; insFound = true;
                    insured = r.TryGetProperty("insured", out var i) && i.ValueKind == JsonValueKind.True;
                    policy = Str(r, "Code") ?? Str(r, "code");
                    insurer = Str(r, "insurer");
                    insEnd = Str(r, "endDate");
                }
            }
            catch (Exception ex) { Serilog.Log.Debug(ex, "IntegrationService: tra cứu bảo hiểm thất bại (best-effort) cho biển số {Plate}.", plate); }

        // Bảo hành theo VIN
        if (!string.IsNullOrWhiteSpace(vin) && stpUrl.Length > 0)
            try
            {
                var res = await c.GetAsync($"{stpUrl}/api/warranty?vin={Uri.EscapeDataString(vin)}");
                if (res.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                    var r = doc.RootElement; wFound = true;
                    wActive = r.TryGetProperty("active", out var a) && a.ValueKind == JsonValueKind.True;
                    wEnd = Str(r, "warrantyEnd");
                    product = Str(r, "product");
                    if (r.TryGetProperty("daysLeft", out var d) && d.ValueKind == JsonValueKind.Number) wDays = d.GetInt32();
                }
            }
            catch (Exception ex) { Serilog.Log.Debug(ex, "IntegrationService: tra cứu bảo hành thất bại (best-effort) cho VIN {Vin}.", vin); }

        return new VehicleStatus(insFound, insured, policy, insurer, insEnd, wFound, wActive, wEnd, wDays, product);
    }

    public async Task<ClaimResult> FileInsuranceClaimAsync(string? plate, decimal amount, string? description)
    {
        if (string.IsNullOrWhiteSpace(plate)) return new(false, null, null, "Xe chưa có biển số.");
        var insUrl = Url(cfg, "INSURANCE_URL");
        if (insUrl.Length == 0) return new(false, null, null, MissingCfg("INSURANCE_URL"));
        var payload = new { plate, amount, description = description ?? "Sửa chữa sau va chạm" };
        try
        {
            var c = http.CreateClient();
            c.Timeout = TimeSpan.FromSeconds(20);
            var res = await c.PostAsync($"{insUrl}/api/ext/claim",
                new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));
            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            var r = doc.RootElement;
            if (res.IsSuccessStatusCode)
                return new(true, Str(r, "code"), Str(r, "status"), null);
            return new(false, null, null, Str(r, "error") ?? $"HTTP {(int)res.StatusCode}");
        }
        catch (Exception ex) { return new(false, null, null, "Không kết nối được MiniInsurance: " + ex.Message); }
    }

    public async Task<string?> EarnLoyaltyAsync(string? phone, string? name, decimal amount, string? refNo)
    {
        if (string.IsNullOrWhiteSpace(phone) || amount <= 0) return null;
        var url = Url(cfg, "LOYALTY_URL");
        if (url.Length == 0) return null; // chưa cấu hình LOYALTY_URL → bỏ qua tích điểm (không gọi nhầm service)
        var payload = new { phone, name, amount, refNo };
        try
        {
            var c = http.CreateClient();
            c.Timeout = TimeSpan.FromSeconds(15);
            var res = await c.PostAsync($"{url}/api/ext/auto-earn",
                new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));
            if (!res.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            var r = doc.RootElement;
            var mc = Str(r, "memberCode");
            var earned = r.TryGetProperty("earned", out var e) && e.ValueKind == JsonValueKind.Number ? e.GetInt32() : 0;
            var bal = r.TryGetProperty("balance", out var b) && b.ValueKind == JsonValueKind.Number ? b.GetInt32() : 0;
            var rank = Str(r, "rank");
            var newbie = r.TryGetProperty("enrolled", out var en) && en.ValueKind == JsonValueKind.True;
            return mc == null ? null : $"{mc} +{earned:N0}đ → {bal:N0}đ ({rank}){(newbie ? " • hội viên mới" : "")}";
        }
        catch (Exception ex) { Serilog.Log.Debug(ex, "IntegrationService: tích điểm MiniLoyalty thất bại cho {RefNo}.", refNo); return null; }
    }

    private static string? Str(JsonElement e, string prop)
        => e.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public async Task NotifyCustomerAsync(RepairOrder ro)
    {
        var url = Url(cfg, "NOTIFY_URL");
        var apiKey = Env(cfg, "NOTIFY_APIKEY", "");
        if (url.Length == 0 || string.IsNullOrWhiteSpace(apiKey)) return; // thiếu NOTIFY_URL / NOTIFY_APIKEY → không gửi
        var to = ro.Customer?.Email;
        if (string.IsNullOrWhiteSpace(to)) return;
        var payload = new
        {
            channel = "Email",
            to,
            subject = $"Hóa đơn dịch vụ {ro.Code}",
            body = $"Kính gửi {ro.Customer?.Name},\nXe {ro.Car?.Plate} đã hoàn tất dịch vụ. Tổng thanh toán {RoService.CustomerPayable(ro).after:N0}đ."
                 + (ro.EInvoiceCode != null ? $"\nMã tra cứu HĐĐT: {ro.EInvoiceCode}" : "")
        };
        try
        {
            var c = http.CreateClient();
            c.Timeout = TimeSpan.FromSeconds(20);
            var req = new HttpRequestMessage(HttpMethod.Post, $"{url}/api/send")
            { Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json") };
            req.Headers.Add("X-Api-Key", apiKey);
            await c.SendAsync(req);
        }
        catch (Exception ex) { Serilog.Log.Debug(ex, "IntegrationService: gửi thông báo MiniNotify thất bại (best-effort) cho RO {RoCode}.", ro.Code); }
    }
}
