using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

// =========================================================================
// 1. DashboardController -> IDashboardCanonicalService
// =========================================================================
/// <summary>
/// Giao diện dịch vụ tổng hợp số liệu bảng điều hành đại lý (DAY/MONTH/QUARTER/YEAR và 12 tháng).
/// </summary>
public interface IDashboardCanonicalService
{
    /// <summary>Lấy dữ liệu tổng hợp dashboard theo mã đại lý.</summary>
    Task<SerApiResult<object>> GetDLAsync(string? dealerCode);

    /// <summary>Tình trạng xưởng lúc này: xe theo khâu, việc gấp, khoang.</summary>
    Task<SerApiResult<object>> GetWorkshopAsync(string? dealerCode);
}

/// <summary>
/// Port 1:1 DashboardController.cs (GetDL) — Tổng hợp chỉ số Dashboard (DAY/MONTH/QUARTER/YEAR + 12 tháng).
/// </summary>
public class DashboardCanonicalService(AppDbContext db) : IDashboardCanonicalService
{
    private static readonly (string Key, ROStatus[] Statuses)[] Stages =
    [
        ("quote", [ROStatus.Created, ROStatus.Printed]),
        ("part", [ROStatus.Wait4Part, ROStatus.HasPart]),
        ("ready", [ROStatus.HasRO]),
        ("repair", [ROStatus.InGarage]),
        ("check", [ROStatus.Repaired]),
        ("deliver", [ROStatus.CheckEnd, ROStatus.Paid])
    ];

    public async Task<SerApiResult<object>> GetWorkshopAsync(string? dealerCode)
    {
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        var now = DateTime.Now;
        var open = db.ROs.AsNoTracking().Where(r => r.Status != ROStatus.Finished && r.Status != ROStatus.Rejected && r.Status != ROStatus.NotResponding);
        var parts = db.Parts.AsNoTracking().Where(p => p.IsActive == "1" && p.OnHand <= p.MinStock && p.Quantity <= p.MinStock);
        var cavities = db.SerCavities.AsNoTracking().Where(c => c.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dc))
        {
            open = open.Where(r => r.DealerCode == dc);
            parts = parts.Where(p => p.DealerCode == dc || string.IsNullOrEmpty(p.DealerCode));
            cavities = cavities.Where(c => c.DealerCode == dc);
        }

        var count = await open.GroupBy(r => r.Status).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
        var late = open.Where(r => r.ExpectedDelivery < now);
        var lateIds = await late.OrderBy(r => r.ExpectedDelivery).ThenBy(r => r.Id).Select(r => r.Id).Take(4).ToListAsync();
        // Xe vào xưởng sớm nhất của từng khâu; chờ phụ tùng lấy 3 xe cho danh sách việc gấp.
        var first = new Dictionary<ROStatus, List<(int Id, DateTime At)>>();
        foreach (var s in count.Keys)
            first[s] = (await open.Where(r => r.Status == s).OrderBy(r => r.IntakeAt ?? r.CreatedAt).ThenBy(r => r.Id).Select(r => new { r.Id, At = r.IntakeAt ?? r.CreatedAt }).Take(3).ToListAsync()).Select(x => (x.Id, x.At)).ToList();
        var ids = first.Values.SelectMany(x => x).Select(x => x.Id).Concat(lateIds).Distinct().ToList();
        var rows = await db.ROs.AsNoTracking().Where(r => ids.Contains(r.Id)).Select(r => new
        {
            r.Id, RONo = r.Code, PlateNo = r.PlateNo ?? r.Car.Plate, CusName = r.CusName ?? r.Customer.Name, ModelName = r.ModelName ?? r.Car.Model,
            Status = SerRoStageCode.ToCode(r.Status), CheckInDate = r.IntakeAt ?? r.CreatedAt, r.ExpectedDelivery
        }).ToDictionaryAsync(r => r.Id);
        var stages = new List<object>();
        foreach (var (key, statuses) in Stages)
        {
            var oldest = statuses.SelectMany(s => first.GetValueOrDefault(s, [])).OrderBy(x => x.At).ThenBy(x => x.Id).FirstOrDefault().Id;
            stages.Add(new
            {
                Key = key,
                Codes = string.Join(",", statuses.Select(SerRoStageCode.ToCode)),
                Count = statuses.Sum(s => count.GetValueOrDefault(s)),
                Oldest = rows.GetValueOrDefault(oldest)
            });
        }

