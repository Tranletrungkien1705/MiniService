using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerInvStockBalanceUpsertDto
{
    public int? PartID { get; set; }
    public string? DealerCode { get; set; }
    public string? PartCode { get; set; }
    public string? VieName { get; set; }
    public string? Unit { get; set; }
    public int? LocationID { get; set; }
    public string? LocationCode { get; set; }
    public string? LocationName { get; set; }
    public decimal? InStockQuantity { get; set; }
    public decimal? StockOutQuantity { get; set; }
    public decimal? Price { get; set; }
    public decimal? VAT { get; set; }
}

public class SerInvStockBalanceRow
{
    public int PartID { get; set; }
    public string PartCode { get; set; } = "";
    public string VieName { get; set; } = "";
    public string Unit { get; set; } = "cái";
    public string DealerCode { get; set; } = "";
    public int LocationID { get; set; }
    public string LocationCode { get; set; } = "";
    public string LocationName { get; set; } = "";
    public decimal VAT { get; set; }
    public decimal Price { get; set; }
    public decimal QtyPay { get; set; }
    public decimal OpeningQuantity { get; set; }
    public decimal StockInQuantity { get; set; }
    public decimal StockOutPeriodQuantity { get; set; }
    public decimal ClosingQuantity { get; set; }
    public decimal InStockQuantity { get; set; }
    public decimal AvailableQuantity { get; set; }
    public decimal StockOutQuantity { get; set; }
}

public class SerInvStockBalanceRecalcReq
{
    public string? DealerCode { get; set; }
    public string? PeriodCode { get; set; }
}

public interface ISerInvStockBalanceService
{
    Task<SerApiResult<object>> GetByPartIdAsync(string? partId, string? dealerCode, string? locationId);
    Task<SerApiResult<object>> GetStockBalanceAsync(string? partId, string? dealerCode, string? locationId);
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? partCode, string? locationCode, string? keyword, int pageIndex, int pageSize);
    Task<SerApiResult<object>> RecalculateAsync(string? dealerCode, string? periodCode, string actor);
    Task<SerApiResult<object>> UpsertAsync(SerInvStockBalanceUpsertDto? rq, string? scopedDealer, string actor, bool isCreate);
    Task<SerApiResult<object>> DeleteAsync(int partId, string? scopedDealer, string actor);
    Task<byte[]> ExportXlsxAsync(IServiceExportService exportSvc, string? dealerCode, string? partCode, string? locationCode, string? keyword);
    Task<byte[]> ExportPdfAsync(IServiceExportService exportSvc, string? dealerCode, string? partCode, string? locationCode, string? keyword);
}

