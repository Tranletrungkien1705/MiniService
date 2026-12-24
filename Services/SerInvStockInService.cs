using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerInvStockInHeaderDto
{
    public int StockInID { get; set; }
    public string? StockInNo { get; set; }
    public string? StockInType { get; set; }
    public DateTime? StockInDate { get; set; }
    public string? Description { get; set; }
    public string? DriverName { get; set; }
    public string? DrivingLicense { get; set; }
    public string? DriverID { get; set; }
    public string? TruckNo { get; set; }
    public string? StockOutNo { get; set; }
    public string? SupplierID { get; set; }
    public string? SupplierName { get; set; }
    public string? UserCode { get; set; }
    public string? UserName { get; set; }
    public string? DealerCode { get; set; }
    public string? BillNo { get; set; }
    public string? IsAdjustment { get; set; }
    public string? AdjustmentNote { get; set; }
    public int? OldStockInID { get; set; }
    public string? OldStockInNo { get; set; }
    public int? OrderPartId { get; set; }
    public string? OrderPartNo { get; set; }
    public string? OrderPartType { get; set; }
    public string? FlagOrderNCC { get; set; }
    public string? TSTRequestNo { get; set; }
    public string? StaffID { get; set; }
    public string? RejectDescription { get; set; }
}

public class SerInvStockInDetailDto
{
    public int PartID { get; set; }
    public string? PartCode { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? Price { get; set; }
    public decimal? VAT { get; set; }
    public string? Description { get; set; }
    public string? StockOutOrderNo { get; set; }
    public string? PlanLocationID { get; set; }
    public string? PlanLocationName { get; set; }
    public string? PlanLocationCode { get; set; }
    public string? ActualLocationID { get; set; }
    public string? GCOLCOLOR { get; set; }
}

public class SerInvStockInRqDto
{
    public SerInvStockInHeaderDto? Ser_Inv_StockIn { get; set; }
    public List<SerInvStockInDetailDto>? Lst_Ser_Inv_StockInDetail { get; set; }
}

public class SerStockInCusDebitDto
{
    public int CusDebitID { get; set; }
    public int? StockInID { get; set; }
    public string? SupplierID { get; set; }
    public decimal? DebitAmount { get; set; }
    public DateTime? DebitDate { get; set; }
    public string? Note { get; set; }
}

public interface ISerInvStockInService
{
    Task<string> GetMaxStockInNoAsync(string? dealerCode);
    Task<SerPagedData<object>> SearchAsync(
        string? dealerCode, string? stockInNo, string? supplierId, string? truckNo,
        DateTime? stockDateFrom, DateTime? stockDateTo, string? orderNo,
        string? isPending, string? isExecuting, string? isFinished, string? isAdjustment, string? isReject,
        int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByIdAsync(int stockInId);
    Task<SerApiResult<object>> CreateAsync(SerInvStockInRqDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerInvStockInRqDto? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(int stockInId);
    Task<SerApiResult<object>> RejectAsync(int stockInId, string? rejectDescription, string actor);
    Task<SerApiResult<object>> StatusUpdateToExecutingAsync(SerInvStockInRqDto? rq, int? stockInId, string actor);
    Task<SerApiResult<object>> StatusUpdateToPendingAsync(SerInvStockInRqDto? rq, int? stockInId, string actor);
    Task<SerApiResult<object>> StatusUpdateToFinishedAsync(SerInvStockInRqDto? rq, int? stockInId, string actor);
    Task<SerApiResult<object>> GetSupplierDebitDetailAsync(int stockInId);
    Task<SerApiResult<object>> GetCusDebitsAsync(int? stockInId, string? supplierId, int? cusDebitId);
    Task<SerApiResult<object>> CreateCusDebitAsync(SerStockInCusDebitDto? dto, string actor);
    Task<SerApiResult<object>> UpdateCusDebitAsync(SerStockInCusDebitDto? dto, string actor);
    Task<SerApiResult<object>> DeleteCusDebitAsync(int cusDebitId);
    Task<SerApiResult<object>> ImportDetailsAsync(int stockInId, List<SerInvStockInDetailDto>? rows, string actor);
    Task<string> BuildExportCsvAsync(string? dealerCode, string? stockInNo, string? supplierId, DateTime? stockDateFrom, DateTime? stockDateTo);
    Task<SerApiResult<object>> BuildPrintAsync(int stockInId);
}

/// <summary>
/// Port 1:1 SerInvStockInController.cs (20 actions) &amp; BizCarSv.Inventory.StockIn.cs — Ser_Inv_StockIn &amp; Ser_Inv_StockInDetail.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerInvStockInController.cs
/// </summary>
public class SerInvStockInService(AppDbContext db) : ISerInvStockInService
{
    private static SerApiResult<object> Fail(int status, string errCode, string msg)
        => new(false, status, errCode, msg, null);

    private static SerApiResult<object> Ok(object data, string? msg = null)
        => new(true, 200, "0", msg, data);

    private static bool IsFlagOn(string? v) => v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);

    public async Task<string> GetMaxStockInNoAsync(string? dealerCode)
    {
        var dlr = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim().ToUpperInvariant();
        var day = DateTime.Now.ToString("yyMMdd", CultureInfo.InvariantCulture);
        var prefix = $"PN-{dlr}-{day}-";
        var existing = await db.SerInvStockIns.Where(x => x.StockInNo.StartsWith(prefix)).Select(x => x.StockInNo).ToListAsync();
        int maxIdx = 0;
        foreach (var no in existing)
        {
            if (int.TryParse(no[prefix.Length..], out var idx) && idx > maxIdx)
                maxIdx = idx;
        }
        return $"{prefix}{(maxIdx + 1):D3}";
    }

    public async Task<SerPagedData<object>> SearchAsync(
        string? dealerCode, string? stockInNo, string? supplierId, string? truckNo,
        DateTime? stockDateFrom, DateTime? stockDateTo, string? orderNo,
        string? isPending, string? isExecuting, string? isFinished, string? isAdjustment, string? isReject,
        int pageIndex, int pageSize)
    {
        if (pageIndex < 0) pageIndex = 0;
        if (pageSize <= 0) pageSize = 10;
        if (pageSize > 5000) pageSize = 5000;   // 5000 là mức xuất CSV

        var q = db.SerInvStockIns.AsNoTracking().Include(x => x.Details).AsQueryable();

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var d = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == d);
        }
        if (!string.IsNullOrWhiteSpace(stockInNo))
        {
            var s = stockInNo.Trim();
            q = q.Where(x => x.StockInNo == s || EF.Functions.Like(x.StockInNo, $"%{s}%"));
        }
        if (!string.IsNullOrWhiteSpace(supplierId))
        {
            var sup = supplierId.Trim();
            q = q.Where(x => x.SupplierID == sup);
        }
        if (!string.IsNullOrWhiteSpace(truckNo))
        {
            var tr = truckNo.Trim();
            q = q.Where(x => x.TruckNo != null && EF.Functions.Like(x.TruckNo, $"%{tr}%"));
        }
        if (!string.IsNullOrWhiteSpace(orderNo))
        {
            var ord = orderNo.Trim();
            q = q.Where(x => x.OrderPartNo == ord || (x.OrderPartNo != null && EF.Functions.Like(x.OrderPartNo, $"%{ord}%")));
        }
        if (stockDateFrom.HasValue) q = q.Where(x => x.StockInDate >= stockDateFrom.Value.Date);
        if (stockDateTo.HasValue) q = q.Where(x => x.StockInDate <= stockDateTo.Value.Date.AddDays(1).AddSeconds(-1));

