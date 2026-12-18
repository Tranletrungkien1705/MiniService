using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerEngineerDto
{
    public int? EngineerID { get; set; }
    public int? GroupRID { get; set; }
    public string? DealerCode { get; set; }
    public string? EngineerNo { get; set; }
    public string? EngineerName { get; set; }
    public string? Note { get; set; }
    public string? IsActive { get; set; }
    public string? IsEngineer { get; set; }
    public DateTime? PaidCreatedDate { get; set; }
    public DateTime? StartWorkDate { get; set; }
    public DateTime? FinishWorkDate { get; set; }
    public string? GroupRName { get; set; }
    public string? TypeEngineer { get; set; }
}

public interface ISerEngineerService
{
    Task<SerPagedData<object>> SearchHQAsync(int? engineerId, int? groupRId, string? dealerCode, string? engineerNo, string? engineerName, string? isActive, string? isEngineer, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(int? engineerId, int? groupRId, string? dealerCode, string? engineerNo, string? engineerName, string? isActive, string? isEngineer, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode);
    Task<SerApiResult<object>> GetByEngineerNoHQAsync(string? engineerNo, string? dealerCode);
    Task<SerApiResult<object>> GetByEngineerNoDLAsync(string? engineerNo, string? dealerCode);
    Task<SerApiResult<object>> GetForSerAssignmentWorkDLAsync(string? dealerCode);
    Task<SerPagedData<object>> GetByStatusHQAsync(string? dealerCode, string? engineerNo, string? engineerName, string? isEngineer, string? isActive, int pageIndex, int pageSize, string? status = null);
    Task<SerPagedData<object>> GetByStatusDLAsync(string? dealerCode, string? engineerNo, string? engineerName, string? isEngineer, string? isActive, int pageIndex, int pageSize, string? status = null);
    Task<SerApiResult<object>> GetForSerAppDLAsync(string? dealerCode);
    Task<SerApiResult<object>> CreateAsync(SerEngineerDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerEngineerDto? rq, string actor, string? scopedDealer = null);
    Task<SerApiResult<object>> DeleteAsync(int engineerId, string? dealerCode, string actor);
}

/// <summary>
/// Port 1:1 SerEngineerController.cs (12 actions) &amp; BizCarSv.Master.cs — Ser_Engineer (16 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerEngineerController.cs
/// </summary>
public class SerEngineerService(AppDbContext db) : ISerEngineerService
{
    private static string ResolveTypeEngineer(string? isEngineer, string? explicitType)
        => !string.IsNullOrWhiteSpace(explicitType) ? explicitType.Trim() : (isEngineer ?? "1").Trim() switch
        {
            "1" => "Cố vấn dịch vụ",
            "2" => "Kỹ thuật viên sửa chữa chung",
            "3" => "Kỹ thuật viên đồng sơn",
            _ => "Nhân sự xưởng khác"
        };

    private static object Project(SerEngineer x) => new
    {
        EngineerID = x.Id,
        x.Id,
        x.GroupRID,
        x.DealerCode,
        x.EngineerNo,
        x.EngineerName,
        x.Note,
        x.IsActive,
        x.IsEngineer,
        x.PaidCreatedDate,
        x.StartWorkDate,
        x.FinishWorkDate,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy,
        x.GroupRName,
        x.TypeEngineer
    };

    private IQueryable<SerEngineer> BuildQuery(int? engineerId, int? groupRId, string? dealerCode, string? engineerNo, string? engineerName, string? isActive, string? isEngineer, string? status = null)
    {
        var q = db.SerEngineers.AsNoTracking().AsQueryable();
        if (engineerId is > 0) q = q.Where(x => x.Id == engineerId.Value);
        if (groupRId is > 0) q = q.Where(x => x.GroupRID == groupRId.Value);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(engineerNo))
        {
            var pat = $"%{engineerNo.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.EngineerNo, pat));
        }
        if (!string.IsNullOrWhiteSpace(engineerName))
        {
            var pat = $"%{engineerName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.EngineerName, pat));
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var ia = isActive.Trim();
            q = q.Where(x => x.IsActive == ia);
        }
        if (!string.IsNullOrWhiteSpace(isEngineer))
        {
            var ie = isEngineer.Trim();
            q = q.Where(x => x.IsEngineer == ie);
        }
        if (string.Equals(status?.Trim(), "1", StringComparison.Ordinal))
        {
            var now = DateTime.Now;
            q = q.Where(x => (x.StartWorkDate == null || x.StartWorkDate <= now) && (x.FinishWorkDate == null || x.FinishWorkDate >= now));
        }
        else if (string.Equals(status?.Trim(), "2", StringComparison.Ordinal))
        {
            var now = DateTime.Now;
            q = q.Where(x => (x.StartWorkDate != null && x.StartWorkDate > now) || (x.FinishWorkDate != null && x.FinishWorkDate < now));
        }
        return q;
    }

