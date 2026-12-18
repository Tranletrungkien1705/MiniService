using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstDealerTargetHeaderDto
{
    public string? TargetYear { get; set; }
}

public class MstDealerTargetDetailDto
{
    public string? TargetYear { get; set; }
    public string? DealerCode { get; set; }
    public string? DealerName { get; set; }
    public string? TargetMonth { get; set; }
    public string? TargetTypeCode { get; set; }
    public long? TargetValue { get; set; }
}

public class MstDealerTargetSaveRqDto
{
    public MstDealerTargetHeaderDto? Mst_DealerTarget { get; set; }
    public List<MstDealerTargetDetailDto>? Lst_Mst_DealerTargetDetail { get; set; }
}

public interface IMstDealerTargetService
{
    Task<SerPagedData<object>> SearchHQAsync(string? targetYear, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByTargetYearHQAsync(string? targetYear);
    Task<SerApiResult<object>> SaveHQAsync(MstDealerTargetSaveRqDto? rq, string actor);
    Task<SerApiResult<object>> DeleteDetailAsync(string? targetYear, string? dealerCode, string? targetMonth);
    Task<SerApiResult<object>> ImportAsync(List<MstDealerTargetDetailDto>? rows, string actor);
    Task<string> ExportTemplateCsvAsync();
}

/// <summary>
/// Port 1:1 MstDealerTargetController.cs (6 actions) &amp; BizCarSv.Master.cs — Mst_DealerTarget + Mst_DealerTargetDetail.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstDealerTargetController.cs
/// </summary>
public class MstDealerTargetService(AppDbContext db) : IMstDealerTargetService
{
    private static object ProjectHeader(MstDealerTarget t) => new
    {
        t.Id,
        t.TargetYear,
        t.CreatedBy,
        t.CreatedDateTime,
        t.UpdateBy,
        t.UpdateDateTime,
        t.LogLUBy,
        t.LogLUDateTime
    };

    private static object ProjectDetail(MstDealerTargetDetail d) => new
    {
        d.Id,
        d.DealerTargetId,
        d.TargetYear,
        d.DealerCode,
        d.DealerName,
        d.TargetMonth,
        d.TargetTypeCode,
        d.TargetValue,
        d.CreatedBy,
        d.CreatedDateTime,
        d.LogLUBy,
        d.LogLUDateTime
    };

