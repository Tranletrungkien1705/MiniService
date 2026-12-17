using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstCarModelStdDto
{
    public string? ModelCode { get; set; }
    public string? ModelName { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
}

public interface IMstCarModelStdService
{
    Task<SerPagedData<object>> SearchAsync(string? modelCode, string? modelName, string? flagActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> GetAllActiveAsync();
    Task<SerApiResult<object>> GetByModelCodeAsync(string? modelCode);
    Task<SerApiResult<object>> CreateAsync(MstCarModelStdDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(MstCarModelStdDto? rq, string? colsUpd, string actor);
    Task<SerApiResult<object>> DeleteAsync(string? modelCode);
    Task<SerApiResult<object>> ImportExcelAsync(List<MstCarModelStdDto>? rows, string actor);
    Task<string> BuildExportCsvAsync(string? modelCode, string? modelName, string? flagActive);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 MstCarModelStdController.cs (9 actions) &amp; BizCarSv.Master.cs — Mst_CarModelStd.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstCarModelStdController.cs
/// </summary>
public class MstCarModelStdService(AppDbContext db) : IMstCarModelStdService
{
    private IQueryable<MstCarModelStd> BuildQuery(string? modelCode, string? modelName, string? flagActive)
    {
        var q = db.MstCarModelStds.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(modelCode))
        {
            var pat = $"%{modelCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ModelCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(modelName))
        {
            var pat = $"%{modelName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ModelName, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }
        return q;
    }

    private static object Project(MstCarModelStd m) => new
    {
        m.Id,
        m.ModelCode,
        m.ModelName,
        m.FlagActive,
        m.Remark,
        m.LogLUDateTime,
        m.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchAsync(string? modelCode, string? modelName, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(modelCode, modelName, flagActive);
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.ModelCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var items = rows.Select(Project).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerPagedData<object>> GetAllActiveAsync()
    {
        var rows = await db.MstCarModelStds.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.ModelCode)
            .ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerApiResult<object>> GetByModelCodeAsync(string? modelCode)
    {
        if (string.IsNullOrWhiteSpace(modelCode))
            return new(false, 400, "ErrCarSv.Mst_CarModelStd_CheckDB_ModelCodeNotFound", "Mã model không được trống.", null);

        var code = modelCode.Trim().ToUpperInvariant();
        var m = await db.MstCarModelStds.AsNoTracking().FirstOrDefaultAsync(x => x.ModelCode == code);
        if (m == null)
            return new(false, 404, "ErrCarSv.Mst_CarModelStd_CheckDB_ModelCodeNotFound", $"Không tìm thấy model '{code}'.", null);

        return new(true, 200, "0", "OK", Project(m));
    }

    public async Task<SerApiResult<object>> CreateAsync(MstCarModelStdDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Mst_CarModelStd_Create", "Dữ liệu tạo model tiêu chuẩn không hợp lệ.", null);

        if (string.IsNullOrWhiteSpace(rq.ModelCode))
            return new(false, 400, "ErrCarSv.Mst_CarModelStd_Create_InvalidModelCode", "Mã model (ModelCode) không được trống.", null);

        if (string.IsNullOrWhiteSpace(rq.ModelName))
            return new(false, 400, "ErrCarSv.Mst_CarModelStd_Create_InvalidModelName", "Tên model (ModelName) không được trống.", null);

        var code = rq.ModelCode.Trim().ToUpperInvariant();
        if (await db.MstCarModelStds.AnyAsync(x => x.ModelCode == code))
            return new(false, 400, "ErrCarSv.Mst_CarModelStd_CheckDB_ModelCodeExist", $"Mã model '{code}' đã tồn tại.", null);

        var entity = new MstCarModelStd
        {
            ModelCode = code,
            ModelName = rq.ModelName.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
            Remark = rq.Remark,
            LogLUDateTime = DateTime.Now,
            LogLUBy = actor
        };
        db.MstCarModelStds.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(MstCarModelStdDto? rq, string? colsUpd, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Mst_CarModelStd_Update", "Dữ liệu cập nhật model không hợp lệ.", null);

        if (string.IsNullOrWhiteSpace(rq.ModelCode))
            return new(false, 400, "ErrCarSv.Mst_CarModelStd_Update_InvalidModelCode", "Mã model (ModelCode) không được trống.", null);

        if (string.IsNullOrWhiteSpace(rq.ModelName))
            return new(false, 400, "ErrCarSv.Mst_CarModelStd_Update_InvalidModelName", "Tên model (ModelName) không được trống.", null);

        var code = rq.ModelCode.Trim().ToUpperInvariant();
        var entity = await db.MstCarModelStds.FirstOrDefaultAsync(x => x.ModelCode == code);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Mst_CarModelStd_CheckDB_ModelCodeNotFound", $"Không tìm thấy model '{code}'.", null);

        var hasCols = !string.IsNullOrWhiteSpace(colsUpd);
        var cols = (colsUpd ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant()).ToHashSet();

        // Partial PUT anti-wipe: tôn trọng ColsUpd nếu có truyền, và không xóa Remark/FlagActive khi null
        if (!hasCols || cols.Contains("MODELNAME"))
            entity.ModelName = rq.ModelName.Trim();
        if ((!hasCols || cols.Contains("FLAGACTIVE")) && !string.IsNullOrWhiteSpace(rq.FlagActive))
            entity.FlagActive = rq.FlagActive.Trim();
        if ((!hasCols || cols.Contains("REMARK")) && rq.Remark != null)
            entity.Remark = rq.Remark;

        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(string? modelCode)
    {
        if (string.IsNullOrWhiteSpace(modelCode))
            return new(false, 400, "ErrCarSv.Mst_CarModelStd_CheckDB_ModelCodeNotFound", "Mã model không được trống.", null);

        var code = modelCode.Trim().ToUpperInvariant();
        var entity = await db.MstCarModelStds.FirstOrDefaultAsync(x => x.ModelCode == code);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Mst_CarModelStd_CheckDB_ModelCodeNotFound", $"Không tìm thấy model '{code}'.", null);

        db.MstCarModelStds.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", $"Đã xóa model '{code}'.", new { modelCode = code });
    }

    public async Task<SerApiResult<object>> ImportExcelAsync(List<MstCarModelStdDto>? rows, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Mst_CarModelStd_Import_InvalidExcelFileEmpty", "File excel import không có dữ liệu.", null);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var toAdd = new List<MstCarModelStd>();
        var now = DateTime.Now;
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.ModelCode))
                return new(false, 400, "ErrCarSv.Mst_CarModelStd_Import_InvalidModelCode", "Mã model không được trống.", null);
            if (string.IsNullOrWhiteSpace(r.ModelName))
                return new(false, 400, "ErrCarSv.Mst_CarModelStd_Import_InvalidModelName", "Tên model không được trống.", null);

            var code = r.ModelCode.Trim().ToUpperInvariant();
            if (!seen.Add(code))
                return new(false, 400, "ErrCarSv.Mst_CarModelStd_Import_InvalidDuplicate", $"Mã model '{code}' bị lặp trong file excel.", null);

            if (await db.MstCarModelStds.AnyAsync(x => x.ModelCode == code))
                return new(false, 400, "ErrCarSv.Mst_CarModelStd_Import_ModelCodeExist", $"Mã model '{code}' đã tồn tại trong DB.", null);

            toAdd.Add(new MstCarModelStd
            {
                ModelCode = code,
                ModelName = r.ModelName.Trim(),
                FlagActive = string.IsNullOrWhiteSpace(r.FlagActive) ? "1" : r.FlagActive.Trim(),
                Remark = r.Remark,
                LogLUDateTime = now,
                LogLUBy = actor
            });
        }

        db.MstCarModelStds.AddRange(toAdd);
        await db.SaveChangesAsync();
        return new(true, 200, "0", $"Đã import {toAdd.Count} model.", new { count = toAdd.Count, items = toAdd.Select(Project).ToList() });
    }

    public async Task<string> BuildExportCsvAsync(string? modelCode, string? modelName, string? flagActive)
    {
        var rows = await BuildQuery(modelCode, modelName, flagActive)
            .OrderBy(x => x.ModelCode)
            .AsNoTracking().ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("ModelCode,ModelName,FlagActive,Remark");
        foreach (var m in rows)
            sb.AppendLine($"{CsvEsc(m.ModelCode)},{CsvEsc(m.ModelName)},{CsvEsc(m.FlagActive)},{CsvEsc(m.Remark)}");
        return sb.ToString();
    }

    public string BuildTemplateCsv() => "ModelCode,ModelName\nSANTA_FE,Hyundai Santa Fe\n";

    private static string CsvEsc(string? s)
    {
        var v = s ?? "";
        return v.Contains(',') || v.Contains('"') || v.Contains('\n') ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
    }
}
