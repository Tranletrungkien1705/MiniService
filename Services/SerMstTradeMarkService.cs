using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstTradeMarkDto
{
    public string? TradeMarkCode { get; set; }
    public string? DealerCode { get; set; }
    public string? TradeMarkName { get; set; }
    public string? IsActive { get; set; }
    public string? Logo { get; set; }
}

public interface ISerMstTradeMarkService
{
    Task<SerPagedData<object>> SearchHQAsync(string? keyWork, string? dealerCode, string? isActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(string? keyWork, string? dealerCode, string? isActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByTradeMarkCodeDLAsync(string? tradeMarkCode, string? dealerCode);
    Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode);
    Task<SerApiResult<object>> CreateAsync(SerMstTradeMarkDto? rq, string actor, bool isHq = false);
    Task<SerApiResult<object>> UpdateAsync(SerMstTradeMarkDto? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(string? tradeMarkCode, string? dealerCode, string actor);
    Task<SerApiResult<object>> ImportAsync(List<SerMstTradeMarkDto>? rows, string? dealerCode, string actor);
    byte[] ExportTemplateCsv();
    Task<byte[]> ExportCsvAsync(string? keyWork, string? dealerCode, string? isActive);
}

/// <summary>
/// Port 1:1 SerMstTradeMarkController.cs (11 actions) &amp; BizCarSv.Master.cs — Ser_Mst_TradeMark (9 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMstTradeMarkController.cs
/// </summary>
public partial class SerMstTradeMarkService(AppDbContext db) : ISerMstTradeMarkService
{
    [GeneratedRegex("^[a-zA-Z0-9._-]+$")]
    private static partial Regex ValidCodeRegex();

    private static object Project(SerMstTradeMark x) => new
    {
        x.Id,
        x.TradeMarkCode,
        x.DealerCode,
        x.TradeMarkName,
        x.IsActive,
        x.Logo,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private IQueryable<SerMstTradeMark> BuildQuery(string? keyWork, string? dealerCode, bool dealerExact, string? isActive)
    {
        var q = db.SerMstTradeMarks.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            if (dealerExact) q = q.Where(x => x.DealerCode == dc);
            else q = q.Where(x => EF.Functions.Like(x.DealerCode, $"%{dc}%"));
        }
        if (!string.IsNullOrWhiteSpace(keyWork))
        {
            var pat = $"%{keyWork.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.TradeMarkCode, pat) || EF.Functions.Like(x.TradeMarkName, pat));
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var pat = $"%{isActive.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.IsActive, pat));
        }
        return q;
    }

    private static async Task<SerPagedData<object>> PageAsync(IQueryable<SerMstTradeMark> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.TradeMarkCode).ThenBy(x => x.DealerCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public Task<SerPagedData<object>> SearchHQAsync(string? keyWork, string? dealerCode, string? isActive, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(keyWork, dealerCode, dealerExact: false, isActive), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(string? keyWork, string? dealerCode, string? isActive, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(keyWork, dealerCode, dealerExact: true, isActive), pageIndex, pageSize);

    public async Task<SerApiResult<object>> GetByTradeMarkCodeDLAsync(string? tradeMarkCode, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(tradeMarkCode))
            return new(false, 400, "ErrCarSv.Mst_MstTradeMark_GetByTradeMarkCodeDL_TradeMarkCode_MustBeNotNull", "Mã hiệu xe (TradeMarkCode) không được trống.", null);
        var code = tradeMarkCode.Trim().ToUpperInvariant();
        var q = db.SerMstTradeMarks.AsNoTracking().Where(x => x.TradeMarkCode == code);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var item = await q.FirstOrDefaultAsync();
        if (item == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_TradeMark_CheckDB_TradeMarkCodeNotFound", $"Không tìm thấy hiệu xe {code}.", null);
        return new(true, 200, "0", "OK", Project(item));
    }

    public async Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode)
    {
        var q = db.SerMstTradeMarks.AsNoTracking().Where(x => x.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var rows = await q.OrderBy(x => x.TradeMarkCode).AsNoTracking().ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_Mst_TradeMark = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> CreateAsync(SerMstTradeMarkDto? rq, string actor, bool isHq = false)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.TradeMarkName))
            return new(false, 400,
                isHq ? "ErrCarSv.Mst_MstTradeMark_CreateHQ_TradeMarkName_MustBeNotNull" : "ErrCarSv.Mst_MstTradeMark_CreateDL_TradeMarkName_MustBeNotNull",
                "Tên hiệu xe (TradeMarkName) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.TradeMarkCode))
            return new(false, 400,
                isHq ? "ErrCarSv.Mst_MstTradeMark_CreateHQ_TradeMarkCode_MustBeNotNull" : "ErrCarSv.Mst_MstTradeMark_CreateDL_TradeMarkCode_MustBeNotNull",
                "Mã hiệu xe (TradeMarkCode) không được trống.", null);

        var code = rq.TradeMarkCode.Trim().ToUpperInvariant();
        if (!ValidCodeRegex().IsMatch(code))
            return new(false, 400, "ErrCarSv.Ser_Mst_TradeMark_Import_InvalidTradeMarkCode", "Mã hiệu xe chứa ký tự không hợp lệ.", null);

        var dc = string.IsNullOrWhiteSpace(rq.DealerCode) ? "VNN054" : rq.DealerCode.Trim().ToUpperInvariant();
        var exists = await db.SerMstTradeMarks.AnyAsync(x => x.DealerCode == dc && x.TradeMarkCode == code);
        if (exists)
            return new(false, 409,
                isHq ? "ErrCarSv.Mst_MstTradeMark_CreateHQ_TradeMarkCode_Exist" : "ErrCarSv.Mst_MstTradeMark_CreateDL_TradeMarkCode_Exist",
                $"Mã hiệu xe {code} đã tồn tại ở đại lý {dc}.", null);

        var now = DateTime.Now;
        var entity = new SerMstTradeMark
        {
            TradeMarkCode = code,
            DealerCode = dc,
            TradeMarkName = rq.TradeMarkName.Trim(),
            IsActive = string.IsNullOrWhiteSpace(rq.IsActive) ? "1" : rq.IsActive.Trim(),
            Logo = rq.Logo?.Trim(),
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor
        };
        db.SerMstTradeMarks.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerMstTradeMarkDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.TradeMarkName))
            return new(false, 400, "ErrCarSv.Mst_MstTradeMark_Update_TradeMarkName_MustBeNotNull", "Tên hiệu xe (TradeMarkName) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.TradeMarkCode))
            return new(false, 400, "ErrCarSv.Mst_MstTradeMark_Update_TradeMarkCode_MustBeNotNull", "Mã hiệu xe (TradeMarkCode) không được trống.", null);

        var code = rq.TradeMarkCode.Trim().ToUpperInvariant();
        var dc = string.IsNullOrWhiteSpace(rq.DealerCode) ? "VNN054" : rq.DealerCode.Trim().ToUpperInvariant();
        var entity = await db.SerMstTradeMarks.FirstOrDefaultAsync(x => x.TradeMarkCode == code && x.DealerCode == dc);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Mst_MstTradeMark_Update_TradeMarkCode_NotExist", $"Không tìm thấy hiệu xe {code} ở đại lý {dc}.", null);

        // Partial PUT anti-wipe
        entity.TradeMarkName = rq.TradeMarkName.Trim();
        if (!string.IsNullOrWhiteSpace(rq.IsActive)) entity.IsActive = rq.IsActive.Trim();
        if (rq.Logo != null) entity.Logo = string.IsNullOrWhiteSpace(rq.Logo) ? null : rq.Logo.Trim();
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(string? tradeMarkCode, string? dealerCode, string actor)
    {
        if (string.IsNullOrWhiteSpace(tradeMarkCode))
            return new(false, 400, "ErrCarSv.Mst_MstTradeMark_Update_TradeMarkCode_MustBeNotNull", "Mã hiệu xe không được trống.", null);

        var code = tradeMarkCode.Trim().ToUpperInvariant();
        var q = db.SerMstTradeMarks.Where(x => x.TradeMarkCode == code);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_TradeMark_CheckDB_TradeMarkCodeNotFound", $"Không tìm thấy hiệu xe {code}.", null);

        var inUseModel = await db.SerMstModels.AnyAsync(m => m.DealerCode == entity.DealerCode && m.TradeMarkCode == entity.TradeMarkCode);
        var inUseCar = await db.Cars.AnyAsync(c => c.DealerCode == entity.DealerCode && c.TradeMarkCode == entity.TradeMarkCode);
        if (inUseModel || inUseCar)
            return new(false, 400, "ErrCarSv.Ser_Mst_TradeMark_Delete_UserAnother", $"Hiệu xe {code} đang được sử dụng bởi Model hoặc Xe.", null);

        db.SerMstTradeMarks.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { TradeMarkCode = entity.TradeMarkCode, DealerCode = entity.DealerCode });
    }

    public async Task<SerApiResult<object>> ImportAsync(List<SerMstTradeMarkDto>? rows, string? dealerCode, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_TradeMark_Import_InvalidExcelFileEmpty", "Danh sách import hiệu xe trống.", null);

        var defaultDc = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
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
                    return new(false, 400, "ErrCarSv.Ser_Mst_TradeMark_Import_TradeMarkCodeEmpty", "Mã hiệu xe không được trống.", null);
                }
                var code = r.TradeMarkCode.Trim().ToUpperInvariant();
                if (!ValidCodeRegex().IsMatch(code))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_Mst_TradeMark_Import_InvalidTradeMarkCode", $"Mã hiệu xe '{code}' chứa ký tự không hợp lệ.", null);
                }
                if (string.IsNullOrWhiteSpace(r.TradeMarkName))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_Mst_TradeMark_Import_TradeMarkNameEmpty", $"Tên hiệu xe của '{code}' không được trống.", null);
                }
                var dc = string.IsNullOrWhiteSpace(dealerCode)
                    ? (string.IsNullOrWhiteSpace(r.DealerCode) ? defaultDc : r.DealerCode.Trim())
                    : defaultDc;
                var key = $"{dc}::{code}";
                if (!seen.Add(key))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Mst_MstTradeMark_Import_Check_TradeMarkCode_Duplicate", $"Trùng mã hiệu xe '{code}' trong danh sách import.", null);
                }
                if (await db.SerMstTradeMarks.AnyAsync(x => x.DealerCode == dc && x.TradeMarkCode == code))
                {
                    await tx.RollbackAsync();
                    return new(false, 409, "ErrCarSv.Ser_Mst_TradeMark_Import_TradeMarkCodeExist", $"Mã hiệu xe '{code}' đã tồn tại ở đại lý {dc}.", null);
                }
                var entity = new SerMstTradeMark
                {
                    TradeMarkCode = code,
                    DealerCode = dc,
                    TradeMarkName = r.TradeMarkName.Trim(),
                    IsActive = string.IsNullOrWhiteSpace(r.IsActive) ? "1" : r.IsActive.Trim(),
                    Logo = r.Logo?.Trim(),
                    CreatedDate = now,
                    CreatedBy = actor,
                    LogLUDateTime = now,
                    LogLUBy = actor
                };
                db.SerMstTradeMarks.Add(entity);
                imported.Add(Project(entity));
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
        => Encoding.UTF8.GetBytes("\uFEFFTradeMarkCode,TradeMarkName,DealerCode,IsActive,Logo\r\nSUBARU,Subaru Motors,VNN054,1,\r\n");

    public async Task<byte[]> ExportCsvAsync(string? keyWork, string? dealerCode, string? isActive)
    {
        var items = await BuildQuery(keyWork, dealerCode, !string.IsNullOrWhiteSpace(dealerCode), isActive)
            .OrderBy(x => x.TradeMarkCode).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("TradeMarkCode,TradeMarkName,DealerCode,IsActive,Logo");
        foreach (var x in items)
            sb.AppendLine($"{CsvEsc(x.TradeMarkCode)},{CsvEsc(x.TradeMarkName)},{CsvEsc(x.DealerCode)},{CsvEsc(x.IsActive)},{CsvEsc(x.Logo)}");
        return Encoding.UTF8.GetBytes("\uFEFF" + sb);
    }

    private static string CsvEsc(string? s)
        => string.IsNullOrEmpty(s) ? "" : (s.Contains(',') || s.Contains('"') || s.Contains('\n')) ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
}
