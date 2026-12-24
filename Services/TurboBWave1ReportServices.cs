using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public static class TurboBWave1ServiceCollectionExtensions
{
    /// <summary>Đăng ký DI cho 14 service Báo cáo / Thống kê Turbo-B Wave 1.</summary>
    public static IServiceCollection AddTurboBWave1Reports(this IServiceCollection services)
    {
        services.AddScoped<ITurboBWave1DashboardService, TurboBWave1DashboardService>();
        services.AddScoped<ITurboBWave1ReportKPIService, TurboBWave1ReportKPIService>();
        services.AddScoped<ITurboBWave1ReportROByDateService, TurboBWave1ReportROByDateService>();
        services.AddScoped<ITurboBWave1RptAbilitySupplyPartsService, TurboBWave1RptAbilitySupplyPartsService>();
        services.AddScoped<ITurboBWave1RptCorrectRepairRateService, TurboBWave1RptCorrectRepairRateService>();
        services.AddScoped<ITurboBWave1RptChartBaoHanhByAreaService, TurboBWave1RptChartBaoHanhByAreaService>();
        services.AddScoped<ITurboBWave1RptChartBaoHanhByDealerService, TurboBWave1RptChartBaoHanhByDealerService>();
        services.AddScoped<ITurboBWave1RptChartBaoHanhByModelBService, TurboBWave1RptChartBaoHanhByModelBService>();
        services.AddScoped<ITurboBWave1RptChartBaoHanhByMonthService, TurboBWave1RptChartBaoHanhByMonthService>();
        services.AddScoped<ITurboBWave1RptChiTieuDaiLyService, TurboBWave1RptChiTieuDaiLyService>();
        services.AddScoped<ITurboBWave1RptDealerNetPricePartService, TurboBWave1RptDealerNetPricePartService>();
        services.AddScoped<ITurboBWave1RptPartsOrderDetailService, TurboBWave1RptPartsOrderDetailService>();
        services.AddScoped<ITurboBWave1RptDMSClaimService, TurboBWave1RptDMSClaimService>();
        services.AddScoped<ITurboBWave1RptThongKeBaoHanhTheoModelService, TurboBWave1RptThongKeBaoHanhTheoModelService>();
        return services;
    }
}

internal static class TurboBWave1Helper
{
    internal static string NormalizeDealer(string? dealerCode)
        => string.IsNullOrWhiteSpace(dealerCode) ? "" : dealerCode.Trim().ToUpperInvariant();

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

