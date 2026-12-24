using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public static class TurboBWave2ServiceCollectionExtensions
{
    /// <summary>Đăng ký DI cho 15 service Báo cáo / Thống kê Turbo-B Wave 2.</summary>
    public static IServiceCollection AddTurboBWave2Reports(this IServiceCollection services)
    {
        services.AddScoped<ITurboBWave2RptDMSSerWarrantyMainPartService, TurboBWave2RptDMSSerWarrantyMainPartService>();
        services.AddScoped<ITurboBWave2RptDMSSerXeConHanBaoHanhService, TurboBWave2RptDMSSerXeConHanBaoHanhService>();
        services.AddScoped<ITurboBWave2RptDMSSerXeLuuKhoService, TurboBWave2RptDMSSerXeLuuKhoService>();
        services.AddScoped<ITurboBWave2RptInventoryBalanceGroupByPartService, TurboBWave2RptInventoryBalanceGroupByPartService>();
        services.AddScoped<ITurboBWave2RptInventoryBalanceStationInvQtyMinService, TurboBWave2RptInventoryBalanceStationInvQtyMinService>();
        services.AddScoped<ITurboBWave2RptSerCamMarketingHTCSummaryService, TurboBWave2RptSerCamMarketingHTCSummaryService>();
        services.AddScoped<ITurboBWave2RptSerRODetailService, TurboBWave2RptSerRODetailService>();
        services.AddScoped<ITurboBWave2RptSlowRotationPartsService, TurboBWave2RptSlowRotationPartsService>();
        services.AddScoped<ITurboBWave2RptVehicleServiceFrequencyService, TurboBWave2RptVehicleServiceFrequencyService>();
        services.AddScoped<ITurboBWave2SerInvReportCusDebitRptService, TurboBWave2SerInvReportCusDebitRptService>();
        services.AddScoped<ITurboBWave2SerCampaignDealerRptService, TurboBWave2SerCampaignDealerRptService>();
        services.AddScoped<ITurboBWave2SerCountCustomerService, TurboBWave2SerCountCustomerService>();
        services.AddScoped<ITurboBWave2SerCountCustomerOnlyHTCService, TurboBWave2SerCountCustomerOnlyHTCService>();
        services.AddScoped<ITurboBWave2SerCountCustomerToHTCService, TurboBWave2SerCountCustomerToHTCService>();
        services.AddScoped<ITurboBWave2SerCustomerCareRptService, TurboBWave2SerCustomerCareRptService>();
        return services;
    }
}

internal static class TurboBWave2Helper
{
    internal static string NormalizeDealer(string? dealerCode)
        => string.IsNullOrWhiteSpace(dealerCode) ? "" : dealerCode.Trim().ToUpperInvariant();

    internal static bool IsSpecificDealer(string? normalizedDealer)
        => !string.IsNullOrEmpty(normalizedDealer) && !string.Equals(normalizedDealer, "ALL", StringComparison.OrdinalIgnoreCase);

    internal static string EscapeLike(string raw)
        => raw.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    internal static string LikePattern(string raw) => $"%{EscapeLike(raw)}%";

    internal static bool Flag2Bool(string? flag)
        => string.Equals(flag?.Trim(), "1", StringComparison.OrdinalIgnoreCase)
           || string.Equals(flag?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

    internal static bool TryParseDate(string? raw, out DateTime dt)
    {
        dt = default;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        var s = raw.Trim();
        string[] fmts = ["yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM", "dd/MM/yyyy"];
        return DateTime.TryParseExact(s, fmts, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)
               || DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt);
    }

    internal static string CsvCell(object? val)
    {
        var s = Convert.ToString(val, CultureInfo.InvariantCulture) ?? "";
        if (s.Contains(',') || s.Contains('"') || s.Contains('\n') || s.Contains('\r'))
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }

    internal static string BuildCsv<T>(IEnumerable<(string Header, Func<T, object?> Getter)> cols, IEnumerable<T> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", cols.Select(c => CsvCell(c.Header))));
        foreach (var r in rows)
            sb.AppendLine(string.Join(",", cols.Select(c => CsvCell(c.Getter(r)))));
        return sb.ToString();
    }

    internal static string StatusNameVi(ROStatus st) => st switch
    {
        ROStatus.Created => "Mới tạo",
        ROStatus.Printed => "Đã in báo giá",
        ROStatus.Wait4Part => "Chờ phụ tùng",
        ROStatus.HasPart => "Đã có phụ tùng",
        ROStatus.HasRO => "Đã lập lệnh SC",
        ROStatus.InGarage => "Đang sửa chữa",
        ROStatus.Repaired => "Sửa xong",
        ROStatus.CheckEnd => "Kiểm tra cuối cùng",
        ROStatus.Paid => "Đã thanh toán",
        ROStatus.Finished => "Đã giao xe",
        ROStatus.Rejected => "Lệnh hủy",
        ROStatus.NotResponding => "Không liên lạc được",
        _ => st.ToString()
    };

    internal static decimal LineBeforeVat(RepairLine l)
        => l.Type == LineType.Labor ? l.UnitPrice * l.Factor : l.Quantity * l.UnitPrice * l.Factor;

    internal static decimal LineAfterVat(RepairLine l)
    {
        var bv = LineBeforeVat(l);
        return bv + bv * (l.VAT / 100m);
    }

    internal static decimal LineVatAmount(RepairLine l)
    {
        var bv = LineBeforeVat(l);
        return bv * (l.VAT / 100m);
    }

    internal static string ResolveOrginalCode(string? vin, IReadOnlyDictionary<string, MstVINModelOrginal> vinMap)
    {
        if (string.IsNullOrWhiteSpace(vin)) return "";
        var v = vin.Trim().ToUpperInvariant();
        if (v.Length >= 5 && vinMap.TryGetValue(v[..5], out var m5)) return m5.OrginalCode;
        if (v.Length >= 4 && vinMap.TryGetValue(v[..4], out var m4)) return m4.OrginalCode;
        if (v.Length >= 3 && vinMap.TryGetValue(v[..3], out var m3)) return m3.OrginalCode;
        return v.StartsWith("RL", StringComparison.OrdinalIgnoreCase) ? "VN" : "KR";
    }

    internal static string ResolveModelCode(string? vin, IReadOnlyDictionary<string, MstVINModelOrginal> vinMap, string? fallback)
    {
        if (!string.IsNullOrWhiteSpace(vin))
        {
            var v = vin.Trim().ToUpperInvariant();
            if (v.Length >= 5 && vinMap.TryGetValue(v[..5], out var m5) && !string.IsNullOrWhiteSpace(m5.ModelCode)) return m5.ModelCode;
            if (v.Length >= 4 && vinMap.TryGetValue(v[..4], out var m4) && !string.IsNullOrWhiteSpace(m4.ModelCode)) return m4.ModelCode;
            if (v.Length >= 3 && vinMap.TryGetValue(v[..3], out var m3) && !string.IsNullOrWhiteSpace(m3.ModelCode)) return m3.ModelCode;
        }
        return fallback ?? "";
    }

    internal static int GetMonthsBetween(DateTime from, DateTime to)
    {
        if (to < from) return 0;
        var months = (to.Year - from.Year) * 12 + (to.Month - from.Month);
        if (to.Day > from.Day) months++;
        return months;
    }
}

#region 1. RptDMSSerWarrantyMainPart (RptDMSSerWarrantyMainPartController.cs — Rpt_DMSSer_Warranty_MainPart)

public record RptDMSSerWarrantyMainPartRow(
    int ROWID,
    string DealerCode,
    string DealerName,
    string FrameNo,
    string PartCode,
    string VieName,
    string ROWNo,
    DateTime CreatedDate,
    string ModelID,
    string ProductionCode,
    string ModelName,
    int PartID,
    decimal Price,
    decimal Factor,
    decimal Quantity,
    decimal VAT,
    decimal Amount_Part,
    string Model_CarSv,
    int Km,
    DateTime? WarrantyRegistrationDate);

public interface ITurboBWave2RptDMSSerWarrantyMainPartService
{
    Task<SerApiResult<object>> SearchHQAsync(string? partCode, string? reportDateFrom, string? reportDateTo);
    Task<SerApiResult<string>> ExportSearchHQAsync(string? partCode, string? reportDateFrom, string? reportDateTo);
}

public class TurboBWave2RptDMSSerWarrantyMainPartService(AppDbContext db) : ITurboBWave2RptDMSSerWarrantyMainPartService
{
    private async Task<SerApiResult<List<RptDMSSerWarrantyMainPartRow>>> QueryAsync(
        string? partCode, string? reportDateFrom, string? reportDateTo, bool isExport)
    {
        if (string.IsNullOrWhiteSpace(reportDateFrom) || !TurboBWave2Helper.TryParseDate(reportDateFrom, out var fromDt))
            return new(false, 400,
                isExport ? "ErrCarSv.Rpt_DMSSer_Warranty_MainPart_ExportSearchHQ_InvalidReportDateFrom" : "ErrCarSv.Rpt_DMSSer_Warranty_MainPart_SearchHQ_InvalidReportDateFrom",
                "Ngày báo cáo từ không hợp lệ.", null);

        DateTime? toDt = null;
        if (!string.IsNullOrWhiteSpace(reportDateTo))
        {
            if (!TurboBWave2Helper.TryParseDate(reportDateTo, out var td))
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày báo cáo đến không hợp lệ.", null);
            if (fromDt.Date > td.Date)
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);
            toDt = td.Date.AddDays(1).AddTicks(-1);
        }

        var fromStart = fromDt.Date;
        var warrQuery = db.SerROWarrantyReports.AsNoTracking()
            .Include(w => w.PartItems)
            .Where(w => w.WarrantyStatus == SerWarrantyStatusCode.Accepted && w.CreatedDate >= fromStart);
        if (toDt.HasValue)
            warrQuery = warrQuery.Where(w => w.CreatedDate <= toDt.Value);

        var reports = await warrQuery.OrderByDescending(w => w.CreatedDate).AsNoTracking().ToListAsync();
        var dealers = await db.MstDealers.AsNoTracking()
            .Where(d => d.FlagDealerHTC == "1")
            .ToDictionaryAsync(d => d.DealerCode.ToUpperInvariant(), d => d.DealerName);
        var cars = await db.Cars.AsNoTracking().ToDictionaryAsync(c => c.Id);
        var vinOrginals = await db.MstVINModelOrginals.AsNoTracking()
            .Where(v => v.FlagActive == "1")
            .ToDictionaryAsync(v => v.VINCode.ToUpperInvariant(), v => v);

