using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerInvStockOutHeaderDto
{
    public int? StockOutID { get; set; }
    public string? DealerCode { get; set; }
    public string? StockOutNo { get; set; }
    public int? StockOutOrderID { get; set; }
    public int? QuoteID { get; set; }
    public int? ROID { get; set; }
    public int? CusID { get; set; }
    public string? StockOutType { get; set; }
    public string? Description { get; set; }
    public string? StockName { get; set; }
    public string? DriverName { get; set; }
    public string? DrivingLicense { get; set; }
    public string? DriverID { get; set; }
    public string? TruckNo { get; set; }
}

public class SerInvStockOutOrderLinkDto
{
    public int? StockOutOrderID { get; set; }
    public string? StockOutOrderNo { get; set; }
}

public class SerInvStockOutDetailDto
{
    public int? PartID { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? Price { get; set; }
    public decimal? VAT { get; set; }
    public string? PlanLocationID { get; set; }
    public string? ActualLocationID { get; set; }
    public string? BalanceLocationID { get; set; }
    public string? PartPriceId { get; set; }
}

public class SerInvStockOutRequestDto
{
    public SerInvStockOutHeaderDto? Ser_Inv_StockOut { get; set; }
    public List<SerInvStockOutOrderLinkDto>? Lst_Ser_Inv_StockOutOrderStockOut { get; set; }
    public List<SerInvStockOutDetailDto>? Lst_Ser_Inv_StockOutDetail { get; set; }
}

public interface ISerInvStockOutService
{
    Task<SerApiResult<string>> GetMaxStockOutNoAsync(string? dealerCode);
    Task<SerPagedData<object>> SearchAsync(
        string? stockOutNo, string? stockOutOrderNo, string? dealerCode,
        DateTime? dateFrom, DateTime? dateTo, string? stockOutType,
        string? flagPending, string? flagExcuting, string? flagFinished, string? flagAdjustment, string? flagReject,
        int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByStockOutIdAsync(int stockOutId, bool requireService = false);
    Task<SerApiResult<object>> GetByStockOutOrderIdForCreateAsync(int stockOutOrderId, bool serviceMode);
    Task<SerApiResult<object>> GetByQuoteIdForCreateAsync(int quoteId, string actor);
    Task<SerApiResult<object>> GetByRequestIdForCreateAsync(int requestId, string actor);
    Task<SerApiResult<object>> CreateAsync(SerInvStockOutRequestDto dto, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerInvStockOutRequestDto dto, bool serviceMode, string actor);
    Task<SerApiResult<object>> ExecutingServiceAsync(SerInvStockOutRequestDto dto, string actor);
    Task<SerApiResult<object>> FinishAsync(SerInvStockOutRequestDto dto, bool serviceMode, string actor);
    Task<SerApiResult<object>> RevertServiceAsync(SerInvStockOutRequestDto dto, string actor);
    Task<SerApiResult<object>> RejectAsync(int stockOutId, string? note, string actor);
    Task<SerApiResult<object>> DeleteAsync(int stockOutId);
    Task<SerApiResult<string>> BuildExportCsvAsync(
        string? stockOutNo, string? stockOutOrderNo, string? dealerCode,
        DateTime? dateFrom, DateTime? dateTo, string? stockOutType,
        string? flagPending, string? flagExcuting, string? flagFinished, string? flagAdjustment, string? flagReject);
    Task<SerApiResult<object>> BuildPrintDataAsync(int stockOutId, string reportType, string errPrefix);
}

/// <summary>
/// Port 1:1 SerInvStockOutController.cs (27 actions — Ser_Inv_StockOut &amp; Ser_Inv_StockOutDetail 60 cột).
/// Áp dụng GroupBy(PartId).Sum(...) chống xuất âm khi trùng phụ tùng + side-effect xuất/hoàn tồn kho gắn liền RepairOrder &amp; SerInvQuote.
/// </summary>
public class SerInvStockOutService(AppDbContext db) : ISerInvStockOutService
{
    private static SerApiResult<object> Fail(int status, string errCode, string msg)
        => new(false, status, errCode, msg, null);

    private static SerApiResult<object> Ok(object data, string? msg = null)
        => new(true, 200, "0", msg, data);

