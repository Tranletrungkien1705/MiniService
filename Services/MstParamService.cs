using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstParamDto
{
    public string? ParamCode { get; set; }
    public string? DealerCode { get; set; }
    public string? ParamValue { get; set; }
    public string? ParamType { get; set; }
}

public class MstParamSaveRqDto
{
    public List<MstParamDto>? Lst_Mst_Param { get; set; }
}

public interface IMstParamService
{
    Task<SerPagedData<object>> SearchHQAsync(string? paramCode, string? paramType, string? dealerCode, string? paramValue, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(string? paramCode, string? paramType, string? dealerCode, string? paramValue, int pageIndex, int pageSize);
    Task<SerApiResult<object>> SaveAsync(MstParamSaveRqDto? rq, string actor);
    Task<SerApiResult<object>> ImportAsync(List<MstParamDto>? rows, string actor);
    Task<string> BuildExportCsvAsync(string? paramCode, string? paramType, string? dealerCode, string? paramValue);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 MstParamController.cs (7 actions) &amp; BizCarSv.Master.cs — Mst_Param (6 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstParamController.cs
/// </summary>
public class MstParamService(AppDbContext db) : IMstParamService
{
    private static object Project(MstParam p) => new
    {
        p.Id,
        p.ParamCode,
        p.DealerCode,
        p.ParamValue,
        p.ParamType,
        p.LogLUDateTime,
        p.LogLUBy
    };

    private async Task<SerPagedData<object>> SearchCoreAsync(string? paramCode, string? paramType, string? dealerCode, string? paramValue, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        // MstParamController.cs L149-152 & L374-377: GenEqualCondition2 cho cả 4 trường
        var q = db.MstParams.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(paramCode))
        {
            var pc = paramCode.Trim();
            q = q.Where(x => x.ParamCode == pc);
        }
        if (!string.IsNullOrWhiteSpace(paramType))
        {
            var pt = paramType.Trim();
            q = q.Where(x => x.ParamType == pt);
        }
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(paramValue))
        {
            var pv = paramValue.Trim();
            q = q.Where(x => x.ParamValue == pv);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.DealerCode).ThenBy(x => x.ParamType).ThenBy(x => x.ParamCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public Task<SerPagedData<object>> SearchHQAsync(string? paramCode, string? paramType, string? dealerCode, string? paramValue, int pageIndex, int pageSize)
        => SearchCoreAsync(paramCode, paramType, dealerCode, paramValue, pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(string? paramCode, string? paramType, string? dealerCode, string? paramValue, int pageIndex, int pageSize)
        => SearchCoreAsync(paramCode, paramType, dealerCode, paramValue, pageIndex, pageSize);

    public async Task<SerApiResult<object>> SaveAsync(MstParamSaveRqDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Mst_Param_InvalidInput", "Dữ liệu tham số (RQ_Mst_Param) không hợp lệ.", null);

        if (rq.Lst_Mst_Param == null || rq.Lst_Mst_Param.Count == 0)
            return new(false, 400, "ErrCarSv.Mst_Param_InvalidListInput", "Danh sách tham số (Lst_Mst_Param) không được trống.", null);

        var now = DateTime.Now;
        var saved = new List<object>();

        foreach (var row in rq.Lst_Mst_Param)
        {
            if (string.IsNullOrWhiteSpace(row.ParamCode) || string.IsNullOrWhiteSpace(row.ParamType))
                return new(false, 400, "ErrCarSv.Mst_Param_InvalidInput", "ParamCode và ParamType không được trống.", null);

            var dc = string.IsNullOrWhiteSpace(row.DealerCode) ? "HTC" : row.DealerCode.Trim().ToUpperInvariant();
            var pt = row.ParamType.Trim().ToUpperInvariant();
            var pc = row.ParamCode.Trim().ToUpperInvariant();

            var entity = await db.MstParams.FirstOrDefaultAsync(x => x.DealerCode == dc && x.ParamType == pt && x.ParamCode == pc);
            if (entity == null)
            {
                entity = new MstParam
                {
                    DealerCode = dc,
                    ParamType = pt,
                    ParamCode = pc,
                    ParamValue = row.ParamValue?.Trim() ?? "",
                    LogLUDateTime = now,
                    LogLUBy = actor
                };
                db.MstParams.Add(entity);
            }
            else
            {
                // Partial PUT anti-wipe: giữ nguyên ParamValue cũ nếu không truyền
                if (row.ParamValue != null) entity.ParamValue = row.ParamValue.Trim();
                entity.LogLUDateTime = now;
                entity.LogLUBy = actor;
            }
            saved.Add(Project(entity));
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { count = saved.Count, items = saved });
    }

    public async Task<SerApiResult<object>> ImportAsync(List<MstParamDto>? rows, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Mst_Param_Import_InvalidExcelFileEmpty", "File import tham số không có dữ liệu.", null);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.ParamCode))
                return new(false, 400, "ErrCarSv.Mst_Param_Import_InvalidParamCode", "Mã tham số (ParamCode) không được trống.", null);
            if (string.IsNullOrWhiteSpace(r.ParamValue))
                return new(false, 400, "ErrCarSv.Mst_Param_Import_InvalidParamValue", "Giá trị tham số (ParamValue) không được trống.", null);

            var pc = r.ParamCode.Trim();
            if (!seen.Add(pc))
                return new(false, 400, "ErrCarSv.Mst_Param_Import_InvalidDuplicateParamCode", $"Mã tham số '{pc}' bị lặp trong danh sách import.", null);
        }

        return await SaveAsync(new MstParamSaveRqDto { Lst_Mst_Param = rows }, actor);
    }

    public async Task<string> BuildExportCsvAsync(string? paramCode, string? paramType, string? dealerCode, string? paramValue)
    {
        var paged = await SearchHQAsync(paramCode, paramType, dealerCode, paramValue, 0, 5000);
        var sb = new StringBuilder();
        sb.AppendLine("ParamCode,DealerCode,ParamValue,ParamType,LogLUDateTime,LogLUBy");
        foreach (dynamic item in paged.Items)
            sb.AppendLine($"{Csv(item.ParamCode)},{Csv(item.DealerCode)},{Csv(item.ParamValue)},{Csv(item.ParamType)},{Csv(item.LogLUDateTime)},{Csv(item.LogLUBy)}");
        return sb.ToString();
    }

    public string BuildTemplateCsv() => "ParamCode,DealerCode,ParamValue,LogLUDateTime,ParamType,LogLUBy\r\n";

    private static string Csv(object? v)
    {
        var s = v?.ToString() ?? "";
        return s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
    }
}
