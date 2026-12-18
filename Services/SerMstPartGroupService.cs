using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstPartGroupDto
{
    public string? PartGroupID { get; set; }
    public string? DealerCode { get; set; }
    public int? ParentID { get; set; }
    public string? FamilyID { get; set; }
    public int? OrderID { get; set; }
    public string? GroupCode { get; set; }
    public string? GroupName { get; set; }
    public string? IsActive { get; set; }
}

public interface ISerMstPartGroupService
{
    Task<SerPagedData<object>> SearchHQAsync(string? partGroupId, string? groupCode, string? groupName, string? dealerCode, string? isActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(string? partGroupId, string? groupCode, string? groupName, string? dealerCode, string? isActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode);
    Task<SerApiResult<object>> GetForSerOrderPartDLAsync(string? dealerCode, string? flagTST = null);
    Task<SerApiResult<object>> CreateAsync(SerMstPartGroupDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerMstPartGroupDto? rq, string actor, string? scopedDealer = null);
    Task<SerApiResult<object>> DeleteAsync(string? partGroupId, string? dealerCode);
    Task<SerApiResult<object>> ImportAsync(List<SerMstPartGroupDto>? rows, string? dealerScope, string actor);
    Task<string> BuildExportCsvAsync(string? partGroupId, string? groupCode, string? groupName, string? dealerCode, string? isActive);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 SerMSTPartGroupController.cs (11 actions) &amp; BizCarSv.Master.cs — Ser_MST_PartGroup (12 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMSTPartGroupController.cs
/// </summary>
public class SerMstPartGroupService(AppDbContext db) : ISerMstPartGroupService
{
    private static object Project(SerMstPartGroup x) => new
    {
        x.Id,
        x.PartGroupID,
        x.DealerCode,
        x.ParentID,
        x.FamilyID,
        x.OrderID,
        x.GroupCode,
        x.GroupName,
        x.IsActive,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private IQueryable<SerMstPartGroup> BuildQuery(string? partGroupId, string? groupCode, string? groupName, string? dealerCode, string? isActive)
    {
        var q = db.SerMstPartGroups.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(partGroupId))
        {
            var pid = partGroupId.Trim();
            q = q.Where(x => x.PartGroupID == pid || x.Id.ToString() == pid);
        }
        if (!string.IsNullOrWhiteSpace(groupCode))
        {
            var pat = $"%{groupCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.GroupCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(groupName))
        {
            var pat = $"%{groupName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.GroupName, pat));
        }
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var ia = isActive.Trim();
            q = q.Where(x => x.IsActive == ia);
        }
        return q;
    }

    private async Task<SerPagedData<object>> ExecutePagedAsync(IQueryable<SerMstPartGroup> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.PartGroupID).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1);
    }

    public Task<SerPagedData<object>> SearchHQAsync(string? partGroupId, string? groupCode, string? groupName, string? dealerCode, string? isActive, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildQuery(partGroupId, groupCode, groupName, dealerCode, isActive), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(string? partGroupId, string? groupCode, string? groupName, string? dealerCode, string? isActive, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildQuery(partGroupId, groupCode, groupName, dealerCode, isActive), pageIndex, pageSize);

    public async Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode)
    {
        var q = db.SerMstPartGroups.AsNoTracking().Where(x => x.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var rows = await q.OrderBy(x => x.PartGroupID).AsNoTracking().ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_MST_PartGroup = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> GetForSerOrderPartDLAsync(string? dealerCode, string? flagTST = null)
    {
        var q = db.SerMstPartTypes.AsNoTracking().Where(x => x.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (string.Equals(flagTST?.Trim(), "1", StringComparison.Ordinal))
        {
            var allowed = new[] { "1", "2", "3", "4", "5", "6" };
            q = q.Where(x => x.TypeCodeTST != null && allowed.Contains(x.TypeCodeTST));
        }
        var rows = await q.OrderBy(x => x.TypeCodeTST).ThenBy(x => x.PartTypeID).AsNoTracking().ToListAsync();
        var mapped = rows.Select(x => (object)new
        {
            PartGroupID = x.PartTypeID,
            GroupCode = x.PartTypeID,
            GroupName = x.TypeName,
            x.TypeCodeTST,
            x.DealerCode,
            x.IsActive
        }).ToList();
        return new(true, 200, "0", "OK", new { Lst_Ser_MST_PartGroup = mapped });
    }

    public async Task<SerApiResult<object>> CreateAsync(SerMstPartGroupDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_MST_PartGroup_Create", "Dữ liệu nhóm phụ tùng không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.GroupCode))
            return new(false, 400, "ErrCarSv.Ser_MST_PartGroup_Create_InvalidGroupCode", "Mã nhóm phụ tùng (GroupCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.GroupName))
            return new(false, 400, "ErrCarSv.Ser_MST_PartGroup_Create_InvalidGroupName", "Tên nhóm phụ tùng (GroupName) không được trống.", null);

        var code = rq.GroupCode.Trim().ToUpperInvariant();
        var dc = string.IsNullOrWhiteSpace(rq.DealerCode) ? "VNN054" : rq.DealerCode.Trim().ToUpperInvariant();

        if (rq.ParentID is < 0)
            return new(false, 400, "ErrCarSv.Ser_MST_PartGroup_Create_InvalidParentID", "ParentID không hợp lệ.", null);
        if (rq.ParentID is > 0 && !await db.SerMstPartGroups.AnyAsync(x => x.Id == rq.ParentID.Value))
            return new(false, 400, "ErrCarSv.Ser_MST_PartGroup_Create_InvalidParentID", $"Không tìm thấy nhóm cha ParentID={rq.ParentID}.", null);

        if (await db.SerMstPartGroups.AnyAsync(x => x.GroupCode == code && x.DealerCode == dc && x.IsActive == "1"))
            return new(false, 409, "ErrCarSv.Ser_MST_PartGroup_Create_GroupCodeExist", $"Mã nhóm '{code}' đã tồn tại tại đại lý '{dc}'.", null);

        var pgId = string.IsNullOrWhiteSpace(rq.PartGroupID) ? $"PG{DateTime.UtcNow:yyMMddHHmmssfff}" : rq.PartGroupID.Trim().ToUpperInvariant();
        if (await db.SerMstPartGroups.AnyAsync(x => x.PartGroupID == pgId))
            return new(false, 409, "ErrCarSv.Ser_MST_PartGroup_Create_GroupCodeExist", $"PartGroupID '{pgId}' đã tồn tại.", null);

        var now = DateTime.Now;
        var entity = new SerMstPartGroup
        {
            PartGroupID = pgId,
            DealerCode = dc,
            ParentID = rq.ParentID,
            OrderID = rq.OrderID,
            GroupCode = code,
            GroupName = rq.GroupName.Trim(),
            IsActive = string.IsNullOrWhiteSpace(rq.IsActive) ? "1" : rq.IsActive.Trim(),
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor
        };
        db.SerMstPartGroups.Add(entity);
        await db.SaveChangesAsync();

        if (string.IsNullOrWhiteSpace(rq.FamilyID))
        {
            if (entity.ParentID is > 0)
            {
                var parent = await db.SerMstPartGroups.AsNoTracking().FirstOrDefaultAsync(x => x.Id == entity.ParentID.Value);
                entity.FamilyID = parent != null && !string.IsNullOrWhiteSpace(parent.FamilyID)
                    ? $"{parent.FamilyID}/{entity.Id}"
                    : $"{entity.ParentID}/{entity.Id}";
            }
            else
            {
                entity.FamilyID = $"{entity.Id}";
            }
        }
        else
        {
            entity.FamilyID = rq.FamilyID.Trim();
        }
        await db.SaveChangesAsync();

        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerMstPartGroupDto? rq, string actor, string? scopedDealer = null)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_MST_PartGroup_Update", "Dữ liệu cập nhật nhóm phụ tùng không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.PartGroupID))
            return new(false, 400, "ErrCarSv.Ser_MST_PartGroup_Update_InvalidPartGroupID", "Mã PartGroupID không được trống.", null);

        var pid = rq.PartGroupID.Trim();
        var q = db.SerMstPartGroups.Where(x => x.PartGroupID == pid || x.Id.ToString() == pid);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var sd = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == sd);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_MST_PartGroup_Delete_PartGroupIDNotExist", $"Không tìm thấy nhóm phụ tùng '{pid}'.", null);