    private static decimal RoundVnd(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

    public static object ProjectStockOut(SerInvStockOut s, bool includeDetails = true)
    {
        var header = new
        {
            stockOutID = s.Id,
            dealerCode = s.DealerCode,
            stockOutNo = s.StockOutNo,
            stockOutOrderID = s.StockOutOrderID,
            stockOutOrderNo = s.StockOutOrderNo,
            quoteID = s.QuoteId,
            quoteNo = s.QuoteNo,
            roID = s.ROId,
            roNo = s.RONo,
            plateNo = s.PlateNo,
            cusID = s.CusId,
            cusName = s.CusName,
            address = s.Address,
            tel = s.Tel,
            mobile = s.Mobile,
            stockOutType = s.StockOutType,
            stockOutTypeText = s.StockOutTypeText,
            stockOutTime = s.StockOutTime,
            status = s.Status,
            statusText = s.StatusText,
            description = s.Description,
            staffID = s.StaffID,
            userCode = s.UserCode,
            userName = s.UserName,
            stockName = s.StockName,
            driverName = s.DriverName,
            drivingLicense = s.DrivingLicense,
            driverID = s.DriverID,
            truckNo = s.TruckNo,
            adjustmentBy = s.AdjustmentBy,
            adjustmentDate = s.AdjustmentDate,
            adjustmentNote = s.AdjustmentNote,
            oldStockOutID = s.OldStockOutID,
            oldStockOutNo = s.OldStockOutNo,
            rejectDescription = s.RejectDescription,
            rejectDate = s.RejectDate,
            rejectBy = s.RejectBy,
            stockDeducted = s.StockDeducted,
            totalAmount = s.TotalAmount,
            createdDate = s.CreatedDate,
            logLUDateTime = s.LogLUDateTime,
            logLUBy = s.LogLUBy,
            logLUByName = s.LogLUByName
        };
        if (!includeDetails) return header;

        var details = s.Details.OrderBy(d => d.StockOutDetailIndex).ThenBy(d => d.Id).Select(d => new
        {
            id = d.Id,
            stockOutID = d.StockOutId,
            stockOutDetailIndex = d.StockOutDetailIndex,
            dealerCode = d.DealerCode,
            stockOutOrderID = d.StockOutOrderID,
            stockOutOrderNo = d.StockOutOrderNo,
            partID = d.PartId,
            partCode = d.PartCode,
            vieName = d.VieName,
            unit = d.Unit,
            flagInTST = d.FlagInTST,
            quantity = d.Quantity,
            orderQuantity = d.OrderQuantity,
            inStockQuantity = d.InStockQuantity,
            price = d.Price,
            partPriceId = d.PartPriceId,
            partPrice = d.PartPrice,
            vat = d.VAT,
            partVAT = d.PartVAT,
            planLocationID = d.PlanLocationID,
            balanceLocationID = d.BalanceLocationID,
            actualLocationID = d.ActualLocationID,
            amount = d.Amount,
            logLUDateTime = d.LogLUDateTime,
            logLUBy = d.LogLUBy
        }).ToList();

        return new { ser_Inv_StockOut = header, lst_Ser_Inv_StockOutDetail = details };
    }

    public async Task<SerApiResult<string>> GetMaxStockOutNoAsync(string? dealerCode)
    {
        var dealer = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim();
        var todayStr = DateTime.Now.ToString("yyMMdd");
        var prefix = $"XK-{dealer}-{todayStr}-";
        var existing = await db.SerInvStockOuts.AsNoTracking()
            .Where(x => x.StockOutNo.StartsWith(prefix))
            .Select(x => x.StockOutNo)
            .ToListAsync();

        int maxIdx = 0;
        foreach (var no in existing)
        {
            var tail = no[prefix.Length..];
            if (int.TryParse(tail, out var idx) && idx > maxIdx) maxIdx = idx;
        }
        return new(true, 200, "0", null, $"{prefix}{maxIdx + 1:D3}");
    }

    public async Task<SerPagedData<object>> SearchAsync(
        string? stockOutNo, string? stockOutOrderNo, string? dealerCode,
        DateTime? dateFrom, DateTime? dateTo, string? stockOutType,
        string? flagPending, string? flagExcuting, string? flagFinished, string? flagAdjustment, string? flagReject,
        int pageIndex, int pageSize)
    {
        pageIndex = Math.Max(0, pageIndex);
        pageSize = pageSize <= 0 ? 10 : Math.Min(pageSize, 500);

        var q = db.SerInvStockOuts.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(dealerCode))
            q = q.Where(x => x.DealerCode == dealerCode.Trim());
        if (!string.IsNullOrWhiteSpace(stockOutNo))
        {
            var pat = SerCustomerCarService.LikePat(stockOutNo);
            q = q.Where(x => EF.Functions.Like(x.StockOutNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(stockOutOrderNo))
        {
            var pat = SerCustomerCarService.LikePat(stockOutOrderNo);
            q = q.Where(x => EF.Functions.Like(x.StockOutOrderNo ?? "", pat, "\\") || EF.Functions.Like(x.RONo ?? "", pat, "\\"));
        }
        if (dateFrom.HasValue)
            q = q.Where(x => x.StockOutTime >= dateFrom.Value.Date);
        if (dateTo.HasValue)
            q = q.Where(x => x.StockOutTime < dateTo.Value.Date.AddDays(1));

        // Canonical SerInvStockOutController.cs#L413: "3" = Tất cả, "1" = Dịch vụ, "2" = Thường (exact match)
        if (!string.IsNullOrWhiteSpace(stockOutType) && stockOutType.Trim() != "3")
            q = q.Where(x => x.StockOutType == stockOutType.Trim());

        var statuses = new List<string>();
        if (flagPending == "1") statuses.Add(SerInvStockOutStatusCode.Pending);
        if (flagExcuting == "1") statuses.Add(SerInvStockOutStatusCode.Executing);
        if (flagFinished == "1") statuses.Add(SerInvStockOutStatusCode.Finished);
        if (flagAdjustment == "1") statuses.Add(SerInvStockOutStatusCode.Adjustment);
        if (flagReject == "1") statuses.Add(SerInvStockOutStatusCode.Reject);
        if (statuses.Count > 0)
            q = q.Where(x => statuses.Contains(x.Status));

        var total = await q.CountAsync();
        var list = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = (int)Math.Ceiling(total / (double)pageSize);
        return new SerPagedData<object>(list.Select(x => ProjectStockOut(x, includeDetails: false)).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByStockOutIdAsync(int stockOutId, bool requireService = false)
    {
        if (stockOutId <= 0)
            return Fail(400, "ErridNCarService.SerInvStockOut_Get_InvalidStockOutID", "Thiếu StockOutID.");
        var so = await db.SerInvStockOuts.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == stockOutId);
        if (so == null)
            return Fail(404, "ErridNCarService.SerInvStockOut_UpdateDL_StockOutIDNotFound", "Không tìm thấy phiếu xuất kho.");
        if (requireService && so.StockOutType != SerInvStockOutTypeCode.Service)
            return Fail(400, "ErridNCarService.SerInvStockOut_UpdateServiceDL_InvalidStockOutType", "Phiếu xuất không phải loại Xuất dịch vụ (RO).");
        return Ok(ProjectStockOut(so, includeDetails: true));
    }

    public async Task<SerApiResult<object>> GetByStockOutOrderIdForCreateAsync(int stockOutOrderId, bool serviceMode)
    {
        string pfx = serviceMode
            ? "SerInvStockOut_GetByStockOutOrderIDForCreateServiceDL"
            : "SerInvStockOut_GetByStockOutOrderIDForCreateDL";

        if (stockOutOrderId <= 0)
            return Fail(400, $"ErridNCarService.{pfx}_StockOutOrderIDEmpty", "Thiếu StockOutOrderID.");

        var order = await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.Id == stockOutOrderId);
        if (order == null)
            return Fail(404, $"ErridNCarService.{pfx}_StockOutOrderIDNotFound", "Không tìm thấy phiếu yêu cầu xuất kho.");

        var activeSo = await db.SerInvStockOuts.FirstOrDefaultAsync(x =>
            x.StockOutOrderID == order.Id && x.Status != SerInvStockOutStatusCode.Reject && x.Status != SerInvStockOutStatusCode.Finished);
        if (activeSo != null)
            return Fail(400, "ErridNCarService.SerInvStockOut_GetByStockOutOrderIDForCreateDL_StockOutIDExist",
                $"Yêu cầu xuất kho {order.OrderNo} đã có phiếu xuất {activeSo.StockOutNo}.");

        var (err, orderItems, meta) = await LoadOrderLinesAsync(order, pfx);
        if (err != null) return err;
        if (orderItems.Values.All(x => x.OrderQty <= 0))
            return Fail(400, "ErridNCarService.SerInvStockOut_GetByStockOutOrderIDForCreateDL_StockOutIDExist",
                $"Yêu cầu xuất kho {order.OrderNo} đã xuất đủ số lượng.");

        var nextNo = (await GetMaxStockOutNoAsync(order.DealerCode)).Data;
        return Ok(new
        {
            suggestedStockOutNo = nextNo,
            stockOutOrderID = order.Id,
            stockOutOrderNo = order.OrderNo,
            stockOutType = order.StockOutType,
            meta,
            details = orderItems.Values.Where(x => x.OrderQty > 0).Select(x => new
            {
                partID = x.Part.Id,
                partCode = x.Part.Code,
                vieName = x.Part.Name,
                unit = x.Part.Unit,
                orderQuantity = x.OrderQty,
                quantity = x.OrderQty,
                inStockQuantity = PartStock.Qty(x.Part),
                price = x.Price,
                vat = x.Vat,
                planLocationID = x.Part.LocationCode ?? x.Part.Location ?? "KHO-CHINH",
                flagInTST = x.Part.FlagInTST
            }).ToList()
        });
    }

    public Task<SerApiResult<object>> GetByQuoteIdForCreateAsync(int quoteId, string actor) => StockTx.RunAsync(db, () => GetByQuoteIdForCreateCoreAsync(quoteId, actor), r => r.Ok);

    private async Task<SerApiResult<object>> GetByQuoteIdForCreateCoreAsync(int quoteId, string actor)
    {
        if (quoteId <= 0)
            return Fail(400, "ErridNCarService.SerInvStockOut_GetByQuoteIDForCreateDL_QuoteIDNotFound", "Thiếu QuoteID.");
        var quote = await db.SerInvQuotes.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == quoteId);
        if (quote == null)
            return Fail(404, "ErridNCarService.SerInvStockOut_GetByQuoteIDForCreateDL_QuoteIDNotFound", "Không tìm thấy báo giá phụ tùng.");
        if (quote.Items.Count == 0)
            return Fail(400, "ErridNCarService.SerInvStockOut_GetByQuoteIDForCreateDL_SerInvQuotePartItems_NullOrEmpty", "Báo giá chưa có phụ tùng.");

        // Tự đảm bảo có SerStockOutOrder liên kết Quote
        SerStockOutOrder? order = quote.StockOutOrderID.HasValue
            ? await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.Id == quote.StockOutOrderID.Value)
            : null;
        if (order == null)
        {
            order = new SerStockOutOrder
            {
                OrderNo = $"PXBG-{quote.QuoteNo}",
                DealerCode = quote.DealerCode ?? "VNN054",
                ROId = 0,
                RONo = "",
                QuoteId = quote.Id,
                QuoteNo = quote.QuoteNo,
                StockOutType = SerInvStockOutTypeCode.Normal,
                CusId = quote.CusId,
                CusName = quote.CusName,
                Status = "CRE",
                CreatedBy = actor
            };
            db.SerStockOutOrders.Add(order);
            await db.SaveChangesAsync();
            quote.StockOutOrderID = order.Id;
            quote.StockOutOrderNo = order.OrderNo;
            if (quote.Status == SerInvQuoteStatusCode.Created) quote.Status = SerInvQuoteStatusCode.SOO;
            await db.SaveChangesAsync();
        }

        return await GetByStockOutOrderIdForCreateAsync(order.Id, serviceMode: false);
    }