        IQueryable<SerROWarrantyReportPartItem> partItemFilter = db.SerROWarrantyReportPartItems.AsNoTracking();
        HashSet<int>? matchedPartItemIds = null;
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pat = TurboBWave2Helper.LikePattern(partCode);
            matchedPartItemIds = (await partItemFilter
                .Where(p => p.PartCode != null && EF.Functions.Like(p.PartCode, pat, "\\"))
                .Select(p => p.Id)
                .ToListAsync()).ToHashSet();
        }

        var rawRows = new List<RptDMSSerWarrantyMainPartRow>();
        foreach (var r in reports)
        {
            var dc = TurboBWave2Helper.NormalizeDealer(r.DealerCode);
            if (!dealers.TryGetValue(dc, out var dName)) continue;
            cars.TryGetValue(r.CarId, out var car);
            var mainParts = r.PartItems
                .Where(p => p.WarrantyStatus == SerWarrantyStatusCode.Accepted
                         && (p.FlagMainPart == "1" || string.Equals(p.ROWPartType, SerROWPartTypeCode.PTC, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            var vin = r.FrameNo ?? car?.Vin ?? "";
            var modelCarSv = TurboBWave2Helper.ResolveModelCode(vin, vinOrginals, car?.Model ?? r.ModelName ?? "");
            foreach (var p in mainParts)
            {
                if (matchedPartItemIds != null && !matchedPartItemIds.Contains(p.Id)) continue;
                var amount = p.Amount > 0 ? p.Amount : Math.Round(p.Factor * p.Price * p.Quantity * (1m + p.VAT / 100m), 2);
                rawRows.Add(new RptDMSSerWarrantyMainPartRow(
                    r.Id,
                    dc,
                    dName,
                    vin,
                    p.PartCode ?? r.PartCodePTC ?? "",
                    p.VieName ?? "",
                    r.ROWNo,
                    r.CreatedDate,
                    car?.ModelID ?? "",
                    car?.ModelCode ?? "",
                    r.ModelName ?? car?.Model ?? "",
                    p.PartId,
                    p.Price,
                    p.Factor,
                    p.Quantity,
                    p.VAT,
                    amount,
                    modelCarSv,
                    r.Km,
                    r.WarrantyRegistrationDate ?? car?.WarrantyRegistrationDate));
            }
        }

        var rows = rawRows
            .GroupBy(x => new { x.ROWID, x.DealerCode, x.FrameNo, x.PartCode, x.PartID, x.Price, x.Factor, x.VAT })
            .Select(g =>
            {
                var first = g.First();
                return first with
                {
                    Quantity = g.Sum(x => x.Quantity),
                    Amount_Part = Math.Round(g.Sum(x => x.Amount_Part), 2)
                };
            })
            .ToList();

        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? partCode, string? reportDateFrom, string? reportDateTo)
    {
        var res = await QueryAsync(partCode, reportDateFrom, reportDateTo, isExport: false);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return new(true, 200, "0", null, new { lst_Rpt_DMSSer_Warranty_MainPart = res.Data! });
    }

    public async Task<SerApiResult<string>> ExportSearchHQAsync(string? partCode, string? reportDateFrom, string? reportDateTo)
    {
        var res = await QueryAsync(partCode, reportDateFrom, reportDateTo, isExport: true);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var csv = TurboBWave2Helper.BuildCsv(
        [
            ("ROWID", r => r.ROWID),
            ("DealerCode", r => r.DealerCode),
            ("DealerName", r => r.DealerName),
            ("FrameNo", r => r.FrameNo),
            ("PartCode", r => r.PartCode),
            ("VieName", r => r.VieName),
            ("ROWNo", r => r.ROWNo),
            ("CreatedDate", r => r.CreatedDate.ToString("yyyy-MM-dd HH:mm:ss")),
            ("ModelID", r => r.ModelID),
            ("ProductionCode", r => r.ProductionCode),
            ("ModelName", r => r.ModelName),
            ("PartID", r => r.PartID),
            ("Price", r => r.Price),
            ("Factor", r => r.Factor),
            ("Quantity", r => r.Quantity),
            ("VAT", r => r.VAT),
            ("Amount_Part", r => r.Amount_Part),
            ("Model_CarSv", r => r.Model_CarSv),
            ("Km", r => r.Km),
            ("WarrantyRegistrationDate", r => r.WarrantyRegistrationDate?.ToString("yyyy-MM-dd") ?? "")
        ], res.Data!);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 2. RptDMSSerXeConHanBaoHanh (RptDMSSerXeConHanBaoHanhController.cs — Rpt_DMSSer_XeConHanBaoHanh)

public record RptDMSSerXeConHanBaoHanhRow(
    string DealerCode,
    string DealerName,
    string ModelCode,
    string ModelName,
    string VIN,
    DateTime? DeliveryDate,
    DateTime StoreDate,
    string OrginalCode,
    string Model_CarSv,
    int KM,
    DateTime? ExpiredDateWarranty);

public interface ITurboBWave2RptDMSSerXeConHanBaoHanhService
{
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? orginal, string? modelCode, string? vin,
        string? warrantyDateStartFrom, string? warrantyDateStartTo, string? warrantyDateEndFrom, string? warrantyDateEndTo);
    Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? orginal, string? modelCode, string? vin,
        string? warrantyDateStartFrom, string? warrantyDateStartTo, string? warrantyDateEndFrom, string? warrantyDateEndTo);
}

public class TurboBWave2RptDMSSerXeConHanBaoHanhService(AppDbContext db) : ITurboBWave2RptDMSSerXeConHanBaoHanhService
{
    private async Task<SerApiResult<List<RptDMSSerXeConHanBaoHanhRow>>> QueryAsync(
        string? dealerCode, string? orginal, string? modelCode, string? vin,
        string? warrantyDateStartFrom, string? warrantyDateStartTo, string? warrantyDateEndFrom, string? warrantyDateEndTo, bool isExport)
    {
        if (string.IsNullOrWhiteSpace(warrantyDateStartFrom) || !TurboBWave2Helper.TryParseDate(warrantyDateStartFrom, out var wsFrom))
            return new(false, 400,
                isExport ? "ErrCarSv.Rpt_DMSSer_XeConHanBaoHanh_ExportSearchHQ_InvalidWarrantyDateStartFrom" : "ErrCarSv.Rpt_DMSSer_XeConHanBaoHanh_SearchHQ_InvalidWarrantyDateStartFrom",
                "Ngày bắt đầu bảo hành từ không hợp lệ.", null);

        DateTime? wsTo = null;
        if (!string.IsNullOrWhiteSpace(warrantyDateStartTo))
        {
            if (!TurboBWave2Helper.TryParseDate(warrantyDateStartTo, out var t))
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày bắt đầu bảo hành đến không hợp lệ.", null);
            if (wsFrom.Date > t.Date)
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày đăng ký BH không được lớn hơn Đến ngày.", null);
            wsTo = t.Date.AddDays(1).AddTicks(-1);
        }

        DateTime? weFrom = null, weTo = null;
        if (!string.IsNullOrWhiteSpace(warrantyDateEndFrom))
        {
            if (!TurboBWave2Helper.TryParseDate(warrantyDateEndFrom, out var f))
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày hết hạn BH từ không hợp lệ.", null);
            weFrom = f.Date;
        }
        if (!string.IsNullOrWhiteSpace(warrantyDateEndTo))
        {
            if (!TurboBWave2Helper.TryParseDate(warrantyDateEndTo, out var t))
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày hết hạn BH đến không hợp lệ.", null);
            weTo = t.Date.AddDays(1).AddTicks(-1);
        }
        if (weFrom.HasValue && weTo.HasValue && weFrom.Value > weTo.Value)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày hết hạn BH từ không được lớn hơn Đến ngày.", null);

        var today = DateTime.Today;
        var q = db.Cars.AsNoTracking()
            .Where(c => c.WarrantyRegistrationDate != null && c.WarrantyRegistrationDate >= wsFrom.Date);

        if (wsTo.HasValue) q = q.Where(c => c.WarrantyRegistrationDate <= wsTo.Value);

        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);
        if (TurboBWave2Helper.IsSpecificDealer(dc)) q = q.Where(c => c.DealerCode == dc);
        if (!string.IsNullOrWhiteSpace(vin))
        {
            var pat = TurboBWave2Helper.LikePattern(vin);
            q = q.Where(c => c.Vin != null && EF.Functions.Like(c.Vin, pat, "\\"));
        }

        var cars = await q.OrderBy(c => c.DealerCode).ThenBy(c => c.Vin).AsNoTracking().ToListAsync();
        var dealers = await db.MstDealers.AsNoTracking().ToDictionaryAsync(d => d.DealerCode.ToUpperInvariant(), d => d.DealerName);
        var vinOrginals = await db.MstVINModelOrginals.AsNoTracking()
            .Where(v => v.FlagActive == "1")
            .ToDictionaryAsync(v => v.VINCode.ToUpperInvariant(), v => v);

        var orgFilter = string.IsNullOrWhiteSpace(orginal) ? "" : orginal.Trim().ToUpperInvariant();
        var mcFilter = string.IsNullOrWhiteSpace(modelCode) ? "" : modelCode.Trim().ToUpperInvariant();
        var rows = new List<RptDMSSerXeConHanBaoHanhRow>();
        foreach (var c in cars)
        {
            var regDt = c.WarrantyRegistrationDate!.Value;
            var modelUpper = (c.Model ?? "").ToUpperInvariant();
            var years = (modelUpper.Contains("SOLATI") || modelUpper.Contains("PORTER") || modelUpper.Contains("MIGHTY")) ? 2
                      : (regDt.Year >= 2021 ? 5 : 3);
            var expDt = c.WarrantyExpiresDate ?? regDt.AddYears(years);
            if (expDt < today) continue;
            if (weFrom.HasValue && expDt < weFrom.Value) continue;
            if (weTo.HasValue && expDt > weTo.Value) continue;

            var cDc = TurboBWave2Helper.NormalizeDealer(c.DealerCode);
            dealers.TryGetValue(cDc, out var dName);
            var orgCode = TurboBWave2Helper.ResolveOrginalCode(c.Vin, vinOrginals);
            if (!string.IsNullOrEmpty(orgFilter) && !string.Equals(orgCode, orgFilter, StringComparison.OrdinalIgnoreCase))
                continue;

            var modelCarSv = TurboBWave2Helper.ResolveModelCode(c.Vin, vinOrginals, c.Model);
            if (!string.IsNullOrEmpty(mcFilter)
                && !string.Equals(c.ModelCode, mcFilter, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(c.ModelID, mcFilter, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(modelCarSv, mcFilter, StringComparison.OrdinalIgnoreCase))
                continue;

            rows.Add(new RptDMSSerXeConHanBaoHanhRow(
                cDc,
                dName ?? cDc,
                c.ModelCode ?? c.ModelID ?? "",
                c.Model ?? "",
                c.Vin ?? "",
                c.WarrantyRegistrationDate,
                c.CreatedDate,
                orgCode,
                modelCarSv,
                c.CurrentKm,
                expDt));
        }

        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? orginal, string? modelCode, string? vin,
        string? warrantyDateStartFrom, string? warrantyDateStartTo, string? warrantyDateEndFrom, string? warrantyDateEndTo)
    {
        var res = await QueryAsync(dealerCode, orginal, modelCode, vin, warrantyDateStartFrom, warrantyDateStartTo, warrantyDateEndFrom, warrantyDateEndTo, isExport: false);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return new(true, 200, "0", null, new { lst_Rpt_DMSSer_XeConHanBaoHanh = res.Data! });
    }

    public async Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? orginal, string? modelCode, string? vin,
        string? warrantyDateStartFrom, string? warrantyDateStartTo, string? warrantyDateEndFrom, string? warrantyDateEndTo)
    {
        var res = await QueryAsync(dealerCode, orginal, modelCode, vin, warrantyDateStartFrom, warrantyDateStartTo, warrantyDateEndFrom, warrantyDateEndTo, isExport: true);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var csv = TurboBWave2Helper.BuildCsv(
        [
            ("Mã đại lý", r => r.DealerCode),
            ("Tên đại lý", r => r.DealerName),
            ("Tên model", r => r.ModelName),
            ("VIN", r => r.VIN),
            ("Ngày về kho HTC", r => r.StoreDate.ToString("yyyy-MM-dd")),
            ("Ngày đăng kí bảo hành", r => r.DeliveryDate?.ToString("yyyy-MM-dd") ?? ""),
            ("Số Km gần nhất", r => r.KM),
            ("Ngày hết hạn bảo hành", r => r.ExpiredDateWarranty?.ToString("yyyy-MM-dd") ?? "")
        ], res.Data!);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 3. RptDMSSerXeLuuKho (RptDMSSerXeLuuKhoController.cs — Rpt_DMSSer_XeLuuKho)

public record RptDMSSerXeLuuKhoRow(
    string DealerCode,
    string DealerName,
    string ModelCode,
    string ModelName,
    string VIN,
    DateTime? DeliveryDate,
    DateTime StoreDate,
    string OrginalCode,
    string Model_CarSv,
    int KM,
    DateTime? ExpiredDateWarranty);

public interface ITurboBWave2RptDMSSerXeLuuKhoService
{
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? orginal, string? modelCode, string? vin,
        string? storeDateFrom, string? storeDateTo, string? deliveryDateFrom, string? deliveryDateTo);
    Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? orginal, string? modelCode, string? vin,
        string? storeDateFrom, string? storeDateTo, string? deliveryDateFrom, string? deliveryDateTo);
}

public class TurboBWave2RptDMSSerXeLuuKhoService(AppDbContext db) : ITurboBWave2RptDMSSerXeLuuKhoService
{
    private async Task<SerApiResult<List<RptDMSSerXeLuuKhoRow>>> QueryAsync(
        string? dealerCode, string? orginal, string? modelCode, string? vin,
        string? storeDateFrom, string? storeDateTo, string? deliveryDateFrom, string? deliveryDateTo, bool isExport)
    {
        if (string.IsNullOrWhiteSpace(storeDateFrom) || !TurboBWave2Helper.TryParseDate(storeDateFrom, out var sFrom))
            return new(false, 400,
                isExport ? "ErrCarSv.Rpt_DMSSer_XeLuuKho_ExportSearchHQ_InvalidStoreDateFrom" : "ErrCarSv.Rpt_DMSSer_XeLuuKho_SearchHQ_InvalidStoreDateFrom",
                "Ngày nhập kho từ không hợp lệ.", null);

        DateTime? sTo = null;
        if (!string.IsNullOrWhiteSpace(storeDateTo))
        {
            if (!TurboBWave2Helper.TryParseDate(storeDateTo, out var t))
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày nhập kho đến không hợp lệ.", null);
            if (sFrom.Date > t.Date)
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày nhập kho từ không được lớn hơn Đến ngày.", null);
            sTo = t.Date.AddDays(1).AddTicks(-1);
        }

        DateTime? dFrom = null, dTo = null;
        if (!string.IsNullOrWhiteSpace(deliveryDateFrom))
        {
            if (!TurboBWave2Helper.TryParseDate(deliveryDateFrom, out var f))
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày giao từ không hợp lệ.", null);
            dFrom = f.Date;
        }
        if (!string.IsNullOrWhiteSpace(deliveryDateTo))
        {
            if (!TurboBWave2Helper.TryParseDate(deliveryDateTo, out var t))
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày giao đến không hợp lệ.", null);
            dTo = t.Date.AddDays(1).AddTicks(-1);
        }
        if (dFrom.HasValue && dTo.HasValue && dFrom.Value > dTo.Value)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày giao từ không được lớn hơn Đến ngày.", null);

        // Xe lưu kho ĐL-NPP: chưa đăng ký bảo hành (hoặc chưa giao KH) trong khoảng ngày về kho
        var q = db.Cars.AsNoTracking()
            .Where(c => c.WarrantyRegistrationDate == null || c.DateBuyCar == null)
            .Where(c => c.CreatedDate >= sFrom.Date);
        if (sTo.HasValue) q = q.Where(c => c.CreatedDate <= sTo.Value);
        if (dFrom.HasValue) q = q.Where(c => c.DateBuyCar != null && c.DateBuyCar >= dFrom.Value);
        if (dTo.HasValue) q = q.Where(c => c.DateBuyCar != null && c.DateBuyCar <= dTo.Value);

        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);
        if (TurboBWave2Helper.IsSpecificDealer(dc)) q = q.Where(c => c.DealerCode == dc);
        if (!string.IsNullOrWhiteSpace(modelCode))
        {
            var mc = modelCode.Trim().ToUpperInvariant();
            q = q.Where(c => c.ModelCode == mc || c.ModelID == mc);
        }
        if (!string.IsNullOrWhiteSpace(vin))
        {
            var pat = TurboBWave2Helper.LikePattern(vin);
            q = q.Where(c => c.Vin != null && EF.Functions.Like(c.Vin, pat, "\\"));
        }

        var cars = await q.OrderBy(c => c.DealerCode).ThenBy(c => c.CreatedDate).AsNoTracking().ToListAsync();
        var dealers = await db.MstDealers.AsNoTracking().ToDictionaryAsync(d => d.DealerCode.ToUpperInvariant(), d => d.DealerName);
        var vinOrginals = await db.MstVINModelOrginals.AsNoTracking()
            .Where(v => v.FlagActive == "1")
            .ToDictionaryAsync(v => v.VINCode.ToUpperInvariant(), v => v);

        var orgFilter = string.IsNullOrWhiteSpace(orginal) ? "" : orginal.Trim().ToUpperInvariant();
        var rows = new List<RptDMSSerXeLuuKhoRow>();
        foreach (var c in cars)
        {
            var cDc = TurboBWave2Helper.NormalizeDealer(c.DealerCode);
            dealers.TryGetValue(cDc, out var dName);
            var orgCode = TurboBWave2Helper.ResolveOrginalCode(c.Vin, vinOrginals);
            if (!string.IsNullOrEmpty(orgFilter) && !string.Equals(orgCode, orgFilter, StringComparison.OrdinalIgnoreCase))
                continue;

            rows.Add(new RptDMSSerXeLuuKhoRow(
                cDc,
                dName ?? cDc,
                c.ModelCode ?? c.ModelID ?? "",
                c.Model,
                c.Vin ?? "",
                c.WarrantyRegistrationDate ?? c.DateBuyCar,
                c.CreatedDate,
                orgCode,
                TurboBWave2Helper.ResolveModelCode(c.Vin, vinOrginals, c.Model),
                c.CurrentKm,
                c.WarrantyExpiresDate));
        }

        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? orginal, string? modelCode, string? vin,
        string? storeDateFrom, string? storeDateTo, string? deliveryDateFrom, string? deliveryDateTo)
    {
        var res = await QueryAsync(dealerCode, orginal, modelCode, vin, storeDateFrom, storeDateTo, deliveryDateFrom, deliveryDateTo, isExport: false);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return new(true, 200, "0", null, new { lst_Rpt_DMSSer_XeLuuKho = res.Data! });
    }

    public async Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? orginal, string? modelCode, string? vin,
        string? storeDateFrom, string? storeDateTo, string? deliveryDateFrom, string? deliveryDateTo)
    {
        var res = await QueryAsync(dealerCode, orginal, modelCode, vin, storeDateFrom, storeDateTo, deliveryDateFrom, deliveryDateTo, isExport: true);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var csv = TurboBWave2Helper.BuildCsv(
        [
            ("Mã đại lý", r => r.DealerCode),
            ("Tên đại lý", r => r.DealerName),
            ("Tên model", r => r.ModelName),
            ("VIN", r => r.VIN),
            ("Ngày về kho HTC", r => r.StoreDate.ToString("yyyy-MM-dd")),
            ("Ngày đăng kí bảo hành", r => r.DeliveryDate?.ToString("yyyy-MM-dd") ?? ""),
            ("Số Km gần nhất", r => r.KM),
            ("Ngày hết hạn bảo hành", r => r.ExpiredDateWarranty?.ToString("yyyy-MM-dd") ?? "")
        ], res.Data!);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 4. RptInventoryBalanceGroupByPart (RptInventoryBalanceGroupByPartController.cs — Rpt_InventoryBalance_GroupByPart)

public record RptInventoryBalanceGroupByPartRow(
    string DealerCode,
    string DealerName,
    string CompanyAddress,
    string PhoneNo,
    decimal? TotalInStockQuantity);

public interface ITurboBWave2RptInventoryBalanceGroupByPartService
{
    Task<SerApiResult<object>> SearchDLAsync(string? partCode, string? scopedDealer, int pageIndex, int pageSize);
    Task<SerApiResult<object>> SearchHQAsync(string? partCode, int pageIndex, int pageSize);
    Task<SerApiResult<string>> ExportExcelHQAsync(string? partCode);
}

public class TurboBWave2RptInventoryBalanceGroupByPartService(AppDbContext db) : ITurboBWave2RptInventoryBalanceGroupByPartService
{
    private async Task<SerApiResult<List<RptInventoryBalanceGroupByPartRow>>> QueryAsync(
        string? partCode, string? scopedDealer, bool isHq, bool isExport)
    {
        if (!isExport && string.IsNullOrWhiteSpace(partCode))
            return new(false, 400,
                isHq ? "ErridNCarService.RptInventoryBalanceGroupByPartSearchHQ_PartCodeEmpty" : "ErridNCarService.RptInventoryBalanceGroupByPartSearchDL_PartCodeEmpty",
                "Mã phụ tùng không được trống.", null);

        var q = db.Parts.AsNoTracking().Where(p => p.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pc = partCode.Trim().ToUpperInvariant();
            q = q.Where(p => p.Code == pc || (p.TSTPartCode != null && p.TSTPartCode == pc));
        }
        if (!isHq && !string.IsNullOrEmpty(scopedDealer))
        {
            var dc = TurboBWave2Helper.NormalizeDealer(scopedDealer);
            q = q.Where(p => p.DealerCode == dc);
        }

        var parts = await q.AsNoTracking().ToListAsync();
        var dealers = await db.MstDealers.AsNoTracking().ToDictionaryAsync(d => d.DealerCode.ToUpperInvariant());

        var rows = parts
            .GroupBy(p => TurboBWave2Helper.NormalizeDealer(p.DealerCode))
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                dealers.TryGetValue(g.Key, out var d);
                var qty = g.Sum(x => x.InStockQuantity > 0 ? x.InStockQuantity : x.OnHand);
                return (Qty: qty, Row: new RptInventoryBalanceGroupByPartRow(
                    g.Key,
                    d?.DealerName ?? g.Key,
                    d?.CompanyAddress ?? "",
                    d?.PhoneNo ?? "",
                    isHq ? qty : null));
            })
            .Where(x => x.Qty != 0m)
            .Select(x => x.Row)
            .ToList();

        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? partCode, string? scopedDealer, int pageIndex, int pageSize)
    {
        var res = await QueryAsync(partCode, scopedDealer, isHq: false, isExport: false);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return BuildPageResult(res.Data!, pageIndex, pageSize);
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? partCode, int pageIndex, int pageSize)
    {
        var res = await QueryAsync(partCode, null, isHq: true, isExport: false);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return BuildPageResult(res.Data!, pageIndex, pageSize);
    }

    private static SerApiResult<object> BuildPageResult(List<RptInventoryBalanceGroupByPartRow> all, int pageIndex, int pageSize)
    {
        var idx = Math.Max(0, pageIndex);
        var size = pageSize <= 0 ? 10 : pageSize;
        var itemCount = all.Count;
        var pageCount = itemCount == 0 ? 0 : (itemCount + size - 1) / size;
        var dataList = all.Skip(idx * size).Take(size).ToList();
        return new(true, 200, "0", null, new
        {
            PageIndex = idx,
            PageSize = size,
            ItemCount = itemCount,
            PageCount = pageCount,
            DataList = dataList
        });
    }

    public async Task<SerApiResult<string>> ExportExcelHQAsync(string? partCode)
    {
        var res = await QueryAsync(partCode, null, isHq: true, isExport: true);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var csv = TurboBWave2Helper.BuildCsv(
        [
            ("Mã đại lý", r => r.DealerCode),
            ("Tên đại lý", r => r.DealerName),
            ("Địa chỉ", r => r.CompanyAddress),
            ("Điện thoại", r => r.PhoneNo),
            ("Số lượng tồn kho", r => r.TotalInStockQuantity ?? 0m)
        ], res.Data!);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 5. RptInventoryBalanceStationInvQtyMin (RptInventoryBalanceStationInvQtyMinController.cs — Rpt_InventoryBalance_StationInvQtyMin)

public record RptInventoryBalanceStationInvQtyMinRow(
    string DealerCode,
    string DealerName,
    string CompanyName,
    string CompanyAddress,
    string PhoneNo,
    string PartCode,
    string PartName,
    string Unit,
    decimal QtyMin,
    decimal TotalInStockQuantity);

public interface ITurboBWave2RptInventoryBalanceStationInvQtyMinService
{
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? bomCode);
    Task<SerApiResult<string>> ExportHQAsync(string? dealerCode, string? bomCode);
}

