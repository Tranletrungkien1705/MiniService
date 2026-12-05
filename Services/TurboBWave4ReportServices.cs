using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public static class TurboBWave4ServiceCollectionExtensions
{
    /// <summary>Đăng ký DI cho 14 service Báo cáo / Thống kê cuối cùng (Turbo-B Wave 4 FINAL-B).</summary>
    public static IServiceCollection AddTurboBWave4Reports(this IServiceCollection services)
    {
        services.AddScoped<ITurboBWave4SerReportCustomerNotBackService, TurboBWave4SerReportCustomerNotBackService>();
        services.AddScoped<ITurboBWave4SerReportHistoryCostService, TurboBWave4SerReportHistoryCostService>();
        services.AddScoped<ITurboBWave4SerReportReceivableDebitRptService, TurboBWave4SerReportReceivableDebitRptService>();
        services.AddScoped<ITurboBWave4SerReportRoVarianceCostService, TurboBWave4SerReportRoVarianceCostService>();
        services.AddScoped<ITurboBWave4SerROReportResultRevenueService, TurboBWave4SerROReportResultRevenueService>();
        services.AddScoped<ITurboBWave4SerROStatisticServiceByGroupService, TurboBWave4SerROStatisticServiceByGroupService>();
        services.AddScoped<ITurboBWave4SerROStatisticServiceService, TurboBWave4SerROStatisticServiceService>();
        services.AddScoped<ITurboBWave4SerROWarrantyReportHTCRLUService, TurboBWave4SerROWarrantyReportHTCRLUService>();
        services.AddScoped<ITurboBWave4SerROWarrantyReportHTCRLUUService, TurboBWave4SerROWarrantyReportHTCRLUUService>();
        services.AddScoped<ITurboBWave4SerROWarrantyReportHTMVService, TurboBWave4SerROWarrantyReportHTMVService>();
        services.AddScoped<ITurboBWave4ServiceStatusService, TurboBWave4ServiceStatusService>();
        services.AddScoped<ITurboBWave4SerWarrantyAcceptRptService, TurboBWave4SerWarrantyAcceptRptService>();
        services.AddScoped<ITurboBWave4StatusServiceAdminService, TurboBWave4StatusServiceAdminService>();
        services.AddScoped<ITurboBWave4TotalStockRepairOrderService, TurboBWave4TotalStockRepairOrderService>();
        return services;
    }
}

internal static class TurboBWave4Helper
{
    internal static string NormalizeDealer(string? dealerCode)
        => string.IsNullOrWhiteSpace(dealerCode) ? "" : dealerCode.Trim().ToUpperInvariant();

    internal static bool IsSpecificDealer(string? normalizedDealer)
        => !string.IsNullOrEmpty(normalizedDealer) && !string.Equals(normalizedDealer, "ALL", StringComparison.OrdinalIgnoreCase);

    internal static string EscapeLike(string raw)
        => raw.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    internal static string LikePattern(string raw) => $"%{EscapeLike(raw)}%";

    internal static bool Flag2Bool(string? flag)
    {
        if (string.IsNullOrWhiteSpace(flag)) return false;
        var s = flag.Trim();
        return s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase) || s.Equals("Y", StringComparison.OrdinalIgnoreCase);
    }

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

    /// <summary>Mapping tên trạng thái RO khớp SQL case trong BizCarSv.Service.Report.cs &amp; BizCarSv.Master.cs.</summary>
    internal static string RoStatusTextVi(ROStatus st) => st switch
    {
        ROStatus.Created or ROStatus.Printed or ROStatus.HasRO => "Chờ sửa",
        ROStatus.InGarage => "Đang sửa",
        ROStatus.Repaired => "Sửa xong",
        ROStatus.CheckEnd => "Kiểm tra cuối cùng",
        ROStatus.Paid => "Thanh toán xong",
        ROStatus.Finished => "Đã giao xe",
        ROStatus.Rejected => "Lệnh hủy",
        ROStatus.Wait4Part or ROStatus.HasPart or ROStatus.NotResponding => "Hủy, Hẹn lại",
        _ => "Không xác định"
    };

    internal static string RoStatusCode(ROStatus st) => st switch
    {
        ROStatus.Created => "CRE",
        ROStatus.Printed => "PRT",
        ROStatus.Wait4Part => "W4P",
        ROStatus.HasPart => "HPA",
        ROStatus.HasRO => "HRO",
        ROStatus.InGarage => "INGA",
        ROStatus.Repaired => "RPRD",
        ROStatus.CheckEnd => "CEND",
        ROStatus.Paid => "PAID",
        ROStatus.Finished => "FNS",
        ROStatus.Rejected => "REJ",
        ROStatus.NotResponding => "NORE",
        _ => "CRE"
    };

    internal static HashSet<ROStatus> BuildStatisticAllowedStatuses(
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isKhongDung, string? isROReject)
    {
        var set = new HashSet<ROStatus>();
        if (Flag2Bool(isChoSua)) { set.Add(ROStatus.Created); set.Add(ROStatus.Printed); set.Add(ROStatus.HasRO); }
        if (Flag2Bool(isDangSua)) set.Add(ROStatus.InGarage);
        if (Flag2Bool(isSuaXong)) set.Add(ROStatus.Repaired);
        if (Flag2Bool(isEnd)) set.Add(ROStatus.CheckEnd);
        if (Flag2Bool(isThanhToanXong)) set.Add(ROStatus.Paid);
        if (Flag2Bool(isDaGiaoXe)) set.Add(ROStatus.Finished);
        if (Flag2Bool(isKhongDung)) { set.Add(ROStatus.Wait4Part); set.Add(ROStatus.HasPart); set.Add(ROStatus.NotResponding); }
        if (Flag2Bool(isROReject)) set.Add(ROStatus.Rejected);
        return set;
    }

    internal static string CapitalizeFirst(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var t = s.Trim();
        return char.ToUpperInvariant(t[0]) + (t.Length > 1 ? t[1..].ToLowerInvariant() : "");
    }
}

#region 1. SerReportCustomerNotBack (SerReportCustomerNotBackController.cs — Ser_ReportCustomerNotBack)

public record SerReportCustomerNotBackRow(
    string DealerCode,
    string DealerName,
    string CusName,
    string Mobile,
    string Address,
    string DistrictCode,
    string DistrictName,
    string ProvinceCode,
    string ProvinceName,
    string PlateNo,
    string FrameNo,
    string ModelID,
    string ModelName,
    string ColorCode,
    string WarrantyExpiresDate,
    int CurrentKm,
    string CurrentServiceDate);

public interface ITurboBWave4SerReportCustomerNotBackService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? dateCount);
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? dateCount);
    Task<SerApiResult<string>> ExportDLAsync(string? dealerCode, string? dateCount);
    Task<SerApiResult<string>> ExportHQAsync(string? dealerCode, string? dateCount);
}

public class TurboBWave4SerReportCustomerNotBackService(AppDbContext db) : ITurboBWave4SerReportCustomerNotBackService
{
    private async Task<SerApiResult<List<SerReportCustomerNotBackRow>>> QueryAsync(
        string? dealerCode, string? dateCount, bool isHq, string actionTag)
    {
        var dc = TurboBWave4Helper.NormalizeDealer(dealerCode);
        if (isHq && !TurboBWave4Helper.IsSpecificDealer(dc))
            return new(false, 400, $"ErrCarSv.Ser_ReportCustomerNotBack_{actionTag}_InvalidDealerCode", "Mã đại lý không hợp lệ.", null);

        if (string.IsNullOrWhiteSpace(dateCount))
            return new(false, 400, $"ErrCarSv.Ser_ReportCustomerNotBack_{actionTag}_InvalidDateCount", "Số tháng chưa quay lại không được để trống.", null);

        if (!int.TryParse(dateCount.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var months)
            || (months != 6 && months != 12 && months != 24 && months != 36))
            return new(false, 400, "ErrCarSv.Ser_ReportCustomerNotBack_InputInvalid_DateCount", "Số tháng phải thuộc {6, 12, 24, 36}.", null);

        var cutoff = DateTime.Now.AddDays(-months * 30).Date;

        var carQ = db.Cars.AsNoTracking().Include(c => c.Customer)
            .Where(c => c.Customer != null && c.Customer.IsActive == "1" && c.CurrentServiceDate != null && c.CurrentServiceDate < cutoff);
        if (TurboBWave4Helper.IsSpecificDealer(dc))
            carQ = carQ.Where(c => c.DealerCode == dc || c.Customer.DealerCode == dc);

        var cars = await carQ.OrderBy(c => c.CurrentServiceDate).Take(500).ToListAsync();

        var dealersList = await db.MstDealers.AsNoTracking().ToListAsync();
        var dealers = dealersList.GroupBy(d => d.DealerCode.ToUpperInvariant()).ToDictionary(g => g.Key, g => g.First().DealerName);
        var districtsList = await db.MstDistricts.AsNoTracking().ToListAsync();
        var districts = districtsList
            .GroupBy(d => (d.ProvinceCode + "|" + d.DistrictCode).ToUpperInvariant())
            .ToDictionary(g => g.Key, g => g.First().DistrictName);
        var provincesList = await db.MstProvinces.AsNoTracking().ToListAsync();
        var provinces = provincesList
            .GroupBy(p => p.ProvinceCode.ToUpperInvariant())
            .ToDictionary(g => g.Key, g => g.First().ProvinceName);
        var modelsList = await db.SerMstModels.AsNoTracking().ToListAsync();
        var models = modelsList
            .GroupBy(m => (m.ModelCode ?? m.Id.ToString(CultureInfo.InvariantCulture)).ToUpperInvariant())
            .ToDictionary(g => g.Key, g => g.First().ModelName);

        var rows = cars.Select(c =>
        {
            var dCode = TurboBWave4Helper.NormalizeDealer(c.DealerCode ?? c.Customer.DealerCode);
            var provCode = c.Customer.ProvinceCode ?? "";
            var distCode = c.Customer.DistrictCode ?? "";
            var dName = dealers.TryGetValue(dCode, out var dn) ? dn : dCode;
            var distName = !string.IsNullOrWhiteSpace(c.Customer.DistrictName)
                ? c.Customer.DistrictName!
                : (districts.TryGetValue((provCode + "|" + distCode).ToUpperInvariant(), out var dsn) ? dsn : "");
            var provName = !string.IsNullOrWhiteSpace(c.Customer.ProvinceName)
                ? c.Customer.ProvinceName!
                : (provinces.TryGetValue(provCode.ToUpperInvariant(), out var pn) ? pn : "");
            var mdlKey = (c.ModelID ?? c.ModelCode ?? "").ToUpperInvariant();
            var mdlName = !string.IsNullOrWhiteSpace(c.Model) ? c.Model : (models.TryGetValue(mdlKey, out var mn) ? mn : "");

            return new SerReportCustomerNotBackRow(
                dCode, dName, c.Customer.Name, c.Customer.Mobile ?? c.Customer.Phone ?? "",
                c.Customer.Address ?? "", distCode, distName, provCode, provName,
                c.Plate, c.Vin ?? "", c.ModelID ?? c.ModelCode ?? "", mdlName, c.Color ?? "",
                c.WarrantyExpiresDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                c.CurrentKm,
                c.CurrentServiceDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "");
        }).ToList();

        return new(true, 200, "0", null, rows);
    }