        // Luôn lọc theo trạng thái giống SerInvStockInController.cs#L201-225
        var statuses = new List<string>();
        bool anyExplicit = IsFlagOn(isPending) || IsFlagOn(isExecuting) || IsFlagOn(isFinished) || IsFlagOn(isAdjustment) || IsFlagOn(isReject);
        if (!anyExplicit)
        {
            statuses.AddRange([SerInvStockInStatusCode.Pending, SerInvStockInStatusCode.Executing, SerInvStockInStatusCode.Finished, SerInvStockInStatusCode.Adjustment]);
        }
        else
        {
            if (IsFlagOn(isPending)) statuses.Add(SerInvStockInStatusCode.Pending);
            if (IsFlagOn(isExecuting)) statuses.Add(SerInvStockInStatusCode.Executing);
            if (IsFlagOn(isFinished)) statuses.Add(SerInvStockInStatusCode.Finished);
            if (IsFlagOn(isAdjustment)) statuses.Add(SerInvStockInStatusCode.Adjustment);
            if (IsFlagOn(isReject)) statuses.Add(SerInvStockInStatusCode.Reject);
        }
        q = q.Where(x => statuses.Contains(x.Status));

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items.Select(x => ProjectHeader(x, includeDetails: false)).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByIdAsync(int stockInId)
    {
        var si = await db.SerInvStockIns.AsNoTracking().Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == stockInId);
        if (si == null) return Fail(404, "ErrCarSv.Ser_Inv_StockIn_NotFound", "Phiếu nhập không tồn tại hoặc đã bị xóa.");
        var debits = await db.SerCusDebits.AsNoTracking().Where(x => x.StockInID == stockInId && x.DebitType == "3").OrderByDescending(x => x.Id).ToListAsync();
        return Ok(new { ser_Inv_StockIn = ProjectHeader(si, includeDetails: true), lst_Ser_Inv_StockInDetail = si.Details.Select(ProjectDetail).ToList(), lst_Ser_CusDebit = debits });
    }

    public Task<SerApiResult<object>> CreateAsync(SerInvStockInRqDto? rq, string actor) => StockTx.RunAsync(db, () => CreateCoreAsync(rq, actor), r => r.Ok);

    private async Task<SerApiResult<object>> CreateCoreAsync(SerInvStockInRqDto? rq, string actor)
    {
        var hdr = rq?.Ser_Inv_StockIn;
        if (hdr == null) return Fail(400, "ErrCarSv.SerStockInCreate", "Dữ liệu phiếu nhập không hợp lệ.");

        var dlr = string.IsNullOrWhiteSpace(hdr.DealerCode) ? "VNN054" : hdr.DealerCode.Trim();
        var stockInNo = string.IsNullOrWhiteSpace(hdr.StockInNo) ? await GetMaxStockInNoAsync(dlr) : hdr.StockInNo.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(stockInNo)) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_StockInNoEmpty", "Số phiếu nhập chưa được nhập.");
        if (string.IsNullOrWhiteSpace(hdr.SupplierID)) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_SupplierIDEmpty", "Nhà cung cấp chưa được nhập.");
        var stockInType = string.IsNullOrWhiteSpace(hdr.StockInType) ? "1" : hdr.StockInType.Trim();
        if (string.IsNullOrWhiteSpace(stockInType)) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_StockInTypeEmpty", "Loại phiếu nhập chưa được nhập.");
        if (!hdr.StockInDate.HasValue) hdr.StockInDate = DateTime.Now.Date;
        var staffId = string.IsNullOrWhiteSpace(hdr.StaffID) ? actor : hdr.StaffID.Trim();
        if (string.IsNullOrWhiteSpace(staffId)) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_StaffIDEmpty", "Người nhập phiếu chưa được nhập.");

        var details = rq?.Lst_Ser_Inv_StockInDetail;
        if (details == null || details.Count == 0) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_StockInDetailEmpty", "Danh sách phụ tùng chưa được nhập.");

        if (await db.SerInvStockIns.AnyAsync(x => x.StockInNo == stockInNo))
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Exist", $"Số phiếu nhập '{stockInNo}' đã tồn tại.");

        var sup = await FindSupplierAsync(hdr.SupplierID);
        if (sup is not { IsActive: "1" }) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_SupplierIDNotFound", $"Nhà cung cấp '{hdr.SupplierID.Trim()}' không có trong danh mục hoặc đã ngừng dùng.");
        SerOrderPart? orderPart = null;
        if (hdr.OrderPartId.HasValue && hdr.OrderPartId.Value > 0)
        {
            orderPart = await db.SerOrderParts.Include(o => o.Details).FirstOrDefaultAsync(o => o.Id == hdr.OrderPartId.Value);
            if (orderPart == null) return Fail(404, "ErrCarSv.Ser_Inv_StockIn_OrderPartNotFound", "Không tìm thấy đơn đặt hàng NCC liên kết.");
            if (orderPart.OrderPartStatus != SerOrderPartStatusCode.Approved && orderPart.OrderPartStatus != SerOrderPartStatusCode.Finished)
                return Fail(400, "ErrCarSv.Ser_Inv_StockIn_OrderPartNotApproved", $"Đơn đặt hàng {orderPart.OrderPartNo} chưa được duyệt.");
            if (orderPart.SupplierID != hdr.SupplierID.Trim())
                return Fail(400, "ErrCarSv.Ser_Inv_StockIn_SupplierNotMatchOrder", $"Đơn đặt hàng {orderPart.OrderPartNo} thuộc nhà cung cấp {orderPart.SupplierID}, không khớp nhà cung cấp của phiếu nhập.");
        }

