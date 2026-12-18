using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstSerAppTypeDto
{
    public string? AppTypeCode { get; set; }
    public string? AppTypeName { get; set; }
}

public interface IMstSerAppTypeService
{
    Task<SerPagedData<object>> GetAllActiveAsync();
    Task<SerPagedData<object>> SearchAsync(string? appTypeCode, string? appTypeName, int pageIndex, int pageSize);
    Task<SerApiResult<object>> SaveAsync(MstSerAppTypeDto? rq);
}

/// <summary>
/// Port 1:1 MstSerAppTypeController.cs (GetAllActive) &amp; BizCarSv.Master.cs — Mst_Ser_AppType (2 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstSerAppTypeController.cs
/// </summary>
public class MstSerAppTypeService(AppDbContext db) : IMstSerAppTypeService
{
    private static object Project(MstSerAppType x) => new
    {
        x.Id,
        x.AppTypeCode,
        x.AppTypeName
    };

    public async Task<SerPagedData<object>> GetAllActiveAsync()
    {
        var rows = await db.MstSerAppTypes.AsNoTracking()
            .OrderBy(x => x.AppTypeCode)
            .ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerPagedData<object>> SearchAsync(string? appTypeCode, string? appTypeName, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.MstSerAppTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(appTypeCode))
        {
            var pat = $"%{appTypeCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.AppTypeCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(appTypeName))
        {
            var pat = $"%{appTypeName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.AppTypeName, pat));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.AppTypeCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> SaveAsync(MstSerAppTypeDto? rq)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.AppTypeCode))
            return new(false, 400, "ErrCarSv.Mst_Ser_AppType_Get", "Mã loại cuộc hẹn (AppTypeCode) không được trống.", null);

        var code = rq.AppTypeCode.Trim().ToUpperInvariant();
        var entity = await db.MstSerAppTypes.FirstOrDefaultAsync(x => x.AppTypeCode == code);
        if (entity == null)
        {
            if (string.IsNullOrWhiteSpace(rq.AppTypeName))
                return new(false, 400, "ErrCarSv.Mst_Ser_AppType_Get", "Tên loại cuộc hẹn (AppTypeName) không được trống.", null);

            entity = new MstSerAppType
            {
                AppTypeCode = code,
                AppTypeName = rq.AppTypeName.Trim()
            };
            db.MstSerAppTypes.Add(entity);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(rq.AppTypeName))
                entity.AppTypeName = rq.AppTypeName.Trim();
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }
}