    private static string BuildCsvReport(List<SerReportCustomerNotBackRow> rows)
        => TurboBWave4Helper.BuildCsv([
            ("Mã đại lý", r => r.DealerCode),
            ("Tên đại lý", r => r.DealerName),
            ("Tên khách hàng", r => r.CusName),
            ("Số điện thoại", r => r.Mobile),
            ("Địa chỉ", r => r.Address),
            ("Tỉnh/TP", r => r.ProvinceName),
            ("Quận/Huyện", r => r.DistrictName),
            ("Biển số", r => r.PlateNo),
            ("VIN", r => r.FrameNo),
            ("Tên model", r => r.ModelName),
            ("Mã màu", r => r.ColorCode),
            ("Ngày hết hạn BH", r => r.WarrantyExpiresDate),
            ("Số Km gần nhất", r => r.CurrentKm),
            ("Ngày gần nhất làm DV", r => r.CurrentServiceDate)
        ], rows);

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? dateCount)
    {
        var r = await QueryAsync(dealerCode, dateCount, false, "SearchDL");
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_ReportCustomerNotBack = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? dateCount)
    {
        var r = await QueryAsync(dealerCode, dateCount, true, "SearchHQ");
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_ReportCustomerNotBack = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportDLAsync(string? dealerCode, string? dateCount)
    {
        var r = await QueryAsync(dealerCode, dateCount, false, "ExportDL");
        return r.Ok ? new(true, 200, "0", null, BuildCsvReport(r.Data!)) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportHQAsync(string? dealerCode, string? dateCount)
    {
        var r = await QueryAsync(dealerCode, dateCount, true, "ExportHQ");
        return r.Ok ? new(true, 200, "0", null, BuildCsvReport(r.Data!)) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }
}

#endregion

#region 2. SerReportHistoryCost (SerReportHistoryCostController.cs — Ser_ReportHistoryCost)

public record SerReportHistoryCostRow(
    int PartID,
    int RefID,
    string RefNo,
    string RefDate,
    string Remark,
    string LocationID,
    decimal SLN,
    decimal TGN,
    decimal Price);

public record SerReportHistoryCostPartInfo(int PartID, string PartCode, string VieName, string Unit, string Location);

public interface ITurboBWave4SerReportHistoryCostService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? partCode);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? partCode);
    Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate, string? partCode);
}

public class TurboBWave4SerReportHistoryCostService(AppDbContext db) : ITurboBWave4SerReportHistoryCostService
{
    private async Task<SerApiResult<(SerReportHistoryCostPartInfo Part, List<SerReportHistoryCostRow> Rows)>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string? partCode)
    {
        if (string.IsNullOrWhiteSpace(partCode))
            return new(false, 400, "ErrCarSv.Ser_InvReportCardStockRpt_PrintDL_InvalidPartCode", "Mã phụ tùng không được để trống.", default);

        var dc = TurboBWave4Helper.NormalizeDealer(dealerCode);
        var pLike = TurboBWave4Helper.EscapeLike(partCode.Trim());
        var partQ = db.Parts.AsNoTracking().Where(p => EF.Functions.Like(p.Code, pLike, "\\"));
        if (TurboBWave4Helper.IsSpecificDealer(dc)) partQ = partQ.Where(p => p.DealerCode == dc);
        var part = await partQ.OrderBy(p => p.Id).FirstOrDefaultAsync();
        if (part == null)
            return new(false, 400, "ErrCarSv.Ser_ReportHistoryCost_PrintDL_SearchDL_NotExistPartCode", $"Không tìm thấy phụ tùng '{partCode}'.", default);

        var hasFrom = TurboBWave4Helper.TryParseDate(fromDate, out var dtFrom);
        var hasTo = TurboBWave4Helper.TryParseDate(toDate, out var dtTo);
        if (hasTo) dtTo = dtTo.Date.AddDays(1).AddTicks(-1);

        var siQ = db.SerInvStockInDetails.AsNoTracking()
            .Include(d => d.StockIn)
            .Where(d => d.PartID == part.Id
                        && d.StockIn != null
                        && d.StockIn.Status != SerInvStockInStatusCode.Adjustment
                        && d.StockIn.Status != SerInvStockInStatusCode.Reject);
        if (TurboBWave4Helper.IsSpecificDealer(dc))
            siQ = siQ.Where(d => d.StockIn.DealerCode == dc);
        if (hasFrom) siQ = siQ.Where(d => d.StockIn.StockInDate >= dtFrom.Date);
        if (hasTo) siQ = siQ.Where(d => d.StockIn.StockInDate <= dtTo);

        var details = await siQ.OrderBy(d => d.StockIn.StockInDate).ThenBy(d => d.StockInID).ToListAsync();

        var rows = details
            .GroupBy(d => new
            {
                d.PartID,
                d.StockInID,
                d.StockIn.StockInNo,
                DateIn = d.StockIn.StockInDate.Date,
                Loc = d.ActualLocationID ?? d.PlanLocationID ?? part.LocationId ?? "",
                d.Price
            })
            .Select(g => new SerReportHistoryCostRow(
                g.Key.PartID,
                g.Key.StockInID,
                g.Key.StockInNo,
                g.Key.DateIn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                "Nhập kho",
                g.Key.Loc,
                g.Sum(x => x.Quantity),
                g.Sum(x => x.Quantity * x.Price * (1m + x.VAT / 100m)),
                g.Key.Price))
            .OrderBy(r => r.RefDate)
            .ThenBy(r => r.RefNo)
            .ToList();

        var partInfo = new SerReportHistoryCostPartInfo(part.Id, part.Code, part.Name, part.Unit, part.Location ?? "");
        return new(true, 200, "0", null, (partInfo, rows));
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? partCode)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, partCode);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            lst_Ser_ReportHistoryCost = r.Data.Rows,
            lst_Ser_Mst_Part = new[] { r.Data.Part }
        });
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? partCode)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, partCode);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave4Helper.BuildCsv([
            ("Số phiếu nhập", x => x.RefNo),
            ("Ngày", x => x.RefDate),
            ("Diễn giải", x => x.Remark),
            ("Giá", x => x.Price),
            ("SLN", x => x.SLN),
            ("TGN", x => x.TGN)
        ], r.Data.Rows);
        return new(true, 200, "0", null, csv);
    }

    public async Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate, string? partCode)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, partCode);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "THEO DÕI LỊCH SỬ GIÁ NHẬP",
            dealerCode = TurboBWave4Helper.NormalizeDealer(dealerCode),
            part = r.Data.Part,
            fromDate,
            toDate,
            slnSum = r.Data.Rows.Sum(x => x.SLN),
            tgnSum = r.Data.Rows.Sum(x => x.TGN),
            lst_Ser_ReportHistoryCost = r.Data.Rows,
            lst_Ser_Mst_Part = new[] { r.Data.Part }
        });
    }
}

#endregion

#region 3. SerReportReceivableDebitRpt (SerReportReceivableDebitRptController.cs — Ser_ReportReceivableDebitRpt)

public record SerReportReceivableDebitRptRow(
    string ItemName,
    string Address,
    string Phone,
    string Remark,
    decimal DebitAmount);

public interface ITurboBWave4SerReportReceivableDebitRptService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? toDate);
    Task<SerApiResult<string>> ExportExcelDLAsync(string? dealerCode, string? toDate);
    Task<SerApiResult<object>> PrintAsync(string? dealerCode, string? toDate);
}

public class TurboBWave4SerReportReceivableDebitRptService(AppDbContext db) : ITurboBWave4SerReportReceivableDebitRptService
{
    private async Task<SerApiResult<List<SerReportReceivableDebitRptRow>>> QueryAsync(
        string? dealerCode, string? toDate, string invalidToDateCode)
    {
        if (!TurboBWave4Helper.TryParseDate(toDate, out var dtTo))
            return new(false, 400, invalidToDateCode, "Đến ngày không hợp lệ.", null);
        dtTo = dtTo.Date.AddDays(1).AddTicks(-1);

        var dc = TurboBWave4Helper.NormalizeDealer(dealerCode);

        var debQ = db.SerCusDebits.AsNoTracking().Where(d => d.DebitDate <= dtTo);
        var payQ = db.SerPayments.AsNoTracking().Where(p => p.PayDate <= dtTo);
        var insQ = db.SerInsurances.AsNoTracking();
        var cusQ = db.Customers.AsNoTracking();
        if (TurboBWave4Helper.IsSpecificDealer(dc))
        {
            debQ = debQ.Where(d => d.DealerCode == dc);
            payQ = payQ.Where(p => p.DealerCode == dc);
            insQ = insQ.Where(i => i.DealerCode == dc);
            cusQ = cusQ.Where(c => c.DealerCode == dc);
        }

        var debits = await debQ.ToListAsync();
        var payments = await payQ.ToListAsync();
        var insList = await insQ.ToListAsync();
        var insurances = insList.GroupBy(i => i.InsNo).ToDictionary(g => g.Key, g => g.First());
        var customers = await cusQ.ToDictionaryAsync(c => c.Id, c => c);

        var rows = new List<SerReportReceivableDebitRptRow>();

        // 1. Công nợ bảo hiểm (DebitType == "2", PaymentType == "2")
        var insDebitMap = debits.Where(d => d.DebitType == "2" && !string.IsNullOrWhiteSpace(d.InsNo))
            .GroupBy(d => d.InsNo!)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.DebitAmount));
        var insPayMap = payments.Where(p => p.PaymentType == "2" && !string.IsNullOrWhiteSpace(p.InsNo))
            .GroupBy(p => p.InsNo!)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.PaymentAmount));

        foreach (var kv in insDebitMap)
        {
            var paid = insPayMap.GetValueOrDefault(kv.Key, 0m);
            var bal = kv.Value - paid;
            if (bal == 0m) continue;
            insurances.TryGetValue(kv.Key, out var ins);
            rows.Add(new SerReportReceivableDebitRptRow(
                ins?.InsVieName ?? kv.Key,
                ins?.Address ?? "",
                ins?.TelePhone ?? "",
                "Bảo hiểm nợ",
                bal));
        }

        // 2. Công nợ khách hàng (DebitType == "1", PaymentType == "1")
        var cusDebitMap = debits.Where(d => d.DebitType == "1" && d.CusId > 0)
            .GroupBy(d => d.CusId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.DebitAmount));
        var cusPayMap = payments.Where(p => p.PaymentType == "1" && p.CusID.HasValue)
            .GroupBy(p => p.CusID!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.PaymentAmount));

        foreach (var kv in cusDebitMap)
        {
            var paid = cusPayMap.GetValueOrDefault(kv.Key, 0m);
            var bal = kv.Value - paid;
            if (bal == 0m) continue;
            customers.TryGetValue(kv.Key, out var cus);
            rows.Add(new SerReportReceivableDebitRptRow(
                cus?.Name ?? $"KH-{kv.Key}",
                cus?.Address ?? "",
                cus?.Tel ?? cus?.Mobile ?? cus?.Phone ?? "",
                "Khách hàng nợ",
                bal));
        }

        return new(true, 200, "0", null, rows.OrderBy(r => r.Remark).ThenBy(r => r.ItemName).ToList());
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? toDate)
    {
        var r = await QueryAsync(dealerCode, toDate, "ErrCarSv.Ser_ReportReceivableDebitRpt_SearchDL_InvalidToDate");
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_ReportReceivableDebitRpt = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportExcelDLAsync(string? dealerCode, string? toDate)
    {
        var r = await QueryAsync(dealerCode, toDate, "ErrCarSv.Ser_ReportReceivableDebitRpt_ExportSearchDL_InvalidToDate");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave4Helper.BuildCsv([
            ("Tên khách hàng", x => x.ItemName),
            ("Địa chỉ", x => x.Address),
            ("Điện thoại", x => x.Phone),
            ("Ghi chú", x => x.Remark),
            ("Tổng số tiền", x => x.DebitAmount)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }

    public async Task<SerApiResult<object>> PrintAsync(string? dealerCode, string? toDate)
    {
        var r = await QueryAsync(dealerCode, toDate, "ErrCarSv.Ser_ReportReceivableDebitRpt_SearchDL_InvalidToDate");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO CÔNG NỢ PHẢI THU",
            dealerCode = TurboBWave4Helper.NormalizeDealer(dealerCode),
            toDate,
            debitAmountSum = r.Data!.Sum(x => x.DebitAmount),
            lst_Ser_ReportReceivableDebitRpt = r.Data!
        });
    }
}

#endregion

#region 4. SerReportRoVarianceCost (SerReportRoVarianceCostController.cs — Ser_ReportRoVarianceCost)