public class TurboBWave2RptInventoryBalanceStationInvQtyMinService(AppDbContext db) : ITurboBWave2RptInventoryBalanceStationInvQtyMinService
{
    private async Task<SerApiResult<List<RptInventoryBalanceStationInvQtyMinRow>>> QueryAsync(
        string? dealerCode, string? bomCode, bool isExport)
    {
        if (isExport && string.IsNullOrWhiteSpace(bomCode))
            return new(false, 400, "ErrCarSv.Rpt_InventoryBalance_StationInvQtyMin_ExportSearchHQ_InvalidPaymentBomCode",
                "Mã BOM không được trống khi xuất báo cáo.", null);

        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);
        var partQuery = db.Parts.AsNoTracking().Where(p => p.IsActive == "1");
        if (TurboBWave2Helper.IsSpecificDealer(dc)) partQuery = partQuery.Where(p => p.DealerCode == dc);
        var parts = await partQuery.ToListAsync();
        var dealers = await db.MstDealers.AsNoTracking().ToDictionaryAsync(d => d.DealerCode.ToUpperInvariant());

        Dictionary<string, MstBOMDtl>? bomByPart = null;
        if (!string.IsNullOrWhiteSpace(bomCode))
        {
            var bc = bomCode.Trim().ToUpperInvariant();
            var bomDetails = await db.MstBOMDtls.AsNoTracking()
                .Where(d => d.BOMCode == bc)
                .ToListAsync();
            bomByPart = bomDetails
                .GroupBy(d => d.PartCode.Trim().ToUpperInvariant())
                .ToDictionary(g => g.Key, g => g.First());
        }

        var rows = new List<RptInventoryBalanceStationInvQtyMinRow>();
        foreach (var p in parts)
        {
            var pc = p.Code.Trim().ToUpperInvariant();
            decimal qtyMin;
            if (bomByPart != null)
            {
                if (!bomByPart.TryGetValue(pc, out var bd)) continue;
                qtyMin = bd.QtyMin;
            }
            else
            {
                qtyMin = p.MinQuantity > 0 ? p.MinQuantity : p.MinStock;
            }

            var inStock = p.InStockQuantity > 0 ? p.InStockQuantity : p.OnHand;
            if (inStock > qtyMin) continue;

            var pDc = TurboBWave2Helper.NormalizeDealer(p.DealerCode);
            dealers.TryGetValue(pDc, out var d);
            rows.Add(new RptInventoryBalanceStationInvQtyMinRow(
                pDc,
                d?.DealerName ?? pDc,
                d?.CompanyName ?? "",
                d?.CompanyAddress ?? "",
                d?.PhoneNo ?? "",
                p.Code,
                p.Name,
                p.Unit,
                qtyMin,
                inStock));
        }

        rows = rows.OrderBy(r => r.DealerCode).ThenBy(r => r.PartCode).ToList();
        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? bomCode)
    {
        var res = await QueryAsync(dealerCode, bomCode, isExport: false);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return new(true, 200, "0", null, new { lst_Rpt_InventoryBalance_StationInvQtyMin = res.Data! });
    }

    public async Task<SerApiResult<string>> ExportHQAsync(string? dealerCode, string? bomCode)
    {
        var res = await QueryAsync(dealerCode, bomCode, isExport: true);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var csv = TurboBWave2Helper.BuildCsv(
        [
            ("Mã đại lý", r => r.DealerCode),
            ("Tên đại lý", r => r.DealerName),
            ("Mã vật tư", r => r.PartCode),
            ("Tên vật tư", r => r.PartName),
            ("Đơn vị tính", r => r.Unit),
            ("SL tồn tối thiểu", r => r.QtyMin),
            ("Tồn kho", r => r.TotalInStockQuantity)
        ], res.Data!);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 6. RptSerCamMarketingHTCSummary (RptSerCamMarketingHTCSummaryController.cs — Rpt_SerCamMarketingHTC_Summary)

public record RptSerCamMarketingHTCSummaryRow(
    string DealerCode,
    int QtyROID,
    int QtyROIDCamHTC,
    int QtyROIDNoCamHTC,
    decimal TotalRevenue,
    decimal TotalRevenueCamHTC,
    decimal TotalRevenueNoCamHTC,
    decimal TotalPartRevenue,
    decimal TotalPartRevenueCamHTC,
    decimal TotalPartDauNhotRevenue,
    decimal TotalPartDauNhotRevenueCamHTC,
    decimal TotalQtyPartGift);

public interface ITurboBWave2RptSerCamMarketingHTCSummaryService
{
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? checkInDateFrom, string? checkInDateTo, string? camMarketingNo);
    Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? checkInDateFrom, string? checkInDateTo, string? camMarketingNo);
}