    /// <summary>Mở phiếu xuất từ lệnh yêu cầu (tablet, màn Lệnh xuất kho): tìm hoặc lập lệnh nguồn rồi trả đúng ID để tạo phiếu.</summary>
    public Task<SerApiResult<object>> GetByRequestIdForCreateAsync(int requestId, string actor) => StockTx.RunAsync(db, async () =>
    {
        var rq = await db.SerInvStockOutOrders.AsNoTracking().FirstOrDefaultAsync(x => x.Id == requestId);
        if (rq == null)
            return Fail(404, "ErridNCarService.SerInvStockOut_GetByRequestID_NotFound", "Không tìm thấy lệnh yêu cầu xuất kho.");
        if (rq.Status is "3" or "7")
            return Fail(400, "ErridNCarService.SerInvStockOut_GetByRequestID_Closed", $"Lệnh {rq.StockOutOrderNo} đã kết thúc hoặc đã hủy.");

        var roId = rq.ROID ?? 0;
        var quoteId = rq.QuoteID ?? 0;
        var order = roId > 0 ? await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.ROId == roId)
            : quoteId > 0 ? await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.QuoteId == quoteId)
            : await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.RequestOrderId == requestId);
        if (order == null)
        {
            order = new SerStockOutOrder
            {
                OrderNo = roId > 0 ? $"PX-{rq.RONo}" : rq.StockOutOrderNo, DealerCode = rq.DealerCode, ROId = roId, RONo = rq.RONo ?? "",
                QuoteId = quoteId > 0 ? quoteId : null, RequestOrderId = rq.Id, CusId = rq.CusID, CusName = rq.CusName,
                StockOutType = roId > 0 ? SerInvStockOutTypeCode.Service : SerInvStockOutTypeCode.Normal, Status = "CRE", CreatedBy = actor
            };
            db.SerStockOutOrders.Add(order);
            await db.SaveChangesAsync();
        }
        return await GetByStockOutOrderIdForCreateAsync(order.Id, roId > 0);
    }, r => r.Ok);

    public Task<SerApiResult<object>> CreateAsync(SerInvStockOutRequestDto dto, string actor) => StockTx.RunAsync(db, () => CreateCoreAsync(dto, actor), r => r.Ok);

    private async Task<SerApiResult<object>> CreateCoreAsync(SerInvStockOutRequestDto dto, string actor)
    {
        var h = dto?.Ser_Inv_StockOut;
        var detailsDto = dto?.Lst_Ser_Inv_StockOutDetail;
        var linksDto = dto?.Lst_Ser_Inv_StockOutOrderStockOut;

        int? sooId = linksDto?.FirstOrDefault()?.StockOutOrderID ?? h?.StockOutOrderID;
        // Cho phép truyền QuoteID hoặc ROID trực tiếp nếu chưa truyền StockOutOrderID
        SerStockOutOrder? order = null;
        if (sooId is > 0)
            order = await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.Id == sooId.Value);
        else if (h?.QuoteID is > 0)
            order = await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.QuoteId == h.QuoteID.Value);
        else if (h?.ROID is > 0)
            order = await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.ROId == h.ROID.Value);

        if (sooId is null or <= 0 && order == null)
            return Fail(400, "ErridNCarService.SerInvStockOut_CreateDL_TableInput_Ser_Inv_StockOutOrderStockOut_NullOrEmpty", "Thiếu thông tin Yêu cầu xuất kho.");
        if (detailsDto == null || detailsDto.Count == 0)
            return Fail(400, "ErridNCarService.SerInvStockOut_CreateDL_TableInput_Ser_Inv_StockOutDetail_NullOrEmpty", "Danh sách phụ tùng xuất kho trống.");
        if (order == null)
            return Fail(404, "ErridNCarService.SerInvStockOut_CreateDL_TableSer_Inv_StockOutOrder_NotFound", "Không tìm thấy Yêu cầu xuất kho của Phiếu xuất.");

        // Guard: Mỗi yêu cầu xuất kho chỉ có 1 phiếu xuất đang hiệu lực (chưa bị hủy)
        var hasActive = await db.SerInvStockOuts.AnyAsync(x =>
            x.StockOutOrderID == order.Id && x.Status != SerInvStockOutStatusCode.Reject && x.Status != SerInvStockOutStatusCode.Finished);
        if (hasActive)
            return Fail(400, "ErridNCarService.Ser_Inv_StockOutOrder_OneStockOut", $"Yêu cầu xuất kho {order.OrderNo} đã có phiếu xuất kho đang hiệu lực.");

        var (orderErr, orderLines, meta) = await LoadOrderLinesAsync(order, "SerInvStockOut_CreateDL");
        if (orderErr != null) return orderErr;

        // Validate từng dòng + GroupBy(PartId).Sum(...) chống vượt đơn đặt VÀ chống xuất âm khi trùng phụ tùng!
        var (dtlErr, builtDetails, totalAmt) = ValidateAndBuildDetails(
            detailsDto, order, orderLines,
            errPrefix: "SerInvStockOut_CreateDL",
            requireActualLocation: false,
            checkStock: true,
            alreadyDeductedByPart: null,
            actor: actor);
        if (dtlErr != null) return dtlErr;

        var dealer = string.IsNullOrWhiteSpace(h?.DealerCode) ? (order.DealerCode ?? "VNN054") : h.DealerCode.Trim();
        var stockOutNo = string.IsNullOrWhiteSpace(h?.StockOutNo)
            ? (await GetMaxStockOutNoAsync(dealer)).Data!
            : h.StockOutNo.Trim();
        if (await db.SerInvStockOuts.AnyAsync(x => x.StockOutNo == stockOutNo))
            return Fail(400, "ErridNCarService.Ser_Inv_StockOut_Create", $"Số phiếu xuất '{stockOutNo}' đã tồn tại.");

        var so = new SerInvStockOut
        {
            DealerCode = dealer,
            StockOutNo = stockOutNo,
            StockOutOrderID = order.Id,
            StockOutOrderNo = order.OrderNo,
            QuoteId = order.QuoteId,
            QuoteNo = order.QuoteNo,
            ROId = order.ROId > 0 ? order.ROId : null,
            RONo = !string.IsNullOrWhiteSpace(order.RONo) ? order.RONo : null,
            PlateNo = meta.PlateNo,
            CusId = h?.CusID ?? meta.CusId ?? order.CusId,
            CusName = meta.CusName ?? order.CusName,
            Address = meta.Address,
            Tel = meta.Tel,
            Mobile = meta.Mobile,
            StockOutType = string.IsNullOrWhiteSpace(h?.StockOutType) ? order.StockOutType : h.StockOutType.Trim(),
            StockOutTime = DateTime.Now,
            Status = SerInvStockOutStatusCode.Pending,
            Description = h?.Description?.Trim(),
            StaffID = actor,
            UserCode = actor,
            UserName = actor,
            StockName = string.IsNullOrWhiteSpace(h?.StockName) ? "Kho phụ tùng chính" : h.StockName.Trim(),
            DriverName = h?.DriverName?.Trim(),
            DrivingLicense = h?.DrivingLicense?.Trim(),
            DriverID = h?.DriverID?.Trim(),
            TruckNo = h?.TruckNo?.Trim(),
            StockDeducted = false,
            TotalAmount = totalAmt,
            CreatedDate = DateTime.Now,
            LogLUDateTime = DateTime.Now,
            LogLUBy = actor,
            LogLUByName = actor,
            Details = builtDetails
        };

        db.SerInvStockOuts.Add(so);
        await db.SaveChangesAsync();

        // Đồng bộ liên kết Quote nếu xuất từ báo giá
        if (so.QuoteId.HasValue)
        {
            var quote = await db.SerInvQuotes.FirstOrDefaultAsync(q => q.Id == so.QuoteId.Value);
            if (quote != null)
            {
                quote.StockOutID = so.Id;
                quote.SOStatus = so.Status;
                if (quote.Status == SerInvQuoteStatusCode.Created) quote.Status = SerInvQuoteStatusCode.SOO;
                await db.SaveChangesAsync();
            }
        }

        return Ok(ProjectStockOut(so, includeDetails: true), $"Đã lập phiếu xuất kho {so.StockOutNo}.");
    }

    public Task<SerApiResult<object>> UpdateAsync(SerInvStockOutRequestDto dto, bool serviceMode, string actor) => StockTx.RunAsync(db, () => UpdateCoreAsync(dto, serviceMode, actor), r => r.Ok);

    private async Task<SerApiResult<object>> UpdateCoreAsync(SerInvStockOutRequestDto dto, bool serviceMode, string actor)
    {
        string pfx = serviceMode ? "SerInvStockOut_UpdateServiceDL" : "SerInvStockOut_UpdateDL";
        var h = dto?.Ser_Inv_StockOut;
        var detailsDto = dto?.Lst_Ser_Inv_StockOutDetail;

        if (h == null || h.StockOutID is null or <= 0)
            return Fail(400, $"ErridNCarService.{pfx}_StockOutIDNotFound", "Thiếu StockOutID.");
        var so = await db.SerInvStockOuts.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == h.StockOutID.Value);
        if (so == null)
            return Fail(404, $"ErridNCarService.{pfx}_StockOutIDNotFound", "Không tìm thấy phiếu xuất kho.");

        var expectedType = serviceMode ? SerInvStockOutTypeCode.Service : SerInvStockOutTypeCode.Normal;
        if (so.StockOutType != expectedType)
            return Fail(400, serviceMode ? "ErridNCarService.SerInvStockOut_UpdateServiceDL_InvalidStockOutType" : "ErridNCarService.SerInvStockOut_UpdateDL_StockOutTypeInvalid",
                "Loại phiếu xuất kho không khớp với thao tác cập nhật.");

        if (so.Status != SerInvStockOutStatusCode.Pending)
            return Fail(400, "ErridNCarService.SerInvStockOut_UpdateServiceDL_InvalidStatus", $"Chỉ được sửa phiếu xuất ở trạng thái Mới tạo (hiện tại: {so.StatusText}).");

        if (detailsDto == null || detailsDto.Count == 0)
            return Fail(400, $"ErridNCarService.{pfx}_TableInput_Ser_Inv_StockOutDetail_NullOrEmpty", "Danh sách phụ tùng trống.");
        if (!so.StockOutOrderID.HasValue)
            return Fail(400, $"ErridNCarService.{pfx}_TableSer_Inv_StockOutOrder_NotFound", "Không tìm thấy Yêu cầu xuất kho của Phiếu xuất.");

        var order = await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.Id == so.StockOutOrderID.Value);
        if (order == null)
            return Fail(404, $"ErridNCarService.{pfx}_TableSer_Inv_StockOutOrder_NotFound", "Không tìm thấy Yêu cầu xuất kho của Phiếu xuất.");

        var (orderErr, orderLines, _) = await LoadOrderLinesAsync(order, pfx, so.Id);
        if (orderErr != null) return orderErr;

        var (dtlErr, builtDetails, totalAmt) = ValidateAndBuildDetails(
            detailsDto, order, orderLines, pfx,
            requireActualLocation: false, checkStock: true, alreadyDeductedByPart: null, actor: actor);
        if (dtlErr != null) return dtlErr;

        // Partial-safe header update
        if (h.Description != null) so.Description = h.Description.Trim();
        if (h.StockName != null) so.StockName = h.StockName.Trim();
        if (h.DriverName != null) so.DriverName = h.DriverName.Trim();
        if (h.DrivingLicense != null) so.DrivingLicense = h.DrivingLicense.Trim();
        if (h.DriverID != null) so.DriverID = h.DriverID.Trim();
        if (h.TruckNo != null) so.TruckNo = h.TruckNo.Trim();
        so.TotalAmount = totalAmt;
        so.LogLUDateTime = DateTime.Now;
        so.LogLUBy = actor;
        so.LogLUByName = actor;

        db.SerInvStockOutDetails.RemoveRange(so.Details);
        so.Details.Clear();
        foreach (var d in builtDetails) { d.StockOutId = so.Id; so.Details.Add(d); }

        await db.SaveChangesAsync();
        return Ok(ProjectStockOut(so, includeDetails: true), $"Đã cập nhật phiếu xuất {so.StockOutNo}.");
    }

    public Task<SerApiResult<object>> ExecutingServiceAsync(SerInvStockOutRequestDto dto, string actor) => StockTx.RunAsync(db, () => ExecutingServiceCoreAsync(dto, actor), r => r.Ok);

    private async Task<SerApiResult<object>> ExecutingServiceCoreAsync(SerInvStockOutRequestDto dto, string actor)
    {
        const string pfx = "SerInvStockOut_ExecutingServiceDL";
        var h = dto?.Ser_Inv_StockOut;
        if (h == null || h.StockOutID is null or <= 0)
            return Fail(400, $"ErridNCarService.{pfx}_StockOutIDNotFound", "Thiếu StockOutID.");

        var so = await db.SerInvStockOuts.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == h.StockOutID.Value);
        if (so == null)
            return Fail(404, $"ErridNCarService.{pfx}_StockOutIDNotFound", "Không tìm thấy phiếu xuất kho.");
        if (so.StockOutType != SerInvStockOutTypeCode.Service)
            return Fail(400, $"ErridNCarService.{pfx}_InvalidStockOutType", "Chỉ phiếu xuất dịch vụ (RO) mới chuyển sang Tiến hành.");
        if (so.Status != SerInvStockOutStatusCode.Pending)
            return Fail(400, "ErridNCarService.Ser_Inv_StockOut_UpdateStatusToExecuting", $"Phiếu xuất đang ở trạng thái '{so.StatusText}', không thể chuyển sang Tiến hành.");
        if (!so.StockOutOrderID.HasValue)
            return Fail(400, $"ErridNCarService.{pfx}_TableSer_Inv_StockOutOrder_NotFound", "Thiếu yêu cầu xuất kho.");

        var order = await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.Id == so.StockOutOrderID.Value);
        if (order == null)
            return Fail(404, $"ErridNCarService.{pfx}_TableSer_Inv_StockOutOrder_NotFound", "Không tìm thấy yêu cầu xuất kho.");

        var (orderErr, orderLines, _) = await LoadOrderLinesAsync(order, pfx, so.Id);
        if (orderErr != null) return orderErr;

        // Nếu client gửi kèm chi tiết mới thì cập nhật & validate; nếu không dùng chi tiết đã lưu
        var inputDetails = dto?.Lst_Ser_Inv_StockOutDetail is { Count: > 0 }
            ? dto.Lst_Ser_Inv_StockOutDetail
            : so.Details.Select(d => new SerInvStockOutDetailDto
            {
                PartID = d.PartId, Quantity = d.Quantity, Price = d.Price, VAT = d.VAT,
                PlanLocationID = d.PlanLocationID, ActualLocationID = d.ActualLocationID ?? d.PlanLocationID,
                BalanceLocationID = d.BalanceLocationID, PartPriceId = d.PartPriceId
            }).ToList();

        var (dtlErr, builtDetails, totalAmt) = ValidateAndBuildDetails(
            inputDetails, order, orderLines, pfx,
            requireActualLocation: false, checkStock: !so.StockDeducted, alreadyDeductedByPart: null, actor: actor);
        if (dtlErr != null) return dtlErr;

        if (dto?.Lst_Ser_Inv_StockOutDetail is { Count: > 0 })
        {
            db.SerInvStockOutDetails.RemoveRange(so.Details);
            so.Details.Clear();
            foreach (var d in builtDetails) { d.StockOutId = so.Id; so.Details.Add(d); }
        }

        // Side-effect trừ tồn kho bằng GroupBy(PartId).Sum(...)
        if (!so.StockDeducted)
        {
            await ApplyStockDeltaAsync(so, orderLines, isRestore: false, reasonPrefix: "Tiến hành xuất DV");
            so.StockDeducted = true;
        }

        if (h.Description != null) so.Description = h.Description.Trim();
        so.TotalAmount = totalAmt;
        so.Status = SerInvStockOutStatusCode.Executing;
        so.LogLUDateTime = DateTime.Now;
        so.LogLUBy = actor;
        so.LogLUByName = actor;

        await SyncLinkedRoAndQuoteAfterStockOutAsync(so, order);
        await db.SaveChangesAsync();
        return Ok(ProjectStockOut(so, includeDetails: true), $"Đã chuyển phiếu xuất {so.StockOutNo} sang Tiến hành & trừ tồn kho.");
    }

    public Task<SerApiResult<object>> FinishAsync(SerInvStockOutRequestDto dto, bool serviceMode, string actor) => StockTx.RunAsync(db, () => FinishCoreAsync(dto, serviceMode, actor), r => r.Ok);

    private async Task<SerApiResult<object>> FinishCoreAsync(SerInvStockOutRequestDto dto, bool serviceMode, string actor)
    {
        string pfx = serviceMode ? "SerInvStockOut_FinishServiceDL" : "SerInvStockOut_FinishDL";
        var h = dto?.Ser_Inv_StockOut;
        if (h == null || h.StockOutID is null or <= 0)
            return Fail(400, $"ErridNCarService.{pfx}_StockOutIDNotFound", "Thiếu StockOutID.");

        var so = await db.SerInvStockOuts.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == h.StockOutID.Value);
        if (so == null)
            return Fail(404, $"ErridNCarService.{pfx}_StockOutIDNotFound", "Không tìm thấy phiếu xuất kho.");

        var expectedType = serviceMode ? SerInvStockOutTypeCode.Service : SerInvStockOutTypeCode.Normal;
        if (so.StockOutType != expectedType)
            return Fail(400, $"ErridNCarService.{pfx}_InvalidStockOutType",
                serviceMode ? "Phiếu xuất không phải phiếu xuất dịch vụ." : "Phiếu xuất không phải phiếu xuất thường.");

        if (so.Status is not (SerInvStockOutStatusCode.Pending or SerInvStockOutStatusCode.Executing))
            return Fail(400, "ErridNCarService.Ser_Inv_StockOut_UpdateStatusToFinished",
                $"Phiếu xuất đang ở trạng thái '{so.StatusText}' — chỉ được kết thúc khi đang Chờ xử lý (1) hoặc Đang tiến hành (2).");

        if (!so.StockOutOrderID.HasValue)
            return Fail(400, $"ErridNCarService.{pfx}_TableSer_Inv_StockOutOrder_NotFound", "Thiếu yêu cầu xuất kho.");
        var order = await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.Id == so.StockOutOrderID.Value);
        if (order == null)
            return Fail(404, $"ErridNCarService.{pfx}_TableSer_Inv_StockOutOrder_NotFound", "Không tìm thấy yêu cầu xuất kho.");

        var (orderErr, orderLines, _) = await LoadOrderLinesAsync(order, pfx, so.Id);
        if (orderErr != null) return orderErr;

        // Tính lượng đã trừ trước đó (nếu phiếu DV đã đi qua ExecutingServiceDL)
        Dictionary<int, decimal>? prevDeducted = so.StockDeducted
            ? so.Details.GroupBy(d => d.PartId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity))
            : null;

        var inputDetails = dto?.Lst_Ser_Inv_StockOutDetail is { Count: > 0 }
            ? dto.Lst_Ser_Inv_StockOutDetail
            : so.Details.Select(d => new SerInvStockOutDetailDto
            {
                PartID = d.PartId, Quantity = d.Quantity, Price = d.Price, VAT = d.VAT,
                PlanLocationID = d.PlanLocationID,
                ActualLocationID = !string.IsNullOrWhiteSpace(d.ActualLocationID) ? d.ActualLocationID : d.PlanLocationID,
                BalanceLocationID = d.BalanceLocationID, PartPriceId = d.PartPriceId
            }).ToList();

        var (dtlErr, builtDetails, totalAmt) = ValidateAndBuildDetails(
            inputDetails, order, orderLines, pfx,
            requireActualLocation: !serviceMode,
            checkStock: true,
            alreadyDeductedByPart: prevDeducted,
            actor: actor);
        if (dtlErr != null) return dtlErr;

        // Nếu đã trừ tồn trước đó và chi tiết thay đổi số lượng -> hoàn tồn cũ rồi trừ tồn mới (chống sai lệch)
        if (so.StockDeducted && dto?.Lst_Ser_Inv_StockOutDetail is { Count: > 0 })
        {
            await ApplyStockDeltaAsync(so, orderLines, isRestore: true, reasonPrefix: "Điều chỉnh trước kết thúc");
            so.StockDeducted = false;
        }

        if (dto?.Lst_Ser_Inv_StockOutDetail is { Count: > 0 })
        {
            db.SerInvStockOutDetails.RemoveRange(so.Details);
            so.Details.Clear();
            foreach (var d in builtDetails) { d.StockOutId = so.Id; so.Details.Add(d); }
        }
        else
        {
            foreach (var d in so.Details)
                if (string.IsNullOrWhiteSpace(d.ActualLocationID)) d.ActualLocationID = d.PlanLocationID;
        }

        // Side-effect trừ tồn kho 1 lần duy nhất (idempotent nhờ StockDeducted)
        if (!so.StockDeducted)
        {
            await ApplyStockDeltaAsync(so, orderLines, isRestore: false, reasonPrefix: serviceMode ? "Xuất kho DV" : "Xuất kho bán lẻ");
            so.StockDeducted = true;
        }

        if (h.Description != null) so.Description = h.Description.Trim();
        so.TotalAmount = totalAmt;
        so.Status = SerInvStockOutStatusCode.Finished;
        so.LogLUDateTime = DateTime.Now;
        so.LogLUBy = actor;
        so.LogLUByName = actor;
        // Còn thiếu thì lệnh mở tiếp để xuất nốt.
        order.Status = orderLines.All(l => l.Value.OrderQty <= builtDetails.Where(d => d.PartId == l.Key).Sum(d => d.Quantity)) ? "FNS" : "CRE";

        await SyncLinkedRoAndQuoteAfterStockOutAsync(so, order);
        await db.SaveChangesAsync();
        return Ok(ProjectStockOut(so, includeDetails: true), $"Đã kết thúc phiếu xuất kho {so.StockOutNo} & cập nhật tồn kho.");
    }

    public Task<SerApiResult<object>> RevertServiceAsync(SerInvStockOutRequestDto dto, string actor) => StockTx.RunAsync(db, () => RevertServiceCoreAsync(dto, actor), r => r.Ok);

    private async Task<SerApiResult<object>> RevertServiceCoreAsync(SerInvStockOutRequestDto dto, string actor)
    {
        const string pfx = "SerInvStockOut_RevertServiceDL";
        var h = dto?.Ser_Inv_StockOut;
        if (h == null || h.StockOutID is null or <= 0)
            return Fail(400, $"ErridNCarService.{pfx}_StockOutIDNotFound", "Thiếu StockOutID.");

        var so = await db.SerInvStockOuts.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == h.StockOutID.Value);
        if (so == null)
            return Fail(404, $"ErridNCarService.{pfx}_StockOutIDNotFound", "Không tìm thấy phiếu xuất kho.");
        if (so.StockOutType != SerInvStockOutTypeCode.Service)
            return Fail(400, $"ErridNCarService.{pfx}_InvalidStockOutType", "Chỉ phiếu xuất dịch vụ (RO) mới được hoàn tác về Mới tạo.");
        if (so.Status is not (SerInvStockOutStatusCode.Executing or SerInvStockOutStatusCode.Finished))
            return Fail(400, "ErridNCarService.Ser_Inv_StockOut_UpdateStatusToPending", $"Phiếu xuất ở trạng thái '{so.StatusText}' — không thể hoàn tác.");

        // Guard RO: Không cho hoàn tác xuất kho nếu RO đã quyết toán (PAID) hoặc đã giao xe (FNS)
        if (so.ROId.HasValue)
        {
            var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == so.ROId.Value);
            if (ro != null && ro.Status is ROStatus.Paid or ROStatus.Finished)
                return Fail(400, "ErridNCarService.SerInvStockOut_RevertServiceDL_ROAlreadyPaidOrFinished",
                    $"Lệnh {ro.Code} đã thanh toán/giao xe — không được phép hoàn tác xuất kho.");
        }

        // Side-effect hoàn tồn kho!
        if (so.StockDeducted)
        {
            await ApplyStockDeltaAsync(so, null, isRestore: true, reasonPrefix: "Hoàn tác xuất DV");
            so.StockDeducted = false;
        }

        so.Status = SerInvStockOutStatusCode.Pending;
        if (h.Description != null) so.Description = h.Description.Trim();
        so.LogLUDateTime = DateTime.Now;
        so.LogLUBy = actor;
        so.LogLUByName = actor;
        foreach (var d in so.Details) d.ActualLocationID = d.PlanLocationID;

        if (so.StockOutOrderID.HasValue)
        {
            var order = await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.Id == so.StockOutOrderID.Value);
            if (order != null) order.Status = "CRE";
        }

        await db.SaveChangesAsync();
        return Ok(ProjectStockOut(so, includeDetails: true), $"Đã hoàn tác phiếu xuất {so.StockOutNo} về Mới tạo & hoàn tồn kho.");
    }

    public Task<SerApiResult<object>> RejectAsync(int stockOutId, string? note, string actor) => StockTx.RunAsync(db, () => RejectCoreAsync(stockOutId, note, actor), r => r.Ok);

    private async Task<SerApiResult<object>> RejectCoreAsync(int stockOutId, string? note, string actor)
    {
        if (string.IsNullOrWhiteSpace(note))
            return Fail(400, "ErridNCarService.SerInvStockOut_RejectDL_InvalideNoteNullOrEmpty", "Chưa nhập Lý do hủy phiếu xuất.");
        if (stockOutId <= 0)
            return Fail(400, "ErridNCarService.Ser_Inv_StockOut_Reject", "Thiếu StockOutID.");

        var so = await db.SerInvStockOuts.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == stockOutId);
        if (so == null)
            return Fail(404, "ErridNCarService.Ser_Inv_StockOut_Reject", "Không tìm thấy phiếu xuất kho.");
        if (so.Status == SerInvStockOutStatusCode.Reject)
            return Fail(400, "ErridNCarService.Ser_Inv_StockOut_RejectCurrent", "Phiếu xuất đã được hủy trước đó.");

        if (so.ROId.HasValue)
        {
            var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == so.ROId.Value);
            if (ro != null && ro.Status is ROStatus.Paid or ROStatus.Finished)
                return Fail(400, "ErridNCarService.Ser_Inv_StockOut_Reject_ROStatusNotMatch",
                    $"Lệnh {ro.Code} đã thanh toán/giao xe — không thể hủy phiếu xuất kho.");
        }

        // Side-effect hoàn tồn kho nếu phiếu đã trừ tồn!
        if (so.StockDeducted)
        {
            await ApplyStockDeltaAsync(so, null, isRestore: true, reasonPrefix: "Hủy phiếu xuất");
            so.StockDeducted = false;
        }

        so.Status = SerInvStockOutStatusCode.Reject;
        so.RejectBy = actor;
        so.RejectDate = DateTime.Now;
        so.RejectDescription = note.Trim();
        so.LogLUDateTime = DateTime.Now;
        so.LogLUBy = actor;
        so.LogLUByName = actor;

        if (so.StockOutOrderID.HasValue)
        {
            var order = await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.Id == so.StockOutOrderID.Value);
            if (order != null) order.Status = "CRE";
        }
        if (so.QuoteId.HasValue)
        {
            var quote = await db.SerInvQuotes.FirstOrDefaultAsync(q => q.Id == so.QuoteId.Value);
            if (quote != null)
            {
                quote.Status = SerInvQuoteStatusCode.SORejected;
                quote.SOStatus = SerInvStockOutStatusCode.Reject;
            }
        }

        await db.SaveChangesAsync();
        return Ok(ProjectStockOut(so, includeDetails: true), $"Đã hủy phiếu xuất {so.StockOutNo} & hoàn tồn kho (nếu đã xuất).");
    }

    public Task<SerApiResult<object>> DeleteAsync(int stockOutId) => StockTx.RunAsync(db, () => DeleteCoreAsync(stockOutId), r => r.Ok);

    private async Task<SerApiResult<object>> DeleteCoreAsync(int stockOutId)
    {
        if (stockOutId <= 0)
            return Fail(400, "ErridNCarService.Ser_Inv_StockOut_Delete", "Thiếu StockOutID.");
        var so = await db.SerInvStockOuts.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == stockOutId);
        if (so == null)
            return Fail(404, "ErridNCarService.Ser_Inv_StockOut_Delete", "Không tìm thấy phiếu xuất kho.");

        if (so.Status != SerInvStockOutStatusCode.Pending || so.StockDeducted)
            return Fail(400, "ErridNCarService.Ser_Inv_StockOut_Delete",
                $"Chỉ được xóa phiếu xuất ở trạng thái Mới tạo chưa trừ tồn (hiện tại: {so.StatusText}).");

        var quoteId = so.QuoteId;
        db.SerInvStockOutDetails.RemoveRange(so.Details);
        db.SerInvStockOuts.Remove(so);
        if (quoteId.HasValue)
        {
            var quote = await db.SerInvQuotes.FirstOrDefaultAsync(q => q.Id == quoteId.Value);
            if (quote != null && quote.StockOutID == stockOutId)
            {
                quote.StockOutID = null;
                quote.SOStatus = null;
                if (quote.Status != SerInvQuoteStatusCode.Rejected)
                    quote.Status = quote.StockOutOrderID.HasValue ? SerInvQuoteStatusCode.SOO : SerInvQuoteStatusCode.Created;
            }
        }

        await db.SaveChangesAsync();
        return Ok(new { stockOutID = stockOutId, deleted = true }, $"Đã xóa phiếu xuất {so.StockOutNo}.");
    }

    public async Task<SerApiResult<string>> BuildExportCsvAsync(
        string? stockOutNo, string? stockOutOrderNo, string? dealerCode,
        DateTime? dateFrom, DateTime? dateTo, string? stockOutType,
        string? flagPending, string? flagExcuting, string? flagFinished, string? flagAdjustment, string? flagReject)
    {
        var data = await SearchAsync(stockOutNo, stockOutOrderNo, dealerCode, dateFrom, dateTo, stockOutType,
            flagPending, flagExcuting, flagFinished, flagAdjustment, flagReject, 0, 500);
        var sb = new StringBuilder();
        sb.AppendLine("StockOutID,StockOutNo,DealerCode,StockOutType,StockOutOrderNo,RONo,QuoteNo,PlateNo,CusName,StockOutTime,Status,TotalAmount,StaffID");
        foreach (dynamic r in data.Items)
        {
            sb.AppendLine(string.Join(",", new[]
            {
                Csv(r.stockOutID), Csv(r.stockOutNo), Csv(r.dealerCode), Csv(r.stockOutTypeText),
                Csv(r.stockOutOrderNo), Csv(r.roNo), Csv(r.quoteNo), Csv(r.plateNo), Csv(r.cusName),
                Csv(r.stockOutTime), Csv(r.statusText), Csv(r.totalAmount), Csv(r.staffID)
            }));
        }
        return new(true, 200, "0", null, sb.ToString());
    }

    public async Task<SerApiResult<object>> BuildPrintDataAsync(int stockOutId, string reportType, string errPrefix)
    {
        if (stockOutId <= 0)
            return Fail(400, $"ErridNCarService.{errPrefix}_StockOutIDEmpty", "Thiếu StockOutID.");
        var so = await db.SerInvStockOuts.Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == stockOutId);
        if (so == null)
            return Fail(404, $"ErridNCarService.{errPrefix}_StockOutIDNotFound", "Không tìm thấy phiếu xuất kho.");
        return Ok(new { reportType, printedAt = DateTime.Now, data = ProjectStockOut(so, includeDetails: true) });
    }

    // ===== Helpers =====

    private record OrderLineInfo(Part Part, decimal OrderQty, decimal Price, decimal Vat, string? PartPriceId, decimal Held = 0m);
    private record OrderMeta(int? CusId, string? CusName, string? Address, string? Tel, string? Mobile, string? PlateNo);

    private async Task<(SerApiResult<object>? err, Dictionary<int, OrderLineInfo> lines, OrderMeta meta)> LoadOrderLinesAsync(
        SerStockOutOrder order, string errPrefix, int? exceptStockOutId = null)
    {
        var loaded = await LoadRequestedLinesAsync(order, errPrefix);
        if (loaded.err != null) return loaded;

        // Số còn được xuất = số yêu cầu trừ phần các phiếu khác của lệnh này (và quyết toán RO) đã nhận.
        var others = (await db.SerInvStockOutDetails.AsNoTracking()
                .Where(d => db.SerInvStockOuts.Any(s => s.Id == d.StockOutId && s.StockOutOrderID == order.Id && s.Id != exceptStockOutId && s.Status != SerInvStockOutStatusCode.Reject))
                .Select(d => new { d.PartId, d.Quantity }).ToListAsync())
            .GroupBy(d => d.PartId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var direct = order.ROId > 0
            ? (await db.StockMoves.AsNoTracking().Where(m => m.ROId == order.ROId && !db.SerInvStockOuts.Any(s => s.StockOutNo == m.RefNo)).Select(m => new { m.PartId, m.Delta }).ToListAsync())
                .GroupBy(m => m.PartId).ToDictionary(g => g.Key, g => -g.Sum(x => x.Delta))
            : [];
        var requestId = order.RequestOrderId;
        var held = await PartStock.ReservedByOthersAsync(db, loaded.lines.Keys, order.ROId > 0 ? order.ROId : null, order.QuoteId, requestId);
        foreach (var (id, l) in loaded.lines.ToList())
            loaded.lines[id] = l with { OrderQty = Math.Max(0m, l.OrderQty - others.GetValueOrDefault(id) - direct.GetValueOrDefault(id)), Held = held.GetValueOrDefault(id) };
        return loaded;
    }

    private async Task<(SerApiResult<object>? err, Dictionary<int, OrderLineInfo> lines, OrderMeta meta)> LoadRequestedLinesAsync(
        SerStockOutOrder order, string errPrefix)
    {
        var result = new Dictionary<int, OrderLineInfo>();

        if (order.RequestOrderId is > 0 && order.ROId <= 0 && order.QuoteId is not > 0)
        {
            var rq = await db.SerInvStockOutOrders.AsNoTracking().Include(x => x.Details).FirstOrDefaultAsync(x => x.Id == order.RequestOrderId);
            var ids = rq?.Details.Select(d => d.PartID).ToList() ?? [];
            var map = await db.Parts.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
            foreach (var g in (rq?.Details ?? []).GroupBy(d => d.PartID))
                if (map.TryGetValue(g.Key, out var p)) result[g.Key] = new OrderLineInfo(p, g.Sum(x => x.OrderQuantity), g.First().Price, g.First().VAT, g.First().PartPriceID);
            return (result.Count == 0 ? Fail(400, $"ErridNCarService.{errPrefix}_TableSer_Inv_StockOutOrderDetail_NotFoundAnyPart", "Lệnh xuất kho không có phụ tùng nào còn trong danh mục.") : null,
                result, new(rq?.CusID, rq?.CusName, null, null, null, rq?.PlateNo));
        }

        if (order.StockOutType == SerInvStockOutTypeCode.Service || order.ROId > 0)
        {
            var ro = await db.ROs.Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines)
                .FirstOrDefaultAsync(r => r.Id == order.ROId);
            if (ro == null)
                return (Fail(404, $"ErridNCarService.{errPrefix}_ROIDNotFound", "Không tìm thấy RO liên kết yêu cầu xuất kho."), result, new(null, null, null, null, null, null));

            var partLines = ro.Lines.Where(l => l.Type == LineType.Part).ToList();
            if (partLines.Count == 0)
                return (Fail(400, $"ErridNCarService.{errPrefix}_TableSer_Inv_StockOutOrderDetail_NotFoundAnyPart", "RO không có hạng mục phụ tùng để xuất kho."), result, new(null, null, null, null, null, null));

            foreach (var l in partLines)
            {
                Part? part = null;
                if (l.PartId.HasValue)
                    part = await db.Parts.FirstOrDefaultAsync(p => p.Id == l.PartId.Value);
                if (part == null && !string.IsNullOrWhiteSpace(l.ItemCode))
                    part = await db.Parts.FirstOrDefaultAsync(p => p.Code == l.ItemCode);
                if (part == null) continue;

                var need = l.Quantity > 0 ? l.Quantity : l.Need;   // cùng số với quyết toán và tiền trên RO
                if (result.TryGetValue(part.Id, out var ex))
                    result[part.Id] = ex with { OrderQty = ex.OrderQty + need };
                else
                    result[part.Id] = new OrderLineInfo(part, need, l.UnitPrice > 0 ? l.UnitPrice : part.Price, l.VAT, l.PartPriceId);
            }

            if (result.Count == 0)
                return (Fail(400, $"ErridNCarService.{errPrefix}_TableSer_Inv_StockOutOrderDetail_NotFoundAnyPart", "Không khớp được mã phụ tùng nào của RO trong kho."), result, new(null, null, null, null, null, null));

            var meta = new OrderMeta(ro.CustomerId, ro.CusName ?? ro.Customer?.Name, ro.CusAddress ?? ro.Customer?.Address,
                ro.CusTel ?? ro.Customer?.Tel, ro.CusMobile ?? ro.Customer?.Mobile ?? ro.Customer?.Phone, ro.PlateNo ?? ro.Car?.Plate);
            return (null, result, meta);
        }
        else
        {
            if (!order.QuoteId.HasValue)
                return (Fail(400, $"ErridNCarService.{errPrefix}_TableSer_Inv_StockOutOrderDetail_NotFoundAnyPart", "Yêu cầu xuất thường chưa gắn báo giá."), result, new(null, null, null, null, null, null));

            var quote = await db.SerInvQuotes.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == order.QuoteId.Value);
            if (quote == null || quote.Items.Count == 0)
                return (Fail(400, $"ErridNCarService.{errPrefix}_TableSer_Inv_StockOutOrderDetail_NotFoundAnyPart", "Báo giá không có danh sách phụ tùng."), result, new(null, null, null, null, null, null));

            var pIds = quote.Items.Select(i => i.PartId).Distinct().ToList();
            var partsMap = await db.Parts.Where(p => pIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
            if (quote.ROId.HasValue)
                return (Fail(400, $"ErridNCarService.{errPrefix}_QuoteConvertedToRO", $"Báo giá {quote.QuoteNo} đã chuyển thành RO {quote.RONo}. Hãy xuất kho theo RO."), result, new(null, null, null, null, null, null));
            foreach (var it in quote.Items)
            {
                if (!partsMap.TryGetValue(it.PartId, out var part)) continue;
                if (result.TryGetValue(part.Id, out var ex))
                    result[part.Id] = ex with { OrderQty = ex.OrderQty + it.Quantity };
                else
                    result[part.Id] = new OrderLineInfo(part, it.Quantity, it.Price, it.VAT, it.PartPriceId);
            }

            if (result.Count == 0)
                return (Fail(400, $"ErridNCarService.{errPrefix}_TableSer_Inv_StockOutOrderDetail_NotFoundAnyPart", "Không tìm thấy phụ tùng của báo giá trong kho."), result, new(null, null, null, null, null, null));

            var meta = new OrderMeta(quote.CusId, quote.CusName, quote.Address, quote.Tel, quote.Mobile ?? quote.Phone, null);
            return (null, result, meta);
        }
    }

    private static (SerApiResult<object>? err, List<SerInvStockOutDetail> details, decimal totalAmt) ValidateAndBuildDetails(
        List<SerInvStockOutDetailDto> inputDetails,
        SerStockOutOrder order,
        Dictionary<int, OrderLineInfo> orderLines,
        string errPrefix,
        bool requireActualLocation,
        bool checkStock,
        Dictionary<int, decimal>? alreadyDeductedByPart,
        string actor)
    {
        var built = new List<SerInvStockOutDetail>();
        decimal totalAmt = 0m;
        int idx = 1;

        foreach (var d in inputDetails)
        {
            if (d.PartID is null or <= 0)
                return (Fail(400, $"ErridNCarService.{errPrefix}_PartIDInvalidNullOrEmpty", "PartID không được trống."), [], 0);
            if (!orderLines.TryGetValue(d.PartID.Value, out var ord))
            {
                var notBelongErr = errPrefix.Contains("Create") || errPrefix.Contains("FinishDL")
                    ? $"ErridNCarService.{errPrefix}_PartIDNotBelongToStockOutOrder"
                    : $"ErridNCarService.{errPrefix}_PartIDNotBelongToStockOut";
                return (Fail(400, notBelongErr, $"Phụ tùng PartID={d.PartID.Value} không thuộc yêu cầu xuất kho {order.OrderNo}."), [], 0);
            }
            if (!d.Quantity.HasValue)
                return (Fail(400, $"ErridNCarService.{errPrefix}_QuantityInvalidNullOrEmpty", $"Chưa nhập số lượng cho phụ tùng {ord.Part.Code}."), [], 0);
            if (d.Quantity.Value <= 0)
                return (Fail(400, $"ErridNCarService.{errPrefix}_QuantityInvalidValue", $"Số lượng xuất của {ord.Part.Code} phải > 0."), [], 0);
            if (d.Price is < 0)
                return (Fail(400, $"ErridNCarService.{errPrefix}_PriceInvalidNullOrEmpty", $"Đơn giá xuất kho không hợp lệ cho {ord.Part.Code}."), [], 0);
            if (!d.VAT.HasValue || d.VAT.Value < 0 || d.VAT.Value > 100)
                return (Fail(400, $"ErridNCarService.{errPrefix}_VATInvalidNullOrEmpty", $"VAT không hợp lệ cho {ord.Part.Code}."), [], 0);

            var planLoc = d.PlanLocationID?.Trim();
            var actualLoc = d.ActualLocationID?.Trim();
            if (!requireActualLocation && string.IsNullOrWhiteSpace(planLoc))
                return (Fail(400, $"ErridNCarService.{errPrefix}_PlanLocationIDInvalidNullOrEmpty", $"Chưa nhập vị trí dự kiến cho {ord.Part.Code}."), [], 0);
            if (requireActualLocation && string.IsNullOrWhiteSpace(actualLoc))
                return (Fail(400, $"ErridNCarService.{errPrefix}_ActualLocationIDInvalidNullOrEmpty", $"Chưa nhập vị trí thực tế cho {ord.Part.Code}."), [], 0);

            var lineAmt = RoundVnd(d.Quantity.Value * ord.Price * (1m + d.VAT.Value / 100m));
            totalAmt += lineAmt;

            built.Add(new SerInvStockOutDetail
            {
                StockOutDetailIndex = idx++,
                DealerCode = order.DealerCode,
                StockOutOrderID = order.Id,
                StockOutOrderNo = order.OrderNo,
                PartId = ord.Part.Id,
                PartCode = ord.Part.Code,
                VieName = ord.Part.Name,
                Unit = ord.Part.Unit,
                FlagInTST = ord.Part.FlagInTST,
                Quantity = d.Quantity.Value,
                OrderQuantity = ord.OrderQty,
                InStockQuantity = PartStock.Qty(ord.Part),
                Price = ord.Price,   // giá theo RO/báo giá, không nhận số client gửi
                PartPriceId = d.PartPriceId?.Trim() ?? ord.PartPriceId,
                PartPrice = ord.Part.Price,
                VAT = d.VAT.Value,
                PartVAT = ord.Part.VAT,
                PlanLocationID = planLoc ?? actualLoc,
                BalanceLocationID = d.BalanceLocationID?.Trim() ?? ord.Part.BalanceLocationCode ?? planLoc,
                ActualLocationID = !string.IsNullOrWhiteSpace(actualLoc) ? actualLoc : planLoc,
                Amount = lineAmt,
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            });
        }

        // BẮT BUỘC: GroupBy(PartId).Sum(Quantity) — CHỐNG vượt số lượng đặt VÀ CHỐNG xuất âm tồn kho khi nhiều dòng trùng PartId!
        var groupedByPart = built.GroupBy(x => x.PartId).Select(g => new { PartId = g.Key, SumQty = g.Sum(x => x.Quantity) });
        foreach (var grp in groupedByPart)
        {
            var ord = orderLines[grp.PartId];
            if (grp.SumQty > ord.OrderQty)
                return (Fail(400, $"ErridNCarService.{errPrefix}_OutQuantityOverOrderQuantity",
                    $"Tổng số lượng xuất phụ tùng '{ord.Part.Code}' ({grp.SumQty}) vượt quá số lượng yêu cầu ({ord.OrderQty})."), [], 0);

            if (checkStock)
            {
                var prev = alreadyDeductedByPart != null && alreadyDeductedByPart.TryGetValue(grp.PartId, out var pQty) ? pQty : 0m;
                var available = Math.Max(0m, PartStock.Qty(ord.Part) + prev - ord.Held);
                if (grp.SumQty > available)
                    return (Fail(400, "ErridNCarService.SerInvStockOut_InStockNotEnough",
                        $"Tồn kho phụ tùng '{ord.Part.Code}' không đủ (khả dụng {available:0.##}, tổng cần xuất {grp.SumQty:0.##}{(ord.Held > 0 ? $", đang giữ {ord.Held:0.##} cho lệnh lập trước" : "")})."), [], 0);
            }
        }

        return (null, built, RoundVnd(totalAmt));
    }

    private async Task ApplyStockDeltaAsync(SerInvStockOut so, Dictionary<int, OrderLineInfo>? orderLines, bool isRestore, string reasonPrefix)
    {
        if (isRestore)
        {
            // Xóa bút toán kho cũ trong db.StockOuts khi hoàn tác / hủy / sửa trước hoàn thành
            var oldLedgers = await db.StockOuts.Where(s => s.Code == so.StockOutNo).ToListAsync();
            if (oldLedgers.Count > 0) db.StockOuts.RemoveRange(oldLedgers);
        }

        var grouped = so.Details.GroupBy(d => d.PartId)
            .Select(g => new { PartId = g.Key, SumQty = g.Sum(x => x.Quantity), Price = g.First().Price })
            .ToList();

        var partIds = grouped.Select(x => x.PartId).ToList();
        var parts = await db.Parts.Where(p => partIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);

        foreach (var g in grouped)
        {
            if (!parts.TryGetValue(g.PartId, out var part)) continue;
            PartStock.Move(db, part, isRestore ? g.SumQty : -g.SumQty, isRestore ? StockMoveKind.Undo : StockMoveKind.Out, so.StockOutNo, so.LogLUBy, so.ROId, $"{reasonPrefix} ({so.StockOutNo})");
            if (!isRestore)
            {
                // Ghi bút toán kho vào bảng StockOuts để đồng bộ Dashboard / Inventory ledger
                db.StockOuts.Add(new StockOut
                {
                    Code = so.StockOutNo,
                    PartId = part.Id,
                    PartName = part.Name,
                    Quantity = (int)Math.Round(g.SumQty, MidpointRounding.AwayFromZero),
                    UnitPrice = g.Price,
                    ROId = so.ROId,
                    ROCode = so.RONo,
                    Reason = $"{reasonPrefix} ({so.StockOutNo})",
                    CreatedAt = DateTime.Now
                });
            }
        }
        await SyncRequestAsync(so, isRestore);
    }

    /// <summary>Lệnh yêu cầu (giữ hàng) đi theo phiếu xuất: xuất tới đâu nhả giữ tới đó, hoàn tác thì giữ lại.</summary>
    private async Task SyncRequestAsync(SerInvStockOut so, bool isRestore)
    {
        var soo = so.StockOutOrderID.HasValue ? await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.Id == so.StockOutOrderID.Value) : null;
        var requests = await db.SerInvStockOutOrders.Include(o => o.Details)
            .Where(o => (soo != null && o.Id == soo.RequestOrderId) || (so.ROId != null && o.ROID == so.ROId) || (so.QuoteId != null && o.QuoteID == so.QuoteId))
            .Where(o => o.Status != "3").OrderBy(o => o.Id).ToListAsync();
        foreach (var g in so.Details.GroupBy(d => d.PartId))
        {
            var left = g.Sum(x => x.Quantity);
            foreach (var d in requests.SelectMany(o => o.Details).Where(d => d.PartID == g.Key))
            {
                var take = Math.Min(left, isRestore ? d.SOQuantity : Math.Max(0m, d.OrderQuantity - d.SOQuantity));
                d.SOQuantity += isRestore ? -take : take;
                left -= take;
            }
        }
        foreach (var o in requests)
        {
            o.Status = o.Details.All(d => d.SOQuantity >= d.OrderQuantity) ? "7" : "1";
            o.StockOutID = isRestore ? null : so.Id;
        }
    }

    private async Task SyncLinkedRoAndQuoteAfterStockOutAsync(SerInvStockOut so, SerStockOutOrder order)
    {
        // Đồng bộ trạng thái Báo giá nếu xuất thường
        if (so.QuoteId.HasValue)
        {
            var quote = await db.SerInvQuotes.FirstOrDefaultAsync(q => q.Id == so.QuoteId.Value);
            if (quote != null)
            {
                quote.StockOutID = so.Id;
                quote.SOStatus = so.Status;
                if (so.Status == SerInvStockOutStatusCode.Finished)
                    quote.Status = SerInvQuoteStatusCode.SO;
            }
        }

        // Đồng bộ Wave 1 RepairOrder nếu xuất dịch vụ (RO)
        if (so.ROId.HasValue)
        {
            var ro = await db.ROs.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == so.ROId.Value);
            if (ro != null)
            {
                ro.StockOutOrderID = order.Id.ToString();
                // Chỉ HRO → INGA, và bắt buộc đã phân công KTV; không nhảy cóc từ CRE/PRT/W4P/HPA.
                if (ro.Status == ROStatus.HasRO && !string.IsNullOrWhiteSpace(ro.Technician))
                {
                    RoStatusFlow.Move(db, ro, ROStatus.InGarage, ro.ModifyBy, "Đã xuất kho phụ tùng");
                }
                var partIds = ro.Lines.Where(l => l.PartId.HasValue).Select(l => l.PartId!.Value).Distinct().ToList();
                var partStocks = await db.Parts.Where(p => partIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, PartStock.Qty);
                foreach (var l in ro.Lines.Where(x => x.Type == LineType.Part && x.PartId.HasValue))
                {
                    if (partStocks.TryGetValue(l.PartId!.Value, out var onHand))
                        l.InventoryQuantity = onHand;
                }
            }
        }
    }

    private static string Csv(object? v)
    {
        var s = v is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : (v?.ToString() ?? "");
        return (s.Contains(',') || s.Contains('"') || s.Contains('\n')) ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
    }
}