public record SerReportRoVarianceCostRow(
    int RoID,
    string RoNo,
    string CheckInDate,
    string ActualDeliveryDate,
    string PlateNo,
    string TradeMarkCode,
    string ModelName,
    string IDPartSer,
    string PaSeCode,
    string PaSeName,
    decimal GiaBan,
    decimal? Quantity,
    decimal VatBan,
    decimal Factor,
    decimal GiaChuan,
    decimal VATChuan,
    decimal TriGia,
    decimal VarianceCost,
    string SPIndex,
    string Creator,
    string SuUserCode,
    string SuUserName,
    decimal TriGia01,
    decimal ChenhLech,
    decimal? SoLuong);

public record SerReportRoVarianceStockOutRow(
    string StockOutNo,
    string StockOutTime,
    int IDPartSer,
    string PaSeCode,
    string PaSeName,
    decimal GiaBan,
    decimal Quantity,
    decimal VATBan,
    decimal GiaChuan,
    decimal VATChuan,
    decimal TriGia,
    decimal VarianceCost,
    string SPIndex,
    string LogLUBy,
    decimal TriGia01,
    decimal ChenhLech,
    decimal? SoLuong);

public interface ITurboBWave4SerReportRoVarianceCostService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? plateNo, string? roNo, string? flagStockOut);
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? fromDate, string? toDate, string? plateNo, string? roNo, string? flagStockOut);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? plateNo, string? roNo, string? flagStockOut);
    Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? fromDate, string? toDate, string? plateNo, string? roNo, string? flagStockOut);
}

public class TurboBWave4SerReportRoVarianceCostService(AppDbContext db) : ITurboBWave4SerReportRoVarianceCostService
{
    private async Task<SerApiResult<(bool IsStockOut, List<SerReportRoVarianceCostRow> RoRows, List<SerReportRoVarianceStockOutRow> StockRows)>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, string? plateNo, string? roNo, string? flagStockOut, string actionTag)
    {
        if (!TurboBWave4Helper.TryParseDate(fromDate, out var dtFrom))
            return new(false, 400, $"ErrCarSv.Ser_ReportRoVarianceCost_{actionTag}_InvalidFromDate", "Từ ngày không hợp lệ.", default);
        if (!TurboBWave4Helper.TryParseDate(toDate, out var dtTo))
            return new(false, 400, $"ErrCarSv.Ser_ReportRoVarianceCost_{actionTag}_InvalidToDate", "Đến ngày không hợp lệ.", default);

        // Khớp controller nguồn: -1 ngày FromDate, +1 ngày ToDate
        var rangeStart = dtFrom.Date.AddDays(-1);
        var rangeEnd = dtTo.Date.AddDays(1).AddDays(1).AddTicks(-1);
        var dc = TurboBWave4Helper.NormalizeDealer(dealerCode);
        var isStockOut = TurboBWave4Helper.Flag2Bool(flagStockOut);

        if (isStockOut)
        {
            var soQ = db.SerInvStockOutDetails.AsNoTracking()
                .Include(d => d.StockOut)
                .Where(d => d.StockOut != null
                            && d.StockOut.StockOutType == "2"
                            && d.StockOut.StockOutTime >= rangeStart
                            && d.StockOut.StockOutTime <= rangeEnd);
            if (TurboBWave4Helper.IsSpecificDealer(dc))
                soQ = soQ.Where(d => d.StockOut.DealerCode == dc);
            var details = await soQ.OrderBy(d => d.StockOut.StockOutNo).ToListAsync();
            var partIds = details.Select(d => d.PartId).Distinct().ToList();
            var parts = await db.Parts.AsNoTracking().Where(p => partIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p);

            var stockRows = details.Select(d =>
            {
                parts.TryGetValue(d.PartId, out var pa);
                var triGia = d.Price * d.Quantity * (1m + d.VAT * 0.01m);
                var stdPrice = pa?.Price ?? d.PartPrice;
                var stdVat = pa?.VAT ?? d.PartVAT;
                var variance = triGia - (d.Price * d.Quantity + stdPrice * d.Quantity * stdVat * 0.01m);
                var t01 = Math.Round(triGia, 0, MidpointRounding.AwayFromZero);
                var cl = Math.Round(variance, 0, MidpointRounding.AwayFromZero);
                return new SerReportRoVarianceStockOutRow(
                    d.StockOut.StockOutNo,
                    d.StockOut.StockOutTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                    d.PartId,
                    pa?.Code ?? d.PartCode ?? "",
                    pa?.Name ?? d.VieName ?? "",
                    d.Price,
                    d.Quantity,
                    d.VAT,
                    d.PartPrice > 0 ? d.PartPrice : stdPrice,
                    d.PartVAT > 0 ? d.PartVAT : stdVat,
                    triGia,
                    variance,
                    "1",
                    d.StockOut.LogLUBy ?? d.StockOut.UserCode ?? "",
                    t01,
                    cl,
                    d.Quantity == 0m ? null : d.Quantity);
            }).ToList();

            return new(true, 200, "0", null, (true, [], stockRows));
        }

        var roQ = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Lines)
            .Where(r => r.Status == ROStatus.Finished
                        && r.FinishedAt != null && r.FinishedAt >= rangeStart && r.FinishedAt <= rangeEnd
                        && r.IntakeAt != null && r.IntakeAt >= rangeStart && r.IntakeAt <= rangeEnd);
        if (TurboBWave4Helper.IsSpecificDealer(dc))
            roQ = roQ.Where(r => r.DealerCode == dc);
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = TurboBWave4Helper.LikePattern(plateNo);
            roQ = roQ.Where(r => EF.Functions.Like(r.PlateNo ?? r.Car.Plate, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(roNo))
        {
            var rawRo = roNo.Trim();
            if (rawRo.StartsWith("BG-", StringComparison.OrdinalIgnoreCase)) rawRo = rawRo[3..];
            var pat = TurboBWave4Helper.LikePattern(rawRo);
            roQ = roQ.Where(r => EF.Functions.Like(r.Code, pat, "\\"));
        }

        var ros = await roQ.OrderBy(r => r.Code).ToListAsync();
        var mstSvcList = await db.SerMstServices.AsNoTracking().ToListAsync();
        var mstServices = mstSvcList
            .GroupBy(s => s.SerId)
            .ToDictionary(g => g.Key, g => g.First());
        var mstSvcByCode = mstSvcList
            .GroupBy(s => s.SerCode.ToUpperInvariant())
            .ToDictionary(g => g.Key, g => g.First());
        var mstParts = await db.Parts.AsNoTracking().ToDictionaryAsync(p => p.Id, p => p);
        var usersList = await db.SysUsers.AsNoTracking().ToListAsync();
        var users = usersList
            .GroupBy(u => (u.SUDealerCode ?? "") + "|" + u.UserCode)
            .ToDictionary(g => g.Key, g => g.First().UserName);

        var roRows = new List<SerReportRoVarianceCostRow>();
        foreach (var ro in ros)
        {
            var plate = ro.PlateNo ?? ro.Car?.Plate ?? "";
            var tmCode = ro.TradeMarkCode ?? ro.Car?.TradeMarkCode ?? "";
            var modelName = ro.ModelName ?? ro.Car?.Model ?? "";
            var userKey = (ro.DealerCode ?? "") + "|" + ro.CreatedBy;
            var uName = users.TryGetValue(userKey, out var un) ? un : ro.CreatedBy;
            var bgNo = "BG-" + ro.Code;
            var checkInStr = ro.IntakeAt?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
            var delivStr = ro.FinishedAt?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";

            foreach (var l in ro.Lines.Where(x => x.Type == LineType.Labor))
            {
                SerMstService? ms = null;
                if (!string.IsNullOrWhiteSpace(l.SerId)) mstServices.TryGetValue(l.SerId, out ms);
                if (ms == null && !string.IsNullOrWhiteSpace(l.ItemCode)) mstSvcByCode.TryGetValue(l.ItemCode.ToUpperInvariant(), out ms);
                var giaChuan = ms?.Price ?? l.UnitPrice;
                var vatChuan = ms?.VAT ?? l.VAT;
                var triGia = l.UnitPrice * l.Factor * (1m + l.VAT * 0.01m);
                var stdTotal = giaChuan * (1m + vatChuan * 0.01m);
                var variance = triGia - stdTotal;
                roRows.Add(new SerReportRoVarianceCostRow(
                    ro.Id, bgNo, checkInStr, delivStr, plate, tmCode, modelName,
                    l.SerId ?? l.Id.ToString(CultureInfo.InvariantCulture), l.ItemCode ?? ms?.SerCode ?? "", l.Name,
                    l.UnitPrice, null, l.VAT, l.Factor, giaChuan, vatChuan,
                    triGia, variance, "1", ro.CreatedBy, ro.CreatedBy, uName,
                    Math.Round(triGia, 0, MidpointRounding.AwayFromZero),
                    Math.Round(variance, 0, MidpointRounding.AwayFromZero),
                    null));
            }

            foreach (var l in ro.Lines.Where(x => x.Type == LineType.Part))
            {
                Part? pa = l.PartId.HasValue && mstParts.TryGetValue(l.PartId.Value, out var mp) ? mp : null;
                var giaChuan = pa?.Price ?? l.UnitPrice;
                var vatChuan = pa?.VAT ?? l.VAT;
                var triGia = l.UnitPrice * l.Quantity * l.Factor * (1m + l.VAT * 0.01m);
                var stdTotal = giaChuan * l.Quantity * (1m + vatChuan * 0.01m);
                var variance = triGia - stdTotal;
                roRows.Add(new SerReportRoVarianceCostRow(
                    ro.Id, bgNo, checkInStr, delivStr, plate, tmCode, modelName,
                    (l.PartId ?? l.Id).ToString(CultureInfo.InvariantCulture), l.ItemCode ?? pa?.Code ?? "", l.Name,
                    l.UnitPrice, l.Quantity, l.VAT, l.Factor, giaChuan, vatChuan,
                    triGia, variance, "2", ro.CreatedBy, ro.CreatedBy, uName,
                    Math.Round(triGia, 0, MidpointRounding.AwayFromZero),
                    Math.Round(variance, 0, MidpointRounding.AwayFromZero),
                    l.Quantity == 0m ? null : l.Quantity));
            }
        }

        roRows = roRows.OrderBy(r => r.RoNo).ThenBy(r => r.SPIndex).ToList();
        return new(true, 200, "0", null, (false, roRows, []));
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? plateNo, string? roNo, string? flagStockOut)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, plateNo, roNo, flagStockOut, "SearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, r.Data.IsStockOut
            ? new { flagStockOut = "1", lst_Ser_Inv_StockOutOrderStockOut = r.Data.StockRows, lst_Ser_ReportRoVarianceCost = Array.Empty<SerReportRoVarianceCostRow>() }
            : new { flagStockOut = "0", lst_Ser_ReportRoVarianceCost = r.Data.RoRows, lst_Ser_Inv_StockOutOrderStockOut = Array.Empty<SerReportRoVarianceStockOutRow>() });
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? fromDate, string? toDate, string? plateNo, string? roNo, string? flagStockOut)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, plateNo, roNo, flagStockOut, "SearchHQ");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, r.Data.IsStockOut
            ? new { flagStockOut = "1", lst_Ser_Inv_StockOutOrderStockOut = r.Data.StockRows, lst_Ser_ReportRoVarianceCost = Array.Empty<SerReportRoVarianceCostRow>() }
            : new { flagStockOut = "0", lst_Ser_ReportRoVarianceCost = r.Data.RoRows, lst_Ser_Inv_StockOutOrderStockOut = Array.Empty<SerReportRoVarianceStockOutRow>() });
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate, string? plateNo, string? roNo, string? flagStockOut)
        => await ExportInternalAsync(dealerCode, fromDate, toDate, plateNo, roNo, flagStockOut, "ExportSearchDL");

    public async Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? fromDate, string? toDate, string? plateNo, string? roNo, string? flagStockOut)
        => await ExportInternalAsync(dealerCode, fromDate, toDate, plateNo, roNo, flagStockOut, "ExportSearchHQ");

    private async Task<SerApiResult<string>> ExportInternalAsync(string? dealerCode, string? fromDate, string? toDate, string? plateNo, string? roNo, string? flagStockOut, string tag)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, plateNo, roNo, flagStockOut, tag);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        if (r.Data.IsStockOut)
        {
            var csvS = TurboBWave4Helper.BuildCsv([
                ("Số phiếu xuất", x => x.StockOutNo),
                ("Ngày xuất", x => x.StockOutTime),
                ("Mã PT-CV", x => x.PaSeCode),
                ("Tên PT-CV", x => x.PaSeName),
                ("Giá bán", x => x.GiaBan),
                ("Số lượng", x => x.SoLuong),
                ("VAT", x => x.VATBan),
                ("Giá chuẩn", x => x.GiaChuan),
                ("VAT chuẩn", x => x.VATChuan),
                ("Giá trị", x => x.TriGia01),
                ("Chênh lệch", x => x.ChenhLech),
                ("Người thao tác cuối", x => x.LogLUBy)
            ], r.Data.StockRows);
            return new(true, 200, "0", null, csvS);
        }
        var csv = TurboBWave4Helper.BuildCsv([
            ("Số báo giá", x => x.RoNo),
            ("Ngày vào xưởng", x => x.CheckInDate),
            ("Ngày giao xe", x => x.ActualDeliveryDate),
            ("Biển số xe", x => x.PlateNo),
            ("Model", x => x.ModelName),
            ("Mã PT-CV", x => x.PaSeCode),
            ("Tên PT-CV", x => x.PaSeName),
            ("Giá bán", x => x.GiaBan),
            ("Số lượng", x => x.SoLuong),
            ("VAT", x => x.VatBan),
            ("Hệ số", x => x.Factor),
            ("Giá chuẩn", x => x.GiaChuan),
            ("VAT chuẩn", x => x.VATChuan),
            ("Giá trị", x => x.TriGia01),
            ("Chênh lệch", x => x.ChenhLech),
            ("CVDV", x => x.SuUserCode)
        ], r.Data.RoRows);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 5. SerROReportResultRevenue (SerROReportResultRevenueController.cs — Ser_RO_ReportResult_Revenue)