        var (errCode, errMsg, builtDetails) = await BuildAndValidateDetailsAsync(details, stockInNo, dlr, orderPart, requireActualLocation: false, actor);
        if (errCode != null) return Fail(400, errCode, errMsg!);

        var entity = new SerInvStockIn
        {
            StockInNo = stockInNo,
            StockInType = stockInType,
            StockInDate = hdr.StockInDate.Value,
            Description = hdr.Description,
            DriverName = hdr.DriverName,
            DrivingLicense = hdr.DrivingLicense,
            DriverID = hdr.DriverID,
            TruckNo = hdr.TruckNo,
            StockOutNo = hdr.StockOutNo,
            SupplierID = hdr.SupplierID.Trim(),
            SupplierName = sup?.SupplierName ?? hdr.SupplierName,
            UserCode = hdr.UserCode ?? actor,
            UserName = hdr.UserName ?? actor,
            Status = SerInvStockInStatusCode.Pending,
            DealerCode = dlr,
            BillNo = hdr.BillNo,
            IsAdjustment = hdr.IsAdjustment == "1" ? "1" : "0",
            AdjustmentNote = hdr.AdjustmentNote,
            OldStockInID = hdr.OldStockInID,
            OldStockInNo = hdr.OldStockInNo,
            OrderPartId = orderPart?.Id ?? hdr.OrderPartId,
            OrderPartNo = orderPart?.OrderPartNo ?? hdr.OrderPartNo,
            OrderPartType = orderPart?.OrderPartType ?? hdr.OrderPartType,
            FlagOrderNCC = (orderPart != null || hdr.FlagOrderNCC == "1") ? "1" : "0",
            TSTRequestNo = hdr.TSTRequestNo,
            StaffID = staffId,
            CreatedDate = DateTime.Now,
            CreatedBy = actor,
            LogLUDateTime = DateTime.Now,
            LogLUBy = actor,
            Details = builtDetails
        };