    private static bool TryParseTargetMonth(string? raw, out DateTime dt, out string normalizedMonth)
    {
        dt = default;
        normalizedMonth = "";
        if (string.IsNullOrWhiteSpace(raw)) return false;
        var s = raw.Trim();
        if (!DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
            return false;
        normalizedMonth = new DateTime(dt.Year, dt.Month, 1).ToString("yyyy-MM-01");
        return true;
    }

    public async Task<SerPagedData<object>> SearchHQAsync(string? targetYear, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.MstDealerTargets.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(targetYear))
        {
            var yr = targetYear.Trim();
            // MstDealerTargetController.cs L139: GenEqualCondition2
            q = q.Where(x => x.TargetYear == yr);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.TargetYear)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var items = rows.Select(ProjectHeader).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByTargetYearHQAsync(string? targetYear)
    {
        if (string.IsNullOrWhiteSpace(targetYear))
            return new(false, 400, "ErrCarSv.MstDealerTarget_GetByTargetYearHQ_TargetYearEmpty", "Năm chỉ tiêu (TargetYear) không được trống.", null);

        var yr = targetYear.Trim();
        var headers = await db.MstDealerTargets.AsNoTracking()
            .Where(x => x.TargetYear == yr)
            .ToListAsync();

        var details = new List<MstDealerTargetDetail>();
        if (headers.Count > 0)
        {
            details = await db.MstDealerTargetDetails.AsNoTracking()
                .Where(x => x.TargetYear == yr)
                .OrderBy(x => x.DealerCode).ThenBy(x => x.TargetMonth).ThenBy(x => x.TargetTypeCode)
                .ToListAsync();

            var dealerMap = await db.MstDealers.AsNoTracking()
                .ToDictionaryAsync(d => d.DealerCode, d => d.DealerName);
            foreach (var d in details)
            {
                if (string.IsNullOrWhiteSpace(d.DealerName) && dealerMap.TryGetValue(d.DealerCode, out var dn))
                    d.DealerName = dn;
            }
        }

        return new(true, 200, "0", "OK", new
        {
            Lst_Mst_DealerTarget = headers.Select(ProjectHeader).ToList(),
            Lst_Mst_DealerTargetDetail = details.Select(ProjectDetail).ToList()
        });
    }

    public async Task<SerApiResult<object>> SaveHQAsync(MstDealerTargetSaveRqDto? rq, string actor)
    {
        if (rq == null || rq.Mst_DealerTarget == null)
            return new(false, 400, "ErrCarSv.MstDealerTarget_SaveHQ_InvalidInput", "Dữ liệu chỉ tiêu đại lý không hợp lệ.", null);

        if (string.IsNullOrWhiteSpace(rq.Mst_DealerTarget.TargetYear))
            return new(false, 400, "ErrCarSv.MstDealerTarget_SaveHQ_TargetYearIsEmpty", "Năm chỉ tiêu (TargetYear) không được trống.", null);

        var targetYearStr = rq.Mst_DealerTarget.TargetYear.Trim();
        if (!int.TryParse(targetYearStr, out var yrInt) || yrInt < 1900 || yrInt > 2100)
            return new(false, 400, "ErrCarSv.Mst_DealerTarget_Save_InvalidTargetYear", $"Năm chỉ tiêu '{targetYearStr}' không hợp lệ (1900..2100).", null);

        if (rq.Lst_Mst_DealerTargetDetail == null || rq.Lst_Mst_DealerTargetDetail.Count == 0)
            return new(false, 400, "ErrCarSv.MstDealerTarget_SaveHQ_LstMstDealerTargetDetailIsEmpty", "Danh sách chi tiết chỉ tiêu (Lst_Mst_DealerTargetDetail) không được trống.", null);

        var dealers = await db.MstDealers.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .ToDictionaryAsync(x => x.DealerCode, x => x.DealerName);
        var activeTypes = (await db.MstDealerTargetTypes.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .Select(x => x.TargetTypeCode)
            .ToListAsync()).ToHashSet();

        var normalizedDetails = new List<(string DealerCode, string DealerName, string TargetMonth, string TargetTypeCode, long TargetValue)>();
        foreach (var row in rq.Lst_Mst_DealerTargetDetail)
        {
            if (string.IsNullOrWhiteSpace(row.DealerCode))
                return new(false, 400, "ErrCarSv.MstDealerTarget_SaveHQ_DealerCodeIsEmpty", "Mã đại lý (DealerCode) không được trống.", null);

            var dc = row.DealerCode.Trim().ToUpperInvariant();
            if (!dealers.TryGetValue(dc, out var dealerName))
                return new(false, 400, "ErrCarSv.MstDealerTarget_Import_DealerCodeNotFound", $"Mã đại lý '{dc}' không tồn tại hoặc ngừng hoạt động.", null);

            if (string.IsNullOrWhiteSpace(row.TargetMonth))
                return new(false, 400, "ErrCarSv.MstDealerTarget_SaveHQ_TargetMonthIsEmpty", "Tháng chỉ tiêu (TargetMonth) không được trống.", null);

            if (!TryParseTargetMonth(row.TargetMonth, out var tmDate, out var normMonth))
                return new(false, 400, "ErrCarSv.MstDealerTarget_SaveHQ_InvalidTargetMonth", $"Tháng chỉ tiêu '{row.TargetMonth}' không hợp lệ.", null);

            if (tmDate.Year != yrInt)
                return new(false, 400, "ErrCarSv.Mst_DealerTarget_Save_Detail_TargetMonthNotMatch", $"Tháng '{normMonth}' không thuộc năm '{yrInt}'.", null);

            if (string.IsNullOrWhiteSpace(row.TargetTypeCode))
                return new(false, 400, "ErrCarSv.MstDealerTarget_SaveHQ_TargetTypeCodeIsEmpty", "Mã loại chỉ tiêu (TargetTypeCode) không được trống.", null);

            var ttc = row.TargetTypeCode.Trim().ToUpperInvariant();
            if (!activeTypes.Contains(ttc))
                return new(false, 400, "ErrHTC.Mst_DealerTargetType_CheckDB_TargetTypeCodeNotFound", $"Loại chỉ tiêu '{ttc}' không tồn tại hoặc ngừng hoạt động.", null);

            if (!row.TargetValue.HasValue)
                return new(false, 400, "ErrCarSv.MstDealerTarget_SaveHQ_TargetValueIsEmpty", "Giá trị chỉ tiêu (TargetValue) không được trống.", null);

            if (row.TargetValue.Value < 0)
                return new(false, 400, "ErrCarSv.MstDealerTarget_SaveHQ_InvalidTargetValue", "Giá trị chỉ tiêu (TargetValue) phải >= 0.", null);

            normalizedDetails.Add((dc, string.IsNullOrWhiteSpace(row.DealerName) ? dealerName : row.DealerName.Trim(), normMonth, ttc, row.TargetValue.Value));
        }

        var now = DateTime.Now;
        var header = await db.MstDealerTargets.Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.TargetYear == targetYearStr);
        if (header == null)
        {
            header = new MstDealerTarget
            {
                TargetYear = targetYearStr,
                CreatedBy = actor,
                CreatedDateTime = now,
                UpdateBy = actor,
                UpdateDateTime = now,
                LogLUBy = actor,
                LogLUDateTime = now
            };
            db.MstDealerTargets.Add(header);
            await db.SaveChangesAsync();
        }
        else
        {
            // Partial anti-wipe: giữ CreatedBy & CreatedDateTime
            header.UpdateBy = actor;
            header.UpdateDateTime = now;
            header.LogLUBy = actor;
            header.LogLUDateTime = now;
        }

        foreach (var (dc, dn, normMonth, ttc, val) in normalizedDetails)
        {
            var existing = await db.MstDealerTargetDetails.FirstOrDefaultAsync(x =>
                x.DealerTargetId == header.Id && x.DealerCode == dc && x.TargetMonth == normMonth && x.TargetTypeCode == ttc);
            if (existing == null)
            {
                db.MstDealerTargetDetails.Add(new MstDealerTargetDetail
                {
                    DealerTargetId = header.Id,
                    TargetYear = targetYearStr,
                    DealerCode = dc,
                    DealerName = dn,
                    TargetMonth = normMonth,
                    TargetTypeCode = ttc,
                    TargetValue = val,
                    CreatedBy = actor,
                    CreatedDateTime = now,
                    LogLUBy = actor,
                    LogLUDateTime = now
                });
            }
            else
            {
                // Giữ CreatedBy & CreatedDateTime như BizCarSv.Master.cs L86543
                existing.DealerName = dn;
                existing.TargetValue = val;
                existing.LogLUBy = actor;
                existing.LogLUDateTime = now;
            }
        }

        await db.SaveChangesAsync();
        return await GetByTargetYearHQAsync(targetYearStr);
    }

