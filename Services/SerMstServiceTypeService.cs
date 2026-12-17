using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstServiceTypeDto
{
    public string? TypeID { get; set; }
    public string? DealerCode { get; set; }
    public string? TypeName { get; set; }
}

public interface ISerMstServiceTypeService
{
    Task<SerPagedData<object>> SearchHQAsync(string? typeId, string? dealerCode, string? typeName, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(string? typeId, string? dealerCode, string? typeName, int pageIndex, int pageSize);
    Task<SerApiResult<object>> CreateAsync(SerMstServiceTypeDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerMstServiceTypeDto? rq, string actor, string? scopedDealer = null);
    Task<SerApiResult<object>> DeleteAsync(string? typeId, string? dealerCode);
    Task<SerApiResult<object>> ImportAsync(List<SerMstServiceTypeDto>? rows, string? dealerScope, string actor);
    Task<string> BuildExportCsvAsync(string? typeId, string? dealerCode, string? typeName);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 SerMstServiceTypeController.cs (9 actions) &amp; BizCarSv.Master.cs — Ser_Mst_ServiceType (7 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMstServiceTypeController.cs
/// </summary>
public class SerMstServiceTypeService(AppDbContext db) : ISerMstServiceTypeService
{
    private static object Project(SerMstServiceType x) => new
    {
        x.Id,
        x.TypeID,
        x.DealerCode,
        x.TypeName,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLuBy
    };

    private IQueryable<SerMstServiceType> BuildQuery(string? typeId, string? dealerCode, string? typeName)
    {
        var q = db.SerMstServiceTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(typeId))
        {
            var tid = typeId.Trim();
            q = q.Where(x => x.TypeID == tid);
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
        return q;
    }

    private async Task<SerPagedData<object>> ExecutePagedAsync(IQueryable<SerMstServiceType> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.TypeID).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1);
    }

    public Task<SerPagedData<object>> SearchHQAsync(string? typeId, string? dealerCode, string? typeName, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildQuery(typeId, dealerCode, typeName), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(string? typeId, string? dealerCode, string? typeName, int pageIndex, int pageSize)
        => ExecutePagedAsync(BuildQuery(typeId, dealerCode, typeName), pageIndex, pageSize);

    public async Task<SerApiResult<object>> CreateAsync(SerMstServiceTypeDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Mst_ServiceType_Create", "Dữ liệu loại công việc không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.TypeName))
            return new(false, 400, "ErrCarSv.Ser_Mst_ServiceType_Create_InvalidTypeName", "Tên loại công việc (TypeName) không được trống.", null);

        var name = rq.TypeName.Trim();
        var dc = string.IsNullOrWhiteSpace(rq.DealerCode) ? "VNN054" : rq.DealerCode.Trim().ToUpperInvariant();
        if (await db.SerMstServiceTypes.AnyAsync(x => x.DealerCode == dc && x.TypeName == name))
            return new(false, 409, "ErrCarSv.Ser_Mst_ServiceType_Create_TypeNameExist", $"Tên loại công việc '{name}' đã tồn tại tại đại lý '{dc}'.", null);

        var typeId = string.IsNullOrWhiteSpace(rq.TypeID)
            ? $"ST{DateTime.UtcNow:yyMMddHHmmss}"
            : rq.TypeID.Trim().ToUpperInvariant();
        if (await db.SerMstServiceTypes.AnyAsync(x => x.TypeID == typeId))
            return new(false, 409, "ErrCarSv.Ser_Mst_ServiceType_Create_TypeNameExist", $"Mã loại công việc '{typeId}' đã tồn tại.", null);

        var now = DateTime.Now;
        var entity = new SerMstServiceType
        {
            TypeID = typeId,
            DealerCode = dc,
            TypeName = name,
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLuBy = actor
        };
        db.SerMstServiceTypes.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerMstServiceTypeDto? rq, string actor, string? scopedDealer = null)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Mst_ServiceType_Update", "Dữ liệu cập nhật loại công việc không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.TypeID))
            return new(false, 400, "ErrCarSv.Ser_Mst_ServiceType_Update_InvalidTypeID", "Mã loại công việc (TypeID) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.TypeName))
            return new(false, 400, "ErrCarSv.Ser_Mst_ServiceType_Update_InvalidTypeName", "Tên loại công việc (TypeName) không được trống.", null);

        var tid = rq.TypeID.Trim().ToUpperInvariant();
        var q = db.SerMstServiceTypes.Where(x => x.TypeID == tid);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var sd = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == sd);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_ServiceTypeID_NotFound", $"Không tìm thấy loại công việc '{tid}'.", null);

        var dc = string.IsNullOrWhiteSpace(rq.DealerCode) ? (entity.DealerCode ?? "VNN054") : rq.DealerCode.Trim().ToUpperInvariant();
        var name = rq.TypeName.Trim();
        if (await db.SerMstServiceTypes.AnyAsync(x => x.Id != entity.Id && x.DealerCode == dc && x.TypeName == name))
            return new(false, 409, "ErrCarSv.Ser_Mst_ServiceType_Update_TypeNameExist", $"Tên loại công việc '{name}' đã tồn tại tại đại lý '{dc}'.", null);

        // Partial PUT anti-wipe: giữ CreatedDate/CreatedBy
        entity.TypeName = name;
        if (!string.IsNullOrWhiteSpace(rq.DealerCode)) entity.DealerCode = dc;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(string? typeId, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(typeId))
            return new(false, 400, "ErrCarSv.Ser_Mst_ServiceType_Update_InvalidTypeID", "Mã loại công việc (TypeID) không được trống.", null);

        var tid = typeId.Trim().ToUpperInvariant();
        var q = db.SerMstServiceTypes.Where(x => x.TypeID == tid);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var sd = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == sd);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_ServiceTypeID_NotFound", $"Không tìm thấy loại công việc '{tid}'.", null);

        var dc = string.IsNullOrWhiteSpace(dealerCode) ? entity.DealerCode : dealerCode.Trim().ToUpperInvariant();
        var inUse = await db.SerMstServices.AnyAsync(s => (s.SerTypeID == tid || s.TypeID == tid) && (dc == null || s.DealerCode == dc || s.DealerCode == "HTC"));
        if (inUse)
            return new(false, 409, "ErrCarSv.Ser_Mst_ServiceType_Delete_UserAnother", $"Loại công việc '{tid}' đang được sử dụng trong danh mục công việc.", null);

        db.SerMstServiceTypes.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { deleted = tid });
    }

    public async Task<SerApiResult<object>> ImportAsync(List<SerMstServiceTypeDto>? rows, string? dealerScope, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_ServiceType_Import_InvalidExcelFileEmpty", "Danh sách import loại công việc không có dữ liệu.", null);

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
                return new(false, 400, "ErrCarSv.Ser_Mst_ServiceType_Import_InvalidTypeName", "Tên loại công việc (TypeName) trong file import không được trống.", null);
            }
            var name = r.TypeName.Trim();
            var dc = !string.IsNullOrWhiteSpace(dealerScope)
                ? dealerScope.Trim().ToUpperInvariant()
                : (r.DealerCode ?? "VNN054").Trim().ToUpperInvariant();
            var key = $"{dc}|{name}";
            if (!seen.Add(key))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_Mst_ServiceType_Import_InvalidDuplicate", $"Tên loại công việc '{name}' bị trùng lặp trong file import.", null);
            }
            if (await db.SerMstServiceTypes.AnyAsync(x => x.DealerCode == dc && x.TypeName == name))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_Mst_ServiceType_Import_TypeNameExist", $"Tên loại công việc '{name}' đã tồn tại.", null);
            }

            var typeId = string.IsNullOrWhiteSpace(r.TypeID) ? $"ST{now:yyMMddHHmmss}{seq++:D2}" : r.TypeID.Trim().ToUpperInvariant();
            var entity = new SerMstServiceType
            {
                TypeID = typeId,
                DealerCode = dc,
                TypeName = name,
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLuBy = actor
            };
            db.SerMstServiceTypes.Add(entity);
            imported.Add(Project(entity));
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, 200, "0", "OK", new { count = imported.Count, items = imported });
    }

    public async Task<string> BuildExportCsvAsync(string? typeId, string? dealerCode, string? typeName)
    {
        var rows = await BuildQuery(typeId, dealerCode, typeName).OrderBy(x => x.TypeID).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("TypeID,DealerCode,TypeName,CreatedBy,LogLuBy");
        foreach (var r in rows)
            sb.AppendLine($"{CsvEsc(r.TypeID)},{CsvEsc(r.DealerCode)},{CsvEsc(r.TypeName)},{CsvEsc(r.CreatedBy)},{CsvEsc(r.LogLuBy)}");
        return sb.ToString();
    }

    public string BuildTemplateCsv()
        => "TypeID,DealerCode,TypeName\r\nSCS,VNN054,Sửa chữa thân vỏ\r\n";

    private static string CsvEsc(string? s)
        => string.IsNullOrEmpty(s) ? "" : (s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s);
}
