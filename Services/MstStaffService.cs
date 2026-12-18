using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstStaffDto
{
    public string? StaffCode { get; set; }
    public string? StaffName { get; set; }
    public string? FlagActive { get; set; }
}

public interface IMstStaffService
{
    Task<SerPagedData<object>> SearchAsync(string? staffCode, string? staffName, string? flagActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> GetAllActiveAsync();
    Task<SerApiResult<object>> GetByCodeAsync(string? staffCode);
    Task<SerApiResult<object>> SaveAsync(MstStaffDto? rq, string actor);
}

/// <summary>
/// Port 1:1 MstStaffController.cs &amp; BizCarSv.Master.cs — Mst_Staff (5 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstStaffController.cs
/// </summary>
public class MstStaffService(AppDbContext db) : IMstStaffService
{
    private static object Project(MstStaff s) => new
    {
        s.Id,
        s.StaffCode,
        s.StaffName,
        s.FlagActive,
        s.LogLUDateTime,
        s.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchAsync(string? staffCode, string? staffName, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.MstStaffs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(staffCode))
        {
            var pat = $"%{staffCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.StaffCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(staffName))
        {
            var pat = $"%{staffName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.StaffName, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }

        var total = await q.CountAsync();
        // BizCarSv.Master.cs L32648: order by ms.StaffName asc
        var rows = await q.OrderBy(x => x.StaffName).ThenBy(x => x.StaffCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerPagedData<object>> GetAllActiveAsync()
    {
        var rows = await db.MstStaffs.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.StaffName).ThenBy(x => x.StaffCode)
            .ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerApiResult<object>> GetByCodeAsync(string? staffCode)
    {
        if (string.IsNullOrWhiteSpace(staffCode))
            return new(false, 400, "ErrCarSv.Mst_Staff_Get", "Mã nhân viên (StaffCode) không được trống.", null);

        var code = staffCode.Trim();
        var item = await db.MstStaffs.AsNoTracking().FirstOrDefaultAsync(x => x.StaffCode == code);
        if (item == null)
            return new(false, 404, "ErrCarSv.Mst_Staff_StaffCode_NotFound", $"Không tìm thấy nhân viên '{code}'.", null);

        return new(true, 200, "0", "OK", Project(item));
    }

    public async Task<SerApiResult<object>> SaveAsync(MstStaffDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.StaffCode))
            return new(false, 400, "ErrCarSv.Mst_Staff_Get", "Mã nhân viên (StaffCode) không được trống.", null);

        var code = rq.StaffCode.Trim().ToUpperInvariant();
        var now = DateTime.Now;
        var entity = await db.MstStaffs.FirstOrDefaultAsync(x => x.StaffCode == code);
        if (entity == null)
        {
            if (string.IsNullOrWhiteSpace(rq.StaffName))
                return new(false, 400, "ErrCarSv.Mst_Staff_Get", "Tên nhân viên (StaffName) không được trống.", null);

            entity = new MstStaff
            {
                StaffCode = code,
                StaffName = rq.StaffName.Trim(),
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                LogLUDateTime = now,
                LogLUBy = actor
            };
            db.MstStaffs.Add(entity);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(rq.StaffName)) entity.StaffName = rq.StaffName.Trim();
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
            entity.LogLUDateTime = now;
            entity.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }
}
