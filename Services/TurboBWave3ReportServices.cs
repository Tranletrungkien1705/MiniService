using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public static class TurboBWave3ServiceCollectionExtensions
{
    /// <summary>Đăng ký DI cho 15 service Báo cáo / Thống kê kho &amp; doanh thu Turbo-B Wave 3.</summary>
    public static IServiceCollection AddTurboBWave3Reports(this IServiceCollection services)
    {
        services.AddScoped<ITurboBWave3SerInventoryReportInOutBalanceService, TurboBWave3SerInventoryReportInOutBalanceService>();
        services.AddScoped<ITurboBWave3SerInvReportBalanceRptService, TurboBWave3SerInvReportBalanceRptService>();
        services.AddScoped<ITurboBWave3SerInvReportCardStockRptService, TurboBWave3SerInvReportCardStockRptService>();
        services.AddScoped<ITurboBWave3SerInvReportInsuranceDebitRptService, TurboBWave3SerInvReportInsuranceDebitRptService>();
        services.AddScoped<ITurboBWave3SerInvReportPartService, TurboBWave3SerInvReportPartService>();
        services.AddScoped<ITurboBWave3SerInvReportPartMinQuantityService, TurboBWave3SerInvReportPartMinQuantityService>();
        services.AddScoped<ITurboBWave3SerInvReportPartTopProfitService, TurboBWave3SerInvReportPartTopProfitService>();
        services.AddScoped<ITurboBWave3SerInvReportPartTopRevenueService, TurboBWave3SerInvReportPartTopRevenueService>();
        services.AddScoped<ITurboBWave3SerInvReportPartTopRotateService, TurboBWave3SerInvReportPartTopRotateService>();
        services.AddScoped<ITurboBWave3SerInvReportPartTopVariationPriceService, TurboBWave3SerInvReportPartTopVariationPriceService>();
        services.AddScoped<ITurboBWave3SerInvReportRevenueRptService, TurboBWave3SerInvReportRevenueRptService>();
        services.AddScoped<ITurboBWave3SerInvReportTotalStockInDetailRptService, TurboBWave3SerInvReportTotalStockInDetailRptService>();
        services.AddScoped<ITurboBWave3SerInvReportTotalStockInRptService, TurboBWave3SerInvReportTotalStockInRptService>();
        services.AddScoped<ITurboBWave3SerInvReportTotalStockOutDetailRptService, TurboBWave3SerInvReportTotalStockOutDetailRptService>();
        services.AddScoped<ITurboBWave3SerInvReportTotalStockOutRptService, TurboBWave3SerInvReportTotalStockOutRptService>();
        return services;
    }
}

internal static class TurboBWave3Helper
{
    internal static string NormalizeDealer(string? dealerCode)
        => string.IsNullOrWhiteSpace(dealerCode) ? "" : dealerCode.Trim().ToUpperInvariant();

    internal static bool IsSpecificDealer(string? normalizedDealer)
        => !string.IsNullOrEmpty(normalizedDealer) && !string.Equals(normalizedDealer, "ALL", StringComparison.OrdinalIgnoreCase);

    internal static string EscapeLike(string raw)
        => raw.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    internal static string LikePattern(string raw) => $"%{EscapeLike(raw)}%";

    internal static bool TryParseDate(string? raw, out DateTime dt)
    {
        dt = default;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        var s = raw.Trim();
        string[] fmts = ["yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM", "dd/MM/yyyy"];
        return DateTime.TryParseExact(s, fmts, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)
               || DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt);
    }

    internal static bool TryParsePositiveInt(string? raw, out int? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(raw)) return true;
        var s = raw.Trim();
        if (s.StartsWith("Top ", StringComparison.OrdinalIgnoreCase)) s = s[4..].Trim();
        if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n > 0)
        {
            value = n;
            return true;
        }
        return false;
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

    internal static decimal LineBeforeVat(RepairLine l)
        => l.Type == LineType.Labor ? l.UnitPrice * l.Factor : l.Quantity * l.UnitPrice * l.Factor;

    internal static decimal LineVatAmount(RepairLine l)
        => LineBeforeVat(l) * (l.VAT / 100m);

    internal static string StockOutTypeText(string? stockOutType) => (stockOutType ?? "").Trim() switch
    {
        "1" => "Xuất dịch vụ",
        "2" => "Xuất bán ngoài",
        _ => stockOutType ?? ""
    };
}

#region 1. SerInventoryReportInOutBalance (SerInventoryReportInOutBalanceController.cs — Ser_InventoryReport_InOutBalance)

public record SerInventoryReportInOutBalanceRow(
    int PartID,
    string PartCode,
    string VieName,
    string Unit,
    decimal SLD,
    decimal TGD,
    decimal SLN,
    decimal TGN,
    decimal SLX,
    decimal TGX,
    decimal SLC,
    decimal TGC,
    string LocationID,
    string Location,
    string DealerCode);

public interface ITurboBWave3SerInventoryReportInOutBalanceService
{
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> PrintHQAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate);
}

public class TurboBWave3SerInventoryReportInOutBalanceService(AppDbContext db) : ITurboBWave3SerInventoryReportInOutBalanceService
{
    private async Task<SerApiResult<List<SerInventoryReportInOutBalanceRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string op, bool requireDealer)
    {
        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);
        if (requireDealer && string.IsNullOrEmpty(dc))
            return new(false, 400, $"ErrCarSv.Ser_InventoryReport_InOutBalance_{op}_InvalidDealerCode", "Mã đại lý không được trống.", null);
        if (string.IsNullOrWhiteSpace(fromDate) || !TurboBWave3Helper.TryParseDate(fromDate, out var fDt))
            return new(false, 400, $"ErrCarSv.Ser_InventoryReport_InOutBalance_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(toDate) || !TurboBWave3Helper.TryParseDate(toDate, out var tDt))
            return new(false, 400, $"ErrCarSv.Ser_InventoryReport_InOutBalance_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
        if (fDt.Date > tDt.Date)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        var fromStart = fDt.Date;
        var toEnd = tDt.Date.AddDays(1).AddTicks(-1);

        var partQ = db.Parts.AsNoTracking().AsQueryable();
        var inQ = db.SerInvStockInDetails.AsNoTracking().Include(d => d.StockIn)
            .Where(d => d.StockIn.Status == SerInvStockInStatusCode.Finished && d.StockIn.StockInDate <= toEnd);
        var outQ = db.SerInvStockOutDetails.AsNoTracking().Include(d => d.StockOut)
            .Where(d => d.StockOut.Status == SerInvStockOutStatusCode.Finished && d.StockOut.StockOutTime <= toEnd);
        var supQ = db.SerSupplierPaymentDtls.AsNoTracking().Include(d => d.Payment)
            .Where(d => d.Payment != null
                        && d.Payment.SupplierPaymentStatus == "A"
                        && (d.Payment.ApprDTime ?? d.Payment.PaymentDTime ?? d.Payment.CreateDTime) <= toEnd);

        if (TurboBWave3Helper.IsSpecificDealer(dc))
        {
            partQ = partQ.Where(p => p.DealerCode == dc);
            inQ = inQ.Where(d => d.StockIn.DealerCode == dc);
            outQ = outQ.Where(d => d.StockOut.DealerCode == dc);
            supQ = supQ.Where(d => d.Payment!.DealerCode == dc);
        }

        var parts = await partQ.AsNoTracking().ToListAsync();
        var ins = await inQ.AsNoTracking().ToListAsync();
        var outs = await outQ.AsNoTracking().ToListAsync();
        var sups = await supQ.AsNoTracking().ToListAsync();

        var inByPart = ins.GroupBy(d => d.PartID).ToDictionary(g => g.Key, g => g.ToList());
        var outByPart = outs.GroupBy(d => d.PartId).ToDictionary(g => g.Key, g => g.ToList());
        var supByPart = sups.GroupBy(d => d.PartID).ToDictionary(g => g.Key, g => g.ToList());

        var rows = new List<SerInventoryReportInOutBalanceRow>();
        foreach (var p in parts.OrderBy(x => x.DealerCode).ThenBy(x => x.Code))
        {
            inByPart.TryGetValue(p.Id, out var pIns);
            outByPart.TryGetValue(p.Id, out var pOuts);
            supByPart.TryGetValue(p.Id, out var pSups);
            pIns ??= [];
            pOuts ??= [];
            pSups ??= [];

            var inBefore = pIns.Where(x => x.StockIn.StockInDate < fromStart).ToList();
            var outBefore = pOuts.Where(x => x.StockOut.StockOutTime < fromStart).ToList();
            var supBefore = pSups.Where(x => (x.Payment!.ApprDTime ?? x.Payment.PaymentDTime ?? x.Payment.CreateDTime) < fromStart).ToList();
            var inPeriod = pIns.Where(x => x.StockIn.StockInDate >= fromStart && x.StockIn.StockInDate <= toEnd).ToList();
            var outPeriod = pOuts.Where(x => x.StockOut.StockOutTime >= fromStart && x.StockOut.StockOutTime <= toEnd).ToList();
            var supPeriod = pSups.Where(x =>
            {
                var dt = x.Payment!.ApprDTime ?? x.Payment.PaymentDTime ?? x.Payment.CreateDTime;
                return dt >= fromStart && dt <= toEnd;
            }).ToList();

            var sld = inBefore.Sum(x => x.Quantity) - outBefore.Sum(x => x.Quantity) - supBefore.Sum(x => x.QtyPay);
            var tgd = inBefore.Sum(x => x.Quantity * x.Price * (1m + x.VAT * 0.01m))
                      - outBefore.Sum(x => x.Quantity * x.Price * (1m + x.VAT * 0.01m))
                      - supBefore.Sum(x => x.QtyPay * x.Price * (1m + x.VAT * 0.01m));
            var sln = inPeriod.Sum(x => x.Quantity);
            var tgn = inPeriod.Sum(x => x.Quantity * x.Price * (1m + x.VAT * 0.01m));
            var slx = outPeriod.Sum(x => x.Quantity) + supPeriod.Sum(x => x.QtyPay);
            var tgx = outPeriod.Sum(x => x.Quantity * x.Price * (1m + x.VAT * 0.01m))
                      + supPeriod.Sum(x => x.QtyPay * x.Price * (1m + x.VAT * 0.01m));

            if (pIns.Count == 0 && pOuts.Count == 0 && pSups.Count == 0)
            {
                var stock = p.InStockQuantity > 0 ? p.InStockQuantity : p.OnHand;
                if (stock == 0) continue;
                sld = stock;
                tgd = stock * (p.Cost > 0 ? p.Cost : p.Price) * (1m + p.VAT * 0.01m);
            }

            var slc = sld + sln - slx;
            var tgc = tgd + tgn - tgx;
            if (sld == 0 && sln == 0 && slx == 0 && slc == 0) continue;

            rows.Add(new SerInventoryReportInOutBalanceRow(
                p.Id, p.Code, p.Name, p.Unit,
                Math.Round(sld, 2), Math.Round(tgd, 2),
                Math.Round(sln, 2), Math.Round(tgn, 2),
                Math.Round(slx, 2), Math.Round(tgx, 2),
                Math.Round(slc, 2), Math.Round(tgc, 2),
                p.LocationId ?? p.BalanceLocationId ?? "",
                p.Location ?? p.LocationCode ?? p.BalanceLocationCode ?? "",
                p.DealerCode ?? ""));
        }
        return new(true, 200, "0", null, rows);
    }

    private static string BuildCsvReport(List<SerInventoryReportInOutBalanceRow> rows)
        => TurboBWave3Helper.BuildCsv(
        [
            ("Mã phụ tùng", r => r.PartCode),
            ("Tên hàng", r => r.VieName),
            ("Đơn vị tính", r => r.Unit),
            ("SLĐ", r => r.SLD),
            ("TGĐ", r => r.TGD),
            ("SLN", r => r.SLN),
            ("TGN", r => r.TGN),
            ("SLX", r => r.SLX),
            ("TGX", r => r.TGX),
            ("SLC", r => r.SLC),
            ("TGC", r => r.TGC),
            ("Kho - Vị trí", r => r.Location)
        ], rows);

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "SearchHQ", requireDealer: false);
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_InventoryReport_InOutBalance = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "SearchDL", requireDealer: false);
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_InventoryReport_InOutBalance = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "ExportSearchHQ", requireDealer: true);
        return r.Ok ? new(true, 200, "0", null, BuildCsvReport(r.Data!)) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "ExportSearchDL", requireDealer: false);
        return r.Ok ? new(true, 200, "0", null, BuildCsvReport(r.Data!)) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<object>> PrintHQAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "PrintHQ", requireDealer: true);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO TỔNG HỢP NHẬP - XUẤT - TỒN",
            dealerCode = TurboBWave3Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            tgdSum = r.Data!.Sum(x => x.TGD),
            tgnSum = r.Data!.Sum(x => x.TGN),
            tgxSum = r.Data!.Sum(x => x.TGX),
            tgcSum = r.Data!.Sum(x => x.TGC),
            lst_Ser_InventoryReport_InOutBalance = r.Data!
        });
    }

    public async Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "PrintDL", requireDealer: false);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO TỔNG HỢP NHẬP - XUẤT - TỒN",
            dealerCode = TurboBWave3Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            tgdSum = r.Data!.Sum(x => x.TGD),
            tgnSum = r.Data!.Sum(x => x.TGN),
            tgxSum = r.Data!.Sum(x => x.TGX),
            tgcSum = r.Data!.Sum(x => x.TGC),
            lst_Ser_InventoryReport_InOutBalance = r.Data!
        });
    }
}