public record SerROReportResultRevenueRow(
    string RONo,
    string PlateNo,
    string CusName,
    string CusRequest,
    string CheckInDate,
    string PaidCreatedDate,
    string ActualDeliveryDate,
    string CreatedDate,
    decimal SerPrice,
    decimal PartOut,
    decimal PartIn,
    decimal SumCost,
    decimal Profit);

public interface ITurboBWave4SerROReportResultRevenueService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDatePaid, string? toDatePaid, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDatePaid, string? toDatePaid, string? fromDate, string? toDate);
    Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDatePaid, string? toDatePaid, string? fromDate, string? toDate);
}

public class TurboBWave4SerROReportResultRevenueService(AppDbContext db) : ITurboBWave4SerROReportResultRevenueService
{
    private async Task<SerApiResult<List<SerROReportResultRevenueRow>>> QueryAsync(
        string? dealerCode, string? fromDatePaid, string? toDatePaid, string? fromDate, string? toDate,
        bool requireDates, string actionTag)
    {
        DateTime dtFrom = new(1900, 1, 1);
        DateTime dtTo = new(2100, 1, 1);
        if (requireDates)
        {
            if (!TurboBWave4Helper.TryParseDate(fromDate, out dtFrom))
                return new(false, 400, $"ErrCarSv.Ser_RO_ReportResult_Revenue_{actionTag}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
            if (!TurboBWave4Helper.TryParseDate(toDate, out dtTo))
                return new(false, 400, $"ErrCarSv.Ser_RO_ReportResult_Revenue_{actionTag}_InvalidToDate", "Đến ngày không hợp lệ.", null);
            dtTo = dtTo.Date.AddDays(1).AddTicks(-1);
        }
        else
        {
            if (TurboBWave4Helper.TryParseDate(fromDate, out var f)) dtFrom = f.Date;
            if (TurboBWave4Helper.TryParseDate(toDate, out var t)) dtTo = t.Date.AddDays(1).AddTicks(-1);
        }

        DateTime dtPaidFrom = new(1900, 1, 1);
        DateTime dtPaidTo = new(2100, 1, 1);
        var hasPaidFilter = !string.IsNullOrWhiteSpace(fromDatePaid) || !string.IsNullOrWhiteSpace(toDatePaid);
        if (TurboBWave4Helper.TryParseDate(fromDatePaid, out var pf)) dtPaidFrom = pf.Date;
        if (TurboBWave4Helper.TryParseDate(toDatePaid, out var pt)) dtPaidTo = pt.Date.AddDays(1).AddTicks(-1);

        var dc = TurboBWave4Helper.NormalizeDealer(dealerCode);

        var roQ = db.ROs.AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Car)
            .Include(r => r.Lines)
            .Where(r => (r.Status == ROStatus.Finished || r.Status == ROStatus.Paid)
                        && (r.IntakeAt ?? r.CreatedAt) >= dtFrom
                        && (r.IntakeAt ?? r.CreatedAt) <= dtTo);
        if (hasPaidFilter)
            roQ = roQ.Where(r => r.PaidCreatedDate != null && r.PaidCreatedDate >= dtPaidFrom && r.PaidCreatedDate <= dtPaidTo);
        if (TurboBWave4Helper.IsSpecificDealer(dc))
            roQ = roQ.Where(r => r.DealerCode == dc);

        var ros = await roQ.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).ToListAsync();
        var roIds = ros.Select(r => r.Id).ToList();

        var stockOuts = await db.SerInvStockOuts.AsNoTracking()
            .Include(s => s.Details)
            .Where(s => s.ROId != null && roIds.Contains(s.ROId.Value) && s.Status == SerInvStockOutStatusCode.Finished)
            .ToListAsync();

        var partCostMap = await db.Parts.AsNoTracking().ToDictionaryAsync(p => p.Id, p => new { p.Cost, p.VAT });

        var rows = ros.Select(ro =>
        {
            var serPrice = ro.Lines.Where(l => l.Type == LineType.Labor)
                .Sum(l => l.UnitPrice * l.Factor * (1m + l.VAT * 0.01m));

            var roStockOuts = stockOuts.Where(s => s.ROId == ro.Id).ToList();
            decimal partOut = 0m;
            decimal partIn = 0m;
            foreach (var so in roStockOuts)
            {
                foreach (var d in so.Details)
                {
                    var lineFactor = ro.Lines.FirstOrDefault(l => l.Type == LineType.Part && l.PartId == d.PartId)?.Factor ?? 1m;
                    partOut += d.Price * d.Quantity * lineFactor * (1m + d.VAT * 0.01m);
                    if (partCostMap.TryGetValue(d.PartId, out var pc))
                        partIn += pc.Cost * d.Quantity * (1m + pc.VAT * 0.01m);
                }
            }

            const decimal sumCost = 0m;
            var profit = serPrice + partOut - partIn - sumCost;

            return new SerROReportResultRevenueRow(
                "LS-" + ro.Code,
                ro.PlateNo ?? ro.Car?.Plate ?? "",
                ro.CusName ?? ro.Customer?.Name ?? "",
                ro.CustomerRequest ?? "",
                (ro.IntakeAt ?? ro.CreatedAt).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ro.PaidCreatedDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                ro.FinishedAt?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                ro.CreatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                serPrice,
                partOut,
                partIn,
                sumCost,
                profit);
        }).ToList();

        return new(true, 200, "0", null, rows);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDatePaid, string? toDatePaid, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDatePaid, toDatePaid, fromDate, toDate, false, "SearchDL");
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_RO_ReportResult_Revenue = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDatePaid, string? toDatePaid, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDatePaid, toDatePaid, fromDate, toDate, true, "ExportSearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave4Helper.BuildCsv([
            ("Số báo giá", x => x.RONo),
            ("Biển số xe", x => x.PlateNo),
            ("Khách hàng", x => x.CusName),
            ("Nội dung CV", x => x.CusRequest),
            ("Ngày vào xưởng", x => x.CheckInDate),
            ("Ngày thanh toán", x => x.PaidCreatedDate),
            ("Ngày giao xe", x => x.ActualDeliveryDate),
            ("TG-DV", x => x.SerPrice),
            ("PT Xuất", x => x.PartOut),
            ("PT Nhập", x => x.PartIn),
            ("Chi phí", x => x.SumCost),
            ("Lợi nhuận", x => x.Profit)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }

    public async Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDatePaid, string? toDatePaid, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, fromDatePaid, toDatePaid, fromDate, toDate, true, "PrintDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO KẾT QUẢ KINH DOANH",
            dealerCode = TurboBWave4Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            serPriceSum = r.Data!.Sum(x => x.SerPrice),
            partOutSum = r.Data!.Sum(x => x.PartOut),
            partInSum = r.Data!.Sum(x => x.PartIn),
            profitSum = r.Data!.Sum(x => x.Profit),
            lst_Ser_RO_ReportResult_Revenue = r.Data!
        });
    }
}

#endregion

#region 6. SerROStatisticServiceByGroup (SerROStatisticServiceByGroupController.cs — Ser_RO_Statistic_Service_ByGroup)

public record SerROStatisticServiceByGroupRow(
    int ROID,
    string RONO,
    string CheckInDate,
    string SerID,
    decimal Factor,
    decimal Price,
    decimal VAT,
    string SerCode,
    string SerName,
    string PlateNo,
    decimal Amount,
    string GroupRName,
    string Status,
    string StatusName);

public interface ITurboBWave4SerROStatisticServiceByGroupService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isKhongDung, string? isROReject);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isKhongDung, string? isROReject);
    Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isKhongDung, string? isROReject);
}