    private async Task<SerPagedData<object>> ExecutePagedAsync(IQueryable<SerEngineer> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.EngineerNo).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public Task<SerPagedData<object>> SearchHQAsync(int? engineerId, int? groupRId, string? dealerCode, string? engineerNo, string? engineerName, string? isActive, string? isEngineer, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildQuery(engineerId, groupRId, dealerCode, engineerNo, engineerName, isActive, isEngineer), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(int? engineerId, int? groupRId, string? dealerCode, string? engineerNo, string? engineerName, string? isActive, string? isEngineer, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildQuery(engineerId, groupRId, dealerCode, engineerNo, engineerName, isActive, isEngineer), pageIndex, pageSize);

    public async Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode)
    {
        var q = db.SerEngineers.AsNoTracking().Where(x => x.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var rows = await q.OrderBy(x => x.EngineerNo).AsNoTracking().ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_Engineer = rows.Select(Project).ToList() });
    }

    public Task<SerApiResult<object>> GetByEngineerNoHQAsync(string? engineerNo, string? dealerCode)
        => GetByNoInternalAsync(engineerNo, dealerCode);

    public Task<SerApiResult<object>> GetByEngineerNoDLAsync(string? engineerNo, string? dealerCode)
        => GetByNoInternalAsync(engineerNo, dealerCode);

    private async Task<SerApiResult<object>> GetByNoInternalAsync(string? engineerNo, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(engineerNo))
            return new(false, 400, "ErrCarSv.Ser_Engineer_EngineerNoEmpty", "Mã kỹ thuật viên (EngineerNo) không được trống.", null);
        var no = engineerNo.Trim().ToUpperInvariant();
        var q = db.SerEngineers.AsNoTracking().Where(x => x.EngineerNo == no);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var item = await q.FirstOrDefaultAsync();
        if (item == null)
            return new(false, 404, "ErrCarSv.Ser_EngineerNo_NotFound", $"Không tìm thấy nhân sự '{no}'.", null);
        return new(true, 200, "0", "OK", Project(item));
    }

    public async Task<SerApiResult<object>> GetForSerAssignmentWorkDLAsync(string? dealerCode)
    {
        var now = DateTime.Now;
        var q = db.SerEngineers.AsNoTracking()
            .Where(x => x.IsActive == "1" && x.IsEngineer != "1"
                && (x.StartWorkDate == null || x.StartWorkDate <= now)
                && (x.FinishWorkDate == null || x.FinishWorkDate >= now));
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var rows = await q.OrderBy(x => x.EngineerNo).AsNoTracking().ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_Engineer = rows.Select(Project).ToList() });
    }

    public Task<SerPagedData<object>> GetByStatusHQAsync(string? dealerCode, string? engineerNo, string? engineerName, string? isEngineer, string? isActive, int pageIndex, int pageSize, string? status = null)
        => ExecutePagedAsync(BuildQuery(null, null, dealerCode, engineerNo, engineerName, isActive, isEngineer, status), pageIndex, pageSize);

    public Task<SerPagedData<object>> GetByStatusDLAsync(string? dealerCode, string? engineerNo, string? engineerName, string? isEngineer, string? isActive, int pageIndex, int pageSize, string? status = null)
        => ExecutePagedAsync(BuildQuery(null, null, dealerCode, engineerNo, engineerName, isActive, isEngineer, status), pageIndex, pageSize);

    public async Task<SerApiResult<object>> GetForSerAppDLAsync(string? dealerCode)
    {
        var now = DateTime.Now;
        var q = db.SerEngineers.AsNoTracking()
            .Where(x => x.IsActive == "1" && x.IsEngineer == "1"
                && (x.StartWorkDate == null || x.StartWorkDate <= now)
                && (x.FinishWorkDate == null || x.FinishWorkDate >= now));
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var rows = await q.OrderBy(x => x.EngineerNo).AsNoTracking().ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_Engineer = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> CreateAsync(SerEngineerDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Engineer_Create_InvalidInput", "Dữ liệu nhân sự kỹ thuật không hợp lệ.", null);
        if (rq.GroupRID == null || rq.GroupRID <= 0)
            return new(false, 400, "ErrCarSv.Ser_Engineer_Create_InvalidGroupRID", "Tổ sửa chữa (GroupRID) không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.EngineerNo))
            return new(false, 400, "ErrCarSv.Ser_Engineer_Create_InvalidEngineerNo", "Mã kỹ thuật viên (EngineerNo) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.EngineerName))
            return new(false, 400, "ErrCarSv.Ser_Engineer_Create_InvalidEngineerName", "Tên kỹ thuật viên (EngineerName) không được trống.", null);
        if (rq.StartWorkDate == null)
            return new(false, 400, "ErrCarSv.Ser_Engineer_Create_InvalidStartWorkDate", "Ngày bắt đầu làm việc (StartWorkDate) không hợp lệ.", null);
        if (rq.FinishWorkDate != null && rq.FinishWorkDate < rq.StartWorkDate)
            return new(false, 400, "ErrCarSv.Ser_Engineer_Create_InvalidFinishWorkDate", "Ngày nghỉ việc không được nhỏ hơn ngày bắt đầu làm việc.", null);
        if (string.IsNullOrWhiteSpace(rq.DealerCode))
            return new(false, 400, "ErrCarSv.Ser_Engineer_Create_InvalidDealerCode", "Mã đại lý (DealerCode) không được trống.", null);

        var dc = rq.DealerCode.Trim().ToUpperInvariant();
        var no = rq.EngineerNo.Trim().ToUpperInvariant();

        var group = await db.SerGroupRepairs.AsNoTracking().FirstOrDefaultAsync(g => g.Id == rq.GroupRID.Value);
        if (group == null)
            return new(false, 404, "ErrCarSv.Ser_GroupRepairNo_NotFound", $"Không tìm thấy tổ sửa chữa GroupRID={rq.GroupRID}.", null);

        if (await db.SerEngineers.AnyAsync(x => x.DealerCode == dc && x.EngineerNo == no))
            return new(false, 409, "ErrCarSv.Ser_Engineer_Create_EngineerNoExist", $"Mã kỹ thuật viên '{no}' đã tồn tại tại đại lý '{dc}'.", null);

        var now = DateTime.Now;
        var isEng = string.IsNullOrWhiteSpace(rq.IsEngineer) ? "1" : rq.IsEngineer.Trim();
        var entity = new SerEngineer
        {
            GroupRID = rq.GroupRID,
            DealerCode = dc,
            EngineerNo = no,
            EngineerName = rq.EngineerName.Trim(),
            Note = rq.Note?.Trim(),
            IsActive = "1",
            IsEngineer = isEng,
            PaidCreatedDate = rq.PaidCreatedDate,
            StartWorkDate = rq.StartWorkDate,
            FinishWorkDate = rq.FinishWorkDate,
            GroupRName = string.IsNullOrWhiteSpace(rq.GroupRName) ? group.GroupRName : rq.GroupRName.Trim(),
            TypeEngineer = ResolveTypeEngineer(isEng, rq.TypeEngineer),
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor
        };
        db.SerEngineers.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerEngineerDto? rq, string actor, string? scopedDealer = null)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Engineer_Update_InvalidInput", "Dữ liệu cập nhật nhân sự không hợp lệ.", null);
        if (rq.EngineerID == null || rq.EngineerID <= 0)
            return new(false, 400, "ErrCarSv.Ser_Engineer_Update_InvalidEngineerID", "ID nhân sự (EngineerID) không hợp lệ.", null);

        var q = db.SerEngineers.Where(x => x.Id == rq.EngineerID.Value);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var sd = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == sd);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_EngineerNo_NotFound", $"Không tìm thấy nhân sự ID={rq.EngineerID}.", null);

        var newNo = string.IsNullOrWhiteSpace(rq.EngineerNo) ? entity.EngineerNo : rq.EngineerNo.Trim().ToUpperInvariant();
        var newDealer = string.IsNullOrWhiteSpace(rq.DealerCode) ? entity.DealerCode : rq.DealerCode.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(newDealer))
            return new(false, 400, "ErrCarSv.Ser_Engineer_Update_InvalidDealerCode", "Mã đại lý (DealerCode) không được trống.", null);

        var newStart = rq.StartWorkDate ?? entity.StartWorkDate;
        var newFinish = rq.FinishWorkDate ?? entity.FinishWorkDate;
        if (newStart != null && newFinish != null && newFinish < newStart)
            return new(false, 400, "ErrCarSv.Ser_Engineer_Update_InvalidFinishWorkDate", "Ngày nghỉ việc không được nhỏ hơn ngày bắt đầu làm việc.", null);

        if (rq.GroupRID != null)
        {
            if (rq.GroupRID <= 0)
                return new(false, 400, "ErrCarSv.Ser_Engineer_Update_InvalidGroupRID", "Tổ sửa chữa (GroupRID) không hợp lệ.", null);
            var group = await db.SerGroupRepairs.AsNoTracking().FirstOrDefaultAsync(g => g.Id == rq.GroupRID.Value);
            if (group == null)
                return new(false, 404, "ErrCarSv.Ser_GroupRepairNo_NotFound", $"Không tìm thấy tổ sửa chữa GroupRID={rq.GroupRID}.", null);
            entity.GroupRID = rq.GroupRID;
            if (string.IsNullOrWhiteSpace(rq.GroupRName)) entity.GroupRName = group.GroupRName;
        }

        if (await db.SerEngineers.AnyAsync(x => x.Id != entity.Id && x.DealerCode == newDealer && x.EngineerNo == newNo && x.IsActive == "1"))
            return new(false, 409, "ErrCarSv.Ser_EngineerNo_Exist", $"Mã kỹ thuật viên '{newNo}' đã tồn tại tại đại lý '{newDealer}'.", null);

        // Partial PUT anti-wipe: giữ lại trường cũ nếu không truyền
        entity.DealerCode = newDealer;
        entity.EngineerNo = newNo;
        if (!string.IsNullOrWhiteSpace(rq.EngineerName)) entity.EngineerName = rq.EngineerName.Trim();
        if (rq.Note != null) entity.Note = rq.Note.Trim();
        if (!string.IsNullOrWhiteSpace(rq.IsActive)) entity.IsActive = rq.IsActive.Trim();
        if (!string.IsNullOrWhiteSpace(rq.IsEngineer))
        {
            entity.IsEngineer = rq.IsEngineer.Trim();
            entity.TypeEngineer = ResolveTypeEngineer(entity.IsEngineer, rq.TypeEngineer);
        }
        else if (!string.IsNullOrWhiteSpace(rq.TypeEngineer))
        {
            entity.TypeEngineer = rq.TypeEngineer.Trim();
        }
        if (!string.IsNullOrWhiteSpace(rq.GroupRName)) entity.GroupRName = rq.GroupRName.Trim();
        if (rq.PaidCreatedDate != null) entity.PaidCreatedDate = rq.PaidCreatedDate;
        if (rq.StartWorkDate != null) entity.StartWorkDate = rq.StartWorkDate;
        if (rq.FinishWorkDate != null) entity.FinishWorkDate = rq.FinishWorkDate;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(int engineerId, string? dealerCode, string actor)
    {
        if (engineerId <= 0)
            return new(false, 400, "ErrCarSv.Ser_Engineer_Update_InvalidEngineerID", "ID nhân sự (EngineerID) không hợp lệ.", null);

        var q = db.SerEngineers.Where(x => x.Id == engineerId && x.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Engineer_Delete_EngineerNotExistOrDeleted", $"Nhân sự ID={engineerId} không tồn tại hoặc đã ngừng hoạt động.", null);

        // SerEngineerController.cs L2151: Ser_Engineer_Inactive (xóa mềm IsActive = "0")
        entity.IsActive = "0";
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { deleted = entity.EngineerNo, engineerID = entity.Id, isActive = entity.IsActive });
    }
}