        return new(true, 200, "0", null, new
        {
            Stages = stages,
            Late = new { Count = await late.CountAsync(), Items = lateIds.Select(id => rows[id]) },
            WaitPart = new { Count = count.GetValueOrDefault(ROStatus.Wait4Part), Items = first.GetValueOrDefault(ROStatus.Wait4Part, []).Select(x => rows[x.Id]) },
            LowStock = new
            {
                Count = await parts.CountAsync(),
                Items = await parts.OrderBy(p => p.OnHand - p.MinStock).ThenBy(p => p.Id).Take(4).Select(p => new { p.Id, p.Code, p.Name, p.Unit, p.OnHand, p.MinStock }).ToListAsync()
            },
            Bays = await cavities.CountAsync()
        });
    }

    /// <summary>Tổng hợp lượt RO, doanh thu công, doanh thu phụ tùng và chỉ tiêu theo kỳ và 12 tháng.</summary>
    public async Task<SerApiResult<object>> GetDLAsync(string? dealerCode)
    {
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        var now = DateTime.Now;
        var year = now.Year.ToString();

        // Mọi kỳ trên bảng đều nằm trong năm nay.
        var yearStart = new DateTime(now.Year, 1, 1);
        var nextYear = yearStart.AddYears(1);
        var rosQ = db.ROs.AsNoTracking().Where(r => r.Status != ROStatus.Wait4Part && r.Status != ROStatus.HasPart && r.Status != ROStatus.NotResponding && r.Status != ROStatus.Rejected);
        var quotesQ = db.SerInvQuotes.AsNoTracking().Include(q => q.Items).Where(q => q.CreatedDate >= yearStart && q.CreatedDate < nextYear);
        var stockOutsQ = db.SerInvStockOuts.AsNoTracking().Where(so => so.Status == "3" && so.QuoteId != null);
        var targetsQ = db.MstDealerTargetDetails.AsNoTracking().Where(t => t.TargetYear == year);

        if (!string.IsNullOrWhiteSpace(dc))
        {
            rosQ = rosQ.Where(r => r.DealerCode == dc);
            quotesQ = quotesQ.Where(q => q.DealerCode == dc);
            stockOutsQ = stockOutsQ.Where(so => so.DealerCode == dc);
            targetsQ = targetsQ.Where(t => t.DealerCode == dc);
        }

        var created = await rosQ.Where(r => r.CreatedAt >= yearStart && r.CreatedAt < nextYear)
            .GroupBy(r => r.CreatedAt.Date).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync();
        var money = await rosQ.RevenueByDayAsync(yearStart, nextYear);
        var delivered = await rosQ.DeliveredByDayAsync(yearStart, nextYear);
        var quotes = await quotesQ.Where(q => stockOutsQ.Any(so => so.QuoteId == q.Id)).ToListAsync();
        var targets = await targetsQ.ToListAsync();

        var monthStart = new DateTime(now.Year, now.Month, 1);
        var qMonth = ((now.Month - 1) / 3) * 3 + 1;
        var quarterStart = new DateTime(now.Year, qMonth, 1);

        // Lượt giao xe: chỉ lệnh đã giao, tính theo ngày giao. Tiền tính theo ngày thu.
        int Delivered(DateTime from, DateTime to) => delivered.Where(x => x.Key >= from && x.Key <= to).Sum(x => x.Value);

        object BuildBucket(string type, DateTime from, DateTime to)
        {
            var rCreated = created.Where(x => x.Day >= from && x.Day <= to).Sum(x => x.Count);
            var days = money.Where(x => x.Day >= from && x.Day <= to).ToList();
            var svcBefore = days.Sum(x => x.LaborBefore);
            var svcAfter = days.Sum(x => x.LaborAfter);
            var partBefore = days.Sum(x => x.PartBefore);
            var partAfter = days.Sum(x => x.PartAfter);

            var qBucket = quotes.Where(q => q.CreatedDate >= from && q.CreatedDate <= to).ToList();
            decimal qBefore = 0m, qAfter = 0m;
            foreach (var q in qBucket)
            {
                foreach (var p in q.Items)
                {
                    var sub = p.Quantity * p.Price * p.Factor;
                    qBefore += sub;
                    qAfter += sub + sub * (p.VAT / 100m);
                }
            }

            var mFrom = from.ToString("yyyy-MM-01");
            var mTo = to.ToString("yyyy-MM-01");
            var tBucket = targets.Where(t => string.CompareOrdinal(t.TargetMonth, mFrom) >= 0 && string.CompareOrdinal(t.TargetMonth, mTo) <= 0).ToList();
            var tLdv = (decimal)tBucket.Where(t => t.TargetTypeCode is "RO_COUNT" or "LDV").Sum(t => t.TargetValue);
            // Chỉ tiêu đặt theo tháng: thẻ NGÀY lấy phần một ngày, giống báo cáo HQ.
            if (type == "DAY") tLdv = Math.Round(tLdv / DateTime.DaysInMonth(from.Year, from.Month), 2);
            var tDtdv = (decimal)tBucket.Where(t => t.TargetTypeCode is "LAB_REV" or "SVC_REV" or "DTDVSC").Sum(t => t.TargetValue);
            var tDtpt = (decimal)tBucket.Where(t => t.TargetTypeCode is "PART_REV" or "DTPTBN").Sum(t => t.TargetValue);

            var totalAmt = svcAfter + partAfter + qAfter;
            return new
            {
                DealerCode = string.IsNullOrWhiteSpace(dc) ? "ALL" : dc,
                Type = type,
                QtyROCreated = rCreated,
                QtyROFinished = Delivered(from, to),
                TotalAmountService = Math.Round(svcBefore, 2),
                TotalAmountServiceVAT = Math.Round(svcAfter, 2),
                TotalAmountPart = Math.Round(partBefore, 2),
                TotalAmountPartVAT = Math.Round(partAfter, 2),
                TotalAmount = Math.Round(totalAmt, 2),
                TotalAmountPartQuote = Math.Round(qBefore, 2),
                TotalAmountPartQuoteVAT = Math.Round(qAfter, 2),
                TargetLDV = tLdv,
                TargetDTDVSC = tDtdv,
                TargetDTPTBN = tDtpt,
                TargetPercentLDV = tLdv > 0 ? Math.Round(Delivered(from, to) * 100m / tLdv, 2) : 0m,
                TargetPercentDTDVSC = tDtdv > 0 ? Math.Round(totalAmt * 100m / tDtdv, 2) : 0m,
                TargetPercentDTPTBN = tDtpt > 0 ? Math.Round(qAfter * 100m / tDtpt, 2) : 0m
            };
        }

        var listDashboard = new List<object>
        {
            BuildBucket("DAY", now.Date, now.Date.AddDays(1).AddTicks(-1)),
            BuildBucket("MONTH", monthStart, monthStart.AddMonths(1).AddTicks(-1)),
            BuildBucket("QUARTER", quarterStart, quarterStart.AddMonths(3).AddTicks(-1)),
            BuildBucket("YEAR", yearStart, yearStart.AddYears(1).AddTicks(-1))
        };

        var listMonth = new List<object>();
        for (int m = 1; m <= 12; m++)
        {
            var mStart = new DateTime(now.Year, m, 1);
            var mEnd = mStart.AddMonths(1).AddTicks(-1);
            var mKey = mStart.ToString("yyyy-MM-01");
            var amt = money.Where(x => x.Day >= mStart && x.Day <= mEnd).Sum(x => x.After);
            var qBucket = quotes.Where(q => q.CreatedDate >= mStart && q.CreatedDate <= mEnd).ToList();
            decimal qAfter = 0m;
            foreach (var q in qBucket)
                foreach (var p in q.Items)
                {
                    var sub = p.Quantity * p.Price * p.Factor;
                    qAfter += sub + sub * (p.VAT / 100m);
                }

            var tLdv = (decimal)targets.Where(t => t.TargetMonth == mKey && (t.TargetTypeCode is "RO_COUNT" or "LDV")).Sum(t => t.TargetValue);
            var tDtdv = (decimal)targets.Where(t => t.TargetMonth == mKey && (t.TargetTypeCode is "LAB_REV" or "SVC_REV" or "DTDVSC")).Sum(t => t.TargetValue);

            listMonth.Add(new
            {
                DealerCode = string.IsNullOrWhiteSpace(dc) ? "ALL" : dc,
                MonthCode = $"T{m:00}",
                DateMonth = mStart.ToString("MM/yyyy"),
                TargetLDV = tLdv,
                TargetDTDVSC = tDtdv,
                QtyROFinished = Delivered(mStart, mEnd),
                TotalAmount = Math.Round(amt + qAfter, 2),
                TotalAmountPartQuoteVAT = Math.Round(qAfter, 2)
            });
        }

        return new(true, 200, "0", null, new { List_Dashboard = listDashboard, List_Dashboard_Month = listMonth });
    }
}

