using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstPartTypeDto
{
    public string? PartTypeID { get; set; }
    public string? DealerCode { get; set; }
    public string? TypeName { get; set; }
    public string? IsActive { get; set; }
    public string? TypeCodeTST { get; set; }
}

public interface ISerMstPartTypeService
{
    Task<SerPagedData<object>> SearchHQAsync(string? partTypeId, string? dealerCode, string? typeName, string? isActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(string? partTypeId, string? dealerCode, string? typeName, string? isActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode);
    Task<SerApiResult<object>> CreateAsync(SerMstPartTypeDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerMstPartTypeDto? rq, string actor, string? scopedDealer = null);
    Task<SerApiResult<object>> DeleteAsync(string? partTypeId, string? dealerCode);
    Task<SerApiResult<object>> ImportAsync(List<SerMstPartTypeDto>? rows, string? dealerScope, string actor);
    Task<string> BuildExportCsvAsync(string? partTypeId, string? dealerCode, string? typeName, string? isActive);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 SerMSTPartTypeController.cs (10 actions) &amp; BizCarSv.Master.cs — Ser_MST_PartType (9 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMSTPartTypeController.cs
/// </summary>
public class SerMstPartTypeService(AppDbContext db) : ISerMstPartTypeService
{
    private static object Project(SerMstPartType x) => new
    {
        x.Id,
        x.PartTypeID,
        x.DealerCode,
        x.TypeName,
        x.IsActive,
        x.TypeCodeTST,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private IQueryable<SerMstPartType> BuildQuery(string? partTypeId, string? dealerCode, string? typeName, string? isActive)
    {
        var q = db.SerMstPartTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(partTypeId))
        {
            var pid = partTypeId.Trim();
            q = q.Where(x => x.PartTypeID == pid || x.Id.ToString() == pid);
        }
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(typeName))
        {
            var pat = $"%{typeName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.TypeName, pat));
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var ia = isActive.Trim();
            q = q.Where(x => x.IsActive == ia);
        }
        return q;
    }

    private async Task<SerPagedData<object>> ExecutePagedAsync(IQueryable<SerMstPartType> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.PartTypeID).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1);
    }