#endregion

#region 2. SerInvReportBalanceRpt (SerInvReportBalanceRptController.cs — Ser_InvReportBalanceRpt)

public record SerInvReportBalanceRptRow(
    int PartID,
    string PartCode,
    string VieName,
    string Unit,
    decimal SLC,
    decimal TGC,
    string Location,
    string Model,
    string TypeName,
    string StockInDate,
    int AgeOfExist,
    string DealerCode);

public interface ITurboBWave3SerInvReportBalanceRptService
{
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? toDate, string? typeReport, string? partCode);
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? toDate, string? typeReport, string? partCode);
    Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? toDate, string? typeReport, string? partCode);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? toDate, string? typeReport, string? partCode);
    Task<SerApiResult<object>> PrintHQAsync(string? dealerCode, string? toDate, string? typeReport, string? partCode);
    Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? toDate, string? typeReport, string? partCode);
}

public class TurboBWave3SerInvReportBalanceRptService(AppDbContext db) : ITurboBWave3SerInvReportBalanceRptService
{
    private async Task<SerApiResult<List<SerInvReportBalanceRptRow>>> QueryAsync(
        string? dealerCode, string? toDate, string? typeReport, string? partCode, string op, bool requireDealer, bool validateToDateWhenPresent)
    {
        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);
        if (requireDealer && string.IsNullOrEmpty(dc))
            return new(false, 400, "ErrCarSv.Ser_InvReportBalanceRpt_SearchHQ_InvalidDealerCode", "Mã đại lý không được trống.", null);

        var tr = string.IsNullOrWhiteSpace(typeReport) ? "1" : typeReport.Trim();
        if (tr != "1" && tr != "2")
            return new(false, 400, "ErrCarSv.Ser_InvReportBalanceRpt_InvalidTypeReport", "Loại báo cáo phải là 1 (Chi tiết vị trí) hoặc 2 (Tổng hợp theo phụ tùng).", null);

        DateTime toDt;
        if (string.IsNullOrWhiteSpace(toDate))
        {
            if (validateToDateWhenPresent)
                return new(false, 400, $"ErrCarSv.Ser_InvReportBalanceRpt_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
            toDt = DateTime.Today;
        }
        else if (!TurboBWave3Helper.TryParseDate(toDate, out toDt))
        {
            var err = op is "SearchHQ" or "SearchDL" or "ExportSearchHQ" or "ExportSearchDL" or "PrintDL"
                ? $"ErrCarSv.Ser_InvReportBalanceRpt_{op}_InvalidToDate"
                : "ErrCarSv.Ser_InvReportBalanceRpt_SearchHQ_InvalidToDate";
            return new(false, 400, err, "Đến ngày không hợp lệ.", null);
        }

        var toEnd = toDt.Date.AddDays(1).AddTicks(-1);
        var partQ = db.Parts.AsNoTracking().Where(p => p.IsActive == "1");
        if (TurboBWave3Helper.IsSpecificDealer(dc))
            partQ = partQ.Where(p => p.DealerCode == dc);
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pat = TurboBWave3Helper.LikePattern(partCode);
            partQ = partQ.Where(p => EF.Functions.Like(p.Code, pat, "\\"));
        }

        var parts = await partQ.AsNoTracking().ToListAsync();
        var inQ = db.SerInvStockInDetails.AsNoTracking().Include(d => d.StockIn)
            .Where(d => d.StockIn.Status == SerInvStockInStatusCode.Finished && d.StockIn.StockInDate <= toEnd);
        var outQ = db.SerInvStockOutDetails.AsNoTracking().Include(d => d.StockOut)
            .Where(d => d.StockOut.Status == SerInvStockOutStatusCode.Finished && d.StockOut.StockOutTime <= toEnd);

        if (TurboBWave3Helper.IsSpecificDealer(dc))
        {
            inQ = inQ.Where(d => d.StockIn.DealerCode == dc);
            outQ = outQ.Where(d => d.StockOut.DealerCode == dc);
        }

        var ins = await inQ.AsNoTracking().ToListAsync();
        var outs = await outQ.AsNoTracking().ToListAsync();
        var inByPart = ins.GroupBy(d => d.PartID).ToDictionary(g => g.Key, g => g.ToList());
        var outByPart = outs.GroupBy(d => d.PartId).ToDictionary(g => g.Key, g => g.ToList());

        var rows = new List<SerInvReportBalanceRptRow>();
        foreach (var p in parts)
        {
            inByPart.TryGetValue(p.Id, out var pIns);
            outByPart.TryGetValue(p.Id, out var pOuts);
            pIns ??= [];
            pOuts ??= [];

            decimal slc = (pIns.Count > 0 || pOuts.Count > 0)
                ? pIns.Sum(x => x.Quantity) - pOuts.Sum(x => x.Quantity)
                : (p.InStockQuantity > 0 ? p.InStockQuantity : p.OnHand);

            if (slc <= 0 && pIns.Count == 0 && pOuts.Count == 0) continue;

            var lastInDate = pIns.Count > 0 ? pIns.Max(x => x.StockIn.StockInDate) : p.CreatedDate;
            var unitCost = p.Cost > 0 ? p.Cost : p.Price;
            var tgc = Math.Round(slc * unitCost, 2);
            var age = Math.Max(0, (toDt.Date - lastInDate.Date).Days);

            rows.Add(new SerInvReportBalanceRptRow(
                p.Id, p.Code, p.Name, p.Unit,
                Math.Round(slc, 2), tgc,
                p.Location ?? p.LocationCode ?? p.BalanceLocationCode ?? "KHO-CHINH",
                p.Model ?? "",
                p.TypeName ?? p.PartTypeName ?? "",
                lastInDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                age,
                p.DealerCode ?? ""));
        }

        if (tr == "2")
        {
            rows = rows.GroupBy(r => r.PartCode)
                .Select(g => new SerInvReportBalanceRptRow(
                    g.First().PartID,
                    g.Key,
                    g.First().VieName,
                    g.First().Unit,
                    Math.Round(g.Sum(x => x.SLC), 2),
                    Math.Round(g.Sum(x => x.TGC), 2),
                    "TỔNG HỢP",
                    g.First().Model,
                    g.First().TypeName,
                    g.Max(x => x.StockInDate) ?? "",
                    g.Max(x => x.AgeOfExist),
                    string.Join(",", g.Select(x => x.DealerCode).Where(d => !string.IsNullOrEmpty(d)).Distinct())))
                .ToList();
        }

        return new(true, 200, "0", null, rows.OrderBy(r => r.PartCode).ToList());
    }

    private static string BuildCsvReport(List<SerInvReportBalanceRptRow> rows)
        => TurboBWave3Helper.BuildCsv(
        [
            ("Mã phụ tùng", r => r.PartCode),
            ("Tên hàng", r => r.VieName),
            ("Đơn vị tính", r => r.Unit),
            ("SLC", r => r.SLC),
            ("Giá trị", r => r.TGC),
            ("Kho - Vị trí", r => r.Location),
            ("Model", r => r.Model),
            ("Loại hàng", r => r.TypeName),
            ("Ngày nhập kho gần nhất", r => r.StockInDate),
            ("Tuổi tồn kho", r => r.AgeOfExist)
        ], rows);

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? toDate, string? typeReport, string? partCode)
    {
        var r = await QueryAsync(dealerCode, toDate, typeReport, partCode, "SearchHQ", requireDealer: true, validateToDateWhenPresent: false);
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_InvReportBalanceRpt = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? toDate, string? typeReport, string? partCode)
    {
        var r = await QueryAsync(dealerCode, toDate, typeReport, partCode, "SearchDL", requireDealer: false, validateToDateWhenPresent: false);
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_InvReportBalanceRpt = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? toDate, string? typeReport, string? partCode)
    {
        var r = await QueryAsync(dealerCode, toDate, typeReport, partCode, "ExportSearchHQ", requireDealer: false, validateToDateWhenPresent: false);
        return r.Ok ? new(true, 200, "0", null, BuildCsvReport(r.Data!)) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? toDate, string? typeReport, string? partCode)
    {
        var r = await QueryAsync(dealerCode, toDate, typeReport, partCode, "ExportSearchDL", requireDealer: false, validateToDateWhenPresent: false);
        return r.Ok ? new(true, 200, "0", null, BuildCsvReport(r.Data!)) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<object>> PrintHQAsync(string? dealerCode, string? toDate, string? typeReport, string? partCode)
    {
        var r = await QueryAsync(dealerCode, toDate, typeReport, partCode, "SearchHQ", requireDealer: true, validateToDateWhenPresent: true);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO HÀNG TỒN KHO",
            dealerCode = TurboBWave3Helper.NormalizeDealer(dealerCode),
            toDate,
            tgcSum = r.Data!.Sum(x => x.TGC),
            lst_Ser_InvReportBalanceRpt = r.Data!
        });
    }

    public async Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? toDate, string? typeReport, string? partCode)
    {
        var r = await QueryAsync(dealerCode, toDate, typeReport, partCode, "PrintDL", requireDealer: false, validateToDateWhenPresent: true);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO HÀNG TỒN KHO",
            dealerCode = TurboBWave3Helper.NormalizeDealer(dealerCode),
            toDate,
            tgcSum = r.Data!.Sum(x => x.TGC),
            lst_Ser_InvReportBalanceRpt = r.Data!
        });
    }
}

#endregion

#region 3. SerInvReportCardStockRpt (SerInvReportCardStockRptController.cs — Ser_InvReportCardStockRpt)

public record SerInvReportCardStockRptRow(
    int PartID,
    int RefID,
    string RefNo,
    string RefDate,
    string Remark,
    string LocationID,
    decimal SLN,
    decimal SLX,
    decimal SLD,
    decimal TGN,
    decimal TGX,
    decimal TGD,
    decimal Price,
    string LocationName,
    string RoNo,
    string PlateNo);

public interface ITurboBWave3SerInvReportCardStockRptService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? partCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? partCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? partCode, string? fromDate, string? toDate);
}

