using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerInvStockOutOrderDetailDto
{
    public int PartID { get; set; }
    public string? PartCode { get; set; }
    public decimal OrderQuantity { get; set; }
    public decimal? Price { get; set; }
    public decimal? VAT { get; set; }
    public int? BalanceLocationID { get; set; }
    public int? InStockLocationID { get; set; }
    public string? Description { get; set; }
}

public class SerInvStockOutOrderDto
{
    public int? StockOutOrderID { get; set; }
    public string? DealerCode { get; set; }
    public string? StockOutOrderNo { get; set; }
    public DateTime? StockOutOrderTime { get; set; }
    public DateTime? RequestDeliveryTime { get; set; }
    public int? Priority { get; set; }
    public string? Description { get; set; }
    public string? Status { get; set; }
    public string? StockOutType { get; set; }
    public int? CusID { get; set; }
    public string? CusName { get; set; }
    public int? ROID { get; set; }
    public string? RONo { get; set; }
    public int? QuoteID { get; set; }
    public string? StockNo { get; set; }
    public string? PlateNo { get; set; }
    public List<SerInvStockOutOrderDetailDto>? Details { get; set; }
}

public interface ISerInvStockOutOrderService
{
    Task<SerPagedData<object>> SearchDLAsync(string? stockOutOrderNo, string? dealerCode, string? roNo, string? plateNo, string? cusName, DateTime? stockOutOrderTimeFrom, DateTime? stockOutOrderTimeTo, string? status, string? stockOutType, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByIdDLAsync(int stockOutOrderId, string? dealerCode);
    Task<SerApiResult<object>> GetForStockOutCreateDLAsync(int stockOutOrderId, string? dealerCode);
    Task<SerApiResult<object>> CreateDLAsync(SerInvStockOutOrderDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> UpdateDLAsync(SerInvStockOutOrderDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> DeleteDLAsync(int stockOutOrderId, string? scopedDealer, string actor);
    Task<SerApiResult<object>> RejectDLAsync(int stockOutOrderId, string? scopedDealer, string? reason, string actor);
}

/// <summary>
/// Port 1:1 SerInvStockOutOrderController.cs (9 actions) &amp; BizCarSv.Inventory.StockOut.cs — Ser_Inv_StockOutOrder &amp; Ser_Inv_StockOutOrderDetail.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerInvStockOutOrderController.cs
/// </summary>
public class SerInvStockOutOrderService(AppDbContext db) : ISerInvStockOutOrderService
{
    private static string StatusToText(string status) => status switch
    {
        "1" => "Mới tạo",
        "2" => "Đã gửi",
        "3" => "Đã hủy",
        "4" => "Đang chờ",
        "5" => "Chấp thuận",
        "6" => "Đã tạo phiếu xuất",
        "7" => "Kết thúc",
        _ => status
    };

    private static object ProjectHeader(SerInvStockOutOrder x) => new
    {
        StockOutOrderID = x.Id,
        x.Id,
        x.DealerCode,
        x.StockOutOrderNo,
        x.StockOutOrderTime,
        x.RequestDeliveryTime,
        x.Priority,
        x.Description,
        x.BackOrderIndex,
        x.Status,
        StatusText = StatusToText(x.Status),
        x.UserCode,
        x.CusID,
        x.CusName,
        x.ROID,
        x.RONo,
        x.StockOutType,
        x.QuoteID,
        x.StockOutID,
        x.StockNo,
        x.StockName,
        x.PlateNo,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private static object ProjectDetail(SerInvStockOutOrderDetail d) => new
    {
        d.Id,
        d.StockOutOrderID,
        d.StockOutOrderNo,
        d.PartID,
        d.PartCode,
        d.VieName,
        d.Unit,
        d.OrderQuantity,
        d.Quantity,
        d.SOOQuantity,
        d.SOQuantity,
        d.Price,
        d.VAT,
        d.MSTPrice,
        d.MSTVAT,
        d.PartPriceID,
        d.FlagInTST,
        d.InstockQuantity,
        d.BalanceLocationID,
        d.InStockLocationID,
        d.Description
    };

    public async Task<SerPagedData<object>> SearchDLAsync(string? stockOutOrderNo, string? dealerCode, string? roNo, string? plateNo, string? cusName, DateTime? stockOutOrderTimeFrom, DateTime? stockOutOrderTimeTo, string? status, string? stockOutType, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.SerInvStockOutOrders.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(stockOutOrderNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(stockOutOrderNo);
            q = q.Where(x => EF.Functions.Like(x.StockOutOrderNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(roNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(roNo);
            q = q.Where(x => x.RONo != null && EF.Functions.Like(x.RONo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(x => x.PlateNo != null && EF.Functions.Like(x.PlateNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = SerDebitPaymentCore.LikePattern(cusName);
            q = q.Where(x => x.CusName != null && EF.Functions.Like(x.CusName, pat, "\\"));
        }
        if (stockOutOrderTimeFrom.HasValue)
            q = q.Where(x => x.StockOutOrderTime >= stockOutOrderTimeFrom.Value.Date);
        if (stockOutOrderTimeTo.HasValue)
            q = q.Where(x => x.StockOutOrderTime <= stockOutOrderTimeTo.Value.Date.AddDays(1).AddTicks(-1));
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim();
            q = q.Where(x => x.Status == st);
        }
        if (!string.IsNullOrWhiteSpace(stockOutType))
        {
            var tp = stockOutType.Trim();
            q = q.Where(x => x.StockOutType == tp);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(ProjectHeader).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByIdDLAsync(int stockOutOrderId, string? dealerCode)
    {
        if (stockOutOrderId <= 0)
            return new(false, 400, "ErrCarSv.SerInvStockOutOrderDeleteDL_StockOutOrderIDEmpty", "StockOutOrderID không hợp lệ.", null);

        var q = db.SerInvStockOutOrders.AsNoTracking().Include(x => x.Details).Where(x => x.Id == stockOutOrderId);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.SerInvStockOut_CreateDL_TableSer_Inv_StockOutOrder_NotFound", $"Không tìm thấy lệnh xuất kho {stockOutOrderId}.", null);

        return new(true, 200, "0", "OK", new
        {
            Header = ProjectHeader(entity),
            Details = entity.Details.Select(ProjectDetail).ToList()
        });
    }

    public async Task<SerApiResult<object>> GetForStockOutCreateDLAsync(int stockOutOrderId, string? dealerCode)
    {
        if (stockOutOrderId <= 0)
            return new(false, 400, "ErrCarSv.SerInvStockOut_GetByStockOutOrderIDForCreateServiceDL_StockOutOrderIDEmpty", "StockOutOrderID không hợp lệ.", null);

        var q = db.SerInvStockOutOrders.AsNoTracking().Include(x => x.Details).Where(x => x.Id == stockOutOrderId);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.SerInvStockOut_GetByStockOutOrderIDForCreateDL_StockOutOrderIDNotFound", $"Không tìm thấy lệnh xuất kho {stockOutOrderId}.", null);
        if (entity.Details.Count == 0)
            return new(false, 400, "ErrCarSv.SerInvStockOut_GetByStockOutOrderIDForCreateServiceDL_SerInvStockOutOrderDetailNotFound", "Lệnh xuất kho không có chi tiết phụ tùng.", null);

        // Tính tổng đã xuất từ SerInvStockOutDetails (Status != "4","5"), tránh SumAsync decimal trên SQLite
        var issuedRows = await (from d in db.SerInvStockOutDetails.AsNoTracking()
                                join h in db.SerInvStockOuts.AsNoTracking() on d.StockOutId equals h.Id
                                where d.StockOutOrderNo == entity.StockOutOrderNo && h.Status != "4" && h.Status != "5"
                                select new { d.PartId, d.Quantity }).ToListAsync();
        var issuedByPart = issuedRows.GroupBy(r => r.PartId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var remainDetails = entity.Details.Select(d =>
        {
            var soQty = issuedByPart.GetValueOrDefault(d.PartID, 0m);
            var remain = Math.Max(0m, d.OrderQuantity - soQty);
            return new
            {
                d.PartID,
                d.PartCode,
                d.VieName,
                d.Unit,
                SOOQuantity = d.OrderQuantity,
                SOQuantity = soQty,
                Quantity = remain,
                OrderQuantity = remain,
                d.Price,
                d.VAT,
                d.InstockQuantity,
                d.BalanceLocationID,
                d.InStockLocationID
            };
        }).ToList();

        return new(true, 200, "0", "OK", new { Header = ProjectHeader(entity), Details = remainDetails });
    }

    public Task<SerApiResult<object>> CreateDLAsync(SerInvStockOutOrderDto? rq, string? scopedDealer, string actor) => StockTx.RunAsync(db, () => CreateDLCoreAsync(rq, scopedDealer, actor), r => r.Ok);

    private async Task<SerApiResult<object>> CreateDLCoreAsync(SerInvStockOutOrderDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || rq.Details == null || rq.Details.Count == 0)
            return new(false, 400, "ErrCarSv.SerInvStockOutOrderCreateDL_InvalidInput", "Dữ liệu lệnh xuất kho hoặc chi tiết phụ tùng không hợp lệ.", null);

        var dealer = !string.IsNullOrWhiteSpace(scopedDealer) ? scopedDealer.Trim().ToUpperInvariant() : (rq.DealerCode?.Trim().ToUpperInvariant() ?? "VNN054");
        var orderNo = string.IsNullOrWhiteSpace(rq.StockOutOrderNo)
            ? $"LXK-{dealer}-{DateTime.Now:yyMMddHHmmssfff}"
            : rq.StockOutOrderNo.Trim().ToUpperInvariant();

        if (await db.SerInvStockOutOrders.AnyAsync(x => x.DealerCode == dealer && x.StockOutOrderNo == orderNo))
            return new(false, 409, "ErrCarSv.Ser_Inv_StockOutOrder_OneStockOut", $"Số lệnh xuất kho {orderNo} đã tồn tại.", null);

        await using var tx = await StockTx.BeginAsync(db);
        try
        {
            var now = DateTime.Now;
            var entity = new SerInvStockOutOrder
            {
                DealerCode = dealer,
                StockOutOrderNo = orderNo,
                StockOutOrderTime = rq.StockOutOrderTime ?? now,
                RequestDeliveryTime = rq.RequestDeliveryTime,
                Priority = rq.Priority ?? 1,
                Description = rq.Description?.Trim(),
                Status = "1",
                UserCode = actor,
                CusID = rq.CusID,
                CusName = rq.CusName?.Trim(),
                ROID = rq.ROID,
                RONo = rq.RONo?.Trim(),
                StockOutType = string.IsNullOrWhiteSpace(rq.StockOutType) ? "1" : rq.StockOutType.Trim(),
                QuoteID = rq.QuoteID,
                StockNo = rq.StockNo?.Trim(),
                PlateNo = rq.PlateNo?.Trim(),
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLUBy = actor
            };

            foreach (var d in rq.Details)
            {
                if (d.PartID <= 0)
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 400, "ErrCarSv.SerInvStockOut_GetByStockOutOrderIDForCreateServiceDL_InvalidPartID", "Phụ tùng không hợp lệ.", null);
                }
                if (d.OrderQuantity <= 0)
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 400, "ErrCarSv.SerInvStockOut_GetByStockOutOrderIDForCreateServiceDL_InvalidQuantity", "Số lượng yêu cầu phải > 0.", null);
                }
                if (d.Price is < 0 || d.VAT is < 0 or > 100)
                    return new(false, 400, "ErrCarSv.SerInvStockOut_GetByStockOutOrderIDForCreateServiceDL_InvalidPrice", "Giá phải từ 0 trở lên, VAT từ 0 đến 100.", null);

                var part = await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == d.PartID && (p.DealerCode == dealer || p.DealerCode == null || p.DealerCode == ""));
                if (part == null)
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 404, "ErrCarSv.SerInvStockOut_CreateDL_TableSer_Inv_StockOutOrderDetail_NotFoundAnyPart", $"Không tìm thấy phụ tùng ID {d.PartID} tại đại lý {dealer}.", null);
                }

                entity.Details.Add(new SerInvStockOutOrderDetail
                {
                    StockOutOrderNo = orderNo,
                    PartID = part.Id,
                    PartCode = part.Code,
                    VieName = part.Name,
                    Unit = part.Unit,
                    OrderQuantity = d.OrderQuantity,
                    Quantity = d.OrderQuantity,
                    SOOQuantity = d.OrderQuantity,
                    SOQuantity = 0m,
                    Price = d.Price ?? part.Price,
                    VAT = d.VAT ?? part.VAT,
                    MSTPrice = part.Price,
                    MSTVAT = part.VAT,
                    FlagInTST = part.FlagInTST,
                    InstockQuantity = PartStock.Qty(part),
                    BalanceLocationID = d.BalanceLocationID,
                    InStockLocationID = d.InStockLocationID,
                    Description = d.Description?.Trim()
                });
            }

            db.SerInvStockOutOrders.Add(entity);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "Created", new { Header = ProjectHeader(entity), Details = entity.Details.Select(ProjectDetail).ToList() });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public Task<SerApiResult<object>> UpdateDLAsync(SerInvStockOutOrderDto? rq, string? scopedDealer, string actor) => StockTx.RunAsync(db, () => UpdateDLCoreAsync(rq, scopedDealer, actor), r => r.Ok);

    private async Task<SerApiResult<object>> UpdateDLCoreAsync(SerInvStockOutOrderDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || !rq.StockOutOrderID.HasValue || rq.StockOutOrderID.Value <= 0)
            return new(false, 400, "ErrCarSv.SerInvStockOutOrderUpdateDL_InvalidInput", "StockOutOrderID không hợp lệ.", null);

        var q = db.SerInvStockOutOrders.Include(x => x.Details).Where(x => x.Id == rq.StockOutOrderID.Value);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var dc = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.SerInvStockOut_UpdateDL_TableSer_Inv_StockOutOrder_NotFound", $"Không tìm thấy lệnh xuất kho {rq.StockOutOrderID.Value}.", null);
        if (entity.Status is "3" or "5" or "6" or "7")
            return new(false, 400, "ErrCarSv.Ser_Inv_StockOutOrder_OnlyStockOut", "Không thể cập nhật lệnh xuất kho đã duyệt, đã xuất hoặc đã hủy.", null);

        var newDetails = new List<SerInvStockOutOrderDetail>();
        if (rq.Details != null && rq.Details.Count > 0)
        {
            foreach (var d in rq.Details)
            {
                if (d.PartID <= 0 || d.OrderQuantity <= 0 || d.Price is < 0 || d.VAT is < 0 or > 100)
                    return new(false, 400, "ErrCarSv.SerInvStockOut_GetByStockOutOrderIDForCreateServiceDL_InvalidQuantity", "Chi tiết phụ tùng không hợp lệ.", null);
                var part = await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == d.PartID && (p.DealerCode == entity.DealerCode || p.DealerCode == null || p.DealerCode == ""));
                if (part == null)
                    return new(false, 404, "ErrCarSv.SerInvStockOut_CreateDL_TableSer_Inv_StockOutOrderDetail_NotFoundAnyPart", $"Không tìm thấy phụ tùng ID {d.PartID}.", null);
                newDetails.Add(new SerInvStockOutOrderDetail
                {
                    StockOutOrderNo = entity.StockOutOrderNo,
                    PartID = part.Id,
                    PartCode = part.Code,
                    VieName = part.Name,
                    Unit = part.Unit,
                    OrderQuantity = d.OrderQuantity,
                    Quantity = d.OrderQuantity,
                    SOOQuantity = d.OrderQuantity,
                    SOQuantity = 0m,
                    Price = d.Price ?? part.Price,
                    VAT = d.VAT ?? part.VAT,
                    MSTPrice = part.Price,
                    MSTVAT = part.VAT,
                    FlagInTST = part.FlagInTST,
                    InstockQuantity = PartStock.Qty(part),
                    BalanceLocationID = d.BalanceLocationID,
                    InStockLocationID = d.InStockLocationID,
                    Description = d.Description?.Trim()
                });
            }
        }

        await using var tx = await StockTx.BeginAsync(db);
        try
        {
            if (rq.RequestDeliveryTime.HasValue) entity.RequestDeliveryTime = rq.RequestDeliveryTime;
            if (rq.Priority.HasValue) entity.Priority = rq.Priority;
            if (rq.Description != null) entity.Description = rq.Description.Trim();
            if (rq.StockNo != null) entity.StockNo = rq.StockNo.Trim();
            if (rq.PlateNo != null) entity.PlateNo = rq.PlateNo.Trim();
            if (rq.CusName != null) entity.CusName = rq.CusName.Trim();

            if (newDetails.Count > 0)
            {
                // Giữ số đã xuất; không cho giảm xuống dưới số kho đã giao.
                foreach (var old in entity.Details.Where(d => d.SOQuantity > 0))
                {
                    var next = newDetails.FirstOrDefault(d => d.PartID == old.PartID);
                    if (next == null || next.OrderQuantity < old.SOQuantity)
                        return new(false, 400, "ErrCarSv.Ser_Inv_StockOutOrder_BelowIssued", $"Phụ tùng {old.PartCode} đã xuất {old.SOQuantity:0.##}, không giảm thấp hơn số này được.", null);
                    next.SOQuantity = old.SOQuantity;
                }
                db.SerInvStockOutOrderDetails.RemoveRange(entity.Details);
                entity.Details.Clear();
                foreach (var nd in newDetails) entity.Details.Add(nd);
            }

            entity.LogLUDateTime = DateTime.Now;
            entity.LogLUBy = actor;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "Updated", new { Header = ProjectHeader(entity), Details = entity.Details.Select(ProjectDetail).ToList() });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public Task<SerApiResult<object>> DeleteDLAsync(int stockOutOrderId, string? scopedDealer, string actor) => StockTx.RunAsync(db, () => DeleteDLCoreAsync(stockOutOrderId, scopedDealer, actor), r => r.Ok);

    private async Task<SerApiResult<object>> DeleteDLCoreAsync(int stockOutOrderId, string? scopedDealer, string actor)
    {
        if (stockOutOrderId <= 0)
            return new(false, 400, "ErrCarSv.SerInvStockOutOrderDeleteDL_StockOutOrderIDEmpty", "StockOutOrderID không được trống.", null);

        var q = db.SerInvStockOutOrders.Include(x => x.Details).Where(x => x.Id == stockOutOrderId);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var dc = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.SerInvStockOut_CreateDL_TableSer_Inv_StockOutOrder_NotFound", $"Không tìm thấy lệnh xuất kho {stockOutOrderId}.", null);
        if (entity.Status is "5" or "6" or "7")
            return new(false, 400, "ErrCarSv.Ser_Inv_StockOutOrder_ExistStockOut", "Không thể xóa lệnh xuất kho đã chấp thuận, đã tạo phiếu xuất hoặc đã kết thúc.", null);

        if (entity.Details.Any(d => d.SOQuantity > 0) || await db.SerStockOutOrders.AnyAsync(o => o.RequestOrderId == entity.Id))
            return new(false, 400, "ErrCarSv.Ser_Inv_StockOutOrder_ExistStockOut", "Lệnh đã có phiếu xuất kho, không xóa được. Hãy hủy lệnh.", null);
        db.SerInvStockOutOrders.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Deleted", new { StockOutOrderID = stockOutOrderId, DeletedBy = actor });
    }

    public Task<SerApiResult<object>> RejectDLAsync(int stockOutOrderId, string? scopedDealer, string? reason, string actor) => StockTx.RunAsync(db, () => RejectDLCoreAsync(stockOutOrderId, scopedDealer, reason, actor), r => r.Ok);

    private async Task<SerApiResult<object>> RejectDLCoreAsync(int stockOutOrderId, string? scopedDealer, string? reason, string actor)
    {
        if (stockOutOrderId <= 0)
            return new(false, 400, "ErrCarSv.SerInvStockOutOrderRejectDL_StockOutOrderIDEmpty", "StockOutOrderID không được trống.", null);

        var q = db.SerInvStockOutOrders.Where(x => x.Id == stockOutOrderId);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var dc = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.SerInvStockOut_CreateDL_TableSer_Inv_StockOutOrder_NotFound", $"Không tìm thấy lệnh xuất kho {stockOutOrderId}.", null);
        if (entity.Status != "1")
            return new(false, 400, "ErrCarSv.Ser_Inv_StockOutOrderStatus_NotCreated", "Chỉ được hủy lệnh xuất kho ở trạng thái Mới tạo ('1').", null);

        entity.Status = "3";
        if (!string.IsNullOrWhiteSpace(reason)) entity.Description = reason.Trim();
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Rejected", ProjectHeader(entity));
    }
}
