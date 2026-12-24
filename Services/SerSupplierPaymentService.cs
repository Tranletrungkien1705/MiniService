using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerSupplierPaymentHeaderDto
{
    public string? SupplierPaymentNo { get; set; }
    public string? SupplierID { get; set; }
    public string? SupplierName { get; set; }
    public string? Address { get; set; }
    public string? DealerCode { get; set; }
    public DateTime? PaymentDTime { get; set; }
    public string? Description { get; set; }
    public string? PaymentBy { get; set; }
    public string? PaymentType { get; set; }
    public string? TSTRequestNo { get; set; }
    public string? OrderPartNo { get; set; }
}

public class SerSupplierPaymentDtlDto
{
    public int PartID { get; set; }
    public string? PartCode { get; set; }
    public string? VieName { get; set; }
    public string? Unit { get; set; }
    public int StockInID { get; set; }
    public string? StockInNo { get; set; }
    public decimal QtyPay { get; set; }
    public decimal? Price { get; set; }
    public decimal? VAT { get; set; }
    public string? LocationID { get; set; }
    public string? LocationCode { get; set; }
    public string? LocationName { get; set; }
}

public class SerSupplierPaymentRqDto
{
    public SerSupplierPaymentHeaderDto? Ser_SupplierPayment { get; set; }
    public List<SerSupplierPaymentDtlDto>? Lst_Ser_SupplierPaymentDtl { get; set; }
}

public interface ISerSupplierPaymentService
{
    Task<string> GetSeqAsync(string? dealerCode);
    Task<List<object>> GetMoreInforPartDLAsync(string? supplierId, string? partCode);
    Task<SerPagedData<object>> SearchAsync(string? supplierPaymentNo, string? supplierId, string? status, DateTime? createFrom, DateTime? createTo, int pageIndex, int pageSize, DateTime? paymentFrom = null, DateTime? paymentTo = null, string? partCode = null);
    Task<SerApiResult<object>> GetByNoAsync(string supplierPaymentNo);
    Task<SerApiResult<object>> CreateDLAsync(SerSupplierPaymentRqDto? rq, string actor);
    Task<SerApiResult<object>> UpdateDLAsync(SerSupplierPaymentRqDto? rq, string actor);
    Task<SerApiResult<object>> DeleteDLAsync(string supplierPaymentNo);
    Task<SerApiResult<object>> ApproveDLAsync(string supplierPaymentNo, string actor);
    Task<string> BuildExportCsvAsync(string? supplierPaymentNo, string? supplierId, string? status, DateTime? createFrom, DateTime? createTo, DateTime? paymentFrom = null, DateTime? paymentTo = null, string? partCode = null);
}

/// <summary>
/// Port 1:1 SerSupplierPaymentController.cs (12 actions) &amp; BizCarSv.Inventory.StockOut.cs — Ser_SupplierPayment + Ser_SupplierPaymentDtl.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerSupplierPaymentController.cs
/// </summary>
public class SerSupplierPaymentService(AppDbContext db) : ISerSupplierPaymentService
{
    public async Task<string> GetSeqAsync(string? dealerCode)
    {
        var dc = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim();
        var prefix = $"PTN-{dc}-{DateTime.Now:yyMMdd}-";
        var existing = await db.SerSupplierPayments.AsNoTracking()
            .Where(x => x.SupplierPaymentNo.StartsWith(prefix))
            .Select(x => x.SupplierPaymentNo)
            .ToListAsync();
        var max = 0;
        foreach (var no in existing)
            if (int.TryParse(no[prefix.Length..], out var n) && n > max) max = n;
        return $"{prefix}{max + 1:D3}";
    }