public class TurboBWave3SerInvReportCardStockRptService(AppDbContext db) : ITurboBWave3SerInvReportCardStockRptService
{
    private async Task<SerApiResult<(Part Part, List<SerInvReportCardStockRptRow> Rows)>> QueryAsync(
        string? dealerCode, string? partCode, string? fromDate, string? toDate, string op)
    {
        if (string.IsNullOrWhiteSpace(partCode))
            return new(false, 400, $"ErrCarSv.Ser_InvReportCardStockRpt_{op}_InvalidPartCode", "Mã phụ tùng không được trống.", default);
        if (string.IsNullOrWhiteSpace(fromDate) || !TurboBWave3Helper.TryParseDate(fromDate, out var fDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportCardStockRpt_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", default);
        if (string.IsNullOrWhiteSpace(toDate) || !TurboBWave3Helper.TryParseDate(toDate, out var tDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportCardStockRpt_{op}_InvalidToDate", "Đến ngày không hợp lệ.", default);
        if (fDt.Date > tDt.Date)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", default);

        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);
        var escapedPart = TurboBWave3Helper.EscapeLike(partCode);
        var partQ = db.Parts.AsNoTracking().Where(p => EF.Functions.Like(p.Code, escapedPart, "\\"));
        if (TurboBWave3Helper.IsSpecificDealer(dc))
            partQ = partQ.Where(p => p.DealerCode == dc);

        var part = await partQ.FirstOrDefaultAsync();
        if (part == null)
            return new(false, 404, "ErrCarSv.Ser_ReportHistoryCost_PrintDL_SearchDL_NotExistPartCode", "Không tìm thấy phụ tùng trong đại lý.", default);

        var fromStart = fDt.Date;
        var toEnd = tDt.Date.AddDays(1).AddTicks(-1);

        var ins = await db.SerInvStockInDetails.AsNoTracking().Include(d => d.StockIn)
            .Where(d => d.PartID == part.Id && d.StockIn.Status == SerInvStockInStatusCode.Finished && d.StockIn.StockInDate <= toEnd
                && (!TurboBWave3Helper.IsSpecificDealer(dc) || d.StockIn.DealerCode == dc))
            .ToListAsync();

        var outs = await db.SerInvStockOutDetails.AsNoTracking().Include(d => d.StockOut)
            .Where(d => d.PartId == part.Id && d.StockOut.Status == SerInvStockOutStatusCode.Finished && d.StockOut.StockOutTime <= toEnd
                && (!TurboBWave3Helper.IsSpecificDealer(dc) || d.StockOut.DealerCode == dc))
            .ToListAsync();

        var openQty = ins.Where(x => x.StockIn.StockInDate < fromStart).Sum(x => x.Quantity)
                    - outs.Where(x => x.StockOut.StockOutTime < fromStart).Sum(x => x.Quantity);
        var openVal = ins.Where(x => x.StockIn.StockInDate < fromStart).Sum(x => x.BeforeTax > 0 ? x.BeforeTax : x.Quantity * x.Price)
                    - outs.Where(x => x.StockOut.StockOutTime < fromStart).Sum(x => x.Quantity * x.Price);

        var movements = new List<(DateTime Dt, bool IsIn, int RefId, string RefNo, string Remark, string LocId, string LocName, decimal Qty, decimal Val, decimal Price, string RoNo, string PlateNo)>();
        foreach (var d in ins.Where(x => x.StockIn.StockInDate >= fromStart))
        {
            var val = d.BeforeTax > 0 ? d.BeforeTax : d.Quantity * d.Price;
            movements.Add((d.StockIn.StockInDate, true, d.StockInID, d.StockIn.StockInNo,
                string.IsNullOrWhiteSpace(d.Description) ? (d.StockIn.Description ?? "Nhập kho") : d.Description,
                d.ActualLocationID ?? d.PlanLocationID ?? "", d.PlanLocationName ?? part.Location ?? "",
                d.Quantity, val, d.Price, "", ""));
        }
        foreach (var d in outs.Where(x => x.StockOut.StockOutTime >= fromStart))
        {
            var val = d.Quantity * d.Price;
            movements.Add((d.StockOut.StockOutTime, false, d.StockOutId, d.StockOut.StockOutNo,
                d.StockOut.Description ?? "Xuất kho",
                d.ActualLocationID ?? d.PlanLocationID ?? "", part.Location ?? "",
                d.Quantity, val, d.Price, d.StockOut.RONo ?? "", d.StockOut.PlateNo ?? ""));
        }

        var rows = new List<SerInvReportCardStockRptRow>();
        var runQty = openQty;
        var runVal = openVal;
        foreach (var m in movements.OrderBy(x => x.Dt).ThenBy(x => x.RefId))
        {
            if (m.IsIn) { runQty += m.Qty; runVal += m.Val; }
            else { runQty -= m.Qty; runVal -= m.Val; }
            rows.Add(new SerInvReportCardStockRptRow(
                part.Id, m.RefId, m.RefNo,
                m.Dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                m.Remark, m.LocId,
                m.IsIn ? Math.Round(m.Qty, 2) : 0,
                m.IsIn ? 0 : Math.Round(m.Qty, 2),
                Math.Round(runQty, 2),
                m.IsIn ? Math.Round(m.Val, 2) : 0,
                m.IsIn ? 0 : Math.Round(m.Val, 2),
                Math.Round(runVal, 2),
                Math.Round(m.Price, 2),
                m.LocName, m.RoNo, m.PlateNo));
        }

        return new(true, 200, "0", null, (part, rows));
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? partCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, partCode, fromDate, toDate, "SearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var (part, rows) = r.Data;
        return new(true, 200, "0", null, new
        {
            lst_Ser_InvReportCardStockRpt = rows,
            lst_Ser_Mst_Part = new[] { new { PartID = part.Id, PartCode = part.Code, VieName = part.Name, part.Unit, part.DealerCode } }
        });
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? partCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, partCode, fromDate, toDate, "ExportSearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave3Helper.BuildCsv(
        [
            ("Số chứng từ", x => x.RefNo),
            ("Ngày", x => x.RefDate),
            ("Diễn giải", x => x.Remark),
            ("SLĐ", x => x.SLD),
            ("TGD", x => x.TGD),
            ("SLN", x => x.SLN),
            ("TGN", x => x.TGN),
            ("SLX", x => x.SLX),
            ("TGX", x => x.TGX),
            ("Vị trí", x => x.LocationName),
            ("Giá", x => x.Price),
            ("Báo giá", x => x.RoNo),
            ("Biển số", x => x.PlateNo)
        ], r.Data.Rows);
        return new(true, 200, "0", null, csv);
    }

    public async Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? partCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, partCode, fromDate, toDate, "PrintDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var (part, rows) = r.Data;
        return new(true, 200, "0", null, new
        {
            reportTitle = "THẺ KHO PHỤ TÙNG",
            partCode = part.Code,
            vieName = part.Name,
            unit = part.Unit,
            slnSum = rows.Sum(x => x.SLN),
            slxSum = rows.Sum(x => x.SLX),
            lst_Ser_InvReportCardStockRpt = rows
        });
    }
}

#endregion

#region 4. SerInvReportInsuranceDebitRpt (SerInvReportInsuranceDebitRptController.cs — Ser_InvReportInsuranceDebitRpt)

public record SerInvReportInsuranceDebitRptRow(
    string DealerCode,
    string InsNo,
    string InsVieName,
    string Address,
    string TelePhone,
    decimal TGD,
    decimal PST,
    decimal PSG,
    decimal TGC);

public interface ITurboBWave3SerInvReportInsuranceDebitRptService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportExcelDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> PrintAsync(string? dealerCode, string? fromDate, string? toDate);
}

public class TurboBWave3SerInvReportInsuranceDebitRptService(AppDbContext db) : ITurboBWave3SerInvReportInsuranceDebitRptService
{
    private async Task<SerApiResult<List<SerInvReportInsuranceDebitRptRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string op)
    {
        if (string.IsNullOrWhiteSpace(fromDate) || !TurboBWave3Helper.TryParseDate(fromDate, out var fDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportInsuranceDebitRpt_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(toDate) || !TurboBWave3Helper.TryParseDate(toDate, out var tDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportInsuranceDebitRpt_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
        if (fDt.Date > tDt.Date)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        var fromStart = fDt.Date;
        var toEnd = tDt.Date.AddDays(1).AddTicks(-1);
        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);

        var debitQ = db.SerCusDebits.AsNoTracking().Where(d => d.DebitType == "2" && !string.IsNullOrEmpty(d.InsNo));
        var payQ = db.SerPayments.AsNoTracking().Where(p => p.PaymentType == "2" && !string.IsNullOrEmpty(p.InsNo));
        var insQ = db.SerInsurances.AsNoTracking().AsQueryable();

        if (TurboBWave3Helper.IsSpecificDealer(dc))
        {
            debitQ = debitQ.Where(d => d.DealerCode == dc);
            payQ = payQ.Where(p => p.DealerCode == dc);
            insQ = insQ.Where(i => i.DealerCode == dc);
        }

        var debits = await debitQ.Where(d => d.DebitDate <= toEnd).AsNoTracking().ToListAsync();
        var pays = await payQ.Where(p => p.PayDate <= toEnd).AsNoTracking().ToListAsync();
        var insList = await insQ.AsNoTracking().ToListAsync();

        var insMap = insList.GroupBy(i => i.InsNo.ToUpperInvariant()).ToDictionary(g => g.Key, g => g.First());
        var keys = debits.Select(d => d.InsNo!.Trim().ToUpperInvariant())
            .Union(pays.Select(p => p.InsNo!.Trim().ToUpperInvariant()))
            .Distinct()
            .ToList();

        var rows = new List<SerInvReportInsuranceDebitRptRow>();
        foreach (var k in keys)
        {
            insMap.TryGetValue(k, out var ins);
            var dList = debits.Where(d => string.Equals(d.InsNo?.Trim(), k, StringComparison.OrdinalIgnoreCase)).ToList();
            var pList = pays.Where(p => string.Equals(p.InsNo?.Trim(), k, StringComparison.OrdinalIgnoreCase)).ToList();

            var tgd = dList.Where(d => d.DebitDate < fromStart).Sum(d => d.DebitAmount)
                    - pList.Where(p => p.PayDate < fromStart).Sum(p => p.PaymentAmount);
            var pst = dList.Where(d => d.DebitDate >= fromStart && d.DebitDate <= toEnd).Sum(d => d.DebitAmount);
            var psg = pList.Where(p => p.PayDate >= fromStart && p.PayDate <= toEnd).Sum(p => p.PaymentAmount);
            var tgc = tgd + pst - psg;
            if (tgd == 0 && pst == 0 && psg == 0 && tgc == 0) continue;

            var rowDc = dList.Select(x => x.DealerCode).FirstOrDefault(s => !string.IsNullOrEmpty(s))
                     ?? pList.Select(x => x.DealerCode).FirstOrDefault(s => !string.IsNullOrEmpty(s))
                     ?? ins?.DealerCode ?? dc;
            rows.Add(new SerInvReportInsuranceDebitRptRow(
                rowDc, k, ins?.InsVieName ?? k, ins?.Address ?? "", ins?.TelePhone ?? "",
                Math.Round(tgd, 2), Math.Round(pst, 2), Math.Round(psg, 2), Math.Round(tgc, 2)));
        }

        return new(true, 200, "0", null, rows.OrderBy(r => r.InsVieName).ToList());
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "SearchDL");
        return r.Ok ? new(true, 200, "0", null, new { Lst_Ser_InvReportInsuranceDebitRpt = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportExcelDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "ExportSearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave3Helper.BuildCsv(
        [
            ("Tên hãng bảo hiểm", x => x.InsVieName),
            ("Địa chỉ", x => x.Address),
            ("Điện thoại", x => x.TelePhone),
            ("Đầu kỳ", x => x.TGD),
            ("PS Tăng", x => x.PST),
            ("PS Giảm", x => x.PSG),
            ("Cuối kỳ", x => x.TGC)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }

    public async Task<SerApiResult<object>> PrintAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "SearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO CÔNG NỢ BẢO HIỂM",
            dealerCode = TurboBWave3Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            tgcSum = r.Data!.Sum(x => x.TGC),
            Lst_Ser_InvReportInsuranceDebitRpt = r.Data!
        });
    }
}

