using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public interface IMstCompartmentService
{
    Task<SerPagedData<object>> SearchAsync(string? keyWord, string? flagActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByCompartmentCodeAsync(string? compartmentCode);
    Task<SerPagedData<object>> GetAllActiveAsync();
    Task<string> BuildExportCsvAsync(string? keyWord, string? flagActive);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 MstCompartmentController.cs (5 actions) &amp; BizCarSv.Master.cs — Mst_Compartment.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstCompartmentController.cs
/// </summary>
public class MstCompartmentService(AppDbContext db) : IMstCompartmentService
{
    private IQueryable<MstCompartment> BuildQuery(string? keyWord, string? flagActive)
    {
        var q = db.MstCompartments.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyWord))
        {
            var pat = $"%{keyWord.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.CompartmentCode, pat) || EF.Functions.Like(x.CompartmentName, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? keyWord, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(keyWord, flagActive);
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.CompartmentCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var items = rows.Select(x => (object)new
        {
            x.Id,
            x.CompartmentCode,
            x.CompartmentName,
            x.FlagActive,
            x.LogLUDateTime,
            x.LogLUBy
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByCompartmentCodeAsync(string? compartmentCode)
    {
        if (string.IsNullOrWhiteSpace(compartmentCode))
            return new(false, 400, "ErrCarSv.Mst_Compartment_Get", "Mã loại khoang (CompartmentCode) không được trống.", null);

        var code = compartmentCode.Trim().ToUpperInvariant();
        var item = await db.MstCompartments.AsNoTracking().FirstOrDefaultAsync(x => x.CompartmentCode == code);
        if (item == null)
            return new(false, 404, "ErrCarSv.Mst_Compartment_Get", $"Không tìm thấy loại khoang '{code}'.", null);

        return new(true, 200, "0", "OK", new
        {
            item.Id,
            item.CompartmentCode,
            item.CompartmentName,
            item.FlagActive,
            item.LogLUDateTime,
            item.LogLUBy
        });
    }

    public async Task<SerPagedData<object>> GetAllActiveAsync()
    {
        var rows = await db.MstCompartments.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.CompartmentCode)
            .ToListAsync();

        var items = rows.Select(x => (object)new
        {
            x.Id,
            x.CompartmentCode,
            x.CompartmentName,
            x.FlagActive,
            x.LogLUDateTime,
            x.LogLUBy
        }).ToList();

        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<string> BuildExportCsvAsync(string? keyWord, string? flagActive)
    {
        var rows = await BuildQuery(keyWord, flagActive).OrderBy(x => x.CompartmentCode).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("CompartmentCode,CompartmentName,FlagActive,LogLUDateTime,LogLUBy");
        foreach (var r in rows)
            sb.AppendLine($"{Csv(r.CompartmentCode)},{Csv(r.CompartmentName)},{Csv(r.FlagActive)},{Csv(r.LogLUDateTime?.ToString("yyyy-MM-dd HH:mm"))},{Csv(r.LogLUBy)}");
        return sb.ToString();
    }

    public string BuildTemplateCsv()
        => "CompartmentCode,CompartmentName,FlagActive\r\nKH-BD,Khoang bao duong nhanh,1\r\n";

    private static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
}
