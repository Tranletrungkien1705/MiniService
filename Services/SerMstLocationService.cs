using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstLocationDto
{
    public int? LocationID { get; set; }
    public string? LocationCode { get; set; }
    public string? LocationName { get; set; }
    public int? LocationType { get; set; }
    public int? LocationSurface { get; set; }
    public int? LocationHight { get; set; }
    public string? StockNo { get; set; }
    public string? DealerCode { get; set; }
    public string? IsActive { get; set; }
}

public interface ISerMstLocationService
{
    Task<SerPagedData<object>> SearchHQAsync(int? locationId, string? locationCode, string? dealerCode, string? locationName, string? locationType, string? isActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(int? locationId, string? locationCode, string? dealerCode, string? locationName, string? locationType, string? isActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode);
    Task<SerApiResult<object>> GetAllAsync(string? dealerCode);
    Task<SerApiResult<object>> CreateAsync(SerMstLocationDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerMstLocationDto? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(int locationId, string? dealerCode, string actor);
    Task<SerApiResult<object>> ImportAsync(List<SerMstLocationDto>? rows, string? dealerScope, string actor);
    Task<string> BuildExportCsvAsync(string? locationCode, string? dealerCode, string? locationName, string? locationType, string? isActive);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 SerMstLocationController.cs (11 actions) &amp; BizCarSv.Master.cs — Ser_Mst_Location (13 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMstLocationController.cs
/// </summary>
public partial class SerMstLocationService(AppDbContext db) : ISerMstLocationService
{
    [GeneratedRegex("^[a-zA-Z0-9._-]+$")]
    private static partial Regex ValidCodeRegex();

    private static object Project(SerMstLocation x) => new
    {
        LocationID = x.Id,
        x.Id,
        x.LocationCode,
        x.LocationName,
        x.LocationType,
        x.LocationSurface,
        x.LocationHight,
        x.StockNo,
        x.DealerCode,
        x.IsActive,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private IQueryable<SerMstLocation> BuildQuery(int? locationId, string? locationCode, string? dealerCode, string? locationName, string? locationType, string? isActive)
    {
        var q = db.SerMstLocations.AsNoTracking().AsQueryable();
        if (locationId is > 0) q = q.Where(x => x.Id == locationId.Value);
        if (!string.IsNullOrWhiteSpace(locationCode))
        {
            var lc = locationCode.Trim();
            q = q.Where(x => x.LocationCode == lc);
        }
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(locationName))
        {
            var pat = $"%{locationName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.LocationName, pat));
        }
        if (!string.IsNullOrWhiteSpace(locationType) && int.TryParse(locationType.Trim(), out var lt))
        {
            q = q.Where(x => x.LocationType == lt);
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var ia = isActive.Trim();
            q = q.Where(x => x.IsActive == ia);
        }
        return q;
    }

    private async Task<SerPagedData<object>> ExecutePagedAsync(IQueryable<SerMstLocation> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.LocationCode).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1);
    }

    public Task<SerPagedData<object>> SearchHQAsync(int? locationId, string? locationCode, string? dealerCode, string? locationName, string? locationType, string? isActive, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildQuery(locationId, locationCode, dealerCode, locationName, locationType, isActive), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(int? locationId, string? locationCode, string? dealerCode, string? locationName, string? locationType, string? isActive, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildQuery(locationId, locationCode, dealerCode, locationName, locationType, isActive), pageIndex, pageSize);

    public async Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode)
    {
        var q = db.SerMstLocations.AsNoTracking().Where(x => x.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var rows = await q.OrderBy(x => x.LocationCode).AsNoTracking().ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_Mst_Location = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> GetAllAsync(string? dealerCode)
    {
        var q = db.SerMstLocations.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var rows = await q.OrderBy(x => x.LocationCode).AsNoTracking().ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_Mst_Location = rows.Select(Project).ToList() });
    }

    private async Task<SerApiResult<object>?> MissingStockAsync(string stockNo, string dealer)
    {
        var no = stockNo.Trim().ToUpperInvariant();
        return await db.SerInvStocks.AnyAsync(s => s.StockNo == no && s.DealerCode == dealer && s.IsActive == "1") ? null
            : new(false, 400, "ErrCarSv.Ser_Mst_Location_StockNoNotFound", $"Kho '{no}' không có tại đại lý '{dealer}' hoặc đã ngừng dùng.", null);
    }

    public Task<SerApiResult<object>> CreateAsync(SerMstLocationDto? rq, string actor) => StockTx.RunAsync(db, () => CreateCoreAsync(rq, actor), r => r.Ok);

    private async Task<SerApiResult<object>> CreateCoreAsync(SerMstLocationDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Create", "Dữ liệu vị trí kho không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.LocationCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Create_InvalidLocationCode", "Mã vị trí không được trống.", null);
        var code = rq.LocationCode.Trim().ToUpperInvariant();
        if (!ValidCodeRegex().IsMatch(code))
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Create_LocationCodeInvalidCharacters", "Mã vị trí chứa ký tự không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.LocationName))
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Create_InvalidLocationName", "Tên vị trí không được trống.", null);
        if ((rq.LocationType ?? 0) < 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Create_LocationTypeNotPositivetInteger", "Loại vị trí phải là số nguyên >= 0.", null);
        if ((rq.LocationSurface ?? 0) < 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Create_LocationSurfaceNotPositiveInteger", "Diện tích vị trí phải là số nguyên >= 0.", null);
        if ((rq.LocationHight ?? 0) < 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Create_LocationHightNotPositiveInteger", "Chiều cao vị trí phải là số nguyên >= 0.", null);
        if (string.IsNullOrWhiteSpace(rq.StockNo))
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Create_InvalidStockNo", "Mã kho không được trống.", null);

        var dc = string.IsNullOrWhiteSpace(rq.DealerCode) ? "VNN054" : rq.DealerCode.Trim().ToUpperInvariant();
        if (await MissingStockAsync(rq.StockNo, dc) is { } stockErr) return stockErr;
        if (await db.SerMstLocations.AnyAsync(x => x.LocationCode == code && x.DealerCode == dc && x.IsActive == "1"))
            return new(false, 409, "ErrCarSv.Ser_Mst_Location_Create_LocationCodeExist", $"Mã vị trí '{code}' đã tồn tại tại đại lý '{dc}'.", null);

        var now = DateTime.Now;
        var entity = new SerMstLocation
        {
            LocationCode = code,
            LocationName = rq.LocationName.Trim(),
            LocationType = rq.LocationType ?? 0,
            LocationSurface = rq.LocationSurface ?? 0,
            LocationHight = rq.LocationHight ?? 0,
            StockNo = rq.StockNo.Trim().ToUpperInvariant(),
            DealerCode = dc,
            IsActive = "1",
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor
        };
        db.SerMstLocations.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public Task<SerApiResult<object>> UpdateAsync(SerMstLocationDto? rq, string actor) => StockTx.RunAsync(db, () => UpdateCoreAsync(rq, actor), r => r.Ok);

    private async Task<SerApiResult<object>> UpdateCoreAsync(SerMstLocationDto? rq, string actor)
    {
        if (rq == null || rq.LocationID == null || rq.LocationID <= 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Update", "ID vị trí không hợp lệ.", null);

        var active = rq.IsActive?.Trim();
        if (!string.IsNullOrEmpty(active) && active is not ("0" or "1"))
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Update_InvalidIsActive", "Trạng thái chỉ nhận 1 (đang dùng) hoặc 0 (ngừng).", null);
        var dcScope = string.IsNullOrWhiteSpace(rq.DealerCode) ? null : rq.DealerCode.Trim().ToUpperInvariant();
        var q = db.SerMstLocations.Where(x => x.Id == rq.LocationID.Value && (x.IsActive == "1" || active == "1"));
        if (dcScope != null) q = q.Where(x => x.DealerCode == dcScope);
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_Location_NotExist", $"Không tìm thấy vị trí kho ID={rq.LocationID}.", null);

        var newCode = string.IsNullOrWhiteSpace(rq.LocationCode) ? entity.LocationCode : rq.LocationCode.Trim().ToUpperInvariant();
        if (!ValidCodeRegex().IsMatch(newCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Update_LocationCodeInvalidCharacters", "Mã vị trí chứa ký tự không hợp lệ.", null);
        if (rq.LocationType is < 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Update_LocationTypeNotPositivetInteger", "Loại vị trí phải >= 0.", null);
        if (rq.LocationSurface is < 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Update_LocationSurfaceNotPositiveInteger", "Diện tích vị trí phải >= 0.", null);
        if (rq.LocationHight is < 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Update_LocationHightNotPositiveInteger", "Chiều cao vị trí phải >= 0.", null);

        if (await db.SerMstLocations.AnyAsync(x => x.Id != entity.Id && x.LocationCode == newCode && x.DealerCode == entity.DealerCode && x.IsActive == "1"))
            return new(false, 409, "ErrCarSv.Ser_Mst_Location_Update_LocationCodeExist", $"Mã vị trí '{newCode}' đã tồn tại tại đại lý '{entity.DealerCode}'.", null);

        // Partial PUT anti-wipe
        entity.LocationCode = newCode;
        if (!string.IsNullOrWhiteSpace(rq.LocationName)) entity.LocationName = rq.LocationName.Trim();
        if (rq.LocationType != null) entity.LocationType = rq.LocationType.Value;
        if (rq.LocationSurface != null) entity.LocationSurface = rq.LocationSurface.Value;
        if (rq.LocationHight != null) entity.LocationHight = rq.LocationHight.Value;
        if (!string.IsNullOrWhiteSpace(rq.StockNo) && rq.StockNo.Trim().ToUpperInvariant() != entity.StockNo)
        {
            if (await MissingStockAsync(rq.StockNo, entity.DealerCode) is { } stockErr) return stockErr;
            entity.StockNo = rq.StockNo.Trim().ToUpperInvariant();
        }
        if (active == "1") entity.IsActive = "1";
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;

        await db.SaveChangesAsync();
        // Ngừng dùng thì kiểm như khi xóa: còn tồn hoặc còn phiếu mở là không được.
        if (active == "0" && entity.IsActive == "1") return await DeleteAsync(entity.Id, entity.DealerCode, actor);
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(int locationId, string? dealerCode, string actor)
    {
        if (locationId <= 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Delete", "ID vị trí không hợp lệ.", null);

        var q = db.SerMstLocations.Where(x => x.Id == locationId && x.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_Location_NotExist", $"Không tìm thấy vị trí kho ID={locationId}.", null);

        var idStr = entity.Id.ToString();
        var hasStock = await db.Parts.AnyAsync(p => (p.LocationCode == entity.LocationCode || p.LocationId == idStr) && p.DealerCode == entity.DealerCode && (p.Quantity > 0 || p.OnHand > 0));
        if (hasStock)
            return new(false, 409, "ErrCarSv.Ser_Mst_Location_Delete", $"Vị trí '{entity.LocationCode}' đang còn tồn kho phụ tùng, không được phép xóa.", null);

        var hasOpenStockIn = await (
            from d in db.SerInvStockInDetails.AsNoTracking()
            join s in db.SerInvStockIns.AsNoTracking() on d.StockInID equals s.Id
            where s.Status != "4" && s.Status != "5"
                  && d.DealerCode == entity.DealerCode
                  && d.ActualLocationID == idStr
                  && d.Quantity > 0
            select d.Id).AnyAsync();
        if (hasOpenStockIn)
            return new(false, 409, "ErrCarSv.Ser_Location_AvaiableStockInDetail", $"Vị trí '{entity.LocationCode}' đang tồn tại trong phiếu nhập kho chưa kết thúc/hủy.", null);

        var hasOpenStockOut = await (
            from d in db.SerInvStockOutDetails.AsNoTracking()
            join s in db.SerInvStockOuts.AsNoTracking() on d.StockOutId equals s.Id
            where s.Status != "4" && s.Status != "5"
                  && d.DealerCode == entity.DealerCode
                  && d.ActualLocationID == idStr
                  && d.Quantity > 0
            select d.Id).AnyAsync();
        if (hasOpenStockOut)
            return new(false, 409, "ErrCarSv.Ser_Location_AvaiableStockOutDetail", $"Vị trí '{entity.LocationCode}' đang tồn tại trong phiếu xuất kho chưa kết thúc/hủy.", null);

        entity.IsActive = "0";
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { deleted = entity.LocationCode, locationID = entity.Id, isActive = entity.IsActive });
    }

    public async Task<SerApiResult<object>> ImportAsync(List<SerMstLocationDto>? rows, string? dealerScope, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_Location_Import_InvalidExcelFileEmpty", "Danh sách import vị trí kho không có dữ liệu.", null);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var now = DateTime.Now;
        var imported = new List<object>();

        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.LocationCode))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_Mst_Location_Import_InvalidLocationCode", "Mã vị trí không được trống.", null);
            }
            var code = r.LocationCode.Trim().ToUpperInvariant();
            if (!ValidCodeRegex().IsMatch(code))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_Mst_Location_Import_LocationCodeInvalidCharacters", $"Mã vị trí '{code}' chứa ký tự không hợp lệ.", null);
            }
            if (string.IsNullOrWhiteSpace(r.LocationName))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_Mst_Location_Import_InvalidLocationName", $"Tên vị trí của '{code}' không được trống.", null);
            }
            if (string.IsNullOrWhiteSpace(r.StockNo))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_Mst_Location_Import_InvalidStockNo", $"Mã kho của '{code}' không được trống.", null);
            }
            if ((r.LocationType ?? 0) < 0)
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_Mst_Location_Import_InvalidLocationType", $"Loại vị trí của '{code}' không hợp lệ.", null);
            }
            if ((r.LocationSurface ?? 0) < 0)
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_Mst_Location_Import_InvalidLocationSurface", $"Diện tích vị trí của '{code}' không hợp lệ.", null);
            }
            if ((r.LocationHight ?? 0) < 0)
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_Mst_Location_Import_InvalidLocationHight", $"Chiều cao vị trí của '{code}' không hợp lệ.", null);
            }

            var dc = !string.IsNullOrWhiteSpace(dealerScope)
                ? dealerScope.Trim().ToUpperInvariant()
                : (r.DealerCode ?? "VNN054").Trim().ToUpperInvariant();
            if (!seen.Add($"{dc}|{code}"))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_Mst_Location_Import_InvalidDuplicateLocationCode", $"Mã vị trí '{code}' bị trùng lặp trong file import.", null);
            }
            if (await db.SerMstLocations.AnyAsync(x => x.LocationCode == code && x.DealerCode == dc && x.IsActive == "1"))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_Mst_Location_Import_LocationCodeExist", $"Mã vị trí '{code}' đã tồn tại trong CSDL.", null);
            }

            var entity = new SerMstLocation
            {
                LocationCode = code,
                LocationName = r.LocationName.Trim(),
                LocationType = r.LocationType ?? 0,
                LocationSurface = r.LocationSurface ?? 0,
                LocationHight = r.LocationHight ?? 0,
                StockNo = r.StockNo.Trim().ToUpperInvariant(),
                DealerCode = dc,
                IsActive = "1",
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLUBy = actor
            };
            db.SerMstLocations.Add(entity);
            imported.Add(Project(entity));
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, 200, "0", "OK", new { count = imported.Count, items = imported });
    }

    public async Task<string> BuildExportCsvAsync(string? locationCode, string? dealerCode, string? locationName, string? locationType, string? isActive)
    {
        var rows = await BuildQuery(null, locationCode, dealerCode, locationName, locationType, isActive).OrderBy(x => x.LocationCode).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("LocationID,LocationCode,LocationName,LocationType,LocationSurface,LocationHight,StockNo,DealerCode,IsActive");
        foreach (var r in rows)
            sb.AppendLine($"{r.Id},{CsvEsc(r.LocationCode)},{CsvEsc(r.LocationName)},{r.LocationType},{r.LocationSurface},{r.LocationHight},{CsvEsc(r.StockNo)},{CsvEsc(r.DealerCode)},{CsvEsc(r.IsActive)}");
        return sb.ToString();
    }

    public string BuildTemplateCsv()
        => "LocationCode,LocationName,LocationType,LocationSurface,LocationHight,StockNo,DealerCode\r\nC-01-01,Kệ C1 tầng 1,1,4,2,KHO01,VNN054\r\n";

    private static string CsvEsc(string? s)
        => string.IsNullOrEmpty(s) ? "" : (s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s);
}