#endregion

#region 5. SerInvReportPart (SerInvReportPartController.cs — Ser_InvReportPart)

public record SerInvReportPartRow(
    string PartCode,
    string VieName,
    double MIP,
    double OO,
    double BO,
    double OH,
    double SOQ,
    double TotalQtyStOutT1,
    double TotalQtyStOutT2,
    double TotalQtyStOutT3,
    double TotalQtyStOutT4,
    double TotalQtyStOutT5,
    double TotalQtyStOutT6,
    double MAD,
    double ColumnF,
    string ICC,
    string ICC1,
    double TargetT,
    double MaxDemand,
    double MaxFPoint,
    double OC,
    double LT,
    double SS1,
    double SS2,
    double Price,
    double TonKho);

public interface ITurboBWave3SerInvReportPartService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, double chukiDH, double thoigianDP, double tgveA, double tgveB, double tgveC, double tgveD, int ft_PageIndex, int ft_PageSize);
    Task<SerApiResult<string>> ExportDLAsync(string? dealerCode, double chukiDH, double thoigianDP, double tgveA, double tgveB, double tgveC, double tgveD);
}

public class TurboBWave3SerInvReportPartService(AppDbContext db) : ITurboBWave3SerInvReportPartService
{
    private async Task<List<SerInvReportPartRow>> QueryAllAsync(
        string? dealerCode, double chukiDH, double thoigianDP, double tgveA, double tgveB, double tgveC, double tgveD)
    {
        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);
        var now = DateTime.Today;
        var m0Start = new DateTime(now.Year, now.Month, 1);
        var m6Start = m0Start.AddMonths(-6);

        var partQ = db.Parts.AsNoTracking().Where(p => p.IsActive == "1");
        var outQ = db.SerInvStockOutDetails.AsNoTracking().Include(d => d.StockOut)
            .Where(d => d.StockOut.Status == SerInvStockOutStatusCode.Finished && d.StockOut.StockOutTime >= m6Start && d.StockOut.StockOutTime < m0Start);
        var ordQ = db.SerOrderPartDtls.AsNoTracking().Include(d => d.OrderPart)
            .Where(d => d.OrderPart.OrderPartStatus != SerOrderPartStatusCode.Finished && d.OrderPart.OrderPartStatus != SerOrderPartStatusCode.Rejected);
        var boQ = db.SerPartOOs.AsNoTracking().AsQueryable();

        if (TurboBWave3Helper.IsSpecificDealer(dc))
        {
            partQ = partQ.Where(p => p.DealerCode == dc);
            outQ = outQ.Where(d => d.StockOut.DealerCode == dc);
            ordQ = ordQ.Where(d => d.OrderPart.DealerCode == dc);
            boQ = boQ.Where(b => b.DealerCode == dc);
        }

        var parts = await partQ.AsNoTracking().ToListAsync();
        var outs = await outQ.AsNoTracking().ToListAsync();
        var ords = await ordQ.AsNoTracking().ToListAsync();
        var bos = await boQ.AsNoTracking().ToListAsync();

        var outByPart = outs.GroupBy(d => d.PartId).ToDictionary(g => g.Key, g => g.ToList());
        var ordByPart = ords.GroupBy(d => d.PartId).ToDictionary(g => g.Key, g => g.Sum(x => Math.Max(0, x.QtyOrd - x.TotalQuantityIn)));
        var boByPart = bos.GroupBy(b => b.PartID).ToDictionary(g => g.Key, g => g.Sum(x => x.SoLuongNo - x.SoLuongTra));

        double oc = Math.Round(chukiDH / 26.0, 2);
        double ss1 = Math.Round(thoigianDP / 26.0, 2);

        var rows = new List<SerInvReportPartRow>();
        foreach (var p in parts)
        {
            outByPart.TryGetValue(p.Id, out var pOuts);
            pOuts ??= [];
            double[] t = new double[6];
            for (int i = 0; i < 6; i++)
            {
                var ms = m0Start.AddMonths(-(i + 1));
                var me = ms.AddMonths(1);
                t[i] = (double)pOuts.Where(x => x.StockOut.StockOutTime >= ms && x.StockOut.StockOutTime < me).Sum(x => x.Quantity);
            }
            double mad = Math.Round((t[0] + t[1] + t[2] + t[3] + t[4] + t[5]) / 6.0, 2);
            double maxDemand = t.Max();
            double minDemand = t.Min();
            double colF = mad == 0.0 ? 0.0 : Math.Round((maxDemand - minDemand) / mad, 2);
            string icc = mad <= 0.2 ? "E" : mad <= 2.2 ? "D" : mad <= 7.0 ? "C" : mad <= 25.0 ? "B" : "A";
            string icc1 = icc + (colF <= 0.5 ? "1" : colF <= 1.5 ? "2" : colF <= 2.5 ? "3" : colF <= 4.0 ? "4" : "5");
            double targetT = icc switch { "A" => 100.0, "B" => 98.0, "C" => 96.0, "D" => 92.0, "E" => 76.0, _ => 0.0 };
            double maxFPoint = mad == 0.0 ? 0.0 : Math.Round((maxDemand - mad) / (mad * 26.0), 2);
            double lt = icc switch
            {
                "A" => Math.Round(tgveA / 26.0, 2),
                "B" => Math.Round(tgveB / 26.0, 2),
                "C" => Math.Round(tgveC / 26.0, 2),
                "D" => Math.Round(tgveD / 26.0, 2),
                _ => 0.0
            };
            double ss2Factor = icc switch { "A" => 5.0, "B" => 7.0, "C" => 9.0, "D" => 12.0, _ => 15.0 };
            double ss2 = Math.Round(ss2Factor * maxFPoint * targetT / 100.0, 2);
            double oh = (double)(p.InStockQuantity > 0 ? p.InStockQuantity : p.OnHand);
            double oo = ordByPart.TryGetValue(p.Id, out var oQty) ? (double)oQty : 0.0;
            double bo = boByPart.TryGetValue(p.Id, out var bQty) ? (double)bQty : 0.0;
            double mip = Math.Round(mad * (oc + ss1 + ss2 + lt), 2);
            double soq = Math.Round((mip - (oo + oh)) + bo, 0);
            double price = (double)p.Price;
            double tonKho = Math.Round(oh * price, 2);

            rows.Add(new SerInvReportPartRow(
                p.Code, p.Name, mip, oo, bo, oh, soq,
                t[0], t[1], t[2], t[3], t[4], t[5],
                mad, colF, icc, icc1, targetT, maxDemand, maxFPoint,
                oc, lt, ss1, ss2, price, tonKho));
        }

        return rows.OrderBy(r => r.ICC1, StringComparer.Ordinal).ThenBy(r => r.PartCode).ToList();
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, double chukiDH, double thoigianDP, double tgveA, double tgveB, double tgveC, double tgveD, int ft_PageIndex, int ft_PageSize)
    {
        var all = await QueryAllAsync(dealerCode, chukiDH, thoigianDP, tgveA, tgveB, tgveC, tgveD);
        var ps = ft_PageSize <= 0 ? 10 : ft_PageSize;
        var pi = ft_PageIndex < 0 ? 0 : ft_PageIndex;
        var page = all.Skip(pi * ps).Take(ps).ToList();
        var pageCount = (all.Count + ps - 1) / ps;
        return new(true, 200, "0", null, new
        {
            PageIndex = pi,
            PageSize = ps,
            ItemCount = all.Count,
            PageCount = pageCount,
            DataList = page
        });
    }

    public async Task<SerApiResult<string>> ExportDLAsync(string? dealerCode, double chukiDH, double thoigianDP, double tgveA, double tgveB, double tgveC, double tgveD)
    {
        var all = await QueryAllAsync(dealerCode, chukiDH, thoigianDP, tgveA, tgveB, tgveC, tgveD);
        var now = DateTime.Now;
        var csv = TurboBWave3Helper.BuildCsv(
        [
            ("Phụ tùng", x => x.PartCode),
            ("Tên phụ tùng", x => x.VieName),
            ("MIP", x => x.MIP),
            ("O/O", x => x.OO),
            ("B/O", x => x.BO),
            ("O/H", x => x.OH),
            ("SOQ", x => x.SOQ),
            ("T" + now.AddMonths(-1).ToString("MM-yyyy"), x => x.TotalQtyStOutT1),
            ("T" + now.AddMonths(-2).ToString("MM-yyyy"), x => x.TotalQtyStOutT2),
            ("T" + now.AddMonths(-3).ToString("MM-yyyy"), x => x.TotalQtyStOutT3),
            ("T" + now.AddMonths(-4).ToString("MM-yyyy"), x => x.TotalQtyStOutT4),
            ("T" + now.AddMonths(-5).ToString("MM-yyyy"), x => x.TotalQtyStOutT5),
            ("T" + now.AddMonths(-6).ToString("MM-yyyy"), x => x.TotalQtyStOutT6),
            ("MAD", x => x.MAD),
            ("F", x => x.ColumnF),
            ("ICC", x => x.ICC),
            ("ICC1", x => x.ICC1),
            ("Targe T(%)", x => x.TargetT),
            ("Max Demand", x => x.MaxDemand),
            ("Max F Point", x => x.MaxFPoint),
            ("O/C", x => x.OC),
            ("L/T", x => x.LT),
            ("S/S1", x => x.SS1),
            ("S/S2", x => x.SS2),
            ("Giá trị", x => x.Price),
            ("Tồn kho theo giá niêm yết", x => x.TonKho)
        ], all);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 6. SerInvReportPartMinQuantity (SerInvReportPartMinQuantityController.cs — Ser_InvReportPartMinQuantity)

public record SerInvReportPartMinQuantityRow(
    int PartID,
    string PartCode,
    string VieName,
    string Unit,
    decimal SLC,
    decimal Minquantity,
    decimal Price,
    string EngName,
    decimal Cost,
    decimal VAT,
    string Model,
    string Note,
    decimal Quantity,
    decimal Factor,
    string DealerCode);

public interface ITurboBWave3SerInvReportPartMinQuantityService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? toDate);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? toDate);
}