    internal static bool TryParseMonth(string? raw, out DateTime monthStart)
    {
        monthStart = default;
        if (!TryParseDate(raw, out var dt)) return false;
        monthStart = new DateTime(dt.Year, dt.Month, 1);
        return true;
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

    internal static decimal WarrantyTotal(SerROWarrantyReport r)
    {
        if (r.TotalAmount > 0) return r.TotalAmount;
        var svcAmt = r.ServiceItems.Sum(s => s.Amount);
        var prtAmt = r.PartItems.Sum(p => p.Amount);
        return svcAmt + prtAmt;
    }
}

#region 1. Dashboard (DashboardController.cs — Dashboard & Dashboard_Month)

public interface ITurboBWave1DashboardService
{
    Task<SerApiResult<object>> GetDLAsync(string? dealerCode);
}

public class TurboBWave1DashboardService(AppDbContext db) : ITurboBWave1DashboardService
{
    public async Task<SerApiResult<object>> GetDLAsync(string? dealerCode)
    {
        var dc = TurboBWave1Helper.NormalizeDealer(dealerCode);
        var now = DateTime.Now;
        var todayStart = now.Date;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var qStartMonth = ((now.Month - 1) / 3) * 3 + 1;
        var quarterStart = new DateTime(now.Year, qStartMonth, 1);
        var yearStart = new DateTime(now.Year, 1, 1);

        // Mọi kỳ trên bảng đều nằm trong năm nay.
        var nextYear = yearStart.AddYears(1);
        var roQuery = db.ROs.AsNoTracking();
        var quoteQuery = db.SerInvQuotes.AsNoTracking().Include(q => q.Items).Where(q => q.CreatedDate >= yearStart && q.CreatedDate < nextYear);
        var soQuery = db.SerInvStockOuts.AsNoTracking().AsQueryable();
        var targetQuery = db.MstDealerTargetDetails.AsNoTracking().AsQueryable();

        if (!string.IsNullOrEmpty(dc))
        {
            roQuery = roQuery.Where(x => x.DealerCode == dc);
            quoteQuery = quoteQuery.Where(x => x.DealerCode == dc);
            soQuery = soQuery.Where(x => x.DealerCode == dc);
            targetQuery = targetQuery.Where(x => x.DealerCode == dc);
        }

        var created = await roQuery
            .Where(r => r.CreatedAt >= yearStart && r.CreatedAt < nextYear && r.Status != ROStatus.Wait4Part && r.Status != ROStatus.HasPart && r.Status != ROStatus.NotResponding && r.Status != ROStatus.Rejected)
            .GroupBy(r => r.CreatedAt.Date).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync();
        var money = await roQuery.RevenueByDayAsync(yearStart, nextYear);
        var delivered = await roQuery.DeliveredByDayAsync(yearStart, nextYear);
        var quotes = await quoteQuery.ToListAsync();
        var finishedStockOuts = await soQuery.Where(so => so.Status == SerInvStockOutStatusCode.Finished).Select(so => new { so.Id, so.StockOutOrderID, so.QuoteId, so.QuoteNo }).ToListAsync();
        var outIds = finishedStockOuts.Select(so => so.Id).ToHashSet();
        var outOrderIds = finishedStockOuts.Select(so => so.StockOutOrderID).ToHashSet();
        var outQuoteIds = finishedStockOuts.Select(so => so.QuoteId).ToHashSet();
        var outQuoteNos = finishedStockOuts.Select(so => so.QuoteNo ?? "").ToHashSet(StringComparer.OrdinalIgnoreCase);
        var finishedQuotes = quotes.Where(q =>
            q.SOStatus == SerInvStockOutStatusCode.Finished
            || (q.StockOutID.HasValue && outIds.Contains(q.StockOutID.Value))
            || (q.StockOutOrderID.HasValue && outOrderIds.Contains(q.StockOutOrderID.Value))
            || outQuoteIds.Contains(q.Id)
            || (!string.IsNullOrEmpty(q.QuoteNo) && outQuoteNos.Contains(q.QuoteNo)))
            .ToList();
        var targets = await targetQuery.Where(t => t.TargetYear == now.Year.ToString(CultureInfo.InvariantCulture)).AsNoTracking().ToListAsync();

        var periods = new (string Type, DateTime From, DateTime To, int Months)[]
        {
            ("DAY", todayStart, todayStart.AddDays(1), 1),
            ("MONTH", monthStart, monthStart.AddMonths(1), 1),
            ("QUARTER", quarterStart, quarterStart.AddMonths(3), 3),
            ("YEAR", yearStart, yearStart.AddYears(1), 12)
        };

        var dealerLabel = string.IsNullOrEmpty(dc) ? "ALL" : dc;
        var listDashboard = new List<object>();

        // Doanh thu tính theo ngày thu tiền; lượt hoàn thành đếm xe đã giao, giống DashboardCanonicalService.
        int Delivered(DateTime from, DateTime to) => delivered.Where(x => x.Key >= from && x.Key < to).Sum(x => x.Value);

        foreach (var (type, from, to, _) in periods)
        {
            var qtyCreated = created.Where(x => x.Day >= from && x.Day < to).Sum(x => x.Count);
            var qtyFinished = Delivered(from, to);
            var days = money.Where(x => x.Day >= from && x.Day < to).ToList();
            var periodQuotes = finishedQuotes.Where(q => q.CreatedDate >= from && q.CreatedDate < to).ToList();

            var laborBefore = days.Sum(x => x.LaborBefore);
            var laborAfter = days.Sum(x => x.LaborAfter);
            var partBefore = days.Sum(x => x.PartBefore);
            var partAfter = days.Sum(x => x.PartAfter);
            var quoteBefore = periodQuotes.Sum(q => q.TotalBeforeVat > 0 ? q.TotalBeforeVat : q.Items.Sum(d => d.Quantity * d.Price * d.Factor));
            var quoteAfter = periodQuotes.Sum(q => q.SumAmount > 0 ? q.SumAmount : q.Items.Sum(d => d.Amount));
            var totalRoAmt = laborAfter + partAfter + quoteAfter;

            var periodTargets = targets.Where(t =>
            {
                if (!TurboBWave1Helper.TryParseDate(t.TargetMonth, out var tm)) return false;
                return type == "DAY"
                    ? tm.Year == now.Year && tm.Month == now.Month
                    : tm >= from && tm < to;
            }).ToList();

            decimal targetLdv = periodTargets.Where(t => t.TargetTypeCode == "RO_COUNT" || t.TargetTypeCode == "LDV").Sum(t => (decimal)t.TargetValue);
            if (type == "DAY" && targetLdv > 0) targetLdv = Math.Round(targetLdv / DateTime.DaysInMonth(now.Year, now.Month), 2);
            decimal targetDtdvsc = periodTargets.Where(t => t.TargetTypeCode == "LAB_REV" || t.TargetTypeCode == "SVC_REV" || t.TargetTypeCode == "DTDVSC").Sum(t => (decimal)t.TargetValue);
            decimal targetDtptbn = periodTargets.Where(t => t.TargetTypeCode == "PART_REV" || t.TargetTypeCode == "DTPTBN").Sum(t => (decimal)t.TargetValue);

            listDashboard.Add(new
            {
                DealerCode = dealerLabel,
                Type = type,
                QtyROCreated = qtyCreated,
                QtyROFinished = qtyFinished,
                TotalAmountService = Math.Round(laborBefore, 2),
                TotalAmountServiceVAT = Math.Round(laborAfter, 2),
                TotalAmountPart = Math.Round(partBefore, 2),
                TotalAmountPartVAT = Math.Round(partAfter, 2),
                TotalAmount = Math.Round(totalRoAmt, 2),
                TotalAmountPartQuote = Math.Round(quoteBefore, 2),
                TotalAmountPartQuoteVAT = Math.Round(quoteAfter, 2),
                TargetLDV = targetLdv,
                TargetDTDVSC = targetDtdvsc,
                TargetDTPTBN = targetDtptbn,
                TargetPercentLDV = targetLdv > 0 ? Math.Round(qtyFinished * 100m / targetLdv, 2) : 0m,
                TargetPercentDTDVSC = targetDtdvsc > 0 ? Math.Round(totalRoAmt * 100m / targetDtdvsc, 2) : 0m,
                TargetPercentDTPTBN = targetDtptbn > 0 ? Math.Round(quoteAfter * 100m / targetDtptbn, 2) : 0m
            });
        }

        var listDashboardMonth = new List<object>();
        for (int m = 1; m <= 12; m++)
        {
            var mFrom = new DateTime(now.Year, m, 1);
            var mTo = mFrom.AddMonths(1);
            var mQuotes = finishedQuotes.Where(q => q.CreatedDate >= mFrom && q.CreatedDate < mTo).ToList();
            var mTargets = targets.Where(t => TurboBWave1Helper.TryParseMonth(t.TargetMonth, out var tm) && tm.Year == now.Year && tm.Month == m).ToList();

            var mAmt = money.Where(x => x.Day >= mFrom && x.Day < mTo).Sum(x => x.After);
            var mQuoteVat = mQuotes.Sum(q => q.SumAmount > 0 ? q.SumAmount : q.Items.Sum(d => d.Amount));
            decimal mTargetLdv = mTargets.Where(t => t.TargetTypeCode == "RO_COUNT" || t.TargetTypeCode == "LDV").Sum(t => (decimal)t.TargetValue);
            decimal mTargetDt = mTargets.Where(t => t.TargetTypeCode == "LAB_REV" || t.TargetTypeCode == "SVC_REV" || t.TargetTypeCode == "DTDVSC").Sum(t => (decimal)t.TargetValue);

            listDashboardMonth.Add(new
            {
                DealerCode = dealerLabel,
                MonthCode = m.ToString("D2", CultureInfo.InvariantCulture),
                DateMonth = mFrom.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                TargetLDV = mTargetLdv,
                TargetDTDVSC = mTargetDt,
                QtyROFinished = Delivered(mFrom, mTo),
                TotalAmount = Math.Round(mAmt + mQuoteVat, 2),
                TotalAmountPartQuoteVAT = Math.Round(mQuoteVat, 2)
            });
        }

        return new(true, 200, "0", "OK", new { List_Dashboard = listDashboard, List_Dashboard_Month = listDashboardMonth });
    }
}

#endregion

#region 2. ReportKPI (ReportKPIController.cs — Report_KPI)

public interface ITurboBWave1ReportKPIService
{
    Task<SerApiResult<object>> SearchAsync(string? dateReport, string? dealerCode, bool isHq);
    Task<SerApiResult<string>> ExportYearCsvAsync(string? dateReport, string? dealerCode, bool isHq);
}

public class TurboBWave1ReportKPIService(AppDbContext db) : ITurboBWave1ReportKPIService
{
    private async Task<List<object>> BuildMonthRowsAsync(List<MstDealer> dealers, int year, int? onlyMonth)
    {
        var startMonth = onlyMonth ?? 1;
        var endMonth = onlyMonth ?? 12;

        var dealerCodes = dealers.Select(d => d.DealerCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var engineers = await db.SerEngineers.AsNoTracking().Where(e => e.IsActive == "1").ToListAsync();
        var cavities = await db.SerCavities.AsNoTracking().Where(c => c.IsActive == "1").ToListAsync();
        var mParams = await db.MstParams.AsNoTracking().ToListAsync();
        var rangeFrom = new DateTime(year, startMonth, 1);
        var rangeTo = new DateTime(year, endMonth, 1).AddMonths(1);
        var allRos = await db.ROs.AsNoTracking()
            .Where(r => (r.Status == ROStatus.Finished || r.Status == ROStatus.Paid) && ((r.FinishedAt >= rangeFrom && r.FinishedAt < rangeTo)
                || ((r.PaidCreatedDate ?? r.FinishedAt ?? r.CreatedAt) >= rangeFrom && (r.PaidCreatedDate ?? r.FinishedAt ?? r.CreatedAt) < rangeTo)))
            .OrderBy(r => r.Id).Select(BigDataQueries.Slim).ToListAsync();
        var allStockOuts = await db.SerInvStockOuts.AsNoTracking()
            .Include(so => so.Details)
            .Where(so => so.Status == SerInvStockOutStatusCode.Finished && so.StockOutType == "2" && so.StockOutTime >= rangeFrom && so.StockOutTime < rangeTo)
            .ToListAsync();
        var partById = await db.Parts.AsNoTracking().Select(p => new { p.Id, p.PartGroupID }).ToDictionaryAsync(p => p.Id);

        var result = new List<object>();

        foreach (var d in dealers)
        {
            var dc = d.DealerCode;
            var dEngs = engineers.Where(e => string.Equals(e.DealerCode, dc, StringComparison.OrdinalIgnoreCase)).ToList();
            var dCavs = cavities.Where(c => string.Equals(c.DealerCode, dc, StringComparison.OrdinalIgnoreCase)).ToList();
            var dParams = mParams.Where(p => string.Equals(p.DealerCode, dc, StringComparison.OrdinalIgnoreCase)).ToList();

            decimal ParamDec(string code) =>
                decimal.TryParse(dParams.FirstOrDefault(p => string.Equals(p.ParamCode, code, StringComparison.OrdinalIgnoreCase))?.ParamValue,
                    NumberStyles.Any, CultureInfo.InvariantCulture, out var val) ? val : 0m;

            int advisoryNumber = dEngs.Count(e => e.IsEngineer == "1" || e.IsEngineer == "CVDV");
            int svcTechQty = dEngs.Count(e => e.IsEngineer == "BDN" || (e.GroupRName ?? "").Contains("BD", StringComparison.OrdinalIgnoreCase));
            int engNumber = dEngs.Count(e => e.IsEngineer == "2" || e.IsEngineer == "SCC");
            int engBp = dEngs.Count(e => e.IsEngineer == "KTVD" || (e.IsEngineer == "3" && (e.GroupRName ?? "").Contains("Đồng", StringComparison.OrdinalIgnoreCase)));
            int paintQty = dEngs.Count(e => e.IsEngineer == "KTVS" || (e.IsEngineer == "3" && !(e.GroupRName ?? "").Contains("Đồng", StringComparison.OrdinalIgnoreCase)));
            int spareStaff = dEngs.Count(e => e.IsEngineer == "NVPT"
                                              || (e.GroupRName ?? "").Contains("Phụ tùng", StringComparison.OrdinalIgnoreCase)
                                              || (e.GroupRName ?? "").Contains("Kho", StringComparison.OrdinalIgnoreCase));
            int staffOther = dEngs.Count(e => e.IsEngineer == "4" || e.IsEngineer == "KHAC");
            int employeeNumber = advisoryNumber + svcTechQty + engNumber + engBp + paintQty + spareStaff + staffOther;

            int cavBdn = dCavs.Count(c => c.CavityType == "BDD" || c.CavityType == "BDN");
            int cavRo = dCavs.Count(c => c.CavityType == "SCC");
            int cavCopper = dCavs.Count(c => c.CavityType == "SCD" || c.CavityType == "KD");
            int cavBp = dCavs.Count(c => c.CavityType == "SCS" || c.CavityType == "KS");
            int cavPaintCab = dCavs.Count(c => c.CavityType == "BS");
            int cavParking = dCavs.Count(c => c.CavityType == "KTN");
            int cavOther = Math.Max(0, dCavs.Count - cavBdn - cavRo - cavCopper - cavBp - cavPaintCab - cavParking);
            int cavTotal = dCavs.Count;

            decimal unitPriceBdn = ParamDec("UnitPriceBDN");
            decimal unitPriceScc = ParamDec("UnitPriceSCC");
            decimal unitPriceScd = ParamDec("UnitPriceSCD");
            decimal unitPriceScs = ParamDec("UnitPriceSCS");
            decimal unitPrice = unitPriceBdn + unitPriceScc + unitPriceScd + unitPriceScs;
            decimal serProfitRate = ParamDec("SerProfitRate");
            decimal partProfitRate = ParamDec("PartProfitRate");
            decimal profitRate = serProfitRate + partProfitRate;

            for (int m = startMonth; m <= endMonth; m++)
            {
                var mFrom = new DateTime(year, m, 1);
                var mTo = mFrom.AddMonths(1);
                var mRos = allRos.Where(r => string.Equals(r.DealerCode, dc, StringComparison.OrdinalIgnoreCase)
                                             && RoService.IsPaid(r.Status)
                                             && RoService.RevenueDate(r) >= mFrom
                                             && RoService.RevenueDate(r) < mTo).ToList();
                var mStockOuts = allStockOuts.Where(so => string.Equals(so.DealerCode, dc, StringComparison.OrdinalIgnoreCase)
                                                          && so.StockOutTime >= mFrom
                                                          && so.StockOutTime < mTo).ToList();

                static string RoGroup(RepairOrder r)
                {
                    if (string.Equals(r.ROType, "PDI", StringComparison.OrdinalIgnoreCase)) return "PDI";
                    var rt = r.Lines.FirstOrDefault(l => l.Type == LineType.Labor && !string.IsNullOrWhiteSpace(l.ROType))?.ROType;
                    return (rt ?? r.ROType ?? "SCC").ToUpperInvariant();
                }

                static string PrimaryExpense(RepairOrder r)
                    => (r.Lines.FirstOrDefault()?.ExpenseType ?? "ROREPAIR").ToUpperInvariant();

                var bdd = mRos.Where(r => RoGroup(r) == "BDD").ToList();
                var scc = mRos.Where(r => RoGroup(r) == "SCC").ToList();
                var scd = mRos.Where(r => RoGroup(r) == "SCD").ToList();
                var scs = mRos.Where(r => RoGroup(r) == "SCS").ToList();
                var pdi = mRos.Where(r => RoGroup(r) == "PDI").ToList();
                var spk = mRos.Where(r => RoGroup(r) == "SPK").ToList();

                static decimal SumSvc(IEnumerable<RepairOrder> list)
                    => Math.Round(list.Sum(r => RoService.Revenue(r, l => l.Type == LineType.Labor)), 2);

                // Chi phí nội bộ (LOCAL) xem riêng, không nằm trong tổng doanh thu.
                static decimal SumSvcLocal(IEnumerable<RepairOrder> list)
                    => Math.Round(list.SelectMany(r => r.Lines).Where(l => l.Type == LineType.Labor && RoService.IsLocal(l.ExpenseType)).Sum(l => l.AfterVatAmount), 2);

                static decimal SumPart(IEnumerable<RepairOrder> list, Func<RepairLine, bool> pred)
                    => Math.Round(list.Sum(r => RoService.Revenue(r, l => l.Type == LineType.Part && pred(l))), 2);

                var svcBdd = SumSvc(bdd);
                var svcScc = SumSvc(scc);
                var svcScd = SumSvc(scd);
                var svcScs = SumSvc(scs);
                var svcPdi = SumSvc(pdi);
                var svcSpk = SumSvc(spk);
                var serviceAmount = svcBdd + svcScc + svcScd + svcScs + svcPdi + svcSpk;

                var partRepair = SumPart(mRos, l => l.ExpenseType.Equals("ROREPAIR", StringComparison.OrdinalIgnoreCase) && l.FlagAccessory != "1");
                var partWarranty = SumPart(mRos, l => l.ExpenseType.Equals("ROWARRANTY", StringComparison.OrdinalIgnoreCase));
                var partInsurance = SumPart(mRos, l => l.ExpenseType.Equals("ROINSURANCE", StringComparison.OrdinalIgnoreCase));
                var partLocal = Math.Round(mRos.SelectMany(r => r.Lines).Where(l => l.Type == LineType.Part && RoService.IsLocal(l.ExpenseType)).Sum(l => l.AfterVatAmount), 2);
                var partNotShell = partRepair + partWarranty + partInsurance;
                var partShell = 0m;
                var accessoryAmt = SumPart(mRos, l => l.FlagAccessory == "1");
                var outDetails = mStockOuts.SelectMany(so => so.Details).ToList();
                var shellOut = Math.Round(outDetails.Where(dt => partById.TryGetValue(dt.PartId, out var pt) && string.Equals(pt.PartGroupID, "PG02", StringComparison.OrdinalIgnoreCase))
                    .Sum(dt => dt.Quantity * dt.Price * (1m + dt.VAT / 100m)), 2);
                var accessoryOut = Math.Round(outDetails.Where(dt => partById.TryGetValue(dt.PartId, out var pt) && string.Equals(pt.PartGroupID, "PG03", StringComparison.OrdinalIgnoreCase))
                    .Sum(dt => dt.Quantity * dt.Price * (1m + dt.VAT / 100m)), 2);
                var partOut = Math.Round(outDetails.Where(dt => !partById.TryGetValue(dt.PartId, out var pt)
                                                                 || (!string.Equals(pt.PartGroupID, "PG02", StringComparison.OrdinalIgnoreCase)
                                                                     && !string.Equals(pt.PartGroupID, "PG03", StringComparison.OrdinalIgnoreCase)))
                    .Sum(dt => dt.Quantity * dt.Price * (1m + dt.VAT / 100m)), 2);
                var allPartAmount = partNotShell + partShell + accessoryAmt + partOut + shellOut + accessoryOut;

                decimal whBdn = unitPriceBdn > 0 ? Math.Round(svcBdd / unitPriceBdn, 1) : bdd.SelectMany(r => r.Lines).Where(l => l.Type == LineType.Labor).Sum(l => l.StdManHour);
                decimal whScc = unitPriceScc > 0 ? Math.Round(svcScc / unitPriceScc, 1) : scc.SelectMany(r => r.Lines).Where(l => l.Type == LineType.Labor).Sum(l => l.StdManHour);
                decimal whScd = unitPriceScd > 0 ? Math.Round(svcScd / unitPriceScd, 1) : scd.SelectMany(r => r.Lines).Where(l => l.Type == LineType.Labor).Sum(l => l.StdManHour);
                decimal whScs = unitPriceScs > 0 ? Math.Round(svcScs / unitPriceScs, 1) : scs.SelectMany(r => r.Lines).Where(l => l.Type == LineType.Labor).Sum(l => l.StdManHour);
                decimal whFee = whBdn + whScc + whScd + whScs;
                decimal whAct = mRos.Sum(r => r.TotalActHours ?? r.Lines.Where(l => l.Type == LineType.Labor).Sum(l => l.ActManHour));

                int workDays = mRos.Select(r => RoService.RevenueDate(r).Date).Distinct().Count();
                decimal workHourQty = (svcTechQty + engNumber + engBp + paintQty) * workDays * 8m;
                decimal workHourKtv = whAct;

                result.Add(new
                {
                    DealerCode = dc,
                    DateReport = mFrom.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    RptMonth = m,
                    RptMonthText = $"Tháng {m:D2}/{year}",
                    Status = "A",
                    UserCode = "system",
                    UserName = d.DealerName,
                    CreatedDate = DateTime.Now,
                    CreatedBy = "system",
                    LogLUDateTime = DateTime.Now,
                    LogLUBy = "system",
                    ApprovedDate = (DateTime?)null,
                    ApprovedBy = (string?)null,

                    EmployeeNumber = employeeNumber,
                    AdvisoryNumber = advisoryNumber,
                    ServiceTechnicianQty = svcTechQty,
                    EnginerNumber = engNumber,
                    EnginerBP = engBp,
                    PaintingTechnicianQty = paintQty,
                    SparePartsStaff = spareStaff,
                    StaffOrther = staffOther,

                    CavityNumber = cavTotal,
                    CavityMaintainNumber = cavBdn,
                    CavityRONumber = cavRo,
                    CavityOtherNumber = cavOther,
                    CavityCopperNumber = cavCopper,
                    CavityBPNumber = cavBp,
                    CabinetPaintNumber = cavPaintCab,
                    CavityParkingNumber = cavParking,

                    UnitPrice = unitPrice,
                    UnitPriceBDN = unitPriceBdn,
                    UnitPriceSCC = unitPriceScc,
                    UnitPriceSCD = unitPriceScd,
                    UnitPriceSCS = unitPriceScs,

                    WorkHourKTV = workHourKtv,
                    WorkDayQty = workDays,
                    WorkHourQty = workHourQty,
                    WorkHourFeeQty = whFee,
                    WorkHourBDNQty = whBdn,
                    WorkHourSCCQty = whScc,
                    WorkHourSCDQty = whScd,
                    WorkHourSCSQty = whScs,
                    WorkHourActualQty = whAct,

                    ProfitRate = profitRate,
                    SerProfitRate = serProfitRate,
                    PartProfitRate = partProfitRate,

                    CountCarService = mRos.Count,
                    CountBDD = bdd.Count,
                    CountBDDRoRepair = bdd.Count(r => PrimaryExpense(r) != "LOCAL"),
                    CountBDDLocal = bdd.Count(r => PrimaryExpense(r) == "LOCAL"),
                    CountBDDLocal_SCL = bdd.Count(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair == "1"),
                    CountBDDLocal_Khac = bdd.Count(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair != "1"),

                    CountSCC = scc.Count,
                    CountSCCRoRepair = scc.Count(r => PrimaryExpense(r) == "ROREPAIR"),
                    CountSCCRoWarranty = scc.Count(r => PrimaryExpense(r) == "ROWARRANTY"),
                    CountSCCRoInsurance = scc.Count(r => PrimaryExpense(r) == "ROINSURANCE"),
                    CountSCCLocal = scc.Count(r => PrimaryExpense(r) == "LOCAL"),
                    CountSCCLocal_SCL = scc.Count(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair == "1"),
                    CountSCCLocal_Khac = scc.Count(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair != "1"),

                    CountSCD = scd.Count,
                    CountSCDRoRepair = scd.Count(r => PrimaryExpense(r) == "ROREPAIR"),
                    CountSCDRoWarranty = scd.Count(r => PrimaryExpense(r) == "ROWARRANTY"),
                    CountSCDRoInsurance = scd.Count(r => PrimaryExpense(r) == "ROINSURANCE"),
                    CountSCDLocal = scd.Count(r => PrimaryExpense(r) == "LOCAL"),
                    CountSCDLocal_SCL = scd.Count(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair == "1"),
                    CountSCDLocal_Khac = scd.Count(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair != "1"),

                    CountSCS = scs.Count,
                    CountSCSRoRepair = scs.Count(r => PrimaryExpense(r) == "ROREPAIR"),
                    CountSCSRoWarranty = scs.Count(r => PrimaryExpense(r) == "ROWARRANTY"),
                    CountSCSRoInsurance = scs.Count(r => PrimaryExpense(r) == "ROINSURANCE"),
                    CountSCSLocal = scs.Count(r => PrimaryExpense(r) == "LOCAL"),
                    CountSCSLocal_SCL = scs.Count(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair == "1"),
                    CountSCSLocal_Khac = scs.Count(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair != "1"),

                    CountPDI = pdi.Count,
                    CountPDIRoRepair = pdi.Count(r => PrimaryExpense(r) != "LOCAL"),
                    CountPDILocal = pdi.Count(r => PrimaryExpense(r) == "LOCAL"),

                    CountSPK = spk.Count,
                    CountSPKRoRepair = spk.Count(r => PrimaryExpense(r) != "LOCAL"),
                    CountSPKLocal = spk.Count(r => PrimaryExpense(r) == "LOCAL"),

                    ServiceAmount = serviceAmount,
                    ServiceAmountBDD = svcBdd,
                    ServiceAmountBDDRoRepair = SumSvc(bdd.Where(r => PrimaryExpense(r) != "LOCAL")),
                    ServiceAmountBDDLocal = SumSvcLocal(bdd.Where(r => PrimaryExpense(r) == "LOCAL")),
                    ServiceAmountBDDLocal_SCL = SumSvcLocal(bdd.Where(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair == "1")),
                    ServiceAmountBDDLocal_Khac = SumSvcLocal(bdd.Where(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair != "1")),

                    ServiceAmountSCC = svcScc,
                    ServiceAmountSCCRoRepair = SumSvc(scc.Where(r => PrimaryExpense(r) == "ROREPAIR")),
                    ServiceAmountSCCRoWarranty = SumSvc(scc.Where(r => PrimaryExpense(r) == "ROWARRANTY")),
                    ServiceAmountSCCRoInsurance = SumSvc(scc.Where(r => PrimaryExpense(r) == "ROINSURANCE")),
                    ServiceAmountSCCLocal = SumSvcLocal(scc.Where(r => PrimaryExpense(r) == "LOCAL")),
                    ServiceAmountSCCLocal_SCL = SumSvcLocal(scc.Where(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair == "1")),
                    ServiceAmountSCCLocal_Khac = SumSvcLocal(scc.Where(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair != "1")),

                    ServiceAmountSCD = svcScd,
                    ServiceAmountSCDRoRepair = SumSvc(scd.Where(r => PrimaryExpense(r) == "ROREPAIR")),
                    ServiceAmountSCDRoWarranty = SumSvc(scd.Where(r => PrimaryExpense(r) == "ROWARRANTY")),
                    ServiceAmountSCDRoInsurance = SumSvc(scd.Where(r => PrimaryExpense(r) == "ROINSURANCE")),
                    ServiceAmountSCDLocal = SumSvcLocal(scd.Where(r => PrimaryExpense(r) == "LOCAL")),
                    ServiceAmountSCDLocal_SCL = SumSvcLocal(scd.Where(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair == "1")),
                    ServiceAmountSCDLocal_Khac = SumSvcLocal(scd.Where(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair != "1")),

                    ServiceAmountSCS = svcScs,
                    ServiceAmountSCSRoRepair = SumSvc(scs.Where(r => PrimaryExpense(r) == "ROREPAIR")),
                    ServiceAmountSCSRoWarranty = SumSvc(scs.Where(r => PrimaryExpense(r) == "ROWARRANTY")),
                    ServiceAmountSCSRoInsurance = SumSvc(scs.Where(r => PrimaryExpense(r) == "ROINSURANCE")),
                    ServiceAmountSCSLocal = SumSvcLocal(scs.Where(r => PrimaryExpense(r) == "LOCAL")),
                    ServiceAmountSCSLocal_SCL = SumSvcLocal(scs.Where(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair == "1")),
                    ServiceAmountSCSLocal_Khac = SumSvcLocal(scs.Where(r => PrimaryExpense(r) == "LOCAL" && r.IsReRepair != "1")),

                    ServiceAmountPDI = svcPdi,
                    ServiceAmountPDIRoRepair = SumSvc(pdi.Where(r => PrimaryExpense(r) != "LOCAL")),
                    ServiceAmountPDILocal = SumSvcLocal(pdi.Where(r => PrimaryExpense(r) == "LOCAL")),

                    ServiceAmountSPK = svcSpk,
                    ServiceAmountSPKRoRepair = SumSvc(spk.Where(r => PrimaryExpense(r) != "LOCAL")),
                    ServiceAmountSPKLocal = SumSvcLocal(spk.Where(r => PrimaryExpense(r) == "LOCAL")),

                    AllPartAmount = allPartAmount,
                    PartAmountNotShell = partNotShell,
                    PartAmountRoRepair = partRepair,
                    PartAmountRoWarranty = partWarranty,
                    PartAmountRoInsurance = partInsurance,
                    PartAmountLocal = partLocal,
                    PartAmountShell = partShell,
                    AccessoryAmountAfterVAT = accessoryAmt,
                    PartAmountOut = partOut,
                    ShellAmountOut = shellOut,
                    AccessoryAmountOut = accessoryOut,

                    CountWorkTime = whFee,
                    CountWorkTime_DBD = whBdn,
                    CountWorkTime_SCC = whScc,
                    CountWorkTime_SCD = whScd,
                    CountWorkTime_SCS = whScs,
                    CarPerAdviserDay = (advisoryNumber > 0 && workDays > 0) ? Math.Round((decimal)mRos.Count / advisoryNumber / workDays, 2) : 0m,
                    WorkHourPerCarRO = mRos.Count > 0 ? Math.Round(whFee / mRos.Count, 2) : 0m,
                    CavityQtyPerEngineerBDNSCC = (svcTechQty + engNumber) > 0 ? Math.Round((decimal)(cavBdn + cavRo) / (svcTechQty + engNumber), 2) : 0m,
                    CountBDDPerCavityMaintain = (cavBdn > 0 && workDays > 0) ? Math.Round((decimal)bdd.Count / cavBdn / workDays, 2) : 0m,
                    CountSCCPerCavityRO = (cavRo > 0 && workDays > 0) ? Math.Round((decimal)scc.Count / cavRo / workDays, 2) : 0m,
                    CountSCDPerCavityCopper = (cavCopper > 0 && workDays > 0) ? Math.Round((decimal)scd.Count / cavCopper / workDays, 2) : 0m,
                    CountSCSPerCavityBP = (cavBp > 0 && workDays > 0) ? Math.Round((decimal)scs.Count / cavBp / workDays, 2) : 0m,
                    CountSCSPerCabinetPaint = (cavPaintCab > 0 && workDays > 0) ? Math.Round((decimal)scs.Count / cavPaintCab / workDays, 2) : 0m,
                    RevenuePerAdviser = advisoryNumber > 0 ? Math.Round((serviceAmount + allPartAmount) / advisoryNumber, 2) : 0m,
                    RevenuePerKTVBDN = svcTechQty > 0 ? Math.Round(svcBdd / svcTechQty, 2) : 0m,
                    RevenuePerKTVSCC = engNumber > 0 ? Math.Round(svcScc / engNumber, 2) : 0m,
                    RevenuePerKTVSCD = engBp > 0 ? Math.Round(svcScd / engBp, 2) : 0m,
                    RevenuePerKTVSCS = paintQty > 0 ? Math.Round(svcScs / paintQty, 2) : 0m,
                    LaborProductivity = whAct > 0 ? Math.Round(whFee * 100m / whAct, 2) : 0m,
                    ServiceProductivity = workHourQty > 0 ? Math.Round(whFee * 100m / workHourQty, 2) : 0m,
                    EmploymentRate = workHourQty > 0 ? Math.Round(whAct * 100m / workHourQty, 2) : 0m
                });
            }
        }

        return result;
    }

    public async Task<SerApiResult<object>> SearchAsync(string? dateReport, string? dealerCode, bool isHq)
    {
        if (!TurboBWave1Helper.TryParseMonth(dateReport, out var dtReport))
        {
            return new(false, 400,
                isHq ? "ErrCarSv.ReportKPI_SearchHQ_DateReportEmpty" : "ErrCarSv.ReportKPI_SearchDL_DateReportEmpty",
                "Tháng báo cáo không được trống hoặc sai định dạng.", null);
        }

        var now = DateTime.Now;
        if (dtReport.Year > now.Year || (dtReport.Year == now.Year && dtReport.Month > now.Month))
        {
            return new(false, 400,
                isHq ? "ErrCarSv.ReportKPI_SearchHQ_InvalidDateReport" : "ErrCarSv.ReportKPI_SearchDL_InvalidDateReport",
                "Tháng báo cáo không được lớn hơn tháng hiện tại.", null);
        }

        var dc = TurboBWave1Helper.NormalizeDealer(dealerCode);
        if (isHq && string.IsNullOrEmpty(dc))
        {
            return new(false, 400, "ErrCarSv.ReportKPI_SearchHQ_DealerCodeEmpty",
                "Mã đại lý không được trống.", null);
        }

        var dealerQuery = db.MstDealers.AsNoTracking().Where(d => d.FlagActive == "1" && d.FlagHQ != "1");
        if (!string.IsNullOrEmpty(dc) && !string.Equals(dc, "ALL", StringComparison.OrdinalIgnoreCase))
            dealerQuery = dealerQuery.Where(d => d.DealerCode == dc);
        var dealers = await dealerQuery.OrderBy(d => d.DealerCode).ToListAsync();

        var kpis = await BuildMonthRowsAsync(dealers, dtReport.Year, dtReport.Month);
        var dealerList = dealers.Select(d => new { d.DealerCode, d.DealerName, d.AreaCode, d.DealerScale, d.ProvinceCode }).ToList();
        return new(true, 200, "0", "OK", new { Lst_Report_KPI = kpis, Lst_Mst_Dealer = dealerList });
    }

    public async Task<SerApiResult<string>> ExportYearCsvAsync(string? dateReport, string? dealerCode, bool isHq)
    {
        var dc = TurboBWave1Helper.NormalizeDealer(dealerCode);
        if (string.IsNullOrEmpty(dc))
        {
            return new(false, 400,
                isHq ? "ErrCarSv.ReportKPI_ExportYearHQ_DealerCodeEmpty" : "ErrCarSv.ReportKPI_ExportYearDL_DealerCodeEmpty",
                "Mã đại lý không được trống.", null);
        }

        if (!TurboBWave1Helper.TryParseDate(dateReport, out var dtReport))
        {
            return new(false, 400,
                isHq ? "ErrCarSv.ReportKPI_ExportYearHQ_DateReportEmpty" : "ErrCarSv.ReportKPI_ExportYearDL_DateReportEmpty",
                "Năm báo cáo không được trống hoặc sai định dạng.", null);
        }

        if (dtReport.Year > DateTime.Now.Year)
        {
            return new(false, 400,
                isHq ? "ErrCarSv.ReportKPI_ExportYearHQ_InvalidDateReport" : "ErrCarSv.ReportKPI_ExportYearDL_InvalidDateReport",
                "Năm báo cáo không được lớn hơn năm hiện tại.", null);
        }

        var dealerQuery = db.MstDealers.AsNoTracking().Where(d => d.FlagActive == "1" && d.FlagHQ != "1");
        if (!string.Equals(dc, "ALL", StringComparison.OrdinalIgnoreCase))
            dealerQuery = dealerQuery.Where(d => d.DealerCode == dc);
        var dealers = await dealerQuery.OrderBy(d => d.DealerCode).ToListAsync();
        if (dealers.Count == 0)
        {
            return new(false, 400,
                isHq ? "ErrCarSv.ReportKPI_ExportYearHQ_ReportDataEmpty" : "ErrCarSv.ReportKPI_ExportYearDL_ReportDataEmpty",
                "Không có dữ liệu báo cáo KPI cho năm đã chọn.", null);
        }

        var rows = await BuildMonthRowsAsync(dealers, dtReport.Year, null);
        var cols = new (string, Func<dynamic, object?>)[]
        {
            ("Mã đại lý", x => x.DealerCode),
            ("Tháng", x => x.RptMonthText),
            ("Tổng nhân sự DV/PT", x => x.EmployeeNumber),
            ("Tổng số khoang", x => x.CavityNumber),
            ("Tổng lượt xe DV", x => x.CountCarService),
            ("Lượt Bảo dưỡng", x => x.CountBDD),
            ("Lượt SCC", x => x.CountSCC),
            ("Lượt SCĐ", x => x.CountSCD),
            ("Lượt SCS", x => x.CountSCS),
            ("Doanh thu tiền công", x => x.ServiceAmount),
            ("Doanh thu phụ tùng", x => x.AllPartAmount),
            ("Hiệu suất lao động (%)", x => x.LaborProductivity)
        };
        var csv = TurboBWave1Helper.BuildCsv(cols, rows.Cast<dynamic>());
        return new(true, 200, "0", "OK", csv);
    }
}

#endregion

#region 3. ReportROByDate (ReportROByDateController.cs — ReportROByDate)

public record ReportROByDateFilter(
    string? DealerCode, string? FromDate, string? ToDate,
    string? IsChoSua, string? IsDangSua, string? IsSuaXong, string? IsEnd,
    string? IsThanhToanXong, string? IsDaGiaoXe, string? IsKhongDung, string? IsROReject,
    string? FlagDataWH);

public class TurboBWave1ReportROByDateRow
{
    public string? DealerCode { get; set; }
    public string RONO { get; set; } = "";
    public string PLATENO { get; set; } = "";
    public string? ASSISTANT { get; set; }
    public string? ASSISTANTNAME { get; set; }
    public DateTime? CHECKINDATE { get; set; }
    public string? SOPHIEUTHANHTOAN { get; set; }
    public int KM { get; set; }
    public decimal REVENUE { get; set; }
    public string? CUSREQUEST { get; set; }
    public string STATUSNAME { get; set; } = "";
    public string TRADEMARKNAMEMODEL { get; set; } = "";
    public DateTime? SCAR_WARRANTYREGISTRATIONDATE { get; set; }
}

public interface ITurboBWave1ReportROByDateService
{
    Task<SerApiResult<object>> SearchDLAsync(ReportROByDateFilter f);
    Task<SerApiResult<string>> ExportDLAsync(ReportROByDateFilter f);
    Task<SerApiResult<object>> PrintDLAsync(ReportROByDateFilter f);
}

public class TurboBWave1ReportROByDateService(AppDbContext db) : ITurboBWave1ReportROByDateService
{
    private async Task<SerApiResult<List<TurboBWave1ReportROByDateRow>>> QueryRowsAsync(ReportROByDateFilter f, string op)
    {
        if (!TurboBWave1Helper.TryParseDate(f.FromDate, out var dtFrom))
            return new(false, 400, $"ErrCarSv.ReportROByDate_{op}_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (!TurboBWave1Helper.TryParseDate(f.ToDate, out var dtTo) || dtFrom.Date > dtTo.Date)
            return new(false, 400, $"ErrCarSv.ReportROByDate_{op}_InvalidToDate", "Đến ngày không hợp lệ hoặc nhỏ hơn Từ ngày.", null);

        var from = dtFrom.Date;
        var to = dtTo.Date.AddDays(1);
        var dc = TurboBWave1Helper.NormalizeDealer(f.DealerCode);

        var allowedStatuses = new HashSet<ROStatus>();
        if (TurboBWave1Helper.Flag2Bool(f.IsChoSua)) { allowedStatuses.Add(ROStatus.Created); allowedStatuses.Add(ROStatus.Printed); allowedStatuses.Add(ROStatus.HasRO); }
        if (TurboBWave1Helper.Flag2Bool(f.IsDangSua)) allowedStatuses.Add(ROStatus.InGarage);
        if (TurboBWave1Helper.Flag2Bool(f.IsSuaXong)) allowedStatuses.Add(ROStatus.Repaired);
        if (TurboBWave1Helper.Flag2Bool(f.IsEnd)) allowedStatuses.Add(ROStatus.CheckEnd);
        if (TurboBWave1Helper.Flag2Bool(f.IsThanhToanXong)) allowedStatuses.Add(ROStatus.Paid);
        if (TurboBWave1Helper.Flag2Bool(f.IsDaGiaoXe)) allowedStatuses.Add(ROStatus.Finished);
        if (TurboBWave1Helper.Flag2Bool(f.IsKhongDung)) { allowedStatuses.Add(ROStatus.Wait4Part); allowedStatuses.Add(ROStatus.HasPart); allowedStatuses.Add(ROStatus.NotResponding); }
        if (TurboBWave1Helper.Flag2Bool(f.IsROReject)) allowedStatuses.Add(ROStatus.Rejected);

        var q = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Lines)
            .Where(r => (r.IntakeAt ?? r.CreatedAt) >= from && (r.IntakeAt ?? r.CreatedAt) < to);

        if (!string.IsNullOrEmpty(dc)) q = q.Where(r => r.DealerCode == dc);
        if (allowedStatuses.Count > 0) q = q.Where(r => allowedStatuses.Contains(r.Status));

        var ros = await q.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).AsNoTracking().ToListAsync();
        var roIds = ros.Select(r => r.Id).ToList();
        var payments = await db.SerPayments.AsNoTracking()
            .Where(p => p.PaymentType == "CUS" || p.PaymentType == "1")
            .ToListAsync();
        var debits = await db.SerCusDebits.AsNoTracking().Where(d => d.ROId != null && roIds.Contains(d.ROId.Value)).ToListAsync();

