using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstPlateColorDto
{
    public string? PlateColorCode { get; set; }
    public string? PlateColorName { get; set; }
    public string? ColorHexCode { get; set; }
}

public interface IMstPlateColorService
{
    Task<SerPagedData<object>> GetAllActiveAsync();
    Task<SerPagedData<object>> SearchAsync(string? plateColorCode, string? plateColorName, int pageIndex, int pageSize);
    Task<SerApiResult<object>> SaveAsync(MstPlateColorDto? rq);
}

/// <summary>
/// Port 1:1 MstPlateColorController.cs &amp; BizCarSv.Master.cs — Mst_PlateColor (3 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstPlateColorController.cs
/// </summary>
public class MstPlateColorService(AppDbContext db) : IMstPlateColorService
{
    private static object Project(MstPlateColor c) => new
    {
        c.Id,
        c.PlateColorCode,
        c.PlateColorName,
        c.ColorHexCode
    };

    public async Task<SerPagedData<object>> GetAllActiveAsync()
    {
        var rows = await db.MstPlateColors.AsNoTracking()
            .OrderBy(x => x.PlateColorCode)
            .ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerPagedData<object>> SearchAsync(string? plateColorCode, string? plateColorName, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.MstPlateColors.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(plateColorCode))
        {
            var pat = $"%{plateColorCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.PlateColorCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(plateColorName))
        {
            var pat = $"%{plateColorName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.PlateColorName, pat));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.PlateColorCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> SaveAsync(MstPlateColorDto? rq)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.PlateColorCode))
            return new(false, 400, "ErrCarSv.Mst_PlateColor_Get", "Mã màu biển số (PlateColorCode) không được trống.", null);

        var code = rq.PlateColorCode.Trim().ToUpperInvariant();
        var entity = await db.MstPlateColors.FirstOrDefaultAsync(x => x.PlateColorCode == code);
        if (entity == null)
        {
            if (string.IsNullOrWhiteSpace(rq.PlateColorName))
                return new(false, 400, "ErrCarSv.Mst_PlateColor_Get", "Tên màu biển số (PlateColorName) không được trống.", null);

            entity = new MstPlateColor
            {
                PlateColorCode = code,
                PlateColorName = rq.PlateColorName.Trim(),
                ColorHexCode = string.IsNullOrWhiteSpace(rq.ColorHexCode) ? "#FFFFFF" : rq.ColorHexCode.Trim()
            };
            db.MstPlateColors.Add(entity);
        }
        else
        {
            // Partial PUT anti-wipe
            if (!string.IsNullOrWhiteSpace(rq.PlateColorName)) entity.PlateColorName = rq.PlateColorName.Trim();
            if (rq.ColorHexCode != null) entity.ColorHexCode = rq.ColorHexCode.Trim();
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }
}