public class TurboBWave4SerROStatisticServiceByGroupService(AppDbContext db) : ITurboBWave4SerROStatisticServiceByGroupService
{
    private async Task<SerApiResult<List<SerROStatisticServiceByGroupRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isKhongDung, string? isROReject,
        bool requireDates, string actionTag)
    {
        DateTime dtFrom = new(1900, 1, 1);
        DateTime dtTo = new(2100, 1, 1);
        if (requireDates)
        {
            if (!TurboBWave4Helper.TryParseDate(fromDate, out dtFrom))
                return new(false, 400, $"ErrCarSv.Ser_RO_Statistic_Service_ByGroup_{actionTag}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
            if (!TurboBWave4Helper.TryParseDate(toDate, out dtTo))
                return new(false, 400, $"ErrCarSv.Ser_RO_Statistic_Service_ByGroup_{actionTag}_InvalidToDate", "Đến ngày không hợp lệ.", null);
            dtTo = dtTo.Date.AddDays(1).AddTicks(-1);
        }
        else
        {
            if (TurboBWave4Helper.TryParseDate(fromDate, out var f)) dtFrom = f.Date;
            if (TurboBWave4Helper.TryParseDate(toDate, out var t)) dtTo = t.Date.AddDays(1).AddTicks(-1);
        }

        var dc = TurboBWave4Helper.NormalizeDealer(dealerCode);
        var allowed = TurboBWave4Helper.BuildStatisticAllowedStatuses(
            isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isKhongDung, isROReject);

        var roQ = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Lines)
            .Where(r => (r.IntakeAt ?? r.CreatedAt) >= dtFrom && (r.IntakeAt ?? r.CreatedAt) <= dtTo);
        if (TurboBWave4Helper.IsSpecificDealer(dc)) roQ = roQ.Where(r => r.DealerCode == dc);
        if (allowed.Count > 0) roQ = roQ.Where(r => allowed.Contains(r.Status));

        var ros = await roQ.OrderBy(r => r.IntakeAt ?? r.CreatedAt).ThenBy(r => r.Code).ToListAsync();
        var roIds = ros.Select(r => r.Id).ToList();

        var assignments = await db.SerROServiceItemEngineers.AsNoTracking()
            .Where(a => roIds.Contains(a.ROId))
            .ToListAsync();
        var engList = await db.SerEngineers.AsNoTracking().ToListAsync();
        var engMap = engList
            .GroupBy(e => e.EngineerNo)
            .ToDictionary(g => g.Key, g => g.First());
        var grpMap = await db.SerGroupRepairs.AsNoTracking()
            .ToDictionaryAsync(g => g.Id, g => g.GroupRName);

        var rows = new List<SerROStatisticServiceByGroupRow>();
        foreach (var ro in ros)
        {
            var checkIn = (ro.IntakeAt ?? ro.CreatedAt).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var plate = ro.PlateNo ?? ro.Car?.Plate ?? "";
            var stCode = TurboBWave4Helper.RoStatusCode(ro.Status);
            var stName = TurboBWave4Helper.RoStatusTextVi(ro.Status);

            foreach (var l in ro.Lines.Where(x => x.Type == LineType.Labor))
            {
                var amt = l.UnitPrice * l.Factor * (1m + l.VAT * 0.01m);
                var assignList = assignments.Where(a => a.ROId == ro.Id && a.ItemId == l.Id).ToList();
                if (assignList.Count == 0)
                {
                    var gName = l.GroupRName ?? "";
                    rows.Add(new SerROStatisticServiceByGroupRow(
                        ro.Id, "LS-" + ro.Code, checkIn, l.SerId ?? "", l.Factor, l.UnitPrice, l.VAT,
                        l.ItemCode ?? "", l.Name, plate, amt, gName, stCode, stName));
                }
                else
                {
                    var distinctGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var a in assignList)
                    {
                        var gName = a.GroupRName;
                        if (string.IsNullOrWhiteSpace(gName) && engMap.TryGetValue(a.EngineerId, out var eng))
                        {
                            gName = eng.GroupRName;
                            if (string.IsNullOrWhiteSpace(gName) && eng.GroupRID.HasValue && grpMap.TryGetValue(eng.GroupRID.Value, out var gn)) gName = gn;
                        }
                        gName ??= l.GroupRName ?? "";
                        if (distinctGroups.Add(gName))
                        {
                            rows.Add(new SerROStatisticServiceByGroupRow(
                                ro.Id, "LS-" + ro.Code, checkIn, l.SerId ?? "", l.Factor, l.UnitPrice, l.VAT,
                                l.ItemCode ?? "", l.Name, plate, amt, gName, stCode, stName));
                        }
                    }
                }
            }
        }

        return new(true, 200, "0", null, rows.OrderBy(r => r.CheckInDate).ThenBy(r => r.RONO).ToList());
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isKhongDung, string? isROReject)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isKhongDung, isROReject, false, "SearchDL");
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_RO_Statistic_Service_ByGroup = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isKhongDung, string? isROReject)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isKhongDung, isROReject, false, "ExportSearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave4Helper.BuildCsv([
            ("Lệnh", x => x.RONO),
            ("Ngày vào xưởng", x => x.CheckInDate),
            ("Mã CV", x => x.SerCode),
            ("Công việc", x => x.SerName),
            ("Biển số xe", x => x.PlateNo),
            ("Tiền công", x => x.Amount),
            ("Tổ thực hiện", x => x.GroupRName),
            ("Trạng thái", x => x.StatusName)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }

    public async Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isKhongDung, string? isROReject)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isKhongDung, isROReject, true, "PrintDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "THỐNG KÊ CÔNG VIỆC THEO TỔ",
            dealerCode = TurboBWave4Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            amountSum = r.Data!.Sum(x => x.Amount),
            lst_Ser_RO_Statistic_Service_ByGroup = r.Data!
        });
    }
}

#endregion

#region 7. SerROStatisticService (SerROStatisticServiceController.cs — Ser_RO_Statistic_Service)

public record SerROStatisticServiceRow(
    int ROID,
    string RONO,
    string PLATENO,
    string CHECKINDATE,
    string SERCODE,
    string SERNAME,
    decimal Factor,
    decimal Price,
    decimal VAT,
    decimal AMOUNT,
    string STATUS,
    string STATUSNAME);

public interface ITurboBWave4SerROStatisticServiceService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isROReject, string? isKhongDung);
    Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isROReject, string? isKhongDung);
    Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isROReject, string? isKhongDung);
}

public class TurboBWave4SerROStatisticServiceService(AppDbContext db) : ITurboBWave4SerROStatisticServiceService
{
    private async Task<SerApiResult<List<SerROStatisticServiceRow>>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isROReject, string? isKhongDung,
        string actionTag)
    {
        if (!TurboBWave4Helper.TryParseDate(fromDate, out var dtFrom))
            return new(false, 400, $"ErrCarSv.Ser_RO_Statistic_Service_{actionTag}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (!TurboBWave4Helper.TryParseDate(toDate, out var dtTo))
            return new(false, 400, $"ErrCarSv.Ser_RO_Statistic_Service_{actionTag}_InvalidToDate", "Đến ngày không hợp lệ.", null);
        dtTo = dtTo.Date.AddDays(1).AddTicks(-1);

        var dc = TurboBWave4Helper.NormalizeDealer(dealerCode);
        var allowed = TurboBWave4Helper.BuildStatisticAllowedStatuses(
            isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isKhongDung, isROReject);

        var roQ = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Lines)
            .Where(r => (r.IntakeAt ?? r.CreatedAt) >= dtFrom.Date && (r.IntakeAt ?? r.CreatedAt) <= dtTo);
        if (TurboBWave4Helper.IsSpecificDealer(dc)) roQ = roQ.Where(r => r.DealerCode == dc);
        if (allowed.Count > 0) roQ = roQ.Where(r => allowed.Contains(r.Status));

        var ros = await roQ.OrderBy(r => r.Code).ToListAsync();
        var rows = new List<SerROStatisticServiceRow>();
        foreach (var ro in ros)
        {
            var checkIn = (ro.IntakeAt ?? ro.CreatedAt).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var plate = ro.PlateNo ?? ro.Car?.Plate ?? "";
            var stCode = TurboBWave4Helper.RoStatusCode(ro.Status);
            var stName = TurboBWave4Helper.RoStatusTextVi(ro.Status);

            foreach (var l in ro.Lines.Where(x => x.Type == LineType.Labor))
            {
                var amt = l.UnitPrice * l.Factor * (1m + l.VAT * 0.01m);
                rows.Add(new SerROStatisticServiceRow(
                    ro.Id, "LS-" + ro.Code, plate, checkIn, l.ItemCode ?? "", l.Name,
                    l.Factor, l.UnitPrice, l.VAT, amt, stCode, stName));
            }
        }

        return new(true, 200, "0", null, rows.OrderBy(r => r.RONO).ToList());
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isROReject, string? isKhongDung)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isROReject, isKhongDung, "SearchDL");
        return r.Ok ? new(true, 200, "0", null, new { lst_Ser_RO_Statistic_Service = r.Data! }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchDLAsync(string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isROReject, string? isKhongDung)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isROReject, isKhongDung, "ExportSearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave4Helper.BuildCsv([
            ("Lệnh", x => x.RONO),
            ("Biển số xe", x => x.PLATENO),
            ("Ngày vào xưởng", x => x.CHECKINDATE),
            ("Mã công việc", x => x.SERCODE),
            ("Tên công việc", x => x.SERNAME),
            ("Tiền công", x => x.AMOUNT),
            ("Trạng thái", x => x.STATUSNAME)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }

    public async Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isROReject, string? isKhongDung)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isROReject, isKhongDung, "PrintDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            reportTitle = "THỐNG KÊ CÔNG VIỆC",
            dealerCode = TurboBWave4Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            amountSum = r.Data!.Sum(x => x.AMOUNT),
            lst_Ser_RO_Statistic_Service = r.Data!
        });
    }
}

#endregion

#region 8-10. SerROWarrantyReportHTCRLU / HTCRLUU / HTMV (Ser_ROWarrantyReport)

public record SerROWarrantyReportHtcRow(
    int ROWID,
    string ROWNo,
    string DealerCode,
    string DealerName,
    int ROID,
    string RONo,
    string FrameNo,
    string PlateNo,
    string ModelName,
    string WarrantyStatus,
    string WarrantyStatusText,
    string WarrantyRegistrationDate,
    string HTCROWNo,
    decimal TotalAmount,
    string CreatedDate,
    string StartDate,
    string FinishedDate,
    string CusName,
    string CusRequest,
    string CarStatus,
    int Km,
    string ClmRcptNo);

public record SerROWarrantyReportServiceItemDto(
    int ItemID, string SerID, string SerCode, string SerName, decimal Factor, decimal Price, decimal VAT,
    string WarrantyStatus, decimal AmountBeforeVat, string BulletinID, decimal Amount, int ROID,
    string DealerCode, string ROWNo, string HTCROWNo, string FrameNo, string PlateNo, string ModelName);

public record SerROWarrantyReportPartItemDto(
    int ItemID, int PartID, string PartCode, string VieName, decimal Need, decimal Factor, decimal Price,
    string Unit, decimal VAT, string WarrantyStatus, decimal AmountBeforeVat, decimal Amount, int ROID,
    string DealerCode, string ROWNo, string HTCROWNo, string FrameNo, string PlateNo, string ModelName);

public record SerROWarrantyReportTransactionDto(
    int ROWRTransactionID, string ROWNo, int ROWID, string Creator, string CreatedDate, string CurrentStatus, string Note);

internal static class WarrantyReportQueryShared
{
    internal enum VinMode { RluAll, RluuOnly, HtmvRluExceptRluu }

