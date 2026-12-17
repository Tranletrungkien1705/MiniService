using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstOrderComplainTypeDto
{
    public string? OrderComplainType { get; set; }
    public string? OrderComplainTypeName { get; set; }
    public string? FlagActive { get; set; }
}

public interface IMstOrderComplainTypeService
{
    Task<SerPagedData<object>> SearchAsync(string? orderComplainType, string? orderComplainTypeName, string? flagActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> GetAllActiveAsync();
    Task<SerApiResult<object>> GetByCodeAsync(string? orderComplainType);
    Task<SerApiResult<object>> SaveAsync(MstOrderComplainTypeDto? rq, string actor);
    Task<string> BuildExportCsvAsync(string? orderComplainType, string? orderComplainTypeName, string? flagActive);
}

/// <summary>
/// Port 1:1 Mst_OrderComplainTypeController.cs (3 actions: Search, GetAllActive, ExportExcel) &amp; BizCarSv.Master.cs.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\Mst_OrderComplainTypeController.cs
/// </summary>
public class MstOrderComplainTypeService(AppDbContext db) : IMstOrderComplainTypeService
{
    private static object Project(MstOrderComplainType x) => new
    {
        x.Id,
        x.OrderComplainType,
        x.OrderComplainTypeName,
        x.FlagActive,
        x.LogLUDTime,
        x.LogLUBy
    };

    private IQueryable<MstOrderComplainType> BuildFilteredQuery(string? orderComplainType, string? orderComplainTypeName, string? flagActive)
    {
        // Mst_OrderComplainTypeController.cs L137-143: GenEqualCondition2 (==) trên cả 3 trường
        var q = db.MstOrderComplainTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(orderComplainType))
        {
            var code = orderComplainType.Trim();
            q = q.Where(x => x.OrderComplainType == code);
        }
        if (!string.IsNullOrWhiteSpace(orderComplainTypeName))
        {
            var name = orderComplainTypeName.Trim();
            q = q.Where(x => x.OrderComplainTypeName == name);
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? orderComplainType, string? orderComplainTypeName, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildFilteredQuery(orderComplainType, orderComplainTypeName, flagActive);
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.OrderComplainType)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerPagedData<object>> GetAllActiveAsync()
    {
        var rows = await db.MstOrderComplainTypes.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.OrderComplainType)
            .ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerApiResult<object>> GetByCodeAsync(string? orderComplainType)
    {
        if (string.IsNullOrWhiteSpace(orderComplainType))
            return new(false, 400, "ErrCarSv.Mst_OrderComplainType_Get", "Mã phân loại khiếu nại (OrderComplainType) không được trống.", null);

        var code = orderComplainType.Trim().ToUpperInvariant();
        var item = await db.MstOrderComplainTypes.AsNoTracking().FirstOrDefaultAsync(x => x.OrderComplainType == code);
        if (item == null)
            return new(false, 404, "ErrCarSv.Mst_OrderComplainType_CheckDB_OrderComplainTypeNotFound", $"Không tìm thấy phân loại khiếu nại '{code}'.", null);

        return new(true, 200, "0", "OK", Project(item));
    }

    public async Task<SerApiResult<object>> SaveAsync(MstOrderComplainTypeDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.OrderComplainType))
            return new(false, 400, "ErrCarSv.Mst_OrderComplainType_Get", "Mã phân loại khiếu nại (OrderComplainType) không được trống.", null);

        var code = rq.OrderComplainType.Trim().ToUpperInvariant();
        var now = DateTime.Now;
        var entity = await db.MstOrderComplainTypes.FirstOrDefaultAsync(x => x.OrderComplainType == code);
        if (entity == null)
        {
            if (string.IsNullOrWhiteSpace(rq.OrderComplainTypeName))
                return new(false, 400, "ErrCarSv.Mst_OrderComplainType_Get", "Tên phân loại khiếu nại (OrderComplainTypeName) không được trống.", null);

            entity = new MstOrderComplainType
            {
                OrderComplainType = code,
                OrderComplainTypeName = rq.OrderComplainTypeName.Trim(),
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                LogLUDTime = now,
                LogLUBy = actor
            };
            db.MstOrderComplainTypes.Add(entity);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(rq.OrderComplainTypeName)) entity.OrderComplainTypeName = rq.OrderComplainTypeName.Trim();
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
            entity.LogLUDTime = now;
            entity.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<string> BuildExportCsvAsync(string? orderComplainType, string? orderComplainTypeName, string? flagActive)
    {
        var rows = await BuildFilteredQuery(orderComplainType, orderComplainTypeName, flagActive)
            .OrderBy(x => x.OrderComplainType)
            .Take(5000)
            .AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("OrderComplainType,OrderComplainTypeName,FlagActive,LogLUDTime,LogLUBy");
        foreach (var x in rows)
            sb.AppendLine($"{Csv(x.OrderComplainType)},{Csv(x.OrderComplainTypeName)},{Csv(x.FlagActive)},{Csv(x.LogLUDTime?.ToString("yyyy-MM-dd HH:mm:ss"))},{Csv(x.LogLUBy)}");
        return sb.ToString();
    }

    private static string Csv(string? s)
    {
        s ??= "";
        return s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
    }
}
