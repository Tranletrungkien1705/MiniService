using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerOrderPartHeaderDto
{
    public string? OrderPartNo { get; set; }
    public string? DealerCode { get; set; }
    public string? SupplierID { get; set; }
    public string? PartGroupID { get; set; }
    public string? DeliveryFormCode { get; set; }
    public string? DeliveryLocationCode { get; set; }
    public DateTime? EstimatedDeliverDate { get; set; }
    public DateTime? RequestSuppierDate { get; set; }
    public DateTime? ResponseSuppierDate { get; set; }
    public string? OrderSuppierNo { get; set; }
    public string? VIN { get; set; }
    public string? Remark { get; set; }
    public string? FlagTST { get; set; }
    public string? TSTID { get; set; }
}

public class SerOrderPartDtlDto
{
    public string? OrderPartNo { get; set; }
    public int PartID { get; set; }
    public decimal? QtyOrd { get; set; }
    public decimal? QtyAppr { get; set; }
    public decimal? Price { get; set; }
    public decimal? UPBeforeDc { get; set; }
    public decimal? DiscountRate { get; set; }
    public decimal? VAT { get; set; }
    public string? Remark { get; set; }
}

public class SerOrderPartRqDto
{
    public SerOrderPartHeaderDto? Ser_Order_Part { get; set; }
    public List<SerOrderPartDtlDto>? Lst_Ser_Order_PartDtl { get; set; }
}