// =========================================================================
// 2. SerROHistoryController -> ISerROHistoryService
// =========================================================================
public class SerROHistoryCreateDto
{
    public string? DealerCode { get; set; }
    public int ROID { get; set; }
    public string? RONo { get; set; }
    public string? Status { get; set; }
    public DateTime? HistoryDate { get; set; }
    public string? Note { get; set; }
}

public interface ISerROHistoryService
{
    Task<SerApiResult<object>> GetForRORejectAsync(int? roId, string? status, string? dealerCode);
    Task<SerApiResult<object>> CreateDLAsync(SerROHistoryCreateDto? rq, string? scopedDealer, string actor);
}

/// <summary>
/// Port 1:1 SerROHistoryController.cs (GetForROReject) — Lịch sử báo giá bị từ chối / chuyển trạng thái (Ser_ROHistory).
/// </summary>
public class SerROHistoryService(AppDbContext db) : ISerROHistoryService
{
    public async Task<SerApiResult<object>> GetForRORejectAsync(int? roId, string? status, string? dealerCode)
    {
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        if (roId.HasValue && roId.Value > 0 && !string.IsNullOrWhiteSpace(dc))
        {
            var roExists = await db.ROs.AsNoTracking().AnyAsync(r => r.Id == roId.Value && r.DealerCode == dc);
            var histExists = await db.SerROHistories.AsNoTracking().AnyAsync(h => h.ROID == roId.Value && h.DealerCode == dc);
            if (!roExists && !histExists)
                return new(false, 404, "ErrCarSv.Ser_ROHistory_NotFound", $"Không tìm thấy lịch sử báo giá ROID={roId.Value} thuộc đại lý {dc}.", null);
        }

        var q = db.SerROHistories.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dc)) q = q.Where(x => x.DealerCode == dc);
        if (roId.HasValue && roId.Value > 0) q = q.Where(x => x.ROID == roId.Value);
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            q = q.Where(x => x.Status == st);
        }

        var items = await q.OrderByDescending(x => x.HistoryDate).ThenByDescending(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.DealerCode,
                x.ROID,
                x.RONo,
                x.Status,
                x.HistoryDate,
                x.Note,
                x.CreatedBy,
                x.CreatedDate
            }).ToListAsync();

        return new(true, 200, "0", null, new { lst_Ser_ROHistory = items });
    }

    public async Task<SerApiResult<object>> CreateDLAsync(SerROHistoryCreateDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || rq.ROID <= 0)
            return new(false, 400, "ErrCarSv.Ser_RO_NotFound", "ROID không hợp lệ.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var roQ = db.ROs.Where(r => r.Id == rq.ROID);
            if (!string.IsNullOrWhiteSpace(dc)) roQ = roQ.Where(r => r.DealerCode == dc);
            var ro = await roQ.FirstOrDefaultAsync();
            if (ro == null)
                return new(false, 404, "ErrCarSv.Ser_RO_NotFound", $"Không tìm thấy ROID={rq.ROID}.", null);

            var entity = new SerROHistory
            {
                DealerCode = string.IsNullOrWhiteSpace(dc) ? (ro.DealerCode ?? "") : dc,
                ROID = ro.Id,
                RONo = string.IsNullOrWhiteSpace(rq.RONo) ? ro.Code : rq.RONo.Trim(),
                Status = string.IsNullOrWhiteSpace(rq.Status) ? "REJ" : rq.Status.Trim().ToUpperInvariant(),
                HistoryDate = rq.HistoryDate ?? DateTime.Now,
                Note = rq.Note?.Trim(),
                CreatedBy = actor,
                CreatedDate = DateTime.Now
            };
            db.SerROHistories.Add(entity);
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return new(true, 200, "0", "Đã ghi lịch sử báo giá.", new
            {
                entity.Id,
                entity.DealerCode,
                entity.ROID,
                entity.RONo,
                entity.Status,
                entity.HistoryDate,
                entity.Note
            });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }
}