    public async Task<SerApiResult<object>> DeleteDetailAsync(string? targetYear, string? dealerCode, string? targetMonth)
    {
        if (string.IsNullOrWhiteSpace(targetYear))
            return new(false, 400, "ErrCarSv.MstDealerTarget_DeleteDetail_TargetYearIsEmpty", "Năm chỉ tiêu (TargetYear) không được trống.", null);
        if (string.IsNullOrWhiteSpace(dealerCode))
            return new(false, 400, "ErrCarSv.MstDealerTarget_DeleteDetail_DealerCodeIsEmpty", "Mã đại lý (DealerCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(targetMonth))
            return new(false, 400, "ErrCarSv.MstDealerTarget_DeleteDetail_TargetMonthIsEmpty", "Tháng chỉ tiêu (TargetMonth) không được trống.", null);

        var yr = targetYear.Trim();
        var dc = dealerCode.Trim().ToUpperInvariant();
        var tm = TryParseTargetMonth(targetMonth, out _, out var norm) ? norm : targetMonth.Trim();

        var matches = await db.MstDealerTargetDetails
            .Where(x => x.TargetYear == yr && x.DealerCode == dc && x.TargetMonth == tm)
            .ToListAsync();
        if (matches.Count == 0)
            return new(false, 404, "ErrCarSv.Mst_DealerTargetDetail_CheckDB_TargetYearDetailNotFound", $"Không tìm thấy chi tiết chỉ tiêu ({yr}, {dc}, {tm}).", null);

        db.MstDealerTargetDetails.RemoveRange(matches);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { deleted = matches.Count, TargetYear = yr, DealerCode = dc, TargetMonth = tm });
    }

    public async Task<SerApiResult<object>> ImportAsync(List<MstDealerTargetDetailDto>? rows, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.MstDealerTarget_Import_InvalidExcelFile", "Danh sách import chỉ tiêu đại lý không được trống.", null);

        var dealers = await db.MstDealers.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .ToDictionaryAsync(x => x.DealerCode, x => x.DealerName);
        var activeTypes = (await db.MstDealerTargetTypes.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .Select(x => x.TargetTypeCode)
            .ToListAsync()).ToHashSet();

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var valid = new List<object>();

        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.DealerCode))
                return new(false, 400, "ErrCarSv.MstDealerTarget_Import_DealerCodeIsEmpty", "Mã đại lý không được trống.", null);

