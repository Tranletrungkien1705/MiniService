using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstBomHeaderDto
{
    public string? BOMCode { get; set; }
    public string? BOMDesc { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
}

public class MstBomDtlDto
{
    public string? PartCode { get; set; }
    public string? PartName { get; set; }
    public string? Unit { get; set; }
    public decimal? QtyMin { get; set; }
}

public class MstBomRqDto
{
    public MstBomHeaderDto? Mst_BOM { get; set; }
    public List<MstBomDtlDto>? Lst_Mst_BOMDtl { get; set; }
}

public interface IMstBOMService
{
    Task<SerPagedData<object>> SearchAsync(string? bomCode, string? bomDesc, string? flagActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> GetAllActiveAsync();
    Task<SerApiResult<object>> GetByBOMCodeAsync(string? bomCode);
    Task<SerApiResult<object>> CreateAsync(MstBomRqDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(MstBomRqDto? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(string? bomCode);
    SerApiResult<object> ValidateImport(List<MstBomDtlDto>? rows);
    Task<string> BuildExportCsvAsync(string? bomCode, string? bomDesc, string? flagActive);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 MstBOMController.cs (9 actions) &amp; BizCarSv.Master.cs — Mst_BOM + Mst_BOMDtl.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstBOMController.cs
/// </summary>
public class MstBOMService(AppDbContext db) : IMstBOMService
{
    private IQueryable<MstBOM> BuildQuery(string? bomCode, string? bomDesc, string? flagActive)
    {
        var q = db.MstBOMs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(bomCode))
        {
            var bc = bomCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.BOMCode == bc);
        }
        if (!string.IsNullOrWhiteSpace(bomDesc))
        {
            var pat = $"%{bomDesc.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.BOMDesc, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? bomCode, string? bomDesc, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(bomCode, bomDesc, flagActive);
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.BOMCode)
            .Include(x => x.Details)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var items = rows.Select(b => (object)new
        {
            b.Id,
            b.BOMCode,
            b.BOMDesc,
            b.Remark,
            b.FlagActive,
            b.LogLUDateTime,
            b.LogLUBy,
            detailCount = b.Details.Count
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerPagedData<object>> GetAllActiveAsync()
    {
        var rows = await db.MstBOMs.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.BOMCode)
            .ToListAsync();

        var items = rows.Select(b => (object)new
        {
            b.Id,
            b.BOMCode,
            b.BOMDesc,
            b.Remark,
            b.FlagActive,
            b.LogLUDateTime,
            b.LogLUBy
        }).ToList();

        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerApiResult<object>> GetByBOMCodeAsync(string? bomCode)
    {
        if (string.IsNullOrWhiteSpace(bomCode))
            return new(false, 400, "ErrCarSv.Mst_BOM_Create_BOMCodeNotEmpty", "Mã BOM không được trống.", null);

        var code = bomCode.Trim().ToUpperInvariant();
        var b = await db.MstBOMs.AsNoTracking().Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.BOMCode == code);
        if (b == null)
            return new(false, 404, "ErrCarSv.Mst_BOM_CheckDB_BOMCodeNotFound", $"Không tìm thấy định mức BOM '{code}'.", null);

        return new(true, 200, "0", "OK", new
        {
            Mst_BOM = new { b.Id, b.BOMCode, b.BOMDesc, b.Remark, b.FlagActive, b.LogLUDateTime, b.LogLUBy },
            Lst_Mst_BOMDtl = b.Details.OrderBy(d => d.Id).Select(d => new
            {
                d.Id, d.BOMCode, d.PartCode, d.PartName, d.Unit, d.QtyMin, d.LogLUDateTime, d.LogLUBy
            }).ToList()
        });
    }

    public async Task<SerApiResult<object>> CreateAsync(MstBomRqDto? rq, string actor)
    {
        if (rq == null || rq.Mst_BOM == null)
            return new(false, 400, "ErrCarSv.Mst_BOM_Create_InvalidInput", "Dữ liệu tạo BOM không hợp lệ.", null);

        if (rq.Lst_Mst_BOMDtl == null || rq.Lst_Mst_BOMDtl.Count == 0)
            return new(false, 400, "ErrCarSv.Mst_BOM_Create_BOMDtlTblInvalid", "Danh sách phụ tùng chi tiết BOM không được trống.", null);

        if (string.IsNullOrWhiteSpace(rq.Mst_BOM.BOMCode))
            return new(false, 400, "ErrCarSv.Mst_BOM_Create_BOMCodeNotEmpty", "Mã BOM không được trống.", null);

        if (string.IsNullOrWhiteSpace(rq.Mst_BOM.BOMDesc))
            return new(false, 400, "ErrCarSv.Mst_BOM_Create_BOMDescNotEmpty", "Tên/mô tả BOM không được trống.", null);

        var code = rq.Mst_BOM.BOMCode.Trim().ToUpperInvariant();
        if (await db.MstBOMs.AnyAsync(x => x.BOMCode == code))
            return new(false, 400, "ErrCarSv.Mst_BOM_Create_BOMCodeExist", $"Mã BOM '{code}' đã tồn tại.", null);

        var impErr = ValidateImport(rq.Lst_Mst_BOMDtl);
        if (!impErr.Ok) return impErr;

        var now = DateTime.Now;
        var entity = new MstBOM
        {
            BOMCode = code,
            BOMDesc = rq.Mst_BOM.BOMDesc.Trim(),
            Remark = rq.Mst_BOM.Remark,
            FlagActive = string.IsNullOrWhiteSpace(rq.Mst_BOM.FlagActive) ? "1" : rq.Mst_BOM.FlagActive.Trim(),
            LogLUDateTime = now,
            LogLUBy = actor,
            Details = rq.Lst_Mst_BOMDtl.Select(d => new MstBOMDtl
            {
                BOMCode = code,
                PartCode = d.PartCode!.Trim().ToUpperInvariant(),
                PartName = d.PartName?.Trim(),
                Unit = d.Unit?.Trim(),
                QtyMin = d.QtyMin ?? 0,
                LogLUDateTime = now,
                LogLUBy = actor
            }).ToList()
        };

        db.MstBOMs.Add(entity);
        await db.SaveChangesAsync();
        return await GetByBOMCodeAsync(code);
    }

    public async Task<SerApiResult<object>> UpdateAsync(MstBomRqDto? rq, string actor)
    {
        if (rq == null || rq.Mst_BOM == null)
            return new(false, 400, "ErrCarSv.Mst_BOM_Update_InvalidInput", "Dữ liệu cập nhật BOM không hợp lệ.", null);

        if (string.IsNullOrWhiteSpace(rq.Mst_BOM.BOMCode))
            return new(false, 400, "ErrCarSv.Mst_BOM_Update_BOMCodeNotEmpty", "Mã BOM không được trống.", null);

        if (string.IsNullOrWhiteSpace(rq.Mst_BOM.BOMDesc))
            return new(false, 400, "ErrCarSv.Mst_BOM_Update_BOMDescNotEmpty", "Mô tả BOM không được trống.", null);

        var code = rq.Mst_BOM.BOMCode.Trim().ToUpperInvariant();
        var entity = await db.MstBOMs.Include(x => x.Details).FirstOrDefaultAsync(x => x.BOMCode == code);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Mst_BOM_CheckDB_BOMCodeNotFound", $"Không tìm thấy định mức BOM '{code}'.", null);

        // Partial PUT anti-wipe: nếu Lst_Mst_BOMDtl == null thì giữ nguyên chi tiết hiện có
        if (rq.Lst_Mst_BOMDtl != null)
        {
            if (rq.Lst_Mst_BOMDtl.Count == 0)
                return new(false, 400, "ErrCarSv.Mst_BOM_Update_BOMDtlTblInvalid", "Danh sách phụ tùng chi tiết BOM không được trống.", null);

            var impErr = ValidateImport(rq.Lst_Mst_BOMDtl);
            if (!impErr.Ok) return impErr;
        }

        var now = DateTime.Now;
        entity.BOMDesc = rq.Mst_BOM.BOMDesc.Trim();
        if (rq.Mst_BOM.Remark != null) entity.Remark = rq.Mst_BOM.Remark;
        if (!string.IsNullOrWhiteSpace(rq.Mst_BOM.FlagActive)) entity.FlagActive = rq.Mst_BOM.FlagActive.Trim();
        entity.LogLUDateTime = now;
        entity.LogLUBy = actor;

        if (rq.Lst_Mst_BOMDtl != null)
        {
            db.MstBOMDtls.RemoveRange(entity.Details);
            entity.Details = rq.Lst_Mst_BOMDtl.Select(d => new MstBOMDtl
            {
                BOMId = entity.Id,
                BOMCode = code,
                PartCode = d.PartCode!.Trim().ToUpperInvariant(),
                PartName = d.PartName?.Trim(),
                Unit = d.Unit?.Trim(),
                QtyMin = d.QtyMin ?? 0,
                LogLUDateTime = now,
                LogLUBy = actor
            }).ToList();
        }

        await db.SaveChangesAsync();
        return await GetByBOMCodeAsync(code);
    }

    public async Task<SerApiResult<object>> DeleteAsync(string? bomCode)
    {
        if (string.IsNullOrWhiteSpace(bomCode))
            return new(false, 400, "ErrCarSv.Mst_BOM_CheckDB_BOMCodeNotFound", "Mã BOM không được trống.", null);

        var code = bomCode.Trim().ToUpperInvariant();
        var entity = await db.MstBOMs.Include(x => x.Details).FirstOrDefaultAsync(x => x.BOMCode == code);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Mst_BOM_CheckDB_BOMCodeNotFound", $"Không tìm thấy định mức BOM '{code}'.", null);

        db.MstBOMs.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", $"Đã xóa định mức BOM '{code}'.", new { bomCode = code });
    }

    public SerApiResult<object> ValidateImport(List<MstBomDtlDto>? rows)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Mst_BOM_Import_InvalidExcelFileEmpty", "File/danh sách import BOM rỗng.", null);

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var normalized = new List<object>();
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.PartCode))
                return new(false, 400, "ErrCarSv.Mst_BOM_Import_PartCodeNotEmpty", "Mã phụ tùng (PartCode) không được trống.", null);
            if (string.IsNullOrWhiteSpace(r.PartName))
                return new(false, 400, "ErrCarSv.Mst_BOM_Import_PartNameNotEmpty", "Tên phụ tùng (PartName) không được trống.", null);
            if (string.IsNullOrWhiteSpace(r.Unit))
                return new(false, 400, "ErrCarSv.Mst_BOM_Import_UnitNotEmpty", "Đơn vị tính (Unit) không được trống.", null);
            if (!r.QtyMin.HasValue)
                return new(false, 400, "ErrCarSv.Mst_BOM_Import_QtyMinNotEmpty", "Số lượng tối thiểu (QtyMin) không được trống.", null);
            if (r.QtyMin.Value <= 0)
                return new(false, 400, "ErrCarSv.Mst_BOM_Import_InvalidQtyMin", $"Số lượng tối thiểu ({r.QtyMin.Value}) phải > 0.", null);

            var pc = r.PartCode.Trim().ToUpperInvariant();
            if (!seen.Add(pc))
                return new(false, 400, "ErrCarSv.Mst_BOM_Import_InvalidDuplicate", $"Trùng mã phụ tùng '{pc}' trong danh sách BOM.", null);

            normalized.Add(new
            {
                partCode = pc,
                partName = r.PartName.Trim(),
                unit = r.Unit.Trim(),
                qtyMin = r.QtyMin.Value
            });
        }

        return new(true, 200, "0", "OK", new { items = normalized, count = normalized.Count });
    }

    public async Task<string> BuildExportCsvAsync(string? bomCode, string? bomDesc, string? flagActive)
    {
        var rows = await BuildQuery(bomCode, bomDesc, flagActive)
            .Include(x => x.Details)
            .OrderBy(x => x.BOMCode)
            .AsNoTracking().ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("BOMCode,BOMDesc,FlagActive,Remark,PartCode,PartName,Unit,QtyMin");
        foreach (var b in rows)
        {
            if (b.Details.Count == 0)
            {
                sb.AppendLine($"{Csv(b.BOMCode)},{Csv(b.BOMDesc)},{Csv(b.FlagActive)},{Csv(b.Remark)},,,,");
            }
            else
            {
                foreach (var d in b.Details)
                    sb.AppendLine($"{Csv(b.BOMCode)},{Csv(b.BOMDesc)},{Csv(b.FlagActive)},{Csv(b.Remark)},{Csv(d.PartCode)},{Csv(d.PartName)},{Csv(d.Unit)},{d.QtyMin}");
            }
        }
        return sb.ToString();
    }

    public string BuildTemplateCsv()
        => "PartCode,PartName,Unit,QtyMin\r\nPT001,Dau dong co 5W-30,binh,1\r\n";

    private static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
}
