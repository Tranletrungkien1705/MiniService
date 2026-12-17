using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstProvinceDto
{
    public string? ProvinceCode { get; set; }
    public string? AreaCode { get; set; }
    public string? ProvinceName { get; set; }
    public string? FlagActive { get; set; }
}

public interface IMstProvinceService
{
    Task<SerPagedData<object>> SearchAsync(string? provinceCode, string? provinceName, string? flagActive, string? createdDate, string? createdBy, string? areaCode, int pageIndex, int pageSize);
    Task<SerPagedData<object>> GetAllActiveAsync();
    Task<SerApiResult<object>> SaveAsync(MstProvinceDto? rq, string actor);
}

/// <summary>
/// Port 1:1 MstProvinceController.cs (2 actions) &amp; BizCarSv.Master.cs — Mst_Province (8 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstProvinceController.cs
/// </summary>
public class MstProvinceService(AppDbContext db) : IMstProvinceService
{
    private static object Project(MstProvince p) => new
    {
        p.Id,
        p.ProvinceCode,
        p.AreaCode,
        p.ProvinceName,
        p.FlagActive,
        p.CreatedDate,
        p.CreatedBy,
        p.LogLUDateTime,
        p.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchAsync(string? provinceCode, string? provinceName, string? flagActive, string? createdDate, string? createdBy, string? areaCode, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        // MstProvinceController.cs L152-157:
        // ProvinceCode ==, ProvinceName LIKE, FlagActive ==, CreatedDate LIKE, CreatedBy LIKE, AreaCode ==
        var q = db.MstProvinces.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(provinceCode))
        {
            var pc = provinceCode.Trim();
            q = q.Where(x => x.ProvinceCode == pc);
        }
        if (!string.IsNullOrWhiteSpace(provinceName))
        {
            var pat = $"%{provinceName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ProvinceName, pat));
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
        if (!string.IsNullOrWhiteSpace(areaCode))
        {
            var ac = areaCode.Trim();
            q = q.Where(x => x.AreaCode == ac);
        }

        var rowsAll = await q.OrderBy(x => x.ProvinceCode).AsNoTracking().ToListAsync();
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
        var rows = await db.MstProvinces.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.ProvinceCode)
            .ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerApiResult<object>> SaveAsync(MstProvinceDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.ProvinceCode))
            return new(false, 400, "ErrCarSv.Mst_Province_Check_ExistProvinceCode", "Mã tỉnh/thành phố (ProvinceCode) không được trống.", null);

        var code = rq.ProvinceCode.Trim();
        var now = DateTime.Now;
        var entity = await db.MstProvinces.FirstOrDefaultAsync(x => x.ProvinceCode == code);
        if (entity == null)
        {
            if (string.IsNullOrWhiteSpace(rq.ProvinceName))
                return new(false, 400, "ErrCarSv.MyCheckExist_ProvinceNotFound", "Tên tỉnh/thành phố (ProvinceName) không được trống.", null);

            entity = new MstProvince
            {
                ProvinceCode = code,
                AreaCode = rq.AreaCode?.Trim(),
                ProvinceName = rq.ProvinceName.Trim(),
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLUBy = actor
            };
            db.MstProvinces.Add(entity);
        }
        else
        {
            // Partial PUT anti-wipe
            if (rq.AreaCode != null) entity.AreaCode = rq.AreaCode.Trim();
            if (!string.IsNullOrWhiteSpace(rq.ProvinceName)) entity.ProvinceName = rq.ProvinceName.Trim();
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
            entity.LogLUDateTime = now;
            entity.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }
}
