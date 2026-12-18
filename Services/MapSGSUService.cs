using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MapSGSUItemDto
{
    public string? UserCode { get; set; }
}

public class MapSGSUSaveRqDto
{
    public string? GroupCode { get; set; }
    public string? DealerCode { get; set; }
    public List<MapSGSUItemDto>? Lst_Map_SG_SU { get; set; }
}

public interface IMapSGSUService
{
    Task<SerPagedData<object>> SearchAsync(string? keyWord, string? groupCode, string? userCode, string? dealerCode, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByGroupCodeAsync(string? groupCode, string? dealerCode, bool isHq);
    Task<SerApiResult<object>> SaveAsync(MapSGSUSaveRqDto? rq, string actor, bool isHq);
}

/// <summary>
/// Port 1:1 MapSGSUController.cs &amp; System.cs — Map_SG_SU (Phân quyền Nhóm người dùng - Người dùng).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MapSGSUController.cs
/// </summary>
public class MapSGSUService(AppDbContext db) : IMapSGSUService
{
    public async Task<SerPagedData<object>> SearchAsync(string? keyWord, string? groupCode, string? userCode, string? dealerCode, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 20;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.MapSGSUs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyWord))
        {
            var pat = $"%{keyWord.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.UserCode, pat) || (x.su_UserName != null && EF.Functions.Like(x.su_UserName, pat)));
        }
        if (!string.IsNullOrWhiteSpace(groupCode))
        {
            var gc = groupCode.Trim();
            q = q.Where(x => x.GroupCode == gc);
        }
        if (!string.IsNullOrWhiteSpace(userCode))
        {
            var uc = userCode.Trim();
            q = q.Where(x => x.UserCode == uc);
        }
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.SUDealerCode == dc);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.GroupCode).ThenBy(x => x.UserCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var items = rows.Select(x => (object)new
        {
            x.Id,
            x.GroupCode,
            x.GroupName,
            x.sg_GroupName,
            x.UserCode,
            x.UserName,
            x.su_UserName,
            x.SUDealerCode,
            x.FlagSysAdmin,
            x.SUFlagActive,
            x.UserPhone,
            x.UserEmail,
            x.PartnerCode,
            x.LogLUDateTime,
            x.LogLUBy
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByGroupCodeAsync(string? groupCode, string? dealerCode, bool isHq)
    {
        var errCode = isHq ? "ErrCarSv.Ser_SysGetMapSysGroupSysUser_HQ" : "ErrCarSv.Ser_SysGetMapSysGroupSysUser_DL";
        if (string.IsNullOrWhiteSpace(groupCode))
            return new(false, 400, errCode, "Mã nhóm người dùng (GroupCode) không được trống.", null);

        var gc = groupCode.Trim();
        var dc = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim();

        var qMap = db.MapSGSUs.AsNoTracking().Where(x => x.GroupCode == gc && x.PartnerCode == "WEB");
        if (!isHq) qMap = qMap.Where(x => x.SUDealerCode == dc);

        var mapped = await qMap.OrderBy(x => x.UserCode).ToListAsync();
        var mappedUsers = mapped.Select(x => x.UserCode).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var qUsr = db.SysUsers.AsNoTracking().Where(u => u.SUFlagActive == "1" && u.PartnerCode == "WEB");
        if (!isHq) qUsr = qUsr.Where(u => u.SUDealerCode == dc);

        var allUsers = await qUsr.OrderBy(u => u.UserCode).ToListAsync();
        var notMapped = allUsers.Where(u => !mappedUsers.Contains(u.UserCode)).Select(u => new
        {
            u.UserCode,
            u.SUDealerCode,
            u.UserName,
            su_UserName = u.UserName,
            u.FlagSysAdmin,
            u.SUFlagActive,
            u.UserPhone,
            u.UserEmail,
            u.PartnerCode
        }).ToList();

        var groups = await db.SysGroups.AsNoTracking()
            .Where(g => g.FlagActive == "1" && (isHq || g.DealerCode == dc))
            .OrderBy(g => g.GroupCode)
            .Select(g => new { g.GroupCode, g.GroupName, g.DealerCode })
            .ToListAsync();

        return new(true, 200, "0", "OK", new
        {
            GroupCode = gc,
            DealerCode = isHq ? null : dc,
            Lst_Map_SG_SU = mapped.Select(x => new
            {
                x.Id,
                x.GroupCode,
                x.GroupName,
                x.sg_GroupName,
                x.UserCode,
                x.UserName,
                x.su_UserName,
                x.SUDealerCode,
                x.FlagSysAdmin,
                x.SUFlagActive,
                x.UserPhone,
                x.UserEmail,
                x.PartnerCode,
                x.LogLUDateTime,
                x.LogLUBy
            }).ToList(),
            Lst_Sys_UserNotMap = notMapped,
            Lst_Sys_Group = groups
        });
    }

    public async Task<SerApiResult<object>> SaveAsync(MapSGSUSaveRqDto? rq, string actor, bool isHq)
    {
        var errCode = isHq ? "ErrCarSv.Ser_SysGetMapSysGroupSysUser_HQ" : "ErrCarSv.Ser_SysGetMapSysGroupSysUser_DL";
        if (rq == null || string.IsNullOrWhiteSpace(rq.GroupCode))
            return new(false, 400, errCode, "Dữ liệu lưu phân quyền Map_SG_SU không hợp lệ (thiếu GroupCode).", null);

        if (rq.Lst_Map_SG_SU == null)
            return new(false, 400, errCode, "Danh sách người dùng (Lst_Map_SG_SU) không được null.", null);

        var gc = rq.GroupCode.Trim();
        var dc = string.IsNullOrWhiteSpace(rq.DealerCode) ? "VNN054" : rq.DealerCode.Trim();

        var grp = await db.SysGroups.AsNoTracking().FirstOrDefaultAsync(g => g.GroupCode == gc && (isHq || g.DealerCode == dc));
        var grpName = grp?.GroupName ?? gc;

        var existing = await db.MapSGSUs
            .Where(x => x.GroupCode == gc && x.PartnerCode == "WEB" && (isHq || x.SUDealerCode == dc))
            .ToListAsync();
        db.MapSGSUs.RemoveRange(existing);

        var usrDict = await db.SysUsers.AsNoTracking()
            .Where(u => u.PartnerCode == "WEB" && (isHq || u.SUDealerCode == dc))
            .ToDictionaryAsync(u => u.UserCode, StringComparer.OrdinalIgnoreCase);

        var now = DateTime.Now;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in rq.Lst_Map_SG_SU)
        {
            if (string.IsNullOrWhiteSpace(item.UserCode)) continue;
            var uc = item.UserCode.Trim();
            if (!seen.Add(uc)) continue;

            usrDict.TryGetValue(uc, out var sysUsr);
            db.MapSGSUs.Add(new MapSGSU
            {
                GroupCode = gc,
                GroupName = grpName,
                sg_GroupName = grpName,
                UserCode = uc,
                UserName = sysUsr?.UserName ?? uc,
                su_UserName = sysUsr?.UserName ?? uc,
                SUDealerCode = sysUsr?.SUDealerCode ?? dc,
                FlagSysAdmin = sysUsr?.FlagSysAdmin ?? "0",
                SUFlagActive = sysUsr?.SUFlagActive ?? "1",
                UserPhone = sysUsr?.UserPhone,
                UserEmail = sysUsr?.UserEmail ?? uc,
                PartnerCode = "WEB",
                LogLUDateTime = now,
                LogLUBy = actor
            });
        }

        await db.SaveChangesAsync();
        return await GetByGroupCodeAsync(gc, dc, isHq);
    }
}