        if (rq.ParentID is < 0 || rq.ParentID == entity.Id)
            return new(false, 400, "ErrCarSv.Ser_MST_PartGroup_Update_InvalidParentID", "ParentID không hợp lệ.", null);
        if (rq.ParentID is > 0 && !await db.SerMstPartGroups.AnyAsync(x => x.Id == rq.ParentID.Value))
            return new(false, 400, "ErrCarSv.Ser_MST_PartGroup_Update_InvalidParentID", $"Không tìm thấy nhóm cha ParentID={rq.ParentID}.", null);

        var newCode = string.IsNullOrWhiteSpace(rq.GroupCode) ? entity.GroupCode : rq.GroupCode.Trim().ToUpperInvariant();
        var newDealer = string.IsNullOrWhiteSpace(rq.DealerCode) ? (entity.DealerCode ?? "VNN054") : rq.DealerCode.Trim().ToUpperInvariant();

        if (await db.SerMstPartGroups.AnyAsync(x => x.Id != entity.Id && x.GroupCode == newCode && x.DealerCode == newDealer && x.IsActive == "1"))
            return new(false, 409, "ErrCarSv.Ser_MST_PartGroup_Update_GroupCodeExist", $"Mã nhóm '{newCode}' đã tồn tại tại đại lý '{newDealer}'.", null);

