using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstModelDto
{
    public int? ModelID { get; set; }
    public string? DealerCode { get; set; }
    public string? TradeMarkCode { get; set; }
    public string? ProductionCode { get; set; }
    public string? ModelName { get; set; }
    public string? ModelCode { get; set; }
    public string? IsActive { get; set; }
}

public interface ISerMstModelService
{
    Task<SerPagedData<object>> SearchHQAsync(string? tradeMarkCode, string? modelName, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(string? tradeMarkCode, string? modelName, string? dealerCode, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByModelIDAsync(int? modelId, string? dealerCode);
    Task<SerApiResult<object>> GetByTradeMarkCodeAsync(string? tradeMarkCode, string? dealerCode);
    Task<SerApiResult<object>> CreateDLAsync(SerMstModelDto? rq, string actor);
    Task<SerApiResult<object>> UpdateDLAsync(SerMstModelDto? rq, string actor);
    Task<SerApiResult<object>> DeleteDLAsync(int? modelId, string? dealerCode, string actor);
    Task<SerApiResult<object>> ImportDLAsync(List<SerMstModelDto>? rows, string? dealerCode, string actor);
    byte[] ExportTemplateCsv();
    Task<byte[]> ExportCsvDLAsync(string? tradeMarkCode, string? modelName, string? dealerCode);
}

/// <summary>
/// Port 1:1 SerMstModelController.cs (10 actions) &amp; BizCarSv.Master.cs — Ser_Mst_Model (11 cột vật lý + 2 cột join Mst_CarModelStd).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMstModelController.cs
/// </summary>
public class SerMstModelService(AppDbContext db) : ISerMstModelService
{
    private async Task<object> ProjectWithStdAsync(SerMstModel x)
    {
        var std = await db.MstCarModelStds.AsNoTracking().FirstOrDefaultAsync(s => s.ModelCode == x.ModelCode);
        return Project(x, std);
    }

    private static object Project(SerMstModel x, MstCarModelStd? std) => new
    {
        ModelID = x.Id,
        x.Id,
        x.DealerCode,
        x.TradeMarkCode,
        x.ProductionCode,
        x.ModelName,
        x.ModelCode,
        x.IsActive,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy,
        mcmstd_ModelCode = std?.ModelCode,
        mcmstd_ModelName = std?.ModelName
    };

    private async Task<SerPagedData<object>> ExecutePagedAsync(IQueryable<SerMstModel> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var stdMap = await db.MstCarModelStds.AsNoTracking()
            .ToDictionaryAsync(s => s.ModelCode, StringComparer.OrdinalIgnoreCase);
        var items = rows.Select(x => Project(x, stdMap.GetValueOrDefault(x.ModelCode))).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public Task<SerPagedData<object>> SearchHQAsync(string? tradeMarkCode, string? modelName, int pageIndex, int pageSize)
    {
        var q = db.SerMstModels.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(tradeMarkCode))
        {
            var tm = tradeMarkCode.Trim();
            q = q.Where(x => x.TradeMarkCode == tm);
        }
        if (!string.IsNullOrWhiteSpace(modelName))
        {
            var mn = modelName.Trim();
            q = q.Where(x => x.ModelName == mn);
        }
        return ExecutePagedAsync(q, pageIndex, pageSize);
    }

    public Task<SerPagedData<object>> SearchDLAsync(string? tradeMarkCode, string? modelName, string? dealerCode, int pageIndex, int pageSize)
    {
        var q = db.SerMstModels.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(tradeMarkCode))
        {
            var pat = $"%{tradeMarkCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.TradeMarkCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(modelName))
        {
            var pat = $"%{modelName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ModelName, pat));
        }
        return ExecutePagedAsync(q, pageIndex, pageSize);
    }

    public async Task<SerApiResult<object>> GetByModelIDAsync(int? modelId, string? dealerCode)
    {
        if (modelId == null || modelId <= 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_Model_GetByModelID_ModelIDEmty", "ModelID không được trống.", null);
        var q = db.SerMstModels.AsNoTracking().Where(x => x.Id == modelId.Value);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var item = await q.FirstOrDefaultAsync();
        if (item == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_ModelID_NotFound", $"Không tìm thấy ModelID={modelId}.", null);
        return new(true, 200, "0", "OK", await ProjectWithStdAsync(item));
    }

    public async Task<SerApiResult<object>> GetByTradeMarkCodeAsync(string? tradeMarkCode, string? dealerCode)
    {
        var q = db.SerMstModels.AsNoTracking().Where(x => x.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(tradeMarkCode))
        {
            var tm = tradeMarkCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.TradeMarkCode == tm);
        }
        var rows = await q.OrderBy(x => x.ModelName).AsNoTracking().ToListAsync();
        var stdMap = await db.MstCarModelStds.AsNoTracking()
            .ToDictionaryAsync(s => s.ModelCode, StringComparer.OrdinalIgnoreCase);
        return new(true, 200, "0", "OK", new { Lst_Ser_Mst_Model = rows.Select(x => Project(x, stdMap.GetValueOrDefault(x.ModelCode))).ToList() });
    }

    public async Task<SerApiResult<object>> CreateDLAsync(SerMstModelDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.ModelCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_Model_CreateDL_ModelCodeNotEmty", "Mã model tiêu chuẩn (ModelCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.TradeMarkCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_Model_CreateDL_TradeMarkCodeNotEmty", "Mã hiệu xe (TradeMarkCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.ModelName))
            return new(false, 400, "ErrCarSv.Ser_Mst_Model_CreateDL_ModelNameNotEmty", "Tên model (ModelName) không được trống.", null);

        var dc = string.IsNullOrWhiteSpace(rq.DealerCode) ? "VNN054" : rq.DealerCode.Trim();
        var tm = rq.TradeMarkCode.Trim().ToUpperInvariant();
        var tmExists = await db.SerMstTradeMarks.AnyAsync(t => t.DealerCode == dc && t.TradeMarkCode == tm);
        if (!tmExists)
            return new(false, 400, "ErrCarSv.Ser_Mst_Model_CreateDL_TradeMarkCodeNotExist", $"Hiệu xe {tm} không tồn tại ở đại lý {dc}.", null);

        var modelCode = rq.ModelCode.Trim().ToUpperInvariant();
        if (string.Equals(tm, "HYUNDAI", StringComparison.OrdinalIgnoreCase))
        {
            var std = await db.MstCarModelStds.AsNoTracking().FirstOrDefaultAsync(s => s.ModelCode == modelCode && s.FlagActive == "1");
            if (std == null)
                return new(false, 400, "ErrCarSv.Ser_Mst_Model_CreateDL_ModelCodeNotStd", $"Mã model '{modelCode}' không thuộc danh mục Mst_CarModelStd.", null);
            modelCode = std.ModelCode;
        }
        else
        {
            modelCode = "OTHER";
        }

        var modelName = rq.ModelName.Trim();
        var prodCode = rq.ProductionCode?.Trim() ?? "";
        var dup = await db.SerMstModels.AnyAsync(m =>
            m.DealerCode == dc && m.TradeMarkCode == tm && m.ModelName == modelName && m.ModelCode == modelCode);
        if (dup)
            return new(false, 409, "ErrCarSv.Ser_Mst_Model_CreateDL_ModelCodeExists", $"Model '{modelName}' ({modelCode}) đã tồn tại.", null);

        var now = DateTime.Now;
        var entity = new SerMstModel
        {
            DealerCode = dc,
            TradeMarkCode = tm,
            ProductionCode = string.IsNullOrWhiteSpace(prodCode) ? null : prodCode,
            ModelName = modelName,
            ModelCode = modelCode,
            IsActive = string.IsNullOrWhiteSpace(rq.IsActive) ? "1" : rq.IsActive.Trim(),
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor
        };
        db.SerMstModels.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", await ProjectWithStdAsync(entity));
    }

    public async Task<SerApiResult<object>> UpdateDLAsync(SerMstModelDto? rq, string actor)
    {
        if (rq == null || rq.ModelID == null || rq.ModelID <= 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_Model_UpdateDL_ModelIDEmpty", "ModelID không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.ModelCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_Model_UpdateDL_ModelCodeNotEmty", "ModelCode không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.TradeMarkCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_Model_UpdateDL_TradeMarkCodeNotEmty", "TradeMarkCode không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.ModelName))
            return new(false, 400, "ErrCarSv.Ser_Mst_Model_UpdateDL_ModelNameNotEmty", "ModelName không được trống.", null);

        var dc = string.IsNullOrWhiteSpace(rq.DealerCode) ? "VNN054" : rq.DealerCode.Trim();
        var entity = await db.SerMstModels.FirstOrDefaultAsync(x => x.Id == rq.ModelID.Value && x.DealerCode == dc);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_Model_NotFound", $"Không tìm thấy ModelID={rq.ModelID} ở đại lý {dc}.", null);

        var tm = rq.TradeMarkCode.Trim().ToUpperInvariant();
        if (!await db.SerMstTradeMarks.AnyAsync(t => t.DealerCode == dc && t.TradeMarkCode == tm))
            return new(false, 400, "ErrCarSv.Ser_Mst_Model_UpdateDL_TradeMarkCodeNotExist", $"Hiệu xe {tm} không tồn tại ở đại lý {dc}.", null);

        var modelCode = rq.ModelCode.Trim().ToUpperInvariant();
        if (string.Equals(tm, "HYUNDAI", StringComparison.OrdinalIgnoreCase))
        {
            var std = await db.MstCarModelStds.AsNoTracking().FirstOrDefaultAsync(s => s.ModelCode == modelCode && s.FlagActive == "1");
            if (std == null)
                return new(false, 400, "ErrCarSv.Ser_Mst_Model_UpdateDL_ModelCodeNotStd", $"Mã model '{modelCode}' không thuộc Mst_CarModelStd.", null);
            modelCode = std.ModelCode;
        }
        else
        {
            modelCode = "OTHER";
        }

        // Partial PUT anti-wipe
        entity.ModelName = rq.ModelName.Trim();
        if (rq.ProductionCode != null) entity.ProductionCode = string.IsNullOrWhiteSpace(rq.ProductionCode) ? null : rq.ProductionCode.Trim();
        if (!string.IsNullOrWhiteSpace(rq.IsActive)) entity.IsActive = rq.IsActive.Trim();
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", await ProjectWithStdAsync(entity));
    }

    public async Task<SerApiResult<object>> DeleteDLAsync(int? modelId, string? dealerCode, string actor)
    {
        if (modelId == null || modelId <= 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_Model_Delete_ModelID_NotFound", "ModelID không được trống.", null);

        var q = db.SerMstModels.Where(x => x.Id == modelId.Value);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_Model_Delete_ModelID_NotExists", $"Không tìm thấy ModelID={modelId}.", null);

        var idStr = entity.Id.ToString();
        var inUse = await db.Cars.AnyAsync(c => c.DealerCode == entity.DealerCode && c.ModelID == idStr);
        if (inUse)
            return new(false, 400, "ErrCarSv.Ser_Mst_Model_Delete_UserAnother", $"ModelID={modelId} đang được sử dụng bởi xe trong hệ thống.", null);

        db.SerMstModels.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { ModelID = entity.Id, entity.ModelName });
    }

    public async Task<SerApiResult<object>> ImportDLAsync(List<SerMstModelDto>? rows, string? dealerCode, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_Model_ImportDL_InvalidExcelFileEmpty", "Danh sách import model trống.", null);

        var dc = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim();
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var imported = new List<object>();
            var now = DateTime.Now;
            foreach (var r in rows)
            {
                if (string.IsNullOrWhiteSpace(r.TradeMarkCode))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_Mst_Model_ImportDL_TradeMarkCodeNotEmty", "Hiệu xe không được trống.", null);
                }
                if (string.IsNullOrWhiteSpace(r.ModelName))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_Mst_Model_ImportDL_ModelNameNotEmty", "Tên model không được trống.", null);
                }
                if (string.IsNullOrWhiteSpace(r.ModelCode))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_Mst_Model_ImportDL_ModelCodeNotEmty", "Mã model chuẩn không được trống.", null);
                }
                var tm = r.TradeMarkCode.Trim().ToUpperInvariant();
                var mn = r.ModelName.Trim();
                if (!seenNames.Add(mn))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_Mst_Model_ImportDL_DuplicateModelName", $"Trùng tên model '{mn}' trong file import.", null);
                }
                if (!await db.SerMstTradeMarks.AnyAsync(t => t.DealerCode == dc && t.TradeMarkCode == tm))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_Mst_Model_ImportDL_TradeMarkCodeNotExist", $"Hiệu xe '{tm}' không tồn tại.", null);
                }
                var mc = r.ModelCode.Trim().ToUpperInvariant();
                if (string.Equals(tm, "HYUNDAI", StringComparison.OrdinalIgnoreCase))
                {
                    var std = await db.MstCarModelStds.AsNoTracking().FirstOrDefaultAsync(s => s.ModelCode == mc && s.FlagActive == "1");
                    if (std == null)
                    {
                        await tx.RollbackAsync();
                        return new(false, 400, "ErrCarSv.Ser_Mst_Model_CreateDL_ModelCodeNotStd", $"Mã model '{mc}' không thuộc Mst_CarModelStd.", null);
                    }
                    mc = std.ModelCode;
                }
                else mc = "OTHER";

                var existing = await db.SerMstModels.FirstOrDefaultAsync(m => m.DealerCode == dc && m.ModelName == mn);
                if (existing != null)
                {
                    existing.TradeMarkCode = tm;
                    existing.ModelCode = mc;
                    if (r.ProductionCode != null) existing.ProductionCode = r.ProductionCode.Trim();
                    existing.LogLUDateTime = now;
                    existing.LogLUBy = actor;
                    imported.Add(Project(existing, null));
                }
                else
                {
                    var entity = new SerMstModel
                    {
                        DealerCode = dc,
                        TradeMarkCode = tm,
                        ModelName = mn,
                        ModelCode = mc,
                        ProductionCode = r.ProductionCode?.Trim(),
                        IsActive = "1",
                        CreatedDate = now,
                        CreatedBy = actor,
                        LogLUDateTime = now,
                        LogLUBy = actor
                    };
                    db.SerMstModels.Add(entity);
                    imported.Add(Project(entity, null));
                }
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { Count = imported.Count, Items = imported });
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public byte[] ExportTemplateCsv()
        => Encoding.UTF8.GetBytes("\uFEFFTradeMarkCode,ModelName,ModelCode,ProductionCode\r\nHYUNDAI,Elantra 2.0 AT,ELANTRA,CN7-EL20\r\n");

    public async Task<byte[]> ExportCsvDLAsync(string? tradeMarkCode, string? modelName, string? dealerCode)
    {
        var q = db.SerMstModels.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(tradeMarkCode))
        {
            var pat = $"%{tradeMarkCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.TradeMarkCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(modelName))
        {
            var pat = $"%{modelName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ModelName, pat));
        }
        var rows = await q.OrderBy(x => x.Id).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("ModelID,DealerCode,TradeMarkCode,ModelName,ModelCode,ProductionCode,IsActive");
        foreach (var x in rows)
            sb.AppendLine($"{x.Id},{CsvEsc(x.DealerCode)},{CsvEsc(x.TradeMarkCode)},{CsvEsc(x.ModelName)},{CsvEsc(x.ModelCode)},{CsvEsc(x.ProductionCode)},{CsvEsc(x.IsActive)}");
        return Encoding.UTF8.GetBytes("\uFEFF" + sb);
    }

    private static string CsvEsc(string? s)
        => string.IsNullOrEmpty(s) ? "" : (s.Contains(',') || s.Contains('"') || s.Contains('\n')) ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
}
