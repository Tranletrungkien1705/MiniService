using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerROWarrantyReportHeaderDto
{
    public int? ROWID { get; set; }
    public string? ROWNo { get; set; }
    public int? ROID { get; set; }
    public string? DealerCode { get; set; }
    public string? Creator { get; set; }
    public string? Assistant { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? FinishedDate { get; set; }
    public string? ROWTypeCode { get; set; }
    public string? ROWTypeDtlCode { get; set; }
    public int? PartIDError { get; set; }
    public string? ErrorCodePN { get; set; }
    public string? ErrorCodeCD { get; set; }
    public string? CusRequest { get; set; }
    public string? CarStatus { get; set; }
    public string? Note { get; set; }
    public string? FlagReadySend { get; set; }
    public string? NaturalCode { get; set; }
    public string? CauseCode { get; set; }
    public string? WarrantyStatus { get; set; }
    public string? UserPhone { get; set; }
    public DateTime? ApprovedDate { get; set; }
}

public class SerROWarrantyServiceItemDto
{
    public int? ItemID { get; set; }
    public string? SerID { get; set; }
    public string? SerCode { get; set; }
    public string? SerName { get; set; }
    public decimal? StdManHour { get; set; }
    public decimal? ActManHour { get; set; }
    public decimal? Factor { get; set; }
    public decimal? Price { get; set; }
    public decimal? VAT { get; set; }
    public string? WarrantyStatus { get; set; }
    public string? BulletinID { get; set; }
    public string? BulletinNo { get; set; }
    public string? BulletinNoHMC { get; set; }
    public string? Note { get; set; }
    public string? ROWSerType { get; set; }
    public string? FlagWarranty { get; set; }
}

public class SerROWarrantyPartItemDto
{
    public int? ItemID { get; set; }
    public int PartID { get; set; }
    public string? PartCode { get; set; }
    public string? VieName { get; set; }
    public string? Unit { get; set; }
    public decimal? Need { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? Factor { get; set; }
    public decimal? Price { get; set; }
    public decimal? VAT { get; set; }
    public string? FlagMainPart { get; set; }
    public string? WarrantyStatus { get; set; }
    public string? Note { get; set; }
    public string? ROWPartType { get; set; }
    public string? PartOrderType { get; set; }
    public string? PartOrderNo { get; set; }
}

public class SerROWarrantyReportRqDto
{
    public SerROWarrantyReportHeaderDto? Ser_ROWarrantyReport { get; set; }
    public List<SerROWarrantyReportHeaderDto>? Lst_Ser_ROWarrantyReport { get; set; }
    public List<SerROWarrantyServiceItemDto>? Lst_Ser_ROWarrantyReportServiceItems { get; set; }
    public List<SerROWarrantyPartItemDto>? Lst_Ser_ROWarrantyReportPartItems { get; set; }
}

public class SerROAttachmentUpdateItemDto
{
    public int ID { get; set; }
    public string? AttachmentType { get; set; }
    public string? ROWPTCode { get; set; }
    public string? Remark { get; set; }
    public string? FlagHMC { get; set; }
}

public class SerROAttachmentBatchRqDto
{
    public List<SerROAttachmentUpdateItemDto>? Lst_Ser_ROAttachment { get; set; }
}

public interface ISerROWarrantyReportDealerService
{
    Task<object> GetMetaAsync();
    Task<SerPagedData<object>> SearchAsync(
        string? dealerCode, string? frameNo, string? plateNo,
        DateTime? createdDateFrom, DateTime? createdDateTo,
        string? rowTypeCode, string? rowTypeDtlCode,
        string? isPending, string? isSent, string? isConfirmed,
        string? isHtcRevert, string? isAccept, string? isReject,
        int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByRowIdAsync(int rowId);
    Task<SerApiResult<object>> GetByRoIdAsync(int roId);
    Task<SerApiResult<object>> CreateAsync(SerROWarrantyReportRqDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerROWarrantyReportRqDto? rq, string actor);
    Task<SerApiResult<object>> SentNppAsync(SerROWarrantyReportRqDto? rq, string actor);
    Task<SerApiResult<object>> ApprCheckAsync(SerROWarrantyReportRqDto? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(int rowId, string actor);
    Task<SerApiResult<object>> UpdateAttachmentTypeAsync(SerROAttachmentBatchRqDto? rq);
    Task<SerApiResult<object>> NppUpdateAttachmentFlagHmcAsync(SerROAttachmentBatchRqDto? rq);
    Task<SerApiResult<object>> NppConfirmAsync(int rowId, string? creator, string? note, string actor);
    Task<SerApiResult<object>> NppAcceptRevertAsync(SerROWarrantyReportRqDto? rq, string actor);
    Task<SerApiResult<object>> NppApprAutoAsync(SerROWarrantyReportRqDto? rq, string actor);
    Task<SerApiResult<object>> NppRejectAsync(int rowId, string? creator, string? note, string actor);
    Task<SerApiResult<object>> NppSendHmcAsync(int rowId, string actor);
    Task<SerApiResult<object>> NppUpdStatusSentAsync(int rowId, string? dealerCode, string? newStatus, string? creator, string? note, string actor);
    Task<SerApiResult<object>> BuildPrintAsync(int rowId, string templateCode);
    Task<string> BuildExportCsvAsync(
        string? dealerCode, string? frameNo, string? plateNo,
        DateTime? createdDateFrom, DateTime? createdDateTo,
        string? rowTypeCode, string? rowTypeDtlCode,
        string? isPending, string? isSent, string? isConfirmed,
        string? isHtcRevert, string? isAccept, string? isReject);
}

/// <summary>
/// Port 1:1 SerROWarrantyReportDealerController.cs (24 actions) &amp; BizCarSv.WarrantyReport.cs — Ser_ROWarrantyReport + Items + Transactions.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerROWarrantyReportDealerController.cs
/// </summary>
public class SerROWarrantyReportDealerService(AppDbContext db) : ISerROWarrantyReportDealerService
{
    private const int MaxBytesRow = 1000;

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

    public static object ProjectReport(SerROWarrantyReport r, bool includeDetails = false)
    {
        var header = new
        {
            rowID = r.Id,
            rowNo = r.ROWNo,
            dealerCode = r.DealerCode,
            roID = r.ROId,
            roNo = r.RONo,
            creator = r.Creator,
            creatorName = r.CreatorName,
            createdDate = r.CreatedDate,
            createdBy = r.CreatedBy,
            assistant = r.Assistant,
            cusID = r.CusId,
            cusName = r.CusName,
            cusAddress = r.CusAddress,
            cusTel = r.CusTel,
            cusPhone = r.CusPhone,
            carID = r.CarId,
            frameNo = r.FrameNo,
            plateNo = r.PlateNo,
            modelName = r.ModelName,
            batteryNo = r.BatteryNo,
            serialNo = r.SerialNo,
            warrantyRegistrationDate = r.WarrantyRegistrationDate,
            warrantyExpiresDate = r.WarrantyExpiresDate,
            cusConfirmedWarrantyDate = r.CusConfirmedWarrantyDate,
            checkInDate = r.CheckInDate,
            startDate = r.StartDate,
            finishedDate = r.FinishedDate,
            cusRequest = r.CusRequest,
            carStatus = r.CarStatus,
            km = r.Km,
            naturalCode = r.NaturalCode,
            causeCode = r.CauseCode,
            warrantyStatus = r.WarrantyStatus,
            warrantyStatusText = r.WarrantyStatusText,
            rowtid = r.ROWTID,
            rowTypeCode = r.ROWTypeCode,
            rowTypeName = r.ROWTypeName,
            rowTypeDtlCode = r.ROWTypeDtlCode,
            rowTypeDtlName = r.ROWTypeDtlName,
            errorCodePN = r.ErrorCodePN,
            errorNamePN = r.ErrorNamePN,
            errorCodeCD = r.ErrorCodeCD,
            errorNameCD = r.ErrorNameCD,
            partIDError = r.PartIDError,
            partCodeError = r.PartCodeError,
            partNameError = r.PartNameError,
            flagReadySend = r.FlagReadySend,
            note = r.Note,
            approvedDate = r.ApprovedDate,
            approvedBy = r.ApprovedBy,
            syncHMCDateTime = r.SyncHMCDateTime,
            hmcApiStatus = r.HMCApiStatus,
            clmRcptNo = r.ClmRcptNo,
            htcrowNo = r.HTCROWNo,
            userCode = r.UserCode,
            userName = r.UserName,
            userPhone = r.UserPhone,
            serIDCVC = r.SerIDCVC,
            serCodeCVC = r.SerCodeCVC,
            partIDPTC = r.PartIDPTC,
            partCodePTC = r.PartCodePTC,
            bulletinIDCVC = r.BulletinIDCVC,
            bulletinNoCVC = r.BulletinNoCVC,
            warrantyStaffInCharge = r.WarrantyStaffInCharge,
            totalAmount = r.TotalAmount,
            logLUDateTime = r.LogLUDateTime,
            logLUBy = r.LogLUBy
        };

        if (!includeDetails) return header;

        var serviceItems = r.ServiceItems.OrderBy(s => s.Id).Select(s => new
        {
            itemID = s.Id,
            rowId = s.ROWId,
            rowNo = s.ROWNo,
            serID = s.SerId,
            serCode = s.SerCode,
            serName = s.SerName,
            stdManHour = s.StdManHour,
            actManHour = s.ActManHour,
            factor = s.Factor,
            price = s.Price,
            vat = s.VAT,
            amount = s.Amount,
            warrantyStatus = s.WarrantyStatus,
            bulletinID = s.BulletinID,
            bulletinNo = s.BulletinNo,
            bulletinNoHMC = s.BulletinNoHMC,
            note = s.Note,
            expenseType = s.ExpenseType,
            rowSerType = s.ROWSerType,
            rowSerTypeName = SerROWSerTypeCode.ToTextVi(s.ROWSerType),
            flagAdd = s.FlagAdd,
            flagWarranty = s.FlagWarranty
        }).ToList();

        var partItems = r.PartItems.OrderBy(p => p.Id).Select(p => new
        {
            itemID = p.Id,
            rowId = p.ROWId,
            rowNo = p.ROWNo,
            partID = p.PartId,
            partCode = p.PartCode,
            vieName = p.VieName,
            unit = p.Unit,
            need = p.Need,
            quantity = p.Quantity,
            factor = p.Factor,
            price = p.Price,
            vat = p.VAT,
            amount = p.Amount,
            flagMainPart = p.FlagMainPart,
            warrantyStatus = p.WarrantyStatus,
            note = p.Note,
            expenseType = p.ExpenseType,
            rowPartType = p.ROWPartType,
            rowPartTypeName = SerROWPartTypeCode.ToTextVi(p.ROWPartType),
            flagInTST = p.FlagInTST,
            flagAdd = p.FlagAdd,
            partOrderType = p.PartOrderType,
            partOrderTypeName = SerROWPartOrderTypeCode.ToTextVi(p.PartOrderType),
            partOrderNo = p.PartOrderNo
        }).ToList();

        var transactions = r.Transactions.OrderBy(t => t.Id).Select(t => new
        {
            rowrTransactionID = t.Id,
            rowId = t.ROWId,
            rowNo = t.ROWNo,
            creator = t.Creator,
            createdDate = t.CreatedDate,
            currentStatus = t.CurrentStatus,
            note = t.Note
        }).ToList();

        return new
        {
            header,
            lst_Ser_ROWarrantyReport = new[] { header },
            lst_Ser_ROWarrantyReportServiceItems = serviceItems,
            lst_Ser_ROWarrantyReportPartItems = partItems,
            lst_Ser_ROWarrantyReportTransaction = transactions
        };
    }

    public async Task<object> GetMetaAsync()
    {
        var types = await db.SerMstROWarrantyTypes.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.ROWTID).ToListAsync();
        var errors = await db.SerMstROComplaintDiagnosticErrors.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.ErrorTypeCode).ThenBy(x => x.ErrorCode).ToListAsync();
        var services = await db.SerMstServices.AsNoTracking()
            .Where(x => x.FlagActive == "1").OrderBy(x => x.SerCode).ToListAsync();
        var tstParts = await db.Parts.AsNoTracking()
            .Where(x => x.FlagInTST == "1" && x.IsActive == "1")
            .Select(x => new { x.Id, x.Code, x.Name, x.Unit, x.Price, x.VAT, x.FlagInTST })
            .ToListAsync();
        var ros = await db.ROs.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.Status == ROStatus.CheckEnd || x.Status == ROStatus.Paid || x.Status == ROStatus.Finished)
            .OrderByDescending(x => x.Id).Take(30)
            .Select(x => new
            {
                roID = x.Id,
                roNo = x.Code,
                plateNo = x.PlateNo,
                frameNo = x.FrameNo,
                cusName = x.CusName,
                status = x.Status.ToString(),
                warrantyServiceLines = x.Lines.Where(l => l.Type == LineType.Labor && l.ExpenseType == "ROWARRANTY").Select(l => new
                {
                    serID = string.IsNullOrEmpty(l.SerId) ? (l.ItemCode ?? l.Id.ToString()) : l.SerId,
                    serCode = l.ItemCode ?? "",
                    serName = l.Name,
                    l.StdManHour,
                    l.ActManHour,
                    l.Factor,
                    price = l.UnitPrice,
                    l.VAT,
                    l.Note
                }),
                warrantyPartLines = x.Lines.Where(l => l.Type == LineType.Part && l.ExpenseType == "ROWARRANTY").Select(l => new
                {
                    partID = l.PartId ?? 0,
                    partCode = l.ItemCode ?? "",
                    vieName = l.Name,
                    l.Unit,
                    need = l.Need,
                    l.Factor,
                    price = l.UnitPrice,
                    l.VAT,
                    l.FlagInTST,
                    l.FlagPTC,
                    l.Note
                })
            }).AsNoTracking().ToListAsync();

        return new
        {
            warrantyTypes = types,
            errorCodesPN = errors.Where(e => e.ErrorTypeCode == "PN"),
            errorCodesCD = errors.Where(e => e.ErrorTypeCode == "CD"),
            services,
            tstParts,
            eligibleROs = ros
        };
    }

    private async Task<IQueryable<SerROWarrantyReport>> BuildSearchQueryAsync(
        string? dealerCode, string? frameNo, string? plateNo,
        DateTime? createdDateFrom, DateTime? createdDateTo,
        string? rowTypeCode, string? rowTypeDtlCode,
        string? isPending, string? isSent, string? isConfirmed,
        string? isHtcRevert, string? isAccept, string? isReject)
    {
        var q = db.SerROWarrantyReports.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (createdDateFrom.HasValue)
        {
            var from = createdDateFrom.Value.Date;
            q = q.Where(x => x.CreatedDate >= from);
        }
        if (createdDateTo.HasValue)
        {
            var to = createdDateTo.Value.Date.AddDays(1).AddSeconds(-1);
            q = q.Where(x => x.CreatedDate <= to);
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = $"%{frameNo.Trim()}%";
            q = q.Where(x => x.FrameNo != null && EF.Functions.Like(x.FrameNo, pat));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = $"%{plateNo.Trim()}%";
            q = q.Where(x => x.PlateNo != null && EF.Functions.Like(x.PlateNo, pat));
        }

        if (!string.IsNullOrWhiteSpace(rowTypeCode))
        {
            var rtc = rowTypeCode.Trim();
            if (!string.IsNullOrWhiteSpace(rowTypeDtlCode))
            {
                var rtdc = rowTypeDtlCode.Trim();
                var rowt = await db.SerMstROWarrantyTypes.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.ROWTypeCode == rtc && t.ROWTypeDtlCode == rtdc && t.FlagActive == "1");
                if (rowt != null)
                    q = q.Where(x => x.ROWTID == rowt.ROWTID);
                else
                    q = q.Where(x => x.ROWTypeCode == rtc && x.ROWTypeDtlCode == rtdc);
            }
            else
            {
                q = q.Where(x => x.ROWTypeCode == rtc);
            }
        }

        var statuses = new List<string>();
        if (isPending == "1") statuses.Add(SerWarrantyStatusCode.Pending);
        if (isSent == "1") statuses.Add(SerWarrantyStatusCode.Sent);
        if (isConfirmed == "1") statuses.Add(SerWarrantyStatusCode.Confirmed);
        if (isHtcRevert == "1") statuses.Add(SerWarrantyStatusCode.HTCRevert);
        if (isAccept == "1") statuses.Add(SerWarrantyStatusCode.Accepted);
        if (isReject == "1") statuses.Add(SerWarrantyStatusCode.Rejected);
        if (statuses.Count > 0)
            q = q.Where(x => statuses.Contains(x.WarrantyStatus));

        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(
        string? dealerCode, string? frameNo, string? plateNo,
        DateTime? createdDateFrom, DateTime? createdDateTo,
        string? rowTypeCode, string? rowTypeDtlCode,
        string? isPending, string? isSent, string? isConfirmed,
        string? isHtcRevert, string? isAccept, string? isReject,
        int pageIndex, int pageSize)
    {
        if (pageIndex < 0) pageIndex = 0;
        if (pageSize <= 0) pageSize = 10;

        var q = await BuildSearchQueryAsync(dealerCode, frameNo, plateNo, createdDateFrom, createdDateTo,
            rowTypeCode, rowTypeDtlCode, isPending, isSent, isConfirmed, isHtcRevert, isAccept, isReject);

        var count = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = count == 0 ? 0 : (count % pageSize == 0 ? count / pageSize : count / pageSize + 1);
        return new SerPagedData<object>(items.Select(x => ProjectReport(x, false)).ToList(), pageIndex, pageSize, count, pageCount);
    }

    public async Task<SerApiResult<object>> GetByRowIdAsync(int rowId)
    {
        var r = await db.SerROWarrantyReports.AsNoTracking()
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .Include(x => x.Transactions)
            .FirstOrDefaultAsync(x => x.Id == rowId);
        if (r == null)
            return Fail(404, "ErrCarSv.Ser_WarrantyReport_NotFound", $"Không tìm thấy báo cáo bảo hành ROWID={rowId}.");
        return Ok(ProjectReport(r, true));
    }

    public async Task<SerApiResult<object>> GetByRoIdAsync(int roId)
    {
        var r = await db.SerROWarrantyReports.AsNoTracking()
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .Include(x => x.Transactions)
            .FirstOrDefaultAsync(x => x.ROId == roId);
        if (r == null)
            return Fail(404, "ErrCarSv.Ser_WarrantyReport_NotFound", $"Không tìm thấy báo cáo bảo hành cho ROID={roId}.");
        return Ok(ProjectReport(r, true));
    }

    private async Task<(SerApiResult<object>? err, SerMstROWarrantyType? rowType, RepairOrder? ro,
        List<SerROWarrantyReportServiceItem> svcItems, List<SerROWarrantyReportPartItem> partItems)>
        ValidateHeaderAndBuildItemsAsync(SerROWarrantyReportRqDto? rq, string errPrefix, bool isCreate, string actor)
    {
        if (rq?.Ser_ROWarrantyReport == null)
            return (Fail(400, $"ErrCarSv.{errPrefix}_InvalidInput", "Dữ liệu đầu vào không hợp lệ."), null, null, [], []);

        var h = rq.Ser_ROWarrantyReport;
        if (rq.Lst_Ser_ROWarrantyReportServiceItems == null || rq.Lst_Ser_ROWarrantyReportServiceItems.Count == 0)
            return (Fail(400, $"ErrCarSv.{errPrefix}_InvalidInputSer_ROWarrantyReportServiceItems", "Phần công lao động không được trống!"), null, null, [], []);

        if ((h.ROID ?? 0) <= 0)
            return (Fail(400, $"ErrCarSv.{errPrefix}_ROIDIsEmpty", "ROID không được trống!"), null, null, [], []);

        if (!isCreate && (h.ROWID ?? 0) <= 0)
            return (Fail(400, $"ErrCarSv.{errPrefix}_ROWIDIsEmpty", "ROWID không được trống!"), null, null, [], []);

        if (string.IsNullOrWhiteSpace(h.ROWTypeCode))
            return (Fail(400, $"ErrCarSv.{errPrefix}_ROWTypeCodeEmpty", "Loại báo cáo bảo hành trống!"), null, null, [], []);

        if (string.IsNullOrWhiteSpace(h.ROWTypeDtlCode))
            return (Fail(400, $"ErrCarSv.{errPrefix}_ROWTypeDtlCodeEmpty", "Chi tiết loại bảo hành trống!"), null, null, [], []);

        if (string.IsNullOrWhiteSpace(h.ErrorCodePN))
            return (Fail(400, $"ErrCarSv.{errPrefix}_ErrorCodePNEmpty", "Mã lỗi phàn nàn trống!"), null, null, [], []);

        if (string.IsNullOrWhiteSpace(h.ErrorCodeCD))
            return (Fail(400, $"ErrCarSv.{errPrefix}_ErrorCodeCDEmpty", "Mã lỗi chẩn đoán trống!"), null, null, [], []);

        if (string.IsNullOrWhiteSpace(h.CusRequest))
            return (Fail(400, $"ErrCarSv.{errPrefix}_CusRequestEmpty", "Triệu chứng lỗi không được bỏ trống."), null, null, [], []);

        if (Encoding.UTF8.GetByteCount(h.CusRequest.Trim()) + 5 > MaxBytesRow)
            return (Fail(400, $"ErrCarSv.{errPrefix}_CusRequestIsMaxLength", "Triệu chứng lỗi vượt quá kích thước cho phép 1000 bytes."), null, null, [], []);

        if (string.IsNullOrWhiteSpace(h.CarStatus))
            return (Fail(400, $"ErrCarSv.{errPrefix}_CarStatusEmpty", "Kết quả chẩn đoán không được bỏ trống."), null, null, [], []);

        if (Encoding.UTF8.GetByteCount(h.CarStatus.Trim()) + 5 > MaxBytesRow)
            return (Fail(400, $"ErrCarSv.{errPrefix}_CarStatusIsMaxLength", "Kết quả chẩn đoán vượt quá kích thước cho phép 1000 bytes."), null, null, [], []);

        var partsInput = rq.Lst_Ser_ROWarrantyReportPartItems ?? [];
        foreach (var pItem in partsInput)
        {
            if (string.IsNullOrWhiteSpace(pItem.PartOrderType))
                return (Fail(400, $"ErrCarSv.{errPrefix}_PartOrderTypeEmpty", $"Chưa nhập Nguồn gốc phụ tùng cho phụ tùng {pItem.PartCode}!"), null, null, [], []);
            if (pItem.PartOrderType.Trim() == SerROWPartOrderTypeCode.TST && string.IsNullOrWhiteSpace(pItem.PartOrderNo))
                return (Fail(400, $"ErrCarSv.{errPrefix}_PartOrderNoEmpty", $"Chưa nhập Số đơn hàng cho phụ tùng {pItem.PartCode}!"), null, null, [], []);
        }

        var rowTypeDtl = h.ROWTypeDtlCode.Trim();
        if (!h.PartIDError.HasValue || h.PartIDError.Value <= 0)
        {
            if (rowTypeDtl is not ("A" or "B" or "C"))
                return (Fail(400, $"ErrCarSv.{errPrefix}_PartIDErrorEmpty", "Chưa có Phụ tùng lỗi!"), null, null, [], []);
        }
        else
        {
            var errPart = await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == h.PartIDError.Value && p.FlagInTST == "1");
            if (errPart == null)
                return (Fail(400, isCreate ? "ErrCarSv.Ser_WarrantyReport_Create_InvalidPartIDError" : "ErrCarSv.Ser_WarrantyReport_Update_InvalidPartIDError",
                    "Không tìm thấy phụ tùng lỗi hoặc phụ tùng lỗi không phải phụ tùng TST!"), null, null, [], []);
        }

        // Kiểm tra CVC/PTC
        var cvcCount = rq.Lst_Ser_ROWarrantyReportServiceItems.Count(s => (s.ROWSerType ?? "").Trim() == SerROWSerTypeCode.CVC);
        if (isCreate && cvcCount != 1)
            return (Fail(400, $"ErrCarSv.{errPrefix}_ROWSerTypeInvalid", "Báo cáo bảo hành phải có duy nhất 1 công việc chính (CVC)!"), null, null, [], []);
        if (!isCreate && cvcCount != 1)
            return (Fail(400, "ErrCarSv.Ser_WarrantyReport_Create_InvalidROWSerType", "Báo cáo bảo hành phải có duy nhất 1 công việc chính (CVC)!"), null, null, [], []);

        var ptcCount = partsInput.Count(p => (p.ROWPartType ?? "").Trim() == SerROWPartTypeCode.PTC);
        if (ptcCount > 1)
            return (Fail(400, $"ErrCarSv.{errPrefix}_ROWPartTypeInvalid", "Chỉ có duy nhất 1 phụ tùng chính (PTC)!"), null, null, [], []);

        var rowTypeCode = h.ROWTypeCode.Trim();
        var rowType = await db.SerMstROWarrantyTypes.AsNoTracking()
            .FirstOrDefaultAsync(t => t.ROWTypeCode == rowTypeCode && t.ROWTypeDtlCode == rowTypeDtl && t.FlagActive == "1");
        if (rowType == null)
            return (Fail(400, isCreate ? "ErrCarSv.Ser_WarrantyReport_Create_InvalidROWTID" : "ErrCarSv.Ser_WarrantyReport_Update_InvalidROWTID",
                "Không tìm thấy loại BCBH hoặc chi tiết loại BH!"), null, null, [], []);

        var ro = await db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == h.ROID!.Value);
        if (ro == null)
            return (Fail(400, $"ErrCarSv.{errPrefix}_ROIDInvalid", $"Không tìm thấy báo giá/RO {h.ROID}!"), null, null, [], []);

        if (isCreate && ro.Status != ROStatus.CheckEnd && ro.Status != ROStatus.Paid && ro.Status != ROStatus.Finished)
            return (Fail(400, $"ErrCarSv.{errPrefix}_InvalidROStatus", "Chỉ được tạo BCBH khi RO ở trạng thái Kiểm tra cuối cùng / Đã thanh toán / Đã giao xe!"), null, null, [], []);

        // Kiểm tra khớp danh sách công việc & phụ tùng ROWARRANTY trên RO (SerROWarrantyReportDealerController.cs:2182-2290)
        var roSvcWarranty = ro.Lines.Where(l => l.Type == LineType.Labor && l.ExpenseType == "ROWARRANTY").ToList();
        var roPartWarranty = ro.Lines.Where(l => l.Type == LineType.Part && l.ExpenseType == "ROWARRANTY").ToList();

        if (roSvcWarranty.Count + roPartWarranty.Count == 0)
            return (Fail(400, $"ErrCarSv.{errPrefix}_NoWarrantyLine", $"Lệnh {ro.Code} không có dòng công việc hay phụ tùng nào thuộc diện bảo hành hãng."), null, null, [], []);

        if (rq.Lst_Ser_ROWarrantyReportServiceItems.Count != roSvcWarranty.Count && roSvcWarranty.Count > 0)
            return (Fail(400, $"ErrCarSv.{errPrefix}_ListServiceNotMatched", "Danh sách công việc bảo hành không khớp với báo giá RO!"), null, null, [], []);

        if (partsInput.Count != roPartWarranty.Count)
            return (Fail(400, $"ErrCarSv.{errPrefix}_ListPartNotMatched", "Danh sách phụ tùng bảo hành không khớp với báo giá RO!"), null, null, [], []);

        // Mỗi dòng trên lệnh chỉ được khai một lần, khai trùng dòng đắt để thay dòng rẻ sẽ không còn dòng để khớp.
        var usedLines = new HashSet<int>();
        var now = DateTime.Now;
        var builtSvcs = new List<SerROWarrantyReportServiceItem>();
        foreach (var s in rq.Lst_Ser_ROWarrantyReportServiceItems)
        {
            var sid = (s.SerID ?? "").Trim();
            if (string.IsNullOrWhiteSpace(sid))
                return (Fail(400, $"ErrCarSv.{errPrefix}_SerIDInvalid", "Mã công việc không được trống!"), null, null, [], []);

            var matchedRoLine = roSvcWarranty.FirstOrDefault(l => !usedLines.Contains(l.Id) &&
                ((l.SerId ?? l.ItemCode ?? l.Id.ToString()) == sid || (l.ItemCode != null && l.ItemCode == s.SerCode)));
            if (matchedRoLine != null) usedLines.Add(matchedRoLine.Id);
            if (roSvcWarranty.Count > 0 && matchedRoLine == null)
                return (Fail(400, $"ErrCarSv.{errPrefix}_ListServiceNotMatched", $"Công việc {s.SerCode ?? sid} bị khai trùng hoặc không thuộc danh sách bảo hành của RO!"), null, null, [], []);

            var factor = matchedRoLine?.Factor ?? (s.Factor ?? 1m);
            var price = matchedRoLine?.UnitPrice ?? 0m;   // công việc không có trên lệnh thì không đòi tiền
            var vat = matchedRoLine?.VAT ?? (s.VAT ?? 0m);
            var mstSvc = await db.SerMstServices.AsNoTracking().FirstOrDefaultAsync(m => m.SerId == sid || m.SerCode == s.SerCode);

            if ((s.ROWSerType ?? "").Trim() == SerROWSerTypeCode.CVC && mstSvc != null && mstSvc.FlagWarranty != "1")
                return (Fail(400, "ErrCarSv.Ser_WarrantyReport_Create_InvalidROWSerType", $"{s.SerCode} không thuộc danh mục công việc bảo hành!"), null, null, [], []);

            builtSvcs.Add(new SerROWarrantyReportServiceItem
            {
                ROId = ro.Id,
                ROWNo = ro.Code,
                SerId = sid,
                SerCode = matchedRoLine?.ItemCode ?? s.SerCode ?? mstSvc?.SerCode ?? sid,
                SerName = matchedRoLine?.Name ?? s.SerName ?? mstSvc?.SerName ?? sid,
                StdManHour = matchedRoLine?.StdManHour ?? s.StdManHour ?? mstSvc?.StdManHour ?? 1m,
                ActManHour = matchedRoLine?.ActManHour ?? s.ActManHour ?? 1m,
                Factor = factor,
                Price = price,
                VAT = vat,
                Amount = RoundMoney(factor * price * (1m + vat / 100m)),
                WarrantyStatus = SerWarrantyStatusCode.Pending,
                BulletinID = s.BulletinID,
                BulletinNo = s.BulletinNo,
                BulletinNoHMC = s.BulletinNoHMC,
                Note = matchedRoLine?.Note ?? s.Note,
                ExpenseType = "ROWARRANTY",
                ROWSerType = (s.ROWSerType ?? SerROWSerTypeCode.CVC).Trim(),
                FlagAdd = matchedRoLine == null ? "1" : "0",
                FlagWarranty = mstSvc?.FlagWarranty ?? s.FlagWarranty ?? "1",
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLUBy = actor
            });
        }

        var builtParts = new List<SerROWarrantyReportPartItem>();
        var partMap = await db.Parts.AsNoTracking()
            .Where(p => partsInput.Select(x => x.PartID).Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        foreach (var p in partsInput)
        {
            if (!partMap.TryGetValue(p.PartID, out var dbPart))
                return (Fail(400, $"ErrCarSv.{errPrefix}_PartIDInvalid", $"Phụ tùng PartID={p.PartID} không tồn tại!"), null, null, [], []);

            var matchedRoLine = roPartWarranty.FirstOrDefault(l => !usedLines.Contains(l.Id) && l.PartId == p.PartID);
            if (matchedRoLine != null) usedLines.Add(matchedRoLine.Id);
            if (roPartWarranty.Count > 0 && matchedRoLine == null)
                return (Fail(400, $"ErrCarSv.{errPrefix}_ListPartNotMatched", $"Phụ tùng {dbPart.Code} bị khai trùng hoặc không thuộc danh sách bảo hành của RO!"), null, null, [], []);

            if ((p.ROWPartType ?? "").Trim() == SerROWPartTypeCode.PTC && dbPart.FlagInTST != "1")
                return (Fail(400, "ErrCarSv.Ser_WarrantyReport_Create_InvalidROWPartType", $"{dbPart.Code} không thuộc danh sách phụ tùng chính (FlagInTST=1)!"), null, null, [], []);

            var qty = matchedRoLine?.Need ?? (p.Need ?? p.Quantity ?? 1m);
            var factor = matchedRoLine?.Factor ?? (p.Factor ?? 1m);
            var price = matchedRoLine?.UnitPrice ?? (p.Price ?? dbPart.Price);
            var vat = matchedRoLine?.VAT ?? (p.VAT ?? dbPart.VAT);

            builtParts.Add(new SerROWarrantyReportPartItem
            {
                ROId = ro.Id,
                ROWNo = ro.Code,
                PartId = p.PartID,
                PartCode = dbPart.Code,
                VieName = dbPart.Name,
                Unit = dbPart.Unit,
                Quantity = qty,
                Need = qty,
                Factor = factor,
                Price = price,
                VAT = vat,
                Amount = RoundMoney(factor * price * qty * (1m + vat / 100m)),
                FlagMainPart = matchedRoLine?.FlagPTC ?? ((p.ROWPartType ?? "").Trim() == SerROWPartTypeCode.PTC ? "1" : "0"),
                WarrantyStatus = SerWarrantyStatusCode.Pending,
                Note = matchedRoLine?.Note ?? p.Note,
                ExpenseType = "ROWARRANTY",
                ROWPartType = (p.ROWPartType ?? SerROWPartTypeCode.PTTT).Trim(),
                FlagInTST = dbPart.FlagInTST,
                FlagAdd = matchedRoLine == null ? "1" : "0",
                PartOrderType = p.PartOrderType!.Trim(),
                PartOrderNo = p.PartOrderNo?.Trim(),
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLUBy = actor
            });
        }

        return (null, rowType, ro, builtSvcs, builtParts);
    }

    public async Task<SerApiResult<object>> CreateAsync(SerROWarrantyReportRqDto? rq, string actor)
    {
        var (err, rowType, ro, builtSvcs, builtParts) = await ValidateHeaderAndBuildItemsAsync(
            rq, "SerROWarrantyReportDealerCreateDL", isCreate: true, actor);
        if (err != null) return err;

        var h = rq!.Ser_ROWarrantyReport!;
        var old = await db.SerROWarrantyReports.FirstOrDefaultAsync(x => x.ROId == ro!.Id);
        if (old?.WarrantyStatus == SerWarrantyStatusCode.Cancelled)
        {
            // Mỗi lệnh chỉ có một hồ sơ (khóa duy nhất trong CSDL): lập lại sau khi hủy là mở lại hồ sơ cũ, giữ nhật ký.
            await using var tx = await db.Database.BeginTransactionAsync();
            old.WarrantyStatus = SerWarrantyStatusCode.Pending;
            AddLog(old, SerWarrantyStatusCode.Pending, "Lập lại hồ sơ đã hủy", actor, actor);
            await db.SaveChangesAsync();
            h.ROWID = old.Id;
            var reopened = await UpdateInternalAsync(rq, "SerROWarrantyReportDealerCreateDL", actor);
            if (reopened.Ok) await tx.CommitAsync();
            else { await tx.RollbackAsync(); db.ChangeTracker.Clear(); }
            return reopened;
        }
        if (old != null)
            return Fail(400, "ErrCarSv.Ser_WarrantyReportCode_Exist", $"Lệnh {ro!.Code} đã tồn tại báo cáo bảo hành.");

        var errPn = await db.SerMstROComplaintDiagnosticErrors.AsNoTracking()
            .FirstOrDefaultAsync(e => e.ErrorTypeCode == "PN" && e.ErrorCode == h.ErrorCodePN!.Trim());
        var errCd = await db.SerMstROComplaintDiagnosticErrors.AsNoTracking()
            .FirstOrDefaultAsync(e => e.ErrorTypeCode == "CD" && e.ErrorCode == h.ErrorCodeCD!.Trim());
        Part? errPart = h.PartIDError.HasValue && h.PartIDError > 0
            ? await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == h.PartIDError.Value)
            : null;

        var now = DateTime.Now;
        var tel = string.IsNullOrWhiteSpace(ro!.CusTel)
            ? ro.CusMobile
            : (!string.IsNullOrWhiteSpace(ro.CusMobile) ? $"{ro.CusTel}/{ro.CusMobile}" : ro.CusTel);

        var cvc = builtSvcs.FirstOrDefault(s => s.ROWSerType == SerROWSerTypeCode.CVC);
        var ptc = builtParts.FirstOrDefault(p => p.ROWPartType == SerROWPartTypeCode.PTC);

        var report = new SerROWarrantyReport
        {
            ROWNo = ro.Code,
            DealerCode = ro.DealerCode ?? "VNN054",
            ROId = ro.Id,
            RONo = ro.Code,
            Creator = h.Creator?.Trim() ?? actor,
            CreatorName = actor,
            CreatedDate = now,
            CreatedBy = actor,
            Assistant = h.Assistant?.Trim() ?? ro.ServiceAdvisor,
            CusId = ro.CustomerId,
            CusName = ro.CusName ?? ro.Customer?.Name,
            CusAddress = ro.CusAddress ?? ro.Customer?.Address,
            CusTel = tel,
            CusPhone = tel,
            CarId = ro.CarId,
            FrameNo = ro.FrameNo ?? ro.Car?.Vin,
            PlateNo = ro.PlateNo ?? ro.Car?.Plate,
            ModelName = ro.ModelName ?? ro.Car?.Model,
            BatteryNo = ro.BatteryNo ?? ro.Car?.BatteryNo,
            SerialNo = ro.SerialNo ?? ro.Car?.SerialNo,
            WarrantyRegistrationDate = ro.Car?.WarrantyRegistrationDate,
            WarrantyExpiresDate = ro.Car?.WarrantyExpiresDate,
            CusConfirmedWarrantyDate = ro.Car?.CusConfirmedWarrantyDate,
            CheckInDate = ro.IntakeAt,
            StartDate = h.StartDate ?? ro.IntakeAt ?? now.Date,
            FinishedDate = h.FinishedDate ?? ro.FinishedAt ?? now.Date,
            CusRequest = h.CusRequest!.Trim(),
            CarStatus = h.CarStatus!.Trim(),
            Km = ro.Odometer,
            NaturalCode = h.NaturalCode?.Trim(),
            CauseCode = h.CauseCode?.Trim(),
            WarrantyStatus = SerWarrantyStatusCode.Pending,
            ROWTID = rowType!.ROWTID,
            ROWTypeCode = rowType.ROWTypeCode,
            ROWTypeName = rowType.ROWTypeName,
            ROWTypeDtlCode = rowType.ROWTypeDtlCode,
            ROWTypeDtlName = rowType.ROWTypeDtlName,
            ErrorCodePN = h.ErrorCodePN!.Trim(),
            ErrorNamePN = errPn?.ErrorName,
            ErrorCodeCD = h.ErrorCodeCD!.Trim(),
            ErrorNameCD = errCd?.ErrorName,
            PartIDError = errPart?.Id,
            PartCodeError = errPart?.Code,
            PartNameError = errPart?.Name,
            FlagReadySend = string.IsNullOrWhiteSpace(h.FlagReadySend) ? "0" : h.FlagReadySend.Trim(),
            Note = h.Note?.Trim(),
            HMCApiStatus = "P",
            UserCode = actor,
            UserName = actor,
            UserPhone = h.UserPhone?.Trim(),
            SerIDCVC = cvc?.SerId,
            SerCodeCVC = cvc?.SerCode,
            PartIDPTC = ptc?.PartId,
            PartCodePTC = ptc?.PartCode,
            BulletinIDCVC = cvc?.BulletinID,
            BulletinNoCVC = cvc?.BulletinNo,
            TotalAmount = RoundMoney(builtSvcs.Sum(x => x.Amount) + builtParts.Sum(x => x.Amount)),
            LogLUDateTime = now,
            LogLUBy = actor,
            ServiceItems = builtSvcs,
            PartItems = builtParts
        };

        db.SerROWarrantyReports.Add(report);
        await db.SaveChangesAsync();
        return Ok(ProjectReport(report, true), "Tạo báo cáo bảo hành thành công.");
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerROWarrantyReportRqDto? rq, string actor)
        => await UpdateInternalAsync(rq, "SerROWarrantyReportDealerUpdateDL", actor);

    private async Task<SerApiResult<object>> UpdateInternalAsync(SerROWarrantyReportRqDto? rq, string errPrefix, string actor)
    {
        var (err, rowType, ro, builtSvcs, builtParts) = await ValidateHeaderAndBuildItemsAsync(
            rq, errPrefix, isCreate: false, actor);
        if (err != null) return err;

        var h = rq!.Ser_ROWarrantyReport!;
        var report = await db.SerROWarrantyReports
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .Include(x => x.Transactions)
            .FirstOrDefaultAsync(x => x.Id == h.ROWID!.Value);
        if (report == null)
            return Fail(404, "ErrCarSv.Ser_WarrantyReport_NotFound", $"Không tìm thấy báo cáo bảo hành ROWID={h.ROWID}.");

        if (report.WarrantyStatus != SerWarrantyStatusCode.Pending && report.WarrantyStatus != SerWarrantyStatusCode.HTCRevert)
            return Fail(400, "ErrCarSv.Ser_WarrantyReport_Update_InvalidWarrantyStatus", "Chỉ được cập nhật BCBH ở trạng thái Chưa gửi (PEND) hoặc HTC Hoàn trả (REVERT).");

        var errPn = await db.SerMstROComplaintDiagnosticErrors.AsNoTracking()
            .FirstOrDefaultAsync(e => e.ErrorTypeCode == "PN" && e.ErrorCode == h.ErrorCodePN!.Trim());
        var errCd = await db.SerMstROComplaintDiagnosticErrors.AsNoTracking()
            .FirstOrDefaultAsync(e => e.ErrorTypeCode == "CD" && e.ErrorCode == h.ErrorCodeCD!.Trim());
        Part? errPart = h.PartIDError.HasValue && h.PartIDError > 0
            ? await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == h.PartIDError.Value)
            : null;

        var now = DateTime.Now;
        var cvc = builtSvcs.FirstOrDefault(s => s.ROWSerType == SerROWSerTypeCode.CVC);
        var ptc = builtParts.FirstOrDefault(p => p.ROWPartType == SerROWPartTypeCode.PTC);

        if (await db.SerROWarrantyReports.AnyAsync(x => x.ROId == ro!.Id && x.Id != report.Id))
            return Fail(400, "ErrCarSv.Ser_WarrantyReportCode_Exist", $"Lệnh {ro!.Code} đã tồn tại báo cáo bảo hành.");
        report.ROId = ro!.Id;
        report.RONo = ro.Code;
        report.ROWTID = rowType!.ROWTID;
        report.ROWTypeCode = rowType.ROWTypeCode;
        report.ROWTypeName = rowType.ROWTypeName;
        report.ROWTypeDtlCode = rowType.ROWTypeDtlCode;
        report.ROWTypeDtlName = rowType.ROWTypeDtlName;
        report.ErrorCodePN = h.ErrorCodePN!.Trim();
        report.ErrorNamePN = errPn?.ErrorName;
        report.ErrorCodeCD = h.ErrorCodeCD!.Trim();
        report.ErrorNameCD = errCd?.ErrorName;
        report.CusRequest = h.CusRequest!.Trim();
        report.CarStatus = h.CarStatus!.Trim();
        report.PartIDError = errPart?.Id;
        report.PartCodeError = errPart?.Code;
        report.PartNameError = errPart?.Name;
        // Anti-wipe: giữ nguyên giá trị cũ nếu optional field null
        if (h.StartDate.HasValue) report.StartDate = h.StartDate;
        if (h.FinishedDate.HasValue) report.FinishedDate = h.FinishedDate;
        if (h.FlagReadySend != null) report.FlagReadySend = h.FlagReadySend.Trim();
        if (h.Note != null) report.Note = h.Note.Trim();
        if (h.UserPhone != null) report.UserPhone = h.UserPhone.Trim();
        if (h.Assistant != null) report.Assistant = h.Assistant.Trim();
        if (h.NaturalCode != null) report.NaturalCode = h.NaturalCode.Trim();
        if (h.CauseCode != null) report.CauseCode = h.CauseCode.Trim();

        report.SerIDCVC = cvc?.SerId;
        report.SerCodeCVC = cvc?.SerCode;
        report.PartIDPTC = ptc?.PartId;
        report.PartCodePTC = ptc?.PartCode;
        report.BulletinIDCVC = cvc?.BulletinID;
        report.BulletinNoCVC = cvc?.BulletinNo;

        db.SerROWarrantyReportServiceItems.RemoveRange(report.ServiceItems);
        db.SerROWarrantyReportPartItems.RemoveRange(report.PartItems);
        report.ServiceItems.Clear();
        report.PartItems.Clear();

        foreach (var s in builtSvcs)
        {
            s.ROWId = report.Id;
            s.ROWNo = report.ROWNo;
            s.WarrantyStatus = report.WarrantyStatus;
            report.ServiceItems.Add(s);
        }
        foreach (var p in builtParts)
        {
            p.ROWId = report.Id;
            p.ROWNo = report.ROWNo;
            p.WarrantyStatus = report.WarrantyStatus;
            report.PartItems.Add(p);
        }

        report.TotalAmount = RoundMoney(report.ServiceItems.Sum(x => x.Amount) + report.PartItems.Sum(x => x.Amount));
        report.LogLUDateTime = now;
        report.LogLUBy = actor;

        await db.SaveChangesAsync();
        return Ok(ProjectReport(report, true), "Cập nhật báo cáo bảo hành thành công.");
    }

    private async Task<SerApiResult<object>?> RunApproveCheckAsync(int rowId)
    {
        var report = await db.SerROWarrantyReports.AsNoTracking()
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .FirstOrDefaultAsync(x => x.Id == rowId);
        if (report == null)
            return Fail(404, "ErrCarSv.Ser_WarrantyReport_NotFound", "Không tìm thấy báo cáo bảo hành.");

        if (string.IsNullOrWhiteSpace(report.FrameNo))
            return Fail(400, "ErrCarSv.DMSSer_ROWarrantyReport_Approve_Check_InvalidVIN", "Không tìm thấy số khung (VIN) của BCBH!");

        if (Encoding.UTF8.GetByteCount(report.CusRequest) + 5 > MaxBytesRow)
            return Fail(400, "ErrCarSv.DMSSer_ROWarrantyReport_Approve_Check_InvalidCusRequest", "Triệu chứng lỗi vượt quá 1000 bytes.");

        if (Encoding.UTF8.GetByteCount(report.CarStatus) + 5 > MaxBytesRow)
            return Fail(400, "ErrCarSv.DMSSer_ROWarrantyReport_Approve_Check_InvalidCarStatus", "Kết quả chẩn đoán vượt quá 1000 bytes.");

        foreach (var p in report.PartItems)
        {
            if (string.IsNullOrWhiteSpace(p.PartOrderType))
                return Fail(400, "ErrCarSv.DMSSer_ROWarrantyReport_Approve_Check_PartOrderTypeIsNull", $"Chưa có nguồn gốc phụ tùng cho {p.PartCode}!");

            if (p.PartOrderType != SerROWPartOrderTypeCode.TST && p.PartOrderType != SerROWPartOrderTypeCode.Other)
                return Fail(400, "ErrCarSv.DMSSer_ROWarrantyReport_Approve_Check_InvalidPartOrderType", "Nguồn gốc phụ tùng không hợp lệ!");

            if (p.PartOrderType == SerROWPartOrderTypeCode.TST)
            {
                if (string.IsNullOrWhiteSpace(p.PartOrderNo))
                    return Fail(400, "ErrCarSv.DMSSer_ROWarrantyReport_Approve_Check_InvalidROWPartType", "Chưa nhập số đơn hàng TST!");

                var orderNo = p.PartOrderNo.Trim();
                // Đối chiếu đơn hàng NCC TST (BizCarSv.WarrantyReport.cs:5292-5404)
                var order = await db.SerOrderParts.AsNoTracking()
                    .Include(o => o.Details)
                    .FirstOrDefaultAsync(o =>
                        o.OrderSuppierNo == orderNo
                        && (o.SupplierStatus == SerOrderPartSupplierStatusCode.Approved || o.SupplierStatus == SerOrderPartSupplierStatusCode.Finished)
                        && o.DeliveryFormCode == "2"
                        && o.OrderPartType == "TST"
                        && o.Details.Any(d => d.PartId == p.PartId));

                if (order == null)
                    return Fail(400, "ErrCarSv.DMSSer_ROWarrantyReport_Approve_Check_InvalidPartOrderNo",
                        $"Số đơn hàng NCC '{orderNo}' không hợp lệ (cần đơn TST Bảo hành đã NCC duyệt/hoàn thiện có phụ tùng {p.PartCode})!");

                var orderLine = order.Details.First(d => d.PartId == p.PartId);
                if (orderLine.QtyAppr <= 0)
                    return Fail(400, "ErrCarSv.DMSSer_ROWarrantyReport_Approve_Check_QtyApprIsNull", "Số lượng duyệt của đơn hàng không hợp lệ!");

                var usedQty = (await db.SerROWarrantyReportPartItems.AsNoTracking()
                    .Where(pi => pi.PartId == p.PartId
                        && pi.PartOrderType == SerROWPartOrderTypeCode.TST
                        && pi.PartOrderNo == orderNo
                        && pi.Report.WarrantyStatus != SerWarrantyStatusCode.Rejected)
                    .Select(pi => pi.Quantity)
                    .ToListAsync()).Sum();

                if (orderLine.QtyAppr < usedQty)
                    return Fail(400, "ErrCarSv.DMSSer_ROWarrantyReport_Approve_Check_InvalidQtyAppr",
                        "Số lượng phụ tùng BCBH vượt quá số lượng duyệt của đơn hàng!");

                if (orderLine.Price != p.Price)
                    return Fail(400, "ErrCarSv.DMSSer_ROWarrantyReport_Approve_Check_InvalidPartPrice",
                        "Đơn giá phụ tùng BCBH và đơn giá của đơn hàng phải bằng nhau!");
            }
        }

        return null;
    }

    public async Task<SerApiResult<object>> SentNppAsync(SerROWarrantyReportRqDto? rq, string actor)
    {
        var h = rq?.Ser_ROWarrantyReport;
        if (h == null)
            return Fail(400, "ErrCarSv.SerROWarrantyReportDealerSentNPPDL_InvalidInput", "Dữ liệu đầu vào không hợp lệ.");

        if (!h.StartDate.HasValue)
            return Fail(400, "ErrCarSv.SerROWarrantyReportDealerSentNPPDL_StartDateEmpty", "Ngày xảy ra là thông tin bắt buộc nhập.");

        if (!h.FinishedDate.HasValue)
            return Fail(400, "ErrCarSv.SerROWarrantyReportDealerSentNPPDL_FinishedDateEmpty", "Ngày sửa xong là thông tin bắt buộc nhập.");

        if (h.FinishedDate.Value.Date < h.StartDate.Value.Date)
            return Fail(400, "ErrCarSv.SerROWarrantyReportDealerSentNPPDL_FinishedDateBeforeStartDate", "Ngày xảy ra phải <= Ngày sửa xong!");

        if (h.FinishedDate.Value > DateTime.Now)
            return Fail(400, "ErrCarSv.SerROWarrantyReportDealerSentNPPDL_FinishedDateAfterNow", "Ngày sửa xong phải <= Ngày gửi BCBH!");

        if (string.IsNullOrWhiteSpace(h.UserPhone))
            return Fail(400, "ErrCarSv.SerROWarrantyReportDealerSentNPPDL_UserPhoneEmpty", "Điện thoại người tạo BCBH là thông tin bắt buộc nhập.");

        if ((h.ROWTypeCode ?? "").Trim() == "SB")
        {
            var existing = h.ROWID.HasValue
                ? await db.SerROWarrantyReports.AsNoTracking().FirstOrDefaultAsync(x => x.Id == h.ROWID.Value)
                : null;
            if (existing?.WarrantyRegistrationDate == null)
                return Fail(400, "ErrCarSv.SerROWarrantyReportDealerSentNPPDL_WarrantyRegistrationDateEmpty", "Ngày đăng ký bảo hành là thông tin bắt buộc đối với xe sau bán (SB).");
        }

        // Lưu & validate lại trước khi gửi NPP; không đạt thì hoàn tác hết, hồ sơ giữ nguyên như trước khi bấm.
        await using var tx = await db.Database.BeginTransactionAsync();
        var updRes = await UpdateInternalAsync(rq, "SerROWarrantyReportDealerSentNPPDL", actor);
        var rowId = h.ROWID ?? 0;
        var checkErr = updRes.Ok ? await RunApproveCheckAsync(rowId) ?? await RunEvidenceCheckAsync(rowId) : updRes;
        if (checkErr != null)
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            return checkErr;
        }

        var report = await db.SerROWarrantyReports
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .Include(x => x.Transactions)
            .FirstAsync(x => x.Id == rowId);

        var now = DateTime.Now;
        report.WarrantyStatus = SerWarrantyStatusCode.Sent;
        foreach (var s in report.ServiceItems) s.WarrantyStatus = SerWarrantyStatusCode.Sent;
        foreach (var p in report.PartItems) p.WarrantyStatus = SerWarrantyStatusCode.Sent;

        AddLog(report, SerWarrantyStatusCode.Sent, h.Note, h.Creator, actor);
        report.LogLUDateTime = now;
        report.LogLUBy = actor;
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return Ok(ProjectReport(report, true), "Đã gửi báo cáo bảo hành lên NPP.");
    }

    /// <summary>Bằng chứng tối thiểu khi gửi hãng: có ảnh, và xe sau bán còn hạn bảo hành vào ngày xảy ra lỗi.</summary>
    private async Task<SerApiResult<object>?> RunEvidenceCheckAsync(int rowId)
    {
        var r = await db.SerROWarrantyReports.AsNoTracking().FirstAsync(x => x.Id == rowId);
        // Bảo hành thiện chí, bản tin và phụ tùng không theo hạn bảo hành của xe.
        if (r.ROWTypeCode == "SB" && r.WarrantyExpiresDate is { } end && (r.StartDate ?? r.CheckInDate ?? DateTime.Today).Date > end.Date)
            return Fail(400, "ErrCarSv.SerROWarrantyReportDealerSentNPPDL_WarrantyExpired", $"Xe hết hạn bảo hành ngày {end:dd/MM/yyyy}, trước ngày xảy ra lỗi. Dùng loại Bảo hành thiện chí nếu hãng đã đồng ý.");
        if (!await db.SerROAttachments.AnyAsync(a => a.ROId == r.ROId))
            return Fail(400, "ErrCarSv.SerROWarrantyReportDealerSentNPPDL_PhotoEmpty", "Chưa có ảnh chứng minh. Đính kèm ít nhất một ảnh hư hỏng trước khi gửi.");
        return null;
    }

    public async Task<SerApiResult<object>> ApprCheckAsync(SerROWarrantyReportRqDto? rq, string actor)
    {
        // Chỉ kiểm tra: chạy đúng luật như khi gửi rồi hoàn tác, không ghi gì vào hồ sơ.
        await using var tx = await db.Database.BeginTransactionAsync();
        var updRes = await UpdateInternalAsync(rq, "SerROWarrantyReportDealerApprCheckDL", actor);
        var rowId = rq?.Ser_ROWarrantyReport?.ROWID ?? 0;
        var checkErr = updRes.Ok ? await RunApproveCheckAsync(rowId) ?? await RunEvidenceCheckAsync(rowId) : updRes;
        await tx.RollbackAsync();
        db.ChangeTracker.Clear();
        if (checkErr != null) return checkErr;

        return Ok(new { rowID = rowId, valid = true }, "Kiểm tra báo cáo bảo hành hợp lệ.");
    }

    public async Task<SerApiResult<object>> DeleteAsync(int rowId, string actor)
    {
        if (rowId <= 0)
            return Fail(400, "ErrCarSv.SerROWarrantyReportDealerDeleteDL_ROWIDInvalid", "ROWID không hợp lệ.");

        var report = await db.SerROWarrantyReports.FirstOrDefaultAsync(x => x.Id == rowId);
        if (report == null)
            return Fail(404, "ErrCarSv.Ser_WarrantyReport_ROWID_NotFound", "Không tồn tại Báo cáo bảo hành.");

        if (report.WarrantyStatus == SerWarrantyStatusCode.Sent || report.WarrantyStatus == SerWarrantyStatusCode.Confirmed)
            return Fail(400, "ErrCarSv.Ser_WarrantyReport_NotDelete_Sent", "Báo cáo bảo hành đã được gửi HTC/NPP, không thể xóa.");

        if (report.WarrantyStatus == SerWarrantyStatusCode.Accepted)
            return Fail(400, "ErrCarSv.Ser_WarrantyReport_NotDelete_Accept", "Báo cáo bảo hành đã được chấp thuận, không thể xóa.");

        if (report.WarrantyStatus == SerWarrantyStatusCode.Cancelled)
            return Fail(400, "ErrCarSv.Ser_WarrantyReport_AlreadyCancelled", "Báo cáo bảo hành đã hủy.");

        // Hồ sơ đã từng gửi Hãng thì chỉ hủy, giữ nguyên nội dung và nhật ký. Bản nháp chưa gửi mới xóa được.
        if (report.WarrantyStatus != SerWarrantyStatusCode.Pending || await db.SerROWarrantyReportTransactions.AnyAsync(t => t.ROWId == rowId))
        {
            report.WarrantyStatus = SerWarrantyStatusCode.Cancelled;
            report.LogLUDateTime = DateTime.Now;
            report.LogLUBy = actor;
            AddLog(report, SerWarrantyStatusCode.Cancelled, "Đại lý hủy hồ sơ", actor, actor);
            await db.SaveChangesAsync();
            return Ok(new { rowID = rowId, warrantyStatus = report.WarrantyStatus }, "Đã hủy báo cáo bảo hành. Lập lại trên cùng lệnh thì hồ sơ này được mở lại.");
        }

        db.SerROWarrantyReports.Remove(report);
        await db.SaveChangesAsync();
        return Ok(new { rowID = rowId }, "Đã xóa báo cáo bảo hành.");
    }

    public async Task<SerApiResult<object>> UpdateAttachmentTypeAsync(SerROAttachmentBatchRqDto? rq)
    {
        if (rq?.Lst_Ser_ROAttachment == null || rq.Lst_Ser_ROAttachment.Count == 0)
            return Fail(400, "ErrCarSv.SerROWarrantyReportDealerUpdateAttachmentTypeDL_InvalidInput", "Danh sách đính kèm không được trống.");

        var ids = rq.Lst_Ser_ROAttachment.Select(x => x.ID).ToList();
        var entities = await db.SerROAttachments.Where(x => ids.Contains(x.Id)).ToListAsync();
        foreach (var dto in rq.Lst_Ser_ROAttachment)
        {
            var e = entities.FirstOrDefault(x => x.Id == dto.ID);
            if (e == null) continue;
            if (dto.AttachmentType != null) e.AttachmentType = dto.AttachmentType;
            if (dto.ROWPTCode != null) e.ROWPTCode = dto.ROWPTCode;
            if (dto.Remark != null) e.Remark = dto.Remark;
        }
        await db.SaveChangesAsync();
        return Ok(new { updated = entities.Count });
    }

    public async Task<SerApiResult<object>> NppUpdateAttachmentFlagHmcAsync(SerROAttachmentBatchRqDto? rq)
    {
        if (rq?.Lst_Ser_ROAttachment == null || rq.Lst_Ser_ROAttachment.Count == 0)
            return Fail(400, "ErrCarSv.SerROWarrantyReportDealerNPPUpdateROAttachmentFlagHMCDL_InvalidInput", "Danh sách đính kèm không được trống.");

        var ids = rq.Lst_Ser_ROAttachment.Select(x => x.ID).ToList();
        var entities = await db.SerROAttachments.Where(x => ids.Contains(x.Id)).ToListAsync();
        foreach (var dto in rq.Lst_Ser_ROAttachment)
        {
            var e = entities.FirstOrDefault(x => x.Id == dto.ID);
            if (e != null && dto.FlagHMC != null) e.FlagHMC = dto.FlagHMC;
        }
        await db.SaveChangesAsync();
        return Ok(new { updated = entities.Count });
    }

    public async Task<SerApiResult<object>> NppConfirmAsync(int rowId, string? creator, string? note, string actor)
    {
        var report = await db.SerROWarrantyReports
            .Include(x => x.ServiceItems).Include(x => x.PartItems).Include(x => x.Transactions)
            .FirstOrDefaultAsync(x => x.Id == rowId);
        if (report == null)
            return Fail(404, "ErrCarSv.Ser_WarrantyReport_NotFound", "Không tìm thấy báo cáo bảo hành.");
        if (report.WarrantyStatus != SerWarrantyStatusCode.Sent)
            return Fail(400, "ErrCarSv.Ser_ROWarrantyReport_StatusNotMatch", "BCBH phải ở trạng thái SENT mới chuyển sang CONF.");
        if (IsSelfApproval(report, actor))
            return Fail(403, "ErrCarSv.Ser_ROWarrantyReport_SelfApprovalDenied", SelfApprovalMsg);

        var now = DateTime.Now;
        report.WarrantyStatus = SerWarrantyStatusCode.Confirmed;
        foreach (var s in report.ServiceItems) s.WarrantyStatus = SerWarrantyStatusCode.Confirmed;
        foreach (var p in report.PartItems) p.WarrantyStatus = SerWarrantyStatusCode.Confirmed;
        AddLog(report, SerWarrantyStatusCode.Confirmed, note, creator, actor);
        report.LogLUDateTime = now;
        report.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectReport(report, true), "NPP đã xác nhận chờ duyệt (CONF).");
    }

    public async Task<SerApiResult<object>> NppAcceptRevertAsync(SerROWarrantyReportRqDto? rq, string actor)
    {
        var h = rq?.Ser_ROWarrantyReport;
        if (h == null || (h.ROWID ?? 0) <= 0)
            return Fail(400, "ErrCarSv.SerROWarrantyReportDealerApprAutoDL_InvalidInput", "Dữ liệu đầu vào không hợp lệ.");

        var report = await db.SerROWarrantyReports
            .Include(x => x.ServiceItems).Include(x => x.PartItems).Include(x => x.Transactions)
            .FirstOrDefaultAsync(x => x.Id == h.ROWID!.Value);
        if (report == null)
            return Fail(404, "ErrCarSv.Ser_WarrantyReport_NotFound", "Không tìm thấy báo cáo bảo hành.");

        var approvedDate = h.ApprovedDate ?? DateTime.Now;
        if (report.CreatedDate.Date > approvedDate.Date)
            return Fail(400, "ErrCarSv.Ser_ROWarrantyReport_HTCApproved_InvalidApproved", "Ngày duyệt bảo hành phải lớn hơn hoặc bằng ngày tạo.");

        var targetStatus = (h.WarrantyStatus ?? "").Trim().ToUpperInvariant();
        if (targetStatus == SerWarrantyStatusCode.HTCRevert)
        {
            if (report.WarrantyStatus != SerWarrantyStatusCode.Sent)
                return Fail(400, "ErrCarSv.Ser_ROWarrantyReport_HTCApproved_InvalidWarrantyStatus", "Chỉ được Hoàn trả (REVERT) BCBH từ trạng thái SENT.");
        }
        else if (targetStatus == SerWarrantyStatusCode.Accepted)
        {
            if (report.WarrantyStatus != SerWarrantyStatusCode.Sent && report.WarrantyStatus != SerWarrantyStatusCode.Confirmed)
                return Fail(400, "ErrCarSv.Ser_ROWarrantyReport_HTCApproved_InvalidWarrantyStatus", "Chỉ được Chấp thuận (ACCE) BCBH từ trạng thái SENT hoặc CONF.");
        }
        else
        {
            return Fail(400, "ErrCarSv.Ser_ROWarrantyReport_HTCApproved_InvalidWarrantyStatus", "Trạng thái đích phải là ACCE hoặc REVERT.");
        }

        if (IsSelfApproval(report, actor))
            return Fail(403, "ErrCarSv.Ser_ROWarrantyReport_SelfApprovalDenied", SelfApprovalMsg);
        if (!string.IsNullOrWhiteSpace(h.DealerCode) && !string.Equals(report.DealerCode, h.DealerCode.Trim(), StringComparison.OrdinalIgnoreCase))
            return Fail(400, "ErrCarSv.Ser_ROWarrantyReport_DealerCodeNotMatch", $"DealerCode không khớp với hồ sơ {report.ROWNo}; không được phép ghi đè DealerCode.");

        var now = DateTime.Now;
        if (h.CusRequest != null) report.CusRequest = h.CusRequest.Trim();
        if (h.CarStatus != null) report.CarStatus = h.CarStatus.Trim();
        if (h.NaturalCode != null) report.NaturalCode = h.NaturalCode.Trim();
        if (h.CauseCode != null) report.CauseCode = h.CauseCode.Trim();
        report.WarrantyStatus = targetStatus;
        report.ApprovedDate = approvedDate;
        report.ApprovedBy = actor;
        if (targetStatus == SerWarrantyStatusCode.HTCRevert && report.HMCApiStatus != "A")
            report.HMCApiStatus = "P";
        report.LogLUDateTime = now;
        report.LogLUBy = actor;

        if (targetStatus == SerWarrantyStatusCode.Accepted)
        {
            report.HTCROWNo ??= $"HTC-{report.ROWNo}";
            await SerROWarrantyReportNPPService.MarkBulletinsFinishedIfAnyAsync(db, report);
            foreach (var s in report.ServiceItems)
            {
                s.WarrantyStatus = SerWarrantyStatusCode.Accepted;
                s.ApprovedDate = approvedDate;
                s.ApprovedBy = actor;
            }
            foreach (var p in report.PartItems)
            {
                p.WarrantyStatus = SerWarrantyStatusCode.Accepted;
                p.ApprovedDate = approvedDate;
                p.ApprovedBy = actor;
            }
        }
        else
        {
            foreach (var s in report.ServiceItems)
            {
                var inp = rq!.Lst_Ser_ROWarrantyReportServiceItems?.FirstOrDefault(x => x.ItemID == s.Id);
                s.WarrantyStatus = inp?.WarrantyStatus ?? SerWarrantyStatusCode.HTCRevert;
                s.ApprovedDate = approvedDate;
                s.ApprovedBy = actor;
            }
            foreach (var p in report.PartItems)
            {
                var inp = rq!.Lst_Ser_ROWarrantyReportPartItems?.FirstOrDefault(x => x.ItemID == p.Id);
                p.WarrantyStatus = inp?.WarrantyStatus ?? SerWarrantyStatusCode.HTCRevert;
                p.ApprovedDate = approvedDate;
                p.ApprovedBy = actor;
            }

            await ReopenRoAsync(db, report.ROId, report.ROWNo, actor);
        }

        AddLog(report, targetStatus, h.Note, h.Creator, actor);

        await db.SaveChangesAsync();
        return Ok(ProjectReport(report, true), $"Đã cập nhật BCBH sang trạng thái {targetStatus}.");
    }

    // Side-effect BizCarSv.WarrantyReport.cs:14479-14525:
    // Khi HTV hoàn trả (REVERT) BCBH -> lùi RO từ FNS (Đã giao xe) về CEND (Kiểm tra cuối cùng) để đại lý sửa
    internal static async Task ReopenRoAsync(AppDbContext db, int roId, string rowNo, string actor)
    {
        var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == roId);
        if (ro is not { Status: ROStatus.Finished }) return;
        RoStatusFlow.Move(db, ro, ROStatus.CheckEnd, actor, $"Hãng hoàn trả báo cáo bảo hành {rowNo}", reopen: true);
    }

    public async Task<SerApiResult<object>> NppApprAutoAsync(SerROWarrantyReportRqDto? rq, string actor)
    {
        if (rq?.Lst_Ser_ROWarrantyReport == null || rq.Lst_Ser_ROWarrantyReport.Count == 0)
            return Fail(400, "ErrCarSv.SerROWarrantyReportDealerApprAutoDL_InvalidInput", "Danh sách BCBH duyệt tự động không được trống.");

        var updated = new List<object>();
        foreach (var item in rq.Lst_Ser_ROWarrantyReport)
        {
            item.WarrantyStatus = SerWarrantyStatusCode.Accepted;
            var res = await NppAcceptRevertAsync(new SerROWarrantyReportRqDto { Ser_ROWarrantyReport = item }, actor);
            if (!res.Ok) return res;
            updated.Add(res.Data!);
        }
        return Ok(updated, "Đã duyệt tự động danh sách BCBH.");
    }

    public async Task<SerApiResult<object>> NppRejectAsync(int rowId, string? creator, string? note, string actor)
    {
        var report = await db.SerROWarrantyReports
            .Include(x => x.ServiceItems).Include(x => x.PartItems).Include(x => x.Transactions)
            .FirstOrDefaultAsync(x => x.Id == rowId);
        if (report == null)
            return Fail(404, "ErrCarSv.Ser_WarrantyReport_NotFound", "Không tìm thấy báo cáo bảo hành.");

        if (report.WarrantyStatus != SerWarrantyStatusCode.Sent && report.WarrantyStatus != SerWarrantyStatusCode.Confirmed)
            return Fail(400, "ErrCarSv.Ser_ROWarrantyReport_HTCReject_InvalidWarrantyStatus", "Chỉ được từ chối BCBH từ trạng thái SENT hoặc CONF.");
        if (IsSelfApproval(report, actor))
            return Fail(403, "ErrCarSv.Ser_ROWarrantyReport_SelfApprovalDenied", SelfApprovalMsg);

        var now = DateTime.Now;
        report.WarrantyStatus = SerWarrantyStatusCode.Rejected;
        foreach (var s in report.ServiceItems) s.WarrantyStatus = SerWarrantyStatusCode.Rejected;
        foreach (var p in report.PartItems) p.WarrantyStatus = SerWarrantyStatusCode.Rejected;
        AddLog(report, SerWarrantyStatusCode.Rejected, note, creator, actor);
        report.LogLUDateTime = now;
        report.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectReport(report, true), "Đã từ chối BCBH (REJ).");
    }

    public async Task<SerApiResult<object>> NppSendHmcAsync(int rowId, string actor)
    {
        var report = await db.SerROWarrantyReports
            .Include(x => x.ServiceItems).Include(x => x.PartItems).Include(x => x.Transactions)
            .FirstOrDefaultAsync(x => x.Id == rowId);
        if (report == null)
            return Fail(404, "ErrCarSv.Ser_WarrantyReport_NotFound", "Không tìm thấy báo cáo bảo hành.");

        if (report.WarrantyStatus != SerWarrantyStatusCode.Accepted)
            return Fail(400, "ErrCarSv.Ser_ROWarrantyReport_SendHMC_InvalidStatus", "Chỉ được gửi HMC khi BCBH đã được chấp thuận (ACCE).");
        if (report.HMCApiStatus == "1")
            return Fail(400, "ErrCarSv.Ser_ROWarrantyReport_SendHMC_AlreadySent", "BCBH đã được gửi HMC thành công trước đó.");
        if (HmcGateway.IsBusy(report.HMCApiStatus, report.LogLUDateTime))
            return Fail(409, "ErrCarSv.Ser_ROWarrantyReport_SendHMC_InProgress", "BCBH đang được gửi sang HMC, vui lòng đợi rồi tải lại.");

        (HmcOutcome outcome, string? clm, string message) res = (HmcOutcome.NotConfigured, null, "Chưa cấu hình HMC_API_URL nên BCBH được ghi trạng thái PENDING_HMC, chưa gửi sang HMC.");
        if (HmcGateway.TryUrl(out var url))
        {
            // Ghi cờ SENDING trước khi gọi: hai người bấm cùng lúc thì người sau lỗi tranh chấp, không tạo hai hồ sơ ở Hãng.
            report.HMCApiStatus = HmcGateway.Sending;
            report.LogLUDateTime = DateTime.Now;
            await db.SaveChangesAsync();
            res = await HmcGateway.SendAsync(url, report.ROWNo, ProjectReport(report, true));
        }
        var now = DateTime.Now;
        report.HMCApiStatus = res.outcome switch { HmcOutcome.NotConfigured => "PENDING_HMC", HmcOutcome.Sent => "1", _ => "2" };
        if (res.outcome == HmcOutcome.Sent)
        {
            report.SyncHMCDateTime = now;
            if (!string.IsNullOrWhiteSpace(res.clm)) report.ClmRcptNo = res.clm;
        }
        AddLog(report, report.WarrantyStatus, $"Gửi HMC: {res.message}", null, actor);
        report.LogLUDateTime = now;
        report.LogLUBy = actor;
        await db.SaveChangesAsync();
        return res.outcome switch
        {
            HmcOutcome.Rejected => Fail(502, "ErrCarSv.Ser_ROWarrantyReport_SendHMC_Failed", res.message),
            HmcOutcome.Unreachable => Fail(502, "ErrCarSv.Ser_ROWarrantyReport_SendHMC_Unreachable", res.message),
            _ => Ok(ProjectReport(report, true), res.message)
        };
    }

    /// <summary>Mọi bước đổi trạng thái đều để lại một dòng nhật ký, kể cả khi người dùng không nhập ghi chú.</summary>
    private void AddLog(SerROWarrantyReport r, string status, string? note, string? creator, string actor) =>
        db.SerROWarrantyReportTransactions.Add(new SerROWarrantyReportTransaction
        {
            ROWId = r.Id, ROWNo = r.ROWNo, Creator = string.IsNullOrWhiteSpace(creator) ? actor : creator.Trim(),
            CreatedDate = DateTime.Now, CurrentStatus = status, Note = note?.Trim() ?? "", CreatedBy = actor
        });

    private static bool IsSelfApproval(SerROWarrantyReport report, string actor)
        => !string.IsNullOrWhiteSpace(actor) &&
           (string.Equals(report.CreatedBy, actor, StringComparison.OrdinalIgnoreCase)
            || string.Equals(report.UserCode, actor, StringComparison.OrdinalIgnoreCase)
            || string.Equals(report.Creator, actor, StringComparison.OrdinalIgnoreCase));

    private const string SelfApprovalMsg = "Đại lý không được tự duyệt/xử lý BCBH do chính mình tạo; chỉ NPP/HTC mới có quyền này.";

    private static bool IsValidNppTransition(string from, string to) => from switch
    {
        SerWarrantyStatusCode.Sent => to is SerWarrantyStatusCode.Confirmed or SerWarrantyStatusCode.Accepted
            or SerWarrantyStatusCode.Rejected or SerWarrantyStatusCode.HTCRevert,
        SerWarrantyStatusCode.Confirmed => to is SerWarrantyStatusCode.Sent or SerWarrantyStatusCode.Accepted
            or SerWarrantyStatusCode.Rejected or SerWarrantyStatusCode.HTCRevert,
        SerWarrantyStatusCode.Accepted => to == SerWarrantyStatusCode.Sent,
        _ => false
    };

    public async Task<SerApiResult<object>> NppUpdStatusSentAsync(int rowId, string? dealerCode, string? newStatus, string? creator, string? note, string actor)
    {
        var report = await db.SerROWarrantyReports
            .Include(x => x.ServiceItems).Include(x => x.PartItems).Include(x => x.Transactions)
            .FirstOrDefaultAsync(x => x.Id == rowId);
        if (report == null)
            return Fail(404, "ErrCarSv.Ser_WarrantyReport_NotFound", "Không tìm thấy báo cáo bảo hành.");

        var st = string.IsNullOrWhiteSpace(newStatus) ? SerWarrantyStatusCode.Sent : newStatus.Trim().ToUpperInvariant();
        var now = DateTime.Now;
        if (!string.IsNullOrWhiteSpace(dealerCode) && !string.Equals(report.DealerCode, dealerCode.Trim(), StringComparison.OrdinalIgnoreCase))
            return Fail(400, "ErrCarSv.Ser_ROWarrantyReport_DealerCodeNotMatch", $"DealerCode không khớp với hồ sơ {report.ROWNo}; không được phép ghi đè DealerCode.");
        if (IsSelfApproval(report, actor))
            return Fail(403, "ErrCarSv.Ser_ROWarrantyReport_SelfApprovalDenied", SelfApprovalMsg);
        if (!IsValidNppTransition(report.WarrantyStatus, st))
            return Fail(400, "ErrCarSv.Ser_ROWarrantyReport_InvalidTransition",
                $"Không được chuyển BCBH từ trạng thái {report.WarrantyStatus} sang {st}.");
        if (report.WarrantyStatus == SerWarrantyStatusCode.Accepted && report.HMCApiStatus == "1")
            return Fail(400, "ErrCarSv.Ser_ROWarrantyReport_InvalidTransition", "BCBH đã gửi HMC thành công, không thể rollback về SENT.");
        report.WarrantyStatus = st;
        foreach (var s in report.ServiceItems) s.WarrantyStatus = st;
        foreach (var p in report.PartItems) p.WarrantyStatus = st;
        AddLog(report, st, note, creator, actor);
        report.LogLUDateTime = now;
        report.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectReport(report, true));
    }

    public async Task<SerApiResult<object>> BuildPrintAsync(int rowId, string templateCode)
    {
        var r = await db.SerROWarrantyReports.AsNoTracking()
            .Include(x => x.ServiceItems).Include(x => x.PartItems)
            .FirstOrDefaultAsync(x => x.Id == rowId);
        if (r == null)
            return Fail(404, "ErrCarSv.SerROWarrantyReportDealerPrintDL_ROIDInvalid", $"Không tìm thấy BCBH ROWID={rowId}.");

        var totalService = RoundMoney(r.ServiceItems.Sum(x => x.Amount));
        var totalPart = RoundMoney(r.PartItems.Sum(x => x.Amount));
        return Ok(new
        {
            templateCode,
            reportNo = r.ROWNo,
            roNo = r.RONo,
            dealerCode = r.DealerCode,
            customerName = r.CusName,
            customerAddress = r.CusAddress,
            customerTel = r.CusTel,
            frameNo = r.FrameNo,
            plateNo = r.PlateNo,
            km = r.Km,
            startDate = r.StartDate?.ToString("yyyy-MM-dd"),
            endDate = r.FinishedDate?.ToString("yyyy-MM-dd"),
            cusRequest = r.CusRequest,
            carStatus = r.CarStatus,
            totalServicePrice = totalService,
            totalPartPrice = totalPart,
            totalPrice = RoundMoney(totalService + totalPart),
            services = r.ServiceItems.Select(s => new { s.SerCode, s.SerName, s.Factor, s.Price, s.VAT, s.Amount }),
            parts = r.PartItems.Select(p => new { p.PartCode, p.VieName, p.Unit, p.Quantity, p.Price, p.VAT, p.Amount })
        });
    }

    public async Task<string> BuildExportCsvAsync(
        string? dealerCode, string? frameNo, string? plateNo,
        DateTime? createdDateFrom, DateTime? createdDateTo,
        string? rowTypeCode, string? rowTypeDtlCode,
        string? isPending, string? isSent, string? isConfirmed,
        string? isHtcRevert, string? isAccept, string? isReject)
    {
        var q = await BuildSearchQueryAsync(dealerCode, frameNo, plateNo, createdDateFrom, createdDateTo,
            rowTypeCode, rowTypeDtlCode, isPending, isSent, isConfirmed, isHtcRevert, isAccept, isReject);
        var items = await q.OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("ROWID,ROWNO,DEALERCODE,ROID,RONO,FRAMENO,PLATENO,CUSNAME,ROWTYPECODE,ROWTYPEDTLCODE,ERRORCODEPN,ERRORCODECD,WARRANTYSTATUS,TOTALAMOUNT,CREATEDDATE");
        foreach (var r in items)
        {
            sb.AppendLine(string.Join(",",
                r.Id, EscCsv(r.ROWNo), EscCsv(r.DealerCode), r.ROId, EscCsv(r.RONo),
                EscCsv(r.FrameNo), EscCsv(r.PlateNo), EscCsv(r.CusName),
                EscCsv(r.ROWTypeCode), EscCsv(r.ROWTypeDtlCode),
                EscCsv(r.ErrorCodePN), EscCsv(r.ErrorCodeCD),
                EscCsv(r.WarrantyStatus), r.TotalAmount, r.CreatedDate.ToString("yyyy-MM-dd")));
        }
        return sb.ToString();
    }
}
