using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerGroupRepairDto
{
    public int? GroupRID { get; set; }
    public string? DealerCode { get; set; }
    public string? GroupRNo { get; set; }
    public string? GroupRName { get; set; }
    public string? Note { get; set; }
    public string? IsActive { get; set; }
}

public interface ISerGroupRepairService
{
    Task<SerPagedData<object>> SearchHQAsync(int? groupRId, string? dealerCode, string? groupRNo, string? groupRName, string? isActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(int? groupRId, string? dealerCode, string? groupRNo, string? groupRName, string? isActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchByKeyWordHQAsync(string? dealerCode, string? keyWord, string? isActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchByKeyWordDLAsync(string? dealerCode, string? keyWord, string? isActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode);
    Task<SerApiResult<object>> CreateAsync(SerGroupRepairDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerGroupRepairDto? rq, string actor, string? scopedDealer = null);
    Task<SerApiResult<object>> DeleteAsync(int groupRId, string? dealerCode);
    Task<SerApiResult<object>> ImportAsync(List<SerGroupRepairDto>? rows, string? dealerScope, string actor);
    Task<string> BuildExportCsvAsync(string? dealerCode, string? keyWord, string? isActive);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 SerGroupRepairController.cs (12 actions) &amp; BizCarSv.Master.cs — Ser_GroupRepair (10 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerGroupRepairController.cs
/// </summary>
public partial class SerGroupRepairService(AppDbContext db) : ISerGroupRepairService
{
    [GeneratedRegex("^[a-zA-Z0-9._-]+$")]
    private static partial Regex ValidCodeRegex();

    private static object Project(SerGroupRepair x) => new
    {
        GroupRID = x.Id,
        x.Id,
        x.GroupRNo,
        x.DealerCode,
        x.GroupRName,
        x.Note,
        x.IsActive,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private IQueryable<SerGroupRepair> BuildSearchQuery(int? groupRId, string? dealerCode, string? groupRNo, string? groupRName, string? isActive)
    {
        var q = db.SerGroupRepairs.AsNoTracking().AsQueryable();
        if (groupRId is > 0) q = q.Where(x => x.Id == groupRId.Value);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(groupRNo))
        {
            var pat = $"%{groupRNo.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.GroupRNo, pat));
        }
        if (!string.IsNullOrWhiteSpace(groupRName))
        {
            var pat = $"%{groupRName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.GroupRName, pat));
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var ia = isActive.Trim();
            q = q.Where(x => x.IsActive == ia);
        }
        return q;
    }

    private async Task<SerPagedData<object>> ExecutePagedAsync(IQueryable<SerGroupRepair> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.GroupRNo).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1);
    }

    public Task<SerPagedData<object>> SearchHQAsync(int? groupRId, string? dealerCode, string? groupRNo, string? groupRName, string? isActive, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildSearchQuery(groupRId, dealerCode, groupRNo, groupRName, isActive), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(int? groupRId, string? dealerCode, string? groupRNo, string? groupRName, string? isActive, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildSearchQuery(groupRId, dealerCode, groupRNo, groupRName, isActive), pageIndex, pageSize);

    private IQueryable<SerGroupRepair> BuildKeywordQuery(string? dealerCode, string? keyWord, string? isActive)
    {
        var q = db.SerGroupRepairs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(keyWord))
        {
            var pat = $"%{keyWord.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.GroupRNo, pat) || EF.Functions.Like(x.GroupRName, pat));
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var ia = isActive.Trim();
            q = q.Where(x => x.IsActive == ia);
        }
        return q;
    }

    public Task<SerPagedData<object>> SearchByKeyWordHQAsync(string? dealerCode, string? keyWord, string? isActive, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildKeywordQuery(dealerCode, keyWord, isActive), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchByKeyWordDLAsync(string? dealerCode, string? keyWord, string? isActive, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildKeywordQuery(dealerCode, keyWord, isActive), pageIndex, pageSize);

    public async Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode)
    {
        var q = db.SerGroupRepairs.AsNoTracking().Where(x => x.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var rows = await q.OrderBy(x => x.GroupRNo).AsNoTracking().ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_GroupRepair = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> CreateAsync(SerGroupRepairDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_GroupRepair_Create", "Dữ liệu tổ sửa chữa không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.GroupRNo))
            return new(false, 400, "ErrCarSv.Ser_GroupRepair_Create_InvalidGroupRNo", "Mã tổ sửa chữa (GroupRNo) không được trống.", null);
        var no = rq.GroupRNo.Trim().ToUpperInvariant();
        if (!ValidCodeRegex().IsMatch(no))
            return new(false, 400, "ErrCarSv.Ser_GroupRepair_Create_GroupRNoInvalidCharacters", "Mã tổ sửa chữa (GroupRNo) chứa ký tự không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.GroupRName))
            return new(false, 400, "ErrCarSv.Ser_GroupRepair_Create_InvalidGroupRName", "Tên tổ sửa chữa (GroupRName) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.DealerCode))
            return new(false, 400, "ErrCarSv.Ser_GroupRepair_DealerEmpty", "Mã đại lý (DealerCode) không được trống.", null);

        var dc = rq.DealerCode.Trim().ToUpperInvariant();
        if (await db.SerGroupRepairs.AnyAsync(x => x.DealerCode == dc && x.GroupRNo == no))
            return new(false, 409, "ErrCarSv.Ser_GroupRepairNo_Exist", $"Mã tổ sửa chữa '{no}' đã tồn tại tại đại lý '{dc}'.", null);

        var now = DateTime.Now;
        var entity = new SerGroupRepair
        {
            GroupRNo = no,
            DealerCode = dc,
            GroupRName = rq.GroupRName.Trim(),
            Note = rq.Note?.Trim(),
            IsActive = string.IsNullOrWhiteSpace(rq.IsActive) ? "1" : rq.IsActive.Trim(),
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor
        };
        db.SerGroupRepairs.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerGroupRepairDto? rq, string actor, string? scopedDealer = null)
    {
        if (rq == null || rq.GroupRID == null || rq.GroupRID <= 0)
            return new(false, 400, "ErrCarSv.Ser_GroupRepair_Update", "ID tổ sửa chữa (GroupRID) không hợp lệ.", null);

        var q = db.SerGroupRepairs.Where(x => x.Id == rq.GroupRID.Value);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var sd = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == sd);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_GroupRepairNo_NotFound", $"Không tìm thấy tổ sửa chữa GroupRID={rq.GroupRID}.", null);

        var newNo = string.IsNullOrWhiteSpace(rq.GroupRNo) ? entity.GroupRNo : rq.GroupRNo.Trim().ToUpperInvariant();
        if (!ValidCodeRegex().IsMatch(newNo))
            return new(false, 400, "ErrCarSv.Ser_GroupRepair_Update_GroupRNoInvalidCharacters", "Mã tổ sửa chữa (GroupRNo) chứa ký tự không hợp lệ.", null);

        var newDealer = string.IsNullOrWhiteSpace(rq.DealerCode) ? entity.DealerCode : rq.DealerCode.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(newDealer))
            return new(false, 400, "ErrCarSv.Ser_GroupRepair_DealerEmpty", "Mã đại lý (DealerCode) không được trống.", null);

        if (await db.SerGroupRepairs.AnyAsync(x => x.Id != entity.Id && x.DealerCode == newDealer && x.GroupRNo == newNo && x.IsActive == "1"))
            return new(false, 409, "ErrCarSv.Ser_GroupRepairNo_Exist", $"Mã tổ sửa chữa '{newNo}' đã tồn tại tại đại lý '{newDealer}'.", null);

        // Partial PUT anti-wipe
        entity.GroupRNo = newNo;
        entity.DealerCode = newDealer;
        if (!string.IsNullOrWhiteSpace(rq.GroupRName)) entity.GroupRName = rq.GroupRName.Trim();
        if (rq.Note != null) entity.Note = rq.Note.Trim();
        if (!string.IsNullOrWhiteSpace(rq.IsActive)) entity.IsActive = rq.IsActive.Trim();
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(int groupRId, string? dealerCode)
    {
        if (groupRId <= 0)
            return new(false, 400, "ErrCarSv.Ser_GroupRepair_Delete", "ID tổ sửa chữa (GroupRID) không hợp lệ.", null);

        var q = db.SerGroupRepairs.Where(x => x.Id == groupRId);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_GroupRepairNo_NotFound", $"Không tìm thấy tổ sửa chữa GroupRID={groupRId}.", null);

        db.SerGroupRepairs.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { deleted = entity.GroupRNo, groupRID = entity.Id });
    }

    public async Task<SerApiResult<object>> ImportAsync(List<SerGroupRepairDto>? rows, string? dealerScope, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_GroupRepair_Import_InvalidExcelFileEmpty", "Danh sách import tổ sửa chữa không có dữ liệu.", null);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var now = DateTime.Now;
        var imported = new List<object>();

        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.GroupRNo))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_GroupRepair_Import_InvalidGroupRNo", "Mã tổ sửa chữa (GroupRNo) trong file import không được trống.", null);
            }
            var no = r.GroupRNo.Trim().ToUpperInvariant();
            if (!ValidCodeRegex().IsMatch(no))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_GroupRepair_Import_GroupRNoInvalidCharacters", $"Mã tổ '{no}' chứa ký tự không hợp lệ.", null);
            }
            if (string.IsNullOrWhiteSpace(r.GroupRName))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_GroupRepair_Import_InvalidGroupRName", $"Tên tổ của mã '{no}' không được trống.", null);
            }
            var dc = !string.IsNullOrWhiteSpace(dealerScope)
                ? dealerScope.Trim().ToUpperInvariant()
                : (r.DealerCode ?? "VNN054").Trim().ToUpperInvariant();

            var key = $"{dc}|{no}";
            if (!seen.Add(key))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_GroupRepair_Import_InvalidDuplicate", $"Mã tổ '{no}' bị trùng lặp trong file import.", null);
            }
            if (await db.SerGroupRepairs.AnyAsync(x => x.DealerCode == dc && x.GroupRNo == no))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_GroupRepair_Import_GroupRNoExist", $"Mã tổ '{no}' đã tồn tại trong CSDL.", null);
            }

            var entity = new SerGroupRepair
            {
                GroupRNo = no,
                DealerCode = dc,
                GroupRName = r.GroupRName.Trim(),
                Note = r.Note?.Trim(),
                IsActive = string.IsNullOrWhiteSpace(r.IsActive) ? "1" : r.IsActive.Trim(),
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLUBy = actor
            };
            db.SerGroupRepairs.Add(entity);
            imported.Add(Project(entity));
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, 200, "0", "OK", new { count = imported.Count, items = imported });
    }

    public async Task<string> BuildExportCsvAsync(string? dealerCode, string? keyWord, string? isActive)
    {
        var rows = await BuildKeywordQuery(dealerCode, keyWord, isActive).OrderBy(x => x.GroupRNo).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("GroupRID,DealerCode,GroupRNo,GroupRName,Note,IsActive,LogLUBy");
        foreach (var r in rows)
            sb.AppendLine($"{r.Id},{CsvEsc(r.DealerCode)},{CsvEsc(r.GroupRNo)},{CsvEsc(r.GroupRName)},{CsvEsc(r.Note)},{CsvEsc(r.IsActive)},{CsvEsc(r.LogLUBy)}");
        return sb.ToString();
    }

    public string BuildTemplateCsv()
        => "DealerCode,GroupRNo,GroupRName,Note,IsActive\r\nVNN054,TO04,Tổ Điện - Điều hòa,Chẩn đoán hệ thống điện,1\r\n";

    private static string CsvEsc(string? s)
        => string.IsNullOrEmpty(s) ? "" : (s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s);
}