        var rows = ros.Select(r =>
        {
            var payNo = debits.FirstOrDefault(d => d.ROId == r.Id)?.StockInNo;
            if (string.IsNullOrEmpty(payNo))
            {
                var legPay = payments.FirstOrDefault(p =>
                    string.Equals(p.DealerCode, r.DealerCode, StringComparison.OrdinalIgnoreCase)
                    && p.Note != null
                    && p.Note.Contains(r.Code, StringComparison.OrdinalIgnoreCase));
                payNo = legPay?.PaymentNo;
            }
            var rev = Math.Round(RoService.Revenue(r), 2);
            var tm = string.Join(" - ", new[] { r.TradeMarkName ?? r.Car?.TradeMarkName, r.ModelName ?? r.Car?.Model }.Where(s => !string.IsNullOrWhiteSpace(s)));
            return new TurboBWave1ReportROByDateRow
            {
                DealerCode = r.DealerCode,
                RONO = r.Code,
                PLATENO = r.PlateNo ?? r.Car?.Plate ?? "",
                ASSISTANT = r.ServiceAdvisor,
                ASSISTANTNAME = r.ServiceAdvisor ?? r.CreatedBy,
                CHECKINDATE = r.IntakeAt ?? r.CreatedAt,
                SOPHIEUTHANHTOAN = payNo ?? "",
                KM = r.Odometer,
                REVENUE = rev,
                CUSREQUEST = r.CustomerRequest,
                STATUSNAME = TurboBWave1Helper.StatusNameVi(r.Status),
                TRADEMARKNAMEMODEL = tm,
                SCAR_WARRANTYREGISTRATIONDATE = r.Car?.WarrantyRegistrationDate
            };
        }).ToList();

        return new(true, 200, "0", "OK", rows);
    }