    internal static async Task<List<SerROWarrantyReport>> FetchReportsAsync(
        AppDbContext db, VinMode vinMode, string? dealerCode, string? frameNo, string? plateNo,
        DateTime dtFrom, DateTime? dtTo, int? rowId = null, int? roId = null, string? status = null)
    {
        var dc = TurboBWave4Helper.NormalizeDealer(dealerCode);
        var q = db.SerROWarrantyReports.AsNoTracking()
            .Include(w => w.ServiceItems)
            .Include(w => w.PartItems)
            .Include(w => w.Transactions)
            .Where(w => w.WarrantyStatus == SerWarrantyStatusCode.Accepted
                        && w.CreatedDate >= dtFrom.Date);

        if (dtTo.HasValue) q = q.Where(w => w.CreatedDate <= dtTo.Value);
        if (TurboBWave4Helper.IsSpecificDealer(dc)) q = q.Where(w => w.DealerCode == dc);
        if (rowId.HasValue && rowId.Value > 0) q = q.Where(w => w.Id == rowId.Value);
        if (roId.HasValue && roId.Value > 0) q = q.Where(w => w.ROId == roId.Value);
        if (!string.IsNullOrWhiteSpace(status))
        {
            var stPat = TurboBWave4Helper.LikePattern(status);
            q = q.Where(w => EF.Functions.Like(w.WarrantyStatus, stPat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var fPat = TurboBWave4Helper.LikePattern(frameNo);
            q = q.Where(w => EF.Functions.Like(w.FrameNo ?? "", fPat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pPat = TurboBWave4Helper.LikePattern(plateNo);
            q = q.Where(w => EF.Functions.Like(w.PlateNo ?? "", pPat, "\\"));
        }

        q = vinMode switch
        {
            VinMode.RluAll => q.Where(w => EF.Functions.Like(w.FrameNo ?? "", "RLU%", "\\")),
            VinMode.RluuOnly => q.Where(w => EF.Functions.Like(w.FrameNo ?? "", "RLUU%", "\\")),
            VinMode.HtmvRluExceptRluu => q.Where(w => EF.Functions.Like(w.FrameNo ?? "", "RLU%", "\\") && !EF.Functions.Like(w.FrameNo ?? "", "RLUU%", "\\")),
            _ => q
        };

        return await q.OrderByDescending(w => w.CreatedDate).ThenByDescending(w => w.Id).ToListAsync();
    }

    internal static async Task<List<SerROWarrantyReportHtcRow>> MapRowsAsync(AppDbContext db, List<SerROWarrantyReport> list)
    {
        var dealers = await db.MstDealers.AsNoTracking().ToDictionaryAsync(d => d.DealerCode.ToUpperInvariant(), d => d.DealerName);
        return list.Select(w =>
        {
            var dc = TurboBWave4Helper.NormalizeDealer(w.DealerCode);
            var dName = dealers.TryGetValue(dc, out var dn) ? dn : dc;
            var svcSum = w.ServiceItems.Sum(s => s.Factor * s.Price * (1m + s.VAT / 100m));
            var partSum = w.PartItems.Sum(p => p.Factor * p.Price * p.Quantity * (1m + p.VAT / 100m));
            var totalAmt = (svcSum + partSum) > 0m ? (svcSum + partSum) : w.TotalAmount;
            return new SerROWarrantyReportHtcRow(
                w.Id, w.ROWNo, dc, dName, w.ROId, w.RONo ?? "", w.FrameNo ?? "", w.PlateNo ?? "",
                w.ModelName ?? "", w.WarrantyStatus, SerWarrantyStatusCode.ToTextVi(w.WarrantyStatus),
                w.WarrantyRegistrationDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                w.HTCROWNo ?? "", totalAmt,
                w.CreatedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                w.StartDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                w.FinishedDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                w.CusName ?? "", w.CusRequest, w.CarStatus, w.Km, w.ClmRcptNo ?? "");
        }).ToList();
    }
}

public interface ITurboBWave4SerROWarrantyReportHTCRLUService
{
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? frameNo, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportHQAsync(string? dealerCode, string? frameNo, string? fromDate, string? toDate);
}

public class TurboBWave4SerROWarrantyReportHTCRLUService(AppDbContext db) : ITurboBWave4SerROWarrantyReportHTCRLUService
{
    private async Task<SerApiResult<List<SerROWarrantyReportHtcRow>>> QueryAsync(
        string? dealerCode, string? frameNo, string? fromDate, string? toDate, string actionTag)
    {
        if (!TurboBWave4Helper.TryParseDate(fromDate, out var dtFrom))
            return new(false, 400, $"ErrCarSv.Ser_ROWarrantyReportHTCRLU_{actionTag}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        DateTime? dtTo = TurboBWave4Helper.TryParseDate(toDate, out var parsedTo) ? parsedTo.Date.AddDays(1).AddTicks(-1) : null;

        var list = await WarrantyReportQueryShared.FetchReportsAsync(db, WarrantyReportQueryShared.VinMode.RluAll, dealerCode, frameNo, null, dtFrom, dtTo);
        return new(true, 200, "0", null, await WarrantyReportQueryShared.MapRowsAsync(db, list));
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? frameNo, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, frameNo, fromDate, toDate, "SearchHQ");
        return r.Ok ? new(true, 200, "0", null, r.Data!) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportHQAsync(string? dealerCode, string? frameNo, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, frameNo, fromDate, toDate, "ExportHQ");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave4Helper.BuildCsv([
            ("Số BCBH", x => x.ROWNo),
            ("Số BCBH HTC", x => x.HTCROWNo),
            ("Mã đại lý", x => x.DealerCode),
            ("Tên đại lý", x => x.DealerName),
            ("Số RO", x => x.RONo),
            ("Số khung", x => x.FrameNo),
            ("Biển số", x => x.PlateNo),
            ("Model", x => x.ModelName),
            ("Ngày gửi", x => x.CreatedDate),
            ("Trạng thái", x => x.WarrantyStatusText),
            ("Tổng tiền", x => x.TotalAmount)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }
}

public interface ITurboBWave4SerROWarrantyReportHTCRLUUService
{
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, int? rowId, int? roId, string? fromDate, string? toDate, string? status, string? frameNo, string? plateNo, string? isGetDetail);
    Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, int? rowId, int? roId, string? fromDate, string? toDate, string? status, string? frameNo, string? plateNo, string? isGetDetail);
}

public class TurboBWave4SerROWarrantyReportHTCRLUUService(AppDbContext db) : ITurboBWave4SerROWarrantyReportHTCRLUUService
{
    private async Task<SerApiResult<(
        List<SerROWarrantyReportHtcRow> Reports,
        List<SerROWarrantyReportTransactionDto> Transactions,
        List<SerROWarrantyReportServiceItemDto> ServiceItems,
        List<SerROWarrantyReportPartItemDto> PartItems)>> QueryAsync(
        string? dealerCode, int? rowId, int? roId, string? fromDate, string? toDate, string? status, string? frameNo, string? plateNo, string? isGetDetail)
    {
        if (!TurboBWave4Helper.TryParseDate(fromDate, out var dtFrom))
            return new(false, 400, "ErrCarSv.Ser_InvReportPartTopVariationPrice_ExportSearchDL_InvalidFromDate", "Từ ngày không hợp lệ.", default);
        DateTime? dtTo = TurboBWave4Helper.TryParseDate(toDate, out var parsedTo) ? parsedTo.Date.AddDays(1).AddTicks(-1) : null;

        var list = await WarrantyReportQueryShared.FetchReportsAsync(
            db, WarrantyReportQueryShared.VinMode.RluuOnly, dealerCode, frameNo, plateNo, dtFrom, dtTo, rowId, roId, status);
        var rows = await WarrantyReportQueryShared.MapRowsAsync(db, list);

        var txs = list.SelectMany(w => w.Transactions
                .Where(t => t.CurrentStatus != SerWarrantyStatusCode.Pending)
                .Select(t => new SerROWarrantyReportTransactionDto(
                    t.Id, w.ROWNo, w.Id, t.Creator ?? "", t.CreatedDate.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                    t.CurrentStatus, t.Note ?? "")))
            .ToList();

        var includeDetail = string.IsNullOrWhiteSpace(isGetDetail) || TurboBWave4Helper.Flag2Bool(isGetDetail);
        var svcItems = new List<SerROWarrantyReportServiceItemDto>();
        var partItems = new List<SerROWarrantyReportPartItemDto>();
        if (includeDetail)
        {
            foreach (var w in list)
            {
                foreach (var s in w.ServiceItems)
                {
                    var before = s.Factor * s.Price;
                    var amt = s.VAT == 0m ? before : before * (1m + s.VAT / 100m);
                    svcItems.Add(new SerROWarrantyReportServiceItemDto(
                        s.Id, s.SerId, s.SerCode ?? "", s.SerName ?? "", s.Factor, s.Price, s.VAT,
                        s.WarrantyStatus, before, s.BulletinID ?? "", amt, w.ROId,
                        w.DealerCode ?? "", w.ROWNo, w.HTCROWNo ?? "", w.FrameNo ?? "", w.PlateNo ?? "", w.ModelName ?? ""));
                }
                foreach (var p in w.PartItems)
                {
                    var before = p.Factor * p.Price * p.Quantity;
                    var amt = p.VAT == 0m ? before : before * (1m + p.VAT / 100m);
                    partItems.Add(new SerROWarrantyReportPartItemDto(
                        p.Id, p.PartId, p.PartCode ?? "", p.VieName ?? "", p.Quantity, p.Factor, p.Price,
                        p.Unit ?? "", p.VAT, p.WarrantyStatus, before, amt, w.ROId,
                        w.DealerCode ?? "", w.ROWNo, w.HTCROWNo ?? "", w.FrameNo ?? "", w.PlateNo ?? "", w.ModelName ?? ""));
                }
            }
        }

        return new(true, 200, "0", null, (rows, txs, svcItems, partItems));
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, int? rowId, int? roId, string? fromDate, string? toDate, string? status, string? frameNo, string? plateNo, string? isGetDetail)
    {
        var r = await QueryAsync(dealerCode, rowId, roId, fromDate, toDate, status, frameNo, plateNo, isGetDetail);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", null, new
        {
            lst_Ser_ROWarrantyReport = r.Data.Reports,
            lst_Ser_ROWarrantyReportTransaction = r.Data.Transactions,
            lst_Ser_ROWarrantyReportServiceItems = r.Data.ServiceItems,
            lst_Ser_ROWarrantyReportPartItems = r.Data.PartItems
        });
    }

    public async Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, int? rowId, int? roId, string? fromDate, string? toDate, string? status, string? frameNo, string? plateNo, string? isGetDetail)
    {
        var r = await QueryAsync(dealerCode, rowId, roId, fromDate, toDate, status, frameNo, plateNo, isGetDetail);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave4Helper.BuildCsv([
            ("Số RO", x => x.RONo),
            ("Số báo cáo BH - NPP", x => x.HTCROWNo),
            ("Mã đại lý", x => x.DealerCode),
            ("Tên đại lý", x => x.DealerName),
            ("Số khung", x => x.FrameNo),
            ("Biển số xe", x => x.PlateNo),
            ("Ngày đăng ký BH", x => x.WarrantyRegistrationDate),
            ("Số km", x => x.Km),
            ("Tổng tiền", x => x.TotalAmount),
            ("Trạng thái", x => x.WarrantyStatusText)
        ], r.Data.Reports);
        return new(true, 200, "0", null, csv);
    }
}

public interface ITurboBWave4SerROWarrantyReportHTMVService
{
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? frameNo, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportHQAsync(string? dealerCode, string? frameNo, string? fromDate, string? toDate);
}

public class TurboBWave4SerROWarrantyReportHTMVService(AppDbContext db) : ITurboBWave4SerROWarrantyReportHTMVService
{
    private async Task<SerApiResult<List<SerROWarrantyReportHtcRow>>> QueryAsync(
        string? dealerCode, string? frameNo, string? fromDate, string? toDate, string actionTag)
    {
        if (!TurboBWave4Helper.TryParseDate(fromDate, out var dtFrom))
            return new(false, 400, $"ErrCarSv.Ser_ROWarrantyReportHTMV_{actionTag}_InvalidFromDate", "Từ ngày không hợp lệ.", null);

        DateTime? dtTo = null;
        if (!string.IsNullOrWhiteSpace(toDate) && TurboBWave4Helper.TryParseDate(toDate, out var parsedTo))
        {
            if (parsedTo.Date < dtFrom.Date)
                return new(false, 400, $"ErrCarSv.Ser_ROWarrantyReportHTMV_{actionTag}_Fromdatecannotbelessthanarrivaldate", "Đến ngày không được nhỏ hơn Từ ngày.", null);
            dtTo = parsedTo.Date.AddDays(1).AddTicks(-1);
        }

        var list = await WarrantyReportQueryShared.FetchReportsAsync(db, WarrantyReportQueryShared.VinMode.HtmvRluExceptRluu, dealerCode, frameNo, null, dtFrom, dtTo);
        return new(true, 200, "0", null, await WarrantyReportQueryShared.MapRowsAsync(db, list));
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? frameNo, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, frameNo, fromDate, toDate, "SearchHQ");
        return r.Ok ? new(true, 200, "0", null, r.Data!) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportHQAsync(string? dealerCode, string? frameNo, string? fromDate, string? toDate)
    {
        var r = await QueryAsync(dealerCode, frameNo, fromDate, toDate, "ExportHQ");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var csv = TurboBWave4Helper.BuildCsv([
            ("Số BCBH", x => x.ROWNo),
            ("Số BCBH HTC", x => x.HTCROWNo),
            ("Mã đại lý", x => x.DealerCode),
            ("Tên đại lý", x => x.DealerName),
            ("Số RO", x => x.RONo),
            ("Số khung", x => x.FrameNo),
            ("Biển số", x => x.PlateNo),
            ("Model", x => x.ModelName),
            ("Ngày gửi", x => x.CreatedDate),
            ("Trạng thái", x => x.WarrantyStatusText),
            ("Tổng tiền", x => x.TotalAmount)
        ], r.Data!);
        return new(true, 200, "0", null, csv);
    }
}

#endregion

#region 11. ServiceStatus (ServiceStatusController.cs — ServiceStatus)

public record ServiceStatusRow(
    string RORONo,
    string RONo,
    int ROID,
    string PlateNo,
    string CusName,
    string ColorCode,
    string TrademarkNameModel,
    string Creator,
    string CreatorName,
    string CheckInDate,
    string PlanedDeliveryDate,
    string PaidCreatedDate,
    string CheckEndDate,
    string Status,
    string StatusName,
    string CusRequest);

public interface ITurboBWave4ServiceStatusService
{
    Task<SerApiResult<object>> SearchAsync(
        string? dealerCode, string? flagChoSua, string? flagDangSua, string? flagRepaired, string? flagCheckEnd,
        string? flagPaid, string? flagFinished, string? flagReject, string? flagKhongDung,
        int pageIndex, int pageSize);
}

public class TurboBWave4ServiceStatusService(AppDbContext db) : ITurboBWave4ServiceStatusService
{
    public async Task<SerApiResult<object>> SearchAsync(
        string? dealerCode, string? flagChoSua, string? flagDangSua, string? flagRepaired, string? flagCheckEnd,
        string? flagPaid, string? flagFinished, string? flagReject, string? flagKhongDung,
        int pageIndex, int pageSize)
    {
        if (pageIndex < 0) pageIndex = 0;
        if (pageSize <= 0) pageSize = 10;

        var dc = TurboBWave4Helper.NormalizeDealer(dealerCode);
        var allowed = TurboBWave4Helper.BuildStatisticAllowedStatuses(
            flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagKhongDung, flagReject);

        var q = db.ROs.AsNoTracking().Include(r => r.Car).Include(r => r.Customer).AsQueryable();
        if (TurboBWave4Helper.IsSpecificDealer(dc)) q = q.Where(r => r.DealerCode == dc);
        if (allowed.Count > 0) q = q.Where(r => allowed.Contains(r.Status));

        var total = await q.CountAsync();
        var ros = await q.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var usersList = await db.SysUsers.AsNoTracking().ToListAsync();
        var users = usersList
            .GroupBy(u => (u.SUDealerCode ?? "") + "|" + u.UserCode)
            .ToDictionary(g => g.Key, g => g.First().UserName);

        var rows = ros.Select(ro =>
        {
            var uKey = (ro.DealerCode ?? "") + "|" + ro.CreatedBy;
            var creatorName = users.TryGetValue(uKey, out var un) ? un : ro.CreatedBy;
            var tm = ro.TradeMarkName ?? ro.Car?.TradeMarkName ?? ro.TradeMarkCode ?? ro.Car?.TradeMarkCode ?? "";
            var md = ro.ModelName ?? ro.Car?.Model ?? "";
            var tmModel = string.IsNullOrWhiteSpace(tm) ? md : (string.IsNullOrWhiteSpace(md) ? tm : $"{tm} - {md}");
            return new ServiceStatusRow(
                "BG-" + ro.Code,
                ro.Code,
                ro.Id,
                ro.PlateNo ?? ro.Car?.Plate ?? "",
                ro.CusName ?? ro.Customer?.Name ?? "",
                ro.ColorCode ?? ro.Car?.Color ?? "",
                tmModel,
                ro.CreatedBy,
                creatorName,
                (ro.IntakeAt ?? ro.CreatedAt).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                ro.ExpectedDelivery?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "",
                ro.PaidCreatedDate?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "",
                ro.CheckEndDate?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "",
                TurboBWave4Helper.RoStatusCode(ro.Status),
                TurboBWave4Helper.RoStatusTextVi(ro.Status),
                ro.CustomerRequest ?? "");
        }).ToList();

        var pageCount = total == 0 ? 0 : (int)Math.Ceiling((double)total / pageSize);
        return new(true, 200, "0", null, new { PageIndex = pageIndex, PageSize = pageSize, ItemCount = total, PageCount = pageCount, DataList = rows });
    }
}

#endregion

#region 12. SerWarrantyAcceptRpt (SerWarrantyAcceptRptController.cs — SerWarrantyAcceptRpt)

public record SerWarrantyAcceptRptRow(
    int ROWID,
    string RONo,
    string FrameNo,
    string ItemCode,
    string ItemName,
    string PartCode,
    string VieName,
    decimal Quantity,
    string SerCode,
    string SerName,
    decimal StdManHour,
    decimal ServicePrice,
    decimal PartPrice,
    decimal TotalAmount,
    string DealerCode,
    string DealerName,
    string HTCROWNo,
    string PlateNo,
    string WarrantyRegistrationDate,
    string WarrantyStatusText,
    string ROWNo,
    string StartDate,
    string FinishedDate,
    string CusRequest,
    string CreatedDate,
    string ErrorCodeCD,
    string ErrorCodePN,
    string CarStatus,
    int Km,
    string ApprovedDate,
    string PartCodeError,
    string PartNameError,
    string ClmRcptNo);

public record SerWarrantyAcceptRptDetailRow(
    string RONo,
    string FrameNo,
    string ItemType,
    decimal VAT,
    string ItemCode,
    string ItemName,
    decimal ServicePrice,
    decimal PartPrice,
    decimal TotalPrice,
    string RankType);

public interface ITurboBWave4SerWarrantyAcceptRptService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportHQAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportAllDetailDLAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportAllDetailHQAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> PrintHQAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> PrintDtlHQAsync(string? dealerCode, string? fromDate, string? toDate);
}

public class TurboBWave4SerWarrantyAcceptRptService(AppDbContext db) : ITurboBWave4SerWarrantyAcceptRptService
{
    private async Task<SerApiResult<List<SerROWarrantyReport>>> FetchAcceptedAsync(
        string? dealerCode, string? fromDate, string? toDate, string actionTag)
    {
        if (!TurboBWave4Helper.TryParseDate(fromDate, out var dtFrom))
            return new(false, 400, $"ErrCarSv.SerWarrantyAcceptRpt_{actionTag}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (!TurboBWave4Helper.TryParseDate(toDate, out var dtTo))
            return new(false, 400, $"ErrCarSv.SerWarrantyAcceptRpt_{actionTag}_InvalidToDate", "Đến ngày không hợp lệ.", null);
        dtTo = dtTo.Date.AddDays(1).AddTicks(-1);

        var dc = TurboBWave4Helper.NormalizeDealer(dealerCode);
        var q = db.SerROWarrantyReports.AsNoTracking()
            .Include(w => w.ServiceItems)
            .Include(w => w.PartItems)
            .Where(w => w.WarrantyStatus == SerWarrantyStatusCode.Accepted
                        && w.ApprovedDate != null
                        && w.ApprovedDate >= dtFrom.Date
                        && w.ApprovedDate <= dtTo);
        if (TurboBWave4Helper.IsSpecificDealer(dc)) q = q.Where(w => w.DealerCode == dc);

        return new(true, 200, "0", null, await q.OrderBy(w => w.RONo).ThenBy(w => w.Id).ToListAsync());
    }

    private async Task<List<SerWarrantyAcceptRptRow>> MapSummaryAsync(List<SerROWarrantyReport> reports)
    {
        var dealers = await db.MstDealers.AsNoTracking().ToDictionaryAsync(d => d.DealerCode.ToUpperInvariant(), d => d.DealerName);
        return reports.Select(w =>
        {
            var svcPrice = w.ServiceItems.Sum(s => s.Factor * s.Price * (1m + s.VAT * 0.01m));
            var partPrice = w.PartItems.Sum(p => p.Factor * p.Price * p.Quantity * (1m + p.VAT * 0.01m));
            var totalAmt = Math.Round(svcPrice + partPrice, 0, MidpointRounding.AwayFromZero);

            var mainSvc = w.ServiceItems.FirstOrDefault(s => s.ROWSerType == SerROWSerTypeCode.CVC) ?? w.ServiceItems.FirstOrDefault();
            var mainPart = w.PartItems.FirstOrDefault(p => p.ROWPartType == SerROWPartTypeCode.PTC) ?? w.PartItems.FirstOrDefault();
            var itemCode = mainPart?.PartCode ?? mainSvc?.SerCode ?? "";
            var itemName = TurboBWave4Helper.CapitalizeFirst(mainPart?.VieName ?? mainSvc?.SerName ?? "");

            var dc = TurboBWave4Helper.NormalizeDealer(w.DealerCode);
            var dName = dealers.TryGetValue(dc, out var dn) ? dn : dc;

            return new SerWarrantyAcceptRptRow(
                w.Id, w.RONo ?? "", w.FrameNo ?? "", itemCode, itemName,
                mainPart?.PartCode ?? "", mainPart?.VieName ?? "", mainPart?.Quantity ?? 0m,
                mainSvc?.SerCode ?? "", mainSvc?.SerName ?? "", mainSvc?.StdManHour ?? 0m,
                svcPrice, partPrice, totalAmt, dc, dName, w.HTCROWNo ?? "", w.PlateNo ?? "",
                w.WarrantyRegistrationDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                SerWarrantyStatusCode.ToTextVi(w.WarrantyStatus),
                w.ROWNo,
                w.StartDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                w.FinishedDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                w.CusRequest,
                w.CreatedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                w.ErrorCodeCD, w.ErrorCodePN, w.CarStatus, w.Km,
                w.ApprovedDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                w.PartCodeError ?? "", w.PartNameError ?? "", w.ClmRcptNo ?? "");
        }).ToList();
    }

    private static List<SerWarrantyAcceptRptDetailRow> MapDetail(List<SerROWarrantyReport> reports)
    {
        var items = new List<(string RONo, int ItemIndex, string RankType, SerWarrantyAcceptRptDetailRow Row)>();
        foreach (var w in reports)
        {
            foreach (var s in w.ServiceItems)
            {
                var rank = s.ROWSerType switch { "CVC" => "1", "CVPSN" => "2", _ => "3" };
                var sp = s.Factor * s.Price * (1m + s.VAT * 0.01m);
                items.Add((w.RONo ?? "", 2, rank, new SerWarrantyAcceptRptDetailRow(
                    w.RONo ?? "", w.FrameNo ?? "", "Công", s.VAT, s.SerCode ?? "", s.SerName ?? "", sp, 0m, sp, rank)));
            }
            foreach (var p in w.PartItems)
            {
                var rank = p.ROWPartType switch { "PTC" => "1", "PTTT" => "2", "VTP" => "3", _ => "4" };
                var pp = p.Factor * p.Price * p.Quantity * (1m + p.VAT * 0.01m);
                items.Add((w.RONo ?? "", 1, rank, new SerWarrantyAcceptRptDetailRow(
                    w.RONo ?? "", w.FrameNo ?? "", "Phụ tùng", p.VAT, p.PartCode ?? "", p.VieName ?? "", 0m, pp, pp, rank)));
            }
        }
        return items.OrderBy(x => x.RONo).ThenByDescending(x => x.ItemIndex).ThenBy(x => x.RankType).Select(x => x.Row).ToList();
    }

    private static string BuildSummaryCsv(List<SerWarrantyAcceptRptRow> rows)
        => TurboBWave4Helper.BuildCsv([
            ("Mã đại lý", x => x.DealerCode),
            ("Tên đại lý", x => x.DealerName),
            ("Số RO", x => x.RONo),
            ("Số BCBH", x => x.ROWNo),
            ("Số BCBH HTC", x => x.HTCROWNo),
            ("VIN", x => x.FrameNo),
            ("Biển số", x => x.PlateNo),
            ("Mã PT/CV", x => x.ItemCode),
            ("Tên PT/CV", x => x.ItemName),
            ("Tiền dịch vụ", x => x.ServicePrice),
            ("Tiền phụ tùng", x => x.PartPrice),
            ("Tổng tiền", x => x.TotalAmount),
            ("Ngày chấp thuận BH", x => x.ApprovedDate)
        ], rows);

    private static string BuildDetailCsv(List<SerWarrantyAcceptRptDetailRow> rows)
        => TurboBWave4Helper.BuildCsv([
            ("Số RO", x => x.RONo),
            ("VIN", x => x.FrameNo),
            ("Loại", x => x.ItemType),
            ("VAT", x => x.VAT),
            ("Mã", x => x.ItemCode),
            ("Tên", x => x.ItemName),
            ("Tiền dịch vụ", x => x.ServicePrice),
            ("Tiền phụ tùng", x => x.PartPrice),
            ("Tổng tiền", x => x.TotalPrice)
        ], rows);

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await FetchAcceptedAsync(dealerCode, fromDate, toDate, "SearchDL");
        return r.Ok ? new(true, 200, "0", null, await MapSummaryAsync(r.Data!)) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await FetchAcceptedAsync(dealerCode, fromDate, toDate, "SearchHQ");
        return r.Ok ? new(true, 200, "0", null, await MapSummaryAsync(r.Data!)) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await FetchAcceptedAsync(dealerCode, fromDate, toDate, "ExportDL");
        return r.Ok ? new(true, 200, "0", null, BuildSummaryCsv(await MapSummaryAsync(r.Data!))) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportHQAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await FetchAcceptedAsync(dealerCode, fromDate, toDate, "ExportHQ");
        return r.Ok ? new(true, 200, "0", null, BuildSummaryCsv(await MapSummaryAsync(r.Data!))) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportAllDetailDLAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await FetchAcceptedAsync(dealerCode, fromDate, toDate, "ExportAllDetailDL");
        return r.Ok ? new(true, 200, "0", null, BuildDetailCsv(MapDetail(r.Data!))) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportAllDetailHQAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await FetchAcceptedAsync(dealerCode, fromDate, toDate, "ExportAllDetailHQ");
        return r.Ok ? new(true, 200, "0", null, BuildDetailCsv(MapDetail(r.Data!))) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<object>> PrintHQAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await FetchAcceptedAsync(dealerCode, fromDate, toDate, "PrintHQ");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var rows = await MapSummaryAsync(r.Data!);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO CHẤP THUẬN BẢO HÀNH",
            dealerCode = TurboBWave4Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            totalAmount = rows.Sum(x => x.TotalAmount),
            lst_SerWarrantyAcceptRpt = rows
        });
    }

    public async Task<SerApiResult<object>> PrintDtlHQAsync(string? dealerCode, string? fromDate, string? toDate)
    {
        var r = await FetchAcceptedAsync(dealerCode, fromDate, toDate, "PrintDtlHQ");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var rows = MapDetail(r.Data!);
        return new(true, 200, "0", null, new
        {
            reportTitle = "BÁO CÁO CHẤP THUẬN BẢO HÀNH CHI TIẾT",
            dealerCode = TurboBWave4Helper.NormalizeDealer(dealerCode),
            fromDate,
            toDate,
            totalAmount = rows.Sum(x => x.TotalPrice),
            lst_SerWarrantyAcceptRpt_GetAll = rows
        });
    }
}

