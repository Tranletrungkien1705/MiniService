using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class TSTMstPartTypeDto
{
    public string? TypeCode { get; set; }
    public string? TypeName { get; set; }
    public string? FlagActive { get; set; }
}

public interface ITSTMstPartTypeService
{
    Task<SerPagedData<object>> SearchAsync(string? typeCode, string? typeName, string? flagActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> SaveHQAsync(TSTMstPartTypeDto? rq, string actor);
    Task<SerApiResult<object>> DeleteHQAsync(string? typeCode);
}

/// <summary>
/// Port 1:1 TSTMstPartTypeController.cs — Phân nhóm vật tư phụ tùng TST (TST_Mst_PartType).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/TSTMstPartTypeController.cs
/// </summary>
public class TSTMstPartTypeService(AppDbContext db) : ITSTMstPartTypeService
{
    private static object Project(TSTMstPartType x) => new
    {
        x.Id,
        x.TypeCode,
        x.TypeName,
        x.FlagActive,
        x.LogLUDTime,
        x.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchAsync(string? typeCode, string? typeName, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.TSTMstPartTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(typeCode))
        {
            var tc = typeCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.TypeCode == tc);
        }
        if (!string.IsNullOrWhiteSpace(typeName))
        {
            var pat = SerDebitPaymentCore.LikePattern(typeName);
            q = q.Where(x => EF.Functions.Like(x.TypeName, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.TypeCode).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> SaveHQAsync(TSTMstPartTypeDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.TypeCode) || string.IsNullOrWhiteSpace(rq.TypeName))
            return new(false, 400, "ErrCarSv.TST_Mst_PartType_Get", "Mã và tên phân nhóm vật tư TST không được trống.", null);

        var code = rq.TypeCode.Trim().ToUpperInvariant();
        var item = await db.TSTMstPartTypes.FirstOrDefaultAsync(x => x.TypeCode == code);
        if (item == null)
        {
            item = new TSTMstPartType
            {
                TypeCode = code,
                TypeName = rq.TypeName.Trim(),
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                LogLUDTime = DateTime.Now,
                LogLUBy = actor
            };
            db.TSTMstPartTypes.Add(item);
        }
        else
        {
            if (rq.TypeName != null) item.TypeName = rq.TypeName.Trim();
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) item.FlagActive = rq.FlagActive.Trim();
            item.LogLUDTime = DateTime.Now;
            item.LogLUBy = actor;
        }
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(item));
    }

    public async Task<SerApiResult<object>> DeleteHQAsync(string? typeCode)
    {
        if (string.IsNullOrWhiteSpace(typeCode))
            return new(false, 400, "ErrCarSv.TST_Mst_PartType_Get", "Mã phân nhóm vật tư TST không được trống.", null);

        var code = typeCode.Trim().ToUpperInvariant();
        var item = await db.TSTMstPartTypes.FirstOrDefaultAsync(x => x.TypeCode == code);
        if (item == null)
            return new(false, 404, "ErrCarSv.TST_Mst_PartType_Get", $"Không tìm thấy phân nhóm {code}.", null);

        db.TSTMstPartTypes.Remove(item);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { deletedTypeCode = code });
    }
}