public class TurboBWave2RptSerCamMarketingHTCSummaryService(AppDbContext db) : ITurboBWave2RptSerCamMarketingHTCSummaryService
{
    private async Task<SerApiResult<List<RptSerCamMarketingHTCSummaryRow>>> QueryAsync(
        string? dealerCode, string? checkInDateFrom, string? checkInDateTo, string? camMarketingNo, bool isExport)
    {
        if (string.IsNullOrWhiteSpace(camMarketingNo))
            return new(false, 400,
                isExport ? "ErrCarSv.Rpt_SerCamMarketingHTC_Summary_ExportSearchHQ_InvalidCamMarketingNo" : "ErrCarSv.Rpt_SerCamMarketingHTC_Summary_SearchHQ_InvalidCamMarketingNo",
                "Mã chiến dịch HTC (CamMarketingNo) không được trống.", null);

        DateTime? fromDt = null, toDt = null;
        if (!string.IsNullOrWhiteSpace(checkInDateFrom))
        {
            if (!TurboBWave2Helper.TryParseDate(checkInDateFrom, out var f))
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày vào xưởng từ không hợp lệ.", null);
            fromDt = f.Date;
        }
        if (!string.IsNullOrWhiteSpace(checkInDateTo))
        {
            if (!TurboBWave2Helper.TryParseDate(checkInDateTo, out var t))
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày vào xưởng đến không hợp lệ.", null);
            toDt = t.Date.AddDays(1).AddTicks(-1);
        }
        if (fromDt.HasValue && toDt.HasValue && fromDt.Value > toDt.Value)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        var cmNo = camMarketingNo.Trim().ToUpperInvariant();
        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);