// =========================================================================
// 3. SerInvStockOutOrderServiceController -> ISerInvStockOutOrderServiceService
// =========================================================================
public interface ISerInvStockOutOrderServiceService
{
    Task<SerPagedData<object>> SearchAsync(
        string? dealerCode, string? stockOutOrderNo, string? cusName,
        DateTime? stockOutOrderTimeFrom, DateTime? stockOutOrderTimeTo,
        string? flagPending, string? flagAccept, string? flagRejected, string? flagFinish,
        bool isWh, int pageIndex, int pageSize);
}

/// <summary>
/// Port 1:1 SerInvStockOutOrderServiceController.cs (SearchDL, SearchWHDL) — Yêu cầu xuất kho cho dịch vụ (StockOutType = "1").
/// </summary>
public class SerInvStockOutOrderServiceService(AppDbContext db) : ISerInvStockOutOrderServiceService
{
    public async Task<SerPagedData<object>> SearchAsync(
        string? dealerCode, string? stockOutOrderNo, string? cusName,
        DateTime? stockOutOrderTimeFrom, DateTime? stockOutOrderTimeTo,
        string? flagPending, string? flagAccept, string? flagRejected, string? flagFinish,
        bool isWh, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.SerInvStockOutOrders.AsNoTracking()
            .Where(x => x.StockOutType == "1"); // TConst.Ser_StockOutType.StockService = "1"

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(stockOutOrderNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(stockOutOrderNo);
            q = q.Where(x => EF.Functions.Like(x.StockOutOrderNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = SerDebitPaymentCore.LikePattern(cusName);
            q = q.Where(x => x.CusName != null && EF.Functions.Like(x.CusName, pat, "\\"));
        }
        if (stockOutOrderTimeFrom.HasValue)
            q = q.Where(x => x.StockOutOrderTime >= stockOutOrderTimeFrom.Value.Date);
        if (stockOutOrderTimeTo.HasValue)
            q = q.Where(x => x.StockOutOrderTime <= stockOutOrderTimeTo.Value.Date.AddDays(1).AddTicks(-1));

        var hasAnyFlag = flagPending == "1" || flagAccept == "1" || flagRejected == "1" || flagFinish == "1";
        if (hasAnyFlag)
        {
            var allowed = new List<string>();
            if (flagPending == "1") allowed.Add("1");
            if (flagAccept == "1") { allowed.Add("2"); allowed.Add("6"); }
            if (flagRejected == "1") { allowed.Add("3"); allowed.Add("5"); }
            if (flagFinish == "1") { allowed.Add("3"); allowed.Add("7"); }
            q = q.Where(x => allowed.Contains(x.Status));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.StockOutOrderTime).ThenByDescending(x => x.Id)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .Select(x => new
            {
                stockOutOrderID = x.Id,
                x.Id,
                x.DealerCode,
                x.StockOutOrderNo,
                x.StockOutOrderTime,
                x.RequestDeliveryTime,
                x.Priority,
                x.Description,
                x.BackOrderIndex,
                x.Status,
                x.UserCode,
                x.CusID,
                x.CusName,
                x.ROID,
                x.RONo,
                x.StockOutType,
                x.QuoteID,
                x.StockOutID,
                x.StockNo,
                x.StockName,
                x.PlateNo,
                x.CreatedDate,
                x.CreatedBy,
                IsWh = isWh
            }).AsNoTracking().ToListAsync();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Cast<object>().ToList(), pageIndex, pageSize, total, pageCount);
    }
}

// =========================================================================
// 4. SerInvStockOutOrderStockOutController -> ISerInvStockOutOrderStockOutService
// =========================================================================
public interface ISerInvStockOutOrderStockOutService
{
    Task<SerApiResult<object>> GetByROIDDLAsync(int? roId, string? dealerCode);
}

/// <summary>
/// Port 1:1 SerInvStockOutOrderStockOutController.cs (GetByROIDDL) — Liên kết lệnh xuất kho và phiếu xuất kho theo ROID.
/// </summary>
public class SerInvStockOutOrderStockOutService(AppDbContext db) : ISerInvStockOutOrderStockOutService
{
    public async Task<SerApiResult<object>> GetByROIDDLAsync(int? roId, string? dealerCode)
    {
        if (!roId.HasValue || roId.Value <= 0)
            return new(false, 400, "ErrCarSv.SerInvStockOutOrderStockOutOut_GetByROIDDL_ROIDEmpty", "ROID không được bỏ trống.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        if (!string.IsNullOrWhiteSpace(dc))
        {
            var roOwned = await db.ROs.AsNoTracking().AnyAsync(r => r.Id == roId.Value && r.DealerCode == dc);
            var linkOwned = await db.SerInvStockOutOrderStockOuts.AsNoTracking().AnyAsync(x => x.ROID == roId.Value && x.DealerCode == dc);
            if (!roOwned && !linkOwned)
                return new(false, 404, "ErrCarSv.Ser_RO_NotFound", $"Không tìm thấy liên kết phiếu xuất của ROID={roId.Value} thuộc đại lý {dc}.", null);
        }

        var q = db.SerInvStockOutOrderStockOuts.AsNoTracking().Where(x => x.ROID == roId.Value);
        if (!string.IsNullOrWhiteSpace(dc)) q = q.Where(x => x.DealerCode == dc);

        var items = await q.OrderBy(x => x.Id).Select(x => new
        {
            stockOutOrderStockOutID = x.Id,
            x.Id,
            x.DealerCode,
            x.ROID,
            x.StockOutOrderNo,
            x.StockOutOrderID,
            x.StockOutNo,
            x.StockOutID,
            x.CreatedBy,
            x.CreatedDate
        }).ToListAsync();

        return new(true, 200, "0", null, new { Lst_Ser_Inv_StockOutOrderStockOut = items });
    }
}

// =========================================================================
// 5. SupportDealerController -> ISupportDealerService
// =========================================================================
public class SupportUpdateModelDto
{
    public string? DealerCode { get; set; }
    public int ROID { get; set; }
    public string? ModelID { get; set; }
}

public class SupportUpdateWarrantyForRoDto
{
    public string? DealerCode { get; set; }
    public string? RONo { get; set; }
}

public interface ISupportDealerService
{
    Task<SerPagedData<object>> ListDLAsync(string? dealerCode, string? keyword, int pageIndex, int pageSize);
    Task<SerApiResult<object>> UpdateModelDLAsync(SupportUpdateModelDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> UpdateWarrantyForRoDLAsync(SupportUpdateWarrantyForRoDto? rq, string? scopedDealer, string actor);
}

/// <summary>
/// Port 1:1 SupportDealerController.cs (NPPUpdateModelDL, NPPUpdateWarrantyForRODL) — Đại lý cập nhật Model/Bảo hành cho RO.
/// </summary>
public class SupportDealerService(AppDbContext db) : ISupportDealerService
{
    public async Task<SerPagedData<object>> ListDLAsync(string? dealerCode, string? keyword, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 15;
        if (pageIndex < 0) pageIndex = 0;

        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        var q = db.ROs.AsNoTracking().Include(r => r.Car).Include(r => r.Customer).AsQueryable();
        if (!string.IsNullOrWhiteSpace(dc)) q = q.Where(r => r.DealerCode == dc);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = SerDebitPaymentCore.LikePattern(keyword);
            q = q.Where(r => EF.Functions.Like(r.Code, pat, "\\")
                          || (r.PlateNo != null && EF.Functions.Like(r.PlateNo, pat, "\\"))
                          || (r.FrameNo != null && EF.Functions.Like(r.FrameNo, pat, "\\"))
                          || (r.CusName != null && EF.Functions.Like(r.CusName, pat, "\\")));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(r => r.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var items = rows.Select(r => (object)new
        {
            roID = r.Id,
            roNo = r.Code,
            r.DealerCode,
            plateNo = !string.IsNullOrWhiteSpace(r.PlateNo) ? r.PlateNo : r.Car?.Plate,
            frameNo = !string.IsNullOrWhiteSpace(r.FrameNo) ? r.FrameNo : r.Car?.Vin,
            cusName = !string.IsNullOrWhiteSpace(r.CusName) ? r.CusName : r.Customer?.Name,
            r.ModelID,
            r.ModelCode,
            modelName = !string.IsNullOrWhiteSpace(r.ModelName) ? r.ModelName : r.Car?.Model,
            warrantyRegistrationDate = r.WarrantyRegistrationDate ?? r.Car?.WarrantyRegistrationDate,
            warrantyExpiresDate = r.WarrantyExpiresDate ?? r.Car?.WarrantyExpiresDate,
            warrantyKM = r.WarrantyKM ?? r.Car?.WarrantyKM,
            status = SerRoStageCode.ToCode(r.Status),
            statusName = SerRoStageCode.StatusNameVi(r.Status),
            modifyDate = r.ModifyDate,
            modifyBy = r.ModifyBy
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> UpdateModelDLAsync(SupportUpdateModelDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportDealerApprAutoDL_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (rq.ROID <= 0)
            return new(false, 400, "ErrCarSv.SupportNPPUpdateModel_ROIDEmpty", "ROID không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.ModelID))
            return new(false, 400, "ErrCarSv.SupportNPPUpdateModel_ModelIDEmpty", "ModelID không được trống.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var roQ = db.ROs.Include(r => r.Car).Where(r => r.Id == rq.ROID);
            if (!string.IsNullOrWhiteSpace(dc)) roQ = roQ.Where(r => r.DealerCode == dc);
            var ro = await roQ.FirstOrDefaultAsync();
            if (ro == null)
                return new(false, 404, "ErrCarSv.Ser_RO_NotFound", $"Không tìm thấy ROID={rq.ROID}.", null);

            var mid = rq.ModelID.Trim();
            var model = await db.SerMstModels.AsNoTracking().FirstOrDefaultAsync(m => m.ModelCode == mid || m.Id.ToString() == mid);
            ro.ModelID = mid;
            if (model != null)
            {
                ro.ModelCode = model.ModelCode;
                ro.ModelName = model.ModelName;
                if (!string.IsNullOrWhiteSpace(model.TradeMarkCode)) ro.TradeMarkCode = model.TradeMarkCode;
            }
            if (ro.Car != null)
            {
                ro.Car.ModelID = mid;
                if (model != null)
                {
                    ro.Car.ModelCode = model.ModelCode;
                    ro.Car.Model = model.ModelName;
                    if (!string.IsNullOrWhiteSpace(model.TradeMarkCode)) ro.Car.TradeMarkCode = model.TradeMarkCode;
                }
                ro.Car.LogLUBy = actor;
                ro.Car.LogLUDateTime = DateTime.Now;
            }
            ro.ModifyBy = actor;
            ro.ModifyDate = DateTime.Now;

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return new(true, 200, "0", "Đã cập nhật ModelID cho RO.", new
            {
                Lst_Ser_RO = new[]
                {
                    new { ro.Id, ROID = ro.Id, RONo = ro.Code, ro.DealerCode, ro.ModelID, ro.ModelCode, ro.ModelName, ro.PlateNo, ro.FrameNo }
                }
            });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> UpdateWarrantyForRoDLAsync(SupportUpdateWarrantyForRoDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportDealerApprAutoDL_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.RONo))
            return new(false, 400, "ErrCarSv.SupportNPPUpdateWarrantyForRO_RONoEmpty", "RONo không được trống.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        var roNo = rq.RONo.Trim();
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var roQ = db.ROs.Include(r => r.Car).Where(r => r.Code == roNo);
            if (!string.IsNullOrWhiteSpace(dc)) roQ = roQ.Where(r => r.DealerCode == dc);
            var ro = await roQ.FirstOrDefaultAsync();
            if (ro == null)
                return new(false, 404, "ErrCarSv.Ser_RO_NotFound", $"Không tìm thấy báo giá {roNo}.", null);

            if (ro.Car != null)
            {
                if (ro.Car.WarrantyRegistrationDate.HasValue) ro.WarrantyRegistrationDate = ro.Car.WarrantyRegistrationDate;
                if (ro.Car.WarrantyExpiresDate.HasValue) ro.WarrantyExpiresDate = ro.Car.WarrantyExpiresDate;
                if (ro.Car.WarrantyKM.HasValue) ro.WarrantyKM = ro.Car.WarrantyKM;
            }
            ro.ModifyBy = actor;
            ro.ModifyDate = DateTime.Now;

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return new(true, 200, "0", "Đã đồng bộ thông tin bảo hành từ Ser_Car sang Ser_RO.", new
            {
                Lst_Ser_RO = new[]
                {
                    new
                    {
                        ro.Id, ROID = ro.Id, RONo = ro.Code, ro.DealerCode, ro.PlateNo, ro.FrameNo,
                        ro.WarrantyRegistrationDate, ro.WarrantyExpiresDate, ro.WarrantyKM
                    }
                }
            });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }
}

// =========================================================================
// 6. SupportNPPController -> ISupportNPPService
// =========================================================================
public interface ISupportNPPService
{
    Task<SerApiResult<object>> GetByQuotationNoHQAsync(string? quotationNo);
    Task<SerApiResult<object>> UpdateModelHQAsync(int? roId, string? modelId, string actor);
    Task<SerApiResult<object>> UpdateWarrantyForRoHQAsync(string? roNo, string actor);
    Task<SerApiResult<object>> GetWarrantyForCarHQAsync(string? vin);
}

/// <summary>
/// Port 1:1 SupportNPPController.cs (GetByQUATATIONNOHQ, UpdateModel, UpdateWarrantyForRO, GetWarrantyForCar) — Nghiệp vụ hỗ trợ NPP/HQ.
/// </summary>
public class SupportNPPService(AppDbContext db, ISupportDealerService dealerSvc) : ISupportNPPService
{
    public async Task<SerApiResult<object>> GetByQuotationNoHQAsync(string? quotationNo)
    {
        if (string.IsNullOrWhiteSpace(quotationNo))
            return new(false, 400, "ErrCarSv.SupportNPPUpdateWarrantyForRO_RONoEmpty", "Số báo giá không được trống.", null);

        var code = quotationNo.Trim();
        var ro = await db.ROs.AsNoTracking().Include(r => r.Car).FirstOrDefaultAsync(r => r.Code == code);
        if (ro == null)
            return new(false, 404, "ErrCarSv.Ser_RO_NotFound", $"Không tìm thấy báo giá {code}.", null);

        return new(true, 200, "0", null, new
        {
            Lst_Ser_RO = new[]
            {
                new
                {
                    ROID = ro.Id, RONo = ro.Code, ro.DealerCode, ro.CusName, ro.PlateNo, ro.FrameNo,
                    ro.ModelID, ro.ModelCode, ro.ModelName, ro.Status, ro.IntakeAt,
                    ro.Car?.WarrantyRegistrationDate, ro.Car?.WarrantyExpiresDate, ro.Car?.WarrantyKM
                }
            }
        });
    }

    public Task<SerApiResult<object>> UpdateModelHQAsync(int? roId, string? modelId, string actor)
    {
        if (!roId.HasValue || roId.Value <= 0)
            return Task.FromResult(new SerApiResult<object>(false, 400, "ErrCarSv.SupportNPPUpdateModel_ROIDEmpty", "ROID không được trống.", null));
        if (string.IsNullOrWhiteSpace(modelId))
            return Task.FromResult(new SerApiResult<object>(false, 400, "ErrCarSv.SupportNPPUpdateModel_ModelIDEmpty", "ModelID không được trống.", null));

        return dealerSvc.UpdateModelDLAsync(new SupportUpdateModelDto { ROID = roId.Value, ModelID = modelId }, null, actor);
    }

    public Task<SerApiResult<object>> UpdateWarrantyForRoHQAsync(string? roNo, string actor)
    {
        if (string.IsNullOrWhiteSpace(roNo))
            return Task.FromResult(new SerApiResult<object>(false, 400, "ErrCarSv.SupportNPPUpdateWarrantyForRO_RONoEmpty", "RONo không được trống.", null));

        return dealerSvc.UpdateWarrantyForRoDLAsync(new SupportUpdateWarrantyForRoDto { RONo = roNo }, null, actor);
    }

    public async Task<SerApiResult<object>> GetWarrantyForCarHQAsync(string? vin)
    {
        if (string.IsNullOrWhiteSpace(vin))
            return new(false, 400, "ErridNCarService.Ser_Car_HTCUpdateWarrantyDate_SerCarNotFound", "VIN không được trống.", null);

        var key = vin.Trim();
        var cars = await db.Cars.AsNoTracking()
            .Where(c => c.Vin == key || c.Plate == key)
            .Select(c => new
            {
                CarID = c.Id,
                c.DealerCode,
                FrameNo = c.Vin,
                PlateNo = c.Plate,
                c.ModelID,
                c.ModelCode,
                ModelName = c.Model,
                c.DateBuyCar,
                c.WarrantyRegistrationDate,
                c.WarrantyExpiresDate,
                c.CusConfirmedWarrantyDate,
                c.WarrantyKM
            }).ToListAsync();

        if (cars.Count == 0)
            return new(false, 404, "ErridNCarService.Ser_Car_HTCUpdateWarrantyDate_SerCarNotFound", $"Không tìm thấy xe có VIN/Biển số {key}.", null);

        return new(true, 200, "0", null, new { Lst_Ser_Car = cars });
    }
}

// =========================================================================
// 7. TSTPartController -> ITSTPartService
// =========================================================================
public interface ITSTPartService
{
    Task<SerApiResult<object>> SearchAsync(string? partCode, bool isHq);
    Task<SerApiResult<object>> SearchForProductDLAsync(
        string? actualReceiptDTimeFrom, string? actualReceiptDTimeTo,
        string? ifInvOutNo, string? orderDlNo, string? shpNoteNo, string? partCode,
        string? dealerCode, int pageIndex, int pageSize);
}

/// <summary>
/// Port 1:1 TSTPartController.cs (Search, SearchHQ, SearchForProductDL) — Tra cứu phụ tùng TST &amp; chi tiết giao hàng Shp_ShippingNoteDtl.
/// </summary>
public class TSTPartService(AppDbContext db) : ITSTPartService
{
    public async Task<SerApiResult<object>> SearchAsync(string? partCode, bool isHq)
    {
        if (string.IsNullOrWhiteSpace(partCode))
        {
            var err = isHq
                ? "ErridNCarService.TSTPart_SearchHQ_InvalidPartCodeNullOrEmpty"
                : "ErridNCarService.TSTPart_Search_InvalidPartCodeNullOrEmpty";
            return new(false, 400, err, "Mã phụ tùng không được bỏ trống.", null);
        }

        var codes = partCode.Split(new[] { "\r\n", "\n", "," }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (codes.Count == 0)
        {
            var err = isHq
                ? "ErridNCarService.TSTPart_SearchHQ_InvalidTSTPartCodeListNullOrEmpty"
                : "ErridNCarService.TSTPart_Search_InvalidTSTPartCodeListNullOrEmpty";
            return new(false, 400, err, "Danh sách mã phụ tùng không hợp lệ.", null);
        }

        if (codes.Count > 10)
        {
            var err = isHq
                ? "ErridNCarService.TSTPart_SearchHQ_TSTPartCodeIsMax"
                : "ErridNCarService.TSTPart_Search_TSTPartCodeIsMax";
            return new(false, 400, err, "Số lượng mã phụ tùng tra cứu tối đa là 10 mã.", null);
        }

        var lookups = await db.MstProductLookups.AsNoTracking()
            .Where(x => codes.Contains(x.ProductCodeUser))
            .Select(x => new
            {
                x.ProductCodeUser, x.ProductName, x.UnitCode, x.UnitName,
                x.QtyOrderMin, x.VATRate, x.Remark, x.ProductCodeUserOld, x.ProductCodeUserNew, x.CarType
            }).ToListAsync();

        var prices = await db.MstProductLookupPrices.AsNoTracking()
            .Where(x => codes.Contains(x.ProductCodeUser))
            .Select(x => new
            {
                x.ProductCodeUser, x.OrderType, x.OrderTypeName, x.ChannelCode, x.PriceBeforeVAT
            }).ToListAsync();

        var invs = await db.MstProductLookupInvs.AsNoTracking()
            .Where(x => codes.Contains(x.ProductCodeUser))
            .Select(x => new
            {
                x.ProductCodeUser, x.QtyDA, x.QtyCM, x.QtyHM
            }).ToListAsync();

        return new(true, 200, "0", null, new
        {
            List_Mst_Product_Lookup = lookups,
            List_Mst_Product_LookupPrice = prices,
            List_Mst_Product_LookupInv = invs
        });
    }

    public async Task<SerApiResult<object>> SearchForProductDLAsync(
        string? actualReceiptDTimeFrom, string? actualReceiptDTimeTo,
        string? ifInvOutNo, string? orderDlNo, string? shpNoteNo, string? partCode,
        string? dealerCode, int pageIndex, int pageSize)
    {
        if (string.IsNullOrWhiteSpace(actualReceiptDTimeFrom))
            return new(false, 400, "ErridNCarService.TSTPart_SearchForProductDL_ActualReceiptDTimeFromIsEmpty", "Ngày duyệt phiếu từ không được bỏ trống.", null);

        if (!DateTime.TryParse(actualReceiptDTimeFrom, out var dateFrom))
            return new(false, 400, "ErridNCarService.TSTPart_SearchForProductDL_InvalidActualReceiptDTimeFrom", "Ngày duyệt phiếu từ không hợp lệ.", null);

        DateTime dateTo;
        if (!string.IsNullOrWhiteSpace(actualReceiptDTimeTo))
        {
            if (!DateTime.TryParse(actualReceiptDTimeTo, out dateTo))
                return new(false, 400, "ErridNCarService.TSTPart_SearchForProductDL_InvalidActualReceiptDTimeTo", "Ngày duyệt phiếu đến không hợp lệ.", null);
            if (dateFrom > dateTo)
                return new(false, 400, "ErridNCarService.TSTPart_SearchForProductDL_ActualReceiptDTimeFromIsBiggerThanActualReceiptDTimeTo", "Ngày từ không được lớn hơn ngày đến.", null);
            if ((dateTo - dateFrom).TotalDays > 30)
                return new(false, 400, "ErridNCarService.TSTPart_SearchForProductDL_InvalidPeriod", "Khoảng thời gian tìm kiếm tối đa 30 ngày.", null);
        }
        else
        {
            dateTo = dateFrom.AddDays(30);
        }

        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var dFrom = dateFrom.Date;
        var dTo = dateTo.Date.AddDays(1).AddTicks(-1);
        var q = db.ShpShippingNoteDtls.AsNoTracking()
            .Where(x => x.ActualReceiptDTimeUTC >= dFrom && x.ActualReceiptDTimeUTC <= dTo);

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(ifInvOutNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(ifInvOutNo);
            q = q.Where(x => x.IF_InvOutNo != null && EF.Functions.Like(x.IF_InvOutNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(orderDlNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(orderDlNo);
            q = q.Where(x => x.OrderDLNo != null && EF.Functions.Like(x.OrderDLNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(shpNoteNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(shpNoteNo);
            q = q.Where(x => EF.Functions.Like(x.ShpNoteNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pat = SerDebitPaymentCore.LikePattern(partCode);
            q = q.Where(x => EF.Functions.Like(x.ProductCodeUser, pat, "\\"));
        }

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.ActualReceiptDTimeUTC).ThenByDescending(x => x.Id)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .Select(x => new
            {
                x.ProductCodeUser, x.ProductName, x.UnitCode, x.UnitName, x.VATRate,
                x.ShpNoteNo, x.PackageCode, x.ProductCode, x.OrderDLNoSys, x.OrderDLNo,
                x.Quantity, x.IF_InvOutNo, x.VATRateCode, x.ActualReceiptDTimeUTC,
                x.UPAfterDC, x.TPAfterDC, x.ValVAT, x.TPAfterVAT, x.ApprDTimeUTC,
                x.DealerCode, x.DealerName, x.PartID, x.BalanceLocationCode, x.BalanceLocationID
            }).AsNoTracking().ToListAsync();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new(true, 200, "0", null, new SerPagedData<object>(items.Cast<object>().ToList(), pageIndex, pageSize, total, pageCount));
    }
}
