using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstDealerTargetTypeDto
{
    public string? TargetTypeCode { get; set; }
    public int? Idx { get; set; }
    public string? TargetTypeName { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
}

public interface IMstDealerTargetTypeService
{
    Task<SerPagedData<object>> GetAllActiveAsync();
    Task<SerPagedData<object>> SearchAsync(string? targetTypeCode, string? targetTypeName, string? flagActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByCodeAsync(string? targetTypeCode);
    Task<SerApiResult<object>> SaveAsync(MstDealerTargetTypeDto? rq, string actor);
}

/// <summary>
/// Port 1:1 MstDealerTargetTypeController.cs &amp; BizCarSv.Master.cs — Mst_DealerTargetType (7 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstDealerTargetTypeController.cs
/// </summary>
public class MstDealerTargetTypeService(AppDbContext db) : IMstDealerTargetTypeService
{
    private static object Project(MstDealerTargetType t) => new
    {
        t.Id,
        t.TargetTypeCode,
        t.Idx,
        t.TargetTypeName,
        t.FlagActive,
        t.Remark,
        t.LogLUDateTime,
        t.LogLUBy
    };

    public async Task<SerPagedData<object>> GetAllActiveAsync()
    {
        // BizCarSv.Master.cs L85834: FlagActive == "1", order by Idx asc
        var rows = await db.MstDealerTargetTypes.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.Idx)
            .ThenBy(x => x.TargetTypeCode)
            .ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerPagedData<object>> SearchAsync(string? targetTypeCode, string? targetTypeName, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.MstDealerTargetTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(targetTypeCode))
        {
            var code = targetTypeCode.Trim();
            q = q.Where(x => x.TargetTypeCode == code);
        }
        if (!string.IsNullOrWhiteSpace(targetTypeName))
        {
            var pat = $"%{targetTypeName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.TargetTypeName, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.Idx).ThenBy(x => x.TargetTypeCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();
        var items = rows.Select(Project).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByCodeAsync(string? targetTypeCode)
    {
        if (string.IsNullOrWhiteSpace(targetTypeCode))
            return new(false, 400, "ErrHTC.Mst_DealerTargetType_Get", "Mã loại chỉ tiêu (TargetTypeCode) không được trống.", null);

        var code = targetTypeCode.Trim();
        var item = await db.MstDealerTargetTypes.AsNoTracking().FirstOrDefaultAsync(x => x.TargetTypeCode == code);
        if (item == null)
            return new(false, 404, "ErrHTC.Mst_DealerTargetType_CheckDB_TargetTypeCodeNotFound", $"Không tìm thấy loại chỉ tiêu '{code}'.", null);

        return new(true, 200, "0", "OK", Project(item));
    }

    public async Task<SerApiResult<object>> SaveAsync(MstDealerTargetTypeDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.TargetTypeCode))
            return new(false, 400, "ErrHTC.Mst_DealerTargetType_Get", "Mã loại chỉ tiêu (TargetTypeCode) không được trống.", null);

        var code = rq.TargetTypeCode.Trim().ToUpperInvariant();
        var now = DateTime.Now;
        var entity = await db.MstDealerTargetTypes.FirstOrDefaultAsync(x => x.TargetTypeCode == code);
        if (entity == null)
        {
            if (string.IsNullOrWhiteSpace(rq.TargetTypeName))
                return new(false, 400, "ErrHTC.Mst_DealerTargetType_Get", "Tên loại chỉ tiêu (TargetTypeName) không được trống.", null);

            var nextIdx = rq.Idx ?? ((await db.MstDealerTargetTypes.Select(x => (int?)x.Idx).MaxAsync()) ?? 0) + 1;
            entity = new MstDealerTargetType
            {
                TargetTypeCode = code,
                Idx = nextIdx,
                TargetTypeName = rq.TargetTypeName.Trim(),
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                Remark = rq.Remark,
                LogLUDateTime = now,
                LogLUBy = actor
            };
            db.MstDealerTargetTypes.Add(entity);
        }
        else
        {
            // Partial PUT anti-wipe
            if (rq.Idx.HasValue) entity.Idx = rq.Idx.Value;
            if (!string.IsNullOrWhiteSpace(rq.TargetTypeName)) entity.TargetTypeName = rq.TargetTypeName.Trim();
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
            if (rq.Remark != null) entity.Remark = rq.Remark;
            entity.LogLUDateTime = now;
            entity.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }
}