#endregion

#region 13. StatusServiceAdmin (StatusServiceAdminController.cs — StatusServiceAdmin)

public record StatusServiceAdminRow(
    int ROID,
    string RONo,
    string TrademarkNameModel,
    string PlateNo,
    string StatusNew,
    string PlanedDeliveryDate);

public interface ITurboBWave4StatusServiceAdminService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, int pageIndex, int pageSize);
}

public class TurboBWave4StatusServiceAdminService(AppDbContext db) : ITurboBWave4StatusServiceAdminService
{
    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, int pageIndex, int pageSize)
    {
        if (pageIndex < 0) pageIndex = 0;
        if (pageSize <= 0) pageSize = 10;

        var dc = TurboBWave4Helper.NormalizeDealer(dealerCode);
        var dtMin = DateTime.Today;
        var dtMax = DateTime.Today.AddDays(1).AddTicks(-1);

        var q = db.ROs.AsNoTracking().Include(r => r.Car)
            .Where(r => r.ExpectedDelivery != null
                        && r.ExpectedDelivery >= dtMin && r.ExpectedDelivery <= dtMax
                        && (r.Status == ROStatus.InGarage || r.Status == ROStatus.Repaired || r.Status == ROStatus.CheckEnd || r.Status == ROStatus.Paid));
        if (TurboBWave4Helper.IsSpecificDealer(dc)) q = q.Where(r => r.DealerCode == dc);

        var total = await q.CountAsync();
        var ros = await q.OrderBy(r => r.ExpectedDelivery).ThenBy(r => r.Id)
            .Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();

        var rows = ros.Select(ro =>
        {
            string statusNew;
            if (ro.FlagPause == "1")
                statusNew = ro.Status == ROStatus.InGarage ? "Đang sửa chữa" : "Chờ giao xe";
            else
                statusNew = "Tạm dừng";

            var tm = ro.TradeMarkName ?? ro.Car?.TradeMarkName ?? ro.TradeMarkCode ?? ro.Car?.TradeMarkCode ?? "";
            var md = ro.ModelName ?? ro.Car?.Model ?? "";
            var tmModel = string.IsNullOrWhiteSpace(tm) ? md : (string.IsNullOrWhiteSpace(md) ? tm : $"{tm} - {md}");
            return new StatusServiceAdminRow(
                ro.Id,
                ro.Code,
                tmModel,
                ro.PlateNo ?? ro.Car?.Plate ?? "",
                statusNew,
                ro.ExpectedDelivery?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "");
        }).ToList();

        var pageCount = total == 0 ? 0 : (int)Math.Ceiling((double)total / pageSize);
        return new(true, 200, "0", null, new { PageIndex = pageIndex, PageSize = pageSize, ItemCount = total, PageCount = pageCount, DataList = rows });
    }
}