            var dc = r.DealerCode.Trim().ToUpperInvariant();
            if (!dealers.TryGetValue(dc, out var dn))
                return new(false, 400, "ErrCarSv.MstDealerTarget_Import_DealerCodeNotFound", $"Không tìm thấy đại lý '{dc}'.", null);

            if (string.IsNullOrWhiteSpace(r.TargetMonth))
                return new(false, 400, "ErrCarSv.MstDealerTarget_Import_TargetMonthIsEmpty", "Tháng chỉ tiêu không được trống.", null);

            if (!TryParseTargetMonth(r.TargetMonth, out var tmDt, out var normMonth))
                return new(false, 400, "ErrCarSv.MstDealerTarget_Import_InvalidTargetMonth", $"Tháng '{r.TargetMonth}' không hợp lệ.", null);

            if (!string.IsNullOrWhiteSpace(r.TargetYear) && r.TargetYear.Trim() != tmDt.Year.ToString())
                return new(false, 400, "ErrCarSv.Mst_DealerTarget_Save_Detail_TargetMonthNotMatch", $"Tháng '{normMonth}' không thuộc năm '{r.TargetYear.Trim()}'.", null);

            if (string.IsNullOrWhiteSpace(r.TargetTypeCode))
                return new(false, 400, "ErrCarSv.MstDealerTarget_Import_ColumnNotFound", "Thiếu cột loại chỉ tiêu (TargetTypeCode).", null);

            var ttc = r.TargetTypeCode.Trim().ToUpperInvariant();
            if (!activeTypes.Contains(ttc))
                return new(false, 400, "ErrCarSv.MstDealerTarget_Import_ColumnNotFound", $"Loại chỉ tiêu '{ttc}' không hợp lệ.", null);

            if (!r.TargetValue.HasValue)
                return new(false, 400, "ErrCarSv.MstDealerTarget_Import_ValueIsNotInteger", "Giá trị chỉ tiêu phải là số nguyên.", null);
            if (r.TargetValue.Value < 0)
                return new(false, 400, "ErrCarSv.MstDealerTarget_Import_InvalidValue", "Giá trị chỉ tiêu phải >= 0.", null);

            var key = $"{dc}|{normMonth}|{ttc}";
            if (!seen.Add(key))
                return new(false, 400, "ErrCarSv.MstDealerTarget_Import_DuplicateData", $"Dữ liệu bị lặp trong danh sách import ({dc}, {normMonth}, {ttc}).", null);

            valid.Add(new
            {
                TargetYear = string.IsNullOrWhiteSpace(r.TargetYear) ? tmDt.Year.ToString() : r.TargetYear.Trim(),
                DealerCode = dc,
                DealerName = dn,
                TargetMonth = normMonth,
                TargetTypeCode = ttc,
                TargetValue = r.TargetValue.Value
            });
        }

        // Lưu tự động theo năm nếu có TargetYear đồng nhất
        var yearGroups = rows.GroupBy(r => string.IsNullOrWhiteSpace(r.TargetYear) && TryParseTargetMonth(r.TargetMonth, out var dt, out _) ? dt.Year.ToString() : (r.TargetYear ?? "").Trim());
        foreach (var grp in yearGroups)
        {
            var res = await SaveHQAsync(new MstDealerTargetSaveRqDto
            {
                Mst_DealerTarget = new MstDealerTargetHeaderDto { TargetYear = grp.Key },
                Lst_Mst_DealerTargetDetail = grp.ToList()
            }, actor);
            if (!res.Ok) return res;
        }

        return new(true, 200, "0", "OK", new { Lst_Mst_DealerTargetDetail = valid });
    }

    public async Task<string> ExportTemplateCsvAsync()
    {
        var types = await db.MstDealerTargetTypes.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.Idx)
            .ToListAsync();
        var sb = new StringBuilder();
        var cols = new List<string> { "DealerCode", "TargetMonth(yyyy-MM-01)" };
        cols.AddRange(types.Select(t => t.TargetTypeCode));
        sb.AppendLine(string.Join(",", cols));
        return sb.ToString();
    }
}
