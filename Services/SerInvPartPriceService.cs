using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerInvPartPriceDto
{
    public int? PartPriceID { get; set; }
    public int? PartID { get; set; }
    public string? DealerCode { get; set; }
    public string? PartCode { get; set; }
    public string? VieName { get; set; }
    public decimal? Price { get; set; }
    public DateTime? DateEffect { get; set; }
    public string? Remark { get; set; }
    public string? IsActive { get; set; }
}

public interface ISerInvPartPriceService
{
    Task<SerPagedData<object>> SearchHQAsync(string? partCode, string? vieName, string? dealerCode, DateTime? dateEffectFrom, DateTime? dateEffectTo, string? isActive, int? partPriceId, string? partIdList, string? engName, string? remark, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(string? partCode, string? vieName, string? dealerCode, DateTime? dateEffectFrom, DateTime? dateEffectTo, string? isActive, int? partPriceId, string? partIdList, string? engName, string? remark, int pageIndex, int pageSize);
    Task<SerApiResult<object>> CreateAsync(SerInvPartPriceDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerInvPartPriceDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> DeleteAsync(int partPriceId, string? scopedDealer, string actor);
    Task<SerApiResult<object>> ImportAsync(List<SerInvPartPriceDto>? rows, string? scopedDealer, string actor);
    byte[] ExportTemplateCsv();
    Task<byte[]> ExportCsvAsync(string? partCode, string? vieName, string? dealerCode, DateTime? dateEffectFrom, DateTime? dateEffectTo, string? isActive, bool dealerExact);
}

/// <summary>
/// Port 1:1 SerInvPartPriceController.cs (9 actions) &amp; BizCarSv.Master.cs — Ser_Inv_PartPrice (13 cột nghiệp vụ + join Part).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerInvPartPriceController.cs
/// </summary>
public class SerInvPartPriceService(AppDbContext db) : ISerInvPartPriceService
{
    private static object Project(SerInvPartPrice x, Part? p = null) => new
    {
        PartPriceID = x.Id,
        x.Id,
        x.DealerCode,
        x.PartID,
        PartCode = !string.IsNullOrEmpty(x.PartCode) ? x.PartCode : (p?.Code ?? ""),
        VieName = !string.IsNullOrEmpty(x.VieName) ? x.VieName : p?.Name,
        EngName = !string.IsNullOrEmpty(x.EngName) ? x.EngName : p?.EngName,
        OldPrice = p?.Price ?? 0m,
        OldVAT = p?.VAT ?? 0m,
        x.Price,
        x.DateEffect,
        x.Remark,
        FlagInTST = p?.FlagInTST ?? x.FlagInTST,
        x.IsActive,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private IQueryable<SerInvPartPrice> BuildQuery(string? partCode, string? vieName, string? dealerCode, bool dealerExact, DateTime? dateEffectFrom, DateTime? dateEffectTo, string? isActive, int? partPriceId = null, string? partIdList = null, string? engName = null, string? remark = null)
    {
        var q = db.SerInvPartPrices.AsNoTracking().AsQueryable();
        if (partPriceId.HasValue && partPriceId.Value > 0)
            q = q.Where(x => x.Id == partPriceId.Value);
        if (!string.IsNullOrWhiteSpace(partIdList))
        {
            var ids = partIdList.Split([',', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => int.TryParse(s, out var id) ? id : 0).Where(id => id > 0).ToList();
            if (ids.Count > 0) q = q.Where(x => ids.Contains(x.PartID));
        }
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pat = SerDebitPaymentCore.LikePattern(partCode);
            q = q.Where(x => EF.Functions.Like(x.PartCode, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(vieName))
        {
            var pat = SerDebitPaymentCore.LikePattern(vieName);
            q = q.Where(x => (x.VieName != null && EF.Functions.Like(x.VieName, pat, "\\")) || (x.EngName != null && EF.Functions.Like(x.EngName, pat, "\\")));
        }
        if (!string.IsNullOrWhiteSpace(engName))
        {
            var pat = SerDebitPaymentCore.LikePattern(engName);
            q = q.Where(x => x.EngName != null && EF.Functions.Like(x.EngName, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(remark))
        {
            var pat = SerDebitPaymentCore.LikePattern(remark);
            q = q.Where(x => x.Remark != null && EF.Functions.Like(x.Remark, pat, "\\"));
        }
        if (dateEffectFrom.HasValue)
        {
            var d = dateEffectFrom.Value.Date;
            q = q.Where(x => x.DateEffect >= d);
        }
        if (dateEffectTo.HasValue)
        {
            var d = dateEffectTo.Value.Date.AddDays(1).AddTicks(-1);
            q = q.Where(x => x.DateEffect <= d);
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var a = isActive.Trim();
            q = q.Where(x => x.IsActive == a);
        }
        return q;
    }

    private async Task<SerPagedData<object>> PageAsync(IQueryable<SerInvPartPrice> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.PartCode).ThenByDescending(x => x.DateEffect)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var partIds = rows.Select(r => r.PartID).Distinct().ToList();
        var partMap = await db.Parts.AsNoTracking().Where(p => partIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        var items = rows.Select(r => Project(r, partMap.GetValueOrDefault(r.PartID))).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public Task<SerPagedData<object>> SearchHQAsync(string? partCode, string? vieName, string? dealerCode, DateTime? dateEffectFrom, DateTime? dateEffectTo, string? isActive, int? partPriceId, string? partIdList, string? engName, string? remark, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(partCode, vieName, dealerCode, dealerExact: false, dateEffectFrom, dateEffectTo, isActive, partPriceId, partIdList, engName, remark), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(string? partCode, string? vieName, string? dealerCode, DateTime? dateEffectFrom, DateTime? dateEffectTo, string? isActive, int? partPriceId, string? partIdList, string? engName, string? remark, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(partCode, vieName, dealerCode, dealerExact: true, dateEffectFrom, dateEffectTo, isActive, partPriceId, partIdList, engName, remark), pageIndex, pageSize);

    public async Task<SerApiResult<object>> CreateAsync(SerInvPartPriceDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Create", "Dữ liệu đầu vào không hợp lệ.", null);
        if (!rq.PartID.HasValue || rq.PartID.Value <= 0)
            return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Create_InvalidPartID", "Phụ tùng không hợp lệ.", null);
        if (!rq.Price.HasValue)
            return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Create_InvalidPrice", "Giá bán (Price) không được trống.", null);
        if (rq.Price.Value < 0)
            return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Create_PriceInvalidCharacters", "Giá bán không được âm.", null);
        if (!rq.DateEffect.HasValue)
            return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Create_InvalidDateEffect", "Ngày hiệu lực không hợp lệ.", null);

        var partQ = db.Parts.Where(p => p.Id == rq.PartID.Value);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var dc = scopedDealer.Trim();
            partQ = partQ.Where(p => p.DealerCode == dc || p.DealerCode == null || p.DealerCode == "");
        }
        var part = await partQ.FirstOrDefaultAsync();
        if (part == null)
            return new(false, 404, "ErrCarSv.Ser_Inv_PartPrice_Import_PartCodeNotFound", $"Không tìm thấy phụ tùng ID {rq.PartID.Value}.", null);

        var dealer = !string.IsNullOrWhiteSpace(scopedDealer)
            ? scopedDealer.Trim().ToUpperInvariant()
            : (!string.IsNullOrWhiteSpace(rq.DealerCode) ? rq.DealerCode.Trim().ToUpperInvariant() : (part.DealerCode ?? "VNN054"));
        var dtEff = rq.DateEffect.Value.Date;

        if (await db.SerInvPartPrices.AnyAsync(x => x.DealerCode == dealer && x.PartID == part.Id && x.DateEffect == dtEff && x.IsActive == "1"))
            return new(false, 409, "ErrCarSv.Ser_Inv_PartPrice_Create_PartPriceExist", $"Bảng giá phụ tùng {part.Code} ngày {dtEff:yyyy-MM-dd} đã tồn tại.", null);

        // BizCarSv.Master.cs: nếu là phụ tùng TST thì ưu tiên lấy giá TST
        var price = part.FlagInTST == "1" && part.TSTPrice > 0 ? part.TSTPrice : rq.Price.Value;
        var now = DateTime.Now;
        var entity = new SerInvPartPrice
        {
            DealerCode = dealer,
            PartID = part.Id,
            PartCode = part.Code,
            VieName = part.Name,
            EngName = part.EngName,
            Price = price,
            DateEffect = dtEff,
            Remark = rq.Remark?.Trim(),
            FlagInTST = part.FlagInTST,
            FlagApplied = "0",
            IsActive = string.IsNullOrWhiteSpace(rq.IsActive) ? "1" : rq.IsActive.Trim(),
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor
        };
        db.SerInvPartPrices.Add(entity);
        await db.SaveChangesAsync();
        await PartStock.ApplyDuePricesAsync(db);
        return new(true, 200, "0", "Created", Project(entity, part));
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerInvPartPriceDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Update", "Dữ liệu đầu vào không hợp lệ.", null);
        if (!rq.PartPriceID.HasValue || rq.PartPriceID.Value <= 0)
            return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Update_InvalidPartPriceID", "PartPriceID không hợp lệ.", null);
        if (!rq.Price.HasValue || rq.Price.Value < 0)
            return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Update_InvalidPrice", "Giá bán (Price) không hợp lệ.", null);

        var q = db.SerInvPartPrices.Where(x => x.Id == rq.PartPriceID.Value);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var dc = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Inv_PartPrice_Update_InvalidPartPriceID", $"Không tìm thấy bảng giá ID {rq.PartPriceID.Value}.", null);

        var targetPartId = rq.PartID.HasValue && rq.PartID.Value > 0 ? rq.PartID.Value : entity.PartID;
        var part = await db.Parts.FirstOrDefaultAsync(p => p.Id == targetPartId && (string.IsNullOrWhiteSpace(scopedDealer) || p.DealerCode == scopedDealer.Trim() || p.DealerCode == null || p.DealerCode == ""));
        if (part == null)
            return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Update_InvalidPartID", $"Phụ tùng ID {targetPartId} không tồn tại.", null);

        var newDate = rq.DateEffect?.Date ?? entity.DateEffect;
        if (await db.SerInvPartPrices.AnyAsync(x => x.Id != entity.Id && x.DealerCode == entity.DealerCode && x.PartID == part.Id && x.DateEffect == newDate && x.IsActive == "1"))
            return new(false, 409, "ErrCarSv.Ser_Inv_PartPrice_Update_PartPriceExist", $"Bảng giá phụ tùng {part.Code} ngày {newDate:yyyy-MM-dd} đã tồn tại.", null);

        entity.PartID = part.Id;
        entity.PartCode = part.Code;
        entity.VieName = part.Name;
        entity.EngName = part.EngName;
        entity.FlagInTST = part.FlagInTST;
        entity.Price = part.FlagInTST == "1" && part.TSTPrice > 0 ? part.TSTPrice : rq.Price.Value;
        entity.DateEffect = newDate;
        if (rq.Remark != null) entity.Remark = rq.Remark.Trim();
        if (!string.IsNullOrWhiteSpace(rq.IsActive)) entity.IsActive = rq.IsActive.Trim();
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        entity.FlagApplied = "0";
        await db.SaveChangesAsync();
        await PartStock.ApplyDuePricesAsync(db);
        return new(true, 200, "0", "Updated", Project(entity, part));
    }

    public async Task<SerApiResult<object>> DeleteAsync(int partPriceId, string? scopedDealer, string actor)
    {
        if (partPriceId <= 0)
            return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Delete_InvalidPartPriceID", "PartPriceID không hợp lệ.", null);

        var q = db.SerInvPartPrices.Where(x => x.Id == partPriceId);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var dc = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Inv_PartPrice_Delete_InvalidPartPriceID", $"Không tìm thấy bảng giá ID {partPriceId}.", null);
        if (entity.IsActive != "1")
            return new(false, 400, "ErrCarSv.Ser_PartPrice_NotActive", $"Bảng giá ID {partPriceId} đã ngừng hoạt động.", null);
        if (entity.FlagInTST == "1")
            return new(false, 400, "Ser_Mst_Part_PartCode_Is_FlagInTST", $"Không cho xóa bảng giá phụ tùng TST {entity.PartCode}.", null);

        entity.IsActive = "0";
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Deleted", new { PartPriceID = partPriceId, IsActive = "0", DeletedBy = actor });
    }

    public async Task<SerApiResult<object>> ImportAsync(List<SerInvPartPriceDto>? rows, string? scopedDealer, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Import_InvalidExcelFile", "Danh sách import bảng giá trống.", null);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var imported = new List<object>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var r in rows)
            {
                if (string.IsNullOrWhiteSpace(r.PartCode))
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Import_InvalidPartCode", "Thiếu mã phụ tùng.", null);
                }
                if (!r.Price.HasValue)
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Import_InvalidPrice", "Thiếu giá bán (Price).", null);
                }
                if (r.Price.Value < 0)
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Import_InvalidPriceFormat", "Giá bán không hợp lệ.", null);
                }
                if (!r.DateEffect.HasValue)
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Import_InvalidDateEffect", "Thiếu ngày hiệu lực.", null);
                }

                var partCode = r.PartCode.Trim();
                var dealer = !string.IsNullOrWhiteSpace(scopedDealer) ? scopedDealer.Trim().ToUpperInvariant() : (r.DealerCode?.Trim().ToUpperInvariant() ?? "VNN054");
                var part = await db.Parts.FirstOrDefaultAsync(p => p.Code == partCode && (p.DealerCode == dealer || p.DealerCode == null || p.DealerCode == ""));
                if (part == null)
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 404, "ErrCarSv.Ser_Inv_PartPrice_Import_PartCodeNotFound", $"Không tìm thấy mã phụ tùng {partCode}.", null);
                }
                if (part.FlagInTST == "1")
                    continue; // BizCarSv.Master.cs: bỏ qua phụ tùng TST khi import bảng giá đại lý

                var dtEff = r.DateEffect.Value.Date;
                var dupKey = $"{dealer}::{part.Id}::{dtEff:yyyy-MM-dd}";
                if (!seen.Add(dupKey))
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 400, "ErrCarSv.Ser_Inv_PartPrice_Import_DuplicateData", $"Trùng dữ liệu phụ tùng {partCode} ngày {dtEff:yyyy-MM-dd}.", null);
                }

                var now = DateTime.Now;
                var existing = await db.SerInvPartPrices.FirstOrDefaultAsync(x => x.DealerCode == dealer && x.PartID == part.Id && x.DateEffect == dtEff);
                if (existing != null)
                {
                    existing.Price = r.Price.Value;
                    if (r.Remark != null) existing.Remark = r.Remark.Trim();
                    existing.IsActive = "1";
                    existing.LogLUDateTime = now;
                    existing.LogLUBy = actor;
                    imported.Add(Project(existing, part));
                }
                else
                {
                    var entity = new SerInvPartPrice
                    {
                        DealerCode = dealer,
                        PartID = part.Id,
                        PartCode = part.Code,
                        VieName = part.Name,
                        EngName = part.EngName,
                        Price = r.Price.Value,
                        DateEffect = dtEff,
                        Remark = r.Remark?.Trim(),
                        FlagInTST = part.FlagInTST,
                        IsActive = "1",
                        CreatedDate = now,
                        CreatedBy = actor,
                        LogLUDateTime = now,
                        LogLUBy = actor
                    };
                    db.SerInvPartPrices.Add(entity);
                    imported.Add(Project(entity, part));
                }
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", $"Imported {imported.Count} bảng giá.", imported);
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public byte[] ExportTemplateCsv()
        => Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("PartCode,VieName,Price,DateEffect,Remark,DealerCode\r\nPT-001,Lọc dầu động cơ,250000,2026-06-01,Giá mới Q2,VNN054\r\n")).ToArray();

    public async Task<byte[]> ExportCsvAsync(string? partCode, string? vieName, string? dealerCode, DateTime? dateEffectFrom, DateTime? dateEffectTo, string? isActive, bool dealerExact)
    {
        var list = await BuildQuery(partCode, vieName, dealerCode, dealerExact, dateEffectFrom, dateEffectTo, isActive)
            .OrderBy(x => x.PartCode).ThenByDescending(x => x.DateEffect).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("PartPriceID,DealerCode,PartCode,VieName,Price,DateEffect,FlagInTST,IsActive,Remark");
        foreach (var x in list)
            sb.AppendLine(string.Join(",", x.Id, Csv(x.DealerCode), Csv(x.PartCode), Csv(x.VieName), x.Price, x.DateEffect.ToString("yyyy-MM-dd"), Csv(x.FlagInTST), Csv(x.IsActive), Csv(x.Remark)));
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private static string Csv(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
}
