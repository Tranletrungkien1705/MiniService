using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerInvQuoteHeaderDto
{
    public int? QuoteID { get; set; }
    public string? DealerCode { get; set; }
    public int? CusID { get; set; }
    public string? ReceiveName { get; set; }
    public string? PaymentMethod { get; set; }
    public string? Remark { get; set; }
    public string? Note { get; set; }
    public string? Creator { get; set; }
}

public class SerInvQuoteItemDto
{
    public int? ItemID { get; set; }
    public int? PartID { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? Price { get; set; }
    public decimal? Factor { get; set; }
    public decimal? DiscountRate { get; set; }
    public decimal? VAT { get; set; }
    public string? PartPriceId { get; set; }
    public string? Note { get; set; }
}

public class SerInvQuoteCreateUpdateDto
{
    public SerInvQuoteHeaderDto? Ser_Inv_Quote { get; set; }
    public List<SerInvQuoteItemDto>? Lst_Ser_Inv_QuotePartItems { get; set; }
}

public interface ISerInvQuoteService
{
    Task<SerPagedData<object>> SearchAsync(
        string? quoteNo, string? cusName, string? dealerCode,
        DateTime? createdFrom, DateTime? createdTo,
        string? flagCreated, string? flagSoo, string? flagSo, string? flagSoAdjusted, string? flagSoRejected,
        bool scopeDealer, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByQuoteIdAsync(int quoteId);
    Task<SerApiResult<object>> CreateAsync(SerInvQuoteCreateUpdateDto dto, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerInvQuoteCreateUpdateDto dto, string actor);
    Task<SerApiResult<object>> DeleteAsync(int quoteId);
    Task<SerApiResult<object>> CancelAsync(int quoteId, string? note, string actor);
    Task<SerApiResult<object>> CreateStockOutOrderAsync(int quoteId, string actor);
    Task<SerApiResult<object>> ConvertToRoAsync(int quoteId, int carId, string actor);
    Task<SerApiResult<object>> BuildPrintDataAsync(int quoteId, string reportType, string errPrefix);
    Task<SerApiResult<string>> BuildExportCsvAsync(int quoteId, string errPrefix);
}

/// <summary>
/// Port 1:1 SerInvQuoteController.cs (27 actions + workflow chuyển SOO/RO — Ser_Inv_Quote &amp; Ser_Inv_QuotePartItems 45 cột).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerInvQuoteController.cs
/// </summary>
public class SerInvQuoteService(AppDbContext db) : ISerInvQuoteService
{
    private static SerApiResult<object> Fail(int status, string errCode, string msg)
        => new(false, status, errCode, msg, null);

    private static SerApiResult<object> Ok(object data, string? msg = null)
        => new(true, 200, "0", msg, data);