#endregion

#region 14. TotalStockRepairOrder (TotalStockRepairOrderController.cs — Total_Stock_Repair_Order)

public record TotalStockRepairOrderRow(
    string PlateNo,
    string RORONO,
    string RONo,
    int ROID,
    string ColorCode,
    string TrademarkNameModel,
    string Assistant,
    string CheckInDate,
    string PlanedDeliveryDate,
    string StatusName,
    string CusRequest);

public record TotalStockRepairOrderPrintPartRow(
    string PartCode,
    string VieName,
    string Unit,
    decimal Quantity,
    decimal Price,
    decimal VAT,
    decimal Amount);

public interface ITurboBWave4TotalStockRepairOrderService
{
    Task<SerApiResult<object>> SearchAsync(
        string? dealerCode, string? checkInDateFrom, string? checkInDateTo,
        string? flagChoSua, string? flagDangSua, string? flagRepaired,
        string? flagCheckEnd, string? flagFinished, string? flagReject,
        int pageIndex, int pageSize);
    Task<SerApiResult<object>> PrintAsync(string? dealerCode, string? roId, string actionTag);
}

public class TurboBWave4TotalStockRepairOrderService(AppDbContext db) : ITurboBWave4TotalStockRepairOrderService
{
    public async Task<SerApiResult<object>> SearchAsync(
        string? dealerCode, string? checkInDateFrom, string? checkInDateTo,
        string? flagChoSua, string? flagDangSua, string? flagRepaired,
        string? flagCheckEnd, string? flagFinished, string? flagReject,
        int pageIndex, int pageSize)
    {
        if (pageIndex < 0) pageIndex = 0;
        if (pageSize <= 0) pageSize = 10;

        var dc = TurboBWave4Helper.NormalizeDealer(dealerCode);
        var allowed = new HashSet<ROStatus>();
        if (TurboBWave4Helper.Flag2Bool(flagChoSua)) { allowed.Add(ROStatus.Created); allowed.Add(ROStatus.Printed); allowed.Add(ROStatus.HasRO); }
        if (TurboBWave4Helper.Flag2Bool(flagDangSua)) allowed.Add(ROStatus.InGarage);
        if (TurboBWave4Helper.Flag2Bool(flagRepaired)) { allowed.Add(ROStatus.Repaired); allowed.Add(ROStatus.Paid); }
        if (TurboBWave4Helper.Flag2Bool(flagCheckEnd)) allowed.Add(ROStatus.CheckEnd);
        if (TurboBWave4Helper.Flag2Bool(flagFinished)) allowed.Add(ROStatus.Finished);
        if (TurboBWave4Helper.Flag2Bool(flagReject)) { allowed.Add(ROStatus.Wait4Part); allowed.Add(ROStatus.HasPart); allowed.Add(ROStatus.NotResponding); }

        var q = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Where(r => r.Lines.Any(l => l.Type == LineType.Part));
        if (TurboBWave4Helper.IsSpecificDealer(dc)) q = q.Where(r => r.DealerCode == dc);
        if (allowed.Count > 0) q = q.Where(r => allowed.Contains(r.Status));
        if (TurboBWave4Helper.TryParseDate(checkInDateFrom, out var dtFrom))
            q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) >= dtFrom.Date);
        if (TurboBWave4Helper.TryParseDate(checkInDateTo, out var dtTo))
            q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) <= dtTo.Date.AddDays(1).AddTicks(-1));

        var total = await q.CountAsync();
        var ros = await q.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var rows = ros.Select(ro =>
        {
            var tm = ro.TradeMarkName ?? ro.Car?.TradeMarkName ?? ro.TradeMarkCode ?? ro.Car?.TradeMarkCode ?? "";
            var md = ro.ModelName ?? ro.Car?.Model ?? "";
            var tmModel = string.IsNullOrWhiteSpace(tm) ? md : (string.IsNullOrWhiteSpace(md) ? tm : $"{tm} - {md}");
            return new TotalStockRepairOrderRow(
                ro.PlateNo ?? ro.Car?.Plate ?? "",
                "BG-" + ro.Code,
                ro.Code,
                ro.Id,
                ro.ColorCode ?? ro.Car?.Color ?? "",
                tmModel,
                ro.ServiceAdvisor ?? ro.CreatedBy,
                (ro.IntakeAt ?? ro.CreatedAt).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ro.ExpectedDelivery?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                TurboBWave4Helper.RoStatusTextVi(ro.Status),
                ro.CustomerRequest ?? "");
        }).ToList();

        var pageCount = total == 0 ? 0 : (int)Math.Ceiling((double)total / pageSize);
        return new(true, 200, "0", null, new { PageIndex = pageIndex, PageSize = pageSize, ItemCount = total, PageCount = pageCount, DataList = rows });
    }

    public async Task<SerApiResult<object>> PrintAsync(string? dealerCode, string? roId, string actionTag)
    {
        if (string.IsNullOrWhiteSpace(roId) || !int.TryParse(roId.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) || id <= 0)
            return new(false, 400, $"ErridNCarService.TotalStockRepairOrder_{actionTag}_ROIDEmpty", "ROID không được để trống.", null);

        var dc = TurboBWave4Helper.NormalizeDealer(dealerCode);
        var q = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .Where(r => r.Id == id);
        if (TurboBWave4Helper.IsSpecificDealer(dc)) q = q.Where(r => r.DealerCode == dc);

        var ro = await q.FirstOrDefaultAsync();
        if (ro == null)
            return new(false, 404, $"ErridNCarService.TotalStockRepairOrder_{actionTag}_ROIDNotFound", $"Không tìm thấy RO ID={id}.", null);

        var parts = ro.Lines.Where(l => l.Type == LineType.Part)
            .Select(l => new TotalStockRepairOrderPrintPartRow(
                l.ItemCode ?? "", l.Name, l.Unit ?? "cái", l.Quantity, l.UnitPrice, l.VAT,
                l.Quantity * l.UnitPrice * l.Factor * (1m + l.VAT * 0.01m)))
            .ToList();

        return new(true, 200, "0", null, new
        {
            reportTitle = "TỔNG HỢP XUẤT THEO LỆNH SỬA CHỮA",
            roId = ro.Id,
            roNo = "LS-" + ro.Code,
            cusName = ro.CusName ?? ro.Customer?.Name ?? "",
            cusAddress = ro.CusAddress ?? ro.Customer?.Address ?? "",
            cusTel = ro.CusTel ?? ro.Customer?.Phone ?? "",
            plateNo = ro.PlateNo ?? ro.Car?.Plate ?? "",
            modelName = ro.ModelName ?? ro.Car?.Model ?? "",
            frameNo = ro.FrameNo ?? ro.Car?.Vin ?? "",
            totalAmount = parts.Sum(p => p.Amount),
            ser_Part = parts
        });
    }
}

#endregion