        // Partial PUT anti-wipe
        entity.GroupCode = newCode;
        entity.DealerCode = newDealer;
        if (!string.IsNullOrWhiteSpace(rq.GroupName)) entity.GroupName = rq.GroupName.Trim();
        var parentChanged = rq.ParentID != null && rq.ParentID != entity.ParentID;
        if (rq.ParentID != null) entity.ParentID = rq.ParentID == 0 ? null : rq.ParentID;
        if (rq.OrderID != null) entity.OrderID = rq.OrderID;
        if (!string.IsNullOrWhiteSpace(rq.FamilyID))
        {
            entity.FamilyID = rq.FamilyID.Trim();
        }
        else if (parentChanged)
        {
            if (entity.ParentID is > 0)
            {
                var parent = await db.SerMstPartGroups.AsNoTracking().FirstOrDefaultAsync(x => x.Id == entity.ParentID.Value);
                entity.FamilyID = parent != null && !string.IsNullOrWhiteSpace(parent.FamilyID)
                    ? $"{parent.FamilyID}/{entity.Id}"
                    : $"{entity.ParentID}/{entity.Id}";
            }
            else
            {
                entity.FamilyID = $"{entity.Id}";
            }
        }
        if (!string.IsNullOrWhiteSpace(rq.IsActive)) entity.IsActive = rq.IsActive.Trim();
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(string? partGroupId, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(partGroupId))
            return new(false, 400, "ErrCarSv.Ser_MST_PartGroup_Delete_PartGroupIDNotEmpty", "Mã PartGroupID không được trống.", null);

        var pid = partGroupId.Trim();
        var q = db.SerMstPartGroups.Where(x => x.PartGroupID == pid || x.Id.ToString() == pid);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_MST_PartGroup_Delete_PartGroupIDNotExist", $"Không tìm thấy nhóm phụ tùng '{pid}'.", null);

        if (await db.SerMstPartGroups.AnyAsync(x => x.ParentID == entity.Id))
            return new(false, 409, "ErrCarSv.Ser_Mst_PartGroupCode_Delete_PartGroupCodeHasChild", $"Nhóm '{entity.PartGroupID}' đang có nhóm con nên không thể xóa.", null);