public interface ISerOrderPartService
{
    Task<string> GetSeqAsync(string? dealerCode);
    Task<SerApiResult<SerPagedData<object>>> SearchAsync(
        string? orderPartNo, string? orderSuppierNo,
        DateTime? createDTimeFrom, DateTime? createDTimeTo,
        string? supplierId, string? orderPartStatus, string? supplierStatus,
        string? partCode, string? dealerCode, bool scopeDealer,
        int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByOrderPartNoAsync(string orderPartNo);
    Task<SerApiResult<object>> CreateAsync(SerOrderPartRqDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerOrderPartRqDto? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(string orderPartNo, bool requireDetailCheck = false, int detailCount = 0);
    Task<SerApiResult<object>> ApproveTstAsync(string orderPartNo, string? remark, string actor);
    Task<SerApiResult<object>> ApproveAsync(SerOrderPartRqDto? rq, string actor);
    Task<SerApiResult<object>> CreateStockInAsync(SerOrderPartRqDto? rq);
    Task<SerApiResult<string>> BuildExportCsvAsync(
        string? orderPartNo, string? orderSuppierNo,
        DateTime? createDTimeFrom, DateTime? createDTimeTo,
        string? supplierId, string? orderPartStatus, string? supplierStatus,
        string? partCode, string? dealerCode, bool scopeDealer);
}

/// <summary>
/// Port 1:1 SerOrderPartController.cs (14 actions) &amp; BizCarSv.A.02.OrderPart.cs — Ser_Order_Part &amp; Ser_Order_PartDtl.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerOrderPartController.cs
/// </summary>
public class SerOrderPartService(AppDbContext db) : ISerOrderPartService
{
    private static readonly DateTime MinDate = new(2017, 1, 1);

    private static SerApiResult<object> Fail(int status, string errCode, string msg)
        => new(false, status, errCode, msg, null);

    private static SerApiResult<object> Ok(object data, string? msg = null)
        => new(true, 200, "0", msg, data);

    private static decimal RoundMoney(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

    private static string EscCsv(string? v)
    {
        var s = v ?? "";
        return (s.Contains(',') || s.Contains('"') || s.Contains('\n'))
            ? "\"" + s.Replace("\"", "\"\"") + "\""
            : s;
    }

    private static string DeliveryFormName(string code) => code switch
    {
        "1" => "Đặt hàng thường",
        "2" => "Đặt hàng bảo hành",
        "3" => "Đặt hàng khẩn",
        _ => code
    };

    private static string DeliveryLocationName(string code) => code switch
    {
        "DL01" or "KHO01" => "Kho đại lý VNN054",
        _ => code
    };

    public async Task<string> GetSeqAsync(string? dealerCode)
    {
        var dl = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim();
        var prefix = $"DH-{dl}-{DateTime.Now:yyMMdd}-";
        var existing = await db.SerOrderParts.AsNoTracking()
            .Where(x => x.OrderPartNo.StartsWith(prefix))
            .Select(x => x.OrderPartNo)
            .ToListAsync();
        var maxIdx = 0;
        foreach (var no in existing)
        {
            var tail = no[prefix.Length..];
            if (int.TryParse(tail, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n > maxIdx)
                maxIdx = n;
        }
        return $"{prefix}{maxIdx + 1:D3}";
    }

    private async Task<object> ProjectOrderAsync(SerOrderPart o, bool includeDetails = true)
    {
        var sup = await db.SerMstSuppliers.AsNoTracking().FirstOrDefaultAsync(s => s.SupplierID == o.SupplierID);
        var pt = await db.SerMstPartTypes.AsNoTracking().FirstOrDefaultAsync(p => p.PartTypeID == o.PartGroupID);

        var header = new
        {
            id = o.Id,
            orderPartNo = o.OrderPartNo,
            orderPartType = o.OrderPartType,
            flagTST = o.FlagTST,
            dealerCode = o.DealerCode,
            supplierID = o.SupplierID,
            msp_SupplierCode = sup?.SupplierCode ?? o.SupplierID,
            msp_SupplierName = sup?.SupplierName ?? o.SupplierID,
            partGroupID = o.PartGroupID,
            smpt_TypeName = pt?.TypeName ?? o.PartGroupID,
            deliveryFormCode = o.DeliveryFormCode,
            deliveryFormName = DeliveryFormName(o.DeliveryFormCode),
            mdf_DeliveryFormName = DeliveryFormName(o.DeliveryFormCode),
            deliveryLocationCode = o.DeliveryLocationCode,
            deliveryLocationName = DeliveryLocationName(o.DeliveryLocationCode),
            estimatedDeliverDate = o.EstimatedDeliverDate,
            requestSuppierDate = o.RequestSuppierDate,
            responseSuppierDate = o.ResponseSuppierDate,
            orderSuppierNo = o.OrderSuppierNo,
            totalValOrderBeforeDc = o.TotalValOrderBeforeDc,
            totalValOrderAfterDc = o.TotalValOrderAfterDc,
            totalValOrderAfterVAT = o.TotalValOrderAfterVAT,
            tstId = o.TSTID,
            vin = o.VIN,
            supplierLUDTime = o.SupplierLUDTime,
            createdDate = o.CreateDTime.ToString("yyyy-MM-dd"),
            createDTime = o.CreateDTime,
            createBy = o.CreateBy,
            luDTime = o.LUDTime,
            luBy = o.LUBy,
            apprDTime = o.ApprDTime,
            apprBy = o.ApprBy,
            finishDTime = o.FinishDTime,
            finishBy = o.FinishBy,
            orderPartStatus = o.OrderPartStatus,
            orderPartStatusName = o.OrderPartStatus == SerOrderPartStatusCode.Finished && o.Details.Any(d => d.TotalQuantityIn < d.QtyAppr)
                ? (o.Details.Any(d => d.TotalQuantityIn > 0) ? "Đã duyệt, nhập một phần" : "Đã duyệt, chờ nhập kho")
                : SerOrderPartStatusCode.ToTextVi(o.OrderPartStatus),
            supplierStatus = o.SupplierStatus,
            supplierStatusName = SerOrderPartSupplierStatusCode.ToTextVi(o.SupplierStatus),
            remark = o.Remark,
            logLUDateTime = o.LogLUDateTime,
            logLUBy = o.LogLUBy
        };

        if (!includeDetails) return header;

        var partIds = o.Details.Select(d => d.PartId).Distinct().ToList();
        var parts = await db.Parts.AsNoTracking().Where(p => partIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);

        var details = o.Details.OrderBy(d => d.Id).Select(d =>
        {
            parts.TryGetValue(d.PartId, out var p);
            var exRate = d.ExchangeRate <= 0 ? 1m : d.ExchangeRate;
            var totalInEx = o.OrderPartType == "TST" ? RoundMoney(d.TotalQuantityIn / exRate) : d.TotalQuantityIn;
            var totalRemain = Math.Max(0m, d.QtyAppr - totalInEx);
            var totalRemainEx = o.OrderPartType == "TST" ? RoundMoney(totalRemain * exRate) : totalRemain;
            return new
            {
                id = d.Id,
                orderPartNo = d.OrderPartNo,
                partID = d.PartId,
                part_PartCode = p?.Code ?? "",
                part_VieName = p?.Name ?? "",
                part_Unit = p?.Unit ?? "",
                part_MinQuantity = p?.MinQuantity ?? 0m,
                qtyOrd = d.QtyOrd,
                qtyAppr = d.QtyAppr,
                price = d.Price,
                upBeforeDc = d.UPBeforeDc,
                tpBeforeDc = d.TPBeforeDc,
                discountRate = d.DiscountRate,
                upAfterDc = d.UPAfterDc,
                tpAfterDc = d.TPAfterDc,
                vat = d.VAT,
                valVAT = d.ValVAT,
                tpAfterVAT = d.TPAfterVAT,
                orderPartStatusDtl = d.OrderPartStatusDtl,
                remark = d.Remark,
                orderSuppierNo = d.OrderSuppierNo,
                tstId = d.TSTID,
                totalQuantityIn = d.TotalQuantityIn,
                totalQuantityInExchangeRate = totalInEx,
                totalQuantityRemain = totalRemain,
                totalQuantityRemainExchangeRate = totalRemainEx,
                stockInDateLastest = d.StockInDateLastest,
                logLUDateTime = d.LogLUDateTime,
                logLUBy = d.LogLUBy
            };
        }).ToList();

        return new
        {
            header,
            lst_Ser_Order_Part = new[] { header },
            lst_Ser_Order_PartDtl = details
        };
    }

    private static void ComputeDetailLine(SerOrderPartDtl line, decimal qtyBasis)
    {
        line.TPBeforeDc = RoundMoney(line.UPBeforeDc * qtyBasis);
        line.UPAfterDc = RoundMoney(line.UPBeforeDc * (1m - line.DiscountRate / 100m));
        line.TPAfterDc = RoundMoney(qtyBasis * line.UPAfterDc);
        line.ValVAT = RoundMoney(line.TPAfterDc * (line.VAT / 100m));
        line.TPAfterVAT = RoundMoney(line.TPAfterDc + line.ValVAT);
    }

    private static void RecalculateHeaderTotals(SerOrderPart order)
    {
        order.TotalValOrderBeforeDc = RoundMoney(order.Details.Sum(d => d.TPBeforeDc));
        order.TotalValOrderAfterDc = RoundMoney(order.Details.Sum(d => d.TPAfterDc));
        order.TotalValOrderAfterVAT = RoundMoney(order.Details.Sum(d => d.TPAfterVAT));
    }

    public async Task<SerApiResult<SerPagedData<object>>> SearchAsync(
        string? orderPartNo, string? orderSuppierNo,
        DateTime? createDTimeFrom, DateTime? createDTimeTo,
        string? supplierId, string? orderPartStatus, string? supplierStatus,
        string? partCode, string? dealerCode, bool scopeDealer,
        int pageIndex, int pageSize)
    {
        if (createDTimeFrom.HasValue && (createDTimeFrom.Value < MinDate || createDTimeFrom.Value > DateTime.Today.AddYears(10)))
            return new(false, 400, "ErridNCarService.SerOrderPart_SearchDL_CreateDTimeFrom_IsOutOfRange", "Ngày tạo từ nằm ngoài phạm vi cho phép.", null);
        if (createDTimeTo.HasValue && (createDTimeTo.Value < MinDate || createDTimeTo.Value > DateTime.Today.AddYears(10)))
            return new(false, 400, "ErridNCarService.SerOrderPart_SearchDL_CreateDTimeTo_IsOutOfRange", "Ngày tạo đến nằm ngoài phạm vi cho phép.", null);
        if (createDTimeFrom.HasValue && createDTimeTo.HasValue && createDTimeFrom.Value.Date > createDTimeTo.Value.Date)
            return new(false, 400, "ErridNCarService.SerOrderPart_SearchDL_InvalidCreateDTimeFromOrCreateDTimeTo", "Ngày tạo đến phải lớn hơn hoặc bằng ngày tạo từ.", null);

        if (pageIndex < 0) pageIndex = 0;
        if (pageSize <= 0) pageSize = 10;

        var q = db.SerOrderParts.AsNoTracking().Include(x => x.Details).AsQueryable();

        var effectiveDealer = !string.IsNullOrWhiteSpace(dealerCode) ? dealerCode.Trim() : (scopeDealer ? "VNN054" : null);
        if (!string.IsNullOrWhiteSpace(effectiveDealer))
            q = q.Where(x => x.DealerCode == effectiveDealer);

        if (!string.IsNullOrWhiteSpace(orderPartNo))
        {
            var pat = $"%{orderPartNo.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.OrderPartNo, pat));
        }
        if (!string.IsNullOrWhiteSpace(orderSuppierNo))
        {
            var pat = $"%{orderSuppierNo.Trim()}%";
            q = q.Where(x => x.OrderSuppierNo != null && EF.Functions.Like(x.OrderSuppierNo, pat));
        }
        if (createDTimeFrom.HasValue)
        {
            var from = createDTimeFrom.Value.Date;
            q = q.Where(x => x.CreateDTime >= from);
        }
        if (createDTimeTo.HasValue)
        {
            var to = createDTimeTo.Value.Date.AddDays(1).AddSeconds(-1);
            q = q.Where(x => x.CreateDTime <= to);
        }
        if (!string.IsNullOrWhiteSpace(supplierId))
        {
            var sup = supplierId.Trim();
            q = q.Where(x => x.SupplierID == sup);
        }
        if (!string.IsNullOrWhiteSpace(orderPartStatus))
        {
            var st = orderPartStatus.Trim();
            q = q.Where(x => x.OrderPartStatus == st);
        }
        if (!string.IsNullOrWhiteSpace(supplierStatus))
        {
            var sst = supplierStatus.Trim();
            q = q.Where(x => x.SupplierStatus == sst);
        }
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var codes = partCode.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(c => c.ToUpperInvariant()).ToList();
            if (codes.Count > 0)
            {
                var partIds = await db.Parts.AsNoTracking()
                    .Where(p => codes.Contains(p.Code.ToUpper()))
                    .Select(p => p.Id).ToListAsync();
                q = q.Where(x => x.Details.Any(d => partIds.Contains(d.PartId)));
            }
        }

        var count = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.CreateDTime).ThenBy(x => x.OrderPartNo)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var projected = new List<object>(items.Count);
        foreach (var o in items)
            projected.Add(await ProjectOrderAsync(o, includeDetails: false));

        var pageCount = count == 0 ? 0 : (count % pageSize == 0 ? count / pageSize : count / pageSize + 1);
        return new(true, 200, "0", null, new SerPagedData<object>(projected, pageIndex, pageSize, count, pageCount));
    }

    public async Task<SerApiResult<object>> GetByOrderPartNoAsync(string orderPartNo)
    {
        if (string.IsNullOrWhiteSpace(orderPartNo))
            return Fail(400, "ErridNCarService.Ser_Order_Part_CheckDB_Order_PartNotFound", "Số đơn hàng không được để trống.");

        var no = orderPartNo.Trim();
        var order = await db.SerOrderParts.AsNoTracking().Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.OrderPartNo == no);
        if (order == null)
            return Fail(404, "ErridNCarService.Ser_Order_Part_CheckDB_Order_PartNotFound", $"Không tìm thấy đơn đặt hàng {no}.");

        return Ok(await ProjectOrderAsync(order, includeDetails: true));
    }

    private static SerApiResult<object>? CheckMoney(SerOrderPartDtlDto d)
        => d.Price is < 0 or > PartStock.MaxPrice || d.UPBeforeDc is < 0 or > PartStock.MaxPrice || d.VAT is < 0 or > 100 || d.DiscountRate is < 0 or > 100
            || d.QtyOrd > PartStock.MaxQty
            ? Fail(400, "ErridNCarService.Ser_Order_Part_Save_Input_InvalidPrice", "Số lượng hoặc giá vượt giới hạn: giá từ 0 trở lên, VAT và giảm giá từ 0 đến 100.")
            : null;

    private async Task<SerApiResult<object>?> ValidateCreateOrUpdateAsync(SerOrderPartRqDto? rq, bool isUpdate)
    {
        var prefix = isUpdate ? "SerOrderPart_UpdateDL" : "SerOrderPart_CreateDL";
        var h = rq?.Ser_Order_Part;
        if (h == null)
            return Fail(400, $"ErridNCarService.{prefix}_InvalidDeliveryFormCodeNullOrEmpty", "Dữ liệu đơn đặt hàng không hợp lệ.");

        if (string.IsNullOrWhiteSpace(h.DeliveryFormCode))
            return Fail(400, $"ErridNCarService.{prefix}_InvalidDeliveryFormCodeNullOrEmpty", "Hình thức đặt hàng không được để trống.");

        var isTst = h.FlagTST == "1";
        if (isTst && h.DeliveryFormCode.Trim() == "2" && string.IsNullOrWhiteSpace(h.VIN))
            return Fail(400, $"ErridNCarService.{prefix}_InvalidVINNullOrEmpty", "Hình thức đặt hàng Bảo hành (TST) bắt buộc nhập số VIN.");

        if (string.IsNullOrWhiteSpace(h.DeliveryLocationCode))
            return Fail(400, $"ErridNCarService.{prefix}_InvalidDeliveryLocationCodeNullOrEmpty", "Địa điểm nhận hàng không được để trống.");

        if (string.IsNullOrWhiteSpace(h.SupplierID) || h.SupplierID.Trim() == "0")
            return Fail(400, $"ErridNCarService.{prefix}_InvalidSupplierIDNullOrEmpty", "Nhà cung cấp không được để trống.");

        var supId = h.SupplierID.Trim();
        if (!await db.SerMstSuppliers.AnyAsync(s => s.SupplierID == supId))
            return Fail(400, "ErridNCarService.Ser_Order_Part_Save_InvalidSupplierID", $"Nhà cung cấp '{supId}' không tồn tại.");

        if (string.IsNullOrWhiteSpace(h.PartGroupID) || h.PartGroupID.Trim() == "0")
            return Fail(400, $"ErridNCarService.{prefix}_InvalidPartGroupIDNullOrEmpty", "Phân nhóm vật tư không được để trống.");

        if (rq?.Lst_Ser_Order_PartDtl == null || rq.Lst_Ser_Order_PartDtl.Count == 0)
            return Fail(400, $"ErridNCarService.{prefix}_InvalidTableDetailNullOrEmpty", "Danh sách phụ tùng đặt hàng không được để trống.");

        var partIds = rq.Lst_Ser_Order_PartDtl.Select(d => d.PartID).ToList();
        if (partIds.Distinct().Count() != partIds.Count)
            return Fail(400, "ErridNCarService.Ser_Order_Part_Save_Input_Ser_Order_PartDtlTblInvalid", "Không được trùng mã phụ tùng trong cùng đơn đặt hàng.");

        var existingPartIds = await db.Parts.Where(p => partIds.Contains(p.Id)).Select(p => p.Id).ToListAsync();
        foreach (var d in rq.Lst_Ser_Order_PartDtl)
        {
            if (!existingPartIds.Contains(d.PartID))
                return Fail(400, "ErridNCarService.Ser_Order_Part_Save_Input_Ser_Order_PartDtlTblInvalid", $"Phụ tùng PartID={d.PartID} không tồn tại.");
            if ((d.QtyOrd ?? 0) <= 0)
                return Fail(400, "ErridNCarService.Ser_Order_Part_Save_Input_InvalidQtyOrd", "Số lượng đặt phải lớn hơn 0.");
            if (CheckMoney(d) is { } moneyErr) return moneyErr;
        }

        return null;
    }

    public async Task<SerApiResult<object>> CreateAsync(SerOrderPartRqDto? rq, string actor)
    {
        var err = await ValidateCreateOrUpdateAsync(rq, isUpdate: false);
        if (err != null) return err;

        var h = rq!.Ser_Order_Part!;
        var dealerCode = string.IsNullOrWhiteSpace(h.DealerCode) ? "VNN054" : h.DealerCode.Trim();
        var orderNo = string.IsNullOrWhiteSpace(h.OrderPartNo) ? await GetSeqAsync(dealerCode) : h.OrderPartNo.Trim();

        if (await db.SerOrderParts.AnyAsync(x => x.OrderPartNo == orderNo))
            return Fail(400, "ErridNCarService.Ser_Order_Part_CheckDB_Order_PartExist", $"Số đơn hàng {orderNo} đã tồn tại.");

        var partIds = rq.Lst_Ser_Order_PartDtl!.Select(d => d.PartID).ToList();
        var partMap = await db.Parts.Where(p => partIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        var now = DateTime.Now;
        var isTst = h.FlagTST == "1";

        var order = new SerOrderPart
        {
            OrderPartNo = orderNo,
            OrderPartType = isTst ? "TST" : "OTHER",
            FlagTST = isTst ? "1" : "0",
            DealerCode = dealerCode,
            SupplierID = h.SupplierID!.Trim(),
            PartGroupID = h.PartGroupID!.Trim(),
            DeliveryFormCode = h.DeliveryFormCode!.Trim(),
            DeliveryLocationCode = h.DeliveryLocationCode!.Trim(),
            EstimatedDeliverDate = h.EstimatedDeliverDate,
            RequestSuppierDate = h.RequestSuppierDate,
            VIN = h.VIN?.Trim(),
            Remark = h.Remark?.Trim(),
            TSTID = h.TSTID?.Trim(),
            CreateDTime = now,
            CreateBy = actor,
            LUDTime = now,
            LUBy = actor,
            OrderPartStatus = SerOrderPartStatusCode.Pending,
            SupplierStatus = SerOrderPartSupplierStatusCode.Waiting,
            LogLUDateTime = now,
            LogLUBy = actor
        };

        foreach (var d in rq.Lst_Ser_Order_PartDtl!)
        {
            var p = partMap[d.PartID];
            var qtyOrd = d.QtyOrd ?? 0;
            var price = d.Price ?? p.Cost;
            var upBeforeDc = d.UPBeforeDc ?? price;
            var disc = Math.Clamp(d.DiscountRate ?? 0m, 0m, 100m);
            var vat = d.VAT ?? p.VAT;
            var line = new SerOrderPartDtl
            {
                OrderPartNo = orderNo,
                PartId = d.PartID,
                QtyOrd = qtyOrd,
                QtyAppr = qtyOrd,
                Price = price,
                UPBeforeDc = upBeforeDc,
                DiscountRate = disc,
                VAT = vat,
                OrderPartStatusDtl = SerOrderPartStatusCode.Pending,
                Remark = d.Remark?.Trim(),
                ExchangeRate = 1m,
                LogLUDateTime = now,
                LogLUBy = actor
            };
            ComputeDetailLine(line, line.QtyOrd);
            order.Details.Add(line);
        }
        RecalculateHeaderTotals(order);

        db.SerOrderParts.Add(order);
        await db.SaveChangesAsync();
        return Ok(await ProjectOrderAsync(order, includeDetails: true), "Tạo đơn đặt hàng NCC thành công.");
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerOrderPartRqDto? rq, string actor)
    {
        var err = await ValidateCreateOrUpdateAsync(rq, isUpdate: true);
        if (err != null) return err;

        var h = rq!.Ser_Order_Part!;
        if (string.IsNullOrWhiteSpace(h.OrderPartNo))
            return Fail(400, "ErridNCarService.Ser_Order_Part_CheckDB_Order_PartNotFound", "Số đơn hàng không được để trống.");

        var orderNo = h.OrderPartNo.Trim();
        var order = await db.SerOrderParts.Include(x => x.Details).FirstOrDefaultAsync(x => x.OrderPartNo == orderNo);
        if (order == null)
            return Fail(404, "ErridNCarService.Ser_Order_Part_CheckDB_Order_PartNotFound", $"Không tìm thấy đơn đặt hàng {orderNo}.");

        if (order.OrderPartStatus != SerOrderPartStatusCode.Pending)
            return Fail(400, "ErridNCarService.Ser_Order_Part_Save_InvalidOrderPartStatus", "Chỉ được sửa đơn đặt hàng ở trạng thái Mới tạo (P).");

        var now = DateTime.Now;
        var isTst = h.FlagTST != null ? h.FlagTST == "1" : order.FlagTST == "1";

        order.OrderPartType = isTst ? "TST" : "OTHER";
        order.FlagTST = isTst ? "1" : "0";
        order.SupplierID = h.SupplierID!.Trim();
        order.PartGroupID = h.PartGroupID!.Trim();
        order.DeliveryFormCode = h.DeliveryFormCode!.Trim();
        order.DeliveryLocationCode = h.DeliveryLocationCode!.Trim();
        // Anti-wipe: giữ nguyên giá trị cũ nếu optional field null
        if (h.DealerCode != null) order.DealerCode = h.DealerCode.Trim();
        if (h.EstimatedDeliverDate.HasValue) order.EstimatedDeliverDate = h.EstimatedDeliverDate;
        if (h.RequestSuppierDate.HasValue) order.RequestSuppierDate = h.RequestSuppierDate;
        if (h.VIN != null) order.VIN = h.VIN.Trim();
        if (h.Remark != null) order.Remark = h.Remark.Trim();
        if (h.TSTID != null) order.TSTID = h.TSTID.Trim();
        order.LUDTime = now;
        order.LUBy = actor;
        order.LogLUDateTime = now;
        order.LogLUBy = actor;

        var partIds = rq.Lst_Ser_Order_PartDtl!.Select(d => d.PartID).ToList();
        var partMap = await db.Parts.Where(p => partIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);

        db.SerOrderPartDtls.RemoveRange(order.Details);
        order.Details.Clear();

        foreach (var d in rq.Lst_Ser_Order_PartDtl!)
        {
            var p = partMap[d.PartID];
            var qtyOrd = d.QtyOrd ?? 0;
            var price = d.Price ?? p.Cost;
            var upBeforeDc = d.UPBeforeDc ?? price;
            var disc = Math.Clamp(d.DiscountRate ?? 0m, 0m, 100m);
            var vat = d.VAT ?? p.VAT;
            var line = new SerOrderPartDtl
            {
                OrderPartId = order.Id,
                OrderPartNo = order.OrderPartNo,
                PartId = d.PartID,
                QtyOrd = qtyOrd,
                QtyAppr = qtyOrd,
                Price = price,
                UPBeforeDc = upBeforeDc,
                DiscountRate = disc,
                VAT = vat,
                OrderPartStatusDtl = SerOrderPartStatusCode.Pending,
                Remark = d.Remark?.Trim(),
                ExchangeRate = 1m,
                LogLUDateTime = now,
                LogLUBy = actor
            };
            ComputeDetailLine(line, line.QtyOrd);
            order.Details.Add(line);
        }
        RecalculateHeaderTotals(order);

        await db.SaveChangesAsync();
        return Ok(await ProjectOrderAsync(order, includeDetails: true), "Cập nhật đơn đặt hàng NCC thành công.");
    }

    public async Task<SerApiResult<object>> DeleteAsync(string orderPartNo, bool requireDetailCheck = false, int detailCount = 0)
    {
        if (requireDetailCheck && detailCount == 0)
            return Fail(400, "ErridNCarService.SerOrderPart_DeleteDL_InvalidTableDetailNullOrEmpty", "Danh sách chi tiết đơn hàng xóa không được rỗng.");

        if (string.IsNullOrWhiteSpace(orderPartNo))
            return Fail(400, "ErridNCarService.Ser_Order_Part_CheckDB_Order_PartNotFound", "Số đơn hàng không được để trống.");

        var no = orderPartNo.Trim();
        var order = await db.SerOrderParts.Include(x => x.Details).FirstOrDefaultAsync(x => x.OrderPartNo == no);
        if (order == null)
            return Fail(404, "ErridNCarService.Ser_Order_Part_CheckDB_Order_PartNotFound", $"Không tìm thấy đơn đặt hàng {no}.");

        if (order.OrderPartStatus != SerOrderPartStatusCode.Pending)
            return Fail(400, "ErridNCarService.Ser_Order_Part_Save_InvalidOrderPartStatus", "Chỉ được xóa đơn đặt hàng ở trạng thái Mới tạo (P).");

        db.SerOrderParts.Remove(order);
        await db.SaveChangesAsync();
        return Ok(new { orderPartNo = no }, "Đã xóa đơn đặt hàng NCC.");
    }

    public async Task<SerApiResult<object>> ApproveTstAsync(string orderPartNo, string? remark, string actor)
    {
        if (string.IsNullOrWhiteSpace(orderPartNo))
            return Fail(400, "ErridNCarService.Ser_Order_Part_CheckDB_Order_PartNotFound", "Số đơn hàng không được để trống.");

        var no = orderPartNo.Trim();
        var order = await db.SerOrderParts.Include(x => x.Details).FirstOrDefaultAsync(x => x.OrderPartNo == no);
        if (order == null)
            return Fail(404, "ErridNCarService.Ser_Order_Part_CheckDB_Order_PartNotFound", $"Không tìm thấy đơn đặt hàng {no}.");

        if (order.OrderPartStatus != SerOrderPartStatusCode.Pending)
            return Fail(400, "ErridNCarService.Ser_Order_Part_CheckDB_OrderPartStatusNotMatched", "Đơn hàng không ở trạng thái Mới tạo (P).");

        if (order.Details.Count == 0)
            return Fail(400, "ErridNCarService.SerOrderPart_ApproveTSTDL_TableDetailNotFound", "Không tìm thấy chi tiết phụ tùng của đơn đặt hàng.");

        if (order.FlagTST != "1")
            return Fail(400, "ErridNCarService.SerOrderPart_ApproveTSTDL_NotTST", $"Đơn {no} không phải đơn đặt TST. Hãy dùng Duyệt đơn.");

        var now = DateTime.Now;
        order.OrderPartStatus = SerOrderPartStatusCode.Approved;
        order.SupplierStatus = SerOrderPartSupplierStatusCode.Waiting;
        order.RequestSuppierDate ??= now;
        order.ApprDTime = now;
        order.ApprBy = actor;
        order.LUDTime = now;
        order.LUBy = actor;
        if (remark != null) order.Remark = remark.Trim();
        order.LogLUDateTime = now;
        order.LogLUBy = actor;

        await db.SaveChangesAsync();
        return Ok(await ProjectOrderAsync(order, includeDetails: true), "Đã duyệt đơn TST, đang chờ gửi. Hệ thống chưa nối với TST nên cần gửi đơn cho TST bên ngoài.");
    }

    public async Task<SerApiResult<object>> ApproveAsync(SerOrderPartRqDto? rq, string actor)
    {
        var h = rq?.Ser_Order_Part;
        if (h == null || string.IsNullOrWhiteSpace(h.OrderPartNo))
            return Fail(400, "ErridNCarService.Ser_Order_Part_CheckDB_Order_PartNotFound", "Số đơn hàng không được để trống.");

        var no = h.OrderPartNo.Trim();
        var order = await db.SerOrderParts.Include(x => x.Details).FirstOrDefaultAsync(x => x.OrderPartNo == no);
        if (order == null)
            return Fail(404, "ErridNCarService.Ser_Order_Part_CheckDB_Order_PartNotFound", $"Không tìm thấy đơn đặt hàng {no}.");

        if (order.OrderPartStatus != SerOrderPartStatusCode.Pending && order.OrderPartStatus != SerOrderPartStatusCode.Approved)
            return Fail(400, "ErridNCarService.Ser_Order_Part_CheckDB_OrderPartStatusNotMatched", "Trạng thái đơn hàng không hợp lệ để duyệt.");

        if (string.IsNullOrWhiteSpace(h.OrderSuppierNo))
            return Fail(400, "ErridNCarService.Ser_Order_Part_Appr_InvalidOrderSuppierNo", "Số đơn hàng NCC không được để trống.");

        if (!h.RequestSuppierDate.HasValue)
            return Fail(400, "ErridNCarService.Ser_Order_Part_Appr_RequestSuppierDateIsNullOrEmpty", "Ngày gửi NCC không được để trống.");

        if (h.RequestSuppierDate.Value.Date < DateTime.Today)
            return Fail(400, "ErridNCarService.Ser_Order_Part_Appr_InvalidRequestSuppierDate", "Ngày gửi NCC phải >= ngày hiện tại.");

        if (!h.ResponseSuppierDate.HasValue)
            return Fail(400, "ErridNCarService.Ser_Order_Part_Appr_ResponseSuppierDateIsNullOrEmpty", "Ngày xác nhận NCC không được để trống.");

        if (rq?.Lst_Ser_Order_PartDtl == null || rq.Lst_Ser_Order_PartDtl.Count == 0)
            return Fail(400, "ErridNCarService.SerOrderPart_ApproveDL_InvalidTableDetailNullOrEmpty", "Danh sách chi tiết duyệt không được rỗng.");

        var partIds = rq.Lst_Ser_Order_PartDtl.Select(d => d.PartID).ToList();
        var partMap = await db.Parts.Where(p => partIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);

        foreach (var d in rq.Lst_Ser_Order_PartDtl)
        {
            if (!partMap.ContainsKey(d.PartID))
                return Fail(400, "ErridNCarService.Ser_Order_Part_Appr_Input_Ser_Order_PartDtlTblInvalid", $"Phụ tùng PartID={d.PartID} không tồn tại.");
            var qtyOrd = d.QtyOrd ?? 0m;
            var qtyAppr = d.QtyAppr ?? 0m;
            if (qtyAppr <= 0m || qtyOrd < qtyAppr)
                return Fail(400, "ErridNCarService.Ser_Order_Part_Appr_Input_InvalidQtyAppr", "Số lượng duyệt phải > 0 và <= số lượng đặt.");
            if (CheckMoney(d) is { } moneyErr) return moneyErr;
        }

        var now = DateTime.Now;
        var supNo = h.OrderSuppierNo.Trim();
        order.OrderSuppierNo = supNo;
        order.RequestSuppierDate = h.RequestSuppierDate;
        order.ResponseSuppierDate = h.ResponseSuppierDate;
        if (h.EstimatedDeliverDate.HasValue) order.EstimatedDeliverDate = h.EstimatedDeliverDate;
        if (h.Remark != null) order.Remark = h.Remark.Trim();
        order.OrderPartStatus = SerOrderPartStatusCode.Finished;
        order.SupplierStatus = SerOrderPartSupplierStatusCode.Finished;
        order.ApprDTime = now;
        order.ApprBy = actor;
        order.FinishDTime = now;
        order.FinishBy = actor;
        order.LUDTime = now;
        order.LUBy = actor;
        order.LogLUDateTime = now;
        order.LogLUBy = actor;

        db.SerOrderPartDtls.RemoveRange(order.Details);
        order.Details.Clear();
        foreach (var d in rq.Lst_Ser_Order_PartDtl)
        {
            var p = partMap[d.PartID];
            var qtyOrd = d.QtyOrd ?? 0m;
            var qtyAppr = d.QtyAppr ?? qtyOrd;
            var price = d.Price ?? p.Cost;
            var upBeforeDc = d.UPBeforeDc ?? price;
            var disc = Math.Clamp(d.DiscountRate ?? 0m, 0m, 100m);
            var vat = d.VAT ?? p.VAT;
            var line = new SerOrderPartDtl
            {
                OrderPartId = order.Id,
                OrderPartNo = order.OrderPartNo,
                PartId = d.PartID,
                QtyOrd = qtyOrd,
                QtyAppr = qtyAppr,
                Price = price,
                UPBeforeDc = upBeforeDc,
                DiscountRate = disc,
                VAT = vat,
                OrderPartStatusDtl = SerOrderPartStatusCode.Approved,
                OrderSuppierNo = supNo,
                Remark = d.Remark?.Trim(),
                ExchangeRate = 1m,
                LogLUDateTime = now,
                LogLUBy = actor
            };
            ComputeDetailLine(line, line.QtyAppr);
            order.Details.Add(line);
        }
        RecalculateHeaderTotals(order);

        await db.SaveChangesAsync();
        return Ok(await ProjectOrderAsync(order, includeDetails: true), "Đã duyệt đơn đặt hàng, chờ nhập kho.");
    }

    public async Task<SerApiResult<object>> CreateStockInAsync(SerOrderPartRqDto? rq)
    {
        var no = rq?.Ser_Order_Part?.OrderPartNo?.Trim();
        if (string.IsNullOrWhiteSpace(no))
            return Fail(400, "ErridNCarService.SerOrderPart_CreateStockInDL_InvalidTableDetailNotFound", "Không tìm thấy thông tin chi tiết đơn hàng.");

        var order = await db.SerOrderParts.AsNoTracking().Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.OrderPartNo == no);
        if (order == null || order.Details.Count == 0)
            return Fail(400, "ErridNCarService.SerOrderPart_CreateStockInDL_InvalidTableDetailNotFound", $"Không tìm thấy chi tiết đơn hàng {no}.");

        if (rq?.Lst_Ser_Order_PartDtl == null || rq.Lst_Ser_Order_PartDtl.Count == 0)
            return Fail(400, "ErridNCarService.SerOrderPart_CreateStockInDL_InvalidTableDetailNullOrEmpty", "Danh sách phụ tùng nhập kho không được rỗng.");

        var partMap = await db.Parts.AsNoTracking()
            .Where(p => order.Details.Select(d => d.PartId).Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        var stockInDetails = new List<object>();
        int stt = 1;
        foreach (var reqItem in rq.Lst_Ser_Order_PartDtl)
        {
            var dbLine = order.Details.FirstOrDefault(d => d.PartId == reqItem.PartID);
            if (dbLine == null)
                return Fail(400, "ErridNCarService.SerOrderPart_CreateStockInDL_InvalidPartNotFound", $"Phụ tùng PartID={reqItem.PartID} không thuộc đơn hàng {no}.");

            var exRate = dbLine.ExchangeRate <= 0 ? 1m : dbLine.ExchangeRate;
            var totalInEx = order.OrderPartType == "TST" ? dbLine.TotalQuantityIn / exRate : dbLine.TotalQuantityIn;
            var remainEx = (dbLine.QtyAppr - totalInEx) * (order.OrderPartType == "TST" ? exRate : 1m);
            if (remainEx <= 0)
                return Fail(400, "ErridNCarService.SerOrderPart_CreateStockInDL_InvalidTotalQuantityRemainExchangeRate", $"Phụ tùng PartID={reqItem.PartID} đã nhập đủ số lượng.");

            partMap.TryGetValue(dbLine.PartId, out var p);
            var price = RoundMoney(dbLine.UPAfterDc / exRate);
            var vat = dbLine.VAT;
            var beforeTax = RoundMoney(remainEx * price);
            var afterTax = RoundMoney(beforeTax * (1m + vat / 100m));

            stockInDetails.Add(new
            {
                stt = stt++,
                partID = dbLine.PartId,
                partCode = p?.Code ?? "",
                vieName = p?.Name ?? "",
                unit = p?.Unit ?? "",
                quantity = remainEx,
                price,
                vat,
                beforeTax,
                afterTax,
                planLocationID = p?.BalanceLocationId ?? "",
                planLocationName = p?.BalanceLocationCode ?? p?.Location ?? "",
                gcolcolor = "0"
            });
        }

        if (stockInDetails.Count == 0)
            return Fail(400, "ErridNCarService.SerOrderPart_CreateStockInDL_InvalidListPartNullOrEmpty", "Không có phụ tùng hợp lệ để tạo phiếu nhập.");

        return Ok(new { lst_Ser_Inv_StockInDetail = stockInDetails });
    }

    public async Task<SerApiResult<string>> BuildExportCsvAsync(
        string? orderPartNo, string? orderSuppierNo,
        DateTime? createDTimeFrom, DateTime? createDTimeTo,
        string? supplierId, string? orderPartStatus, string? supplierStatus,
        string? partCode, string? dealerCode, bool scopeDealer)
    {
        var res = await SearchAsync(orderPartNo, orderSuppierNo, createDTimeFrom, createDTimeTo,
            supplierId, orderPartStatus, supplierStatus, partCode, dealerCode, scopeDealer, 0, int.MaxValue);
        if (!res.Ok) return new(false, res.HttpStatus, res.ErrorCode, res.Message, null);

        var sb = new StringBuilder();
        sb.AppendLine("Số đơn hàng,Số đơn hàng NCC,Hình thức đặt hàng,Nhà cung cấp,Ngày tạo,Ngày gửi ĐH,Ngày xác nhận,Người tạo,Trạng thái đơn hàng DMS,Trạng thái đơn hàng NCC,Tổng giá trị");
        foreach (dynamic item in res.Data!.Items)
        {
            sb.AppendLine(string.Join(",",
                EscCsv((string?)item.orderPartNo),
                EscCsv((string?)item.orderSuppierNo),
                EscCsv((string?)item.mdf_DeliveryFormName),
                EscCsv((string?)item.msp_SupplierName),
                EscCsv((string?)item.createdDate),
                EscCsv(item.requestSuppierDate != null ? ((DateTime)item.requestSuppierDate).ToString("yyyy-MM-dd") : ""),
                EscCsv(item.responseSuppierDate != null ? ((DateTime)item.responseSuppierDate).ToString("yyyy-MM-dd") : ""),
                EscCsv((string?)item.createBy),
                EscCsv((string?)item.orderPartStatusName),
                EscCsv((string?)item.supplierStatusName),
                ((decimal)item.totalValOrderAfterVAT).ToString(CultureInfo.InvariantCulture)));
        }
        return new(true, 200, "0", null, sb.ToString());
    }
}