/// <summary>
/// Port 1:1 SerInvStockBalanceController.cs (GetByPartID, GetStockBalance) + Search/CRUD/Xuất XLSX &amp; PDF.
/// Tổng hợp tồn kho vật lý, đang giữ xuất và số lượng khả dụng của phụ tùng theo vị trí kho.
/// </summary>
public class SerInvStockBalanceService(AppDbContext db) : ISerInvStockBalanceService
{
    private async Task<List<SerInvStockBalanceRow>> QueryRowsAsync(
        string? dealerCode,
        int? exactPartId,
        string? partCode,
        int? exactLocationId,
        string? locationCode,
        string? keyword)
    {
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        var q = db.Parts.AsNoTracking().Where(p => p.IsActive == "1");

        if (!string.IsNullOrWhiteSpace(dc))
            q = q.Where(p => p.DealerCode == dc || string.IsNullOrEmpty(p.DealerCode));
        if (exactPartId is > 0)
            q = q.Where(p => p.Id == exactPartId.Value);
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pat = SerDebitPaymentCore.LikePattern(partCode);
            q = q.Where(p => EF.Functions.Like(p.Code, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(locationCode))
        {
            var lc = locationCode.Trim();
            var pat = SerDebitPaymentCore.LikePattern(lc);
            q = q.Where(p =>
                (p.LocationCode != null && EF.Functions.Like(p.LocationCode, pat, "\\"))
                || (p.BalanceLocationCode != null && EF.Functions.Like(p.BalanceLocationCode, pat, "\\"))
                || (p.Location != null && EF.Functions.Like(p.Location, pat, "\\")));
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = SerDebitPaymentCore.LikePattern(keyword);
            q = q.Where(p =>
                EF.Functions.Like(p.Code, pat, "\\")
                || EF.Functions.Like(p.Name, pat, "\\")
                || (p.LocationCode != null && EF.Functions.Like(p.LocationCode, pat, "\\"))
                || (p.Location != null && EF.Functions.Like(p.Location, pat, "\\")));
        }

        var parts = await q.OrderBy(p => p.Code).ThenBy(p => p.Id).AsNoTracking().ToListAsync();
        if (parts.Count == 0) return [];

        var locations = await db.SerMstLocations.AsNoTracking().ToListAsync();
        var locById = locations.ToDictionary(l => l.Id);
        var locByCode = locations
            .Where(l => !string.IsNullOrWhiteSpace(l.LocationCode))
            .GroupBy(l => $"{l.DealerCode}|{l.LocationCode}", StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var partIds = parts.Select(p => p.Id).ToList();
        var openOrderRows = await db.SerInvStockOutOrderDetails.AsNoTracking()
            .Where(d => partIds.Contains(d.PartID) && d.StockOutOrder.Status != "3" && d.StockOutOrder.Status != "7")
            .Select(d => new { d.PartID, d.OrderQuantity, d.SOQuantity })
            .ToListAsync();
        var openOrderQty = openOrderRows
            .GroupBy(d => d.PartID)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.OrderQuantity - x.SOQuantity));

        var openRoRows = await db.Lines.AsNoTracking()
            .Where(l => l.PartId.HasValue && partIds.Contains(l.PartId.Value)
                     && l.Type == LineType.Part
                     && (l.RO.Status == ROStatus.InGarage || l.RO.Status == ROStatus.Repaired || l.RO.Status == ROStatus.CheckEnd))
            .Select(l => new { PartId = l.PartId!.Value, l.Quantity })
            .ToListAsync();
        var openRoPayQty = openRoRows
            .GroupBy(l => l.PartId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var stockInTotals = (await db.SerInvStockInDetails.AsNoTracking()
            .Where(d => partIds.Contains(d.PartID))
            .Join(db.SerInvStockIns.AsNoTracking().Where(s => s.Status == "2" || s.Status == "3"),
                d => d.StockInID, s => s.Id,
                (d, s) => new { d.PartID, d.Quantity })
            .ToListAsync())
            .GroupBy(x => x.PartID)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var stockOutTotals = (await db.SerInvStockOutDetails.AsNoTracking()
            .Where(d => partIds.Contains(d.PartId))
            .Join(db.SerInvStockOuts.AsNoTracking().Where(s => s.Status == "2" || s.Status == "3"),
                d => d.StockOutId, s => s.Id,
                (d, s) => new { d.PartId, d.Quantity })
            .ToListAsync())
            .GroupBy(x => x.PartId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var result = new List<SerInvStockBalanceRow>(parts.Count);
        foreach (var p in parts)
        {
            SerMstLocation? loc = null;
            if (int.TryParse(p.LocationId ?? p.BalanceLocationId, out var parsedLocId) && locById.TryGetValue(parsedLocId, out var byId))
                loc = byId;
            else if (!string.IsNullOrWhiteSpace(p.LocationCode) && locByCode.TryGetValue($"{p.DealerCode}|{p.LocationCode}", out var byCode))
                loc = byCode;
            else if (!string.IsNullOrWhiteSpace(p.Location))
                loc = locations.FirstOrDefault(l => string.Equals(l.LocationCode, p.Location, StringComparison.OrdinalIgnoreCase));

            var resolvedLocId = loc?.Id ?? parsedLocId;
            if (exactLocationId is > 0 && resolvedLocId != exactLocationId.Value)
                continue;

            var inStock = p.InStockQuantity > 0 || p.OnHand == 0 ? p.InStockQuantity : p.OnHand;
            var reserved = openOrderQty.TryGetValue(p.Id, out var ordQ) && ordQ > 0 ? ordQ : 0m;
            var stockOutQty = p.InShipmentQuantity > 0 ? p.InShipmentQuantity : reserved;
            var avail = Math.Max(0m, inStock - stockOutQty);
            var qtyPay = openRoPayQty.TryGetValue(p.Id, out var qPay) ? qPay : 0m;
            var periodIn = stockInTotals.TryGetValue(p.Id, out var siQ) ? siQ : 0m;
            var periodOut = stockOutTotals.TryGetValue(p.Id, out var soQ) ? soQ : 0m;
            var closing = inStock;
            var opening = Math.Max(0m, closing - periodIn + periodOut);

            result.Add(new SerInvStockBalanceRow
            {
                PartID = p.Id,
                PartCode = p.Code,
                VieName = p.Name,
                Unit = string.IsNullOrWhiteSpace(p.Unit) ? "cái" : p.Unit,
                DealerCode = p.DealerCode ?? "",
                LocationID = resolvedLocId,
                LocationCode = loc?.LocationCode ?? p.LocationCode ?? p.BalanceLocationCode ?? p.Location ?? "",
                LocationName = loc?.LocationName ?? p.Location ?? p.LocationCode ?? "Kho chính",
                VAT = p.VAT,
                Price = p.Price,
                QtyPay = qtyPay,
                OpeningQuantity = opening,
                StockInQuantity = periodIn,
                StockOutPeriodQuantity = periodOut,
                ClosingQuantity = closing,
                InStockQuantity = inStock,
                AvailableQuantity = avail,
                StockOutQuantity = stockOutQty
            });
        }
        return result;
    }

    private static int? TryParseIntId(string? raw)
        => int.TryParse(raw?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : null;

    public async Task<SerApiResult<object>> GetByPartIdAsync(string? partId, string? dealerCode, string? locationId)
    {
        var pid = TryParseIntId(partId);
        if (!pid.HasValue)
            return new(false, 400, "ErrCarSv.SerInvStockBalance_GetByPartID_InvalidPartID", "PartID không hợp lệ.", null);

        var rows = await QueryRowsAsync(dealerCode, pid, null, TryParseIntId(locationId), null, null);
        return new(true, 200, "0", "OK", new { lst_Ser_Inv_StockBalance = rows });
    }

    public async Task<SerApiResult<object>> GetStockBalanceAsync(string? partId, string? dealerCode, string? locationId)
    {
        var pid = TryParseIntId(partId);
        var rows = await QueryRowsAsync(dealerCode, pid, null, TryParseIntId(locationId), null, null);
        return new(true, 200, "0", "OK", new { Lst_Ser_Inv_StockBalance = rows });
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, string? partCode, string? locationCode, string? keyword, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 15;
        if (pageIndex < 0) pageIndex = 0;

        var rows = await QueryRowsAsync(dealerCode, null, partCode, null, locationCode, keyword);
        var total = rows.Count;
        var pageItems = rows.Skip(pageIndex * pageSize).Take(pageSize).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;

        var summary = new
        {
            totalParts = total,
            totalOpening = Math.Round(rows.Sum(r => r.OpeningQuantity), 2),
            totalStockIn = Math.Round(rows.Sum(r => r.StockInQuantity), 2),
            totalStockOutPeriod = Math.Round(rows.Sum(r => r.StockOutPeriodQuantity), 2),
            totalClosing = Math.Round(rows.Sum(r => r.ClosingQuantity), 2),
            totalInStock = Math.Round(rows.Sum(r => r.InStockQuantity), 2),
            totalAvailable = Math.Round(rows.Sum(r => r.AvailableQuantity), 2),
            totalStockOut = Math.Round(rows.Sum(r => r.StockOutQuantity), 2),
            totalValue = Math.Round(rows.Sum(r => r.AvailableQuantity * r.Price), 0)
        };

        return new(true, 200, "0", "OK", new
        {
            items = pageItems,
            pageIndex,
            pageSize,
            itemCount = total,
            pageCount,
            summary
        });
    }

    public async Task<SerApiResult<object>> RecalculateAsync(string? dealerCode, string? periodCode, string actor)
    {
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        var period = string.IsNullOrWhiteSpace(periodCode) ? DateTime.Today.ToString("yyyy-MM") : periodCode.Trim();

        var partsQ = db.Parts.Where(p => p.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dc))
            partsQ = partsQ.Where(p => p.DealerCode == dc || string.IsNullOrEmpty(p.DealerCode));
        var parts = await partsQ.OrderBy(p => p.Code).ToListAsync();
        var partIds = parts.Select(p => p.Id).ToList();

        var openOrderQty = (await db.SerInvStockOutOrderDetails.AsNoTracking()
            .Where(d => partIds.Contains(d.PartID) && d.StockOutOrder.Status != "3" && d.StockOutOrder.Status != "7")
            .Select(d => new { d.PartID, d.OrderQuantity, d.SOQuantity })
            .ToListAsync())
            .GroupBy(d => d.PartID)
            .ToDictionary(g => g.Key, g => Math.Max(0m, g.Sum(x => x.OrderQuantity - x.SOQuantity)));

        var updatedCount = 0;
        var now = DateTime.Now;
        foreach (var p in parts)
        {
            var physical = p.InStockQuantity > 0 || p.OnHand == 0 ? p.InStockQuantity : p.OnHand;
            if (physical < 0) physical = 0m;
            var reserved = openOrderQty.TryGetValue(p.Id, out var rQ) ? rQ : 0m;
            var avail = Math.Max(0m, physical - reserved);
            var onHandInt = (int)Math.Round(physical, MidpointRounding.AwayFromZero);

            if (p.InStockQuantity != physical || p.InShipmentQuantity != reserved || p.CouldUseQuantity != avail || p.OnHand != onHandInt)
            {
                p.InStockQuantity = physical;
                p.InShipmentQuantity = reserved;
                p.CouldUseQuantity = avail;
                p.InventoryQuantity = physical;
                p.Quantity = physical;
                p.OnHand = onHandInt;
                p.LogLUDateTime = now;
                p.LogLUBy = actor;
                updatedCount++;
            }
        }

        if (updatedCount > 0)
            await db.SaveChangesAsync();

        var rows = await QueryRowsAsync(dc, null, null, null, null, null);
        return new(true, 200, "0", $"Đã tính lại cân đối tồn kho kỳ {period} cho {rows.Count} phụ tùng ({updatedCount} mã đồng bộ lại).", new
        {
            periodCode = period,
            dealerCode = dc ?? "ALL",
            recalculatedParts = rows.Count,
            updatedParts = updatedCount,
            totalOpening = Math.Round(rows.Sum(r => r.OpeningQuantity), 2),
            totalStockIn = Math.Round(rows.Sum(r => r.StockInQuantity), 2),
            totalStockOut = Math.Round(rows.Sum(r => r.StockOutPeriodQuantity), 2),
            totalClosing = Math.Round(rows.Sum(r => r.ClosingQuantity), 2),
            totalAvailable = Math.Round(rows.Sum(r => r.AvailableQuantity), 2),
            totalValue = Math.Round(rows.Sum(r => r.AvailableQuantity * r.Price), 0),
            recalculatedAtUtc = DateTime.UtcNow,
            actor,
            items = rows.Take(50).ToList()
        });
    }

    public async Task<SerApiResult<object>> UpsertAsync(SerInvStockBalanceUpsertDto? rq, string? scopedDealer, string actor, bool isCreate)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.SerInvStockBalance_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        if (string.IsNullOrWhiteSpace(dc)) dc = "VNN054";

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            Part? entity = null;
            if (rq.PartID is > 0)
            {
                entity = await db.Parts.FirstOrDefaultAsync(p => p.Id == rq.PartID.Value);
            }
            if (entity == null && !string.IsNullOrWhiteSpace(rq.PartCode))
            {
                var codeNorm = rq.PartCode.Trim().ToUpperInvariant();
                entity = await db.Parts.FirstOrDefaultAsync(p => p.Code == codeNorm);
            }

            if (entity == null)
            {
                if (!isCreate)
                    return new(false, 404, "ErrCarSv.SerInvStockBalance_PartNotFound", "Không tìm thấy phụ tùng để cập nhật tồn kho.", null);

                if (string.IsNullOrWhiteSpace(rq.PartCode))
                    return new(false, 400, "ErrCarSv.SerInvStockBalance_InvalidPartCode", "Mã phụ tùng không được trống.", null);
                if (string.IsNullOrWhiteSpace(rq.VieName))
                    return new(false, 400, "ErrCarSv.SerInvStockBalance_InvalidVieName", "Tên phụ tùng không được trống.", null);

                entity = new Part
                {
                    Code = rq.PartCode.Trim().ToUpperInvariant(),
                    Name = rq.VieName.Trim(),
                    Unit = string.IsNullOrWhiteSpace(rq.Unit) ? "cái" : rq.Unit.Trim(),
                    DealerCode = dc,
                    Price = rq.Price ?? 0m,
                    VAT = rq.VAT ?? 10m,
                    IsActive = "1",
                    CreatedDate = DateTime.Now,
                    CreatedBy = actor
                };
                db.Parts.Add(entity);
            }
            else if (!string.IsNullOrWhiteSpace(scopedDealer) && !string.IsNullOrWhiteSpace(entity.DealerCode)
                     && !string.Equals(entity.DealerCode, dc, StringComparison.OrdinalIgnoreCase))
            {
                return new(false, 403, "ErrCarSv.Sys_Access_CheckDeny", $"Phụ tùng '{entity.Code}' thuộc đại lý {entity.DealerCode}.", null);
            }

            if (!string.IsNullOrWhiteSpace(rq.VieName)) entity.Name = rq.VieName.Trim();
            if (!string.IsNullOrWhiteSpace(rq.Unit)) entity.Unit = rq.Unit.Trim();
            if (rq.Price is >= 0) entity.Price = rq.Price.Value;
            if (rq.VAT is >= 0 and <= 100) entity.VAT = rq.VAT.Value;

            if (rq.InStockQuantity.HasValue)
            {
                if (rq.InStockQuantity.Value < 0)
                    return new(false, 400, "ErrCarSv.SerInvStockBalance_NegativeStock", "Tồn kho vật lý không được âm.", null);
                entity.InStockQuantity = rq.InStockQuantity.Value;
                entity.InventoryQuantity = rq.InStockQuantity.Value;
                entity.Quantity = rq.InStockQuantity.Value;
                entity.OnHand = (int)Math.Round(rq.InStockQuantity.Value, MidpointRounding.AwayFromZero);
            }
            if (rq.StockOutQuantity.HasValue)
            {
                if (rq.StockOutQuantity.Value < 0)
                    return new(false, 400, "ErrCarSv.SerInvStockBalance_NegativeStockOut", "Số lượng đang xuất/giữ không được âm.", null);
                entity.InShipmentQuantity = rq.StockOutQuantity.Value;
            }
            entity.CouldUseQuantity = Math.Max(0m, entity.InStockQuantity - entity.InShipmentQuantity);

            if (rq.LocationID is > 0)
            {
                var loc = await db.SerMstLocations.AsNoTracking().FirstOrDefaultAsync(l => l.Id == rq.LocationID.Value);
                entity.LocationId = rq.LocationID.Value.ToString(CultureInfo.InvariantCulture);
                entity.BalanceLocationId = entity.LocationId;
                if (loc != null)
                {
                    entity.LocationCode = loc.LocationCode;
                    entity.BalanceLocationCode = loc.LocationCode;
                    entity.Location = loc.LocationName;
                }
            }
            else if (!string.IsNullOrWhiteSpace(rq.LocationCode))
            {
                var lc = rq.LocationCode.Trim().ToUpperInvariant();
                entity.LocationCode = lc;
                entity.BalanceLocationCode = lc;
                var loc = await db.SerMstLocations.AsNoTracking().FirstOrDefaultAsync(l => l.LocationCode == lc && l.DealerCode == dc);
                if (loc != null)
                {
                    entity.LocationId = loc.Id.ToString(CultureInfo.InvariantCulture);
                    entity.BalanceLocationId = entity.LocationId;
                    entity.Location = loc.LocationName;
                }
                else if (!string.IsNullOrWhiteSpace(rq.LocationName))
                {
                    entity.Location = rq.LocationName.Trim();
                }
            }

            entity.LogLUDateTime = DateTime.Now;
            entity.LogLUBy = actor;
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            var rows = await QueryRowsAsync(null, entity.Id, null, null, null, null);
            return new(true, 200, "0", "Đã lưu cân đối tồn kho phụ tùng.", rows.FirstOrDefault());
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> DeleteAsync(int partId, string? scopedDealer, string actor)
    {
        if (partId <= 0)
            return new(false, 400, "ErrCarSv.SerInvStockBalance_InvalidPartID", "PartID không hợp lệ.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var entity = await db.Parts.FirstOrDefaultAsync(p => p.Id == partId);
            if (entity == null)
                return new(false, 404, "ErrCarSv.SerInvStockBalance_PartNotFound", $"Không tìm thấy PartID={partId}.", null);

            if (!string.IsNullOrWhiteSpace(dc) && !string.IsNullOrWhiteSpace(entity.DealerCode)
                && !string.Equals(entity.DealerCode, dc, StringComparison.OrdinalIgnoreCase))
                return new(false, 403, "ErrCarSv.Sys_Access_CheckDeny", $"Không có quyền trên phụ tùng đại lý {entity.DealerCode}.", null);

            var hasRefs = await db.Lines.AnyAsync(l => l.PartId == partId)
                       || await db.StockOuts.AnyAsync(s => s.PartId == partId)
                       || await db.SerInvStockOutDetails.AnyAsync(d => d.PartId == partId);

            if (hasRefs)
            {
                entity.InStockQuantity = 0m;
                entity.InShipmentQuantity = 0m;
                entity.CouldUseQuantity = 0m;
                entity.InventoryQuantity = 0m;
                entity.Quantity = 0m;
                entity.OnHand = 0;
                entity.LogLUDateTime = DateTime.Now;
                entity.LogLUBy = actor;
                await db.SaveChangesAsync();
                await tx.CommitAsync();
                return new(true, 200, "0", $"Đã đưa tồn kho phụ tùng {entity.Code} về 0.", new { partId, mode = "zeroed" });
            }

            db.Parts.Remove(entity);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", $"Đã xóa bản ghi tồn kho phụ tùng {entity.Code}.", new { partId, mode = "deleted" });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private static TableExportRequest BuildExportReq(List<SerInvStockBalanceRow> rows)
    {
        var cols = new List<string>
        {
            "PartID", "Mã phụ tùng", "Tên phụ tùng", "ĐVT", "Đại lý",
            "Mã vị trí", "Tên vị trí kho", "Tồn vật lý", "Khả dụng", "Đang giữ/xuất",
            "SL chờ RO", "Đơn giá", "VAT (%)"
        };
        var data = rows.Select(r => new List<object?>
        {
            r.PartID, r.PartCode, r.VieName, r.Unit, r.DealerCode,
            r.LocationCode, r.LocationName, r.InStockQuantity, r.AvailableQuantity, r.StockOutQuantity,
            r.QtyPay, r.Price, r.VAT
        }).ToList();

        return new TableExportRequest("Báo Cáo Tồn Kho & Khả Dụng Phụ Tùng (StockBalance)", "TonKhoKhaDung", cols, data);
    }

    public async Task<byte[]> ExportXlsxAsync(IServiceExportService exportSvc, string? dealerCode, string? partCode, string? locationCode, string? keyword)
    {
        var rows = await QueryRowsAsync(dealerCode, null, partCode, null, locationCode, keyword);
        return exportSvc.ExportTableXlsx(BuildExportReq(rows));
    }

    public async Task<byte[]> ExportPdfAsync(IServiceExportService exportSvc, string? dealerCode, string? partCode, string? locationCode, string? keyword)
    {
        var rows = await QueryRowsAsync(dealerCode, null, partCode, null, locationCode, keyword);
        return exportSvc.ExportTablePdf(BuildExportReq(rows));
    }
}