public class TurboBWave3SerInvReportPartMinQuantityService(AppDbContext db) : ITurboBWave3SerInvReportPartMinQuantityService
{
    private async Task<SerApiResult<List<SerInvReportPartMinQuantityRow>>> QueryAsync(string? dealerCode, string? toDate, string op)
    {
        DateTime toDt;
        if (string.IsNullOrWhiteSpace(toDate))
            toDt = DateTime.Today;
        else if (!TurboBWave3Helper.TryParseDate(toDate, out toDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportPartMinQuantity_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);

        var toEnd = toDt.Date.AddDays(1).AddTicks(-1);
        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);

        var partQ = db.Parts.AsNoTracking().Where(p => p.IsActive == "1");
        var inQ = db.SerInvStockInDetails.AsNoTracking().Include(d => d.StockIn)
            .Where(d => d.StockIn.Status == SerInvStockInStatusCode.Finished && d.StockIn.StockInDate <= toEnd);
        var outQ = db.SerInvStockOutDetails.AsNoTracking().Include(d => d.StockOut)
            .Where(d => d.StockOut.Status == SerInvStockOutStatusCode.Finished && d.StockOut.StockOutTime <= toEnd);

        if (TurboBWave3Helper.IsSpecificDealer(dc))
        {
            partQ = partQ.Where(p => p.DealerCode == dc);
            inQ = inQ.Where(d => d.StockIn.DealerCode == dc);
            outQ = outQ.Where(d => d.StockOut.DealerCode == dc);
        }

        var parts = await partQ.AsNoTracking().ToListAsync();
        var ins = await inQ.AsNoTracking().ToListAsync();
        var outs = await outQ.AsNoTracking().ToListAsync();
        var inByPart = ins.GroupBy(d => d.PartID).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var outByPart = outs.GroupBy(d => d.PartId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var rows = new List<SerInvReportPartMinQuantityRow>();
        foreach (var p in parts.OrderBy(x => x.Code))
        {
            var hasMove = inByPart.ContainsKey(p.Id) || outByPart.ContainsKey(p.Id);
            decimal slc = hasMove
                ? (inByPart.GetValueOrDefault(p.Id) - outByPart.GetValueOrDefault(p.Id))
                : (p.InStockQuantity > 0 ? p.InStockQuantity : p.OnHand);
            decimal minQty = p.MinQuantity > 0 ? p.MinQuantity : p.MinStock;
            if (slc > minQty) continue;

            rows.Add(new SerInvReportPartMinQuantityRow(
                p.Id, p.Code, p.Name, p.Unit,
                Math.Round(slc, 2), Math.Round(minQty, 2),
                p.Price, p.EngName ?? "", p.Cost, p.VAT, p.Model ?? "", p.Note ?? "",
                p.Quantity, p.Factor, p.DealerCode ?? ""));
        }
        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? toDate)
    {
        var r = await QueryAsync(dealerCode, toDate, "SearchDL");
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_InvReportPartMinQuantity = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? toDate)
    {
        var r = await QueryAsync(dealerCode, toDate, "ExportSearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave3Helper.BuildCsv(
        [
            ("Mã phụ tùng", x => x.PartCode),
            ("Tên hàng", x => x.VieName),
            ("Đơn vị tính", x => x.Unit),
            ("SLC", x => x.SLC)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 7. SerInvReportPartTopProfit (SerInvReportPartTopProfitController.cs — Ser_InvReportPartTopProfit)

public record SerInvReportPartTopProfitRow(
    int PartID,
    string PartCode,
    string VieName,
    string Unit,
    decimal TongGiaNhap,
    decimal TongGiaBan,
    decimal Profit);

public interface ITurboBWave3SerInvReportPartTopProfitService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top);
}

public class TurboBWave3SerInvReportPartTopProfitService(AppDbContext db) : ITurboBWave3SerInvReportPartTopProfitService
{
    private async Task<SerApiResult<List<SerInvReportPartTopProfitRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string? top, string op)
    {
        DateTime? fDt = null, tDt = null;
        if (!string.IsNullOrWhiteSpace(fromDate))
        {
            if (!TurboBWave3Helper.TryParseDate(fromDate, out var f))
                return new(false, 400, $"ErrCarSv.Ser_InvReportPartTopProfit_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
            fDt = f.Date;
        }
        if (!string.IsNullOrWhiteSpace(toDate))
        {
            if (!TurboBWave3Helper.TryParseDate(toDate, out var t))
                return new(false, 400, $"ErrCarSv.Ser_InvReportPartTopProfit_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
            tDt = t.Date.AddDays(1).AddTicks(-1);
        }
        if (fDt.HasValue && tDt.HasValue && fDt.Value > tDt.Value)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        TurboBWave3Helper.TryParsePositiveInt(top, out var topN);
        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);

        var outQ = db.SerInvStockOutDetails.AsNoTracking().Include(d => d.StockOut)
            .Where(d => d.StockOut.Status == SerInvStockOutStatusCode.Finished);
        var inQ = db.SerInvStockInDetails.AsNoTracking().Include(d => d.StockIn)
            .Where(d => d.StockIn.Status == SerInvStockInStatusCode.Finished);
        var partQ = db.Parts.AsNoTracking().AsQueryable();

        if (TurboBWave3Helper.IsSpecificDealer(dc))
        {
            outQ = outQ.Where(d => d.StockOut.DealerCode == dc);
            inQ = inQ.Where(d => d.StockIn.DealerCode == dc);
            partQ = partQ.Where(p => p.DealerCode == dc);
        }
        var priorOutQ = outQ;
        if (fDt.HasValue)
        {
            priorOutQ = priorOutQ.Where(d => d.StockOut.StockOutTime < fDt.Value);
            outQ = outQ.Where(d => d.StockOut.StockOutTime >= fDt.Value);
        }
        else
        {
            priorOutQ = priorOutQ.Where(_ => false);
        }
        if (tDt.HasValue)
        {
            outQ = outQ.Where(d => d.StockOut.StockOutTime <= tDt.Value);
            inQ = inQ.Where(d => d.StockIn.StockInDate <= tDt.Value);
        }

        var outs = await outQ.OrderBy(d => d.StockOut.StockOutTime).ThenBy(d => d.Id).AsNoTracking().ToListAsync();
        var priorOuts = await priorOutQ.AsNoTracking().ToListAsync();
        var ins = await inQ.OrderBy(d => d.StockIn.StockInDate).ThenBy(d => d.Id).AsNoTracking().ToListAsync();
        var partMap = (await partQ.ToListAsync()).ToDictionary(p => p.Id, p => p);

        var inBatches = ins.GroupBy(d => d.PartID).ToDictionary(
            g => g.Key,
            g => g.Select(x => (Qty: x.Quantity, UnitCostWithVat: x.Price * (1m + x.VAT * 0.01m))).ToList());
        var priorQtyMap = priorOuts.GroupBy(d => d.PartId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var grouped = outs.GroupBy(d => d.PartId).Select(g =>
        {
            partMap.TryGetValue(g.Key, out var p);
            var first = g.First();
            var ban = g.Sum(x => x.Quantity * x.Price * (1m + x.VAT * 0.01m));

            decimal nhap = 0m;
            var fallbackUnitCost = p != null ? p.Cost * (1m + p.VAT * 0.01m) : 0m;
            if (inBatches.TryGetValue(g.Key, out var batches) && batches.Count > 0)
            {
                var skipQty = priorQtyMap.GetValueOrDefault(g.Key, 0m);
                var needQty = g.Sum(x => x.Quantity);
                foreach (var b in batches)
                {
                    if (skipQty >= b.Qty) { skipQty -= b.Qty; continue; }
                    var avail = b.Qty - skipQty;
                    skipQty = 0m;
                    var take = Math.Min(avail, needQty);
                    nhap += take * b.UnitCostWithVat;
                    needQty -= take;
                    if (needQty <= 0m) break;
                }
                if (needQty > 0m) nhap += needQty * fallbackUnitCost;
            }
            else
            {
                nhap = g.Sum(x => x.Quantity) * fallbackUnitCost;
            }

            return new SerInvReportPartTopProfitRow(
                g.Key,
                first.PartCode ?? p?.Code ?? "",
                first.VieName ?? p?.Name ?? "",
                first.Unit ?? p?.Unit ?? "",
                Math.Round(nhap, 2),
                Math.Round(ban, 2),
                Math.Round(ban - nhap, 2));
        }).OrderByDescending(x => x.Profit).ToList();

        if (topN.HasValue) grouped = grouped.Take(topN.Value).ToList();
        return new(true, 200, "0", null, grouped);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, top, "SearchDL");
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_InvReportPartTopProfit = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, top, "ExportSearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave3Helper.BuildCsv(
        [
            ("Mã phụ tùng", x => x.PartCode),
            ("Tên hàng", x => x.VieName),
            ("Đơn vị tính", x => x.Unit),
            ("Lợi nhuận", x => x.Profit)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 8. SerInvReportPartTopRevenue (SerInvReportPartTopRevenueController.cs — Ser_InvReportPartTopRevenue)

public record SerInvReportPartTopRevenueRow(
    int PartID,
    string PartCode,
    string VieName,
    string Unit,
    decimal TongGiaNhap,
    decimal TongGiaBan,
    decimal AmountFinal);

public interface ITurboBWave3SerInvReportPartTopRevenueService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top);
}

public class TurboBWave3SerInvReportPartTopRevenueService(AppDbContext db) : ITurboBWave3SerInvReportPartTopRevenueService
{
    private async Task<SerApiResult<List<SerInvReportPartTopRevenueRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string? top, string op)
    {
        DateTime? fDt = null, tDt = null;
        if (!string.IsNullOrWhiteSpace(fromDate))
        {
            if (!TurboBWave3Helper.TryParseDate(fromDate, out var f))
                return new(false, 400, $"ErrCarSv.Ser_InvReportPartTopRevenue_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
            fDt = f.Date;
        }
        if (!string.IsNullOrWhiteSpace(toDate))
        {
            if (!TurboBWave3Helper.TryParseDate(toDate, out var t))
                return new(false, 400, $"ErrCarSv.Ser_InvReportPartTopRevenue_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
            tDt = t.Date.AddDays(1).AddTicks(-1);
        }
        if (fDt.HasValue && tDt.HasValue && fDt.Value > tDt.Value)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);
        if (!TurboBWave3Helper.TryParsePositiveInt(top, out var topN))
            return new(false, 400, "ErrCarSv.Ser_InvReportPartTopRevenue_SearchDL_InvalidTop", "Số lượng Top không hợp lệ.", null);

        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);
        var outQ = db.SerInvStockOutDetails.AsNoTracking().Include(d => d.StockOut)
            .Where(d => d.StockOut.Status == SerInvStockOutStatusCode.Finished);
        var partQ = db.Parts.AsNoTracking().AsQueryable();

        if (TurboBWave3Helper.IsSpecificDealer(dc))
        {
            outQ = outQ.Where(d => d.StockOut.DealerCode == dc);
            partQ = partQ.Where(p => p.DealerCode == dc);
        }
        if (fDt.HasValue) outQ = outQ.Where(d => d.StockOut.StockOutTime >= fDt.Value);
        if (tDt.HasValue) outQ = outQ.Where(d => d.StockOut.StockOutTime <= tDt.Value);

        var outs = await outQ.AsNoTracking().ToListAsync();
        var partMap = (await partQ.AsNoTracking().ToListAsync()).ToDictionary(p => p.Id, p => p);

        var grouped = outs.GroupBy(d => d.PartId).Select(g =>
        {
            partMap.TryGetValue(g.Key, out var p);
            var first = g.First();
            var ban = g.Sum(x => x.Quantity * x.Price);
            var unitCost = p != null && p.Cost > 0 ? p.Cost : (first.Price * 0.7m);
            var nhap = g.Sum(x => x.Quantity * unitCost);
            var rev = g.Sum(x => x.Amount > 0 ? x.Amount : x.Quantity * x.Price * (1 + x.VAT / 100m));
            return new SerInvReportPartTopRevenueRow(
                g.Key,
                first.PartCode ?? p?.Code ?? "",
                first.VieName ?? p?.Name ?? "",
                first.Unit ?? p?.Unit ?? "",
                Math.Round(nhap, 2),
                Math.Round(ban, 2),
                Math.Round(rev, 2));
        }).OrderByDescending(x => x.AmountFinal).ToList();

        if (topN.HasValue) grouped = grouped.Take(topN.Value).ToList();
        return new(true, 200, "0", null, grouped);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, top, "SearchDL");
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_InvReportPartTopRevenue = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, top, "ExportSearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave3Helper.BuildCsv(
        [
            ("Mã phụ tùng", x => x.PartCode),
            ("Tên hàng", x => x.VieName),
            ("Đơn vị tính", x => x.Unit),
            ("Doanh thu", x => x.AmountFinal)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 9. SerInvReportPartTopRotate (SerInvReportPartTopRotateController.cs — Ser_InvReportPartTopRotate)

public record SerInvReportPartTopRotateRow(
    int PartID,
    string Partcode,
    string VieName,
    string Unit,
    decimal Inquantity,
    decimal OutQuantity,
    int SoLanNhap,
    int SoLanXuat);

public interface ITurboBWave3SerInvReportPartTopRotateService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top);
}

public class TurboBWave3SerInvReportPartTopRotateService(AppDbContext db) : ITurboBWave3SerInvReportPartTopRotateService
{
    private async Task<SerApiResult<List<SerInvReportPartTopRotateRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string? top, string op)
    {
        DateTime? fDt = null, tDt = null;
        if (!string.IsNullOrWhiteSpace(fromDate))
        {
            if (!TurboBWave3Helper.TryParseDate(fromDate, out var f))
                return new(false, 400, $"ErrCarSv.Ser_InvReportPartTopRotate_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
            fDt = f.Date;
        }
        if (!string.IsNullOrWhiteSpace(toDate))
        {
            if (!TurboBWave3Helper.TryParseDate(toDate, out var t))
                return new(false, 400, $"ErrCarSv.Ser_InvReportPartTopRotate_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
            tDt = t.Date.AddDays(1).AddTicks(-1);
        }
        if (fDt.HasValue && tDt.HasValue && fDt.Value > tDt.Value)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        TurboBWave3Helper.TryParsePositiveInt(top, out var topN);
        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);

        var inQ = db.SerInvStockInDetails.AsNoTracking().Include(d => d.StockIn)
            .Where(d => d.StockIn.Status == SerInvStockInStatusCode.Finished);
        var outQ = db.SerInvStockOutDetails.AsNoTracking().Include(d => d.StockOut)
            .Where(d => d.StockOut.Status == SerInvStockOutStatusCode.Finished);
        var partQ = db.Parts.AsNoTracking().AsQueryable();

        if (TurboBWave3Helper.IsSpecificDealer(dc))
        {
            inQ = inQ.Where(d => d.StockIn.DealerCode == dc);
            outQ = outQ.Where(d => d.StockOut.DealerCode == dc);
            partQ = partQ.Where(p => p.DealerCode == dc);
        }
        if (fDt.HasValue)
        {
            inQ = inQ.Where(d => d.StockIn.StockInDate >= fDt.Value);
            outQ = outQ.Where(d => d.StockOut.StockOutTime >= fDt.Value);
        }
        if (tDt.HasValue)
        {
            inQ = inQ.Where(d => d.StockIn.StockInDate <= tDt.Value);
            outQ = outQ.Where(d => d.StockOut.StockOutTime <= tDt.Value);
        }

        var ins = await inQ.AsNoTracking().ToListAsync();
        var outs = await outQ.AsNoTracking().ToListAsync();
        var partMap = (await partQ.AsNoTracking().ToListAsync()).ToDictionary(p => p.Id, p => p);

        var inByPart = ins.GroupBy(d => d.PartID).ToDictionary(g => g.Key, g => (Qty: g.Sum(x => x.Quantity), Cnt: g.Select(x => x.StockInID).Distinct().Count(), First: g.First()));
        var outByPart = outs.GroupBy(d => d.PartId).ToDictionary(g => g.Key, g => (Qty: g.Sum(x => x.Quantity), Cnt: g.Select(x => x.StockOutId).Distinct().Count(), First: g.First()));
        var ids = inByPart.Keys.Union(outByPart.Keys).ToList();

        var rows = new List<SerInvReportPartTopRotateRow>();
        foreach (var pid in ids)
        {
            partMap.TryGetValue(pid, out var p);
            inByPart.TryGetValue(pid, out var iInfo);
            outByPart.TryGetValue(pid, out var oInfo);
            var code = oInfo.First?.PartCode ?? iInfo.First?.PartCode ?? p?.Code ?? "";
            var name = oInfo.First?.VieName ?? iInfo.First?.VieName ?? p?.Name ?? "";
            var unit = oInfo.First?.Unit ?? iInfo.First?.Unit ?? p?.Unit ?? "";
            rows.Add(new SerInvReportPartTopRotateRow(
                pid, code, name, unit,
                Math.Round(iInfo.Qty, 2), Math.Round(oInfo.Qty, 2),
                iInfo.Cnt, oInfo.Cnt));
        }

        rows = rows.OrderByDescending(x => x.OutQuantity).ThenByDescending(x => x.SoLanXuat).ToList();
        if (topN.HasValue) rows = rows.Take(topN.Value).ToList();
        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, top, "SearchDL");
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_InvReportPartTopRotate = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, top, "ExportSearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave3Helper.BuildCsv(
        [
            ("Mã phụ tùng", x => x.Partcode),
            ("Tên hàng", x => x.VieName),
            ("Đơn vị tính", x => x.Unit),
            ("Số lượng xuất", x => x.OutQuantity),
            ("Số lượng nhập", x => x.Inquantity),
            ("Số lần xuất", x => x.SoLanXuat),
            ("Số lần nhập", x => x.SoLanNhap)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 10. SerInvReportPartTopVariationPrice (SerInvReportPartTopVariationPriceController.cs — Ser_InvReportPartTopVariationPrice)

public record SerInvReportPartTopVariationPriceRow(
    int Partid,
    string PartCode,
    string VieName,
    string Unit,
    decimal MinPrice,
    decimal MaxPrice,
    int CountPrice);

public interface ITurboBWave3SerInvReportPartTopVariationPriceService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top);
}

public class TurboBWave3SerInvReportPartTopVariationPriceService(AppDbContext db) : ITurboBWave3SerInvReportPartTopVariationPriceService
{
    private async Task<SerApiResult<List<SerInvReportPartTopVariationPriceRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string? top, string op)
    {
        if (string.IsNullOrWhiteSpace(fromDate) || !TurboBWave3Helper.TryParseDate(fromDate, out var fDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportPartTopVariationPrice_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(toDate) || !TurboBWave3Helper.TryParseDate(toDate, out var tDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportPartTopVariationPrice_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
        if (fDt.Date > tDt.Date)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        var fromStart = fDt.Date;
        var toEnd = tDt.Date.AddDays(1).AddTicks(-1);
        TurboBWave3Helper.TryParsePositiveInt(top, out var topN);
        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);

        var ppQ = db.SerInvPartPrices.AsNoTracking()
            .Where(p => p.IsActive == "1" && p.DateEffect >= fromStart && p.DateEffect <= toEnd);
        var inQ = db.SerInvStockInDetails.AsNoTracking().Include(d => d.StockIn)
            .Where(d => d.StockIn.Status == SerInvStockInStatusCode.Finished && d.StockIn.StockInDate >= fromStart && d.StockIn.StockInDate <= toEnd);
        var partQ = db.Parts.AsNoTracking().AsQueryable();

        if (TurboBWave3Helper.IsSpecificDealer(dc))
        {
            ppQ = ppQ.Where(p => p.DealerCode == dc);
            inQ = inQ.Where(d => d.StockIn.DealerCode == dc);
            partQ = partQ.Where(p => p.DealerCode == dc);
        }

        var prices = await ppQ.AsNoTracking().ToListAsync();
        var ins = await inQ.AsNoTracking().ToListAsync();
        var partMap = (await partQ.AsNoTracking().ToListAsync()).ToDictionary(p => p.Id, p => p);

        var points = new Dictionary<int, List<(decimal Price, string Code, string Name, string Unit)>>();
        foreach (var pp in prices)
        {
            if (!points.TryGetValue(pp.PartID, out var list)) points[pp.PartID] = list = [];
            partMap.TryGetValue(pp.PartID, out var p);
            list.Add((pp.Price, pp.PartCode, pp.VieName ?? p?.Name ?? "", p?.Unit ?? ""));
        }
        foreach (var d in ins)
        {
            if (!points.TryGetValue(d.PartID, out var list)) points[d.PartID] = list = [];
            partMap.TryGetValue(d.PartID, out var p);
            list.Add((d.Price, d.PartCode ?? p?.Code ?? "", d.VieName ?? p?.Name ?? "", d.Unit ?? p?.Unit ?? ""));
        }

        var rows = new List<SerInvReportPartTopVariationPriceRow>();
        foreach (var (pid, list) in points)
        {
            if (list.Count == 0) continue;
            var minP = list.Min(x => x.Price);
            var maxP = list.Max(x => x.Price);
            var distinctCnt = list.Select(x => x.Price).Distinct().Count();
            if (distinctCnt <= 1 && minP == maxP) continue;
            var first = list[0];
            rows.Add(new SerInvReportPartTopVariationPriceRow(
                pid, first.Code, first.Name, first.Unit,
                Math.Round(minP, 2), Math.Round(maxP, 2), distinctCnt));
        }

        rows = rows.OrderByDescending(x => x.CountPrice).ThenByDescending(x => x.MaxPrice - x.MinPrice).ToList();
        if (topN.HasValue) rows = rows.Take(topN.Value).ToList();
        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, top, "SearchDL");
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_InvReportPartTopVariationPrice = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? top)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, top, "ExportSearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave3Helper.BuildCsv(
        [
            ("Mã phụ tùng", x => x.PartCode),
            ("Tên hàng", x => x.VieName),
            ("Đơn vị tính", x => x.Unit),
            ("Giá tối thiểu", x => x.MinPrice),
            ("Giá tối đa", x => x.MaxPrice),
            ("Số lần biến động giá", x => x.CountPrice)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 11. SerInvReportRevenueRpt (SerInvReportRevenueRptController.cs — Ser_InvReportRevenueRpt)

public record SerInvReportRevenueRptRow(
    int ROID,
    string RONo,
    string PlateNo,
    string TradeMarkNameModel,
    string CheckIndate,
    string PaidCreatedDate,
    string ActualDeliveryDate,
    string CusName,
    string PhoneNo,
    string TradeMarkCode,
    decimal Amount,
    decimal AmountVAT,
    decimal SumAmount,
    decimal DebitAmount,
    decimal RevenueCash,
    decimal InsAmount,
    string Creator,
    string CreatorName);

public interface ITurboBWave3SerInvReportRevenueRptService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? userCode);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? userCode);
    Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate, string? userCode);
}

public class TurboBWave3SerInvReportRevenueRptService(AppDbContext db) : ITurboBWave3SerInvReportRevenueRptService
{
    private async Task<SerApiResult<List<SerInvReportRevenueRptRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string? userCode, string op)
    {
        DateTime? fDt = null;
        if (!string.IsNullOrWhiteSpace(fromDate))
        {
            if (!TurboBWave3Helper.TryParseDate(fromDate, out var f))
                return new(false, 400, $"ErrCarSv.Ser_InvReportRevenueRpt_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
            fDt = f.Date;
        }
        if (string.IsNullOrWhiteSpace(toDate) || !TurboBWave3Helper.TryParseDate(toDate, out var tDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportRevenueRpt_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
        if (fDt.HasValue && fDt.Value > tDt.Date)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        var toEnd = tDt.Date.AddDays(1).AddTicks(-1);
        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);

        var roQ = db.ROs.AsNoTracking()
            .Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines)
            .Where(r => r.Status == ROStatus.Paid || r.Status == ROStatus.Finished);

        if (TurboBWave3Helper.IsSpecificDealer(dc))
            roQ = roQ.Where(r => r.DealerCode == dc);
        if (!string.IsNullOrWhiteSpace(userCode))
        {
            var pat = TurboBWave3Helper.LikePattern(userCode);
            roQ = roQ.Where(r => EF.Functions.Like(r.CreatedBy, pat, "\\"));
        }

        var ros = await roQ.AsNoTracking().ToListAsync();
        ros = ros.Where(r =>
        {
            var d = r.PaidCreatedDate ?? r.FinishedAt ?? r.CreatedAt;
            if (fDt.HasValue && d < fDt.Value) return false;
            return d <= toEnd;
        }).ToList();

        var roIds = ros.Select(r => r.Id).ToList();
        var debits = roIds.Count == 0
            ? []
            : await db.SerCusDebits.AsNoTracking().Where(d => d.ROId != null && roIds.Contains(d.ROId.Value) && d.DebitType == "1").ToListAsync();
        var debitIds = debits.Select(d => d.Id).ToList();
        var payDetails = debitIds.Count == 0
            ? []
            : await db.SerPaymentDetails.AsNoTracking().Where(pd => debitIds.Contains(pd.CusDebitID)).ToListAsync();
        var paidByDebitId = payDetails.GroupBy(pd => pd.CusDebitID).ToDictionary(g => g.Key, g => g.Sum(x => x.PaymentDetailAmount));
        var debitByRo = debits.GroupBy(d => d.ROId!.Value).ToDictionary(g => g.Key, g => g.ToList());

        var rows = ros.Select(r =>
        {
            var amt = r.Lines.Sum(TurboBWave3Helper.LineBeforeVat);
            var vat = r.Lines.Sum(TurboBWave3Helper.LineVatAmount);
            var sum = amt + vat;
            debitByRo.TryGetValue(r.Id, out var rDebs);
            var cusDeb = rDebs?.Sum(d => Math.Max(0m, d.DebitAmount - paidByDebitId.GetValueOrDefault(d.Id, 0m))) ?? 0m;
            var insDeb = r.Lines
                .Where(l => string.Equals(l.ExpenseType, "ROINSURANCE", StringComparison.OrdinalIgnoreCase))
                .Sum(l => TurboBWave3Helper.LineBeforeVat(l) * (1m + l.VAT * 0.01m));
            var cash = sum - cusDeb;

            return new SerInvReportRevenueRptRow(
                r.Id,
                r.Code,
                r.PlateNo ?? r.Car?.Plate ?? "",
                $"{r.TradeMarkName ?? r.Car?.TradeMarkName ?? ""} {r.ModelName ?? r.Car?.Model ?? ""}".Trim(),
                (r.IntakeAt ?? r.CreatedAt).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                (r.PaidCreatedDate ?? r.FinishedAt)?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                r.FinishedAt?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                r.CusName ?? r.Customer?.Name ?? "",
                r.CusMobile ?? r.CusTel ?? r.Customer?.Phone ?? "",
                r.TradeMarkCode ?? r.Car?.TradeMarkCode ?? "",
                Math.Round(amt, 2),
                Math.Round(vat, 2),
                Math.Round(sum, 2),
                Math.Round(cusDeb, 2),
                Math.Round(cash, 2),
                Math.Round(insDeb, 2),
                r.CreatedBy,
                r.ServiceAdvisor ?? r.CreatedBy);
        }).OrderByDescending(x => x.PaidCreatedDate).ThenBy(x => x.RONo).ToList();

        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? userCode)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, userCode, "SearchDL");
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_InvReportRevenueRpt = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? userCode)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, userCode, "ExportSearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave3Helper.BuildCsv(
        [
            ("Số báo giá", x => x.RONo),
            ("Ngày vào xưởng", x => x.CheckIndate),
            ("Ngày thanh toán", x => x.PaidCreatedDate),
            ("Ngày giao xe", x => x.ActualDeliveryDate),
            ("Biển số xe", x => x.PlateNo),
            ("Hiệu xe - Model", x => x.TradeMarkNameModel),
            ("CVDV", x => x.Creator),
            ("Tên CVDV", x => x.CreatorName),
            ("Mã hiệu xe", x => x.TradeMarkCode),
            ("Khách hàng", x => x.CusName),
            ("Điện thoại", x => x.PhoneNo),
            ("Giá trị", x => x.Amount),
            ("Thuế", x => x.AmountVAT),
            ("Tổng tiền", x => x.SumAmount),
            ("Khách hàng nợ", x => x.DebitAmount),
            ("Bảo hiểm nợ", x => x.InsAmount),
            ("Thực thu", x => x.RevenueCash)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }

    public async Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate, string? userCode)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, userCode, "PrintDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO DOANH THU DỊCH VỤ",
            dealerCode = TurboBWave3Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            sumAmount = r.Data!.Sum(x => x.SumAmount),
            revenueCashSum = r.Data!.Sum(x => x.RevenueCash),
            lst_Ser_InvReportRevenueRpt = r.Data!
        });
    }
}

