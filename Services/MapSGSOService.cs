using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MapSGSOItemDto
{
    public string? ObjectCode { get; set; }
    public string? BizUserType { get; set; }
}

public class MapSGSOSaveRqDto
{
    public string? GroupCode { get; set; }
    public string? DealerCode { get; set; }
    public List<MapSGSOItemDto>? Lst_Map_SG_SO { get; set; }
}

public interface IMapSGSOService
{
    Task<SerPagedData<object>> SearchAsync(string? keyWord, string? groupCode, string? objectCode, string? dealerCode, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByGroupCodeAsync(string? groupCode, string? dealerCode, bool isHq);
    Task<SerApiResult<object>> SaveAsync(MapSGSOSaveRqDto? rq, string actor, bool isHq);
}

/// <summary>
/// Port 1:1 MapSGSOController.cs &amp; System.cs — Map_SG_SO (Phân quyền Nhóm người dùng - Đối tượng chức năng).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MapSGSOController.cs
/// </summary>
public class MapSGSOService(AppDbContext db) : IMapSGSOService
{
    public async Task<SerPagedData<object>> SearchAsync(string? keyWord, string? groupCode, string? objectCode, string? dealerCode, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 20;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.MapSGSOs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyWord))
        {
            var pat = $"%{keyWord.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ObjectCode, pat) || (x.so_ObjectName != null && EF.Functions.Like(x.so_ObjectName, pat)));
        }
        if (!string.IsNullOrWhiteSpace(groupCode))
        {
            var gc = groupCode.Trim();
            q = q.Where(x => x.GroupCode == gc);
        }
        if (!string.IsNullOrWhiteSpace(objectCode))
        {
            var oc = objectCode.Trim();
            q = q.Where(x => x.ObjectCode == oc);
        }
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.GroupCode).ThenBy(x => x.ObjectCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var items = rows.Select(x => (object)new
        {
            x.Id,
            x.GroupCode,
            x.ObjectCode,
            x.DealerCode,
            x.PartnerCode,
            x.BizUserType,
            x.so_ObjectCode,
            x.so_ObjectName,
            x.so_ServiceCode,
            x.so_ObjectType,
            x.so_FlagExecModal,
            x.so_FlagActive,
            x.LogLUDateTime,
            x.LogLUBy
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByGroupCodeAsync(string? groupCode, string? dealerCode, bool isHq)
    {
        var errCode = isHq ? "ErrCarSv.Ser_SysGetMapSysGroupSysObject_HQ" : "ErrCarSv.Ser_SysGetMapSysGroupSysObject_DL";
        if (string.IsNullOrWhiteSpace(groupCode))
            return new(false, 400, errCode, "Mã nhóm người dùng (GroupCode) không được trống.", null);

        var gc = groupCode.Trim();
        var dc = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim();

        var qMap = db.MapSGSOs.AsNoTracking().Where(x => x.GroupCode == gc && x.PartnerCode == "WEB");
        if (!isHq) qMap = qMap.Where(x => x.DealerCode == dc);

        var mapped = await qMap.OrderBy(x => x.ObjectCode).ToListAsync();
        var mappedCodes = mapped.Select(x => x.ObjectCode).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var qObj = db.SysObjects.AsNoTracking()
            .Where(o => o.FlagActive == "1" && o.PartnerCode == "WEB" && (o.ObjectType == "BTN" || o.ObjectType == "MENU"));
        if (!isHq) qObj = qObj.Where(o => o.DealerCode == dc);

        var allObjs = await qObj.OrderBy(o => o.ObjectCode).ToListAsync();
        var notMapped = allObjs.Where(o => !mappedCodes.Contains(o.ObjectCode)).Select(o => new
        {
            o.ObjectCode,
            o.DealerCode,
            o.PartnerCode,
            so_ObjectName = o.ObjectName,
            o.BizUserType,
            so_ObjectType = o.ObjectType,
            so_ServiceCode = o.ServiceCode,
            so_FlagExecModal = o.FlagExecModal,
            so_FlagActive = o.FlagActive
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
            Lst_Map_SG_SO = mapped.Select(x => new
            {
                x.Id,
                x.GroupCode,
                x.ObjectCode,
                x.DealerCode,
                x.PartnerCode,
                x.BizUserType,
                x.so_ObjectCode,
                x.so_ObjectName,
                x.so_ServiceCode,
                x.so_ObjectType,
                x.so_FlagExecModal,
                x.so_FlagActive,
                x.LogLUDateTime,
                x.LogLUBy
            }).ToList(),
            Lst_Sys_ObjectNotMap = notMapped,
            Lst_Sys_Group = groups
        });
    }

    public async Task<SerApiResult<object>> SaveAsync(MapSGSOSaveRqDto? rq, string actor, bool isHq)
    {
        var errCode = isHq ? "ErrCarSv.Ser_SysGetMapSysGroupSysObject_HQ" : "ErrCarSv.Ser_SysGetMapSysGroupSysObject_DL";
        if (rq == null || string.IsNullOrWhiteSpace(rq.GroupCode))
            return new(false, 400, errCode, "Dữ liệu lưu phân quyền Map_SG_SO không hợp lệ (thiếu GroupCode).", null);

        if (rq.Lst_Map_SG_SO == null)
            return new(false, 400, errCode, "Danh sách đối tượng phân quyền (Lst_Map_SG_SO) không được null.", null);

        var gc = rq.GroupCode.Trim();
        var dc = string.IsNullOrWhiteSpace(rq.DealerCode) ? "VNN054" : rq.DealerCode.Trim();

        var existing = await db.MapSGSOs
            .Where(x => x.GroupCode == gc && x.PartnerCode == "WEB" && (isHq || x.DealerCode == dc))
            .ToListAsync();
        db.MapSGSOs.RemoveRange(existing);

        var objDict = await db.SysObjects.AsNoTracking()
            .Where(o => o.PartnerCode == "WEB" && (isHq || o.DealerCode == dc))
            .ToDictionaryAsync(o => o.ObjectCode, StringComparer.OrdinalIgnoreCase);

        var now = DateTime.Now;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in rq.Lst_Map_SG_SO)
        {
            if (string.IsNullOrWhiteSpace(item.ObjectCode)) continue;
            var oc = item.ObjectCode.Trim();
            if (!seen.Add(oc)) continue;

            objDict.TryGetValue(oc, out var sysObj);
            db.MapSGSOs.Add(new MapSGSO
            {
                GroupCode = gc,
                ObjectCode = oc,
                DealerCode = dc,
                PartnerCode = "WEB",
                BizUserType = item.BizUserType ?? sysObj?.BizUserType ?? "DL",
                so_ObjectCode = oc,
                so_ObjectName = sysObj?.ObjectName ?? oc,
                so_ServiceCode = sysObj?.ServiceCode ?? "CARSV",
                so_ObjectType = sysObj?.ObjectType ?? "MENU",
                so_FlagExecModal = sysObj?.FlagExecModal ?? "0",
                so_FlagActive = sysObj?.FlagActive ?? "1",
                LogLUDateTime = now,
                LogLUBy = actor
            });
        }

        await db.SaveChangesAsync();
        return await GetByGroupCodeAsync(gc, dc, isHq);
    }
}
