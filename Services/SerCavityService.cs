using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerCavityDto
{
    public int? CavityID { get; set; }
    public string? DealerCode { get; set; }
    public string? CavityNo { get; set; }
    public string? CavityName { get; set; }
    public string? CavityType { get; set; }
    public string? NewCavityType { get; set; }
    public string? Status { get; set; }
    public string? IsActive { get; set; }
    public string? Note { get; set; }
    public DateTime? StartUseDate { get; set; }
    public DateTime? FinishUseDate { get; set; }
}

public interface ISerCavityService
{
    Task<SerPagedData<object>> SearchHQAsync(string? cavityNo, string? cavityName, string? cavityType, string? dealerCode, string? isActive, string? statusUse, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(string? cavityNo, string? cavityName, string? cavityType, string? dealerCode, string? isActive, string? statusUse, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode);
    Task<SerApiResult<object>> GetByCavityNoHQAsync(string? cavityNo, string? dealerCode);
    Task<SerApiResult<object>> GetByCavityNoDLAsync(string? cavityNo, string? dealerCode);
    Task<SerPagedData<object>> GetCavityStatusHQAsync(string? cavityNo, string? cavityName, string? cavityType, string? dealerCode, string? status, int pageIndex, int pageSize, string? isActive = null);
    Task<SerPagedData<object>> GetCavityStatusDLAsync(string? cavityNo, string? cavityName, string? cavityType, string? dealerCode, string? status, int pageIndex, int pageSize, string? isActive = null);
    Task<SerApiResult<object>> GetForSerAssignmentWorkDLAsync(string? dealerCode);
    Task<SerApiResult<object>> GetForSerAppAsync(string? dealerCode);
    Task<SerApiResult<object>> CreateAsync(SerCavityDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerCavityDto? rq, string actor, string? scopedDealer = null);
    Task<SerApiResult<object>> DeleteAsync(int cavityId, string? dealerCode, string actor);
}

/// <summary>
/// Port 1:1 SerCavityController.cs (12 actions) &amp; BizCarSv.Master.cs — Ser_Cavity (15 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerCavityController.cs
/// </summary>
public partial class SerCavityService(AppDbContext db) : ISerCavityService
{
    [GeneratedRegex("^[a-zA-Z0-9._-]+$")]
    private static partial Regex ValidCodeRegex();

    private static object Project(SerCavity x) => new
    {
        CavityID = x.Id,
        x.Id,
        x.DealerCode,
        x.CavityNo,
        x.CavityName,
        x.CavityType,
        x.NewCavityType,
        x.Status,
        x.IsActive,
        x.Note,
        x.StartUseDate,
        x.FinishUseDate,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private IQueryable<SerCavity> BuildSearchQuery(string? cavityNo, string? cavityName, string? cavityType, string? dealerCode, string? isActive, string? statusUse, string? status = null)
    {
        var q = db.SerCavities.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(cavityNo))
        {
            var pat = $"%{cavityNo.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.CavityNo, pat));
        }
        if (!string.IsNullOrWhiteSpace(cavityName))
        {
            var pat = $"%{cavityName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.CavityName, pat));
        }
        if (!string.IsNullOrWhiteSpace(cavityType))
        {
            var ct = cavityType.Trim();
            q = q.Where(x => x.CavityType == ct);
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var ia = isActive.Trim();
            q = q.Where(x => x.IsActive == ia);
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim();
            q = q.Where(x => x.Status == st);
        }
        if (string.Equals(statusUse?.Trim(), "1", StringComparison.Ordinal))
        {
            var now = DateTime.Now;
            q = q.Where(x => (x.StartUseDate == null || x.StartUseDate <= now) && (x.FinishUseDate == null || x.FinishUseDate >= now));
        }
        else if (string.Equals(statusUse?.Trim(), "2", StringComparison.Ordinal))
        {
            var now = DateTime.Now;
            q = q.Where(x => (x.StartUseDate != null && x.StartUseDate > now) || (x.FinishUseDate != null && x.FinishUseDate < now));
        }
        return q;
    }