        var q = db.ROs.AsNoTracking().Include(r => r.Lines)
            .Where(r => r.Status == ROStatus.Paid || r.Status == ROStatus.Finished);
        if (TurboBWave2Helper.IsSpecificDealer(dc)) q = q.Where(r => r.DealerCode == dc);
        if (fromDt.HasValue) q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) >= fromDt.Value);
        if (toDt.HasValue) q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) <= toDt.Value);

        var ros = await q.AsNoTracking().ToListAsync();
        var partsById = await db.Parts.AsNoTracking().ToDictionaryAsync(p => p.Id);

        var rows = ros
            .GroupBy(r => TurboBWave2Helper.NormalizeDealer(r.DealerCode))
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var camRos = g.Where(r => r.Lines.Any(l => string.Equals(l.CamMarketingNo?.Trim(), cmNo, StringComparison.OrdinalIgnoreCase))).ToList();
                var noCamRos = g.Where(r => !r.Lines.Any(l => string.Equals(l.CamMarketingNo?.Trim(), cmNo, StringComparison.OrdinalIgnoreCase))).ToList();

                decimal SumRev(IEnumerable<RepairOrder> list) => list.Sum(r => RoService.Revenue(r));
                decimal SumPart(IEnumerable<RepairOrder> list) => list.Sum(r => RoService.Revenue(r, l => l.Type == LineType.Part));
                decimal SumCamPart(IEnumerable<RepairOrder> list) => list.Sum(r => RoService.Revenue(r,
                    l => l.Type == LineType.Part && string.Equals(l.CamMarketingNo?.Trim(), cmNo, StringComparison.OrdinalIgnoreCase)));
                bool IsOil(RepairLine l)
                {
                    if (l.PartId.HasValue && partsById.TryGetValue(l.PartId.Value, out var p))
                    {
                        var gName = (p.PartGroupName ?? p.GroupName ?? p.PartTypeName ?? "").ToUpperInvariant();
                        if (gName.Contains("DẦU") || gName.Contains("OIL") || gName.Contains("NHỚT")) return true;
                    }
                    var n = (l.Name ?? "").ToUpperInvariant();
                    return n.Contains("DẦU") || n.Contains("NHỚT") || n.Contains("OIL");
                }
                decimal SumOil(IEnumerable<RepairOrder> list) => list.Sum(r => RoService.Revenue(r, l => l.Type == LineType.Part && IsOil(l)));
                decimal SumCamOil(IEnumerable<RepairOrder> list) => list.Sum(r => RoService.Revenue(r,
                    l => l.Type == LineType.Part && IsOil(l) && string.Equals(l.CamMarketingNo?.Trim(), cmNo, StringComparison.OrdinalIgnoreCase)));
                decimal SumGiftQty(IEnumerable<RepairOrder> list) => list.SelectMany(r => r.Lines)
                    .Where(l => l.Type == LineType.Part
                             && string.Equals(l.CamMarketingNo?.Trim(), cmNo, StringComparison.OrdinalIgnoreCase)
                             && (l.ItemCode ?? "").Trim().StartsWith("QT00", StringComparison.OrdinalIgnoreCase))
                    .Sum(l => l.Quantity);

                return new RptSerCamMarketingHTCSummaryRow(
                    g.Key,
                    g.Count(),
                    camRos.Count,
                    noCamRos.Count,
                    Math.Round(SumRev(g), 2),
                    Math.Round(SumRev(camRos), 2),
                    Math.Round(SumRev(noCamRos), 2),
                    Math.Round(SumPart(g), 2),
                    Math.Round(SumCamPart(camRos), 2),
                    Math.Round(SumOil(g), 2),
                    Math.Round(SumCamOil(camRos), 2),
                    SumGiftQty(camRos));
            })
            .ToList();

        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? checkInDateFrom, string? checkInDateTo, string? camMarketingNo)
    {
        var res = await QueryAsync(dealerCode, checkInDateFrom, checkInDateTo, camMarketingNo, isExport: false);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return new(true, 200, "0", null, new { lst_Rpt_SerCamMarketingHTC_Summary = res.Data! });
    }

    public async Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? checkInDateFrom, string? checkInDateTo, string? camMarketingNo)
    {
        var res = await QueryAsync(dealerCode, checkInDateFrom, checkInDateTo, camMarketingNo, isExport: true);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var csv = TurboBWave2Helper.BuildCsv(
        [
            ("Mã đại lý", r => r.DealerCode),
            ("Tổng số lượt xe dịch vụ", r => r.QtyROID),
            ("Tổng lượt xe khuyến mại", r => r.QtyROIDCamHTC),
            ("Tổng lượt xe không khuyến mại", r => r.QtyROIDNoCamHTC),
            ("Doanh thu dịch vụ", r => r.TotalRevenue),
            ("Doanh thu xe khuyến mại", r => r.TotalRevenueCamHTC),
            ("Doanh thu xe không khuyến mại", r => r.TotalRevenueNoCamHTC),
            ("Doanh thu phụ tùng", r => r.TotalPartRevenue),
            ("Doanh thu phụ tùng khuyến mại", r => r.TotalPartRevenueCamHTC),
            ("Doanh thu phụ tùng dầu nhớt", r => r.TotalPartDauNhotRevenue),
            ("Doanh thu phụ tùng dầu nhớt khuyến mại", r => r.TotalPartDauNhotRevenueCamHTC),
            ("Tiêu thụ quà tặng", r => r.TotalQtyPartGift)
        ], res.Data!);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 7. RptSerRODetail (RptSerRODetailController.cs — Rpt_SerRO_Detail)

public record RptSerRODetailRow(
    string DealerCode,
    string RONo,
    string PlateNo,
    string FrameNo,
    string CusName,
    string Creator,
    string CreatorName,
    DateTime? CheckInDate,
    DateTime? ActualDeliveryDate,
    string ItemCode,
    string ItemName,
    string ItemType,
    string ROType,
    string ROTypeName,
    string ExpenseType,
    string ExpenseTypeName,
    decimal Price,
    decimal VAT,
    decimal Quantity,
    decimal ThanhTienChuaVAT,
    decimal ThanhTienCoVAT,
    int Status,
    string StatusName);

public interface ITurboBWave2RptSerRODetailService
{
    Task<SerApiResult<object>> SearchAsync(string? dealerCode, string? checkInDateFrom, string? checkInDateTo,
        string? actualDeliveryDateFrom, string? actualDeliveryDateTo, bool isHq);
    Task<SerApiResult<string>> ExportCsvAsync(string? dealerCode, string? checkInDateFrom, string? checkInDateTo,
        string? actualDeliveryDateFrom, string? actualDeliveryDateTo, bool isHq);
}

public class TurboBWave2RptSerRODetailService(AppDbContext db) : ITurboBWave2RptSerRODetailService
{
    private const int MaxMonths = 2;

    private async Task<SerApiResult<List<RptSerRODetailRow>>> QueryAsync(
        string? dealerCode, string? checkInDateFrom, string? checkInDateTo,
        string? actualDeliveryDateFrom, string? actualDeliveryDateTo, bool isHq, bool isExport)
    {
        var op = (isHq, isExport) switch
        {
            (true, true) => "ExportExcelHQ",
            (true, false) => "SearchHQ",
            (false, true) => "ExportExcelDL",
            _ => "SearchDL"
        };

        DateTime? ciFrom = null, ciTo = null, adFrom = null, adTo = null;
        if (!string.IsNullOrWhiteSpace(checkInDateFrom))
        {
            if (!TurboBWave2Helper.TryParseDate(checkInDateFrom, out var dt))
                return new(false, 400, $"ErrCarSv.RptSerRODetail_{op}_InvalidCheckInDateFrom", "CheckInDateFrom không hợp lệ.", null);
            ciFrom = dt.Date;
        }
        if (!string.IsNullOrWhiteSpace(checkInDateTo))
        {
            if (!TurboBWave2Helper.TryParseDate(checkInDateTo, out var dt))
                return new(false, 400, $"ErrCarSv.RptSerRODetail_{op}_InvalidCheckInDateTo", "CheckInDateTo không hợp lệ.", null);
            ciTo = dt.Date.AddDays(1).AddTicks(-1);
        }
        if (!string.IsNullOrWhiteSpace(actualDeliveryDateFrom))
        {
            if (!TurboBWave2Helper.TryParseDate(actualDeliveryDateFrom, out var dt))
                return new(false, 400, $"ErrCarSv.RptSerRODetail_{op}_InvalidActualDeliveryDateFrom", "ActualDeliveryDateFrom không hợp lệ.", null);
            adFrom = dt.Date;
        }
        if (!string.IsNullOrWhiteSpace(actualDeliveryDateTo))
        {
            if (!TurboBWave2Helper.TryParseDate(actualDeliveryDateTo, out var dt))
                return new(false, 400, $"ErrCarSv.RptSerRODetail_{op}_InvalidActualDeliveryDateTo", "ActualDeliveryDateTo không hợp lệ.", null);
            adTo = dt.Date.AddDays(1).AddTicks(-1);
        }

        if ((!ciFrom.HasValue || !ciTo.HasValue) && (!adFrom.HasValue || !adTo.HasValue))
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Phải chọn ít nhất 1 khoảng ngày (CheckIn hoặc Giao xe).", null);
        if (ciFrom.HasValue && ciTo.HasValue)
        {
            if (ciFrom.Value > ciTo.Value || TurboBWave2Helper.GetMonthsBetween(ciFrom.Value, ciTo.Value) > MaxMonths)
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Khoảng ngày vào xưởng không hợp lệ hoặc vượt quá 2 tháng.", null);
        }
        if (adFrom.HasValue && adTo.HasValue)
        {
            if (adFrom.Value > adTo.Value || TurboBWave2Helper.GetMonthsBetween(adFrom.Value, adTo.Value) > MaxMonths)
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Khoảng ngày giao xe không hợp lệ hoặc vượt quá 2 tháng.", null);
        }

        var q = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .AsQueryable();

        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);
        if (TurboBWave2Helper.IsSpecificDealer(dc)) q = q.Where(r => r.DealerCode == dc);
        if (ciFrom.HasValue) q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) >= ciFrom.Value);
        if (ciTo.HasValue) q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) <= ciTo.Value);
        if (adFrom.HasValue) q = q.Where(r => r.FinishedAt != null && r.FinishedAt >= adFrom.Value);
        if (adTo.HasValue) q = q.Where(r => r.FinishedAt != null && r.FinishedAt <= adTo.Value);

        var ros = await q.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).AsNoTracking().ToListAsync();
        var rows = new List<RptSerRODetailRow>();

        foreach (var ro in ros)
        {
            var roDc = TurboBWave2Helper.NormalizeDealer(ro.DealerCode);
            var plate = ro.PlateNo ?? ro.Car.Plate;
            var vin = ro.FrameNo ?? ro.Car.Vin ?? "";
            var cusName = ro.CusName ?? ro.Customer.Name;
            var creator = ro.ServiceAdvisor ?? ro.CreatedBy;
            var checkIn = ro.IntakeAt ?? ro.CreatedAt;

            if (ro.Lines.Count == 0)
            {
                rows.Add(new RptSerRODetailRow(
                    roDc, ro.Code, plate, vin, cusName, creator, creator, checkIn, ro.FinishedAt,
                    "", "", "", ro.ROType ?? "", ro.ROType ?? "", "", "", 0m, 0m, 0m, 0m, 0m,
                    (int)ro.Status, TurboBWave2Helper.StatusNameVi(ro.Status)));
                continue;
            }

            foreach (var l in ro.Lines)
            {
                var beforeVat = Math.Round(TurboBWave2Helper.LineBeforeVat(l), 2);
                var afterVat = Math.Round(TurboBWave2Helper.LineAfterVat(l), 2);
                var roType = l.ROType ?? ro.ROType ?? "";
                rows.Add(new RptSerRODetailRow(
                    roDc,
                    ro.Code,
                    plate,
                    vin,
                    cusName,
                    creator,
                    creator,
                    checkIn,
                    ro.FinishedAt,
                    l.ItemCode ?? "",
                    l.Name,
                    l.Type == LineType.Labor ? "SERVICE" : "PART",
                    roType,
                    roType,
                    l.ExpenseType,
                    l.ExpenseType,
                    l.UnitPrice,
                    l.VAT,
                    l.Quantity,
                    beforeVat,
                    afterVat,
                    (int)ro.Status,
                    TurboBWave2Helper.StatusNameVi(ro.Status)));
            }
        }

        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchAsync(string? dealerCode, string? checkInDateFrom, string? checkInDateTo,
        string? actualDeliveryDateFrom, string? actualDeliveryDateTo, bool isHq)
    {
        var res = await QueryAsync(dealerCode, checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo, isHq, isExport: false);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return new(true, 200, "0", null, new { List_Rpt_SerRO_Detail = res.Data! });
    }

    public async Task<SerApiResult<string>> ExportCsvAsync(string? dealerCode, string? checkInDateFrom, string? checkInDateTo,
        string? actualDeliveryDateFrom, string? actualDeliveryDateTo, bool isHq)
    {
        var res = await QueryAsync(dealerCode, checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo, isHq, isExport: true);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var csv = TurboBWave2Helper.BuildCsv(
        [
            ("Mã đại lý", r => r.DealerCode),
            ("Số báo giá", r => r.RONo),
            ("Biển số xe", r => r.PlateNo),
            ("VIN", r => r.FrameNo),
            ("Tên KH", r => r.CusName),
            ("CVDV", r => r.Creator),
            ("Ngày vào xưởng", r => r.CheckInDate?.ToString("yyyy-MM-dd HH:mm") ?? ""),
            ("Ngày giao xe", r => r.ActualDeliveryDate?.ToString("yyyy-MM-dd HH:mm") ?? ""),
            ("Mã CV/PT", r => r.ItemCode),
            ("Tên CV/PT", r => r.ItemName),
            ("Loại", r => r.ItemType),
            ("Loại hình CV", r => r.ROType),
            ("Đối tượng TT", r => r.ExpenseType),
            ("Đơn giá", r => r.Price),
            ("VAT", r => r.VAT),
            ("Số lượng", r => r.Quantity),
            ("Thành tiền chưa VAT", r => r.ThanhTienChuaVAT),
            ("Thành tiền có VAT", r => r.ThanhTienCoVAT),
            ("Trạng thái", r => r.StatusName)
        ], res.Data!);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 8. RptSlowRotationParts (RptSlowRotationPartsController.cs — Rpt_SlowRotationParts)

public record RptSlowRotationPartsRow(
    int PartID,
    string DealerCode,
    string PartCode,
    string VieName,
    string Unit,
    DateTime? StockInDate,
    DateTime? StockOutDate,
    DateTime TransactionDate,
    int RotaionTime);

public interface ITurboBWave2RptSlowRotationPartsService
{
    Task<SerApiResult<object>> SearchAsync(string? dealerCode, string? partCode, string? vieName,
        string? rotationTimeValueFrom, string? rotationTimeValueTo, string? tradingDateFrom, string? tradingDateTo, bool isHq);
    Task<SerApiResult<string>> ExportCsvAsync(string? dealerCode, string? partCode, string? vieName,
        string? rotationTimeValueFrom, string? rotationTimeValueTo, string? tradingDateFrom, string? tradingDateTo, bool isHq);
}

public class TurboBWave2RptSlowRotationPartsService(AppDbContext db) : ITurboBWave2RptSlowRotationPartsService
{
    private async Task<SerApiResult<List<RptSlowRotationPartsRow>>> QueryAsync(
        string? dealerCode, string? partCode, string? vieName,
        string? rotationTimeValueFrom, string? rotationTimeValueTo, string? tradingDateFrom, string? tradingDateTo,
        bool isHq, bool isExport)
    {
        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);
        if (isHq && string.IsNullOrEmpty(dc))
            return new(false, 400,
                isExport ? "ErrCarSv.Rpt_SlowRotationParts_ExportSearchHQ_InvalidDealerCode" : "ErrCarSv.Rpt_SlowRotationParts_SearchHQ_InvalidDealerCode",
                "Mã đại lý không được trống.", null);

        var op = (isHq, isExport) switch
        {
            (true, true) => "ExportSearchHQ",
            (true, false) => "SearchHQ",
            (false, true) => "ExportSearchDL",
            _ => "SearchDL"
        };

        int? rotFrom = null, rotTo = null;
        if (!string.IsNullOrWhiteSpace(rotationTimeValueFrom))
        {
            if (!int.TryParse(rotationTimeValueFrom.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var rf) || rf < 0)
                return new(false, 400, $"ErrCarSv.RptSlowRotationParts_{op}_InvalidRotationTimeValueFrom", "Thời gian luân chuyển từ không hợp lệ.", null);
            rotFrom = rf;
        }
        if (!string.IsNullOrWhiteSpace(rotationTimeValueTo))
        {
            if (!int.TryParse(rotationTimeValueTo.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var rt) || rt < 0)
                return new(false, 400, $"ErrCarSv.RptSlowRotationParts_{op}_InvalidRotationTimeValueTo", "Thời gian luân chuyển đến không hợp lệ.", null);
            rotTo = rt;
        }
        if (rotFrom.HasValue && rotTo.HasValue && rotFrom.Value > rotTo.Value)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Thời gian luân chuyển từ không được lớn hơn Đến.", null);

        DateTime? trFrom = null, trTo = null;
        if (!string.IsNullOrWhiteSpace(tradingDateFrom))
        {
            if (!TurboBWave2Helper.TryParseDate(tradingDateFrom, out var tf))
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày giao dịch từ không hợp lệ.", null);
            trFrom = tf.Date;
        }
        if (!string.IsNullOrWhiteSpace(tradingDateTo))
        {
            if (!TurboBWave2Helper.TryParseDate(tradingDateTo, out var tt))
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày giao dịch đến không hợp lệ.", null);
            trTo = tt.Date.AddDays(1).AddTicks(-1);
        }
        if (trFrom.HasValue && trTo.HasValue && trFrom.Value > trTo.Value)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Ngày giao dịch từ không được lớn hơn Đến ngày.", null);

        var q = db.Parts.AsNoTracking().Where(p => p.IsActive == "1");
        if (TurboBWave2Helper.IsSpecificDealer(dc)) q = q.Where(p => p.DealerCode == dc);
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pc = partCode.Trim().ToUpperInvariant();
            q = q.Where(p => p.Code == pc || (p.TSTPartCode != null && p.TSTPartCode == pc));
        }
        if (!string.IsNullOrWhiteSpace(vieName))
        {
            var pat = TurboBWave2Helper.LikePattern(vieName);
            q = q.Where(p => EF.Functions.Like(p.Name, pat, "\\"));
        }

        var parts = await q.OrderBy(p => p.Id).Select(p => new { p.Id, p.DealerCode, p.Code, p.Name, p.Unit, p.CreatedDate }).ToListAsync();
        // Ghép bảng trước rồi mới lấy ngày lớn nhất: để EF tự dịch thì mỗi phụ tùng thành một truy vấn con quét cả bảng.
        var stockInDates = await db.SerInvStockInDetails.AsNoTracking()
            .Join(db.SerInvStockIns.Where(s => s.Status == SerInvStockInStatusCode.Finished), d => d.StockInID, s => s.Id, (d, s) => new { PartId = d.PartID, Date = s.StockInDate })
            .GroupBy(x => x.PartId)
            .Select(g => new { PartId = g.Key, MaxDate = g.Max(x => x.Date) })
            .ToDictionaryAsync(x => x.PartId, x => x.MaxDate);

        var stockOutDates = await db.SerInvStockOutDetails.AsNoTracking()
            .Join(db.SerInvStockOuts.Where(s => s.Status == SerInvStockOutStatusCode.Finished), d => d.StockOutId, s => s.Id, (d, s) => new { d.PartId, Date = s.StockOutTime })
            .GroupBy(x => x.PartId)
            .Select(g => new { PartId = g.Key, MaxDate = g.Max(x => x.Date) })
            .ToDictionaryAsync(x => x.PartId, x => x.MaxDate);

        var legacyOutDates = await db.StockOuts.AsNoTracking()
            .GroupBy(s => s.PartId)
            .Select(g => new { PartId = g.Key, MaxDate = g.Max(x => x.CreatedAt) })
            .ToDictionaryAsync(x => x.PartId, x => x.MaxDate);

        var today = DateTime.Today;
        var rows = new List<RptSlowRotationPartsRow>();
        foreach (var p in parts)
        {
            DateTime? inDt = stockInDates.TryGetValue(p.Id, out var idt) ? idt : null;
            DateTime? outDt = stockOutDates.TryGetValue(p.Id, out var odt) ? odt : null;
            if (legacyOutDates.TryGetValue(p.Id, out var lodt) && (!outDt.HasValue || lodt > outDt.Value))
                outDt = lodt;

            var txDt = new[] { inDt, outDt }.Where(d => d.HasValue).Select(d => d!.Value).DefaultIfEmpty(p.CreatedDate).Max();
            var rotDays = Math.Max(0, (today - txDt.Date).Days);

            if (rotFrom.HasValue && rotDays < rotFrom.Value) continue;
            if (rotTo.HasValue && rotDays > rotTo.Value) continue;
            if (trFrom.HasValue && txDt < trFrom.Value) continue;
            if (trTo.HasValue && txDt > trTo.Value) continue;

            rows.Add(new RptSlowRotationPartsRow(
                p.Id,
                TurboBWave2Helper.NormalizeDealer(p.DealerCode),
                p.Code,
                p.Name,
                p.Unit,
                inDt,
                outDt,
                txDt,
                rotDays));
        }

        rows = rows.OrderBy(r => r.VieName, StringComparer.OrdinalIgnoreCase).ToList();
        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchAsync(string? dealerCode, string? partCode, string? vieName,
        string? rotationTimeValueFrom, string? rotationTimeValueTo, string? tradingDateFrom, string? tradingDateTo, bool isHq)
    {
        var res = await QueryAsync(dealerCode, partCode, vieName, rotationTimeValueFrom, rotationTimeValueTo, tradingDateFrom, tradingDateTo, isHq, isExport: false);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return new(true, 200, "0", null, new { lst_Rpt_SlowRotationParts = res.Data! });
    }

    public async Task<SerApiResult<string>> ExportCsvAsync(string? dealerCode, string? partCode, string? vieName,
        string? rotationTimeValueFrom, string? rotationTimeValueTo, string? tradingDateFrom, string? tradingDateTo, bool isHq)
    {
        var res = await QueryAsync(dealerCode, partCode, vieName, rotationTimeValueFrom, rotationTimeValueTo, tradingDateFrom, tradingDateTo, isHq, isExport: true);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var csv = TurboBWave2Helper.BuildCsv(
        [
            ("Mã đại lý", r => r.DealerCode),
            ("Mã phụ tùng", r => r.PartCode),
            ("Tên phụ tùng", r => r.VieName),
            ("Đơn vị tính", r => r.Unit),
            ("Ngày nhập kho gần nhất", r => r.StockInDate?.ToString("yyyy-MM-dd") ?? ""),
            ("Ngày xuất kho gần nhất", r => r.StockOutDate?.ToString("yyyy-MM-dd") ?? ""),
            ("Ngày giao dịch gần nhất", r => r.TransactionDate.ToString("yyyy-MM-dd")),
            ("Thời gian luân chuyển (Ngày)", r => r.RotaionTime)
        ], res.Data!);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 9. RptVehicleServiceFrequency (RptVehicleServiceFrequencyController.cs — Rpt_Vehicle_Service_Frequency)

public record RptVehicleServiceFrequencyRow(
    string DealerCode,
    string PlateNo,
    string FrameNo,
    string CusName,
    int CheckInCount);

public record RptVehicleServiceFrequencyDtlRow(
    string DealerCode,
    string RONo,
    string CusName,
    string PlateNo,
    string FrameNo,
    string ModelName,
    int Km,
    string Creator,
    DateTime? CheckInDate,
    DateTime? ActualDeliveryDate,
    string CusRequest);

public interface ITurboBWave2RptVehicleServiceFrequencyService
{
    Task<SerApiResult<object>> SearchAsync(string? dealerCode, string? fromDate, string? toDate, bool isHq);
    Task<SerApiResult<string>> ExportCsvAsync(string? dealerCode, string? fromDate, string? toDate, bool isHq);
}

public class TurboBWave2RptVehicleServiceFrequencyService(AppDbContext db) : ITurboBWave2RptVehicleServiceFrequencyService
{
    private sealed record FreqResult(
        int TotalCar,
        int TotalRO,
        double Avf,
        List<RptVehicleServiceFrequencyRow> SummaryRows,
        List<RptVehicleServiceFrequencyDtlRow> DetailRows);

    private async Task<SerApiResult<FreqResult>> QueryAsync(string? dealerCode, string? fromDate, string? toDate, bool isHq, bool isExport)
    {
        var op = (isHq, isExport) switch
        {
            (true, true) => "ExportHQ",
            (true, false) => "SearchHQ",
            (false, true) => "ExportDL",
            _ => "SearchDL"
        };

        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);
        if (isHq && string.IsNullOrEmpty(dc))
            return new(false, 400, $"ErrCarSv.Rpt_Vehicle_Service_Frequency_{op}_DealerCodeEmpty", "Mã đại lý không được trống.", null);

        if (string.IsNullOrWhiteSpace(fromDate) || !TurboBWave2Helper.TryParseDate(fromDate, out var fDt))
            return new(false, 400, $"ErrCarSv.Rpt_Vehicle_Service_Frequency_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);

        DateTime tDt;
        if (!string.IsNullOrWhiteSpace(toDate))
        {
            if (!TurboBWave2Helper.TryParseDate(toDate, out var parsedTo))
                return new(false, 400, $"ErrCarSv.Rpt_Vehicle_Service_Frequency_{op}_InvalidDateTimeSearch", "Đến ngày không hợp lệ.", null);
            if (fDt.Date > parsedTo.Date)
                return new(false, 400, $"ErrCarSv.Rpt_Vehicle_Service_Frequency_{op}_InvalidDateTimeSearch", "Từ ngày không được lớn hơn Đến ngày.", null);
            tDt = parsedTo.Date.AddDays(1).AddTicks(-1);
        }
        else
        {
            tDt = DateTime.Today.AddDays(1).AddTicks(-1);
        }

        if (fDt.Date.AddYears(1) < tDt.Date)
            return new(false, 400, $"ErrCarSv.RptVehicleServiceFrequency_{op}_OnlyBeenSearchAboutFor1Year", "Chỉ được tìm kiếm trong khoảng thời gian 1 năm.", null);

        var q = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .Where(r => r.Status == ROStatus.Finished)
            .Where(r => (r.IntakeAt ?? r.CreatedAt) >= fDt.Date && (r.IntakeAt ?? r.CreatedAt) <= tDt);

        if (TurboBWave2Helper.IsSpecificDealer(dc)) q = q.Where(r => r.DealerCode == dc);
        var ros = await q.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).AsNoTracking().ToListAsync();

        var groups = ros
            .GroupBy(r => new { Dealer = TurboBWave2Helper.NormalizeDealer(r.DealerCode), Plate = (r.PlateNo ?? r.Car.Plate).Trim().ToUpperInvariant() })
            .ToList();

        var frequentGroups = groups.Where(g => g.Count() >= 2).ToList();
        var summaryRows = frequentGroups
            .Select(g =>
            {
                var first = g.First();
                return new RptVehicleServiceFrequencyRow(
                    g.Key.Dealer,
                    first.PlateNo ?? first.Car.Plate,
                    first.FrameNo ?? first.Car.Vin ?? "",
                    first.CusName ?? first.Customer.Name,
                    g.Count());
            })
            .OrderByDescending(x => x.CheckInCount)
            .ThenBy(x => x.PlateNo)
            .ToList();

        var frequentRos = frequentGroups.SelectMany(g => g).OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).ToList();
        var detailRows = frequentRos.Select(r => new RptVehicleServiceFrequencyDtlRow(
            TurboBWave2Helper.NormalizeDealer(r.DealerCode),
            r.Code,
            r.CusName ?? r.Customer.Name,
            r.PlateNo ?? r.Car.Plate,
            r.FrameNo ?? r.Car.Vin ?? "",
            r.ModelName ?? r.Car.Model,
            r.Odometer,
            r.ServiceAdvisor ?? r.CreatedBy,
            r.IntakeAt ?? r.CreatedAt,
            r.FinishedAt,
            r.CustomerRequest ?? "")).ToList();

        var totalCar = groups.Count;
        var totalRo = ros.Count;
        var avf = totalCar > 0 ? Math.Round((double)totalRo / totalCar, 2) : 0d;

        return new(true, 200, "0", null, new FreqResult(totalCar, totalRo, avf, summaryRows, detailRows));
    }

    public async Task<SerApiResult<object>> SearchAsync(string? dealerCode, string? fromDate, string? toDate, bool isHq)
    {
        var res = await QueryAsync(dealerCode, fromDate, toDate, isHq, isExport: false);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var d = res.Data!;
        return new(true, 200, "0", null, new
        {
            Rpt_Vehicle_Service_Frequency = new { totalcar = d.TotalCar, totalro = d.TotalRO, avf = d.Avf },
            Lst_Rpt_Vehicle_Service_Frequency = d.SummaryRows,
            Lst_Rpt_Vehicle_Service_FrequencyDtl = d.DetailRows
        });
    }

    public async Task<SerApiResult<string>> ExportCsvAsync(string? dealerCode, string? fromDate, string? toDate, bool isHq)
    {
        var res = await QueryAsync(dealerCode, fromDate, toDate, isHq, isExport: true);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var csv = TurboBWave2Helper.BuildCsv(
        [
            ("Mã đại lý", r => r.DealerCode),
            ("Biển số", r => r.PlateNo),
            ("Số VIN", r => r.FrameNo),
            ("Tên khách hàng", r => r.CusName),
            ("Số lần checkin", r => r.CheckInCount)
        ], res.Data!.SummaryRows);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 10. Ser_InvReportCusDebitRpt (Ser_InvReportCusDebitRptController.cs — Ser_InvReportCusDebitRpt)

public record SerInvReportCusDebitRptRow(
    string DealerCode,
    int CusID,
    string CusName,
    string Phone,
    string GroupName,
    string GroupNo,
    string GroupAddress,
    decimal TGD,
    decimal PST,
    decimal PSG,
    decimal TGC);

public interface ITurboBWave2SerInvReportCusDebitRptService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate);
}