    private static decimal RoundVnd(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

    public static object ProjectQuote(SerInvQuote q, bool includeItems = true)
    {
        var header = new
        {
            quoteID = q.Id,
            quoteNo = q.QuoteNo,
            dealerCode = q.DealerCode,
            creator = q.Creator,
            createdBy = q.CreatedBy,
            createdByName = q.CreatedByName,
            createdDate = q.CreatedDate,
            remark = q.Remark,
            status = q.Status,
            statusValue = q.StatusValue,
            statusText = q.StatusText,
            isActive = q.IsActive,
            note = q.Note,
            cusID = q.CusId,
            cusName = q.CusName,
            address = q.Address,
            phone = q.Phone,
            tel = q.Tel,
            mobile = q.Mobile,
            fax = q.Fax,
            idCardNo = q.IDCardNo,
            receiveName = q.ReceiveName,
            paymentMethod = q.PaymentMethod,
            totalBeforeVat = q.TotalBeforeVat,
            totalVat = q.TotalVat,
            sumAmount = q.SumAmount,
            stockOutOrderID = q.StockOutOrderID,
            stockOutOrderNo = q.StockOutOrderNo,
            stockOutID = q.StockOutID,
            soStatus = q.SOStatus,
            roID = q.ROId,
            roNo = q.RONo,
            logLUDateTime = q.LogLUDateTime,
            logLUBy = q.LogLUBy
        };
        if (!includeItems) return header;

        var items = q.Items.OrderBy(i => i.Id).Select(i => new
        {
            itemID = i.Id,
            quoteID = i.QuoteId,
            partID = i.PartId,
            partCode = i.PartCode,
            vieName = i.VieName,
            unit = i.Unit,
            partPriceId = i.PartPriceId,
            quantity = i.Quantity,
            price = i.Price,
            factor = i.Factor,
            discountRate = i.DiscountRate,
            vat = i.VAT,
            amount = i.Amount,
            note = i.Note,
            flagInTST = i.FlagInTST,
            inventoryQuantity = i.InventoryQuantity
        }).ToList();

        return new { ser_Inv_Quote = header, lst_Ser_Inv_QuotePartItems = items };
    }

    public async Task<SerPagedData<object>> SearchAsync(
        string? quoteNo, string? cusName, string? dealerCode,
        DateTime? createdFrom, DateTime? createdTo,
        string? flagCreated, string? flagSoo, string? flagSo, string? flagSoAdjusted, string? flagSoRejected,
        bool scopeDealer, int pageIndex, int pageSize)
    {
        pageIndex = Math.Max(0, pageIndex);
        pageSize = pageSize <= 0 ? 10 : Math.Min(pageSize, 500);

        var q = db.SerInvQuotes.AsNoTracking().AsQueryable();

        // Exact match DealerCode
        if (scopeDealer && !string.IsNullOrWhiteSpace(dealerCode))
            q = q.Where(x => x.DealerCode == dealerCode.Trim());
        else if (!scopeDealer && !string.IsNullOrWhiteSpace(dealerCode))
            q = q.Where(x => x.DealerCode == dealerCode.Trim());

        // Tìm kiếm tự do QuoteNo & CusName dùng EF.Functions.Like
        if (!string.IsNullOrWhiteSpace(quoteNo))
        {
            var pat = SerCustomerCarService.LikePat(quoteNo);
            q = q.Where(x => EF.Functions.Like(x.QuoteNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = SerCustomerCarService.LikePat(cusName);
            q = q.Where(x => EF.Functions.Like(x.CusName ?? "", pat, "\\"));
        }
        if (createdFrom.HasValue)
            q = q.Where(x => x.CreatedDate >= createdFrom.Value.Date);
        if (createdTo.HasValue)
            q = q.Where(x => x.CreatedDate < createdTo.Value.Date.AddDays(1));

        // Lọc exact IN theo 5 cờ trạng thái nguồn SerInvQuoteController.cs#L176-212
        var statusSet = new List<string>();
        if (flagCreated == "1") statusSet.Add(SerInvQuoteStatusCode.Created);
        if (flagSoo == "1") statusSet.Add(SerInvQuoteStatusCode.SOO);
        if (flagSo == "1") statusSet.Add(SerInvQuoteStatusCode.SO);
        if (flagSoAdjusted == "1") statusSet.Add(SerInvQuoteStatusCode.SOAdjusted);
        if (flagSoRejected == "1") statusSet.Add(SerInvQuoteStatusCode.SORejected);
        if (statusSet.Count > 0)
            q = q.Where(x => statusSet.Contains(x.Status));

        var total = await q.CountAsync();
        var list = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = (int)Math.Ceiling(total / (double)pageSize);
        return new SerPagedData<object>(list.Select(x => ProjectQuote(x, includeItems: false)).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByQuoteIdAsync(int quoteId)
    {
        if (quoteId <= 0) return Fail(400, "ErridNCarService.SerInvQuote_GetByQuoteID_InvalidQuoteID", "Thiếu QuoteID.");
        var quote = await db.SerInvQuotes.AsNoTracking().Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == quoteId);
        if (quote == null) return Fail(404, "ErridNCarService.SerInvQuote_UpdateDL_QuoteIDNotFound", "Không tìm thấy báo giá phụ tùng.");
        return Ok(ProjectQuote(quote, includeItems: true));
    }

    public async Task<SerApiResult<object>> CreateAsync(SerInvQuoteCreateUpdateDto dto, string actor)
    {
        var h = dto?.Ser_Inv_Quote;
        var itemsDto = dto?.Lst_Ser_Inv_QuotePartItems;

        if (h == null || h.CusID is null or <= 0)
            return Fail(400, "ErridNCarService.SerInvQuote_CreateDL_InvalidCusIDNullOrEmpty", "Bắt buộc chọn khách hàng.");
        if (itemsDto == null || itemsDto.Count == 0)
            return Fail(400, "ErridNCarService.SerInvQuote_CreateDL_InvalidTableDetailNullOrEmpty", "Danh sách phụ tùng báo giá không được rỗng.");

        var cus = await db.Customers.FirstOrDefaultAsync(c => c.Id == h.CusID.Value);
        if (cus == null)
            return Fail(404, "ErridNCarService.SerInvQuote_CreateDL_CusNotFound", "Không tìm thấy khách hàng.");

        var (valErr, builtItems, totalBeforeVat, totalVat, sumAmount) = await ValidateAndBuildItemsAsync(itemsDto, isUpdate: false);
        if (valErr != null) return valErr;

        var dealer = string.IsNullOrWhiteSpace(h.DealerCode) ? (cus.DealerCode ?? "VNN054") : h.DealerCode.Trim();
        var todayPrefix = $"BG-{dealer}-{DateTime.Now:yyMMdd}-";
        var existingQuoteNos = await db.SerInvQuotes
            .Where(x => x.QuoteNo.StartsWith(todayPrefix))
            .Select(x => x.QuoteNo)
            .ToListAsync();
        var maxQuoteSeq = existingQuoteNos
            .Select(n => n.Length > todayPrefix.Length && int.TryParse(n[todayPrefix.Length..], out var v) ? v : 0)
            .DefaultIfEmpty(0)
            .Max();
        var quoteNo = $"{todayPrefix}{maxQuoteSeq + 1:D3}";

        var quote = new SerInvQuote
        {
            QuoteNo = quoteNo,
            DealerCode = dealer,
            Creator = string.IsNullOrWhiteSpace(h.Creator) ? actor : h.Creator.Trim(),
            CreatedBy = actor,
            CreatedByName = actor,
            CreatedDate = DateTime.Now,
            Remark = h.Remark?.Trim(),
            Note = h.Note?.Trim(),
            Status = SerInvQuoteStatusCode.Created,
            IsActive = "1",
            CusId = cus.Id,
            CusName = cus.Name,
            Address = cus.Address,
            Phone = cus.Phone ?? cus.Mobile ?? cus.Tel,
            Tel = cus.Tel,
            Mobile = cus.Mobile ?? cus.Phone,
            Fax = cus.Fax,
            IDCardNo = cus.IDCardNo,
            ReceiveName = string.IsNullOrWhiteSpace(h.ReceiveName) ? cus.Name : h.ReceiveName.Trim(),
            PaymentMethod = string.IsNullOrWhiteSpace(h.PaymentMethod) ? "Tiền mặt" : h.PaymentMethod.Trim(),
            TotalBeforeVat = totalBeforeVat,
            TotalVat = totalVat,
            SumAmount = sumAmount,
            Items = builtItems
        };

        db.SerInvQuotes.Add(quote);
        await db.SaveChangesAsync();
        return Ok(ProjectQuote(quote, includeItems: true), $"Đã tạo báo giá phụ tùng {quote.QuoteNo}.");
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerInvQuoteCreateUpdateDto dto, string actor)
    {
        var h = dto?.Ser_Inv_Quote;
        var itemsDto = dto?.Lst_Ser_Inv_QuotePartItems;

        if (h == null || h.QuoteID is null or <= 0)
            return Fail(400, "ErridNCarService.SerInvQuote_UpdateDL_QuoteIDNotFound", "Thiếu QuoteID.");
        if (h.CusID is null or <= 0)
            return Fail(400, "ErridNCarService.SerInvQuote_UpdateDL_InvalidCusIDNullOrEmpty", "Bắt buộc chọn khách hàng.");
        if (itemsDto == null || itemsDto.Count == 0)
            return Fail(400, "ErridNCarService.SerInvQuote_UpdateDL_InvalidTableDetailNullOrEmpty", "Danh sách phụ tùng báo giá không được rỗng.");

        var quote = await db.SerInvQuotes.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == h.QuoteID.Value);
        if (quote == null)
            return Fail(404, "ErridNCarService.SerInvQuote_UpdateDL_QuoteIDNotFound", "Không tìm thấy báo giá phụ tùng.");

        // Canonical SerInvQuoteController.cs#L2726: chỉ được sửa khi StatusValue == '1' (Mới tạo) và chưa chuyển sang RO
        if (quote.ROId.HasValue)
            return Fail(400, "ErridNCarService.SerInvQuote_UpdateDL_StatusValueNotMatch", $"Báo giá '{quote.QuoteNo}' đã chuyển sang lệnh sửa chữa (RO #{quote.ROId}) — không thể sửa.");
        if (quote.Status != SerInvQuoteStatusCode.Created)
            return Fail(400, "ErridNCarService.SerInvQuote_UpdateDL_StatusValueNotMatch", $"Báo giá đang ở trạng thái '{quote.StatusText}' — chỉ được sửa khi ở trạng thái Mới tạo.");

        var cus = await db.Customers.FirstOrDefaultAsync(c => c.Id == h.CusID.Value);
        if (cus == null)
            return Fail(404, "ErridNCarService.SerInvQuote_UpdateDL_CusNotFound", "Không tìm thấy khách hàng.");

        var (valErr, builtItems, totalBeforeVat, totalVat, sumAmount) = await ValidateAndBuildItemsAsync(itemsDto, isUpdate: true);
        if (valErr != null) return valErr;

        // Partial-safe header update (giữ cột cũ nếu DTO null)
        quote.CusId = cus.Id;
        quote.CusName = cus.Name;
        quote.Address = cus.Address;
        quote.Phone = cus.Phone ?? cus.Mobile ?? cus.Tel;
        quote.Tel = cus.Tel;
        quote.Mobile = cus.Mobile ?? cus.Phone;
        quote.Fax = cus.Fax;
        quote.IDCardNo = cus.IDCardNo;
        if (h.DealerCode != null) quote.DealerCode = h.DealerCode.Trim();
        if (h.Remark != null) quote.Remark = h.Remark.Trim();
        if (h.Note != null) quote.Note = h.Note.Trim();
        if (h.ReceiveName != null) quote.ReceiveName = h.ReceiveName.Trim();
        if (h.PaymentMethod != null) quote.PaymentMethod = h.PaymentMethod.Trim();
        quote.TotalBeforeVat = totalBeforeVat;
        quote.TotalVat = totalVat;
        quote.SumAmount = sumAmount;
        quote.LogLUDateTime = DateTime.Now;
        quote.LogLUBy = actor;

        // Upsert items theo PartID giữ nguyên ItemID cũ nếu còn tồn tại
        var existingByPart = quote.Items.ToDictionary(x => x.PartId);
        var keepPartIds = new HashSet<int>();
        foreach (var b in builtItems)
        {
            keepPartIds.Add(b.PartId);
            if (existingByPart.TryGetValue(b.PartId, out var ex))
            {
                ex.PartCode = b.PartCode;
                ex.VieName = b.VieName;
                ex.Unit = b.Unit;
                ex.PartPriceId = b.PartPriceId;
                ex.Quantity = b.Quantity;
                ex.Price = b.Price;
                ex.Factor = b.Factor;
                ex.DiscountRate = b.DiscountRate;
                ex.VAT = b.VAT;
                ex.Amount = b.Amount;
                ex.Note = b.Note;
                ex.FlagInTST = b.FlagInTST;
                ex.InventoryQuantity = b.InventoryQuantity;
            }
            else
            {
                b.QuoteId = quote.Id;
                quote.Items.Add(b);
            }
        }
        var toRemove = existingByPart.Values.Where(x => !keepPartIds.Contains(x.PartId)).ToList();
        if (toRemove.Count > 0)
        {
            foreach (var r in toRemove) quote.Items.Remove(r);
            db.SerInvQuotePartItems.RemoveRange(toRemove);
        }

        await db.SaveChangesAsync();
        return Ok(ProjectQuote(quote, includeItems: true), $"Đã cập nhật báo giá {quote.QuoteNo}.");
    }

    public async Task<SerApiResult<object>> DeleteAsync(int quoteId)
    {
        if (quoteId <= 0)
            return Fail(400, "ErridNCarService.SerInvQuote_DeleteDL_InvalidQuoteIDNullOrEmpty", "Thiếu QuoteID.");
        var quote = await db.SerInvQuotes.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == quoteId);
        if (quote == null)
            return Fail(404, "ErridNCarService.SerInvQuote_UpdateDL_QuoteIDNotFound", "Không tìm thấy báo giá phụ tùng.");

        // Canonical: không cho xóa khi đã tạo phiếu YC xuất / đã xuất kho / đã chuyển sang RO
        if (quote.Status != SerInvQuoteStatusCode.Created || quote.StockOutOrderID.HasValue || quote.StockOutID.HasValue || quote.ROId.HasValue)
            return Fail(400, "ErridNCarService.Ser_Inv_Quote_SOONotDelete", $"Báo giá '{quote.QuoteNo}' đã chuyển sang RO/phiếu yêu cầu/phiếu xuất hoặc không ở trạng thái Mới tạo — không thể xóa.");

        db.SerInvQuotePartItems.RemoveRange(quote.Items);
        db.SerInvQuotes.Remove(quote);
        await db.SaveChangesAsync();
        return Ok(new { quoteID = quoteId, deleted = true }, $"Đã xóa báo giá {quote.QuoteNo}.");
    }

    public async Task<SerApiResult<object>> CancelAsync(int quoteId, string? note, string actor)
    {
        if (quoteId <= 0)
            return Fail(400, "ErridNCarService.SerInvQuote_DeleteDL_InvalidQuoteIDNullOrEmpty", "Thiếu QuoteID.");
        var quote = await db.SerInvQuotes.FirstOrDefaultAsync(q => q.Id == quoteId);
        if (quote == null)
            return Fail(404, "ErridNCarService.SerInvQuote_UpdateDL_QuoteIDNotFound", "Không tìm thấy báo giá phụ tùng.");
        if (quote.ROId.HasValue)
            return Fail(400, "ErridNCarService.SerInvQuote_UpdateDL_StatusValueNotMatch", $"Báo giá '{quote.QuoteNo}' đã chuyển sang lệnh sửa chữa (RO #{quote.ROId}) — không thể hủy.");
        if (quote.Status != SerInvQuoteStatusCode.Created)
            return Fail(400, "ErridNCarService.SerInvQuote_UpdateDL_StatusValueNotMatch", "Chỉ được hủy báo giá ở trạng thái Mới tạo.");

        quote.Status = SerInvQuoteStatusCode.Rejected;
        if (!string.IsNullOrWhiteSpace(note)) quote.Note = note.Trim();
        quote.LogLUDateTime = DateTime.Now;
        quote.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { quoteID = quote.Id, quoteNo = quote.QuoteNo, status = quote.Status, statusText = quote.StatusText }, "Đã hủy báo giá.");
    }

    public Task<SerApiResult<object>> CreateStockOutOrderAsync(int quoteId, string actor) => StockTx.RunAsync(db, () => CreateStockOutOrderCoreAsync(quoteId, actor), r => r.Ok);

    private async Task<SerApiResult<object>> CreateStockOutOrderCoreAsync(int quoteId, string actor)
    {
        if (quoteId <= 0)
            return Fail(400, "ErridNCarService.SerInvQuote_GetByQuoteID_InvalidQuoteID", "Thiếu QuoteID.");
        var quote = await db.SerInvQuotes.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == quoteId);
        if (quote == null)
            return Fail(404, "ErridNCarService.SerInvQuote_UpdateDL_QuoteIDNotFound", "Không tìm thấy báo giá phụ tùng.");
        if (quote.Items.Count == 0)
            return Fail(400, "ErridNCarService.SerInvStockOut_GetByQuoteIDForCreateDL_SerInvQuotePartItems_NullOrEmpty", "Báo giá chưa có danh sách phụ tùng.");
        if (quote.Status == SerInvQuoteStatusCode.Rejected)
            return Fail(400, "ErridNCarService.SerInvQuote_UpdateDL_StatusValueNotMatch", "Báo giá đã hủy — không thể tạo phiếu yêu cầu xuất kho.");
        if (quote.ROId.HasValue)
            return Fail(400, "ErridNCarService.SerInvQuote_AlreadyConvertedToRO", $"Báo giá đã chuyển sang RO {quote.RONo}. Hãy xuất kho theo RO.");

        SerStockOutOrder? order = null;
        if (quote.StockOutOrderID.HasValue)
            order = await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.Id == quote.StockOutOrderID.Value);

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
            if (quote.Status == SerInvQuoteStatusCode.Created)
                quote.Status = SerInvQuoteStatusCode.SOO;
            quote.LogLUDateTime = DateTime.Now;
            quote.LogLUBy = actor;
            await db.SaveChangesAsync();
        }