    private async Task<SerPagedData<object>> ExecutePagedAsync(IQueryable<SerCavity> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.CavityType).ThenBy(x => x.CavityNo)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public Task<SerPagedData<object>> SearchHQAsync(string? cavityNo, string? cavityName, string? cavityType, string? dealerCode, string? isActive, string? statusUse, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildSearchQuery(cavityNo, cavityName, cavityType, dealerCode, isActive, statusUse), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(string? cavityNo, string? cavityName, string? cavityType, string? dealerCode, string? isActive, string? statusUse, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildSearchQuery(cavityNo, cavityName, cavityType, dealerCode, isActive, statusUse), pageIndex, pageSize);

    public async Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode)
    {
        var q = db.SerCavities.AsNoTracking().Where(x => x.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var rows = await q.OrderBy(x => x.CavityNo).AsNoTracking().ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_Cavity = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> GetByCavityNoHQAsync(string? cavityNo, string? dealerCode)
        => await GetByCavityNoInternalAsync(cavityNo, dealerCode);

    public async Task<SerApiResult<object>> GetByCavityNoDLAsync(string? cavityNo, string? dealerCode)
        => await GetByCavityNoInternalAsync(cavityNo, dealerCode);

    private async Task<SerApiResult<object>> GetByCavityNoInternalAsync(string? cavityNo, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(cavityNo))
            return new(false, 400, "ErrCarSv.Ser_Cavity_CavityNoEmpty", "Mã khoang sửa chữa (CavityNo) không được trống.", null);
        var no = cavityNo.Trim().ToUpperInvariant();
        var q = db.SerCavities.AsNoTracking().Where(x => x.CavityNo == no);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var item = await q.FirstOrDefaultAsync();
        if (item == null)
            return new(false, 404, "ErrCarSv.Ser_CavityNo_NotFound", $"Không tìm thấy khoang '{no}'.", null);
        return new(true, 200, "0", "OK", Project(item));
    }

    public Task<SerPagedData<object>> GetCavityStatusHQAsync(string? cavityNo, string? cavityName, string? cavityType, string? dealerCode, string? status, int pageIndex, int pageSize, string? isActive = null)
        => ExecutePagedAsync(BuildSearchQuery(cavityNo, cavityName, cavityType, dealerCode, isActive, status), pageIndex, pageSize);

    public Task<SerPagedData<object>> GetCavityStatusDLAsync(string? cavityNo, string? cavityName, string? cavityType, string? dealerCode, string? status, int pageIndex, int pageSize, string? isActive = null)
        => ExecutePagedAsync(BuildSearchQuery(cavityNo, cavityName, cavityType, dealerCode, isActive, status), pageIndex, pageSize);

    public async Task<SerApiResult<object>> GetForSerAssignmentWorkDLAsync(string? dealerCode)
    {
        var now = DateTime.Now;
        var q = db.SerCavities.AsNoTracking()
            .Where(x => x.IsActive == "1" && (x.StartUseDate == null || x.StartUseDate <= now) && (x.FinishUseDate == null || x.FinishUseDate >= now));
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var rows = await q.OrderBy(x => x.CavityNo).AsNoTracking().ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_Cavity = rows.Select(Project).ToList() });
    }

    public Task<SerApiResult<object>> GetForSerAppAsync(string? dealerCode)
        => GetForSerAssignmentWorkDLAsync(dealerCode);