public class TurboBWave2SerInvReportCusDebitRptService(AppDbContext db) : ITurboBWave2SerInvReportCusDebitRptService
{
    private async Task<SerApiResult<List<SerInvReportCusDebitRptRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string op)
    {
        if (string.IsNullOrWhiteSpace(fromDate) || !TurboBWave2Helper.TryParseDate(fromDate, out var fDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportCusDebitRpt_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(toDate) || !TurboBWave2Helper.TryParseDate(toDate, out var tDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportCusDebitRpt_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
        if (fDt.Date > tDt.Date)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        var fromStart = fDt.Date;
        var toEnd = tDt.Date.AddDays(1).AddTicks(-1);
        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);

        var debitQ = db.SerCusDebits.AsNoTracking().Where(d => d.DebitType == "1");
        var payQ = db.SerPayments.AsNoTracking().Where(p => p.PaymentType == "1" && p.CusID != null);
        var cusQ = db.Customers.AsNoTracking().AsQueryable();

        if (TurboBWave2Helper.IsSpecificDealer(dc))
        {
            debitQ = debitQ.Where(d => d.DealerCode == dc);
            payQ = payQ.Where(p => p.DealerCode == dc);
            cusQ = cusQ.Where(c => c.DealerCode == dc);
        }

        var debits = await debitQ.Where(d => d.DebitDate <= toEnd).AsNoTracking().ToListAsync();
        var payments = await payQ.Where(p => p.PayDate <= toEnd).AsNoTracking().ToListAsync();
        var customers = await cusQ.ToDictionaryAsync(c => c.Id);

        var groupLinks = await db.SerCustomerGroupCustomers.AsNoTracking().ToListAsync();
        var groups = await db.SerCustomerGroups.AsNoTracking().ToDictionaryAsync(g => g.Id);
        var cusGroupMap = groupLinks
            .GroupBy(l => l.CusID)
            .ToDictionary(g => g.Key, g =>
            {
                var first = g.First();
                groups.TryGetValue(first.CustomerGroupId, out var grp);
                return (GroupName: grp?.GroupName ?? "", GroupNo: first.GroupNo, GroupAddress: grp?.Address ?? first.Address ?? "");
            });

        var cusIds = debits.Select(d => d.CusId).Union(payments.Select(p => p.CusID!.Value)).Distinct().ToList();
        var rows = new List<SerInvReportCusDebitRptRow>();

        foreach (var cid in cusIds)
        {
            customers.TryGetValue(cid, out var cus);
            var cDebits = debits.Where(d => d.CusId == cid).ToList();
            var cPays = payments.Where(p => p.CusID == cid).ToList();

            var tgd = cDebits.Where(d => d.DebitDate < fromStart).Sum(d => d.DebitAmount)
                    - cPays.Where(p => p.PayDate < fromStart).Sum(p => p.PaymentAmount);
            var pst = cDebits.Where(d => d.DebitDate >= fromStart && d.DebitDate <= toEnd).Sum(d => d.DebitAmount);
            var psg = cPays.Where(p => p.PayDate >= fromStart && p.PayDate <= toEnd).Sum(p => p.PaymentAmount);
            var tgc = tgd + pst - psg;

            cusGroupMap.TryGetValue(cid, out var gm);
            var rowDc = TurboBWave2Helper.IsSpecificDealer(dc) ? dc : TurboBWave2Helper.NormalizeDealer(cus?.DealerCode);
            rows.Add(new SerInvReportCusDebitRptRow(
                rowDc,
                cid,
                cus?.Name ?? $"KH #{cid}",
                cus?.Phone ?? cus?.Mobile ?? "",
                gm.GroupName ?? "",
                gm.GroupNo ?? "",
                !string.IsNullOrEmpty(gm.GroupAddress) ? gm.GroupAddress : (cus?.Address ?? ""),
                Math.Round(tgd, 2),
                Math.Round(pst, 2),
                Math.Round(psg, 2),
                Math.Round(tgc, 2)));
        }

        rows = rows.OrderBy(r => r.CusName).ToList();
        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var res = await QueryAsync(dealerCode, fromDate, toDate, "SearchDL");
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return new(true, 200, "0", null, new { lst_Ser_InvReportCusDebitRpt = res.Data! });
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var res = await QueryAsync(dealerCode, fromDate, toDate, "ExportSearchDL");
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var csv = TurboBWave2Helper.BuildCsv(
        [
            ("Tên Khách", r => r.CusName),
            ("Địa chỉ", r => r.GroupAddress),
            ("Điện thoại", r => r.Phone),
            ("Đầu kỳ", r => r.TGD),
            ("PS Tăng", r => r.PST),
            ("PS Giảm", r => r.PSG),
            ("Tổng số tiền", r => r.TGC)
        ], res.Data!);
        return new(true, 200, "0", null, csv);
    }

    public async Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var res = await QueryAsync(dealerCode, fromDate, toDate, "PrintDL");
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var rows = res.Data!;
        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);
        var dealer = string.IsNullOrEmpty(dc) ? null : await db.MstDealers.AsNoTracking().FirstOrDefaultAsync(d => d.DealerCode == dc);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO CÔNG NỢ KHÁCH HÀNG",
            dealerCode = dc,
            dealerName = dealer?.DealerName ?? dc,
            fromDate,
            toDate,
            tgdSum = rows.Sum(r => r.TGD),
            pstSum = rows.Sum(r => r.PST),
            psgSum = rows.Sum(r => r.PSG),
            tgcSum = rows.Sum(r => r.TGC),
            lst_Ser_InvReportCusDebitRpt = rows
        });
    }
}

#endregion

#region 11. SerCampaignDealerRpt (SerCampaignDealerRptController.cs — Ser_CampaignDealerRpt)

public record SerCampaignDealerRptHeader(string DealerCode, string DealerName, string CompanyName, string CompanyAddress);
public record RptCarSumHyundaiRow(decimal SumPartAmount, decimal ServiceAmount, int CarHyundaiCount);
public record RptCarSumOrtherRow(decimal SumPartAmount, decimal SumOilAmount, decimal ServiceAmount, int CarOrtherCount);
public record RptCampaignForDealerSendRow(
    int ROID, string RONo, string CusName, string CusPhone, string plateNo, string FrameNo,
    string TradeMarkCode, string ModelName, string ModelCode, int KM, string CusRequest,
    DateTime? ActualDeliveryDate, decimal PartAmount, decimal ServiceAmount, decimal SumAmount);
public record RptCampaignPartRow(
    int ROID, string RONO, int PartID, decimal Factor, decimal Price, decimal Quantity, decimal VAT,
    string CamID, decimal ropAmount, decimal ropVAT, string PartCode, string VieName);
public record RptCampaignServiceRow(
    int ROID, string RONO, string SerID, decimal Factor, decimal Price, decimal VAT,
    string CamID, decimal rsiAmount, decimal rsiVAT, string SerCode, string SerName);

public interface ITurboBWave2SerCampaignDealerRptService
{
    Task<SerApiResult<object>> SearchAsync(string? dealerCode, string? camID, bool isHq);
    Task<SerApiResult<string>> ExportCsvAsync(string? dealerCode, string? camID, bool isHq);
}

public class TurboBWave2SerCampaignDealerRptService(AppDbContext db) : ITurboBWave2SerCampaignDealerRptService
{
    private sealed record CampaignRptData(
        SerCampaignDealerRptHeader Dealer,
        RptCarSumHyundaiRow Hyundai,
        RptCarSumOrtherRow Other,
        List<RptCampaignForDealerSendRow> ForDealerSend,
        List<RptCampaignPartRow> Parts,
        List<RptCampaignServiceRow> Services);

    private async Task<SerApiResult<CampaignRptData>> QueryAsync(string? dealerCode, string? camID)
    {
        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);
        if (string.IsNullOrEmpty(dc))
            return new(false, 400, "ErrCarSv.Ser_CampaignDealerRpt_SearchHQ_InvalidDealerCode", "Mã đại lý không được trống.", null);
        if (string.IsNullOrWhiteSpace(camID))
            return new(false, 400, "ErrCarSv.Ser_CampaignDealerRpt_SearchHQ_InvalidCamID", "Mã chiến dịch không được trống.", null);

        var camKey = camID.Trim();
        var dealer = await db.MstDealers.AsNoTracking().FirstOrDefaultAsync(d => d.DealerCode == dc);
        var dealerInfo = new SerCampaignDealerRptHeader(dc, dealer?.DealerName ?? dc, dealer?.CompanyName ?? "", dealer?.CompanyAddress ?? "");

        var ros = await db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .Where(r => r.DealerCode == dc && r.Status == ROStatus.Finished)
            .ToListAsync();

