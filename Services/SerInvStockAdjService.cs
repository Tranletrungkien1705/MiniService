using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerInvStockAdjDetailDto
{
    public int PartID { get; set; }
    public decimal? Quantity { get; set; }
    public int? BalanceLocationID { get; set; }
    public int? InStockLocationId { get; set; }
}

public class SerInvStockAdjDto
{
    public int? StockAdjId { get; set; }
    public string? DealerCode { get; set; }
    public string? StockAdjNo { get; set; }
    public DateTime? StockAdjDate { get; set; }
    public string? UserCreate { get; set; }
    public string? UserName { get; set; }
    public string? Remark { get; set; }
    public List<SerInvStockAdjDetailDto>? Details { get; set; }
}

public interface ISerInvStockAdjService
{
    Task<SerPagedData<object>> SearchDLAsync(string? stockAdjNo, string? dealerCode, string? status, DateTime? fromDate, DateTime? toDate, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByIdDLAsync(int stockAdjId, string? dealerCode);
    Task<SerApiResult<object>> CreateDLAsync(SerInvStockAdjDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> UpdateDLAsync(SerInvStockAdjDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> FinishDLAsync(SerInvStockAdjDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> DeleteDLAsync(int stockAdjId, string? scopedDealer, string actor);
}

/// <summary>
/// Port 1:1 SerInvStockAdjController.cs (8 actions) &amp; BizCarSv.Inventory.Stock.cs — Ser_Inv_StockAdj &amp; Ser_Inv_StockAdjDetail.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerInvStockAdjController.cs
/// </summary>
public class SerInvStockAdjService(AppDbContext db) : ISerInvStockAdjService
{
    private static string StatusToText(string s) => s switch
    {
        "0" => "Mới tạo",
        "1" => "Kết thúc",
        _ => s
    };

    private static object ProjectHeader(SerInvStockAdj x) => new
    {
        StockAdjId = x.Id,
        x.Id,
        x.DealerCode,
        x.StockAdjNo,
        x.StockAdjDate,
        x.Status,
        StatusText = StatusToText(x.Status),
        x.UserCreate,
        x.UserName,
        x.Remark,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private static object ProjectDetail(SerInvStockAdjDetail d, IReadOnlyDictionary<int, string>? locMap = null) => new
    {
        StockAdjDetailId = d.Id,
        d.Id,
        d.StockAdjId,
        d.PartID,
        d.PartCode,
        d.VieName,
        d.Unit,
        d.Quantity,
        d.BalanceQuantity,
        d.BalanceLocationID,
        BalanceLocationCode = d.BalanceLocationID.HasValue && locMap != null && locMap.TryGetValue(d.BalanceLocationID.Value, out var bc) ? bc : null,
        d.InStockLocationId,
        InStockLocationCode = locMap != null && locMap.TryGetValue(d.InStockLocationId, out var ic) ? ic : null,
        d.LogLUDateTime,
        d.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchDLAsync(string? stockAdjNo, string? dealerCode, string? status, DateTime? fromDate, DateTime? toDate, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.SerInvStockAdjs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(stockAdjNo))
        {
            var no = stockAdjNo.Trim().ToUpperInvariant();
            q = q.Where(x => x.StockAdjNo == no);
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim();
            q = q.Where(x => x.Status == st);
        }
        if (fromDate.HasValue) q = q.Where(x => x.StockAdjDate >= fromDate.Value.Date);
        if (toDate.HasValue) q = q.Where(x => x.StockAdjDate <= toDate.Value.Date.AddDays(1).AddTicks(-1));

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(ProjectHeader).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByIdDLAsync(int stockAdjId, string? dealerCode)
    {
        if (stockAdjId <= 0)
            return new(false, 400, "ErrCarSv.Ser_StockAdj_StockAdjId_NotFound", "StockAdjId không hợp lệ.", null);

        var q = db.SerInvStockAdjs.AsNoTracking().Include(x => x.Details).Where(x => x.Id == stockAdjId);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_StockAdj_NotFound", $"Không tìm thấy phiếu điều chỉnh {stockAdjId}.", null);

        var locMap = await db.SerMstLocations.AsNoTracking()
            .Where(l => l.DealerCode == entity.DealerCode)
            .ToDictionaryAsync(l => l.Id, l => l.LocationCode);

        return new(true, 200, "0", "OK", new
        {
            Header = ProjectHeader(entity),
            Details = entity.Details.Select(d => ProjectDetail(d, locMap)).ToList()
        });
    }

    private async Task<(SerApiResult<object>? Err, List<SerInvStockAdjDetail> Built)> ValidateAndBuildDetailsAsync(
        List<SerInvStockAdjDetailDto>? rows, string dealer, string actor, bool isUpdate, bool isFinish)
    {
        if (rows == null || rows.Count == 0)
        {
            var err = isFinish
                ? "ErrCarSv.SerInvStockAdj_FinishDL_InvalidDetailTableNullOrEmpty"
                : (isUpdate ? "ErrCarSv.SerInvStockAdj_UpdateDL_InvalidDetailTableNullOrEmpty" : "ErrCarSv.SerInvStockAdj_CreateDL_InvalidDetailTableNullOrEmpty");
            return (new(false, 400, err, "Danh sách chi tiết điều chuyển trống.", null), []);
        }

        var built = new List<SerInvStockAdjDetail>();
        var seenParts = new HashSet<int>();
        foreach (var d in rows)
        {
            if (!d.Quantity.HasValue)
            {
                var err = isFinish
                    ? "ErrCarSv.SerInvStockAdj_FinishDL_InvalidQuantityNullOrEmpty"
                    : (isUpdate ? "ErrCarSv.SerInvStockAdj_UpdateDL_InvalidQuantityNullOrEmpty" : "ErrCarSv.SerInvStockAdj_CreateDL_InvalidQuantityNullOrEmpty");
                return (new(false, 400, err, "Số lượng không được trống.", null), []);
            }
            if (d.Quantity.Value <= 0)
            {
                var err = isFinish
                    ? "ErrCarSv.SerInvStockAdj_FinishDL_InvalidQuantityValue"
                    : (isUpdate ? "ErrCarSv.SerInvStockAdj_UpdateDL_InvalidQuantityValue" : "ErrCarSv.SerInvStockAdj_CreateDL_InvalidQuantityValue");
                return (new(false, 400, err, "Số lượng điều chuyển phải > 0.", null), []);
            }
            if (!d.InStockLocationId.HasValue)
            {
                var err = isFinish
                    ? "ErrCarSv.SerInvStockAdj_FinishDL_InvalidInStockLocationIDNullOrEmpty"
                    : (isUpdate ? "ErrCarSv.SerInvStockAdj_UpdateDL_InvalidInStockLocationIDNullOrEmpty" : "ErrCarSv.SerInvStockAdj_CreateDL_InvalidInStockLocationIDNullOrEmpty");
                return (new(false, 400, err, "Vị trí chuyển tới không được trống.", null), []);
            }
            if (d.InStockLocationId.Value <= 0)
            {
                var err = isFinish
                    ? "ErrCarSv.SerInvStockAdj_FinishDL_InvalidInStockLocationIDValue"
                    : (isUpdate ? "ErrCarSv.SerInvStockAdj_UpdateDL_InvalidInStockLocationIDValue" : "ErrCarSv.SerInvStockAdj_CreateDL_InvalidInStockLocationIDValue");
                return (new(false, 400, err, "Vị trí chuyển tới không hợp lệ.", null), []);
            }
            if (d.BalanceLocationID.HasValue && d.BalanceLocationID.Value == d.InStockLocationId.Value)
                return (new(false, 400, "ErrCarSv.Ser_StockAdj_LocationNotChange", "Vị trí chuyển tới phải khác vị trí hiện tại.", null), []);
            if (!seenParts.Add(d.PartID))
                return (new(false, 400, "ErrCarSv.Ser_StockAdj_PartDuplicate", $"Phụ tùng ID {d.PartID} bị trùng trong danh sách điều chuyển.", null), []);

            var part = await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == d.PartID && (p.DealerCode == dealer || p.DealerCode == null || p.DealerCode == ""));
            if (part == null)
                return (new(false, 404, "ErrCarSv.Ser_StockAdj_NotFound", $"Không tìm thấy phụ tùng ID {d.PartID}.", null), []);

            var available = PartStock.Qty(part);
            if (d.Quantity.Value > available)
                return (new(false, 400, "ErrCarSv.Ser_StockAdj_QtyChangeOverBalance", $"Số lượng chuyển ({d.Quantity.Value}) vượt tồn kho ({available}).", null), []);

            var target = await db.SerMstLocations.AsNoTracking().FirstOrDefaultAsync(l => l.Id == d.InStockLocationId.Value && l.DealerCode == dealer);
            if (target is not { IsActive: "1" })
                return (new(false, 400, "ErrCarSv.Ser_StockAdj_LocationNotFound", $"Vị trí chuyển tới của '{part.Code}' không có tại đại lý hoặc đã ngừng dùng.", null), []);

            built.Add(new SerInvStockAdjDetail
            {
                PartID = part.Id,
                PartCode = part.Code,
                VieName = part.Name,
                Unit = part.Unit,
                Quantity = d.Quantity.Value,
                BalanceQuantity = available,
                BalanceLocationID = d.BalanceLocationID,
                InStockLocationId = d.InStockLocationId.Value,
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            });
        }
        return (null, built);
    }

    public Task<SerApiResult<object>> CreateDLAsync(SerInvStockAdjDto? rq, string? scopedDealer, string actor) => StockTx.RunAsync(db, () => CreateDLCoreAsync(rq, scopedDealer, actor), r => r.Ok);

    private async Task<SerApiResult<object>> CreateDLCoreAsync(SerInvStockAdjDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.SerInvStockAdj_CreateDL_InvalidDetailTableNullOrEmpty", "Dữ liệu đầu vào không hợp lệ.", null);

        var dealer = !string.IsNullOrWhiteSpace(scopedDealer) ? scopedDealer.Trim().ToUpperInvariant() : (rq.DealerCode?.Trim().ToUpperInvariant() ?? "VNN054");
        var (err, built) = await ValidateAndBuildDetailsAsync(rq.Details, dealer, actor, isUpdate: false, isFinish: false);
        if (err != null) return err;

        var adjNo = string.IsNullOrWhiteSpace(rq.StockAdjNo)
            ? $"DCK-{dealer}-{DateTime.Now:yyMMddHHmmssfff}"
            : rq.StockAdjNo.Trim().ToUpperInvariant();
        if (await db.SerInvStockAdjs.AnyAsync(x => x.DealerCode == dealer && x.StockAdjNo == adjNo))
            return new(false, 409, "ErrCarSv.Ser_StockAdj_Exist", $"Số phiếu điều chuyển {adjNo} đã tồn tại.", null);

        await using var tx = await StockTx.BeginAsync(db);
        try
        {
            var now = DateTime.Now;
            var entity = new SerInvStockAdj
            {
                DealerCode = dealer,
                StockAdjNo = adjNo,
                StockAdjDate = rq.StockAdjDate ?? now,
                Status = "0",
                UserCreate = rq.UserCreate?.Trim() ?? actor,
                UserName = rq.UserName?.Trim() ?? actor,
                Remark = rq.Remark?.Trim(),
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLUBy = actor,
                Details = built
            };
            db.SerInvStockAdjs.Add(entity);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            var locMap = await db.SerMstLocations.AsNoTracking().Where(l => l.DealerCode == dealer).ToDictionaryAsync(l => l.Id, l => l.LocationCode);
            return new(true, 200, "0", "Created", new { Header = ProjectHeader(entity), Details = entity.Details.Select(d => ProjectDetail(d, locMap)).ToList() });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> UpdateDLAsync(SerInvStockAdjDto? rq, string? scopedDealer, string actor)
        => await StockTx.RunAsync(db, () => UpdateOrFinishCoreAsync(rq, scopedDealer, actor, finish: false), r => r.Ok);

    public async Task<SerApiResult<object>> FinishDLAsync(SerInvStockAdjDto? rq, string? scopedDealer, string actor)
        => await StockTx.RunAsync(db, () => UpdateOrFinishCoreAsync(rq, scopedDealer, actor, finish: true), r => r.Ok);

    private async Task<SerApiResult<object>> UpdateOrFinishCoreAsync(SerInvStockAdjDto? rq, string? scopedDealer, string actor, bool finish)
    {
        if (rq == null || !rq.StockAdjId.HasValue || rq.StockAdjId.Value <= 0)
        {
            var code = finish ? "ErrCarSv.SerInvStockAdj_FinishDL_StockAdjIdNotFound" : "ErrCarSv.SerInvStockAdj_UpdateDL_StockAdjIdNotFound";
            return new(false, 400, code, "StockAdjId không hợp lệ.", null);
        }

        var q = db.SerInvStockAdjs.Include(x => x.Details).Where(x => x.Id == rq.StockAdjId.Value);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var dc = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
        {
            var code = finish ? "ErrCarSv.SerInvStockAdj_FinishDL_StockAdjIdNotFound" : "ErrCarSv.SerInvStockAdj_UpdateDL_StockAdjIdNotFound";
            return new(false, 404, code, $"Không tìm thấy phiếu điều chuyển {rq.StockAdjId.Value}.", null);
        }
        if (entity.Status != "0")
        {
            var code = finish ? "ErrCarSv.Ser_StockAdj_NotAllowFinish" : "ErrCarSv.SerInvStockAdj_UpdateDL_InvalidStatus";
            return new(false, 400, code, "Phiếu điều chuyển không ở trạng thái Mới tạo ('0').", null);
        }

        var (err, built) = await ValidateAndBuildDetailsAsync(finish && rq.Details is not { Count: > 0 }
            ? entity.Details.Select(d => new SerInvStockAdjDetailDto { PartID = d.PartID, Quantity = d.Quantity, BalanceLocationID = d.BalanceLocationID, InStockLocationId = d.InStockLocationId }).ToList()
            : rq.Details, entity.DealerCode, actor, isUpdate: !finish, isFinish: finish);
        if (err != null) return err;

        await using var tx = await StockTx.BeginAsync(db);
        try
        {
            if (rq.StockAdjDate.HasValue) entity.StockAdjDate = rq.StockAdjDate.Value;
            if (rq.Remark != null) entity.Remark = rq.Remark.Trim();
            if (rq.UserCreate != null) entity.UserCreate = rq.UserCreate.Trim();
            if (rq.UserName != null) entity.UserName = rq.UserName.Trim();

            db.SerInvStockAdjDetails.RemoveRange(entity.Details);
            entity.Details.Clear();
            foreach (var d in built) entity.Details.Add(d);

            if (finish)
            {
                entity.Status = "1";
                foreach (var d in built)
                {
                    var part = await db.Parts.FirstOrDefaultAsync(p => p.Id == d.PartID);
                    var loc = await db.SerMstLocations.AsNoTracking().FirstOrDefaultAsync(l => l.Id == d.InStockLocationId && l.DealerCode == entity.DealerCode);
                    if (part != null && loc != null)
                    {
                        part.LocationId = loc.Id.ToString();
                        part.LocationCode = loc.LocationCode;
                        part.Location = loc.LocationCode;
                    }
                }
            }

            entity.LogLUDateTime = DateTime.Now;
            entity.LogLUBy = actor;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            var locMap = await db.SerMstLocations.AsNoTracking().Where(l => l.DealerCode == entity.DealerCode).ToDictionaryAsync(l => l.Id, l => l.LocationCode);
            return new(true, 200, "0", finish ? "Đã kết thúc phiếu. Mỗi phụ tùng có một vị trí kho nên toàn bộ tồn được ghi ở vị trí mới." : "Updated", new { Header = ProjectHeader(entity), Details = entity.Details.Select(d => ProjectDetail(d, locMap)).ToList() });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> DeleteDLAsync(int stockAdjId, string? scopedDealer, string actor)
    {
        if (stockAdjId <= 0)
            return new(false, 400, "ErrCarSv.Ser_StockAdj_StockAdjId_NotFound", "StockAdjId không hợp lệ.", null);

        var q = db.SerInvStockAdjs.Include(x => x.Details).Where(x => x.Id == stockAdjId);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var dc = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_StockAdj_NotFound", $"Không tìm thấy phiếu điều chuyển {stockAdjId}.", null);
        if (entity.Status != "0")
            return new(false, 400, "ErrCarSv.Ser_StockAdj_DeleteNotAllow", "Chỉ được xóa phiếu điều chuyển ở trạng thái Mới tạo ('0').", null);

        db.SerInvStockAdjs.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Deleted", new { StockAdjId = stockAdjId, DeletedBy = actor });
    }
}