        return Ok(new
        {
            stockOutOrderID = order.Id,
            stockOutOrderNo = order.OrderNo,
            quoteID = quote.Id,
            quoteNo = quote.QuoteNo,
            quoteStatus = quote.Status,
            quoteStatusText = quote.StatusText
        }, $"Đã sẵn sàng lệnh yêu cầu xuất kho {order.OrderNo}.");
    }

    public Task<SerApiResult<object>> ConvertToRoAsync(int quoteId, int carId, string actor) => StockTx.RunAsync(db, () => ConvertToRoCoreAsync(quoteId, carId, actor), r => r.Ok);

    private async Task<SerApiResult<object>> ConvertToRoCoreAsync(int quoteId, int carId, string actor)
    {
        if (quoteId <= 0)
            return Fail(400, "ErridNCarService.SerInvQuote_GetByQuoteID_InvalidQuoteID", "Thiếu QuoteID.");
        var quote = await db.SerInvQuotes.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == quoteId);
        if (quote == null)
            return Fail(404, "ErridNCarService.SerInvQuote_UpdateDL_QuoteIDNotFound", "Không tìm thấy báo giá.");
        if (quote.Status == SerInvQuoteStatusCode.Rejected)
            return Fail(400, "ErridNCarService.SerInvQuote_UpdateDL_StatusValueNotMatch", "Báo giá đã hủy — không thể chuyển sang RO.");
        if (quote.ROId.HasValue)
            return Fail(400, "ErridNCarService.SerInvQuote_AlreadyConvertedToRO", $"Báo giá đã được chuyển sang RO {quote.RONo}.");