        db.SerInvStockIns.Add(entity);
        await db.SaveChangesAsync();
        return Ok(ProjectHeader(entity, includeDetails: true), "Tạo phiếu nhập kho thành công.");
    }

    public Task<SerApiResult<object>> UpdateAsync(SerInvStockInRqDto? rq, string actor) => StockTx.RunAsync(db, () => UpdateCoreAsync(rq, actor), r => r.Ok);

    private async Task<SerApiResult<object>> UpdateCoreAsync(SerInvStockInRqDto? rq, string actor)
    {
        var hdr = rq?.Ser_Inv_StockIn;
        if (hdr == null || hdr.StockInID <= 0) return Fail(400, "ErrCarSv.SerStockInUpdate", "Thiếu StockInID.");

        var entity = await db.SerInvStockIns.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == hdr.StockInID);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_Inv_StockIn_NotFound", "Phiếu nhập không tồn tại hoặc đã bị xóa.");
        if (entity.Status != SerInvStockInStatusCode.Pending && entity.Status != SerInvStockInStatusCode.Executing)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_NotPendingExecuting", "Chỉ được sửa phiếu nhập ở trạng thái Mới tạo hoặc Tiến hành.");

        if (await ApplyHeaderPatchAsync(entity, hdr, actor) is { } patchErr) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_SupplierIDNotFound", patchErr);
        if (rq?.Lst_Ser_Inv_StockInDetail != null)
        {
            if (rq.Lst_Ser_Inv_StockInDetail.Count == 0)
                return Fail(400, "ErrCarSv.Ser_Inv_StockIn_StockInDetailEmpty", "Danh sách phụ tùng chưa được nhập.");

            SerOrderPart? orderPart = entity.OrderPartId.HasValue
                ? await db.SerOrderParts.Include(o => o.Details).FirstOrDefaultAsync(o => o.Id == entity.OrderPartId.Value)
                : null;
            var (errCode, errMsg, built) = await BuildAndValidateDetailsAsync(rq.Lst_Ser_Inv_StockInDetail, entity.StockInNo, entity.DealerCode, orderPart, false, actor);
            if (errCode != null) return Fail(400, errCode, errMsg!);

            db.SerInvStockInDetails.RemoveRange(entity.Details);
            entity.Details = built;
        }

        await db.SaveChangesAsync();
        return Ok(ProjectHeader(entity, includeDetails: true), "Cập nhật phiếu nhập kho thành công.");
    }

    public Task<SerApiResult<object>> DeleteAsync(int stockInId) => StockTx.RunAsync(db, () => DeleteCoreAsync(stockInId), r => r.Ok);

    private async Task<SerApiResult<object>> DeleteCoreAsync(int stockInId)
    {
        var entity = await db.SerInvStockIns.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == stockInId);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_Inv_StockIn_NotFound", "Phiếu nhập không tồn tại hoặc đã bị xóa.");
        if (entity.Status != SerInvStockInStatusCode.Pending)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_NotPending", "Chỉ được xóa phiếu nhập ở trạng thái Mới tạo (Pending).");

        db.SerInvStockIns.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { stockInID = stockInId }, "Đã xóa phiếu nhập kho.");
    }

    public Task<SerApiResult<object>> RejectAsync(int stockInId, string? rejectDescription, string actor) => StockTx.RunAsync(db, () => RejectCoreAsync(stockInId, rejectDescription, actor), r => r.Ok);

    private async Task<SerApiResult<object>> RejectCoreAsync(int stockInId, string? rejectDescription, string actor)
    {
        var entity = await db.SerInvStockIns.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == stockInId);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_Inv_StockIn_NotFound", "Phiếu nhập không tồn tại hoặc đã bị xóa.");
        if (entity.Status == SerInvStockInStatusCode.Reject)
            return Fail(400, "ErrCarSv.SerStockInReject", "Phiếu nhập đã ở trạng thái Đã hủy.");

        // Nếu đã Finished (StockCommitted), kiểm tra tồn kho đủ để hoàn trả và trừ ngược lại
        if (entity.StockCommitted)
        {
            var partIds = entity.Details.Select(d => d.PartID).Distinct().ToList();
            var parts = await db.Parts.Where(p => partIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
            foreach (var d in entity.Details)
            {
                if (!parts.TryGetValue(d.PartID, out var part) || PartStock.Qty(part) < d.Quantity)
                    return Fail(400, "ErrCarSv.Ser_Inv_PartInstancePartOutNotReject", $"Không thể hủy phiếu nhập vì tồn kho phụ tùng '{d.PartCode}' không đủ để hoàn trả.");
            }

            var debts = await db.SerCusDebits.Where(x => x.StockInID == stockInId && x.DebitType == "3").ToListAsync();
            var debtIds = debts.Select(x => x.Id).ToList();
            if (await db.SerPaymentDetails.AnyAsync(x => debtIds.Contains(x.CusDebitID)))
                return Fail(400, "ErrCarSv.SerStockInReject_DebitPaid", "Phiếu nhập đã có khoản trả tiền nhà cung cấp. Hãy hủy phiếu chi trước rồi mới hủy phiếu nhập.");
            foreach (var debt in debts)
            {
                debt.Note = $"{debt.Note} [Hủy phiếu nhập {entity.StockInNo}, nợ cũ {debt.DebitAmount:0.##}]".Trim();
                debt.DebitAmount = 0m;
                debt.LogLUDateTime = DateTime.Now;
                debt.LogLUBy = actor;
            }

            var costBefore = (await db.StockMoves.AsNoTracking().Where(m => m.RefNo == entity.StockInNo && m.Kind == StockMoveKind.In).OrderBy(m => m.Id).ToListAsync())
                .GroupBy(m => m.PartId).ToDictionary(g => g.Key, g => g.Last().CostBefore);
            foreach (var d in entity.Details)
            {
                var part = parts[d.PartID];
                var oldCost = part.Cost;
                // Rút đúng phần giá trị của phiếu ra khỏi bình quân; hết tồn thì về giá vốn trước khi nhập.
                var remain = PartStock.Qty(part) - d.Quantity;
                if (d.Price > 0 && costBefore.TryGetValue(part.Id, out var before))
                {
                    var avg = remain > 0 ? Math.Round((PartStock.Qty(part) * part.Cost - d.Quantity * d.Price) / remain, 2) : before;
                    part.Cost = avg > 0 ? avg : before;
                }
                PartStock.Move(db, part, -d.Quantity, StockMoveKind.Undo, entity.StockInNo, actor, note: "Hủy phiếu nhập", costBefore: oldCost);
            }
            if (entity.OrderPartId.HasValue)
            {
                var op = await db.SerOrderParts.Include(o => o.Details).FirstOrDefaultAsync(o => o.Id == entity.OrderPartId.Value);
                if (op != null)
                {
                    foreach (var d in entity.Details)
                    {
                        var od = op.Details.FirstOrDefault(x => x.PartId == d.PartID);
                        if (od != null) od.TotalQuantityIn = Math.Max(0, od.TotalQuantityIn - d.Quantity);
                    }
                }
            }
            entity.StockCommitted = false;
        }

        entity.Status = SerInvStockInStatusCode.Reject;
        entity.RejectBy = actor;
        entity.RejectDate = DateTime.Now;
        entity.RejectDescription = rejectDescription;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectHeader(entity, includeDetails: true), "Đã hủy phiếu nhập kho.");
    }

    public Task<SerApiResult<object>> StatusUpdateToExecutingAsync(SerInvStockInRqDto? rq, int? stockInId, string actor) => StockTx.RunAsync(db, () => StatusUpdateToExecutingCoreAsync(rq, stockInId, actor), r => r.Ok);

    private async Task<SerApiResult<object>> StatusUpdateToExecutingCoreAsync(SerInvStockInRqDto? rq, int? stockInId, string actor)
    {
        var id = rq?.Ser_Inv_StockIn?.StockInID > 0 ? rq.Ser_Inv_StockIn.StockInID : (stockInId ?? 0);
        var entity = await db.SerInvStockIns.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_Inv_StockIn_NotFound", "Phiếu nhập không tồn tại.");
        if (entity.Status != SerInvStockInStatusCode.Pending)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_NotPending", "Chỉ chuyển sang Tiến hành từ trạng thái Mới tạo.");

        if (rq?.Ser_Inv_StockIn != null && await ApplyHeaderPatchAsync(entity, rq.Ser_Inv_StockIn, actor) is { } patchErr)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_SupplierIDNotFound", patchErr);
        entity.Status = SerInvStockInStatusCode.Executing;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectHeader(entity, includeDetails: true), "Đã chuyển phiếu nhập sang Tiến hành.");
    }

    public Task<SerApiResult<object>> StatusUpdateToPendingAsync(SerInvStockInRqDto? rq, int? stockInId, string actor) => StockTx.RunAsync(db, () => StatusUpdateToPendingCoreAsync(rq, stockInId, actor), r => r.Ok);

    private async Task<SerApiResult<object>> StatusUpdateToPendingCoreAsync(SerInvStockInRqDto? rq, int? stockInId, string actor)
    {
        var id = rq?.Ser_Inv_StockIn?.StockInID > 0 ? rq.Ser_Inv_StockIn.StockInID : (stockInId ?? 0);
        var entity = await db.SerInvStockIns.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_Inv_StockIn_NotFound", "Phiếu nhập không tồn tại.");
        if (entity.Status != SerInvStockInStatusCode.Executing)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_NotExecuting", "Chỉ hoàn trả về Mới tạo từ trạng thái Tiến hành.");

        if (rq?.Ser_Inv_StockIn != null && await ApplyHeaderPatchAsync(entity, rq.Ser_Inv_StockIn, actor) is { } patchErr)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_SupplierIDNotFound", patchErr);
        entity.Status = SerInvStockInStatusCode.Pending;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectHeader(entity, includeDetails: true), "Đã chuyển phiếu nhập về Mới tạo.");
    }

    public Task<SerApiResult<object>> StatusUpdateToFinishedAsync(SerInvStockInRqDto? rq, int? stockInId, string actor) => StockTx.RunAsync(db, () => StatusUpdateToFinishedCoreAsync(rq, stockInId, actor), r => r.Ok);

    private async Task<SerApiResult<object>> StatusUpdateToFinishedCoreAsync(SerInvStockInRqDto? rq, int? stockInId, string actor)
    {
        var id = rq?.Ser_Inv_StockIn?.StockInID > 0 ? rq.Ser_Inv_StockIn.StockInID : (stockInId ?? 0);
        var entity = await db.SerInvStockIns.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_Inv_StockIn_NotFound", "Phiếu nhập không tồn tại.");
        if (entity.Status != SerInvStockInStatusCode.Pending && entity.Status != SerInvStockInStatusCode.Executing)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_NotPendingExecuting", "Chỉ kết thúc được phiếu nhập ở trạng thái Mới tạo hoặc Tiến hành.");

        if (rq?.Ser_Inv_StockIn != null && await ApplyHeaderPatchAsync(entity, rq.Ser_Inv_StockIn, actor) is { } patchErr)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_SupplierIDNotFound", patchErr);
        if (rq?.Lst_Ser_Inv_StockInDetail is { Count: > 0 })
        {
            SerOrderPart? orderPart = entity.OrderPartId.HasValue
                ? await db.SerOrderParts.Include(o => o.Details).FirstOrDefaultAsync(o => o.Id == entity.OrderPartId.Value)
                : null;
            var (errCode, errMsg, built) = await BuildAndValidateDetailsAsync(rq.Lst_Ser_Inv_StockInDetail, entity.StockInNo, entity.DealerCode, orderPart, true, actor);
            if (errCode != null) return Fail(400, errCode, errMsg!);
            db.SerInvStockInDetails.RemoveRange(entity.Details);
            entity.Details = built;
        }

        if (entity.Details.Count == 0)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_StockInDetailEmpty", "Danh sách phụ tùng chưa được nhập.");

        foreach (var d in entity.Details)
        {
            if (string.IsNullOrWhiteSpace(d.ActualLocationID))
                return Fail(400, "ErrCarSv.Ser_Inv_StockInDetail_ActualLocationCodeEmpty", $"Vị trí thực tế cho phụ tùng '{d.PartCode}' chưa được nhập.");
        }

        // Cộng tồn kho Part (idempotent qua cờ StockCommitted)
        if (!entity.StockCommitted)
        {
            var partIds = entity.Details.Select(d => d.PartID).Distinct().ToList();
            var parts = await db.Parts.Where(p => partIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
            foreach (var d in entity.Details)
            {
                if (!parts.TryGetValue(d.PartID, out var part))
                    return Fail(400, "ErrCarSv.Ser_Inv_StockInDetail_PartIDEmpty", $"Không tìm thấy phụ tùng ID {d.PartID}.");
                var oldQty = PartStock.Qty(part);
                if (oldQty + d.Quantity > PartStock.MaxQty)
                    return Fail(400, "ErrCarSv.Ser_Inv_StockInDetail_QuantityOver", $"Tồn kho '{part.Code}' vượt mức tối đa {PartStock.MaxQty:N0}.");
                var oldCost = part.Cost;
                if (d.Price > 0)
                    part.Cost = oldQty <= 0 || oldCost <= 0 ? d.Price : Math.Round((oldQty * oldCost + d.Quantity * d.Price) / (oldQty + d.Quantity), 2, MidpointRounding.AwayFromZero);
                PartStock.Move(db, part, d.Quantity, StockMoveKind.In, entity.StockInNo, actor, costBefore: oldCost);
                if (string.IsNullOrWhiteSpace(part.LocationCode) && string.IsNullOrWhiteSpace(part.Location))
                    part.LocationCode = part.Location = d.ActualLocationID ?? d.PlanLocationCode;
                d.InStock = PartStock.Qty(part);
            }
            if (entity.OrderPartId.HasValue)
            {
                var op = await db.SerOrderParts.Include(o => o.Details).FirstOrDefaultAsync(o => o.Id == entity.OrderPartId.Value);
                if (op != null)
                {
                    foreach (var d in entity.Details)
                    {
                        var od = op.Details.FirstOrDefault(x => x.PartId == d.PartID);
                        if (od != null)
                        {
                            if (od.TotalQuantityIn + d.Quantity > od.QtyAppr)
                                return Fail(400, "ErrCarSv.Ser_Inv_StockInDetail_QuantityNotEnough", $"Số lượng nhập '{d.PartCode}' vượt quá số lượng đơn hàng còn lại.");
                            od.TotalQuantityIn += d.Quantity;
                            od.StockInDateLastest = DateTime.Now;
                        }
                    }
                    if (op.Details.All(od => od.TotalQuantityIn >= od.QtyAppr))
                    {
                        op.OrderPartStatus = SerOrderPartStatusCode.Finished;
                        op.FinishDTime = DateTime.Now;
                        op.FinishBy = actor;
                    }
                }
            }
            entity.StockCommitted = true;
        }

        entity.Status = SerInvStockInStatusCode.Finished;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectHeader(entity, includeDetails: true), "Đã kết thúc phiếu nhập và cộng tồn kho.");
    }

    public async Task<SerApiResult<object>> GetSupplierDebitDetailAsync(int stockInId)
    {
        var si = await db.SerInvStockIns.AsNoTracking().Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == stockInId);
        if (si == null) return Fail(404, "ErrCarSv.Ser_Inv_StockIn_NotFound", "Phiếu nhập không tồn tại.");
        var total = si.Details.Sum(d => d.AfterTax);
        var paid = (await db.SerCusDebits.AsNoTracking().Where(d => d.StockInID == stockInId && d.DebitType == "3").Select(d => d.DebitAmount).ToListAsync()).Sum();
        return Ok(new { stockInID = si.Id, stockInNo = si.StockInNo, supplierID = si.SupplierID, supplierName = si.SupplierName, totalStockIn = Math.Round(total, 0), debitAmount = Math.Round(paid, 0), remainAmount = Math.Round(Math.Max(0, total - paid), 0) });
    }

    public async Task<SerApiResult<object>> GetCusDebitsAsync(int? stockInId, string? supplierId, int? cusDebitId)
    {
        var q = db.SerCusDebits.AsNoTracking().Where(x => x.DebitType == "3").AsQueryable();
        if (stockInId.HasValue && stockInId.Value > 0) q = q.Where(x => x.StockInID == stockInId.Value);
        if (!string.IsNullOrWhiteSpace(supplierId))
        {
            var sup = supplierId.Trim();
            q = q.Where(x => x.SupplierIDCode == sup);
        }
        if (cusDebitId.HasValue && cusDebitId.Value > 0) q = q.Where(x => x.Id == cusDebitId.Value);
        return Ok(new { lst_Ser_CusDebit = await q.OrderByDescending(x => x.Id).AsNoTracking().ToListAsync() });
    }

    public Task<SerApiResult<object>> CreateCusDebitAsync(SerStockInCusDebitDto? dto, string actor) => StockTx.RunAsync(db, () => CreateCusDebitCoreAsync(dto, actor), r => r.Ok);

    private async Task<SerApiResult<object>> CreateCusDebitCoreAsync(SerStockInCusDebitDto? dto, string actor)
    {
        if (dto == null) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_InvalidInput", "Dữ liệu ghi nợ nhà cung cấp không hợp lệ.");
        if (!dto.StockInID.HasValue || dto.StockInID.Value <= 0) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_StockInIDEmpty", "Mã phiếu nhập trống.");
        if (string.IsNullOrWhiteSpace(dto.SupplierID)) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_SupplierIDEmpty", "Mã nhà cung cấp trống.");
        if (!dto.DebitAmount.HasValue) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_DebitAmountEmpty", "Số tiền nợ trống.");
        if (dto.DebitAmount.Value < 0) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_InvalidDebitAmount", "Số tiền nợ không hợp lệ.");
        if (!dto.DebitDate.HasValue) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_DebitDateEmpty", "Thời gian trả nợ trống.");

        if (await db.SerCusDebits.AnyAsync(x => x.StockInID == dto.StockInID.Value && x.DebitType == "3"))
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_StockInIDExist", "Phiếu nhập đã có bản ghi công nợ NCC.");

        var si = await db.SerInvStockIns.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == dto.StockInID.Value);
        if (si == null) return Fail(404, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_StockInIDNotFound", "Không tìm thấy thông tin phiếu nhập.");
        if (si.SupplierID != dto.SupplierID.Trim())
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_SupplierIDNotMatched", "Mã nhà cung cấp không chính xác.");
        if (si.Status != SerInvStockInStatusCode.Finished)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_StockInStatusNotMatched", "Trạng thái phiếu nhập phải là Kết thúc mới được ghi nợ.");

        var totalStockIn = Math.Round(si.Details.Sum(d => d.AfterTax), 0, MidpointRounding.AwayFromZero);
        if (dto.DebitAmount.Value > totalStockIn)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_DebitAmountOver", "Số tiền nợ vượt quá số tiền phải trả.");

        // Màn công nợ và phiếu chi nối theo khóa số của nhà cung cấp, không phải mã.
        var supRow = await FindSupplierAsync(si.SupplierID);
        if (supRow == null) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_SupplierIDNotFound", $"Nhà cung cấp '{si.SupplierID}' không có trong danh mục.");
        var debit = new SerCusDebit
        {
            DealerCode = si.DealerCode,
            StockInID = si.Id,
            StockInNo = si.StockInNo,
            SupplierID = supRow.Id,
            SupplierIDCode = dto.SupplierID.Trim(),
            DebitType = "3",
            DebitAmount = dto.DebitAmount.Value,
            DebitDate = dto.DebitDate.Value,
            Note = dto.Note,
            CreatedDate = DateTime.Now,
            CreatedBy = actor
        };
        db.SerCusDebits.Add(debit);
        await db.SaveChangesAsync();
        return Ok(debit, "Ghi nợ nhà cung cấp thành công.");
    }

    public Task<SerApiResult<object>> UpdateCusDebitAsync(SerStockInCusDebitDto? dto, string actor) => StockTx.RunAsync(db, () => UpdateCusDebitCoreAsync(dto, actor), r => r.Ok);

    private async Task<SerApiResult<object>> UpdateCusDebitCoreAsync(SerStockInCusDebitDto? dto, string actor)
    {
        if (dto == null) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Update_InvalidInput", "Dữ liệu ghi nợ nhà cung cấp không hợp lệ.");
        if (dto.CusDebitID <= 0) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Update_CusDebitIDEmpty", "Mã nợ nhà cung cấp trống.");
        var debit = await db.SerCusDebits.FirstOrDefaultAsync(x => x.Id == dto.CusDebitID && x.DebitType == "3");
        if (debit == null) return Fail(404, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Update_CusDebitIDNotFound", "Không tìm thấy thông tin nợ nhà cung cấp.");
        if (dto.DebitAmount.HasValue && dto.DebitAmount.Value < 0)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Update_InvalidDebitAmount", "Số tiền nợ không hợp lệ.");

        if (dto.DebitAmount.HasValue && debit.StockInID.HasValue)
        {
            var si = await db.SerInvStockIns.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == debit.StockInID.Value);
            if (si != null)
            {
                var totalStockIn = Math.Round(si.Details.Sum(d => d.AfterTax), 0, MidpointRounding.AwayFromZero);
                if (dto.DebitAmount.Value > totalStockIn)
                    return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Update_DebitAmountOver", "Số tiền nợ vượt quá số tiền phải trả.");
            }
            if (dto.DebitAmount.Value < await PaidOnDebitAsync(debit.Id))
                return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Update_DebitPaid", "Số tiền nợ không được thấp hơn số đã trả nhà cung cấp.");
            debit.DebitAmount = dto.DebitAmount.Value;
        }
        if (dto.DebitDate.HasValue) debit.DebitDate = dto.DebitDate.Value;
        if (dto.Note != null) debit.Note = dto.Note;
        debit.LogLUDateTime = DateTime.Now;
        debit.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(debit, "Cập nhật công nợ nhà cung cấp thành công.");
    }

    public Task<SerApiResult<object>> DeleteCusDebitAsync(int cusDebitId) => StockTx.RunAsync(db, () => DeleteCusDebitCoreAsync(cusDebitId), r => r.Ok);

    private async Task<SerApiResult<object>> DeleteCusDebitCoreAsync(int cusDebitId)
    {
        if (cusDebitId <= 0) return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Delete_CusDebitIDEmpty", "Mã nợ nhà cung cấp trống.");
        var debit = await db.SerCusDebits.FirstOrDefaultAsync(x => x.Id == cusDebitId && x.DebitType == "3");
        if (debit == null) return Fail(404, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Update_CusDebitIDNotFound", "Không tìm thấy công nợ NCC.");
        if (await SerDebitPaymentCore.WhyKeepDebitAsync(db, debit) is { } why)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Delete_StatusNotMatched", why);
        db.SerCusDebits.Remove(debit);
        await db.SaveChangesAsync();
        return Ok(new { cusDebitID = cusDebitId }, "Đã xóa công nợ nhà cung cấp.");
    }

    public Task<SerApiResult<object>> ImportDetailsAsync(int stockInId, List<SerInvStockInDetailDto>? rows, string actor) => StockTx.RunAsync(db, () => ImportDetailsCoreAsync(stockInId, rows, actor), r => r.Ok);

    private async Task<SerApiResult<object>> ImportDetailsCoreAsync(int stockInId, List<SerInvStockInDetailDto>? rows, string actor)
    {
        var entity = await db.SerInvStockIns.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == stockInId);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_Inv_StockIn_NotFound", "Phiếu nhập không tồn tại.");
        if (entity.Status != SerInvStockInStatusCode.Pending)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_NotPending", "Chỉ import chi tiết cho phiếu nhập Mới tạo.");
        if (rows == null || rows.Count == 0)
            return Fail(400, "ErrCarSv.Ser_Inv_StockIn_StockInDetailEmpty", "Danh sách phụ tùng import trống.");

        var orderPart = entity.OrderPartId.HasValue ? await db.SerOrderParts.Include(o => o.Details).FirstOrDefaultAsync(o => o.Id == entity.OrderPartId.Value) : null;
        var (errCode, errMsg, built) = await BuildAndValidateDetailsAsync(rows, entity.StockInNo, entity.DealerCode, orderPart, false, actor);
        if (errCode != null) return Fail(400, errCode, errMsg!);
        db.SerInvStockInDetails.RemoveRange(entity.Details);
        entity.Details = built;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectHeader(entity, includeDetails: true), $"Đã import {built.Count} dòng phụ tùng.");
    }

    public async Task<string> BuildExportCsvAsync(string? dealerCode, string? stockInNo, string? supplierId, DateTime? stockDateFrom, DateTime? stockDateTo)
    {
        var paged = await SearchAsync(dealerCode, stockInNo, supplierId, null, stockDateFrom, stockDateTo, null, null, null, null, null, null, 0, 5000);
        var sb = new StringBuilder();
        sb.AppendLine("StockInID,StockInNo,StockInDate,StockInType,SupplierID,SupplierName,BillNo,OrderPartNo,Status,StatusText,TotalAfterTax");
        foreach (dynamic item in paged.Items)
            sb.AppendLine(string.Join(",", item.stockInID, SerCustomerCareHelper.CsvCell(item.stockInNo), $"{item.stockInDate:yyyy-MM-dd}", SerCustomerCareHelper.CsvCell(item.stockInType),
                SerCustomerCareHelper.CsvCell(item.supplierID), SerCustomerCareHelper.CsvCell(item.supplierName), SerCustomerCareHelper.CsvCell(item.billNo), SerCustomerCareHelper.CsvCell(item.orderPartNo),
                SerCustomerCareHelper.CsvCell(item.status), SerCustomerCareHelper.CsvCell(item.statusText), item.totalAfterTax));
        return sb.ToString();
    }

    public async Task<SerApiResult<object>> BuildPrintAsync(int stockInId)
    {
        if (stockInId <= 0) return Fail(400, "ErrCarSv.SerInvStockIn_PrintDL_StockInIDEmpty", "Mã phiếu nhập trống!");
        var si = await db.SerInvStockIns.AsNoTracking().Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == stockInId);
        if (si == null) return Fail(404, "ErrCarSv.Ser_Inv_StockIn_NotFound", "Phiếu nhập không tồn tại.");
        if (si.Status == SerInvStockInStatusCode.Reject)
            return Fail(400, "ErrCarSv.SerInvStockIn_PrintDL_StatusNotMatched", "Phiếu nhập đã hủy không được phép in.");
        return Ok(new { reportTitle = "PHIẾU NHẬP KHO PHỤ TÙNG", header = ProjectHeader(si, true), details = si.Details.Select(ProjectDetail).ToList() });
    }

    private async Task<decimal> PaidOnDebitAsync(int cusDebitId)
        => (await db.SerPaymentDetails.AsNoTracking().Where(x => x.CusDebitID == cusDebitId).Select(x => x.PaymentDetailAmount).ToListAsync()).Sum();

    private Task<SerMstSupplier?> FindSupplierAsync(string? code)
    {
        var c = code?.Trim();
        return db.SerMstSuppliers.AsNoTracking().FirstOrDefaultAsync(s => s.SupplierID == c);
    }

    private async Task<string?> ApplyHeaderPatchAsync(SerInvStockIn entity, SerInvStockInHeaderDto hdr, string actor)
    {
        if (!string.IsNullOrWhiteSpace(hdr.StockInType)) entity.StockInType = hdr.StockInType.Trim();
        if (hdr.StockInDate.HasValue) entity.StockInDate = hdr.StockInDate.Value;
        if (hdr.Description != null) entity.Description = hdr.Description;
        if (hdr.DriverName != null) entity.DriverName = hdr.DriverName;
        if (hdr.DrivingLicense != null) entity.DrivingLicense = hdr.DrivingLicense;
        if (hdr.DriverID != null) entity.DriverID = hdr.DriverID;
        if (hdr.TruckNo != null) entity.TruckNo = hdr.TruckNo;
        if (hdr.StockOutNo != null) entity.StockOutNo = hdr.StockOutNo;
        if (!string.IsNullOrWhiteSpace(hdr.SupplierID))
        {
            var sup = await FindSupplierAsync(hdr.SupplierID);
            if (sup is not { IsActive: "1" } && hdr.SupplierID.Trim() != entity.SupplierID)
                return $"Nhà cung cấp '{hdr.SupplierID.Trim()}' không có trong danh mục hoặc đã ngừng dùng.";
            entity.SupplierID = hdr.SupplierID.Trim();
            if (sup != null) entity.SupplierName = sup.SupplierName;
        }
        if (hdr.BillNo != null) entity.BillNo = hdr.BillNo;
        if (hdr.StaffID != null && !string.IsNullOrWhiteSpace(hdr.StaffID)) entity.StaffID = hdr.StaffID.Trim();
        if (hdr.AdjustmentNote != null) entity.AdjustmentNote = hdr.AdjustmentNote;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        return null;
    }

    private async Task<(string? errCode, string? errMsg, List<SerInvStockInDetail> details)> BuildAndValidateDetailsAsync(
        List<SerInvStockInDetailDto> inputs, string stockInNo, string? dealerCode, SerOrderPart? orderPart, bool requireActualLocation, string actor)
    {
        var seenParts = new HashSet<int>();
        var result = new List<SerInvStockInDetail>();
        var ids = inputs.Select(d => d.PartID).ToList();
        var codes = inputs.Where(d => !string.IsNullOrWhiteSpace(d.PartCode)).Select(d => d.PartCode!.Trim().ToUpper()).ToList();
        var parts = await db.Parts.AsNoTracking().Where(p => ids.Contains(p.Id) || codes.Contains(p.Code.ToUpper())).ToListAsync();

        foreach (var d in inputs)
        {
            Part? part = null;
            if (d.PartID > 0) part = parts.FirstOrDefault(p => p.Id == d.PartID);
            else if (!string.IsNullOrWhiteSpace(d.PartCode)) part = parts.FirstOrDefault(p => string.Equals(p.Code, d.PartCode.Trim(), StringComparison.OrdinalIgnoreCase));

            if (part == null)
                return ("ErrCarSv.Ser_Inv_StockInDetail_PartIDEmpty", "Mã phụ tùng không tồn tại hoặc trống.", []);
            if (!seenParts.Add(part.Id))
                return ("ErrCarSv.Ser_StockIn_PartDuplicate", $"Phụ tùng '{part.Code}' bị trùng trên lưới.", []);
            if (!d.Quantity.HasValue || d.Quantity.Value <= 0)
                return ("ErrCarSv.Ser_Inv_StockInDetail_QuantityEmpty", $"Số lượng nhập cho '{part.Code}' phải > 0.", []);
            if (d.Quantity.Value > PartStock.MaxQty)
                return ("ErrCarSv.Ser_Inv_StockInDetail_QuantityOver", $"Số lượng nhập cho '{part.Code}' vượt mức tối đa {PartStock.MaxQty:N0}.", []);
            if (d.Price is < 0 or > PartStock.MaxPrice)
                return ("ErrCarSv.Ser_Inv_StockInDetail_PriceInvalid", $"Giá nhập của '{part.Code}' phải từ 0 trở lên.", []);
            if (d.VAT is < 0 or > 100)
                return ("ErrCarSv.Ser_Inv_StockInDetail_VATInvalid", $"VAT của '{part.Code}' phải từ 0 đến 100.", []);
            if (string.IsNullOrWhiteSpace(d.PlanLocationCode) && string.IsNullOrWhiteSpace(d.PlanLocationID) && string.IsNullOrWhiteSpace(part.LocationCode))
                return ("ErrCarSv.Ser_Inv_StockInDetail_PlanLocationCodeEmpty", $"Vị trí dự kiến cho '{part.Code}' chưa được nhập.", []);
            if (requireActualLocation && string.IsNullOrWhiteSpace(d.ActualLocationID))
                return ("ErrCarSv.Ser_Inv_StockInDetail_ActualLocationCodeEmpty", $"Vị trí thực tế cho '{part.Code}' chưa được nhập.", []);

            if (orderPart != null)
            {
                var od = orderPart.Details.FirstOrDefault(x => x.PartId == part.Id);
                if (od == null)
                    return ("ErrCarSv.Ser_Inv_StockInDetail_PartNotInOrder", $"Phụ tùng '{part.Code}' không có trong đơn đặt hàng {orderPart.OrderPartNo}.", []);
                if ((od.TotalQuantityIn + d.Quantity.Value) > od.QtyAppr)
                    return ("ErrCarSv.Ser_Inv_StockInDetail_QuantityNotEnough", $"Số lượng nhập '{part.Code}' vượt quá số lượng đơn hàng còn lại.", []);
            }

            var price = d.Price ?? (part.Cost > 0 ? part.Cost : part.Price);
            var vat = d.VAT ?? part.VAT;
            var beforeTax = Math.Round(price * d.Quantity.Value, 2);
            var afterTax = Math.Round(beforeTax * (1m + vat / 100m), 2);
            var planLocCode = d.PlanLocationCode ?? part.LocationCode ?? part.Location ?? "K1-A01";
            var planLocId = d.PlanLocationID ?? part.LocationId ?? planLocCode;

            result.Add(new SerInvStockInDetail
            {
                StockInNO = stockInNo,
                DealerCode = dealerCode,
                PartID = part.Id,
                PartCode = part.Code,
                VieName = part.Name,
                Unit = part.Unit,
                Quantity = d.Quantity.Value,
                Description = d.Description,
                StockOutOrderNo = d.StockOutOrderNo,
                PlanLocationID = planLocId,
                PlanLocationCode = planLocCode,
                PlanLocationName = d.PlanLocationName ?? planLocCode,
                ActualLocationID = string.IsNullOrWhiteSpace(d.ActualLocationID) ? null : d.ActualLocationID.Trim(),
                Price = price,
                VAT = vat,
                InStock = PartStock.Qty(part),
                BeforeTax = beforeTax,
                AfterTax = afterTax,
                GCOLCOLOR = d.GCOLCOLOR,
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            });
        }
        return (null, null, result);
    }

    private static object ProjectHeader(SerInvStockIn x, bool includeDetails) => new
    {
        stockInID = x.Id,
        stockInNo = x.StockInNo,
        stockInType = x.StockInType,
        stockInDate = x.StockInDate,
        description = x.Description,
        driverName = x.DriverName,
        drivingLicense = x.DrivingLicense,
        driverID = x.DriverID,
        truckNo = x.TruckNo,
        stockOutNo = x.StockOutNo,
        logLUDateTime = x.LogLUDateTime,
        logLUBy = x.LogLUBy,
        supplierID = x.SupplierID,
        supplierName = x.SupplierName,
        userCode = x.UserCode,
        userName = x.UserName,
        status = x.Status,
        statusText = x.StatusText,
        dealerCode = x.DealerCode,
        billNo = x.BillNo,
        isAdjustment = x.IsAdjustment,
        adjustmentBy = x.AdjustmentBy,
        adjustmentDate = x.AdjustmentDate,
        adjustmentNote = x.AdjustmentNote,
        oldStockInID = x.OldStockInID,
        oldStockInNo = x.OldStockInNo,
        rejectBy = x.RejectBy,
        rejectDate = x.RejectDate,
        rejectDescription = x.RejectDescription,
        orderPartId = x.OrderPartId,
        orderPartNo = x.OrderPartNo,
        orderPartType = x.OrderPartType,
        flagOrderNCC = x.FlagOrderNCC,
        tstRequestNo = x.TSTRequestNo,
        staffID = x.StaffID,
        createdDate = x.CreatedDate,
        createdBy = x.CreatedBy,
        totalBeforeTax = Math.Round(x.Details.Sum(d => d.BeforeTax), 2),
        totalAfterTax = Math.Round(x.Details.Sum(d => d.AfterTax), 2),
        detailCount = x.Details.Count,
        details = includeDetails ? x.Details.Select(ProjectDetail).ToList() : null
    };

    private static object ProjectDetail(SerInvStockInDetail d) => new
    {
        stockInDetailIndex = d.Id,
        stockInID = d.StockInID,
        stockInNO = d.StockInNO,
        partID = d.PartID,
        partCode = d.PartCode,
        vieName = d.VieName,
        unit = d.Unit,
        quantity = d.Quantity,
        description = d.Description,
        stockOutOrderNo = d.StockOutOrderNo,
        dealerCode = d.DealerCode,
        planLocationID = d.PlanLocationID,
        planLocationName = d.PlanLocationName,
        planLocationCode = d.PlanLocationCode,
        actualLocationID = d.ActualLocationID,
        price = d.Price,
        vat = d.VAT,
        inStock = d.InStock,
        beforeTax = d.BeforeTax,
        afterTax = d.AfterTax,
        gcolcolor = d.GCOLCOLOR,
        logLUDateTime = d.LogLUDateTime,
        logLUBy = d.LogLUBy
    };
}