    public Task<SerPagedData<object>> SearchHQAsync(string? partTypeId, string? dealerCode, string? typeName, string? isActive, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildQuery(partTypeId, dealerCode, typeName, isActive), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(string? partTypeId, string? dealerCode, string? typeName, string? isActive, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildQuery(partTypeId, dealerCode, typeName, isActive), pageIndex, pageSize);

    public async Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode)
    {
        var q = db.SerMstPartTypes.AsNoTracking().Where(x => x.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var rows = await q.OrderBy(x => x.PartTypeID).AsNoTracking().ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_MST_PartType = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> CreateAsync(SerMstPartTypeDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Mst_PartType_Create", "Dữ liệu loại hàng phụ tùng không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.TypeName))
            return new(false, 400, "ErrCarSv.Ser_MST_PartType_Create_InvalidTypeName", "Tên loại hàng không được trống.", null);

        var name = rq.TypeName.Trim();
        var dc = string.IsNullOrWhiteSpace(rq.DealerCode) ? "VNN054" : rq.DealerCode.Trim().ToUpperInvariant();
        if (await db.SerMstPartTypes.AnyAsync(x => x.TypeName == name && x.DealerCode == dc))
            return new(false, 409, "ErrCarSv.Ser_MST_PartType_Create_TypeNameExist", $"Tên loại hàng '{name}' đã tồn tại tại đại lý '{dc}'.", null);

        var ptId = string.IsNullOrWhiteSpace(rq.PartTypeID) ? $"PT{DateTime.UtcNow:yyMMddHHmmss}" : rq.PartTypeID.Trim().ToUpperInvariant();
        if (await db.SerMstPartTypes.AnyAsync(x => x.PartTypeID == ptId))
            return new(false, 409, "ErrCarSv.Ser_MST_PartType_Create_TypeNameExist", $"PartTypeID '{ptId}' đã tồn tại.", null);

        var now = DateTime.Now;
        var entity = new SerMstPartType
        {
            PartTypeID = ptId,
            DealerCode = dc,
            TypeName = name,
            IsActive = string.IsNullOrWhiteSpace(rq.IsActive) ? "1" : rq.IsActive.Trim(),
            TypeCodeTST = rq.TypeCodeTST?.Trim(),
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor
        };
        db.SerMstPartTypes.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerMstPartTypeDto? rq, string actor, string? scopedDealer = null)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.PartTypeID))
            return new(false, 400, "ErrCarSv.Ser_Mst_PartType_Update", "Mã PartTypeID không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.TypeName))
            return new(false, 400, "ErrCarSv.Ser_MST_PartType_Update_InvalidTypeName", "Tên loại hàng không được trống.", null);

        var pid = rq.PartTypeID.Trim();
        var q = db.SerMstPartTypes.Where(x => x.PartTypeID == pid || x.Id.ToString() == pid);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var sd = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == sd);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_PartType_NotFound", $"Không tìm thấy loại hàng '{pid}'.", null);

        var name = rq.TypeName.Trim();
        var dc = string.IsNullOrWhiteSpace(rq.DealerCode) ? (entity.DealerCode ?? "VNN054") : rq.DealerCode.Trim().ToUpperInvariant();
        if (await db.SerMstPartTypes.AnyAsync(x => x.Id != entity.Id && x.TypeName == name && x.DealerCode == dc))
            return new(false, 409, "ErrCarSv.Ser_MST_PartType_Update_TypeNameExist", $"Tên loại hàng '{name}' đã tồn tại tại đại lý '{dc}'.", null);

        // Partial PUT anti-wipe
        entity.TypeName = name;
        if (!string.IsNullOrWhiteSpace(rq.DealerCode)) entity.DealerCode = dc;
        if (!string.IsNullOrWhiteSpace(rq.IsActive)) entity.IsActive = rq.IsActive.Trim();
        if (rq.TypeCodeTST != null) entity.TypeCodeTST = rq.TypeCodeTST.Trim();
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(string? partTypeId, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(partTypeId))
            return new(false, 400, "ErrCarSv.Ser_Mst_PartType_Delete", "Mã PartTypeID không được trống.", null);

        var pid = partTypeId.Trim();
        var q = db.SerMstPartTypes.Where(x => x.PartTypeID == pid || x.Id.ToString() == pid);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_PartType_NotFound", $"Không tìm thấy loại hàng '{pid}'.", null);

        if (await db.Parts.AnyAsync(p => p.PartTypeID == entity.PartTypeID))
            return new(false, 409, "ErrCarSv.Ser_Mst_PartType_InUse", $"Loại hàng '{entity.TypeName}' đang có phụ tùng, không xóa được.", null);
        db.SerMstPartTypes.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { deleted = entity.PartTypeID });
    }

    public async Task<SerApiResult<object>> ImportAsync(List<SerMstPartTypeDto>? rows, string? dealerScope, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_MST_PartType_Import_InvalidExcelFileEmpty", "Danh sách import loại hàng không có dữ liệu.", null);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var now = DateTime.Now;
        var imported = new List<object>();

        await using var tx = await db.Database.BeginTransactionAsync();
        var seq = 1;
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.TypeName))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_PartType_Import_InvalidTypeName", "Tên loại hàng trong file import không được trống.", null);
            }
            var name = r.TypeName.Trim();
            var dc = !string.IsNullOrWhiteSpace(dealerScope)
                ? dealerScope.Trim().ToUpperInvariant()
                : (r.DealerCode ?? "VNN054").Trim().ToUpperInvariant();
            if (!seen.Add($"{dc}|{name}"))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_MST_PartType_Import_InvalidTypeNameDuplicate", $"Tên loại hàng '{name}' bị trùng lặp trong file import.", null);
            }
            if (await db.SerMstPartTypes.AnyAsync(x => x.TypeName == name && x.DealerCode == dc))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_MST_PartType_Import_TypeNameExist", $"Tên loại hàng '{name}' đã tồn tại.", null);
            }

            var ptId = string.IsNullOrWhiteSpace(r.PartTypeID) ? $"PT{now:yyMMddHHmmss}{seq++:D2}" : r.PartTypeID.Trim().ToUpperInvariant();
            var entity = new SerMstPartType
            {
                PartTypeID = ptId,
                DealerCode = dc,
                TypeName = name,
                IsActive = string.IsNullOrWhiteSpace(r.IsActive) ? "1" : r.IsActive.Trim(),
                TypeCodeTST = r.TypeCodeTST?.Trim(),
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLUBy = actor
            };
            db.SerMstPartTypes.Add(entity);
            imported.Add(Project(entity));
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, 200, "0", "OK", new { count = imported.Count, items = imported });
    }

    public async Task<string> BuildExportCsvAsync(string? partTypeId, string? dealerCode, string? typeName, string? isActive)
    {
        var rows = await BuildQuery(partTypeId, dealerCode, typeName, isActive).OrderBy(x => x.PartTypeID).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("PartTypeID,DealerCode,TypeName,IsActive,TypeCodeTST,LogLUBy");
        foreach (var r in rows)
            sb.AppendLine($"{CsvEsc(r.PartTypeID)},{CsvEsc(r.DealerCode)},{CsvEsc(r.TypeName)},{CsvEsc(r.IsActive)},{CsvEsc(r.TypeCodeTST)},{CsvEsc(r.LogLUBy)}");
        return sb.ToString();
    }

    public string BuildTemplateCsv()
        => "PartTypeID,DealerCode,TypeName,IsActive,TypeCodeTST\r\nPT04,VNN054,Vật tư tiêu hao,1,CONSUMABLE\r\n";

    private static string CsvEsc(string? s)
        => string.IsNullOrEmpty(s) ? "" : (s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s);
}
