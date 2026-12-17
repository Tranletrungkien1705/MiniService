using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstOrderComplainImageTypeDto
{
    public string? OrderComplainImageType { get; set; }
    public string? OrderComplainImageName { get; set; }
    public string? FlagActive { get; set; }
}

public interface IMstOrderComplainImageTypeService
{
    Task<SerPagedData<object>> SearchAsync(string? orderComplainTypeCode, string? orderComplainTypeName, string? flagActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> GetAllActiveAsync();
    Task<SerApiResult<object>> GetByCodeAsync(string? orderComplainImageType);
    Task<SerApiResult<object>> SaveAsync(MstOrderComplainImageTypeDto? rq, string actor);
    Task<string> BuildExportCsvAsync(string? orderComplainTypeCode, string? orderComplainTypeName, string? flagActive);
}

/// <summary>
/// Port 1:1 Mst_OrderComplainImageTypeController.cs (3 actions: Search, GetAllActive, ExportExcel) &amp; BizCarSv.Master.cs.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\Mst_OrderComplainImageTypeController.cs
/// </summary>
public class MstOrderComplainImageTypeService(AppDbContext db) : IMstOrderComplainImageTypeService
{
    private static object Project(MstOrderComplainImageType x) => new
    {
        x.Id,
        x.OrderComplainImageType,
        x.OrderComplainImageName,
        x.FlagActive,
        x.LogLUDTime,
        x.LogLUBy
    };

    private IQueryable<MstOrderComplainImageType> BuildFilteredQuery(string? orderComplainTypeCode, string? orderComplainTypeName, string? flagActive)
    {
        // Mst_OrderComplainImageTypeController.cs L136-142: GenEqualCondition2 (==) trên cả 3 trường
        var q = db.MstOrderComplainImageTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(orderComplainTypeCode))
        {
            var code = orderComplainTypeCode.Trim();
            q = q.Where(x => x.OrderComplainImageType == code);
        }
        if (!string.IsNullOrWhiteSpace(orderComplainTypeName))
        {
            var name = orderComplainTypeName.Trim();
            q = q.Where(x => x.OrderComplainImageName == name);
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? orderComplainTypeCode, string? orderComplainTypeName, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildFilteredQuery(orderComplainTypeCode, orderComplainTypeName, flagActive);
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.OrderComplainImageType)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerPagedData<object>> GetAllActiveAsync()
    {
        var rows = await db.MstOrderComplainImageTypes.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.OrderComplainImageType)
            .ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerApiResult<object>> GetByCodeAsync(string? orderComplainImageType)
    {
        if (string.IsNullOrWhiteSpace(orderComplainImageType))
            return new(false, 400, "ErrCarSv.Mst_OrderComplainImageType_Get", "Mã loại ảnh khiếu nại (OrderComplainImageType) không được trống.", null);

        var code = orderComplainImageType.Trim().ToUpperInvariant();
        var item = await db.MstOrderComplainImageTypes.AsNoTracking().FirstOrDefaultAsync(x => x.OrderComplainImageType == code);
        if (item == null)
            return new(false, 404, "ErrCarSv.Mst_OrderComplainImageType_CheckDB_OrderComplainImageTypeNotFound", $"Không tìm thấy loại ảnh khiếu nại '{code}'.", null);

        return new(true, 200, "0", "OK", Project(item));
    }

    public async Task<SerApiResult<object>> SaveAsync(MstOrderComplainImageTypeDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.OrderComplainImageType))
            return new(false, 400, "ErrCarSv.Mst_OrderComplainImageType_Get", "Mã loại ảnh khiếu nại (OrderComplainImageType) không được trống.", null);

        var code = rq.OrderComplainImageType.Trim().ToUpperInvariant();
        var now = DateTime.Now;
        var entity = await db.MstOrderComplainImageTypes.FirstOrDefaultAsync(x => x.OrderComplainImageType == code);
        if (entity == null)
        {
            if (string.IsNullOrWhiteSpace(rq.OrderComplainImageName))
                return new(false, 400, "ErrCarSv.Mst_OrderComplainImageType_Get", "Tên loại ảnh khiếu nại (OrderComplainImageName) không được trống.", null);

            entity = new MstOrderComplainImageType
            {
                OrderComplainImageType = code,
                OrderComplainImageName = rq.OrderComplainImageName.Trim(),
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                LogLUDTime = now,
                LogLUBy = actor
            };
            db.MstOrderComplainImageTypes.Add(entity);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(rq.OrderComplainImageName)) entity.OrderComplainImageName = rq.OrderComplainImageName.Trim();
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
            entity.LogLUDTime = now;
            entity.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<string> BuildExportCsvAsync(string? orderComplainTypeCode, string? orderComplainTypeName, string? flagActive)
    {
        var rows = await BuildFilteredQuery(orderComplainTypeCode, orderComplainTypeName, flagActive)
            .OrderBy(x => x.OrderComplainImageType)
            .Take(5000)
            .AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("OrderComplainImageType,OrderComplainImageName,FlagActive");
        foreach (var x in rows)
            sb.AppendLine($"{Csv(x.OrderComplainImageType)},{Csv(x.OrderComplainImageName)},{Csv(x.FlagActive)}");
        return sb.ToString();
    }

    private static string Csv(string? s)
    {
        s ??= "";
        return s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
    }
}
