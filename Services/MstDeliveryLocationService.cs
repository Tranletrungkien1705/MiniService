using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstDeliveryLocationDto
{
    public string? DeliveryLocationCode { get; set; }
    public string? DeliveryLocationName { get; set; }
    public string? DealerCode { get; set; }
    public string? DealerName { get; set; }
    public string? FlagActive { get; set; }
}

public interface IMstDeliveryLocationService
{
    Task<SerPagedData<object>> SearchHQAsync(string? deliveryLocationCode, string? dealerCode, string? deliveryLocationName, string? flagActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(string? deliveryLocationCode, string? dealerCode, string? deliveryLocationName, string? flagActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode);
    Task<SerApiResult<object>> CreateAsync(MstDeliveryLocationDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(MstDeliveryLocationDto? rq, string? colsUpd, string actor);
    Task<SerApiResult<object>> DeleteAsync(string? deliveryLocationCode, string? dealerCode);
    Task<SerApiResult<object>> ImportExcelAsync(List<MstDeliveryLocationDto>? rows, string actor);
    Task<string> BuildExportCsvAsync(string? deliveryLocationCode, string? dealerCode, string? deliveryLocationName, string? flagActive);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 MstDeliveryLocationController.cs (9 actions) &amp; BizCarSv.Master.cs — Mst_DeliveryLocation (7 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstDeliveryLocationController.cs
/// </summary>
public partial class MstDeliveryLocationService(AppDbContext db) : IMstDeliveryLocationService
{
    [GeneratedRegex("^[a-zA-Z0-9._-]+$")]
    private static partial Regex ValidCodeRegex();

    private static object Project(MstDeliveryLocation x) => new
    {
        x.Id,
        x.DeliveryLocationCode,
        x.DeliveryLocationName,
        x.DealerCode,
        x.DealerName,
        x.FlagActive,
        x.LogLUDateTime,
        x.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchHQAsync(string? deliveryLocationCode, string? dealerCode, string? deliveryLocationName, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        // MstDeliveryLocationController.cs L152-155: == trên Code/DealerCode/FlagActive, LIKE trên DeliveryLocationName
        var q = db.MstDeliveryLocations.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(deliveryLocationCode))
        {
            var code = deliveryLocationCode.Trim();
            q = q.Where(x => x.DeliveryLocationCode == code);
        }
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(deliveryLocationName))
        {
            var pat = $"%{deliveryLocationName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.DeliveryLocationName, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.DeliveryLocationCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1);
    }

    public async Task<SerPagedData<object>> SearchDLAsync(string? deliveryLocationCode, string? dealerCode, string? deliveryLocationName, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        // MstDeliveryLocationController.cs L380-383: GenLikeCondition2Percent trên cả 4 trường + scope DealerCode của đại lý
        var q = db.MstDeliveryLocations.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(deliveryLocationCode))
        {
            var pat = $"%{deliveryLocationCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.DeliveryLocationCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var pat = $"%{dealerCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.DealerCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(deliveryLocationName))
        {
            var pat = $"%{deliveryLocationName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.DeliveryLocationName, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var pat = $"%{flagActive.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.FlagActive, pat));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.DeliveryLocationCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1);
    }

    public async Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode)
    {
        var q = db.MstDeliveryLocations.AsNoTracking().Where(x => x.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var rows = await q.OrderBy(x => x.DeliveryLocationCode).AsNoTracking().ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Mst_DeliveryLocation = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> CreateAsync(MstDeliveryLocationDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.MstDeliveryLocation_Create", "Dữ liệu địa điểm giao hàng không hợp lệ.", null);

        if (string.IsNullOrWhiteSpace(rq.DeliveryLocationCode)
            || rq.DeliveryLocationCode.Trim().Length > 50
            || !ValidCodeRegex().IsMatch(rq.DeliveryLocationCode.Trim()))
            return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Check_InvalidDeliveryLocationCode", "Mã địa điểm giao hàng (DeliveryLocationCode) không hợp lệ.", null);

        if (string.IsNullOrWhiteSpace(rq.DealerCode))
            return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Add_InvalidDealerCode", "Mã đại lý (DealerCode) không được trống.", null);

        if (string.IsNullOrWhiteSpace(rq.DeliveryLocationName) || rq.DeliveryLocationName.Trim().Length > 200)
            return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Add_InvalidDeliveryLocationName", "Tên địa điểm (DeliveryLocationName) không hợp lệ (1..200 ký tự).", null);

        var code = rq.DeliveryLocationCode.Trim().ToUpperInvariant();
        var dc = rq.DealerCode.Trim().ToUpperInvariant();
        var dealer = await db.MstDealers.AsNoTracking().FirstOrDefaultAsync(d => d.DealerCode == dc);
        if (dealer == null)
            return new(false, 400, "ErrCarSv.CommonAppData_MstDealerNotFound", $"Mã đại lý '{dc}' không tồn tại.", null);
        if (dealer.FlagActive != "1")
            return new(false, 400, "ErrHTC.CommonAppData_InvalidFlagActiveMstDealerNotMatch", $"Đại lý '{dc}' đang ngừng hoạt động.", null);

        if (await db.MstDeliveryLocations.AnyAsync(x => x.DeliveryLocationCode == code && x.DealerCode == dc))
            return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Create_DeliveryLocationCodeExist", $"Mã địa điểm '{code}' của đại lý '{dc}' đã tồn tại.", null);

        var dealerName = string.IsNullOrWhiteSpace(rq.DealerName) ? dealer.DealerName : rq.DealerName.Trim();

        var entity = new MstDeliveryLocation
        {
            DeliveryLocationCode = code,
            DeliveryLocationName = rq.DeliveryLocationName.Trim(),
            DealerCode = dc,
            DealerName = dealerName,
            FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
            LogLUDateTime = DateTime.Now,
            LogLUBy = actor
        };
        db.MstDeliveryLocations.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(MstDeliveryLocationDto? rq, string? colsUpd, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Update", "Dữ liệu cập nhật địa điểm giao hàng không hợp lệ.", null);

        if (string.IsNullOrWhiteSpace(rq.DeliveryLocationCode))
            return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Update_DeliveryLocationCodeNotEmpty", "Mã địa điểm (DeliveryLocationCode) không được trống.", null);

        if (string.IsNullOrWhiteSpace(rq.DeliveryLocationName))
            return new(false, 400, "ErrCarSv.MstDeliveryLocation_Update_DeliveryLocationNameNotEmpty", "Tên địa điểm (DeliveryLocationName) không được trống.", null);

        if (rq.DeliveryLocationName.Trim().Length > 200)
            return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Update_InvalidDeliveryLocationName", "Tên địa điểm không được vượt quá 200 ký tự.", null);

        var code = rq.DeliveryLocationCode.Trim().ToUpperInvariant();
        var dc = string.IsNullOrWhiteSpace(rq.DealerCode) ? null : rq.DealerCode.Trim().ToUpperInvariant();
        var entity = dc != null
            ? await db.MstDeliveryLocations.FirstOrDefaultAsync(x => x.DeliveryLocationCode == code && x.DealerCode == dc)
            : await db.MstDeliveryLocations.FirstOrDefaultAsync(x => x.DeliveryLocationCode == code);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Mst_DeliveryLocation_CheckDB_DeliveryLocationNotFound", $"Không tìm thấy địa điểm '{code}'.", null);

        var hasCols = !string.IsNullOrWhiteSpace(colsUpd);
        var cols = (colsUpd ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant()).ToHashSet();

        // Partial PUT anti-wipe: tôn trọng ColsUpd và giữ nguyên trường không truyền
        if (!hasCols || cols.Contains("DELIVERYLOCATIONNAME"))
            entity.DeliveryLocationName = rq.DeliveryLocationName.Trim();
        if ((!hasCols || cols.Contains("FLAGACTIVE")) && !string.IsNullOrWhiteSpace(rq.FlagActive))
            entity.FlagActive = rq.FlagActive.Trim();
        if (rq.DealerName != null)
            entity.DealerName = rq.DealerName.Trim();
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(string? deliveryLocationCode, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(deliveryLocationCode))
            return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Delete", "Mã địa điểm (DeliveryLocationCode) không được trống.", null);

        var code = deliveryLocationCode.Trim().ToUpperInvariant();
        var dc = string.IsNullOrWhiteSpace(dealerCode) ? null : dealerCode.Trim().ToUpperInvariant();
        var entity = dc != null
            ? await db.MstDeliveryLocations.FirstOrDefaultAsync(x => x.DeliveryLocationCode == code && x.DealerCode == dc)
            : await db.MstDeliveryLocations.FirstOrDefaultAsync(x => x.DeliveryLocationCode == code);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Mst_DeliveryLocation_CheckDB_DeliveryLocationNotFound", $"Không tìm thấy địa điểm '{code}'.", null);

        db.MstDeliveryLocations.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { DeliveryLocationCode = entity.DeliveryLocationCode, DealerCode = entity.DealerCode });
    }

    public async Task<SerApiResult<object>> ImportExcelAsync(List<MstDeliveryLocationDto>? rows, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Import_InvalidExcelFileEmpty", "Danh sách import địa điểm giao hàng trống.", null);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var dealers = await db.MstDealers.AsNoTracking().ToDictionaryAsync(d => d.DealerCode, d => d.DealerName);
        var imported = new List<object>();

        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.DeliveryLocationCode))
                return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Import_DeliveryLocationCodeNotEmpty", "Mã địa điểm không được trống.", null);
            if (string.IsNullOrWhiteSpace(r.DealerCode))
                return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Import_DealerCodeNotEmpty", "Mã đại lý không được trống.", null);

            var code = r.DeliveryLocationCode.Trim().ToUpperInvariant();
            var dc = r.DealerCode.Trim().ToUpperInvariant();
            if (code.Length > 50 || !ValidCodeRegex().IsMatch(code))
                return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Import_InvalidDeliveryLocationCode", $"Mã địa điểm '{code}' không hợp lệ.", null);
            if (string.IsNullOrWhiteSpace(r.DeliveryLocationName))
                return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Import_LocationNameNotEmpty", "Tên địa điểm không được trống.", null);
            if (r.DeliveryLocationName.Trim().Length > 200)
                return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Import_InvalidDeliveryLocationName", "Tên địa điểm không được quá 200 ký tự.", null);
            if (!seen.Add($"{dc}|{code}"))
                return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Import_InvalidDuplicate", $"Mã địa điểm '{code}' bị lặp.", null);
            if (!dealers.TryGetValue(dc, out var dn))
                return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Import_DealerCodeNotExist", $"Đại lý '{dc}' không tồn tại.", null);
            if (await db.MstDeliveryLocations.AnyAsync(x => x.DeliveryLocationCode == code && x.DealerCode == dc))
                return new(false, 400, "ErrCarSv.Mst_DeliveryLocation_Import_DeliveryLocationCodeExist", $"Mã địa điểm '{code}' của đại lý '{dc}' đã tồn tại.", null);

            var e = new MstDeliveryLocation
            {
                DeliveryLocationCode = code,
                DeliveryLocationName = r.DeliveryLocationName.Trim(),
                DealerCode = dc,
                DealerName = dn,
                FlagActive = "1",
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            };
            db.MstDeliveryLocations.Add(e);
            imported.Add(Project(e));
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { count = imported.Count, items = imported });
    }

    public async Task<string> BuildExportCsvAsync(string? deliveryLocationCode, string? dealerCode, string? deliveryLocationName, string? flagActive)
    {
        // MstDeliveryLocationController.cs L1559: DeliveryLocationCode LIKE, DealerCode ==, DeliveryLocationName LIKE, FlagActive ==
        var q = db.MstDeliveryLocations.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(deliveryLocationCode))
        {
            var pat = $"%{deliveryLocationCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.DeliveryLocationCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(deliveryLocationName))
        {
            var pat = $"%{deliveryLocationName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.DeliveryLocationName, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }
        var rows = await q.OrderBy(x => x.DeliveryLocationCode).Take(5000).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("DeliveryLocationCode,DeliveryLocationName,DealerCode,DealerName,FlagActive");
        foreach (var item in rows)
            sb.AppendLine($"{Csv(item.DeliveryLocationCode)},{Csv(item.DeliveryLocationName)},{Csv(item.DealerCode)},{Csv(item.DealerName)},{Csv(item.FlagActive)}");
        return sb.ToString();
    }

    public string BuildTemplateCsv() => "DeliveryLocationCode,DeliveryLocationName,DealerCode\r\n";

    private static string Csv(object? v)
    {
        var s = v?.ToString() ?? "";
        return s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
    }
}