#endregion

#region 12. SerInvReportTotalStockInDetailRpt (SerInvReportTotalStockInDetailRptController.cs — Ser_InvReportTotalStockInDetailRpt)

public record SerInvReportTotalStockInDetailRptRow(
    int PartID,
    string PartCode,
    string VieName,
    string EngName,
    string Unit,
    decimal Quantity,
    decimal Amount,
    string PartName,
    decimal Price,
    decimal VAT,
    string DealerCode);

public interface ITurboBWave3SerInvReportTotalStockInDetailRptService
{
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> PrintHQAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate);
}

public class TurboBWave3SerInvReportTotalStockInDetailRptService(AppDbContext db) : ITurboBWave3SerInvReportTotalStockInDetailRptService
{
    private async Task<SerApiResult<List<SerInvReportTotalStockInDetailRptRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string op, bool requireDealer)
    {
        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);
        if (requireDealer && string.IsNullOrEmpty(dc))
        {
            var errDc = op == "ExportSearchHQ"
                ? "ErrCarSv.Ser_InvReportTotalStockInDetailRpt_SearchHQ_InvalidDealerCode"
                : $"ErrCarSv.Ser_InvReportTotalStockInDetailRpt_{op}_InvalidDealerCode";
            return new(false, 400, errDc, "Mã đại lý không được trống.", null);
        }
        if (string.IsNullOrWhiteSpace(fromDate) || !TurboBWave3Helper.TryParseDate(fromDate, out var fDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportTotalStockInDetailRpt_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(toDate) || !TurboBWave3Helper.TryParseDate(toDate, out var tDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportTotalStockInDetailRpt_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
        if (fDt.Date > tDt.Date)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        var fromStart = fDt.Date;
        var toEnd = tDt.Date.AddDays(1).AddTicks(-1);

        var q = db.SerInvStockInDetails.AsNoTracking().Include(d => d.StockIn)
            .Where(d => d.StockIn.Status == SerInvStockInStatusCode.Finished
                     && d.StockIn.StockInDate >= fromStart && d.StockIn.StockInDate <= toEnd);

        if (TurboBWave3Helper.IsSpecificDealer(dc))
            q = q.Where(d => d.StockIn.DealerCode == dc);

        var details = await q.AsNoTracking().ToListAsync();
        var partIds = details.Select(d => d.PartID).Distinct().ToList();
        var partMap = partIds.Count == 0
            ? new Dictionary<int, Part>()
            : (await db.Parts.AsNoTracking().Where(p => partIds.Contains(p.Id)).ToListAsync()).ToDictionary(p => p.Id, p => p);

        var rows = details.GroupBy(d => new { d.PartID, Dealer = d.StockIn.DealerCode ?? "", d.Price, d.VAT })
            .Select(g =>
            {
                var first = g.First();
                partMap.TryGetValue(g.Key.PartID, out var p);
                var qty = g.Sum(x => x.Quantity);
                var amt = g.Sum(x => x.Quantity * x.Price * (1m + x.VAT * 0.01m));
                return new SerInvReportTotalStockInDetailRptRow(
                    g.Key.PartID,
                    first.PartCode ?? p?.Code ?? "",
                    first.VieName ?? p?.Name ?? "",
                    p?.EngName ?? "",
                    first.Unit ?? p?.Unit ?? "",
                    Math.Round(qty, 2),
                    Math.Round(amt, 2),
                    first.VieName ?? p?.Name ?? "",
                    Math.Round(g.Key.Price, 2),
                    Math.Round(g.Key.VAT, 2),
                    g.Key.Dealer);
            }).OrderBy(r => r.DealerCode).ThenBy(r => r.PartCode).ToList();

        return new(true, 200, "0", null, rows);
    }

    private static string BuildCsvReport(List<SerInvReportTotalStockInDetailRptRow> rows)
        => TurboBWave3Helper.BuildCsv(
        [
            ("Mã phụ tùng", x => x.PartCode),
            ("Tên phụ tùng", x => x.VieName),
            ("Đơn vị tính", x => x.Unit),
            ("Số lượng", x => x.Quantity),
            ("Đơn giá", x => x.Price),
            ("Thuế", x => x.VAT),
            ("Tổng số tiền", x => x.Amount)
        ], rows);

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "SearchHQ", requireDealer: true);
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_InvReportTotalStockInDetailRpt = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "SearchDL", requireDealer: false);
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_InvReportTotalStockInDetailRpt = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "ExportSearchHQ", requireDealer: false);
        return r.Ok ? new(true, 200, "0", null, BuildCsvReport(r.Data!)) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "ExportSearchDL", requireDealer: false);
        return r.Ok ? new(true, 200, "0", null, BuildCsvReport(r.Data!)) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<object>> PrintHQAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "PrintHQ", requireDealer: true);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO TỔNG HỢP NHẬP CHI TIẾT",
            dealerCode = TurboBWave3Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            amountSum = r.Data!.Sum(x => x.Amount),
            lst_Ser_InvReportTotalStockInDetailRpt = r.Data!
        });
    }

    public async Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "PrintDL", requireDealer: false);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO TỔNG HỢP NHẬP CHI TIẾT",
            dealerCode = TurboBWave3Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            amountSum = r.Data!.Sum(x => x.Amount),
            lst_Ser_InvReportTotalStockInDetailRpt = r.Data!
        });
    }
}

