using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstROMaintanceSettingItemDto
{
    public int? ROMSID { get; set; }
    public int? STT { get; set; }
    public string? Km { get; set; }
    public string? Maintances { get; set; }
    public string? FlagActive { get; set; }
}

public class SerMstROMaintanceSettingSaveRequest
{
    public List<SerMstROMaintanceSettingItemDto>? Lst_Ser_MST_ROMaintanceSetting { get; set; }
}

public interface ISerMstROMaintanceSettingService
{
    Task<SerPagedData<object>> SearchAsync(int? km, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByROMSIDAsync(int? romsid);
    Task<SerApiResult<object>> SaveAsync(SerMstROMaintanceSettingSaveRequest? rq, string actor);
    Task<byte[]> ExportHqCsvAsync(int? km);
}

/// <summary>
/// Port 1:1 SerMSTROMaintanceSettingController.cs (4 actions) &amp; BizCarSv.Master.cs — Ser_MST_ROMaintanceSetting (7 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMSTROMaintanceSettingController.cs
/// </summary>
public class SerMstROMaintanceSettingService(AppDbContext db) : ISerMstROMaintanceSettingService
{
    private static object Project(SerMstROMaintanceSetting x) => new
    {
        ROMSID = x.Id,
        x.Id,
        x.STT,
        x.Km,
        x.Maintances,
        x.FlagActive,
        x.LogLUDateTime,
        x.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchAsync(int? km, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var q = db.SerMstROMaintanceSettings.AsNoTracking().AsQueryable();
        if (km != null) q = q.Where(x => x.Km >= km.Value);
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByROMSIDAsync(int? romsid)
    {
        if (romsid == null || romsid <= 0)
            return new(false, 400, "ErrCarSv.SerMSTROMaintanceSetting_GetByROMSID_ROMSIDEmpty", "ROMSID không được trống.", null);
        var item = await db.SerMstROMaintanceSettings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == romsid.Value);
        if (item == null)
            return new(false, 404, "ErrCarSv.Ser_MST_ROMaintanceSetting_Save_ROMSIDNotFound", $"Không tìm thấy thiết lập bảo dưỡng ROMSID={romsid}.", null);
        return new(true, 200, "0", "OK", Project(item));
    }

    public async Task<SerApiResult<object>> SaveAsync(SerMstROMaintanceSettingSaveRequest? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_MST_ROMaintanceSetting_Save_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (rq.Lst_Ser_MST_ROMaintanceSetting == null || rq.Lst_Ser_MST_ROMaintanceSetting.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_MST_ROMaintanceSetting_Save_InvalidListInput", "Danh sách thiết lập bảo dưỡng trống.", null);

        var seenKm = new HashSet<int>();
        using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var saved = new List<object>();
            var now = DateTime.Now;
            var nextStt = (await db.SerMstROMaintanceSettings.MaxAsync(x => (int?)x.STT) ?? 0) + 1;

            foreach (var item in rq.Lst_Ser_MST_ROMaintanceSetting)
            {
                if (string.IsNullOrWhiteSpace(item.Km))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_MST_ROMaintanceSetting_Save_KMEmpty", "Số Km không được trống.", null);
                }
                if (!int.TryParse(item.Km.Trim(), out var kmVal) || kmVal <= 0)
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_MST_ROMaintanceSetting_Save_KMNotInteger", "Số Km phải là số nguyên > 0.", null);
                }
                if (string.IsNullOrWhiteSpace(item.Maintances))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_MST_ROMaintanceSetting_Save_MaintancesEmpty", "Số lần bảo dưỡng (Maintances) không được trống.", null);
                }
                if (!int.TryParse(item.Maintances.Trim(), out var maintVal) || maintVal < 0)
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_MST_ROMaintanceSetting_Save_MaintancesNotInteger", "Số lần bảo dưỡng phải là số nguyên >= 0.", null);
                }
                if (!seenKm.Add(kmVal))
                {
                    await tx.RollbackAsync();
                    return new(false, 409, "ErrCarSv.Ser_MST_ROMaintanceSetting_Save_KmExisted", $"Trùng giá trị Km={kmVal} trong danh sách.", null);
                }

                if (item.ROMSID is > 0)
                {
                    var existing = await db.SerMstROMaintanceSettings.FirstOrDefaultAsync(x => x.Id == item.ROMSID.Value);
                    if (existing == null)
                    {
                        await tx.RollbackAsync();
                        return new(false, 404, "ErrCarSv.Ser_MST_ROMaintanceSetting_Save_ROMSIDNotFound", $"Không tìm thấy ROMSID={item.ROMSID}.", null);
                    }
                    var dupKm = await db.SerMstROMaintanceSettings.AnyAsync(x => x.Km == kmVal && x.Id != existing.Id);
                    if (dupKm)
                    {
                        await tx.RollbackAsync();
                        return new(false, 409, "ErrCarSv.Ser_MST_ROMaintanceSetting_Save_KmExisted", $"Số Km={kmVal} đã tồn tại.", null);
                    }
                    // Partial PUT anti-wipe
                    existing.Km = kmVal;
                    existing.Maintances = maintVal;
                    if (item.STT is > 0) existing.STT = item.STT.Value;
                    if (!string.IsNullOrWhiteSpace(item.FlagActive)) existing.FlagActive = item.FlagActive.Trim();
                    existing.LogLUDateTime = now;
                    existing.LogLUBy = actor;
                    saved.Add(Project(existing));
                }
                else
                {
                    var dupKm = await db.SerMstROMaintanceSettings.AnyAsync(x => x.Km == kmVal);
                    if (dupKm)
                    {
                        await tx.RollbackAsync();
                        return new(false, 409, "ErrCarSv.Ser_MST_ROMaintanceSetting_Save_KmExisted", $"Số Km={kmVal} đã tồn tại.", null);
                    }
                    var entity = new SerMstROMaintanceSetting
                    {
                        STT = item.STT is > 0 ? item.STT.Value : nextStt++,
                        Km = kmVal,
                        Maintances = maintVal,
                        FlagActive = string.IsNullOrWhiteSpace(item.FlagActive) ? "1" : item.FlagActive.Trim(),
                        LogLUDateTime = now,
                        LogLUBy = actor
                    };
                    db.SerMstROMaintanceSettings.Add(entity);
                    saved.Add(Project(entity));
                }
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { Count = saved.Count, Items = saved });
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<byte[]> ExportHqCsvAsync(int? km)
    {
        var q = db.SerMstROMaintanceSettings.AsNoTracking().AsQueryable();
        if (km != null) q = q.Where(x => x.Km >= km.Value);
        var rows = await q.OrderBy(x => x.Id).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("ROMSID,STT,Km,Maintances,FlagActive,LogLUDateTime,LogLUBy");
        foreach (var x in rows)
            sb.AppendLine($"{x.Id},{x.STT},{x.Km},{x.Maintances},{x.FlagActive},{x.LogLUDateTime:yyyy-MM-dd HH:mm:ss},{x.LogLUBy}");
        return Encoding.UTF8.GetBytes("\uFEFF" + sb);
    }
}