    public async Task<SerApiResult<object>> CreateAsync(SerCavityDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Cavity_Create_InvalidInput", "Dữ liệu khoang sửa chữa không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.CavityNo))
            return new(false, 400, "ErrCarSv.Ser_Cavity_Create_InvalidCavityNo", "Mã khoang (CavityNo) không được trống.", null);
        var cavityNo = rq.CavityNo.Trim().ToUpperInvariant();
        if (!ValidCodeRegex().IsMatch(cavityNo))
            return new(false, 400, "ErrCarSv.Ser_Cavity_Create_CavityNoInvalidCharacters", "Mã khoang (CavityNo) chứa ký tự không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.CavityName))
            return new(false, 400, "ErrCarSv.Ser_Cavity_Create_InvalidCavityName", "Tên khoang (CavityName) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.CavityType))
            return new(false, 400, "ErrCarSv.Ser_Cavity_Create_InvalidCavityType", "Loại khoang (CavityType) không được trống.", null);
        if (rq.StartUseDate == null)
            return new(false, 400, "ErrCarSv.Ser_Cavity_Create_StartUseDateNotEmpty", "Ngày bắt đầu sử dụng (StartUseDate) không được trống.", null);
        if (rq.FinishUseDate != null && rq.StartUseDate > rq.FinishUseDate)
            return new(false, 400, "ErrCarSv.Ser_Cavity_Create_FinishUseDateMustGreaterThanStartUseDate", "Ngày ngừng sử dụng phải lớn hơn hoặc bằng ngày bắt đầu sử dụng.", null);
        if (string.IsNullOrWhiteSpace(rq.DealerCode))
            return new(false, 400, "ErrCarSv.Ser_Cavity_Create_InvalidDealerCode", "Mã đại lý (DealerCode) không được trống.", null);

        var dealerCode = rq.DealerCode.Trim().ToUpperInvariant();
        if (await db.SerCavities.AnyAsync(x => x.CavityNo == cavityNo))
            return new(false, 409, "ErrCarSv.Ser_Cavity_Create_CavityNoExist", $"Mã khoang '{cavityNo}' đã tồn tại.", null);

        var compName = string.IsNullOrWhiteSpace(rq.NewCavityType)
            ? await db.MstCompartments.AsNoTracking().Where(m => m.CompartmentCode == rq.CavityType.Trim()).Select(m => m.CompartmentName).FirstOrDefaultAsync()
            : rq.NewCavityType.Trim();

        var now = DateTime.Now;
        var entity = new SerCavity
        {
            CavityNo = cavityNo,
            CavityName = rq.CavityName.Trim(),
            CavityType = rq.CavityType.Trim(),
            NewCavityType = compName,
            DealerCode = dealerCode,
            Status = string.IsNullOrWhiteSpace(rq.Status) ? "1" : rq.Status.Trim(),
            IsActive = "1",
            Note = rq.Note?.Trim(),
            StartUseDate = rq.StartUseDate,
            FinishUseDate = rq.FinishUseDate,
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor
        };
        db.SerCavities.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerCavityDto? rq, string actor, string? scopedDealer = null)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Cavity_Update_InvalidInput", "Dữ liệu cập nhật khoang không hợp lệ.", null);
        if (rq.CavityID == null || rq.CavityID <= 0)
            return new(false, 400, "ErrCarSv.Ser_Cavity_Update_InvalidCavityID", "ID khoang (CavityID) không hợp lệ.", null);

        var q = db.SerCavities.Where(x => x.Id == rq.CavityID.Value);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var sd = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == sd);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_CavityNo_NotFound", $"Không tìm thấy khoang ID={rq.CavityID}.", null);

        var newNo = string.IsNullOrWhiteSpace(rq.CavityNo) ? entity.CavityNo : rq.CavityNo.Trim().ToUpperInvariant();
        if (!ValidCodeRegex().IsMatch(newNo))
            return new(false, 400, "ErrCarSv.Ser_Cavity_Update_CavityNoInvalidCharacters", "Mã khoang (CavityNo) chứa ký tự không hợp lệ.", null);

        var newDealer = string.IsNullOrWhiteSpace(rq.DealerCode) ? (entity.DealerCode ?? "") : rq.DealerCode.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(newDealer))
            return new(false, 400, "ErrCarSv.Ser_Cavity_Update_InvalidDealerCode", "Mã đại lý (DealerCode) không được trống.", null);

        var newStart = rq.StartUseDate ?? entity.StartUseDate;
        var newFinish = rq.FinishUseDate ?? entity.FinishUseDate;
        if (newStart != null && newFinish != null && newStart > newFinish)
            return new(false, 400, "ErrCarSv.Ser_Cavity_Update_FinishUseDateMustGreaterThanStartUseDate", "Ngày ngừng sử dụng phải lớn hơn hoặc bằng ngày bắt đầu sử dụng.", null);

        if (await db.SerCavities.AnyAsync(x => x.Id != entity.Id && x.CavityNo == newNo && x.IsActive == "1"))
            return new(false, 409, "ErrCarSv.Ser_CavityNo_Exist", $"Mã khoang '{newNo}' đã tồn tại.", null);

        // Partial PUT anti-wipe: chỉ ghi đè trường được truyền
        entity.CavityNo = newNo;
        entity.DealerCode = newDealer;
        if (!string.IsNullOrWhiteSpace(rq.CavityName)) entity.CavityName = rq.CavityName.Trim();
        if (!string.IsNullOrWhiteSpace(rq.CavityType)) entity.CavityType = rq.CavityType.Trim();
        if (!string.IsNullOrWhiteSpace(rq.NewCavityType)) entity.NewCavityType = rq.NewCavityType.Trim();
        if (!string.IsNullOrWhiteSpace(rq.Status)) entity.Status = rq.Status.Trim();
        if (!string.IsNullOrWhiteSpace(rq.IsActive)) entity.IsActive = rq.IsActive.Trim();
        if (rq.Note != null) entity.Note = rq.Note.Trim();
        if (rq.StartUseDate != null) entity.StartUseDate = rq.StartUseDate;
        if (rq.FinishUseDate != null) entity.FinishUseDate = rq.FinishUseDate;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(int cavityId, string? dealerCode, string actor)
    {
        if (cavityId <= 0)
            return new(false, 400, "ErrCarSv.Ser_Cavity_Delete_InvalidCavityID", "ID khoang (CavityID) không hợp lệ.", null);

        var q = db.SerCavities.Where(x => x.Id == cavityId && x.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Cavity_Delete_CavityNotExistOrDeleted", $"Khoang ID={cavityId} không tồn tại hoặc đã bị xóa.", null);

        // SerCavityController.cs L2640: xóa mềm IsActive = "0"
        entity.IsActive = "0";
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { deleted = entity.CavityNo, cavityID = entity.Id, isActive = entity.IsActive });
    }
}