    public async Task<List<object>> GetMoreInforPartDLAsync(string? supplierId, string? partCode)
    {
        var q = from d in db.SerInvStockInDetails.AsNoTracking()
                join si in db.SerInvStockIns.AsNoTracking() on d.StockInID equals si.Id
                join p in db.Parts.AsNoTracking() on d.PartID equals p.Id
                where si.Status == SerInvStockInStatusCode.Finished
                select new { d, si, p };
        if (!string.IsNullOrWhiteSpace(supplierId)) { var sid = supplierId.Trim(); q = q.Where(x => x.si.SupplierID == sid); }
        if (!string.IsNullOrWhiteSpace(partCode)) { var pc = partCode.Trim(); q = q.Where(x => x.d.PartCode == pc); }

        var rows = await q.OrderByDescending(x => x.si.Id).AsNoTracking().ToListAsync();
        return rows.Select(x => (object)new
        {
            x.d.PartID,
            x.d.PartCode,
            x.d.VieName,
            x.d.Unit,
            x.d.StockInID,
            stockInNo = x.si.StockInNo,
            x.si.SupplierID,
            stockInQty = x.d.Quantity,
            qtyInventory = x.p.InStockQuantity,
            x.d.Price,
            x.d.VAT,
            locationID = x.d.ActualLocationID ?? x.d.PlanLocationID,
            locationCode = x.d.PlanLocationCode,
            locationName = x.d.PlanLocationName
        }).ToList();
    }