    public async Task<SerApiResult<object>> SearchDLAsync(ReportROByDateFilter f)
    {
        var r = await QueryRowsAsync(f, "SearchDL");
        return r.Ok ? new(true, 200, "0", "OK", new { lst_ReportROByDate = r.Data }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportDLAsync(ReportROByDateFilter f)
    {
        var r = await QueryRowsAsync(f, "ExportSearchDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var cols = new (string, Func<TurboBWave1ReportROByDateRow, object?>)[]
        {
            ("Số báo giá / Lệnh SC", x => x.RONO),
            ("Biển số xe", x => x.PLATENO),
            ("CVDV", x => x.ASSISTANTNAME),
            ("Ngày vào xưởng", x => x.CHECKINDATE?.ToString("yyyy-MM-dd HH:mm")),
            ("Số phiếu thanh toán", x => x.SOPHIEUTHANHTOAN),
            ("Số Km", x => x.KM),
            ("Doanh thu", x => x.REVENUE),
            ("Yêu cầu KH", x => x.CUSREQUEST),
            ("Trạng thái", x => x.STATUSNAME),
            ("Hiệu xe - Model", x => x.TRADEMARKNAMEMODEL),
            ("Ngày ĐK bảo hành", x => x.SCAR_WARRANTYREGISTRATIONDATE?.ToString("yyyy-MM-dd"))
        };
        return new(true, 200, "0", "OK", TurboBWave1Helper.BuildCsv(cols, r.Data!));
    }

    public async Task<SerApiResult<object>> PrintDLAsync(ReportROByDateFilter f)
    {
        var r = await QueryRowsAsync(f, "PrintDL");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var dc = TurboBWave1Helper.NormalizeDealer(f.DealerCode);
        var dealer = string.IsNullOrEmpty(dc)
            ? await db.MstDealers.AsNoTracking().FirstOrDefaultAsync()
            : await db.MstDealers.AsNoTracking().FirstOrDefaultAsync(d => d.DealerCode == dc);
        return new(true, 200, "0", "OK", new
        {
            reportTitle = "BÁO CÁO THỐNG KÊ LỆNH SỬA CHỮA THEO NGÀY",
            fromDate = f.FromDate,
            toDate = f.ToDate,
            header = dealer == null ? null : new { dealer.DealerCode, dealer.DealerName, dealer.GarageAddress, dealer.GaragePhoneNo },
            lst_ReportROByDate = r.Data
        });
    }
}

#endregion

#region 4. RptAbilitySupplyParts (RptAbilitySupplyPartsController.cs — Rpt_AbilitySupplyParts)

public class TurboBWave1AbilitySupplyPartRow
{
    public string? DealerCode { get; set; }
    public DateTime StockOutTime { get; set; }
    public int? ROID { get; set; }
    public string RONo { get; set; } = "";
    public string PlateNo { get; set; } = "";
    public int PartID { get; set; }
    public string PartCode { get; set; } = "";
    public string VieName { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal RequestQuantity { get; set; }
    public decimal ResponseQuantity { get; set; }
    public decimal NotResponseQuantity { get; set; }
}

public interface ITurboBWave1RptAbilitySupplyPartsService
{
    Task<SerApiResult<object>> SearchAsync(string? dealerCode, string? periodMonth, string? partCode, string? vieName, string? respondType, bool isHq);
    Task<SerApiResult<string>> ExportCsvAsync(string? dealerCode, string? periodMonth, string? partCode, string? vieName, string? respondType, bool isHq);
}

public class TurboBWave1RptAbilitySupplyPartsService(AppDbContext db) : ITurboBWave1RptAbilitySupplyPartsService
{
    private async Task<SerApiResult<(List<TurboBWave1AbilitySupplyPartRow> Rows, object RateByPart, object RateByRo)>> QueryAsync(
        string? dealerCode, string? periodMonth, string? partCode, string? vieName, string? respondType, bool isHq, bool isExport)
    {
        var action = isExport ? (isHq ? "ExportHQ" : "ExportDL") : (isHq ? "SearchHQ" : "SearchDL");
        var dc = TurboBWave1Helper.NormalizeDealer(dealerCode);
        if (isHq && !isExport && string.IsNullOrEmpty(dc))
            return new(false, 400, "ErrCarSv.Rpt_AbilitySupplyParts_SearchHQ_InvalidDealerCode", "Mã đại lý không được trống.", default);

        if (!TurboBWave1Helper.TryParseMonth(periodMonth, out var mFrom))
            return new(false, 400, $"ErrCarSv.Rpt_AbilitySupplyParts_{action}_InvalidPeriodMonth", "Tháng kỳ báo cáo không hợp lệ.", default);

        if (string.IsNullOrWhiteSpace(respondType))
        {
            var errResp = (isHq, isExport) switch
            {
                (true, true) => "ErrCarSv.Rpt_AbilitySupplyParts_ExportHQ_InvalidRespondType",
                (true, false) => "ErrCarSv.Rpt_AbilitySupplyParts_SearchHQ_InvalidRespondType",
                _ => "ErrCarSv.Rpt_AbilitySupplyParts_SearchDL_InvalidRespondType"
            };
            return new(false, 400, errResp, "Trạng thái đáp ứng không được trống.", default);
        }

        var mTo = mFrom.AddMonths(1);
        var roQ = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Lines)
            .Where(r => r.CreatedAt >= mFrom && r.CreatedAt < mTo
                        && r.Status != ROStatus.Wait4Part
                        && r.Status != ROStatus.HasPart
                        && r.Status != ROStatus.NotResponding
                        && r.Status != ROStatus.Rejected);

        if (!string.IsNullOrEmpty(dc) && !string.Equals(dc, "ALL", StringComparison.OrdinalIgnoreCase))
            roQ = roQ.Where(r => r.DealerCode == dc);

        var ros = await roQ.OrderByDescending(r => r.CreatedAt).AsNoTracking().ToListAsync();
        var roIds = ros.Select(r => r.Id).ToHashSet();

        var partsByCode = await db.Parts.AsNoTracking()
            .GroupBy(p => p.Code)
            .ToDictionaryAsync(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var orders = await db.SerInvStockOutOrders.AsNoTracking()
            .Where(o => o.ROID.HasValue && roIds.Contains(o.ROID.Value))
            .ToListAsync();
        var orderIdsByRo = orders.GroupBy(o => o.ROID!.Value)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToHashSet());

        var finishedStockOuts = await db.SerInvStockOuts.AsNoTracking()
            .Include(so => so.Details)
            .Where(so => so.Status == SerInvStockOutStatusCode.Finished)
            .ToListAsync();

        var rawRows = new List<TurboBWave1AbilitySupplyPartRow>();
        foreach (var r in ros)
        {
            orderIdsByRo.TryGetValue(r.Id, out var roOrderIds);
            var matchedOuts = finishedStockOuts
                .Where(so => string.Equals(so.DealerCode, r.DealerCode, StringComparison.OrdinalIgnoreCase)
                             && (so.ROId == r.Id || (roOrderIds != null && so.StockOutOrderID.HasValue && roOrderIds.Contains(so.StockOutOrderID.Value))))
                .OrderBy(so => so.StockOutNo)
                .ToList();
            var firstOutTime = matchedOuts.FirstOrDefault()?.StockOutTime ?? r.CreatedAt;

            foreach (var l in r.Lines.Where(l => l.Type == LineType.Part))
            {
                partsByCode.TryGetValue(l.ItemCode, out var part);
                var req = l.Quantity > 0 ? l.Quantity : l.Need;
                var resp = matchedOuts.SelectMany(so => so.Details)
                    .Where(dt => (part != null && dt.PartId == part.Id) || string.Equals(dt.PartCode, l.ItemCode, StringComparison.OrdinalIgnoreCase))
                    .Sum(dt => dt.Quantity);
                var notResp = Math.Max(0m, req - resp);
                rawRows.Add(new TurboBWave1AbilitySupplyPartRow
                {
                    DealerCode = r.DealerCode,
                    StockOutTime = firstOutTime,
                    ROID = r.Id,
                    RONo = r.Code,
                    PlateNo = r.PlateNo ?? r.Car?.Plate ?? "",
                    PartID = part?.Id ?? 0,
                    PartCode = l.ItemCode,
                    VieName = l.Name ?? part?.Name ?? "",
                    Unit = l.Unit ?? part?.Unit ?? "cái",
                    RequestQuantity = req,
                    ResponseQuantity = resp,
                    NotResponseQuantity = notResp
                });
            }
        }

        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pc = partCode.Trim();
            rawRows = rawRows.Where(r => r.PartCode.Contains(pc, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        if (!string.IsNullOrWhiteSpace(vieName))
        {
            var vn = vieName.Trim();
            rawRows = rawRows.Where(r => r.VieName.Contains(vn, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        // Tính tỉ lệ đáp ứng TRƯỚC khi lọc RespondType theo đúng BizCarSv.Service.Report.cs
        var reqTotal = rawRows.Sum(r => r.RequestQuantity);
        var respTotal = rawRows.Sum(r => r.ResponseQuantity);
        var rateByPart = new
        {
            RequestQuantityTotal = reqTotal,
            ResponseQuantityTotal = respTotal,
            ResponseRateByPartCode = reqTotal > 0 ? Math.Round(respTotal * 100m / reqTotal, 2) : 0m
        };

        var byRo = rawRows.GroupBy(r => r.RONo).ToList();
        var roTotal = byRo.Count;
        var roFull = byRo.Count(g => g.All(x => x.NotResponseQuantity == 0));
        var rateByRo = new
        {
            ROQuantity = roTotal,
            ROResponseQuantity = roFull,
            ResponseRateByRO = roTotal > 0 ? Math.Round(roFull * 100m / roTotal, 2) : 0m
        };

        var rt = respondType.Trim().ToUpperInvariant();
        if (rt == "1" || rt == "YES")
            rawRows = rawRows.Where(r => r.NotResponseQuantity == 0).ToList();
        else if (rt == "0" || rt == "NO")
            rawRows = rawRows.Where(r => r.NotResponseQuantity > 0).ToList();

        return new(true, 200, "0", "OK", (rawRows, rateByPart, rateByRo));
    }

    public async Task<SerApiResult<object>> SearchAsync(string? dealerCode, string? periodMonth, string? partCode, string? vieName, string? respondType, bool isHq)
    {
        var r = await QueryAsync(dealerCode, periodMonth, partCode, vieName, respondType, isHq, false);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", "OK", new
        {
            Lst_Rpt_AbilitySupplyParts = r.Data.Rows,
            Lst_Rpt_AbilitySupplyParts_ResponseRateByPartCode = r.Data.RateByPart,
            Lst_Rpt_AbilitySupplyParts_ResponseRateByRO = r.Data.RateByRo
        });
    }

    public async Task<SerApiResult<string>> ExportCsvAsync(string? dealerCode, string? periodMonth, string? partCode, string? vieName, string? respondType, bool isHq)
    {
        var r = await QueryAsync(dealerCode, periodMonth, partCode, vieName, respondType, isHq, true);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var cols = new (string, Func<TurboBWave1AbilitySupplyPartRow, object?>)[]
        {
            ("Mã đại lý", x => x.DealerCode),
            ("Ngày xuất", x => x.StockOutTime.ToString("yyyy-MM-dd HH:mm")),
            ("Số lệnh SC", x => x.RONo),
            ("Biển số xe", x => x.PlateNo),
            ("Mã phụ tùng", x => x.PartCode),
            ("Tên phụ tùng", x => x.VieName),
            ("ĐVT", x => x.Unit),
            ("SL yêu cầu", x => x.RequestQuantity),
            ("SL đáp ứng", x => x.ResponseQuantity),
            ("SL chưa đáp ứng", x => x.NotResponseQuantity)
        };
        return new(true, 200, "0", "OK", TurboBWave1Helper.BuildCsv(cols, r.Data.Rows));
    }
}

#endregion

#region 5. RptCorrectRepairRate (RptCorrectRepairRateController.cs — Rpt_Correct_Repair_Rate)

public class TurboBWave1CorrectRepairRateDtlRow
{
    public string? DealerCode { get; set; }
    public string RONo { get; set; } = "";
    public string? CusName { get; set; }
    public string? PlateNo { get; set; }
    public string? FrameNo { get; set; }
    public string? ModelName { get; set; }
    public int Km { get; set; }
    public string? Creator { get; set; }
    public DateTime? CheckInDate { get; set; }
    public DateTime? ActualDeliveryDate { get; set; }
    public string? CusRequest { get; set; }
}

public interface ITurboBWave1RptCorrectRepairRateService
{
    Task<SerApiResult<object>> SearchAsync(string? dealerCode, string? fromDate, string? toDate, bool isHq);
    Task<SerApiResult<string>> ExportCsvAsync(string? dealerCode, string? fromDate, string? toDate, bool isHq);
}

public class TurboBWave1RptCorrectRepairRateService(AppDbContext db) : ITurboBWave1RptCorrectRepairRateService
{
    private async Task<SerApiResult<(object Summary, List<TurboBWave1CorrectRepairRateDtlRow> Details)>> QueryAsync(
        string? dealerCode, string? fromDate, string? toDate, bool isHq, bool isExport)
    {
        var dc = TurboBWave1Helper.NormalizeDealer(dealerCode);
        if (string.IsNullOrEmpty(dc))
        {
            var errDc = (isHq, isExport) switch
            {
                (true, true) => "ErrCarSv.Rpt_Correct_Repair_Rate_ExportHQ_DealerCodeEmpty",
                (true, false) => "ErrCarSv.Rpt_Correct_Repair_Rate_SearchHQ_DealerCodeEmpty",
                (false, true) => "ErrCarSv.Rpt_Vehicle_Service_Frequency_ExportDL_DealerCodeEmpty",
                _ => "ErrCarSv.Rpt_Correct_Repair_Rate_SearchDL_DealerCodeEmpty"
            };
            return new(false, 400, errDc, "Mã đại lý không được trống.", default);
        }

        if (!TurboBWave1Helper.TryParseDate(fromDate, out var dtFrom))
        {
            var errFrom = (isHq, isExport) switch
            {
                (true, true) => "ErrCarSv.Rpt_Correct_Repair_Rate_ExportHQ_InvalidFromDate",
                (true, false) => "ErrCarSv.Rpt_Correct_Repair_Rate_SearchHQ_InvalidFromDate",
                (false, true) => "ErrCarSv.Rpt_Vehicle_Service_Frequency_ExportDL_InvalidFromDate",
                _ => "ErrCarSv.Rpt_Correct_Repair_Rate_SearchDL_InvalidFromDate"
            };
            return new(false, 400, errFrom, "Từ ngày không hợp lệ.", default);
        }

        DateTime? dtToBound = null;
        if (!string.IsNullOrWhiteSpace(toDate))
        {
            if (!TurboBWave1Helper.TryParseDate(toDate, out var dtTo) || dtFrom.Date > dtTo.Date)
            {
                var errRange = (isHq, isExport) switch
                {
                    (true, true) => "ErrCarSv.Rpt_Correct_Repair_Rate_ExportHQ_InvalidDateTimeSearch",
                    (true, false) => "ErrCarSv.Rpt_Correct_Repair_Rate_SearchHQ_InvalidDateTimeSearch",
                    (false, true) => "ErrCarSv.Rpt_Vehicle_Service_Frequency_ExportDL_InvalidDateTimeSearch",
                    _ => "ErrCarSv.Rpt_Correct_Repair_Rate_SearchDL_InvalidDateTimeSearch"
                };
                return new(false, 400, errRange, "Khoảng thời gian tìm kiếm không hợp lệ (Từ ngày > Đến ngày).", default);
            }
            dtToBound = dtTo.Date.AddDays(1);
        }

        var from = dtFrom.Date;
        var q = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .Where(r => r.Status == ROStatus.Finished && (r.IntakeAt ?? r.CreatedAt) >= from);
        if (dtToBound.HasValue) q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) < dtToBound.Value);
        if (!string.Equals(dc, "ALL", StringComparison.OrdinalIgnoreCase)) q = q.Where(r => r.DealerCode == dc);

        var ros = await q.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).AsNoTracking().ToListAsync();
        var backRecNos = await db.SerReceptionFs.AsNoTracking()
            .Where(rf => rf.BackRepairStatus == "1")
            .Select(rf => new { rf.DealerCode, rf.ReceptionFNo })
            .ToListAsync();

        var totalRo = ros.Count;
        var backRepairRos = ros.Where(r =>
            r.IsReRepair == "1"
            || (!string.IsNullOrWhiteSpace(r.ReceptionFNo)
                && backRecNos.Any(rf => string.Equals(rf.ReceptionFNo, r.ReceptionFNo, StringComparison.OrdinalIgnoreCase)
                                        && string.Equals(rf.DealerCode, r.DealerCode, StringComparison.OrdinalIgnoreCase))))
            .ToList();
        var backCount = backRepairRos.Count;
        var trueCount = totalRo - backCount;
        var pct = totalRo > 0 ? Math.Round((decimal)trueCount / totalRo, 4) : (decimal?)null;

        var summary = new
        {
            TotalRO = totalRo,
            TotalROBackRepair = backCount,
            TotalRORepairTrue = trueCount,
            PercentageOfTrueRepairs = pct
        };

        var details = backRepairRos.Select(r => new TurboBWave1CorrectRepairRateDtlRow
        {
            DealerCode = r.DealerCode,
            RONo = r.Code,
            CusName = r.CusName ?? r.Customer?.Name,
            PlateNo = r.PlateNo ?? r.Car?.Plate,
            FrameNo = r.FrameNo ?? r.Car?.Vin,
            ModelName = r.ModelName ?? r.Car?.Model,
            Km = r.Odometer,
            Creator = r.ServiceAdvisor ?? r.CreatedBy,
            CheckInDate = r.IntakeAt ?? r.CreatedAt,
            ActualDeliveryDate = r.FinishedAt,
            CusRequest = r.CustomerRequest
        }).ToList();

        return new(true, 200, "0", "OK", (summary, details));
    }

    public async Task<SerApiResult<object>> SearchAsync(string? dealerCode, string? fromDate, string? toDate, bool isHq)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, isHq, false);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", "OK", new
        {
            Lst_Rpt_Correct_Repair_Rate = new[] { r.Data.Summary },
            Lst_Rpt_Correct_Repair_RateDtl = r.Data.Details
        });
    }

    public async Task<SerApiResult<string>> ExportCsvAsync(string? dealerCode, string? fromDate, string? toDate, bool isHq)
    {
        var r = await QueryAsync(dealerCode, fromDate, toDate, isHq, true);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var cols = new (string, Func<TurboBWave1CorrectRepairRateDtlRow, object?>)[]
        {
            ("Mã đại lý", x => x.DealerCode),
            ("Số báo giá", x => x.RONo),
            ("Tên khách hàng", x => x.CusName),
            ("Biển số xe", x => x.PlateNo),
            ("VIN", x => x.FrameNo),
            ("Model", x => x.ModelName),
            ("Số Km", x => x.Km),
            ("Cố vấn dịch vụ", x => x.Creator),
            ("Thời gian vào xưởng", x => x.CheckInDate?.ToString("yyyy-MM-dd HH:mm")),
            ("Thời gian ra xưởng", x => x.ActualDeliveryDate?.ToString("yyyy-MM-dd HH:mm")),
            ("Yêu cầu KH", x => x.CusRequest)
        };
        return new(true, 200, "0", "OK", TurboBWave1Helper.BuildCsv(cols, r.Data.Details));
    }
}

#endregion

#region 6-9. Charts Thống kê Bảo hành (ByArea, ByDealer, ByModelB, ByMonth)

public class TurboBWave1ChartAreaRow
{
    public string Orginal { get; set; } = "";
    public decimal TotalAmount_Part { get; set; }
    public decimal TotalAmount_Service { get; set; }
    public decimal TotalAmount { get; set; }
}

public class TurboBWave1ChartDealerRow
{
    public string DealerCode { get; set; } = "";
    public string DealerName { get; set; } = "";
    public decimal TotalAmount_Part { get; set; }
    public decimal TotalAmount_Service { get; set; }
    public decimal TotalAmount { get; set; }
}

public class TurboBWave1ChartModelRow
{
    public string Model_CarSv { get; set; } = "";
    public decimal TotalAmount_Part { get; set; }
    public decimal TotalAmount_Service { get; set; }
    public decimal TotalAmount { get; set; }
}

public class TurboBWave1ChartMonthRow
{
    public string CreatedMonth { get; set; } = "";
    public decimal TotalAmount_Part { get; set; }
    public decimal TotalAmount_Service { get; set; }
    public decimal TotalAmount { get; set; }
}

public interface ITurboBWave1RptChartBaoHanhByAreaService
{
    Task<SerApiResult<object>> SearchHQAsync(string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportHQAsync(string? fromDate, string? toDate);
}

public class TurboBWave1RptChartBaoHanhByAreaService(AppDbContext db) : ITurboBWave1RptChartBaoHanhByAreaService
{
    private async Task<SerApiResult<List<TurboBWave1ChartAreaRow>>> QueryAsync(string? fromDate, string? toDate)
    {
        if (!TurboBWave1Helper.TryParseDate(fromDate, out var dtFrom))
            return new(false, 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByArea_SearchHQ_InvalidPaymentFromDate", "Từ ngày không hợp lệ.", null);
        if (!TurboBWave1Helper.TryParseDate(toDate, out var dtTo) || dtFrom.Date > dtTo.Date)
            return new(false, 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByArea_SearchHQ_InvalidPaymentDate", "Đến ngày không hợp lệ hoặc nhỏ hơn Từ ngày.", null);

        var from = dtFrom.Date;
        var to = dtTo.Date.AddDays(1);
        var htcDealers = await db.MstDealers.AsNoTracking()
            .Where(d => d.FlagDealerHTC == "1")
            .Select(d => d.DealerCode)
            .ToListAsync();
        var htcSet = htcDealers.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var reports = await db.SerROWarrantyReports.AsNoTracking()
            .Include(r => r.ServiceItems).Include(r => r.PartItems)
            .Where(r => r.WarrantyStatus == SerWarrantyStatusCode.Accepted
                        && r.CreatedDate >= from && r.CreatedDate < to)
            .ToListAsync();
        reports = reports.Where(r => !string.IsNullOrEmpty(r.DealerCode) && htcSet.Contains(r.DealerCode)).ToList();
        var vinOrgs = await db.MstVINModelOrginals.AsNoTracking().ToListAsync();

        var rows = reports
            .Select(r =>
            {
                var vin = r.FrameNo ?? "";
                var matchOrg = vinOrgs.FirstOrDefault(v => !string.IsNullOrEmpty(v.VINCode)
                                                           && vin.StartsWith(v.VINCode, StringComparison.OrdinalIgnoreCase))?.OrginalCode;
                return (Report: r, Orginal: matchOrg);
            })
            .Where(x => !string.IsNullOrWhiteSpace(x.Orginal) && !string.Equals(x.Orginal, "Unknown", StringComparison.OrdinalIgnoreCase))
            .GroupBy(x => x.Orginal!)
            .Select(g =>
            {
                var partAmt = Math.Round(g.SelectMany(x => x.Report.PartItems).Sum(p => p.Amount), 2);
                var svcAmt = Math.Round(g.SelectMany(x => x.Report.ServiceItems).Sum(s => s.Amount), 2);
                var total = Math.Round(g.Sum(x => TurboBWave1Helper.WarrantyTotal(x.Report)), 2);
                return new TurboBWave1ChartAreaRow
                {
                    Orginal = g.Key,
                    TotalAmount_Part = partAmt,
                    TotalAmount_Service = svcAmt,
                    TotalAmount = total > 0 ? total : partAmt + svcAmt
                };
            }).OrderBy(x => x.Orginal).ToList();

        return new(true, 200, "0", "OK", rows);
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? fromDate, string? toDate)
    {
        var r = await QueryAsync(fromDate, toDate);
        return r.Ok ? new(true, 200, "0", "OK", new { lst_Rpt_DMSSer_Chart_ThongKeBaoHanh_ByArea = r.Data }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportHQAsync(string? fromDate, string? toDate)
    {
        var r = await QueryAsync(fromDate, toDate);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var cols = new (string, Func<TurboBWave1ChartAreaRow, object?>)[]
        {
            ("Nguồn gốc / Khu vực", x => x.Orginal),
            ("Tổng tiền phụ tùng", x => x.TotalAmount_Part),
            ("Tổng tiền nhân công", x => x.TotalAmount_Service),
            ("Tổng tiền BCBH", x => x.TotalAmount)
        };
        return new(true, 200, "0", "OK", TurboBWave1Helper.BuildCsv(cols, r.Data!));
    }
}

public interface ITurboBWave1RptChartBaoHanhByDealerService
{
    Task<SerApiResult<object>> SearchHQAsync(string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportHQAsync(string? fromDate, string? toDate);
}

public class TurboBWave1RptChartBaoHanhByDealerService(AppDbContext db) : ITurboBWave1RptChartBaoHanhByDealerService
{
    private async Task<SerApiResult<List<TurboBWave1ChartDealerRow>>> QueryAsync(string? fromDate, string? toDate)
    {
        if (!TurboBWave1Helper.TryParseDate(fromDate, out var dtFrom))
            return new(false, 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByDealer_SearchHQ_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (!TurboBWave1Helper.TryParseDate(toDate, out var dtTo) || dtFrom.Date > dtTo.Date)
            return new(false, 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByDealer_SearchHQ_InvalidToDate", "Đến ngày không hợp lệ hoặc nhỏ hơn Từ ngày.", null);

        var from = dtFrom.Date;
        var to = dtTo.Date.AddDays(1);
        var dealers = await db.MstDealers.AsNoTracking().Where(d => d.FlagDealerHTC == "1").ToListAsync();
        var htcSet = dealers.Select(d => d.DealerCode).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var reports = await db.SerROWarrantyReports.AsNoTracking()
            .Include(r => r.ServiceItems).Include(r => r.PartItems)
            .Where(r => r.WarrantyStatus == SerWarrantyStatusCode.Accepted
                        && r.CreatedDate >= from && r.CreatedDate < to)
            .ToListAsync();
        reports = reports.Where(r => !string.IsNullOrEmpty(r.DealerCode) && htcSet.Contains(r.DealerCode)).ToList();

        var rows = reports.GroupBy(r => TurboBWave1Helper.NormalizeDealer(r.DealerCode))
            .Select(g =>
            {
                var partAmt = Math.Round(g.SelectMany(r => r.PartItems).Sum(p => p.Amount), 2);
                var svcAmt = Math.Round(g.SelectMany(r => r.ServiceItems).Sum(s => s.Amount), 2);
                var total = Math.Round(g.Sum(TurboBWave1Helper.WarrantyTotal), 2);
                var dName = dealers.FirstOrDefault(d => string.Equals(d.DealerCode, g.Key, StringComparison.OrdinalIgnoreCase))?.DealerName ?? g.Key;
                return new TurboBWave1ChartDealerRow
                {
                    DealerCode = g.Key,
                    DealerName = dName,
                    TotalAmount_Part = partAmt,
                    TotalAmount_Service = svcAmt,
                    TotalAmount = total > 0 ? total : partAmt + svcAmt
                };
            }).OrderBy(x => x.DealerCode).ToList();

        return new(true, 200, "0", "OK", rows);
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? fromDate, string? toDate)
    {
        var r = await QueryAsync(fromDate, toDate);
        return r.Ok ? new(true, 200, "0", "OK", new { lst_Rpt_DMSSer_Chart_ThongKeBaoHanh_ByDealer = r.Data }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportHQAsync(string? fromDate, string? toDate)
    {
        var r = await QueryAsync(fromDate, toDate);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var cols = new (string, Func<TurboBWave1ChartDealerRow, object?>)[]
        {
            ("Mã đại lý", x => x.DealerCode),
            ("Tên đại lý", x => x.DealerName),
            ("Tổng tiền phụ tùng", x => x.TotalAmount_Part),
            ("Tổng tiền nhân công", x => x.TotalAmount_Service),
            ("Tổng tiền BCBH", x => x.TotalAmount)
        };
        return new(true, 200, "0", "OK", TurboBWave1Helper.BuildCsv(cols, r.Data!));
    }
}

public interface ITurboBWave1RptChartBaoHanhByModelBService
{
    Task<SerApiResult<object>> SearchHQAsync(string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportHQAsync(string? fromDate, string? toDate);
}

public class TurboBWave1RptChartBaoHanhByModelBService(AppDbContext db) : ITurboBWave1RptChartBaoHanhByModelBService
{
    private async Task<SerApiResult<List<TurboBWave1ChartModelRow>>> QueryAsync(string? fromDate, string? toDate)
    {
        if (!TurboBWave1Helper.TryParseDate(fromDate, out var dtFrom))
            return new(false, 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByModelB_SearchHQ_InvalidFromDate", "Từ ngày không hợp lệ.", null);
        if (!TurboBWave1Helper.TryParseDate(toDate, out var dtTo) || dtFrom.Date > dtTo.Date)
            return new(false, 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByModelB_SearchHQ_InvalidToDate", "Đến ngày không hợp lệ hoặc nhỏ hơn Từ ngày.", null);

        var from = dtFrom.Date;
        var to = dtTo.Date.AddDays(1);
        var htcSet = (await db.MstDealers.AsNoTracking().Where(d => d.FlagDealerHTC == "1").Select(d => d.DealerCode).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var vinOrgs = await db.MstVINModelOrginals.AsNoTracking().ToListAsync();

        var reports = await db.SerROWarrantyReports.AsNoTracking()
            .Include(r => r.ServiceItems).Include(r => r.PartItems)
            .Where(r => r.WarrantyStatus == SerWarrantyStatusCode.Accepted
                        && r.CreatedDate >= from && r.CreatedDate < to)
            .ToListAsync();
        reports = reports.Where(r => !string.IsNullOrEmpty(r.DealerCode) && htcSet.Contains(r.DealerCode)).ToList();

        var rows = reports.GroupBy(r =>
            {
                var vin = r.FrameNo ?? "";
                var mc = vinOrgs.FirstOrDefault(v => !string.IsNullOrEmpty(v.VINCode) && vin.StartsWith(v.VINCode, StringComparison.OrdinalIgnoreCase))?.ModelCode;
                return !string.IsNullOrWhiteSpace(mc) ? mc : (string.IsNullOrWhiteSpace(r.ModelName) ? "Khác" : r.ModelName.Trim());
            })
            .Select(g =>
            {
                var partAmt = Math.Round(g.SelectMany(r => r.PartItems).Sum(p => p.Amount), 2);
                var svcAmt = Math.Round(g.SelectMany(r => r.ServiceItems).Sum(s => s.Amount), 2);
                var total = Math.Round(g.Sum(TurboBWave1Helper.WarrantyTotal), 2);
                return new TurboBWave1ChartModelRow
                {
                    Model_CarSv = g.Key,
                    TotalAmount_Part = partAmt,
                    TotalAmount_Service = svcAmt,
                    TotalAmount = total > 0 ? total : partAmt + svcAmt
                };
            }).OrderBy(x => x.Model_CarSv).ToList();

        return new(true, 200, "0", "OK", rows);
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? fromDate, string? toDate)
    {
        var r = await QueryAsync(fromDate, toDate);
        return r.Ok ? new(true, 200, "0", "OK", new { lst_Rpt_DMSSer_Chart_ThongKeBaoHanh_ByModelB = r.Data }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportHQAsync(string? fromDate, string? toDate)
    {
        var r = await QueryAsync(fromDate, toDate);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var cols = new (string, Func<TurboBWave1ChartModelRow, object?>)[]
        {
            ("Model xe", x => x.Model_CarSv),
            ("Tổng tiền phụ tùng", x => x.TotalAmount_Part),
            ("Tổng tiền nhân công", x => x.TotalAmount_Service),
            ("Tổng tiền BCBH", x => x.TotalAmount)
        };
        return new(true, 200, "0", "OK", TurboBWave1Helper.BuildCsv(cols, r.Data!));
    }
}

public interface ITurboBWave1RptChartBaoHanhByMonthService
{
    Task<SerApiResult<object>> SearchHQAsync(string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportHQAsync(string? fromDate, string? toDate);
}

public class TurboBWave1RptChartBaoHanhByMonthService(AppDbContext db) : ITurboBWave1RptChartBaoHanhByMonthService
{
    private async Task<SerApiResult<List<TurboBWave1ChartMonthRow>>> QueryAsync(string? fromDate, string? toDate, bool isExport)
    {
        if (!TurboBWave1Helper.TryParseDate(fromDate, out var dtFrom))
            return new(false, 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByMonth_SearchHQ_InvalidPaymentFromDate", "Từ ngày không hợp lệ.", null);
        if (!TurboBWave1Helper.TryParseDate(toDate, out var dtTo) || dtFrom.Date > dtTo.Date)
            return new(false, 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByMonth_SearchHQ_InvalidPaymentDate", "Đến ngày không hợp lệ hoặc nhỏ hơn Từ ngày.", null);

        if ((dtTo.Date - dtFrom.Date).Days > 367)
        {
            var errDays = isExport
                ? "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByMonth_ExportSearchHQ_InvalidTotalDays"
                : "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByMonth_SearchHQ_InvalidTotalDays";
            return new(false, 400, errDays, "Không xem báo cáo quá 12 tháng.", null);
        }

        var from = dtFrom.Date;
        var to = dtTo.Date.AddDays(1);
        var htcSet = (await db.MstDealers.AsNoTracking().Where(d => d.FlagDealerHTC == "1").Select(d => d.DealerCode).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var reports = await db.SerROWarrantyReports.AsNoTracking()
            .Include(r => r.ServiceItems).Include(r => r.PartItems)
            .Where(r => r.WarrantyStatus == SerWarrantyStatusCode.Accepted
                        && r.CreatedDate >= from && r.CreatedDate < to)
            .ToListAsync();
        reports = reports.Where(r => !string.IsNullOrEmpty(r.DealerCode) && htcSet.Contains(r.DealerCode)).ToList();

        var rows = reports.GroupBy(r => r.CreatedDate.ToString("yyyy-MM", CultureInfo.InvariantCulture))
            .Select(g =>
            {
                var partAmt = Math.Round(g.SelectMany(r => r.PartItems).Sum(p => p.Amount), 2);
                var svcAmt = Math.Round(g.SelectMany(r => r.ServiceItems).Sum(s => s.Amount), 2);
                var total = Math.Round(g.Sum(TurboBWave1Helper.WarrantyTotal), 2);
                return new TurboBWave1ChartMonthRow
                {
                    CreatedMonth = g.Key,
                    TotalAmount_Part = partAmt,
                    TotalAmount_Service = svcAmt,
                    TotalAmount = total > 0 ? total : partAmt + svcAmt
                };
            }).OrderBy(x => x.CreatedMonth).ToList();

        return new(true, 200, "0", "OK", rows);
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? fromDate, string? toDate)
    {
        var r = await QueryAsync(fromDate, toDate, false);
        return r.Ok ? new(true, 200, "0", "OK", new { lst_Rpt_DMSSer_Chart_ThongKeBaoHanh_ByMonth = r.Data }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportHQAsync(string? fromDate, string? toDate)
    {
        var r = await QueryAsync(fromDate, toDate, true);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var cols = new (string, Func<TurboBWave1ChartMonthRow, object?>)[]
        {
            ("Tháng", x => x.CreatedMonth),
            ("Tổng tiền phụ tùng", x => x.TotalAmount_Part),
            ("Tổng tiền nhân công", x => x.TotalAmount_Service),
            ("Tổng tiền BCBH", x => x.TotalAmount)
        };
        return new(true, 200, "0", "OK", TurboBWave1Helper.BuildCsv(cols, r.Data!));
    }
}

#endregion

#region 10. RptDMSSerChiTieuDaiLy (RptDMSSerChiTieuDaiLyController.cs)

public interface ITurboBWave1RptChiTieuDaiLyService
{
    Task<SerApiResult<object>> SearchByMonthHQAsync(string? dealerCode, string? reportType, string? targetTypeCode, string? fromMonth, string? toMonth);
    Task<SerApiResult<object>> SearchByQuarterHQAsync(string? dealerCode, string? reportType, string? targetTypeCode, string? fromMonth, string? toMonth);
    Task<SerApiResult<object>> SearchByYearHQAsync(string? dealerCode, string? reportType, string? fromMonth, string? toMonth);
}

public class TurboBWave1RptChiTieuDaiLyService(AppDbContext db) : ITurboBWave1RptChiTieuDaiLyService
{
    private async Task<(List<MstDealerTargetDetail> Details, List<MstDealerTargetType> Types, List<MstDealer> Dealers, List<RepairOrder> Ros)> LoadAllAsync(string? dealerCode, string? targetTypeCode)
    {
        var dc = TurboBWave1Helper.NormalizeDealer(dealerCode);
        var tq = db.MstDealerTargetDetails.AsNoTracking().AsQueryable();
        if (!string.IsNullOrEmpty(dc) && !string.Equals(dc, "ALL", StringComparison.OrdinalIgnoreCase))
            tq = tq.Where(x => x.DealerCode == dc);
        if (!string.IsNullOrWhiteSpace(targetTypeCode))
        {
            var tc = targetTypeCode.Trim().ToUpperInvariant();
            tq = tq.Where(x => x.TargetTypeCode == tc);
        }
        var details = await tq.AsNoTracking().ToListAsync();
        var types = await db.MstDealerTargetTypes.AsNoTracking().ToListAsync();
        var dealers = await db.MstDealers.AsNoTracking().ToListAsync();
        var ros = await db.ROs.AsNoTracking()
            .Where(r => r.Status != ROStatus.Wait4Part && r.Status != ROStatus.HasPart && r.Status != ROStatus.NotResponding && r.Status != ROStatus.Rejected)
            .OrderBy(r => r.Id).Select(BigDataQueries.Slim).ToListAsync();
        return (details, types, dealers, ros);
    }

    private static decimal CalcActual(List<RepairOrder> ros, string dealerCode, string targetTypeCode, DateTime from, DateTime to)
    {
        var mRos = ros.Where(r => string.Equals(r.DealerCode, dealerCode, StringComparison.OrdinalIgnoreCase)
                                  && RoService.IsPaid(r.Status) && RoService.RevenueDate(r) >= from && RoService.RevenueDate(r) < to).ToList();
        return targetTypeCode.ToUpperInvariant() switch
        {
            "RO_COUNT" or "LDV" => mRos.Count,
            "PART_REV" => Math.Round(mRos.Sum(r => RoService.Revenue(r, l => l.Type == LineType.Part)), 2),
            "LAB_REV" or "SVC_REV" => Math.Round(mRos.Sum(r => RoService.Revenue(r, l => l.Type == LineType.Labor)), 2),
            _ => Math.Round(mRos.Sum(r => RoService.Revenue(r)), 2)
        };
    }

    /// <summary>Số xe và số tiền không cộng chung: mỗi đại lý một dòng tổng cho từng đơn vị tính.</summary>
    private static string UnitOf(string targetTypeCode) => targetTypeCode.ToUpperInvariant() is "RO_COUNT" or "LDV" ? "Lượt xe" : "VND";

    public async Task<SerApiResult<object>> SearchByMonthHQAsync(string? dealerCode, string? reportType, string? targetTypeCode, string? fromMonth, string? toMonth)
    {
        if (!string.Equals(reportType?.Trim(), "MONTH", StringComparison.OrdinalIgnoreCase))
            return new(false, 400, "ErrCarSv.Rpt_DMSSer_ChiTieuDaiLy_SearchByMonthHQ_InvalidReportType", "Loại báo cáo phải là MONTH.", null);

        DateTime? dtFrom = null, dtTo = null;
        if (!string.IsNullOrWhiteSpace(fromMonth) && TurboBWave1Helper.TryParseMonth(fromMonth, out var mf)) dtFrom = mf;
        if (!string.IsNullOrWhiteSpace(toMonth) && TurboBWave1Helper.TryParseMonth(toMonth, out var mt)) dtTo = mt;
        if (dtFrom.HasValue && dtTo.HasValue)
        {
            if (dtFrom.Value > dtTo.Value)
                return new(false, 400, "ErrCarSv.Rpt_DMSSer_ChiTieuDaiLyByMonth_InvalidRptMonthPeriod", "Từ tháng không được lớn hơn Đến tháng.", null);
            var mDiff = (dtTo.Value.Year - dtFrom.Value.Year) * 12 + (dtTo.Value.Month - dtFrom.Value.Month);
            if (mDiff > 12)
                return new(false, 400, "ErrCarSv.Rpt_DMSSer_ChiTieuDaiLyByMonth_InvalidRptMonthPeriod", "Khoảng thời gian theo tháng tối đa 12 tháng.", null);
        }

        var (details, types, dealers, ros) = await LoadAllAsync(dealerCode, targetTypeCode);
        var filtered = details
            .Select(d => (Detail: d, HasMonth: TurboBWave1Helper.TryParseMonth(d.TargetMonth, out var dm), Month: dm))
            .Where(x => x.HasMonth
                        && (!dtFrom.HasValue || x.Month >= dtFrom.Value)
                        && (!dtTo.HasValue || x.Month <= dtTo.Value))
            .ToList();

        var byMonth = filtered.Select(x =>
        {
            var d = x.Detail;
            var mStart = x.Month;
            var actual = CalcActual(ros, d.DealerCode, d.TargetTypeCode, mStart, mStart.AddMonths(1));
            decimal plan = d.TargetValue;
            var pct = plan > 0 ? Math.Round(actual * 100m / plan, 2) : 0m;
            var dName = d.DealerName ?? dealers.FirstOrDefault(dl => string.Equals(dl.DealerCode, d.DealerCode, StringComparison.OrdinalIgnoreCase))?.DealerName ?? d.DealerCode;
            var tName = types.FirstOrDefault(t => string.Equals(t.TargetTypeCode, d.TargetTypeCode, StringComparison.OrdinalIgnoreCase))?.TargetTypeName ?? d.TargetTypeCode;
            return new
            {
                d.DealerCode,
                DealerName = dName,
                d.TargetTypeCode,
                TargetTypeName = tName,
                DateMonth = mStart.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                ReportType = "MONTH",
                PlanValue = plan,
                ActualValue = actual,
                TargetPercent = pct
            };
        }).ToList();

        var totals = byMonth.GroupBy(x => new { x.DealerCode, Unit = UnitOf(x.TargetTypeCode) }).Select(g =>
        {
            var tp = g.Sum(x => x.PlanValue);
            var ta = g.Sum(x => x.ActualValue);
            return new
            {
                g.Key.DealerCode,
                DealerName = g.First().DealerName,
                g.Key.Unit,
                ReportType = "MONTH",
                TotalPlanValue = tp,
                TotalActualValue = ta,
                TotalTargetPercent = tp > 0 ? Math.Round(ta * 100m / tp, 2) : 0m
            };
        }).ToList();

        return new(true, 200, "0", "OK", new { lst_Rpt_DMSSer_ChiTieuDaiLyTotal = totals, lst_Rpt_DMSSer_ChiTieuDaiLyByMonth = byMonth });
    }

    public async Task<SerApiResult<object>> SearchByQuarterHQAsync(string? dealerCode, string? reportType, string? targetTypeCode, string? fromMonth, string? toMonth)
    {
        if (!string.Equals(reportType?.Trim(), "QUARTER", StringComparison.OrdinalIgnoreCase))
            return new(false, 400, "ErrCarSv.Rpt_DMSSer_ChiTieuDaiLy_SearchByQuarterHQ_InvalidReportType", "Loại báo cáo phải là QUARTER.", null);

        DateTime? dtFrom = null, dtTo = null;
        if (!string.IsNullOrWhiteSpace(fromMonth) && TurboBWave1Helper.TryParseMonth(fromMonth, out var mf)) dtFrom = mf;
        if (!string.IsNullOrWhiteSpace(toMonth) && TurboBWave1Helper.TryParseMonth(toMonth, out var mt)) dtTo = mt;
        if (dtFrom.HasValue && dtTo.HasValue)
        {
            if (dtFrom.Value > dtTo.Value)
                return new(false, 400, "ErrCarSv.Rpt_DMSSer_ChiTieuDaiLyByQuarter_InvalidRptMonthPeriod", "Từ quý/tháng không được lớn hơn Đến quý/tháng.", null);
            var mDiff = (dtTo.Value.Year - dtFrom.Value.Year) * 12 + (dtTo.Value.Month - dtFrom.Value.Month);
            if (mDiff > 24)
                return new(false, 400, "ErrCarSv.Rpt_DMSSer_ChiTieuDaiLyByQuarter_InvalidRptMonthPeriod", "Khoảng thời gian theo quý tối đa 24 tháng.", null);
        }

        var (details, types, dealers, ros) = await LoadAllAsync(dealerCode, targetTypeCode);
        var byQuarter = details
            .Select(d => (Detail: d, HasMonth: TurboBWave1Helper.TryParseMonth(d.TargetMonth, out var dm), Month: dm))
            .Where(x => x.HasMonth && (!dtFrom.HasValue || x.Month >= dtFrom.Value) && (!dtTo.HasValue || x.Month <= dtTo.Value))
            .GroupBy(x => new { x.Detail.DealerCode, x.Detail.TargetTypeCode, x.Month.Year, Quarter = (x.Month.Month - 1) / 3 + 1 })
            .Select(g =>
            {
                var qStart = new DateTime(g.Key.Year, (g.Key.Quarter - 1) * 3 + 1, 1);
                var actual = CalcActual(ros, g.Key.DealerCode, g.Key.TargetTypeCode, qStart, qStart.AddMonths(3));
                decimal plan = g.Sum(x => (decimal)x.Detail.TargetValue);
                var dName = dealers.FirstOrDefault(x => string.Equals(x.DealerCode, g.Key.DealerCode, StringComparison.OrdinalIgnoreCase))?.DealerName ?? g.Key.DealerCode;
                var tName = types.FirstOrDefault(t => string.Equals(t.TargetTypeCode, g.Key.TargetTypeCode, StringComparison.OrdinalIgnoreCase))?.TargetTypeName ?? g.Key.TargetTypeCode;
                return new
                {
                    g.Key.DealerCode,
                    DealerName = dName,
                    g.Key.TargetTypeCode,
                    TargetTypeName = tName,
                    QuarterCode = $"{g.Key.Year}-Q{g.Key.Quarter}",
                    ReportType = "QUARTER",
                    PlanValue = plan,
                    ActualValue = actual,
                    TargetPercent = plan > 0 ? Math.Round(actual * 100m / plan, 2) : 0m
                };
            }).ToList();

        var totals = byQuarter.GroupBy(x => new { x.DealerCode, Unit = UnitOf(x.TargetTypeCode) }).Select(g =>
        {
            var tp = g.Sum(x => x.PlanValue);
            var ta = g.Sum(x => x.ActualValue);
            return new
            {
                g.Key.DealerCode,
                DealerName = g.First().DealerName,
                g.Key.Unit,
                ReportType = "QUARTER",
                TotalPlanValue = tp,
                TotalActualValue = ta,
                TotalTargetPercent = tp > 0 ? Math.Round(ta * 100m / tp, 2) : 0m
            };
        }).ToList();

        return new(true, 200, "0", "OK", new { lst_Rpt_DMSSer_ChiTieuDaiLyTotal = totals, lst_Rpt_DMSSer_ChiTieuDaiLyByQuarter = byQuarter });
    }

    public async Task<SerApiResult<object>> SearchByYearHQAsync(string? dealerCode, string? reportType, string? fromMonth, string? toMonth)
    {
        if (!string.Equals(reportType?.Trim(), "YEAR", StringComparison.OrdinalIgnoreCase))
            return new(false, 400, "ErrCarSv.Rpt_DMSSer_ChiTieuDaiLy_SearchByYearHQ_InvalidReportType", "Loại báo cáo phải là YEAR.", null);

        int? yFrom = int.TryParse(fromMonth?.Trim().Split('-')[0], out var yf) ? yf : null;
        int? yTo = int.TryParse(toMonth?.Trim().Split('-')[0], out var yt) ? yt : null;
        if (yFrom.HasValue && yTo.HasValue)
        {
            if (yFrom.Value > yTo.Value)
                return new(false, 400, "ErrCarSv.Rpt_DMSSer_ChiTieuDaiLyByYear_InvalidRptMonthPeriod", "Từ năm không được lớn hơn Đến năm.", null);
            if ((yTo.Value - yFrom.Value) * 12 > 12)
                return new(false, 400, "ErrCarSv.Rpt_DMSSer_ChiTieuDaiLyByYear_InvalidRptMonthPeriod", "Khoảng thời gian theo năm tối đa 12 tháng.", null);
        }

        var (details, types, dealers, ros) = await LoadAllAsync(dealerCode, null);
        var byYear = details
            .Select(d => (Detail: d, HasYear: int.TryParse(d.TargetYear, out var y), Year: y))
            .Where(x => x.HasYear && (!yFrom.HasValue || x.Year >= yFrom.Value) && (!yTo.HasValue || x.Year <= yTo.Value))
            .GroupBy(x => new { x.Detail.DealerCode, x.Detail.TargetTypeCode, x.Year })
            .Select(g =>
            {
                var yStart = new DateTime(g.Key.Year, 1, 1);
                var actual = CalcActual(ros, g.Key.DealerCode, g.Key.TargetTypeCode, yStart, yStart.AddYears(1));
                decimal plan = g.Sum(x => (decimal)x.Detail.TargetValue);
                var dName = dealers.FirstOrDefault(x => string.Equals(x.DealerCode, g.Key.DealerCode, StringComparison.OrdinalIgnoreCase))?.DealerName ?? g.Key.DealerCode;
                var tName = types.FirstOrDefault(t => string.Equals(t.TargetTypeCode, g.Key.TargetTypeCode, StringComparison.OrdinalIgnoreCase))?.TargetTypeName ?? g.Key.TargetTypeCode;
                return new
                {
                    g.Key.DealerCode,
                    DealerName = dName,
                    g.Key.TargetTypeCode,
                    TargetTypeName = tName,
                    YearNo = g.Key.Year.ToString(CultureInfo.InvariantCulture),
                    ReportType = "YEAR",
                    PlanValue = plan,
                    ActualValue = actual,
                    TargetPercent = plan > 0 ? Math.Round(actual * 100m / plan, 2) : 0m
                };
            }).ToList();

        var totals = byYear.GroupBy(x => new { x.DealerCode, Unit = UnitOf(x.TargetTypeCode) }).Select(g =>
        {
            var tp = g.Sum(x => x.PlanValue);
            var ta = g.Sum(x => x.ActualValue);
            return new
            {
                g.Key.DealerCode,
                DealerName = g.First().DealerName,
                g.Key.Unit,
                ReportType = "YEAR",
                TotalPlanValue = tp,
                TotalActualValue = ta,
                TotalTargetPercent = tp > 0 ? Math.Round(ta * 100m / tp, 2) : 0m
            };
        }).ToList();

        return new(true, 200, "0", "OK", new { lst_Rpt_DMSSer_ChiTieuDaiLyTotal = totals, lst_Rpt_DMSSer_ChiTieuDaiLyByYear = byYear });
    }
}

#endregion

#region 11. RptDMSSerDealerNetPricePart (RptDMSSerDealerNetPricePartController.cs)

public interface ITurboBWave1RptDealerNetPricePartService
{
    Task<SerApiResult<object>> SearchHQAsync(string? fromDate, string? toDate);
}

public class TurboBWave1RptDealerNetPricePartService(AppDbContext db) : ITurboBWave1RptDealerNetPricePartService
{
    public async Task<SerApiResult<object>> SearchHQAsync(string? fromDate, string? toDate)
    {
        DateTime? dtFrom = null, dtTo = null;
        if (!string.IsNullOrWhiteSpace(fromDate))
        {
            if (!TurboBWave1Helper.TryParseDate(fromDate, out var f))
                return new(false, 400, "ErrCarSv.Rpt_DMSSer_DealerNetPrice_Part_HQ", "Từ ngày không hợp lệ.", null);
            dtFrom = f.Date;
        }
        if (!string.IsNullOrWhiteSpace(toDate))
        {
            if (!TurboBWave1Helper.TryParseDate(toDate, out var t))
                return new(false, 400, "ErrCarSv.Rpt_DMSSer_DealerNetPrice_Part_HQ", "Đến ngày không hợp lệ.", null);
            dtTo = t.Date.AddDays(1);
        }
        if (dtFrom.HasValue && dtTo.HasValue && dtFrom.Value >= dtTo.Value)
            return new(false, 400, "ErrCarSv.Rpt_DMSSer_DealerNetPrice_Part_HQ", "Từ ngày không được lớn hơn Đến ngày.", null);

        var q = db.TSTMstParts.AsNoTracking().Where(x => x.TSTWarrantyPrice > 0);
        if (dtFrom.HasValue) q = q.Where(x => x.LUDTime >= dtFrom.Value);
        if (dtTo.HasValue) q = q.Where(x => x.LUDTime < dtTo.Value);

        var items = await q.OrderBy(x => x.TSTPartCode).ToListAsync();
        var rows = items.Select(x => new
        {
            x.TSTPartCode,
            x.TSTPrice,
            x.TSTPriceBefore,
            x.LUDTime,
            x.LUBy,
            x.VieName,
            x.VAT,
            x.Unit,
            x.DateEffect,
            x.TSTCost,
            x.VieNameHTC,
            x.TSTWarrantyPrice,
            x.TypeCode,
            x.GroupCode,
            x.UpdateDateTime,
            x.UpdateBy,
            x.MinOrderQuantity,
            x.Remark,
            x.EngName,
            x.TSTUnit,
            TSTUrgentPrice = x.TSTWarrantyPrice
        }).ToList();

        return new(true, 200, "0", "OK", new { lst_Rpt_DMSSer_DealerNetPrice_Part = rows });
    }
}

#endregion

#region 12. RptDMSSerPartsOrderDetail (RptDMSSerPartsOrderDetailController.cs)

public class TurboBWave1PartsOrderDetailRow
{
    public string OrderPartNo { get; set; } = "";
    public int PartID { get; set; }
    public string PartCode { get; set; } = "";
    public string VieName { get; set; } = "";
    public string EngName { get; set; } = "";
    public string Unit { get; set; } = "";
    public string DealerCode { get; set; } = "";
    public DateTime? ApprovedDate { get; set; }
    public decimal PriceVAT { get; set; }
    public decimal Quantity { get; set; }
    public string OrderPartType { get; set; } = "";
    public decimal Amount { get; set; }
}

public interface ITurboBWave1RptPartsOrderDetailService
{
    Task<SerApiResult<object>> SearchHQAsync(string? fromDate, string? toDate);
    Task<SerApiResult<string>> ExportSearchHQAsync(string? fromDate, string? toDate);
}

public class TurboBWave1RptPartsOrderDetailService(AppDbContext db) : ITurboBWave1RptPartsOrderDetailService
{
    private async Task<SerApiResult<List<TurboBWave1PartsOrderDetailRow>>> QueryAsync(string? fromDate, string? toDate, bool isExport)
    {
        var errFrom = isExport
            ? "ErrCarSv.Rpt_DMSSer_PartsOrderDetail_Part_ExportSearchHQ_InvalidFromDate"
            : "ErrCarSv.Rpt_DMSSer_PartsOrderDetail_Part_SearchHQ_InvalidFromDate";
        var errTo = isExport
            ? "ErrCarSv.Rpt_DMSSer_PartsOrderDetail_Part_ExportSearchHQ_InvalidToDate"
            : "ErrCarSv.Rpt_DMSSer_PartsOrderDetail_Part_SearchHQ_InvalidToDate";
        if (!TurboBWave1Helper.TryParseDate(fromDate, out var dtFrom))
            return new(false, 400, errFrom, "Từ ngày không hợp lệ.", null);

        DateTime? dtToBound = null;
        if (!string.IsNullOrWhiteSpace(toDate))
        {
            if (!TurboBWave1Helper.TryParseDate(toDate, out var dtTo) || dtFrom.Date > dtTo.Date)
                return new(false, 400, errTo, "Đến ngày không hợp lệ hoặc nhỏ hơn Từ ngày.", null);
            dtToBound = dtTo.Date.AddDays(1);
        }

        var from = dtFrom.Date;
        var q = db.SerOrderParts.AsNoTracking()
            .Include(o => o.Details)
            .Where(o => o.ApprDTime != null
                        && o.ApprDTime >= from
                        && o.OrderPartType == "TST"
                        && o.DeliveryFormCode == "2"
                        && (o.SupplierStatus == "2" || o.SupplierStatus == "4"));
        if (dtToBound.HasValue) q = q.Where(o => o.ApprDTime < dtToBound.Value);

        var orders = await q.OrderByDescending(o => o.ApprDTime).AsNoTracking().ToListAsync();
        var parts = await db.Parts.AsNoTracking().ToDictionaryAsync(p => p.Id);

        var rows = new List<TurboBWave1PartsOrderDetailRow>();
        foreach (var o in orders)
        {
            var orderNo = !string.IsNullOrWhiteSpace(o.OrderSuppierNo) ? o.OrderSuppierNo : o.OrderPartNo;
            foreach (var d in o.Details.Where(dt => dt.QtyAppr == dt.QtyOrd))
            {
                parts.TryGetValue(d.PartId, out var part);
                var qty = d.QtyAppr > 0 ? d.QtyAppr : d.QtyOrd;
                var priceVat = Math.Round(d.UPAfterDc * (1 + d.VAT / 100m), 2);
                rows.Add(new TurboBWave1PartsOrderDetailRow
                {
                    OrderPartNo = orderNo,
                    PartID = d.PartId,
                    PartCode = part?.Code ?? $"PT{d.PartId}",
                    VieName = part?.Name ?? "",
                    EngName = part?.EngName ?? "",
                    Unit = part?.Unit ?? "cái",
                    DealerCode = o.DealerCode ?? "",
                    ApprovedDate = o.ApprDTime,
                    PriceVAT = priceVat,
                    Quantity = qty,
                    OrderPartType = o.OrderPartType,
                    Amount = d.TPAfterVAT > 0 ? d.TPAfterVAT : Math.Round(priceVat * qty, 2)
                });
            }
        }
        return new(true, 200, "0", "OK", rows);
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? fromDate, string? toDate)
    {
        var r = await QueryAsync(fromDate, toDate, false);
        return r.Ok ? new(true, 200, "0", "OK", new { lst_Rpt_DMSSer_PartsOrderDetail_Part = r.Data }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchHQAsync(string? fromDate, string? toDate)
    {
        var r = await QueryAsync(fromDate, toDate, true);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var cols = new (string, Func<TurboBWave1PartsOrderDetailRow, object?>)[]
        {
            ("Số đơn hàng", x => x.OrderPartNo),
            ("Mã phụ tùng", x => x.PartCode),
            ("Tên phụ tùng (TV)", x => x.VieName),
            ("Tên phụ tùng (TA)", x => x.EngName),
            ("ĐVT", x => x.Unit),
            ("Mã đại lý", x => x.DealerCode),
            ("Ngày duyệt", x => x.ApprovedDate?.ToString("yyyy-MM-dd HH:mm")),
            ("Đơn giá sau VAT", x => x.PriceVAT),
            ("Số lượng", x => x.Quantity),
            ("Loại đơn hàng", x => x.OrderPartType),
            ("Thành tiền", x => x.Amount)
        };
        return new(true, 200, "0", "OK", TurboBWave1Helper.BuildCsv(cols, r.Data!));
    }
}

#endregion

#region 13. RptDMSSerRptDMSClaim (RptDMSSerRptDMSClaimController.cs)

public class TurboBWave1DMSClaimDetailRow
{
    public string DealerCode { get; set; } = "";
    public string CusName { get; set; } = "";
    public string CusCarPlateNo { get; set; } = "";
    public string CusCarFrameNo { get; set; } = "";
    public string CusCarModel { get; set; } = "";
    public string CusPhoneNo { get; set; } = "";
    public string ClaimNo { get; set; } = "";
    public string ClaimType { get; set; } = "";
    public string ClaimTypeDetail { get; set; } = "";
    public string ClaimLevel { get; set; } = "1";
    public string ReceiveDate { get; set; } = "";
    public string CusRequest { get; set; } = "";
    public string Rate { get; set; } = "";
}

public interface ITurboBWave1RptDMSClaimService
{
    Task<SerApiResult<object>> SearchHQAsync(string? tDateFrom, string? tDateTo, string? dealerCode);
    Task<SerApiResult<string>> ExportSearchHQAsync(string? tDateFrom, string? tDateTo, string? dealerCode);
}

public class TurboBWave1RptDMSClaimService(AppDbContext db) : ITurboBWave1RptDMSClaimService
{
    private async Task<SerApiResult<(object Summary, List<TurboBWave1DMSClaimDetailRow> Details)>> QueryAsync(
        string? tDateFrom, string? tDateTo, string? dealerCode, bool isExport)
    {
        var pfx = isExport ? "ErrCarSv.Rpt_DMSSer_Rpt_DMSClaim_ExportSearchHQ" : "ErrCarSv.Rpt_DMSSer_Rpt_DMSClaim_SearchHQ";
        if (string.IsNullOrWhiteSpace(dealerCode))
            return new(false, 400, $"{pfx}_DealerCodeEmpty", "Mã đại lý không được trống.", default);
        if (!TurboBWave1Helper.TryParseMonth(tDateFrom, out var mFrom))
            return new(false, 400, $"{pfx}_InvalidTDate_From", "Từ tháng không hợp lệ.", default);
        if (!TurboBWave1Helper.TryParseMonth(tDateTo, out var mTo))
            return new(false, 400, $"{pfx}_InvalidTDate_To", "Đến tháng không hợp lệ.", default);
        if (mFrom > mTo)
            return new(false, 400, $"{pfx}_Invalid_TDate_FromHaveLargeTDate_To", "Từ tháng không được lớn hơn Đến tháng.", default);
        if (mFrom.AddYears(1) < mTo)
            return new(false, 400, $"{pfx}_OnlyBeenSearchAboutFor1Year", "Chỉ được tìm kiếm trong khoảng thời gian 1 năm.", default);

        var dealerSet = dealerCode.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(d => d.ToUpperInvariant()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var allDealers = dealerSet.Contains("ALL");

        var toEnd = mTo.AddMonths(1);
        var claims = await db.IcicClaimByPlateNos.AsNoTracking()
            .Where(c => (c.ReceiveDate ?? c.CreatDate) >= mFrom && (c.ReceiveDate ?? c.CreatDate) < toEnd)
            .ToListAsync();
        if (!allDealers)
            claims = claims.Where(c => !string.IsNullOrEmpty(c.DealerCode) && dealerSet.Contains(c.DealerCode.ToUpperInvariant())).ToList();

        var cars = await db.Cars.AsNoTracking().Include(c => c.Customer).ToListAsync();
        var care24 = await db.SerCustomerCare24hs.AsNoTracking().ToListAsync();

        var totalSell = cars.Count(c =>
        {
            var dBuy = c.WarrantyRegistrationDate ?? c.DateBuyCar ?? c.CreatedDate;
            return dBuy >= mFrom && dBuy < toEnd
                   && (allDealers || (!string.IsNullOrEmpty(c.DealerCode) && dealerSet.Contains(c.DealerCode.ToUpperInvariant())));
        });
        int iCount42 = 0, iCount23 = 0;

        var details = claims.Select(cl =>
        {
            var car = cars.FirstOrDefault(x => string.Equals(x.Plate, cl.PlateNo, StringComparison.OrdinalIgnoreCase)
                                            || (!string.IsNullOrEmpty(cl.FrameNo) && string.Equals(x.Vin, cl.FrameNo, StringComparison.OrdinalIgnoreCase)));
            var isPdi = (cl.CusRequest ?? "").Contains("PDI", StringComparison.OrdinalIgnoreCase)
                        || (cl.CusRequest ?? "").Contains("trước khi giao", StringComparison.OrdinalIgnoreCase);
            var typeCode = isPdi ? "42" : "23";
            if (isPdi) iCount42++; else iCount23++;

            var care = care24.FirstOrDefault(x =>
                string.Equals(x.DealerCode, cl.DealerCode, StringComparison.OrdinalIgnoreCase)
                && string.Equals(x.PlateNo, cl.PlateNo, StringComparison.OrdinalIgnoreCase));
            var rawRate = care?.DanhGiaCuaKH ?? "Ok";
            var rateText = rawRate switch
            {
                "Good" => "Hài lòng",
                "NotGood" => "Không hài lòng",
                "Ok" => "Bình thường",
                _ => rawRate
            };

            return new TurboBWave1DMSClaimDetailRow
            {
                DealerCode = cl.DealerCode ?? "",
                CusName = car?.Customer?.Name ?? "Khách hàng",
                CusCarPlateNo = cl.PlateNo,
                CusCarFrameNo = cl.FrameNo ?? car?.Vin ?? "",
                CusCarModel = car?.Model ?? "",
                CusPhoneNo = car?.Customer?.Phone ?? "",
                ClaimNo = cl.ClaimNo,
                ClaimType = typeCode == "42" ? "Bán hàng - Kiểm tra xe trước khi giao" : "Dịch vụ - Chất lượng sửa chữa",
                ClaimTypeDetail = typeCode,
                ClaimLevel = "1",
                ReceiveDate = (cl.ReceiveDate ?? cl.CreatDate).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                CusRequest = cl.CusRequest ?? "",
                Rate = rateText
            };
        }).ToList();

        var tiLe = totalSell > 0 ? Math.Round((double)iCount42 / totalSell, 2) : 0.0;
        var summary = new
        {
            TotalSell = totalSell.ToString(CultureInfo.InvariantCulture),
            SLKNXeMoi = iCount42.ToString(CultureInfo.InvariantCulture),
            SLKNChatLuong = iCount23.ToString(CultureInfo.InvariantCulture),
            TiLe = tiLe.ToString("0.00", CultureInfo.InvariantCulture)
        };
        return new(true, 200, "0", "OK", (summary, details));
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? tDateFrom, string? tDateTo, string? dealerCode)
    {
        var r = await QueryAsync(tDateFrom, tDateTo, dealerCode, false);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        return new(true, 200, "0", "OK", new
        {
            Lst_Rpt_DMSSer_Rpt_DMSClaim = new[] { r.Data.Summary },
            Lst_DMSClaimByClaimTypeDetail = r.Data.Details
        });
    }

    public async Task<SerApiResult<string>> ExportSearchHQAsync(string? tDateFrom, string? tDateTo, string? dealerCode)
    {
        var r = await QueryAsync(tDateFrom, tDateTo, dealerCode, true);
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var cols = new (string, Func<TurboBWave1DMSClaimDetailRow, object?>)[]
        {
            ("Mã đại lý", x => x.DealerCode),
            ("Tên khách hàng", x => x.CusName),
            ("Biển số xe", x => x.CusCarPlateNo),
            ("VIN", x => x.CusCarFrameNo),
            ("Model", x => x.CusCarModel),
            ("Số ĐT", x => x.CusPhoneNo),
            ("Số khiếu nại", x => x.ClaimNo),
            ("Loại khiếu nại", x => x.ClaimType),
            ("Cấp độ", x => x.ClaimLevel),
            ("Ngày khiếu nại", x => x.ReceiveDate),
            ("Chi tiết khiếu nại", x => x.CusRequest),
            ("Đánh giá của KH", x => x.Rate)
        };
        return new(true, 200, "0", "OK", TurboBWave1Helper.BuildCsv(cols, r.Data.Details));
    }
}

#endregion

#region 14. RptDMSSerThongKeBaoHanhTheoModel (RptDMSSerThongKeBaoHanhTheoModelController.cs)

public class TurboBWave1BaoHanhTheoModelRow
{
    public string DealerCode { get; set; } = "";
    public string DealerName { get; set; } = "";
    public string Model_CarSv { get; set; } = "";
    public int CountVINBan { get; set; }
    public int CountVINConHanBH { get; set; }
    public int CountBH { get; set; }
    public decimal TotalAmount { get; set; }
}

public class TurboBWave1BaoHanhTheoModelDetailRow
{
    public string DealerCode { get; set; } = "";
    public string DealerName { get; set; } = "";
    public string ModelCode { get; set; } = "";
    public string ModelName { get; set; } = "";
    public int CarID { get; set; }
    public string VIN { get; set; } = "";
    public string DeliveryDate { get; set; } = "";
    public string Model_CarSv { get; set; } = "";
    public string OrginalCode { get; set; } = "";
    public string ExpiredDateWarranty { get; set; } = "";
    public string PlateNo { get; set; } = "";
    public int SSRCarID { get; set; }
    public string ROWNo { get; set; } = "";
    public string SRRDealerCode { get; set; } = "";
    public string SRRDealerName { get; set; } = "";
    public decimal TOTALAMOUNT { get; set; }
}

public interface ITurboBWave1RptThongKeBaoHanhTheoModelService
{
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? modelCode, string? deliveryDateFrom, string? deliveryDateTo);
    Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? modelCode, string? deliveryDateFrom, string? deliveryDateTo);
    Task<SerApiResult<string>> ExportDetailSearchHQAsync(string? dealerCode, string? modelCode, string? deliveryDateFrom, string? deliveryDateTo);
}

public class TurboBWave1RptThongKeBaoHanhTheoModelService(AppDbContext db) : ITurboBWave1RptThongKeBaoHanhTheoModelService
{
    private async Task<SerApiResult<(List<TurboBWave1BaoHanhTheoModelRow> Summary, List<TurboBWave1BaoHanhTheoModelDetailRow> Details)>> QueryAsync(
        string? dealerCode, string? modelCode, string? deliveryDateFrom, string? deliveryDateTo, string op)
    {
        if (!TurboBWave1Helper.TryParseDate(deliveryDateFrom, out var dtFrom))
            return new(false, 400, $"ErrCarSv.Rpt_DMSSer_ThongKeBaoHanhTheoModel_{op}_InvalidDeliveryDateFrom", "Ngày ĐK bảo hành từ không hợp lệ.", default);

        DateTime? dtToBound = null;
        if (!string.IsNullOrWhiteSpace(deliveryDateTo))
        {
            if (!TurboBWave1Helper.TryParseDate(deliveryDateTo, out var dtTo) || dtFrom.Date > dtTo.Date)
                return new(false, 400, $"ErrCarSv.Rpt_DMSSer_ThongKeBaoHanhTheoModel_{op}_InvalidDeliveryDateFrom", "Ngày ĐK bảo hành đến không hợp lệ hoặc nhỏ hơn Từ ngày.", default);
            dtToBound = dtTo.Date.AddDays(1);
        }

        var from = dtFrom.Date;
        var carQ = db.Cars.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode) && !string.Equals(dealerCode.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var patD = TurboBWave1Helper.LikePattern(dealerCode);
            carQ = carQ.Where(c => c.DealerCode != null && EF.Functions.Like(c.DealerCode, patD, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(modelCode))
        {
            var patM = TurboBWave1Helper.LikePattern(modelCode);
            carQ = carQ.Where(c => (c.ModelCode != null && EF.Functions.Like(c.ModelCode, patM, "\\"))
                                || EF.Functions.Like(c.Model, patM, "\\"));
        }

        var cars = await carQ.AsNoTracking().ToListAsync();
        cars = cars.Where(c =>
        {
            var dReg = c.WarrantyRegistrationDate ?? c.DateBuyCar ?? c.CreatedDate;
            return dReg >= from && (!dtToBound.HasValue || dReg < dtToBound.Value);
        }).ToList();

        var dealers = await db.MstDealers.AsNoTracking().Where(d => d.FlagDealerHTC == "1").ToListAsync();
        var htcSet = dealers.Select(d => d.DealerCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        cars = cars.Where(c => string.IsNullOrEmpty(c.DealerCode) || htcSet.Contains(c.DealerCode)).ToList();

        var reports = await db.SerROWarrantyReports.AsNoTracking()
            .Include(r => r.ServiceItems).Include(r => r.PartItems)
            .Where(r => r.WarrantyStatus == SerWarrantyStatusCode.Accepted)
            .ToListAsync();
        reports = reports.Where(r => !string.IsNullOrEmpty(r.DealerCode) && htcSet.Contains(r.DealerCode)).ToList();
        var vinOrgs = await db.MstVINModelOrginals.AsNoTracking().ToListAsync();
        var now = DateTime.Today;

        string DealerNameOf(string? dc) => dealers.FirstOrDefault(d => string.Equals(d.DealerCode, dc, StringComparison.OrdinalIgnoreCase))?.DealerName ?? dc ?? "";
        string ResolveModelCode(string? vin, string? modelCodeFallback, string modelFallback)
        {
            var mc = vinOrgs.FirstOrDefault(v => !string.IsNullOrEmpty(v.VINCode) && !string.IsNullOrEmpty(vin) && vin.StartsWith(v.VINCode, StringComparison.OrdinalIgnoreCase))?.ModelCode;
            return !string.IsNullOrWhiteSpace(mc) ? mc : (!string.IsNullOrWhiteSpace(modelCodeFallback) ? modelCodeFallback : modelFallback);
        }

        var details = new List<TurboBWave1BaoHanhTheoModelDetailRow>();
        foreach (var c in cars)
        {
            var cReps = reports.Where(r => r.CarId == c.Id || (!string.IsNullOrEmpty(c.Vin) && string.Equals(r.FrameNo, c.Vin, StringComparison.OrdinalIgnoreCase))).ToList();
            var dReg = c.WarrantyRegistrationDate ?? c.DateBuyCar ?? c.CreatedDate;
            var dExp = c.WarrantyExpiresDate ?? dReg.AddYears(3);
            var org = vinOrgs.FirstOrDefault(v => !string.IsNullOrEmpty(c.Vin) && c.Vin.StartsWith(v.VINCode, StringComparison.OrdinalIgnoreCase))?.OrginalCode ?? "VN";
            var mdlCode = ResolveModelCode(c.Vin, c.ModelCode, c.Model);

            if (cReps.Count == 0)
            {
                details.Add(new TurboBWave1BaoHanhTheoModelDetailRow
                {
                    DealerCode = c.DealerCode ?? "",
                    DealerName = DealerNameOf(c.DealerCode),
                    ModelCode = mdlCode,
                    ModelName = c.Model,
                    CarID = c.Id,
                    VIN = c.Vin ?? "",
                    DeliveryDate = dReg.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Model_CarSv = mdlCode,
                    OrginalCode = org,
                    ExpiredDateWarranty = dExp.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    PlateNo = c.Plate,
                    SSRCarID = 0,
                    ROWNo = "",
                    SRRDealerCode = "",
                    SRRDealerName = "",
                    TOTALAMOUNT = 0m
                });
            }
            else
            {
                foreach (var rep in cReps)
                {
                    details.Add(new TurboBWave1BaoHanhTheoModelDetailRow
                    {
                        DealerCode = c.DealerCode ?? "",
                        DealerName = DealerNameOf(c.DealerCode),
                        ModelCode = mdlCode,
                        ModelName = c.Model,
                        CarID = c.Id,
                        VIN = c.Vin ?? "",
                        DeliveryDate = dReg.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        Model_CarSv = mdlCode,
                        OrginalCode = org,
                        ExpiredDateWarranty = dExp.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        PlateNo = c.Plate,
                        SSRCarID = rep.CarId,
                        ROWNo = rep.ROWNo,
                        SRRDealerCode = rep.DealerCode ?? "",
                        SRRDealerName = DealerNameOf(rep.DealerCode),
                        TOTALAMOUNT = Math.Round(TurboBWave1Helper.WarrantyTotal(rep), 2)
                    });
                }
            }
        }

        var summary = cars.GroupBy(c => new { Dealer = c.DealerCode ?? "", Model = ResolveModelCode(c.Vin, c.ModelCode, c.Model) })
            .Select(g =>
            {
                var carIds = g.Select(x => x.Id).ToHashSet();
                var vins = g.Where(x => !string.IsNullOrEmpty(x.Vin)).Select(x => x.Vin!).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var gReps = reports.Where(r => carIds.Contains(r.CarId) || (!string.IsNullOrEmpty(r.FrameNo) && vins.Contains(r.FrameNo))).ToList();
                var conHan = g.Count(c => (c.WarrantyExpiresDate ?? (c.WarrantyRegistrationDate ?? c.CreatedDate).AddYears(3)) >= now);
                return new TurboBWave1BaoHanhTheoModelRow
                {
                    DealerCode = g.Key.Dealer,
                    DealerName = DealerNameOf(g.Key.Dealer),
                    Model_CarSv = g.Key.Model,
                    CountVINBan = g.Count(),
                    CountVINConHanBH = conHan,
                    CountBH = gReps.Count,
                    TotalAmount = Math.Round(gReps.Sum(TurboBWave1Helper.WarrantyTotal), 2)
                };
            }).OrderBy(x => x.DealerCode).ThenBy(x => x.Model_CarSv).ToList();

        return new(true, 200, "0", "OK", (summary, details));
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, string? modelCode, string? deliveryDateFrom, string? deliveryDateTo)
    {
        var r = await QueryAsync(dealerCode, modelCode, deliveryDateFrom, deliveryDateTo, "SearchHQ");
        return r.Ok ? new(true, 200, "0", "OK", new { lst_Rpt_DMSSer_ThongKeBaoHanhTheoModel = r.Data.Summary }) : new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
    }

    public async Task<SerApiResult<string>> ExportSearchHQAsync(string? dealerCode, string? modelCode, string? deliveryDateFrom, string? deliveryDateTo)
    {
        var r = await QueryAsync(dealerCode, modelCode, deliveryDateFrom, deliveryDateTo, "ExportSearchHQ");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var cols = new (string, Func<TurboBWave1BaoHanhTheoModelRow, object?>)[]
        {
            ("Mã đại lý", x => x.DealerCode),
            ("Tên đại lý", x => x.DealerName),
            ("Tên model", x => x.Model_CarSv),
            ("Tổng số xe đã bán", x => x.CountVINBan),
            ("Tổng số xe còn hạn bảo hành", x => x.CountVINConHanBH),
            ("Tổng vụ bảo hành", x => x.CountBH),
            ("Tổng giá trị bảo hành", x => x.TotalAmount)
        };
        return new(true, 200, "0", "OK", TurboBWave1Helper.BuildCsv(cols, r.Data.Summary));
    }

    public async Task<SerApiResult<string>> ExportDetailSearchHQAsync(string? dealerCode, string? modelCode, string? deliveryDateFrom, string? deliveryDateTo)
    {
        var r = await QueryAsync(dealerCode, modelCode, deliveryDateFrom, deliveryDateTo, "ExportDetailSearchHQ");
        if (!r.Ok) return new(false, r.HttpStatus, r.ErrorCode, r.Message, null);
        var cols = new (string, Func<TurboBWave1BaoHanhTheoModelDetailRow, object?>)[]
        {
            ("Mã đại lý bán xe", x => x.DealerCode),
            ("Tên đại lý bán xe", x => x.DealerName),
            ("Model", x => x.Model_CarSv),
            ("VIN", x => x.VIN),
            ("Ngày đăng ký bảo hành", x => x.DeliveryDate),
            ("Ngày hết hạn bảo hành", x => x.ExpiredDateWarranty),
            ("Biển số", x => x.PlateNo),
            ("Số BCBH", x => x.ROWNo),
            ("Tổng giá trị bảo hành", x => x.TOTALAMOUNT),
            ("Mã đại lý làm bảo hành", x => x.SRRDealerCode),
            ("Tên đại lý làm bảo hành", x => x.SRRDealerName)
        };
        return new(true, 200, "0", "OK", TurboBWave1Helper.BuildCsv(cols, r.Data.Details));
    }
}

#endregion