        var camRos = ros
            .Where(r => r.Lines.Any(l => string.Equals(l.CamId?.Trim(), camKey, StringComparison.OrdinalIgnoreCase)
                                      || string.Equals(l.CamMarketingNo?.Trim(), camKey, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var partsById = await db.Parts.AsNoTracking().ToDictionaryAsync(p => p.Id);
        bool IsOil(RepairLine l)
        {
            if (l.PartId.HasValue && partsById.TryGetValue(l.PartId.Value, out var p))
            {
                var gName = (p.PartGroupName ?? p.GroupName ?? p.PartTypeName ?? "").ToUpperInvariant();
                if (gName.Contains("DẦU") || gName.Contains("OIL") || gName.Contains("NHỚT")) return true;
            }
            var n = (l.Name ?? "").ToUpperInvariant();
            return n.Contains("DẦU") || n.Contains("NHỚT") || n.Contains("OIL");
        }

        var forDealer = new List<RptCampaignForDealerSendRow>();
        var partRows = new List<RptCampaignPartRow>();
        var svcRows = new List<RptCampaignServiceRow>();

        decimal hyPart = 0m, hySvc = 0m, othPart = 0m, othOil = 0m, othSvc = 0m;
        int hyCnt = 0, othCnt = 0;

        foreach (var ro in camRos)
        {
            var matchedLines = ro.Lines
                .Where(l => string.Equals(l.CamId?.Trim(), camKey, StringComparison.OrdinalIgnoreCase)
                         || string.Equals(l.CamMarketingNo?.Trim(), camKey, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var pAmt = RoService.Revenue(ro, l => l.Type == LineType.Part && matchedLines.Contains(l));
            var sAmt = RoService.Revenue(ro, l => l.Type == LineType.Labor && matchedLines.Contains(l));
            var oAmt = RoService.Revenue(ro, l => l.Type == LineType.Part && IsOil(l) && matchedLines.Contains(l));
            var tm = (ro.TradeMarkCode ?? ro.Car.TradeMarkCode ?? "").Trim().ToUpperInvariant();

            if (tm.Contains("HYUNDAI"))
            {
                hyCnt++;
                hyPart += pAmt;
                hySvc += sAmt;
            }
            else
            {
                othCnt++;
                othPart += pAmt;
                othOil += oAmt;
                othSvc += sAmt;
            }

            forDealer.Add(new RptCampaignForDealerSendRow(
                ro.Id, ro.Code, ro.CusName ?? ro.Customer.Name, ro.CusMobile ?? ro.Customer.Phone ?? "",
                ro.PlateNo ?? ro.Car.Plate, ro.FrameNo ?? ro.Car.Vin ?? "",
                ro.TradeMarkCode ?? ro.Car.TradeMarkCode ?? "",
                ro.ModelName ?? ro.Car.Model, ro.ModelCode ?? ro.Car.ModelCode ?? "",
                ro.Odometer, ro.CustomerRequest ?? "", ro.FinishedAt,
                Math.Round(pAmt, 2), Math.Round(sAmt, 2), Math.Round(pAmt + sAmt, 2)));

            foreach (var l in matchedLines)
            {
                var amt = Math.Round(TurboBWave2Helper.LineAfterVat(l), 2);
                var vatAmt = Math.Round(TurboBWave2Helper.LineVatAmount(l), 2);
                if (l.Type == LineType.Part)
                    partRows.Add(new RptCampaignPartRow(ro.Id, ro.Code, l.PartId ?? 0, l.Factor, l.UnitPrice, l.Quantity, l.VAT, camKey, amt, vatAmt, l.ItemCode ?? "", l.Name));
                else
                    svcRows.Add(new RptCampaignServiceRow(ro.Id, ro.Code, l.SerId ?? "", l.Factor, l.UnitPrice, l.VAT, camKey, amt, vatAmt, l.ItemCode ?? "", l.Name));
            }
        }

        return new(true, 200, "0", null, new CampaignRptData(
            dealerInfo,
            new RptCarSumHyundaiRow(Math.Round(hyPart, 2), Math.Round(hySvc, 2), hyCnt),
            new RptCarSumOrtherRow(Math.Round(othPart, 2), Math.Round(othOil, 2), Math.Round(othSvc, 2), othCnt),
            forDealer, partRows, svcRows));
    }

    public async Task<SerApiResult<object>> SearchAsync(string? dealerCode, string? camID, bool isHq)
    {
        var res = await QueryAsync(dealerCode, camID);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var d = res.Data!;
        return new(true, 200, "0", null, new
        {
            Lst_Ser_CampaignDealerRpt = d.Dealer,
            Lst_Rpt_CarSum_Hyundai = d.Hyundai,
            Lst_Rpt_CarSum_Orther = d.Other,
            Lst_Rpt_Campaign_ForDealerSend = d.ForDealerSend,
            Lst_Rpt_Campaign_Part = d.Parts,
            Lst_Rpt_Campaign_Service = d.Services
        });
    }

    public async Task<SerApiResult<string>> ExportCsvAsync(string? dealerCode, string? camID, bool isHq)
    {
        var res = await QueryAsync(dealerCode, camID);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var csv = TurboBWave2Helper.BuildCsv(
        [
            ("Biển số xe", r => r.plateNo),
            ("Khách hàng", r => r.CusName),
            ("Số điện thoại", r => r.CusPhone),
            ("Số báo giá", r => r.RONo),
            ("Số VIN", r => r.FrameNo),
            ("Hiệu xe", r => r.TradeMarkCode),
            ("Model", r => r.ModelName),
            ("Ngày giao xe", r => r.ActualDeliveryDate?.ToString("yyyy-MM-dd") ?? ""),
            ("Số KM", r => r.KM),
            ("Nội dung sửa chữa", r => r.CusRequest),
            ("Doanh thu phụ tùng + dầu", r => r.PartAmount),
            ("Doanh thu công việc", r => r.ServiceAmount),
            ("Tổng doanh thu", r => r.SumAmount)
        ], res.Data!.ForDealerSend);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 12. SerCountCustomer (SerCountCustomerController.cs — Ser_Count_Customer)

public record SerCountCustomerRow(
    int CarID, int CountCus, string PlateNo, int CusId, string CusName, string FrameNo, string EngineNo,
    string ColorCode, string TradeMarkCode, string ModelID, string TradeMarkName, string TradeMarkNameModel,
    string Address, string Phone, string sex, string Email, string TaxCode, string IsContact, string Note,
    string ContName, string ContSex, string ContAddress, string ContTel, string ContMobile,
    string ContFax, string ContEmail, string CusTypeID);

public interface ITurboBWave2SerCountCustomerService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? tradeMarkCode);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? tradeMarkCode);
    Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate, string? tradeMarkCode);
}

public class TurboBWave2SerCountCustomerService(AppDbContext db) : ITurboBWave2SerCountCustomerService
{
    private async Task<SerApiResult<List<SerCountCustomerRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string? tradeMarkCode, string op, bool requireDates)
    {
        DateTime? fDt = null, tDt = null;
        if (requireDates && string.IsNullOrWhiteSpace(fromDate))
            return new(false, 400, $"ErrCarSv.Ser_Count_Customer_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (requireDates && string.IsNullOrWhiteSpace(toDate))
            return new(false, 400, $"ErrCarSv.Ser_Count_Customer_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);

        if (!string.IsNullOrWhiteSpace(fromDate))
        {
            if (!TurboBWave2Helper.TryParseDate(fromDate, out var f))
                return new(false, 400, $"ErrCarSv.Ser_Count_Customer_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
            fDt = f.Date;
        }
        if (!string.IsNullOrWhiteSpace(toDate))
        {
            if (!TurboBWave2Helper.TryParseDate(toDate, out var t))
                return new(false, 400, $"ErrCarSv.Ser_Count_Customer_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
            tDt = t.Date.AddDays(1).AddTicks(-1);
        }
        if (fDt.HasValue && tDt.HasValue && fDt.Value > tDt.Value)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);
        var q = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .Where(r => r.Status == ROStatus.Paid || r.Status == ROStatus.Finished);

        if (TurboBWave2Helper.IsSpecificDealer(dc)) q = q.Where(r => r.DealerCode == dc);
        if (fDt.HasValue) q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) >= fDt.Value);
        if (tDt.HasValue) q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) <= tDt.Value);

        if (TurboBWave2Helper.Flag2Bool(tradeMarkCode) || string.Equals(tradeMarkCode?.Trim(), "HYUNDAI", StringComparison.OrdinalIgnoreCase))
        {
            var pat = TurboBWave2Helper.LikePattern("HYUNDAI");
            q = q.Where(r => (r.TradeMarkCode != null && EF.Functions.Like(r.TradeMarkCode, pat, "\\"))
                          || (r.Car.TradeMarkCode != null && EF.Functions.Like(r.Car.TradeMarkCode, pat, "\\")));
        }

        var ros = await q.AsNoTracking().ToListAsync();
        var rows = ros
            .GroupBy(r => r.CarId)
            .Select(g =>
            {
                var first = g.First();
                var car = first.Car;
                var cus = first.Customer;
                var tmName = first.TradeMarkName ?? car.TradeMarkName ?? car.TradeMarkCode ?? "";
                var mName = first.ModelName ?? car.Model;
                var tmModel = string.IsNullOrEmpty(tmName) ? mName : $"{tmName} - {mName}";
                return new SerCountCustomerRow(
                    car.Id,
                    g.Count(),
                    first.PlateNo ?? car.Plate,
                    cus.Id,
                    first.CusName ?? cus.Name,
                    first.FrameNo ?? car.Vin ?? "",
                    first.EngineNo ?? car.EngineNo ?? "",
                    first.ColorCode ?? car.Color ?? "",
                    first.TradeMarkCode ?? car.TradeMarkCode ?? "",
                    first.ModelID ?? car.ModelID ?? "",
                    tmName,
                    tmModel,
                    first.CusAddress ?? cus.Address ?? "",
                    cus.Phone ?? cus.Mobile ?? cus.Tel ?? "",
                    cus.Sex ?? "",
                    cus.Email ?? "",
                    first.CusTaxCode ?? cus.TaxCode ?? "",
                    cus.IsContact ?? "0",
                    cus.Note ?? "",
                    cus.ContName ?? "",
                    cus.ContSex ?? "",
                    cus.ContAddress ?? "",
                    cus.ContTel ?? "",
                    cus.ContMobile ?? "",
                    cus.ContFax ?? "",
                    cus.ContEmail ?? "",
                    cus.CusTypeID ?? "");
            })
            .OrderByDescending(r => r.CountCus)
            .ThenBy(r => r.PlateNo)
            .ToList();

        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? tradeMarkCode)
    {
        var res = await QueryAsync(dealerCode, fromDate, toDate, tradeMarkCode, "SearchDL", requireDates: false);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return new(true, 200, "0", null, new { lst_Ser_Count_Customer = res.Data! });
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? tradeMarkCode)
    {
        var res = await QueryAsync(dealerCode, fromDate, toDate, tradeMarkCode, "ExportSearchDL", requireDates: false);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var csv = TurboBWave2Helper.BuildCsv(
        [
            ("Biển số xe", r => r.PlateNo),
            ("Khách hàng", r => r.CusName),
            ("Màu", r => r.ColorCode),
            ("Hiệu xe - Model", r => r.TradeMarkNameModel),
            ("Điện thoại", r => r.Phone),
            ("Địa chỉ", r => r.Address),
            ("Số lần vào", r => r.CountCus)
        ], res.Data!);
        return new(true, 200, "0", null, csv);
    }

    public async Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate, string? tradeMarkCode)
    {
        var res = await QueryAsync(dealerCode, fromDate, toDate, tradeMarkCode, "PrintDL", requireDates: true);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var rows = res.Data!;
        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);
        return new(true, 200, "0", null, new
        {
            reportTitle = "THỐNG KÊ DỊCH VỤ KHÁCH HÀNG",
            dealerCode = dc,
            fromDate,
            toDate,
            sumPlateNo = rows.Count,
            lst_Ser_Count_Customer = rows
        });
    }
}

#endregion

#region 13. SerCountCustomerOnlyHTC (SerCountCustomerOnlyHTCController.cs — Ser_Count_Customer_OnlyHTC)

public record SerCountCustomerOnlyHTCRow(
    string CusName,
    int CusID,
    string Address,
    string Phone,
    int CarID,
    string PlateNo,
    string FrameNo,
    string TradeMarkName,
    string TradeMarkNameModel,
    string RONO,
    DateTime? CheckInDate,
    string CusRequest,
    DateTime? FinishedDate);

public interface ITurboBWave2SerCountCustomerOnlyHTCService
{
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? fromDate, string? toDate, string? vin, string? plateNo, string? model);
    Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? fromDate, string? toDate, string? vin, string? plateNo, string? model);
    Task<SerApiResult<object>> PrintHQAsync(string? dealerCode, string? fromDate, string? toDate, string? vin, string? plateNo, string? model);
}

