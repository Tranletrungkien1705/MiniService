using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstDistrictDto
{
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? DistrictName { get; set; }
    public string? FlagActive { get; set; }
}

public interface IMstDistrictService
{
    Task<SerPagedData<object>> SearchAsync(string? provinceCode, string? districtCode, string? districtName, string? flagActive, string? createdDate, string? createdBy, int pageIndex, int pageSize);
    Task<SerPagedData<object>> GetAllActiveAsync();
    Task<SerPagedData<object>> GetByProvinceCodeAsync(string? provinceCode);
    Task<SerApiResult<object>> SaveAsync(MstDistrictDto? rq, string actor);
}

/// <summary>
/// Port 1:1 MstDistrictController.cs (3 actions) &amp; BizCarSv.Master.cs — Mst_District (8 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstDistrictController.cs
/// </summary>
public class MstDistrictService(AppDbContext db) : IMstDistrictService
{
    private static object Project(MstDistrict d) => new
    {
        d.Id,
        d.ProvinceCode,
        d.DistrictCode,
        d.DistrictName,
        d.CreatedDate,
        d.CreatedBy,
        d.FlagActive,
        d.LogLUDateTime,
        d.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchAsync(string? provinceCode, string? districtCode, string? districtName, string? flagActive, string? createdDate, string? createdBy, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        // MstDistrictController.cs L153-158:
        // ProvinceCode ==, DistrictCode LIKE, DistrictName ==, FlagActive ==, CreatedDate LIKE, CreatedBy LIKE
        var q = db.MstDistricts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(provinceCode))
        {
            var pc = provinceCode.Trim();
            q = q.Where(x => x.ProvinceCode == pc);
        }
        if (!string.IsNullOrWhiteSpace(districtCode))
        {
            var pat = $"%{districtCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.DistrictCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(districtName))
        {
            var dn = districtName.Trim();
            q = q.Where(x => x.DistrictName == dn);
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }
        if (!string.IsNullOrWhiteSpace(createdBy))
        {
            var pat = $"%{createdBy.Trim()}%";
            q = q.Where(x => x.CreatedBy != null && EF.Functions.Like(x.CreatedBy, pat));
        }

        var rowsAll = await q.OrderBy(x => x.ProvinceCode).ThenBy(x => x.DistrictCode).AsNoTracking().ToListAsync();
        if (!string.IsNullOrWhiteSpace(createdDate))
        {
            var cd = createdDate.Trim();
            rowsAll = rowsAll.Where(x => x.CreatedDate.ToString("yyyy-MM-dd HH:mm:ss").Contains(cd, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var total = rowsAll.Count;
        var rows = rowsAll.Skip(pageIndex * pageSize).Take(pageSize).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerPagedData<object>> GetAllActiveAsync()
    {
        var rows = await db.MstDistricts.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.ProvinceCode).ThenBy(x => x.DistrictCode)
            .ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerPagedData<object>> GetByProvinceCodeAsync(string? provinceCode)
    {
        if (string.IsNullOrWhiteSpace(provinceCode))
            return new SerPagedData<object>([], 0, 0, 0, 0);

        var pc = provinceCode.Trim();
        var rows = await db.MstDistricts.AsNoTracking()
            .Where(x => x.ProvinceCode == pc && x.FlagActive == "1")
            .OrderBy(x => x.DistrictCode)
            .ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerApiResult<object>> SaveAsync(MstDistrictDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.ProvinceCode) || string.IsNullOrWhiteSpace(rq.DistrictCode))
            return new(false, 400, "ErrCarSv.Mst_District_Get", "Mã tỉnh (ProvinceCode) và Mã quận/huyện (DistrictCode) không được trống.", null);

        var pc = rq.ProvinceCode.Trim();
        var dc = rq.DistrictCode.Trim();
        var now = DateTime.Now;
        var entity = await db.MstDistricts.FirstOrDefaultAsync(x => x.ProvinceCode == pc && x.DistrictCode == dc);
        if (entity == null)
        {
            if (string.IsNullOrWhiteSpace(rq.DistrictName))
                return new(false, 400, "ErrCarSv.Mst_District_Get", "Tên quận/huyện (DistrictName) không được trống.", null);

            entity = new MstDistrict
            {
                ProvinceCode = pc,
                DistrictCode = dc,
                DistrictName = rq.DistrictName.Trim(),
                CreatedDate = now,
                CreatedBy = actor,
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                LogLUDateTime = now,
                LogLUBy = actor
            };
            db.MstDistricts.Add(entity);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(rq.DistrictName)) entity.DistrictName = rq.DistrictName.Trim();
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
            entity.LogLUDateTime = now;
            entity.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }
}