    private IQueryable<SerSupplierPayment> BuildQuery(string? supplierPaymentNo, string? supplierId, string? status, DateTime? createFrom, DateTime? createTo, DateTime? paymentFrom = null, DateTime? paymentTo = null, string? partCode = null)
    {
        var q = db.SerSupplierPayments.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(supplierPaymentNo)) { var no = $"%{supplierPaymentNo.Trim()}%"; q = q.Where(x => EF.Functions.Like(x.SupplierPaymentNo, no)); }
        if (!string.IsNullOrWhiteSpace(supplierId)) { var sid = supplierId.Trim(); q = q.Where(x => x.SupplierID == sid); }
        if (!string.IsNullOrWhiteSpace(status)) { var st = status.Trim(); q = q.Where(x => x.SupplierPaymentStatus == st); }
        if (createFrom.HasValue) q = q.Where(x => x.CreateDTime >= createFrom.Value.Date);
        if (createTo.HasValue) q = q.Where(x => x.CreateDTime < createTo.Value.Date.AddDays(1));
        if (paymentFrom.HasValue) q = q.Where(x => x.PaymentDTime >= paymentFrom.Value.Date);
        if (paymentTo.HasValue) q = q.Where(x => x.PaymentDTime < paymentTo.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pc = $"%{partCode.Trim()}%";
            q = q.Where(x => x.Details.Any(d => EF.Functions.Like(d.PartCode ?? "", pc)));
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? supplierPaymentNo, string? supplierId, string? status, DateTime? createFrom, DateTime? createTo, int pageIndex, int pageSize, DateTime? paymentFrom = null, DateTime? paymentTo = null, string? partCode = null)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(supplierPaymentNo, supplierId, status, createFrom, createTo, paymentFrom, paymentTo, partCode);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.Id).Include(x => x.Details)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var dataList = items.Select(p => (object)new
        {
            p.Id,
            p.SupplierPaymentNo,
            p.SupplierID,
            p.SupplierName,
            p.Address,
            p.DealerCode,
            p.CreateDTime,
            p.PaymentDTime,
            p.SupplierPaymentStatus,
            supplierPaymentStatusName = p.SupplierPaymentStatusName,
            p.Description,
            p.CreateBy,
            p.LogLUBy,
            p.LogLUDTime,
            p.ApprDTime,
            p.ApprBy,
            p.PaymentBy,
            p.PaymentType,
            p.TSTRequestNo,
            p.OrderPartNo,
            totalAmount = p.Details.Sum(d => d.PriceAfterVAT),
            detailCount = p.Details.Count
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(dataList, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByNoAsync(string supplierPaymentNo)
    {
        if (string.IsNullOrWhiteSpace(supplierPaymentNo))
            return new(false, 400, "ErrCarSv.Ser_SupplierPayment_Get", "SupplierPaymentNo không được trống.", null);

        var no = supplierPaymentNo.Trim();
        var p = await db.SerSupplierPayments.AsNoTracking().Include(x => x.Details).FirstOrDefaultAsync(x => x.SupplierPaymentNo == no);
        if (p == null)
            return new(false, 404, "ErrCarSv.Ser_SupplierPayment_CheckDB_SupplierPaymentNotFound", $"Không tìm thấy phiếu xuất trả NCC '{no}'.", null);

        return new(true, 200, "0", "OK", new
        {
            Ser_SupplierPayment = new
            {
                p.Id, p.SupplierPaymentNo, p.SupplierID, p.SupplierName, p.Address, p.DealerCode,
                p.CreateDTime, p.PaymentDTime, p.SupplierPaymentStatus, p.SupplierPaymentStatusName,
                p.Description, p.CreateBy, p.LogLUBy, p.LogLUDTime, p.ApprDTime, p.ApprBy,
                p.PaymentBy, p.PaymentType, p.TSTRequestNo, p.OrderPartNo
            },
            Lst_Ser_SupplierPaymentDtl = p.Details.Select(d => new
            {
                d.Id, d.SupplierPaymentId, d.SupplierPaymentNo,
                d.PartID, d.PartCode, d.VieName, d.Unit,
                d.StockInID, d.StockInNo, d.QtyPay, d.Price, d.VAT, d.PriceAfterVAT,
                d.QtyInventory, d.LocationID, d.LocationCode, d.LocationName,
                d.SupplierPaymentDtlStatus, d.LogLUDTime, d.LogLUBy
            }).ToList()
        });
    }

    private async Task<(SerApiResult<object>? err, List<SerSupplierPaymentDtl> built)> ValidateAndBuildDetailsAsync(
        string paymentNo, string supplierId, List<SerSupplierPaymentDtlDto>? dtls, string actor, string? excludePaymentNo = null)
    {
        if (dtls == null || dtls.Count == 0)
            return (new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save_Input_Ser_SupplierPaymentDtlTblNotFound", "Chi tiết phiếu xuất trả NCC không được trống.", null), []);

        var built = new List<SerSupplierPaymentDtl>();
        var batchStockInQty = new Dictionary<(int StockInId, int PartId), decimal>();
        var now = DateTime.Now;
        foreach (var d in dtls)
        {
            if (d.QtyPay <= 0)
                return (new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save", "Số lượng trả phải > 0.", null), []);

            var part = await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == d.PartID);
            if (part == null)
                return (new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save", $"Không tìm thấy phụ tùng PartID={d.PartID}.", null), []);

            if (d.Price is < 0 or > PartStock.MaxPrice || d.VAT is < 0 or > 100)
                return (new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save_InvalidPrice", $"Giá trả của {part.Code} phải từ 0 trở lên và VAT từ 0 đến 100.", null), []);

            var stock = PartStock.Qty(part);
            if (d.QtyPay > stock)
                return (new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save_Input_QtyInventoryNotEnough",
                    $"Tồn kho phụ tùng {part.Code} ({stock:0.##}) không đủ để trả {d.QtyPay}.", null), []);

            var stockIn = await db.SerInvStockIns.AsNoTracking().Include(s => s.Details)
                .FirstOrDefaultAsync(s => s.Id == d.StockInID || (!string.IsNullOrEmpty(d.StockInNo) && s.StockInNo == d.StockInNo));
            if (stockIn == null)
                return (new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save_StockInNotFound", $"Chọn phiếu nhập gốc của phụ tùng {part.Code} cần trả.", null), []);
            if (stockIn.Status != SerInvStockInStatusCode.Finished)
                return (new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save_StockInNotFinished", $"Phiếu nhập {stockIn.StockInNo} chưa kết thúc nên chưa trả hàng được.", null), []);
            if (stockIn.SupplierID != supplierId)
                return (new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save_SupplierNotMatched", $"Phiếu nhập {stockIn.StockInNo} không phải của nhà cung cấp này.", null), []);
            var siDtl = stockIn.Details.FirstOrDefault(x => x.PartID == d.PartID);
            if (siDtl == null)
                return (new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save_PartNotInStockIn", $"Phiếu nhập {stockIn.StockInNo} không có phụ tùng {part.Code}.", null), []);

            var key = (stockIn.Id, d.PartID);
            var batchPrev = batchStockInQty.GetValueOrDefault(key, 0m);
            var alreadyPaid = (await db.SerSupplierPaymentDtls.AsNoTracking()
                .Where(x => x.StockInID == stockIn.Id && x.PartID == d.PartID && (excludePaymentNo == null || x.SupplierPaymentNo != excludePaymentNo))
                .Select(x => x.QtyPay)
                .ToListAsync()).Sum();
            if (alreadyPaid + batchPrev + d.QtyPay > siDtl.Quantity)
                return (new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save_Input_QtyPayNotEnough",
                    $"Tổng SL xuất trả ({alreadyPaid + batchPrev + d.QtyPay}) vượt quá SL phiếu nhập {stockIn.StockInNo} ({siDtl.Quantity}).", null), []);
            batchStockInQty[key] = batchPrev + d.QtyPay;

            var price = d.Price ?? siDtl.Price;
            var vat = d.VAT ?? siDtl.VAT;
            var afterVat = Math.Round(d.QtyPay * price * (1 + vat / 100m), 2);
            built.Add(new SerSupplierPaymentDtl
            {
                SupplierPaymentNo = paymentNo,
                PartID = part.Id,
                PartCode = d.PartCode ?? part.Code,
                VieName = d.VieName ?? part.Name,
                Unit = d.Unit ?? part.Unit,
                StockInID = stockIn.Id,
                StockInNo = stockIn.StockInNo,
                QtyPay = d.QtyPay,
                Price = price,
                VAT = vat,
                PriceAfterVAT = afterVat,
                QtyInventory = stock,
                LocationID = d.LocationID ?? part.LocationId,
                LocationCode = d.LocationCode ?? part.LocationCode,
                LocationName = d.LocationName,
                SupplierPaymentDtlStatus = "P",
                LogLUDTime = now,
                LogLUBy = actor
            });
        }
        return (null, built);
    }

    public Task<SerApiResult<object>> CreateDLAsync(SerSupplierPaymentRqDto? rq, string actor) => StockTx.RunAsync(db, () => CreateDLCoreAsync(rq, actor), r => r.Ok);

    private async Task<SerApiResult<object>> CreateDLCoreAsync(SerSupplierPaymentRqDto? rq, string actor)
    {
        if (rq?.Ser_SupplierPayment == null || string.IsNullOrWhiteSpace(rq.Ser_SupplierPayment.SupplierID))
            return new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save", "Thiếu thông tin nhà cung cấp.", null);

        var h = rq.Ser_SupplierPayment;
        var sup = await db.SerMstSuppliers.AsNoTracking().FirstOrDefaultAsync(s => s.SupplierID == h.SupplierID.Trim());
        if (sup == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_Supplier_NotFound", $"Không tìm thấy nhà cung cấp '{h.SupplierID}'.", null);

        var dealerCode = string.IsNullOrWhiteSpace(h.DealerCode) ? "VNN054" : h.DealerCode.Trim();
        var no = string.IsNullOrWhiteSpace(h.SupplierPaymentNo) ? await GetSeqAsync(dealerCode) : h.SupplierPaymentNo.Trim();
        if (await db.SerSupplierPayments.AnyAsync(x => x.SupplierPaymentNo == no))
            return new(false, 400, "ErrCarSv.Ser_SupplierPayment_CheckDB_SupplierPaymentExist", $"Số phiếu '{no}' đã tồn tại.", null);

        var (err, built) = await ValidateAndBuildDetailsAsync(no, sup.SupplierID, rq.Lst_Ser_SupplierPaymentDtl, actor);
        if (err != null) return err;

        var now = DateTime.Now;
        var entity = new SerSupplierPayment
        {
            SupplierPaymentNo = no,
            SupplierID = sup.SupplierID,
            SupplierName = h.SupplierName ?? sup.SupplierName,
            Address = h.Address ?? sup.Address,
            DealerCode = dealerCode,
            CreateDTime = now,
            PaymentDTime = h.PaymentDTime,
            SupplierPaymentStatus = "P",
            Description = h.Description,
            CreateBy = actor,
            LogLUBy = actor,
            LogLUDTime = now,
            PaymentBy = h.PaymentBy,
            PaymentType = string.IsNullOrWhiteSpace(h.PaymentType) ? "RETURN" : h.PaymentType.Trim(),
            TSTRequestNo = h.TSTRequestNo,
            OrderPartNo = h.OrderPartNo,
            Details = built
        };

        db.SerSupplierPayments.Add(entity);
        await db.SaveChangesAsync();
        return await GetByNoAsync(entity.SupplierPaymentNo);
    }

    public Task<SerApiResult<object>> UpdateDLAsync(SerSupplierPaymentRqDto? rq, string actor) => StockTx.RunAsync(db, () => UpdateDLCoreAsync(rq, actor), r => r.Ok);

    private async Task<SerApiResult<object>> UpdateDLCoreAsync(SerSupplierPaymentRqDto? rq, string actor)
    {
        if (rq?.Ser_SupplierPayment == null || string.IsNullOrWhiteSpace(rq.Ser_SupplierPayment.SupplierPaymentNo))
            return new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save", "SupplierPaymentNo không được trống.", null);

        var no = rq.Ser_SupplierPayment.SupplierPaymentNo.Trim();
        var entity = await db.SerSupplierPayments.Include(x => x.Details).FirstOrDefaultAsync(x => x.SupplierPaymentNo == no);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_SupplierPayment_CheckDB_SupplierPaymentNotFound", $"Không tìm thấy phiếu '{no}'.", null);
        if (entity.SupplierPaymentStatus != "P")
            return new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save_InvalidSupplierPaymentStatus",
                $"Phiếu '{no}' ở trạng thái '{entity.SupplierPaymentStatus}', chỉ được sửa khi ở trạng thái 'P'.", null);

        var h = rq.Ser_SupplierPayment;
        // Partial PUT anti-wipe
        if (h.SupplierID != null)
        {
            var sup = await db.SerMstSuppliers.AsNoTracking().FirstOrDefaultAsync(s => s.SupplierID == h.SupplierID.Trim());
            if (sup == null)
                return new(false, 404, "ErrCarSv.Ser_Mst_Supplier_NotFound", $"Không tìm thấy nhà cung cấp '{h.SupplierID}'.", null);
            entity.SupplierID = sup.SupplierID;
            entity.SupplierName = h.SupplierName ?? sup.SupplierName;
            entity.Address = h.Address ?? sup.Address;
        }
        else
        {
            if (h.SupplierName != null) entity.SupplierName = h.SupplierName;
            if (h.Address != null) entity.Address = h.Address;
        }
        if (h.DealerCode != null) entity.DealerCode = h.DealerCode.Trim();
        if (h.PaymentDTime.HasValue) entity.PaymentDTime = h.PaymentDTime;
        if (h.Description != null) entity.Description = h.Description;
        if (h.PaymentBy != null) entity.PaymentBy = h.PaymentBy;
        if (h.PaymentType != null) entity.PaymentType = h.PaymentType;
        if (h.TSTRequestNo != null) entity.TSTRequestNo = h.TSTRequestNo;
        if (h.OrderPartNo != null) entity.OrderPartNo = h.OrderPartNo;
        entity.LogLUBy = actor;
        entity.LogLUDTime = DateTime.Now;

        if (rq.Lst_Ser_SupplierPaymentDtl != null)
        {
            var (err, built) = await ValidateAndBuildDetailsAsync(no, entity.SupplierID, rq.Lst_Ser_SupplierPaymentDtl, actor, no);
            if (err != null) return err;
            db.SerSupplierPaymentDtls.RemoveRange(entity.Details);
            foreach (var d in built)
            {
                d.SupplierPaymentId = entity.Id;
                entity.Details.Add(d);
            }
        }

        await db.SaveChangesAsync();
        return await GetByNoAsync(entity.SupplierPaymentNo);
    }

    public Task<SerApiResult<object>> DeleteDLAsync(string supplierPaymentNo) => StockTx.RunAsync(db, () => DeleteDLCoreAsync(supplierPaymentNo), r => r.Ok);

    private async Task<SerApiResult<object>> DeleteDLCoreAsync(string supplierPaymentNo)
    {
        if (string.IsNullOrWhiteSpace(supplierPaymentNo))
            return new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save", "SupplierPaymentNo không được trống.", null);

        var no = supplierPaymentNo.Trim();
        var entity = await db.SerSupplierPayments.Include(x => x.Details).FirstOrDefaultAsync(x => x.SupplierPaymentNo == no);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_SupplierPayment_CheckDB_SupplierPaymentNotFound", $"Không tìm thấy phiếu '{no}'.", null);
        if (entity.SupplierPaymentStatus != "P")
            return new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save_InvalidSupplierPaymentStatus",
                $"Phiếu '{no}' đã duyệt, không thể xóa.", null);

        db.SerSupplierPaymentDtls.RemoveRange(entity.Details);
        db.SerSupplierPayments.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", $"Đã xóa phiếu {no}.", new { supplierPaymentNo = no });
    }

    public Task<SerApiResult<object>> ApproveDLAsync(string supplierPaymentNo, string actor) => StockTx.RunAsync(db, () => ApproveDLCoreAsync(supplierPaymentNo, actor), r => r.Ok);

    private async Task<SerApiResult<object>> ApproveDLCoreAsync(string supplierPaymentNo, string actor)
    {
        if (string.IsNullOrWhiteSpace(supplierPaymentNo))
            return new(false, 400, "ErrCarSv.Ser_SupplierPayment_Appr", "SupplierPaymentNo không được trống.", null);

        var no = supplierPaymentNo.Trim();
        await db.SerSupplierPayments.Where(x => x.SupplierPaymentNo == no).ExecuteUpdateAsync(s => s.SetProperty(x => x.LogLUBy, x => x.LogLUBy));
        var entity = await db.SerSupplierPayments.Include(x => x.Details).FirstOrDefaultAsync(x => x.SupplierPaymentNo == no);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_SupplierPayment_CheckDB_SupplierPaymentNotFound", $"Không tìm thấy phiếu '{no}'.", null);
        if (entity.SupplierPaymentStatus != "P")
            return new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save_InvalidSupplierPaymentStatus",
                $"Phiếu '{no}' ở trạng thái '{entity.SupplierPaymentStatus}', chỉ được duyệt khi ở trạng thái 'P'.", null);

        var cutTotal = 0m;
        foreach (var d in entity.Details.OrderBy(d => d.PartID))
        {
            var part = await db.Parts.FirstOrDefaultAsync(p => p.Id == d.PartID);
            if (part == null || PartStock.Qty(part) < d.QtyPay)
                return new(false, 400, "ErrCarSv.Ser_SupplierPayment_Save_Input_QtyInventoryNotEnough",
                    $"Tồn kho phụ tùng {d.PartCode} không đủ để duyệt xuất trả {d.QtyPay}.", null);
            PartStock.Move(db, part, -d.QtyPay, StockMoveKind.Return, no, actor, note: "Trả nhà cung cấp");

            // Trả hàng thì bớt nợ của đúng phiếu nhập, không xuống dưới số đã trả tiền.
            var debt = await db.SerCusDebits.FirstOrDefaultAsync(x => x.StockInID == d.StockInID && x.DebitType == "3");
            if (debt != null)
            {
                var paid = (await db.SerPaymentDetails.AsNoTracking().Where(x => x.CusDebitID == debt.Id).Select(x => x.PaymentDetailAmount).ToListAsync()).Sum();
                var cut = Math.Min(d.PriceAfterVAT, Math.Max(0m, debt.DebitAmount - paid));
                debt.DebitAmount -= cut;
                cutTotal += cut;
                debt.Note = $"{debt.Note} [Trả hàng {no}: giảm nợ {cut:0.##}]".Trim();
                debt.LogLUDateTime = DateTime.Now;
                debt.LogLUBy = actor;
            }
            d.SupplierPaymentDtlStatus = "A";
            d.LogLUDTime = DateTime.Now;
            d.LogLUBy = actor;
        }

        var now = DateTime.Now;
        entity.SupplierPaymentStatus = "A";
        entity.ApprDTime = now;
        entity.ApprBy = actor;
        entity.PaymentDTime ??= now;
        entity.PaymentBy ??= actor;
        entity.LogLUDTime = now;
        entity.LogLUBy = actor;

        // Phần chưa trừ được vào phiếu nhập (chưa ghi nợ hoặc đã trả tiền): nhà cung cấp nợ lại, ghi một dòng nợ âm.
        var supId = await db.SerMstSuppliers.Where(x => x.SupplierID == entity.SupplierID).Select(x => (int?)x.Id).FirstOrDefaultAsync();
        var back = Math.Round(entity.Details.Sum(d => d.PriceAfterVAT) - cutTotal, 0, MidpointRounding.AwayFromZero);
        if (back > 0)
            db.SerCusDebits.Add(new SerCusDebit
            {
                DealerCode = entity.DealerCode, SupplierID = supId, SupplierIDCode = entity.SupplierID, DebitType = "3",
                DebitAmount = -back, DebitDate = now, StockInNo = entity.SupplierPaymentNo,
                Note = $"Trả hàng nhà cung cấp theo phiếu {entity.SupplierPaymentNo}", CreatedDate = now, CreatedBy = actor
            });

        await db.SaveChangesAsync();
        return await GetByNoAsync(entity.SupplierPaymentNo);
    }

    public async Task<string> BuildExportCsvAsync(string? supplierPaymentNo, string? supplierId, string? status, DateTime? createFrom, DateTime? createTo, DateTime? paymentFrom = null, DateTime? paymentTo = null, string? partCode = null)
    {
        var list = await BuildQuery(supplierPaymentNo, supplierId, status, createFrom, createTo, paymentFrom, paymentTo, partCode).OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("SupplierPaymentNo,SupplierID,SupplierName,CreateDTime,PaymentDTime,SupplierPaymentStatusName,Description,CreateBy,LogLUBy");
        foreach (var p in list)
            sb.AppendLine($"{Csv(p.SupplierPaymentNo)},{Csv(p.SupplierID)},{Csv(p.SupplierName)},{p.CreateDTime:yyyy-MM-dd HH:mm},{p.PaymentDTime:yyyy-MM-dd HH:mm},{Csv(p.SupplierPaymentStatusName)},{Csv(p.Description)},{Csv(p.CreateBy)},{Csv(p.LogLUBy)}");
        return sb.ToString();
    }

    private static string Csv(string? v) => $"\"{(v ?? "").Replace("\"", "\"\"")}\"";
}