        // Đã lập phiếu xuất theo báo giá thì lên RO sẽ xuất hàng hai lần.
        if (await db.SerInvStockOuts.AnyAsync(s => (s.QuoteId == quoteId || (s.StockOutOrderID != null && s.StockOutOrderID == quote.StockOutOrderID)) && s.Status != SerInvStockOutStatusCode.Reject))
            return Fail(400, "ErridNCarService.SerInvQuote_ConvertToRO_HasStockOut", $"Báo giá {quote.QuoteNo} đã có phiếu xuất kho. Hãy hủy phiếu xuất trước khi chuyển sang RO.");

        Car? car = carId > 0
            ? await db.Cars.Include(c => c.Customer).FirstOrDefaultAsync(c => c.Id == carId)
            : await db.Cars.Include(c => c.Customer).FirstOrDefaultAsync(c => c.CustomerId == quote.CusId && c.IsActive == "1");
        if (car == null)
            return Fail(404, "ErridNCarService.SerInvQuote_ConvertToRO_CarNotFound", "Không tìm thấy xe hợp lệ để chuyển báo giá thành RO.");

        if (quote.CusId > 0 && car.CustomerId != quote.CusId)
            return Fail(400, "ErridNCarService.SerInvQuote_ConvertToRO_CarNotMatchCustomer", $"Xe {car.Plate} không phải của khách trong báo giá {quote.QuoteNo}.");