#endregion

#region 13. SerInvReportTotalStockInRpt (SerInvReportTotalStockInRptController.cs — Ser_InvReportTotalStockInRpt)

public record SerInvReportTotalStockInRptRow(
    int StockInID,
    string StockInNo,
    string SupplierID,
    string SupplierName,
    string DateIn,
    string Remark,
    decimal AMOUNT,
    decimal VATAMOUNT,
    decimal SUMAMOUNT,
    string DealerCode);

public interface ITurboBWave3SerInvReportTotalStockInRptService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportExcelDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> PrintAsync(string? dealerCode, string? fromDate, string? toDate);
}

public class TurboBWave3SerInvReportTotalStockInRptService(AppDbContext db) : ITurboBWave3SerInvReportTotalStockInRptService
{
    private async Task<SerApiResult<List<SerInvReportTotalStockInRptRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string op)
    {
        if (string.IsNullOrWhiteSpace(fromDate) || !TurboBWave3Helper.TryParseDate(fromDate, out var fDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportTotalStockInRpt_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(toDate) || !TurboBWave3Helper.TryParseDate(toDate, out var tDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportTotalStockInRpt_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
        if (fDt.Date > tDt.Date)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        var fromStart = fDt.Date;
        var toEnd = tDt.Date.AddDays(1).AddTicks(-1);
        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);

        var q = db.SerInvStockIns.AsNoTracking().Include(s => s.Details)
            .Where(s => s.Status == SerInvStockInStatusCode.Finished && s.StockInDate >= fromStart && s.StockInDate <= toEnd);

        if (TurboBWave3Helper.IsSpecificDealer(dc))
            q = q.Where(s => s.DealerCode == dc);

        var list = await q.OrderBy(s => s.StockInDate).ThenBy(s => s.StockInNo).AsNoTracking().ToListAsync();
        var rows = list.Select(s =>
        {
            var amt = s.Details.Sum(d => d.BeforeTax > 0 ? d.BeforeTax : d.Quantity * d.Price);
            var vat = s.Details.Sum(d =>
            {
                var bt = d.BeforeTax > 0 ? d.BeforeTax : d.Quantity * d.Price;
                return d.AfterTax > bt ? (d.AfterTax - bt) : bt * (d.VAT / 100m);
            });
            return new SerInvReportTotalStockInRptRow(
                s.Id, s.StockInNo, s.SupplierID, s.SupplierName ?? "",
                s.StockInDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                s.Description ?? "",
                Math.Round(amt, 2), Math.Round(vat, 2), Math.Round(amt + vat, 2),
                s.DealerCode ?? "");
        }).ToList();

        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "SearchDL");
        return r.Ok ? new(true, 200, "0", null, new { Lst_Ser_InvReportTotalStockInRpt = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportExcelDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "ExportSearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave3Helper.BuildCsv(
        [
            ("Số phiếu nhập", x => x.StockInNo),
            ("Ngày nhập", x => x.DateIn),
            ("Diễn giải", x => x.Remark),
            ("Nhà cung cấp", x => x.SupplierName),
            ("Tổng số tiền", x => x.AMOUNT),
            ("Tiền thuế", x => x.VATAMOUNT),
            ("Tổng TT(VAT)", x => x.SUMAMOUNT)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }

    public async Task<SerApiResult<object>> PrintAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "SearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO TỔNG HỢP NHẬP KHO",
            dealerCode = TurboBWave3Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            sumAmount = r.Data!.Sum(x => x.SUMAMOUNT),
            Lst_Ser_InvReportTotalStockInRpt = r.Data!
        });
    }
}

