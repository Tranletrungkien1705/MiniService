using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstVINModelOrginalDto
{
    public string? VINCode { get; set; }
    public string? ModelCode { get; set; }
    public string? OrginalCode { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
}

public interface IMstVINModelOrginalService
{
    Task<SerPagedData<object>> SearchAsync(string? modelCode, string? keyWork, string? isActive, string? orginalCode, int pageIndex, int pageSize);
    Task<SerPagedData<object>> GetAllModelAsync();
    Task<SerApiResult<object>> CreateAsync(MstVINModelOrginalDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(MstVINModelOrginalDto? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(string? vinCode);
    Task<SerApiResult<object>> DeleteMultipleAsync(List<MstVINModelOrginalDto>? items);
    Task<SerApiResult<object>> ImportAsync(List<MstVINModelOrginalDto>? rows, string actor);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 Mst_VINModelOrginalController.cs (8 actions) &amp; BizCarSv.Master.cs — Mst_VINModelOrginal (9 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\Mst_VINModelOrginalController.cs
/// </summary>
public partial class MstVINModelOrginalService(AppDbContext db) : IMstVINModelOrginalService
{
    [GeneratedRegex("^[a-zA-Z0-9]+$")]
    private static partial Regex AlphaNumRegex();

    private static object Project(MstVINModelOrginal x) => new
    {
        x.Id,
        x.VINCode,
        x.ModelCode,
        x.OrginalCode,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy,
        x.FlagActive,
        x.Remark
    };

    public async Task<SerPagedData<object>> SearchAsync(string? modelCode, string? keyWork, string? isActive, string? orginalCode, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        // Mst_VINModelOrginalController.cs L152-155: GenLikeCondition2Percent trên cả 4 tham số
        var q = db.MstVINModelOrginals.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(modelCode))
        {
            var pat = $"%{modelCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ModelCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(keyWork))
        {
            var pat = $"%{keyWork.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.VINCode, pat) || EF.Functions.Like(x.ModelCode, pat) || EF.Functions.Like(x.OrginalCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var pat = $"%{isActive.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.FlagActive, pat));
        }
        if (!string.IsNullOrWhiteSpace(orginalCode))
        {
            var pat = $"%{orginalCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.OrginalCode, pat));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.VINCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerPagedData<object>> GetAllModelAsync()
    {
        var rows = await db.MstVINModelOrginals.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.VINCode)
            .ToListAsync();
        var items = rows.DistinctBy(x => x.ModelCode, StringComparer.OrdinalIgnoreCase).Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerApiResult<object>> CreateAsync(MstVINModelOrginalDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Create_InvalidInput", "Dữ liệu VIN-Model-Orginal không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.VINCode))
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Create_VINCodeNotEmpty", "Đầu số VIN (VINCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.ModelCode))
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Create_ModelCodeNotEmpty", "Mã Model (ModelCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.OrginalCode))
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Create_OrginalCodeNotEmpty", "Mã nguồn gốc (OrginalCode) không được trống.", null);

        var vin = rq.VINCode.Trim().ToUpperInvariant();
        if (vin.Length != 4 && vin.Length != 5)
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Create_InvalidVINCode_Length", "Đầu số VIN (VINCode) phải có đúng 4 hoặc 5 ký tự.", null);
        if (!AlphaNumRegex().IsMatch(vin))
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Create_InvalidVINCode", "Đầu số VIN (VINCode) chỉ được chứa chữ và số.", null);
        var model = rq.ModelCode.Trim();
        if (model.Length > 50)
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Import_InvalidModelCode", "Mã Model (ModelCode) không được vượt quá 50 ký tự.", null);

        var now = DateTime.Now;
        var entity = await db.MstVINModelOrginals.FirstOrDefaultAsync(x => x.VINCode == vin);
        if (entity == null)
        {
            entity = new MstVINModelOrginal
            {
                VINCode = vin,
                ModelCode = model,
                OrginalCode = rq.OrginalCode.Trim(),
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                Remark = rq.Remark?.Trim(),
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLUBy = actor
            };
            db.MstVINModelOrginals.Add(entity);
        }
        else
        {
            // Mst_VINModelOrginalController.Create gọi Mst_VINModelOrginal_Import (upsert + giữ nguyên CreatedDate/CreatedBy)
            entity.ModelCode = model;
            entity.OrginalCode = rq.OrginalCode.Trim();
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
            if (rq.Remark != null) entity.Remark = rq.Remark.Trim();
            entity.LogLUDateTime = now;
            entity.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(MstVINModelOrginalDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Update_InvalidInput", "Dữ liệu cập nhật VIN-Model-Orginal không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.VINCode))
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Update_VINCodeNotEmpty", "Đầu số VIN (VINCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.ModelCode))
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Update_ModelCodeNotEmpty", "Mã Model (ModelCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.OrginalCode))
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Update_OrginalCodeNotEmpty", "Mã nguồn gốc (OrginalCode) không được trống.", null);

        var vin = rq.VINCode.Trim().ToUpperInvariant();
        var entity = await db.MstVINModelOrginals.FirstOrDefaultAsync(x => x.VINCode == vin);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Mst_VINModelOrginal_Update_TableNotFound", $"Không tìm thấy đầu số VIN '{vin}'.", null);

        var model = rq.ModelCode.Trim();
        if (model.Length > 50)
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Import_InvalidModelCode", "Mã Model (ModelCode) không được vượt quá 50 ký tự.", null);

        // Partial PUT anti-wipe: giữ CreatedDate/CreatedBy và Remark/FlagActive cũ nếu không truyền
        entity.ModelCode = model;
        entity.OrginalCode = rq.OrginalCode.Trim();
        if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
        if (rq.Remark != null) entity.Remark = rq.Remark.Trim();
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(string? vinCode)
    {
        if (string.IsNullOrWhiteSpace(vinCode))
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Delete", "Đầu số VIN (VINCode) không được trống.", null);

        var vin = vinCode.Trim().ToUpperInvariant();
        var entity = await db.MstVINModelOrginals.FirstOrDefaultAsync(x => x.VINCode == vin);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Mst_VINModelOrginal_Delete_VINNotFound", $"Không tìm thấy đầu số VIN '{vin}'.", null);

        db.MstVINModelOrginals.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { deleted = vin });
    }

    public async Task<SerApiResult<object>> DeleteMultipleAsync(List<MstVINModelOrginalDto>? items)
    {
        if (items == null || items.Count == 0)
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Delete", "Danh sách VINCode cần xóa không được trống.", null);

        await using var tx = await db.Database.BeginTransactionAsync();
        var deleted = new List<string>();
        foreach (var it in items)
        {
            var vin = (it.VINCode ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(vin))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Delete", "Đầu số VIN trong danh sách xóa không được trống.", null);
            }
            var entity = await db.MstVINModelOrginals.FirstOrDefaultAsync(x => x.VINCode == vin);
            if (entity == null)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErrCarSv.Mst_VINModelOrginal_Delete_VINNotFound", $"Không tìm thấy đầu số VIN '{vin}'.", null);
            }
            db.MstVINModelOrginals.Remove(entity);
            deleted.Add(vin);
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, 200, "0", "OK", new { count = deleted.Count, deleted });
    }

    public async Task<SerApiResult<object>> ImportAsync(List<MstVINModelOrginalDto>? rows, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Import_InvalidExcelFileEmpty", "Danh sách import VIN-Model-Orginal không có dữ liệu.", null);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var now = DateTime.Now;
        var imported = new List<object>();

        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.VINCode))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Import_VinCodeNotEmpty", "Mã VIN (VINCode) không được trống.", null);
            }
            if (string.IsNullOrWhiteSpace(r.ModelCode))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Import_ModelCodeNotEmty", "Mã ModelCode không được trống.", null);
            }
            if (string.IsNullOrWhiteSpace(r.OrginalCode))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Import_OrginalNotEmty", "Mã OrginalCode không được trống.", null);
            }

            var vin = r.VINCode.Trim().ToUpperInvariant();
            if (!seen.Add(vin))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Import_VinCodeNotDuplicate", $"Mã VIN '{vin}' bị lặp trong danh sách import.", null);
            }
            if (vin.Length != 4 && vin.Length != 5)
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Import_InvalidVINCode_Length", $"Mã VIN '{vin}' phải có đúng 4 hoặc 5 ký tự.", null);
            }
            if (!AlphaNumRegex().IsMatch(vin))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Import_InvalidVINCode", $"Mã VIN '{vin}' chứa ký tự không hợp lệ.", null);
            }
            var model = r.ModelCode.Trim();
            if (model.Length > 50)
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Mst_VINModelOrginal_Import_InvalidModelCode", $"Mã Model '{model}' vượt quá 50 ký tự.", null);
            }

            var existing = await db.MstVINModelOrginals.FirstOrDefaultAsync(x => x.VINCode == vin);
            if (existing == null)
            {
                existing = new MstVINModelOrginal
                {
                    VINCode = vin,
                    ModelCode = model,
                    OrginalCode = r.OrginalCode.Trim(),
                    FlagActive = "1",
                    Remark = r.Remark?.Trim(),
                    CreatedDate = now,
                    CreatedBy = actor,
                    LogLUDateTime = now,
                    LogLUBy = actor
                };
                db.MstVINModelOrginals.Add(existing);
            }
            else
            {
                existing.ModelCode = model;
                existing.OrginalCode = r.OrginalCode.Trim();
                existing.FlagActive = "1";
                if (r.Remark != null) existing.Remark = r.Remark.Trim();
                existing.LogLUDateTime = now;
                existing.LogLUBy = actor;
            }
            imported.Add(Project(existing));
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, 200, "0", "OK", new { count = imported.Count, items = imported });
    }

    public string BuildTemplateCsv() => "VINCode,ModelCode,OrginalCode,Remark\r\n";
}