public class TurboBWave2SerCountCustomerOnlyHTCService(AppDbContext db) : ITurboBWave2SerCountCustomerOnlyHTCService
{
    private async Task<SerApiResult<List<SerCountCustomerOnlyHTCRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string? vin, string? plateNo, string? model, string op)
    {
        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);
        if (string.IsNullOrEmpty(dc))
            return new(false, 400, $"ErrCarSv.Ser_Count_Customer_OnlyHTC_{op}_InvalidDealerCode", "Mã đại lý không được trống.", null);

        DateTime? fDt = null, tDt = null;
        if (!string.IsNullOrWhiteSpace(fromDate))
        {
            if (!TurboBWave2Helper.TryParseDate(fromDate, out var f))
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không hợp lệ.", null);
            fDt = f.Date;
        }
        if (!string.IsNullOrWhiteSpace(toDate))
        {
            if (!TurboBWave2Helper.TryParseDate(toDate, out var t))
                return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Đến ngày không hợp lệ.", null);
            tDt = t.Date.AddDays(1).AddTicks(-1);
        }
        if (fDt.HasValue && tDt.HasValue && fDt.Value > tDt.Value)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        var q = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .Where(r => r.Status == ROStatus.Paid || r.Status == ROStatus.Finished);
        if (TurboBWave2Helper.IsSpecificDealer(dc)) q = q.Where(r => r.DealerCode == dc);

        if (fDt.HasValue) q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) >= fDt.Value);
        if (tDt.HasValue) q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) <= tDt.Value);
        if (!string.IsNullOrWhiteSpace(vin))
        {
            var pat = TurboBWave2Helper.LikePattern(vin);
            q = q.Where(r => (r.FrameNo != null && EF.Functions.Like(r.FrameNo, pat, "\\"))
                          || (r.Car.Vin != null && EF.Functions.Like(r.Car.Vin, pat, "\\")));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = TurboBWave2Helper.LikePattern(plateNo);
            q = q.Where(r => (r.PlateNo != null && EF.Functions.Like(r.PlateNo, pat, "\\"))
                          || EF.Functions.Like(r.Car.Plate, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(model))
        {
            var pat = TurboBWave2Helper.LikePattern(model);
            q = q.Where(r => (r.ModelName != null && EF.Functions.Like(r.ModelName, pat, "\\"))
                          || EF.Functions.Like(r.Car.Model, pat, "\\"));
        }

        var ros = await q.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).AsNoTracking().ToListAsync();
        var rows = ros.Select(r =>
        {
            var tmName = r.TradeMarkName ?? r.Car.TradeMarkName ?? r.Car.TradeMarkCode ?? "";
            var mName = r.ModelName ?? r.Car.Model;
            return new SerCountCustomerOnlyHTCRow(
                r.CusName ?? r.Customer.Name,
                r.CustomerId,
                r.CusAddress ?? r.Customer.Address ?? "",
                r.Customer.Phone ?? r.Customer.Mobile ?? "",
                r.CarId,
                r.PlateNo ?? r.Car.Plate,
                r.FrameNo ?? r.Car.Vin ?? "",
                tmName,
                string.IsNullOrEmpty(tmName) ? mName : $"{tmName} - {mName}",
                r.Code,
                r.IntakeAt ?? r.CreatedAt,
                r.CustomerRequest ?? "",
                r.FinishedDate ?? r.FinishedAt);
        }).ToList();

        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? fromDate, string? toDate, string? vin, string? plateNo, string? model)
    {
        var res = await QueryAsync(dealerCode, fromDate, toDate, vin, plateNo, model, "SearchHQ");
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return new(true, 200, "0", null, new { lst_Ser_Count_Customer_OnlyHTC = res.Data! });
    }

    public async Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? fromDate, string? toDate, string? vin, string? plateNo, string? model)
    {
        var res = await QueryAsync(dealerCode, fromDate, toDate, vin, plateNo, model, "ExportSearchHQ");
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var csv = TurboBWave2Helper.BuildCsv(
        [
            ("Mã KH", r => r.CusID),
            ("Họ tên Khách hàng", r => r.CusName),
            ("Địa chỉ", r => r.Address),
            ("Điện thoại", r => r.Phone),
            ("Biển số xe", r => r.PlateNo),
            ("Số R/O", r => r.RONO),
            ("Model", r => r.TradeMarkNameModel),
            ("Số VIN", r => r.FrameNo),
            ("Ngày sửa chữa xe", r => r.CheckInDate?.ToString("yyyy-MM-dd") ?? ""),
            ("Nội dung bảo dưỡng, sửa chữa", r => r.CusRequest)
        ], res.Data!);
        return new(true, 200, "0", null, csv);
    }

    public async Task<SerApiResult<object>> PrintHQAsync(string? dealerCode, string? fromDate, string? toDate, string? vin, string? plateNo, string? model)
    {
        var res = await QueryAsync(dealerCode, fromDate, toDate, vin, plateNo, model, "PrintHQ");
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "THỐNG KÊ DỊCH VỤ BẢO DƯỠNG / SỬA CHỮA (ONLY HTC)",
            dealerCode = TurboBWave2Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            lst_Ser_Count_Customer_OnlyHTC = res.Data!
        });
    }
}

#endregion

#region 14. SerCountCustomerToHTC (SerCountCustomerToHTCController.cs — Ser_Count_Customer_ToHTC)

public record SerCountCustomerToHTCRow(
    string CusName,
    string Address,
    string Phone,
    int CarId,
    string PlateNo,
    string FrameNo,
    string TradeMarkName,
    string TradeMarkNameModel,
    string RONO,
    DateTime? CheckInDate,
    string CusRequest,
    string GhiChu);

public interface ITurboBWave2SerCountCustomerToHTCService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? tradeMarkCode);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? tradeMarkCode);
    Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate, string? tradeMarkCode);
}

public class TurboBWave2SerCountCustomerToHTCService(AppDbContext db) : ITurboBWave2SerCountCustomerToHTCService
{
    private async Task<SerApiResult<List<SerCountCustomerToHTCRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string? tradeMarkCode, string op, bool requireDates)
    {
        if (requireDates && string.IsNullOrWhiteSpace(fromDate))
            return new(false, 400, $"ErrCarSv.Ser_Count_Customer_ToHTC_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (requireDates && string.IsNullOrWhiteSpace(toDate))
            return new(false, 400, $"ErrCarSv.Ser_Count_Customer_ToHTC_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);

        DateTime? fDt = null, tDt = null;
        if (!string.IsNullOrWhiteSpace(fromDate))
        {
            if (!TurboBWave2Helper.TryParseDate(fromDate, out var f))
                return new(false, 400, $"ErrCarSv.Ser_Count_Customer_ToHTC_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
            fDt = f.Date;
        }
        if (!string.IsNullOrWhiteSpace(toDate))
        {
            if (!TurboBWave2Helper.TryParseDate(toDate, out var t))
                return new(false, 400, $"ErrCarSv.Ser_Count_Customer_ToHTC_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
            tDt = t.Date.AddDays(1).AddTicks(-1);
        }
        if (fDt.HasValue && tDt.HasValue && fDt.Value > tDt.Value)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);
        var q = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .Where(r => r.Status == ROStatus.Paid || r.Status == ROStatus.Finished);

        if (TurboBWave2Helper.IsSpecificDealer(dc)) q = q.Where(r => r.DealerCode == dc);
        if (fDt.HasValue) q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) >= fDt.Value);
        if (tDt.HasValue) q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) <= tDt.Value);

        if (TurboBWave2Helper.Flag2Bool(tradeMarkCode) || string.Equals(tradeMarkCode?.Trim(), "HYUNDAI", StringComparison.OrdinalIgnoreCase))
        {
            var pat = TurboBWave2Helper.LikePattern("HYUNDAI");
            q = q.Where(r => (r.TradeMarkCode != null && EF.Functions.Like(r.TradeMarkCode, pat, "\\"))
                          || (r.Car.TradeMarkCode != null && EF.Functions.Like(r.Car.TradeMarkCode, pat, "\\")));
        }

        var ros = await q.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).AsNoTracking().ToListAsync();
        var rows = ros.Select(r =>
        {
            var tmName = r.TradeMarkName ?? r.Car.TradeMarkName ?? r.Car.TradeMarkCode ?? "";
            var mName = r.ModelName ?? r.Car.Model;
            return new SerCountCustomerToHTCRow(
                r.CusName ?? r.Customer.Name,
                r.CusAddress ?? r.Customer.Address ?? "",
                r.Customer.Phone ?? r.Customer.Mobile ?? "",
                r.CarId,
                r.PlateNo ?? r.Car.Plate,
                r.FrameNo ?? r.Car.Vin ?? "",
                tmName,
                string.IsNullOrEmpty(tmName) ? mName : $"{tmName} - {mName}",
                r.Code,
                r.IntakeAt ?? r.CreatedAt,
                r.CustomerRequest ?? "",
                r.Remark ?? r.IntakeNote ?? "");
        }).ToList();

        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? tradeMarkCode)
    {
        var res = await QueryAsync(dealerCode, fromDate, toDate, tradeMarkCode, "SearchDL", requireDates: false);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return new(true, 200, "0", null, new { lst_Ser_Count_Customer_ToHTC = res.Data! });
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? tradeMarkCode)
    {
        var res = await QueryAsync(dealerCode, fromDate, toDate, tradeMarkCode, "ExportSearchDL", requireDates: true);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        var csv = TurboBWave2Helper.BuildCsv(
        [
            ("Họ tên Khách hàng", r => r.CusName),
            ("Địa chỉ", r => r.Address),
            ("Điện thoại", r => r.Phone),
            ("Biển số xe", r => r.PlateNo),
            ("Số R/O", r => r.RONO),
            ("Model", r => r.TradeMarkNameModel),
            ("Số VIN", r => r.FrameNo),
            ("Ngày sửa chữa xe", r => r.CheckInDate?.ToString("yyyy-MM-dd") ?? ""),
            ("Nội dung bảo dưỡng, sửa chữa", r => r.CusRequest),
            ("Ghi chú", r => r.GhiChu)
        ], res.Data!);
        return new(true, 200, "0", null, csv);
    }

    public async Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate, string? tradeMarkCode)
    {
        var res = await QueryAsync(dealerCode, fromDate, toDate, tradeMarkCode, "PrintDL", requireDates: true);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "THỐNG KÊ DỊCH VỤ KHÁCH HÀNG (GỬI HTC)",
            dealerCode = TurboBWave2Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            lst_Ser_Count_Customer_ToHTC = res.Data!
        });
    }
}

#endregion

#region 15. SerCustomerCareRpt (SerCustomerCareRptController.cs — Ser_CustomerCareRpt)

public record SerCustomerCareRptRow(string CareType, int Total, int Pending, int IsContact, int IsNotContact);

public interface ITurboBWave2SerCustomerCareRptService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate);
}

public class TurboBWave2SerCustomerCareRptService(AppDbContext db) : ITurboBWave2SerCustomerCareRptService
{
    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        DateTime? fDt = null, tDt = null;
        if (!string.IsNullOrWhiteSpace(fromDate))
        {
            if (!TurboBWave2Helper.TryParseDate(fromDate, out var f))
                return new(false, 400, "ErrCarSv.Ser_CustomerCareRpt_SearchDL_InvalidFromDate", "Từ ngày không hợp lệ.", null);
            fDt = f.Date;
        }
        if (!string.IsNullOrWhiteSpace(toDate))
        {
            if (!TurboBWave2Helper.TryParseDate(toDate, out var t))
                return new(false, 400, "ErrCarSv.Ser_CustomerCareRpt_SearchDL_InvalidToDate", "Đến ngày không hợp lệ.", null);
            tDt = t.Date.AddDays(1).AddTicks(-1);
        }
        if (fDt.HasValue && tDt.HasValue && fDt.Value > tDt.Value)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        var dc = TurboBWave2Helper.NormalizeDealer(dealerCode);

        var q24 = db.SerCustomerCare24hs.AsNoTracking().AsQueryable();
        var q72 = db.SerCustomerCare72hs.AsNoTracking().AsQueryable();
        var qbth = db.SerCustomerCareBths.AsNoTracking().AsQueryable();
        var qmace = db.SerCustomerCareMaces.AsNoTracking().AsQueryable();

        var qcam = db.SerCamContacts.AsNoTracking().Include(c => c.Campaign).AsQueryable();

        if (TurboBWave2Helper.IsSpecificDealer(dc))
        {
            q24 = q24.Where(x => x.DealerCode == dc);
            q72 = q72.Where(x => x.DealerCode == dc);
            qbth = qbth.Where(x => x.DealerCode == dc);
            qmace = qmace.Where(x => x.DealerCode == dc);
            qcam = qcam.Where(x => x.Campaign != null && x.Campaign.DealerCode == dc);
        }

        if (fDt.HasValue)
        {
            q24 = q24.Where(x => (x.ContactDate ?? x.CreatedDate) >= fDt.Value);
            q72 = q72.Where(x => (x.ContactDate ?? x.CreatedDate) >= fDt.Value);
            qbth = qbth.Where(x => (x.ContactDate ?? x.CreatedDate) >= fDt.Value);
            qmace = qmace.Where(x => (x.ContactDate ?? x.CreatedDate) >= fDt.Value);
            qcam = qcam.Where(x => (x.ContactDate ?? x.Campaign!.StartDate) >= fDt.Value);
        }
        if (tDt.HasValue)
        {
            q24 = q24.Where(x => (x.ContactDate ?? x.CreatedDate) <= tDt.Value);
            q72 = q72.Where(x => (x.ContactDate ?? x.CreatedDate) <= tDt.Value);
            qbth = qbth.Where(x => (x.ContactDate ?? x.CreatedDate) <= tDt.Value);
            qmace = qmace.Where(x => (x.ContactDate ?? x.CreatedDate) <= tDt.Value);
            qcam = qcam.Where(x => (x.ContactDate ?? x.Campaign!.StartDate) <= tDt.Value);
        }

        static SerCustomerCareRptRow Summarize(string label, IEnumerable<string> statuses)
        {
            var list = statuses.ToList();
            return new SerCustomerCareRptRow(
                label,
                list.Count,
                list.Count(s => s == "PEND"),
                list.Count(s => s == "CINFB" || s == "CIFB"),
                list.Count(s => s == "REJ"));
        }

        var camStatuses = await qcam.Select(x => x.Status).ToListAsync();
        var camRow = new SerCustomerCareRptRow(
            "Thông báo khuyến mãi",
            camStatuses.Count,
            camStatuses.Count(s => s == "2" || s == "0"),
            camStatuses.Count(s => s == "1"),
            camStatuses.Count(s => s == "3"));

        var rows = new List<SerCustomerCareRptRow>
        {
            Summarize("24h", await q24.Select(x => x.Status).ToListAsync()),
            Summarize("72h", await q72.Select(x => x.Status).ToListAsync()),
            Summarize("Sinh nhật", await qbth.Select(x => x.Status).ToListAsync()),
            Summarize("Bảo dưỡng định kỳ", await qmace.Select(x => x.Status).ToListAsync()),
            camRow
        };

        return new(true, 200, "0", null, new { Lst_Ser_CustomerCareRpt = rows });
    }
}

#endregion
