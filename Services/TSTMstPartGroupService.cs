using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class TSTMstPartGroupDto
{
    public string? GroupCode { get; set; }
    public string? GroupName { get; set; }
    public string? FlagActive { get; set; }
}

public interface ITSTMstPartGroupService
{
    Task<SerPagedData<object>> SearchAsync(string? groupCode, string? groupName, string? flagActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetAllActiveAsync();
    Task<SerApiResult<object>> SaveHQAsync(TSTMstPartGroupDto? rq, string actor);
    Task<SerApiResult<object>> DeleteHQAsync(string? groupCode);
}

/// <summary>
/// Port 1:1 TSTMstPartGroupController.cs (2 actions + HQ admin) — Nhóm vật tư phụ tùng TST (TST_Mst_PartGroup).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/TSTMstPartGroupController.cs
/// </summary>
public class TSTMstPartGroupService(AppDbContext db) : ITSTMstPartGroupService
{
    private static object Project(TSTMstPartGroup x) => new
    {
        x.Id,
        x.GroupCode,
        x.GroupName,
        x.FlagActive,
        x.LogLUDTime,
        x.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchAsync(string? groupCode, string? groupName, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.TSTMstPartGroups.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(groupCode))
        {
            var gc = groupCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.GroupCode == gc);
        }
        if (!string.IsNullOrWhiteSpace(groupName))
        {
            var pat = SerDebitPaymentCore.LikePattern(groupName);
            q = q.Where(x => EF.Functions.Like(x.GroupName, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.GroupCode).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetAllActiveAsync()
    {
        var rows = await db.TSTMstPartGroups.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.GroupCode)
            .ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_TST_Mst_PartGroup = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> SaveHQAsync(TSTMstPartGroupDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.GroupCode) || string.IsNullOrWhiteSpace(rq.GroupName))
            return new(false, 400, "ErrCarSv.TST_Mst_PartGroup_Get", "Mã và tên nhóm vật tư TST không được trống.", null);

        var code = rq.GroupCode.Trim().ToUpperInvariant();
        var item = await db.TSTMstPartGroups.FirstOrDefaultAsync(x => x.GroupCode == code);
        if (item == null)
        {
            item = new TSTMstPartGroup
            {
                GroupCode = code,
                GroupName = rq.GroupName.Trim(),
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                LogLUDTime = DateTime.Now,
                LogLUBy = actor
            };
            db.TSTMstPartGroups.Add(item);
        }
        else
        {
            if (rq.GroupName != null) item.GroupName = rq.GroupName.Trim();
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) item.FlagActive = rq.FlagActive.Trim();
            item.LogLUDTime = DateTime.Now;
            item.LogLUBy = actor;
        }
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(item));
    }

    public async Task<SerApiResult<object>> DeleteHQAsync(string? groupCode)
    {
        if (string.IsNullOrWhiteSpace(groupCode))
            return new(false, 400, "ErrCarSv.TST_Mst_PartGroup_Get", "Mã nhóm vật tư TST không được trống.", null);

        var code = groupCode.Trim().ToUpperInvariant();
        var item = await db.TSTMstPartGroups.FirstOrDefaultAsync(x => x.GroupCode == code);
        if (item == null)
            return new(false, 404, "ErrCarSv.TST_Mst_PartGroup_Get", $"Không tìm thấy nhóm {code}.", null);

        db.TSTMstPartGroups.Remove(item);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { deletedGroupCode = code });
    }
}
