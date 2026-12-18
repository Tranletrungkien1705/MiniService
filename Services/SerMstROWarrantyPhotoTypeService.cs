using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public interface ISerMstROWarrantyPhotoTypeService
{
    Task<SerPagedData<object>> SearchAsync(string? rowptCode, int pageIndex, int pageSize);
    Task<byte[]> ExportExcelCsvAsync(string? rowptCode);
}

/// <summary>
/// Port 1:1 SerMSTROWarrantyPhotoTypeController.cs (2 actions) &amp; BizCarSv.Master.cs — Ser_MST_ROWarrantyPhotoType (5 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMSTROWarrantyPhotoTypeController.cs
/// </summary>
public class SerMstROWarrantyPhotoTypeService(AppDbContext db) : ISerMstROWarrantyPhotoTypeService
{
    private static object Project(SerMstROWarrantyPhotoType x) => new
    {
        x.Id,
        x.ROWPTCode,
        x.ROWPTName,
        x.FlagActive,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private IQueryable<SerMstROWarrantyPhotoType> BuildQuery(string? rowptCode)
    {
        var q = db.SerMstROWarrantyPhotoTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(rowptCode))
        {
            var code = rowptCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.ROWPTCode == code);
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? rowptCode, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 20;
        if (pageIndex < 0) pageIndex = 0;
        var q = BuildQuery(rowptCode);
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<byte[]> ExportExcelCsvAsync(string? rowptCode)
    {
        var rows = await BuildQuery(rowptCode).AsNoTracking().OrderBy(x => x.Id).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("ROWPTCode,ROWPTName,FlagActive,LogLUDateTime,LogLUBy");
        foreach (var x in rows)
            sb.AppendLine($"{CsvEsc(x.ROWPTCode)},{CsvEsc(x.ROWPTName)},{CsvEsc(x.FlagActive)},{x.LogLUDateTime:yyyy-MM-dd HH:mm:ss},{CsvEsc(x.LogLUBy)}");
        return Encoding.UTF8.GetBytes("\uFEFF" + sb);
    }

    private static string CsvEsc(string? s)
        => string.IsNullOrEmpty(s) ? "" : (s.Contains(',') || s.Contains('"') || s.Contains('\n')) ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
}