        var roPrefix = $"ROBG-{DateTime.Now:yyMMdd}-";
        var existingRoCodes = await db.ROs
            .Where(x => x.Code.StartsWith(roPrefix))
            .Select(x => x.Code)
            .ToListAsync();
        var maxRoSeq = existingRoCodes
            .Select(c => c.Length > roPrefix.Length && int.TryParse(c[roPrefix.Length..], out var v) ? v : 0)
            .DefaultIfEmpty(0)
            .Max();
        var roCode = $"{roPrefix}{maxRoSeq + 1:D3}";
        var ro = new RepairOrder
        {
            Code = roCode,
            DealerCode = quote.DealerCode ?? car.DealerCode ?? "VNN054",
            CarId = car.Id,
            CustomerId = car.CustomerId,
            Status = ROStatus.Created,
            Odometer = car.CurrentKm,
            CusName = quote.CusName ?? car.Customer.Name,
            CusAddress = quote.Address ?? car.Customer.Address,
            CusMobile = quote.Mobile ?? car.Customer.Mobile ?? car.Customer.Phone,
            PlateNo = car.Plate,
            FrameNo = car.Vin,
            EngineNo = car.EngineNo,
            ModelID = car.ModelID,
            ModelName = car.Model,
            CustomerRequest = $"Chuyển từ báo giá phụ tùng {quote.QuoteNo}",
            ServiceAdvisor = actor,
            CreatedBy = actor,
            IntakeAt = DateTime.Now,
            ExpectedDelivery = DateTime.Now.AddHours(4),
            Lines =
            [
                new RepairLine
                {
                    Type = LineType.Labor, ItemCode = "CV-BG", Name = $"Công thay thế phụ tùng ({quote.QuoteNo})",
                    Quantity = 1, UnitPrice = 0, Factor = 1, VAT = 10, ROType = "SCC", ExpenseType = "ROREPAIR", Status = "0"
                }
            ]
        };
        foreach (var it in quote.Items)
        {
            ro.Lines.Add(new RepairLine
            {
                Type = LineType.Part,
                PartId = it.PartId,
                ItemCode = it.PartCode,
                Name = it.VieName ?? it.PartCode ?? "Phụ tùng",
                Unit = it.Unit ?? "cái",
                Quantity = it.Quantity,
                Need = it.Quantity,
                UnitPrice = Math.Round(it.Price * (1m - it.DiscountRate / 100m), 2, MidpointRounding.AwayFromZero),
                Factor = it.Factor,
                VAT = it.VAT,
                Note = it.DiscountRate > 0 ? $"{it.Note} (đã giảm {it.DiscountRate:0.##}% theo báo giá)".Trim() : it.Note,
                FlagInTST = it.FlagInTST,
                InventoryQuantity = it.InventoryQuantity,
                ExpenseType = "ROREPAIR"
            });
        }