#endregion

#region 14. SerInvReportTotalStockOutDetailRpt (SerInvReportTotalStockOutDetailRptController.cs — Ser_InvReportTotalStockOutDetailRpt)

public record SerInvReportTotalStockOutDetailRptRow(
    int PartID,
    string PartCode,
    string VieName,
    string EngName,
    string Unit,
    decimal Quantity,
    decimal Amount,
    string PartName,
    decimal Price,
    decimal VAT,
    string DealerCode);

public interface ITurboBWave3SerInvReportTotalStockOutDetailRptService
{
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> PrintHQAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate);
}

public class TurboBWave3SerInvReportTotalStockOutDetailRptService(AppDbContext db) : ITurboBWave3SerInvReportTotalStockOutDetailRptService
{
    private async Task<SerApiResult<List<SerInvReportTotalStockOutDetailRptRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string op, bool requireDealer)
    {
        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);
        if (requireDealer && string.IsNullOrEmpty(dc))
            return new(false, 400, $"ErrCarSv.Ser_InvReportTotalStockOutDetailRpt_{op}_InvalidDealerCode", "Mã đại lý không được trống.", null);
        if (string.IsNullOrWhiteSpace(fromDate) || !TurboBWave3Helper.TryParseDate(fromDate, out var fDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportTotalStockOutDetailRpt_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(toDate) || !TurboBWave3Helper.TryParseDate(toDate, out var tDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportTotalStockOutDetailRpt_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
        if (fDt.Date > tDt.Date)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        var fromStart = fDt.Date;
        var toEnd = tDt.Date.AddDays(1).AddTicks(-1);

        var q = db.SerInvStockOutDetails.AsNoTracking().Include(d => d.StockOut)
            .Where(d => d.StockOut.Status == SerInvStockOutStatusCode.Finished
                     && d.StockOut.StockOutTime >= fromStart && d.StockOut.StockOutTime <= toEnd);
        var supQ = db.SerSupplierPaymentDtls.AsNoTracking().Include(d => d.Payment)
            .Where(d => d.Payment != null
                     && d.Payment.SupplierPaymentStatus == "A"
                     && d.Payment.ApprDTime != null
                     && d.Payment.ApprDTime >= fromStart && d.Payment.ApprDTime <= toEnd);

        if (TurboBWave3Helper.IsSpecificDealer(dc))
        {
            q = q.Where(d => d.StockOut.DealerCode == dc);
            supQ = supQ.Where(d => d.Payment!.DealerCode == dc);
        }

        var details = await q.AsNoTracking().ToListAsync();
        var supDetails = await supQ.AsNoTracking().ToListAsync();
        var partIds = details.Select(d => d.PartId).Concat(supDetails.Select(s => s.PartID)).Distinct().ToList();
        var partMap = partIds.Count == 0
            ? new Dictionary<int, Part>()
            : (await db.Parts.AsNoTracking().Where(p => partIds.Contains(p.Id)).ToListAsync()).ToDictionary(p => p.Id, p => p);

        var rows = details.GroupBy(d => new { d.PartId, Dealer = d.StockOut.DealerCode ?? "", d.Price, d.VAT })
            .Select(g =>
            {
                var first = g.First();
                partMap.TryGetValue(g.Key.PartId, out var p);
                var qty = g.Sum(x => x.Quantity);
                var amt = g.Sum(x => x.Amount > 0 ? x.Amount : x.Quantity * x.Price * (1 + x.VAT / 100m));
                return new SerInvReportTotalStockOutDetailRptRow(
                    g.Key.PartId,
                    first.PartCode ?? p?.Code ?? "",
                    first.VieName ?? p?.Name ?? "",
                    p?.EngName ?? "",
                    first.Unit ?? p?.Unit ?? "",
                    Math.Round(qty, 2),
                    Math.Round(amt, 2),
                    first.VieName ?? p?.Name ?? "",
                    Math.Round(g.Key.Price, 2),
                    Math.Round(g.Key.VAT, 2),
                    g.Key.Dealer);
            })
            .Concat(supDetails.GroupBy(d => new { d.PartID, Dealer = d.Payment!.DealerCode ?? "", d.Price, d.VAT })
                .Select(g =>
                {
                    var first = g.First();
                    partMap.TryGetValue(g.Key.PartID, out var p);
                    var qty = g.Sum(x => x.QtyPay);
                    var amt = g.Sum(x => x.QtyPay * x.Price * (1m + x.VAT * 0.01m));
                    return new SerInvReportTotalStockOutDetailRptRow(
                        g.Key.PartID,
                        first.PartCode ?? p?.Code ?? "",
                        first.VieName ?? p?.Name ?? "",
                        p?.EngName ?? "",
                        first.Unit ?? p?.Unit ?? "",
                        Math.Round(qty, 2),
                        Math.Round(amt, 2),
                        first.VieName ?? p?.Name ?? "",
                        Math.Round(g.Key.Price, 2),
                        Math.Round(g.Key.VAT, 2),
                        g.Key.Dealer);
                }))
            .OrderBy(r => r.DealerCode).ThenBy(r => r.PartCode).ToList();

        return new(true, 200, "0", null, rows);
    }

    private static string BuildCsvReport(List<SerInvReportTotalStockOutDetailRptRow> rows)
        => TurboBWave3Helper.BuildCsv(
        [
            ("Mã phụ tùng", x => x.PartCode),
            ("Tên phụ tùng", x => x.VieName),
            ("Đơn vị tính", x => x.Unit),
            ("Số lượng", x => x.Quantity),
            ("Tổng số tiền", x => x.Amount)
        ], rows);

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "SearchHQ", requireDealer: true);
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_InvReportTotalStockOutDetailRpt = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "SearchDL", requireDealer: false);
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_InvReportTotalStockOutDetailRpt = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "ExportSearchHQ", requireDealer: true);
        return r.Ok ? new(true, 200, "0", null, BuildCsvReport(r.Data!)) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "ExportSearchDL", requireDealer: false);
        return r.Ok ? new(true, 200, "0", null, BuildCsvReport(r.Data!)) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<object>> PrintHQAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "PrintHQ", requireDealer: true);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO TỔNG HỢP XUẤT CHI TIẾT",
            dealerCode = TurboBWave3Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            amountSum = r.Data!.Sum(x => x.Amount),
            lst_Ser_InvReportTotalStockOutDetailRpt = r.Data!
        });
    }

    public async Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "PrintDL", requireDealer: false);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO TỔNG HỢP XUẤT CHI TIẾT",
            dealerCode = TurboBWave3Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            amountSum = r.Data!.Sum(x => x.Amount),
            lst_Ser_InvReportTotalStockOutDetailRpt = r.Data!
        });
    }
}

#endregion

#region 15. SerInvReportTotalStockOutRpt (SerInvReportTotalStockOutRptController.cs — Ser_InvReportTotalStockOutRpt)

public record SerInvReportTotalStockOutRptRow(
    string StockOutTime,
    string StockOutNo,
    string Note,
    string StockOutType,
    decimal Amount,
    string DealerCode);

public interface ITurboBWave3SerInvReportTotalStockOutRptService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportExcelDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> PrintAsync(string? dealerCode, string? fromDate, string? toDate);
}

public class TurboBWave3SerInvReportTotalStockOutRptService(AppDbContext db) : ITurboBWave3SerInvReportTotalStockOutRptService
{
    private async Task<SerApiResult<List<SerInvReportTotalStockOutRptRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string op)
    {
        if (string.IsNullOrWhiteSpace(fromDate) || !TurboBWave3Helper.TryParseDate(fromDate, out var fDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportTotalStockOutRpt_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(toDate) || !TurboBWave3Helper.TryParseDate(toDate, out var tDt))
            return new(false, 400, $"ErrCarSv.Ser_InvReportTotalStockOutRpt_{op}_InvalidToDate", "Đến ngày không hợp lệ.", null);
        if (fDt.Date > tDt.Date)
            return new(false, 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch", "Từ ngày không được lớn hơn Đến ngày.", null);

        var fromStart = fDt.Date;
        var toEnd = tDt.Date.AddDays(1).AddTicks(-1);
        var dc = TurboBWave3Helper.NormalizeDealer(dealerCode);

        var q = db.SerInvStockOuts.AsNoTracking().Include(s => s.Details)
            .Where(s => s.Status == SerInvStockOutStatusCode.Finished && s.StockOutTime >= fromStart && s.StockOutTime <= toEnd);
        var supQ = db.SerSupplierPayments.AsNoTracking().Include(s => s.Details)
            .Where(s => s.SupplierPaymentStatus == "A" && s.ApprDTime != null && s.ApprDTime >= fromStart && s.ApprDTime <= toEnd);

        if (TurboBWave3Helper.IsSpecificDealer(dc))
        {
            q = q.Where(s => s.DealerCode == dc);
            supQ = supQ.Where(s => s.DealerCode == dc);
        }

        var list = await q.OrderBy(s => s.StockOutTime).ThenBy(s => s.StockOutNo).AsNoTracking().ToListAsync();
        var supList = await supQ.OrderBy(s => s.ApprDTime).ThenBy(s => s.SupplierPaymentNo).AsNoTracking().ToListAsync();
        var rows = list.Select(s =>
        {
            var amt = s.TotalAmount > 0
                ? s.TotalAmount
                : s.Details.Sum(d => d.Amount > 0 ? d.Amount : d.Quantity * d.Price * (1 + d.VAT / 100m));
            return new SerInvReportTotalStockOutRptRow(
                s.StockOutTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                s.StockOutNo,
                s.Description ?? "",
                TurboBWave3Helper.StockOutTypeText(s.StockOutType),
                Math.Round(amt, 2),
                s.DealerCode ?? "");
        }).Concat(supList.Select(sp =>
        {
            var amt = sp.Details.Sum(d => d.QtyPay * d.Price * (1m + d.VAT * 0.01m));
            return new SerInvReportTotalStockOutRptRow(
                sp.ApprDTime!.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                sp.SupplierPaymentNo,
                sp.Description ?? "",
                "Xuất trả nhà cung cấp",
                Math.Round(amt, 2),
                sp.DealerCode ?? "");
        })).ToList();

        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "SearchDL");
        return r.Ok ? new(true, 200, "0", null, new { Lst_Ser_InvReportTotalStockOutRpt = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportExcelDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "ExportSearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave3Helper.BuildCsv(
        [
            ("Số phiếu xuất", x => x.StockOutNo),
            ("Ngày xuất", x => x.StockOutTime),
            ("Diễn giải", x => x.Note),
            ("Loại xuất", x => x.StockOutType),
            ("Tổng số tiền", x => x.Amount)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }

    public async Task<SerApiResult<object>> PrintAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, "SearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO TỔNG HỢP XUẤT KHO",
            dealerCode = TurboBWave3Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            amountSum = r.Data!.Sum(x => x.Amount),
            Lst_Ser_InvReportTotalStockOutRpt = r.Data!
        });
    }
}

#endregion