        if (await db.Parts.AnyAsync(p => p.PartGroupID == entity.PartGroupID))
            return new(false, 409, "ErrCarSv.Ser_MST_PartGroup_Delete_PartGroupIDHasPartCode", $"Đã có phụ tùng thuộc nhóm '{entity.PartGroupID}', không được phép xóa.", null);

        db.SerMstPartGroups.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { deleted = entity.PartGroupID });
    }

    public async Task<SerApiResult<object>> ImportAsync(List<SerMstPartGroupDto>? rows, string? dealerScope, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_MST_PartGroup_Import_InvalidExcelFileEmpty", "Danh sách import nhóm phụ tùng không có dữ liệu.", null);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var now = DateTime.Now;
        var imported = new List<object>();

        await using var tx = await db.Database.BeginTransactionAsync();
        var seq = 1;
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.GroupCode))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_PartGroup_Import_InvalidGroupCode", "Mã nhóm phụ tùng (GroupCode) trong file import không được trống.", null);
            }
            if (string.IsNullOrWhiteSpace(r.GroupName))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_PartGroup_Import_InvalidGroupName", "Tên nhóm phụ tùng (GroupName) trong file import không được trống.", null);
            }

            var code = r.GroupCode.Trim().ToUpperInvariant();
            var dc = !string.IsNullOrWhiteSpace(dealerScope)
                ? dealerScope.Trim().ToUpperInvariant()
                : (r.DealerCode ?? "VNN054").Trim().ToUpperInvariant();

            if (!seen.Add($"{dc}|{code}"))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_MST_PartGroup_Import_InvalidDuplicate", $"Mã nhóm '{code}' bị trùng lặp trong file import.", null);
            }
            if (await db.SerMstPartGroups.AnyAsync(x => x.GroupCode == code && x.DealerCode == dc && x.IsActive == "1"))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_MST_PartGroup_Import_GroupCodeExist", $"Mã nhóm '{code}' đã tồn tại trong CSDL.", null);
            }

            var pgId = string.IsNullOrWhiteSpace(r.PartGroupID) ? $"PG{now:yyMMddHHmmss}{seq++:D2}" : r.PartGroupID.Trim().ToUpperInvariant();
            var entity = new SerMstPartGroup
            {
                PartGroupID = pgId,
                DealerCode = dc,
                ParentID = r.ParentID,
                FamilyID = r.FamilyID,
                OrderID = r.OrderID,
                GroupCode = code,
                GroupName = r.GroupName.Trim(),
                IsActive = string.IsNullOrWhiteSpace(r.IsActive) ? "1" : r.IsActive.Trim(),
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLUBy = actor
            };
            db.SerMstPartGroups.Add(entity);
            imported.Add(Project(entity));
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, 200, "0", "OK", new { count = imported.Count, items = imported });
    }

    public async Task<string> BuildExportCsvAsync(string? partGroupId, string? groupCode, string? groupName, string? dealerCode, string? isActive)
    {
        var rows = await BuildQuery(partGroupId, groupCode, groupName, dealerCode, isActive).OrderBy(x => x.PartGroupID).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("PartGroupID,DealerCode,ParentID,OrderID,GroupCode,GroupName,IsActive,LogLUBy");
        foreach (var r in rows)
            sb.AppendLine($"{CsvEsc(r.PartGroupID)},{CsvEsc(r.DealerCode)},{r.ParentID},{r.OrderID},{CsvEsc(r.GroupCode)},{CsvEsc(r.GroupName)},{CsvEsc(r.IsActive)},{CsvEsc(r.LogLUBy)}");
        return sb.ToString();
    }

    public string BuildTemplateCsv()
        => "PartGroupID,DealerCode,ParentID,OrderID,GroupCode,GroupName,IsActive\r\nPG99,VNN054,0,1,PT_DIEN,Phụ tùng hệ thống điện,1\r\n";

    private static string CsvEsc(string? s)
        => string.IsNullOrEmpty(s) ? "" : (s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s);
}