        db.ROs.Add(ro);
        await db.SaveChangesAsync();

        quote.ROId = ro.Id;
        quote.RONo = ro.Code;
        quote.LogLUDateTime = DateTime.Now;
        quote.LogLUBy = actor;
        await db.SaveChangesAsync();

        return Ok(new { quoteID = quote.Id, quoteNo = quote.QuoteNo, roID = ro.Id, roNo = ro.Code, partLines = quote.Items.Count },
            $"Đã chuyển báo giá {quote.QuoteNo} thành RO {ro.Code}.");
    }

    public async Task<SerApiResult<object>> BuildPrintDataAsync(int quoteId, string reportType, string errPrefix)
    {
        if (quoteId <= 0)
            return Fail(400, $"ErridNCarService.{errPrefix}_QuoteIDEmpty", "Thiếu QuoteID.");
        var quote = await db.SerInvQuotes.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == quoteId);
        if (quote == null)
            return Fail(404, $"ErridNCarService.{errPrefix}_QuoteIDNotFound", "Không tìm thấy báo giá phụ tùng.");

        return Ok(new
        {
            reportType,
            printedAt = DateTime.Now,
            data = ProjectQuote(quote, includeItems: true)
        });
    }

    public async Task<SerApiResult<string>> BuildExportCsvAsync(int quoteId, string errPrefix)
    {
        if (quoteId <= 0)
            return new(false, 400, $"ErridNCarService.{errPrefix}_QuoteIDEmpty", "Thiếu QuoteID.", null);
        var quote = await db.SerInvQuotes.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == quoteId);
        if (quote == null)
            return new(false, 404, $"ErridNCarService.{errPrefix}_QuoteIDNotFound", "Không tìm thấy báo giá phụ tùng.", null);

        var sb = new StringBuilder();
        sb.AppendLine($"QuoteNo,{quote.QuoteNo},DealerCode,{quote.DealerCode},CusName,\"{(quote.CusName ?? "").Replace("\"", "\"\"")}\",Status,{quote.StatusText},SumAmount,{quote.SumAmount.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine("PartID,PartCode,VieName,Unit,Quantity,Price,Factor,DiscountRate,VAT,Amount,FlagInTST,Note");
        foreach (var it in quote.Items)
        {
            sb.AppendLine(string.Join(",", new[]
            {
                it.PartId.ToString(),
                Csv(it.PartCode), Csv(it.VieName), Csv(it.Unit),
                it.Quantity.ToString(CultureInfo.InvariantCulture),
                it.Price.ToString(CultureInfo.InvariantCulture),
                it.Factor.ToString(CultureInfo.InvariantCulture),
                it.DiscountRate.ToString(CultureInfo.InvariantCulture),
                it.VAT.ToString(CultureInfo.InvariantCulture),
                it.Amount.ToString(CultureInfo.InvariantCulture),
                Csv(it.FlagInTST), Csv(it.Note)
            }));
        }
        return new(true, 200, "0", null, sb.ToString());
    }

    private async Task<(SerApiResult<object>? err, List<SerInvQuotePartItem> items, decimal totalBeforeVat, decimal totalVat, decimal sumAmount)> ValidateAndBuildItemsAsync(
        List<SerInvQuoteItemDto> itemsDto, bool isUpdate)
    {
        string pfx = isUpdate ? "SerInvQuote_UpdateDL" : "SerInvQuote_CreateDL";
        var seen = new HashSet<int>();
        var partIds = new List<int>();

        foreach (var it in itemsDto)
        {
            if (it.PartID is null or <= 0)
                return (Fail(400, $"ErridNCarService.{pfx}_PartIDNotFound", "Phụ tùng không hợp lệ."), [], 0, 0, 0);
            if (!seen.Add(it.PartID.Value))
                return (Fail(400, $"ErridNCarService.{pfx}_DuplicatePartID", $"Trùng mã phụ tùng PartID={it.PartID.Value} trong cùng báo giá."), [], 0, 0, 0);
            if (it.Quantity is null or <= 0)
                return (Fail(400, $"ErridNCarService.{pfx}_InvalidQuantity", $"Số lượng của PartID={it.PartID.Value} phải > 0."), [], 0, 0, 0);
            if (it.Price is < 0)
                return (Fail(400, $"ErridNCarService.{pfx}_InvalidPrice", $"Đơn giá của PartID={it.PartID.Value} phải >= 0."), [], 0, 0, 0);
            if (it.Factor is <= 0)
                return (Fail(400, $"ErridNCarService.{pfx}_InvalidFactor", $"Hệ số giá của PartID={it.PartID.Value} phải > 0."), [], 0, 0, 0);
            if (it.DiscountRate is < 0 or > 100)
                return (Fail(400, $"ErridNCarService.{pfx}_InvalidDiscountRate", "Tỷ lệ giảm giá phải từ 0 đến 100%."), [], 0, 0, 0);
            if (it.VAT is < 0 or > 100)
                return (Fail(400, $"ErridNCarService.{pfx}_VATNotMatchValue", "VAT phải từ 0 đến 100%."), [], 0, 0, 0);
            partIds.Add(it.PartID.Value);
        }

        await PartStock.ApplyDuePricesAsync(db);
        var parts = await db.Parts.Where(p => partIds.Contains(p.Id) && p.IsActive == "1").ToDictionaryAsync(p => p.Id);
        if (parts.Count == 0)
            return (Fail(400, $"ErridNCarService.{pfx}_AllPartIDNotFound", "Tất cả phụ tùng đều không tìm thấy hoặc đã khóa."), [], 0, 0, 0);

        var built = new List<SerInvQuotePartItem>();
        decimal totalBeforeVat = 0m, totalVat = 0m, sumAmount = 0m;

        foreach (var it in itemsDto)
        {
            if (!parts.TryGetValue(it.PartID!.Value, out var part))
                return (Fail(400, $"ErridNCarService.{pfx}_PartIDNotFound", $"Không tìm thấy phụ tùng hoạt động PartID={it.PartID.Value}."), [], 0, 0, 0);

            var vat = it.VAT ?? part.VAT;
            // Canonical SerInvQuoteController.cs#L2294 / L2648: Không được thay đổi VAT của phụ tùng TST
            if (part.FlagInTST == "1" && vat != part.VAT)
                return (Fail(400, $"ErridNCarService.{pfx}_VATNotMatchValue", $"Không được thay đổi VAT của phụ tùng TST '{part.Code}' (chuẩn {part.VAT}%, nhận {vat}%)."), [], 0, 0, 0);

            var qty = it.Quantity!.Value;
            var price = it.Price ?? part.Price;
            var factor = it.Factor ?? 1m;
            var discRate = it.DiscountRate ?? 0m;

            var gross = qty * price * factor;
            var discountAmt = gross * (discRate / 100m);
            var beforeVat = gross - discountAmt;
            var vatAmt = beforeVat * (vat / 100m);
            var lineAmount = RoundVnd(beforeVat + vatAmt);

            totalBeforeVat += RoundVnd(beforeVat);
            totalVat += RoundVnd(vatAmt);
            sumAmount += lineAmount;

            built.Add(new SerInvQuotePartItem
            {
                PartId = part.Id,
                PartCode = part.Code,
                VieName = part.Name,
                Unit = part.Unit,
                PartPriceId = it.PartPriceId?.Trim() ?? part.PartPriceID,
                Quantity = qty,
                Price = price,
                Factor = factor,
                DiscountRate = discRate,
                VAT = vat,
                Amount = lineAmount,
                Note = it.Note?.Trim(),
                FlagInTST = part.FlagInTST,
                InventoryQuantity = part.OnHand
            });
        }

        return (null, built, RoundVnd(totalBeforeVat), RoundVnd(totalVat), RoundVnd(sumAmount));
    }

    private static string Csv(string? s)
    {
        s ??= "";
        return (s.Contains(',') || s.Contains('"') || s.Contains('\n')) ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
    }
}
