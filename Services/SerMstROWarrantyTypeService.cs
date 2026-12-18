using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public interface ISerMstROWarrantyTypeService
{
    Task<SerPagedData<object>> SearchAsync(string? rowtid, string? rowTypeCode, string? rowTypeDtlCode, string? flagActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetAllActiveAsync();
    Task<SerApiResult<object>> GetDtlByROWTypeCodeAsync(string? rowTypeCode);
}

/// <summary>
/// Port 1:1 SerMSTROWarrantyTypeController.cs (3 actions) &amp; BizCarSv.Master.cs — Ser_MST_ROWarrantyType (9 cột) + Ser_MST_ROWarrantyType_PhotoType (3 cột).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMSTROWarrantyTypeController.cs
/// </summary>
public class SerMstROWarrantyTypeService(AppDbContext db) : ISerMstROWarrantyTypeService
{
    private static readonly HashSet<string> ExcludedPhotoCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "KHAC", "PXK", "MPTC", "MPTM"
    };

    private static object Project(SerMstROWarrantyType x, string? computedPhotos = null) => new
    {
        x.Id,
        x.ROWTID,
        x.ROWTypeCode,
        x.ROWTypeName,
        x.ROWTypeDtlCode,
        x.ROWTypeDtlName,
        ROWPhotoType = computedPhotos ?? x.ROWPhotoType,
        x.FlagActive,
        x.LogLUDateTime,
        x.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchAsync(string? rowtid, string? rowTypeCode, string? rowTypeDtlCode, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 20;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.SerMstROWarrantyTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(rowtid))
        {
            var id = rowtid.Trim();
            q = q.Where(x => x.ROWTID == id);
        }
        if (!string.IsNullOrWhiteSpace(rowTypeCode))
        {
            var tc = rowTypeCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.ROWTypeCode == tc);
        }
        if (!string.IsNullOrWhiteSpace(rowTypeDtlCode))
        {
            var pat = $"%{rowTypeDtlCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ROWTypeDtlCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var maps = await db.SerMstROWarrantyTypePhotoTypes.AsNoTracking().OrderBy(m => m.Id).ToListAsync();
        var mapLookup = maps.GroupBy(m => m.ROWTID).ToDictionary(g => g.Key, g => g.Select(m => m.ROWPTCode).ToList());

        var items = rows.Select(r =>
        {
            if (r.ROWTypeCode == "TC" && r.ROWTypeDtlCode == "R")
                return Project(r, r.ROWPhotoType);
            if (mapLookup.TryGetValue(r.ROWTID, out var codes))
            {
                var filtered = codes.Where(c => !string.IsNullOrWhiteSpace(c) && !ExcludedPhotoCodes.Contains(c));
                var joined = string.Join(", ", filtered);
                return Project(r, string.IsNullOrWhiteSpace(joined) ? r.ROWPhotoType : joined);
            }
            return Project(r, r.ROWPhotoType);
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetAllActiveAsync()
    {
        var rows = await db.SerMstROWarrantyTypes.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.Id)
            .ToListAsync();
        return new(true, 200, "0", "OK", new { DataList = rows.Select(x => Project(x)).ToList() });
    }

    public async Task<SerApiResult<object>> GetDtlByROWTypeCodeAsync(string? rowTypeCode)
    {
        if (string.IsNullOrWhiteSpace(rowTypeCode))
            return new(true, 200, "0", "OK", new { DataList = new List<object>() });
        var tc = rowTypeCode.Trim().ToUpperInvariant();
        var rows = await db.SerMstROWarrantyTypes.AsNoTracking()
            .Where(x => x.ROWTypeCode == tc && x.FlagActive == "1")
            .OrderBy(x => x.Id)
            .ToListAsync();
        return new(true, 200, "0", "OK", new { DataList = rows.Select(x => Project(x)).ToList() });
    }
}
