using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerROWarrantyNppActionDto
{
    public int ROWID { get; set; }
    public string? DealerCode { get; set; }
    public string? Note { get; set; }
    public DateTime? ApprovedDate { get; set; }
    public string? CusRequest { get; set; }
    public string? CarStatus { get; set; }
    public string? NaturalCode { get; set; }
    public string? CauseCode { get; set; }
    public string? HMCApiStatus { get; set; }
    public string? ClmRcptNo { get; set; }
    public string? HTCROWNo { get; set; }
    public List<SerROWarrantyServiceItemDto>? Lst_Ser_ROWarrantyReportServiceItems { get; set; }
    public List<SerROWarrantyPartItemDto>? Lst_Ser_ROWarrantyReportPartItems { get; set; }
}

public class SerROWarrantyNppApprAutoItemDto
{
    public int ROWID { get; set; }
    public string? DealerCode { get; set; }
}

public class SerROWarrantyNppApprAutoRqDto
{
    public List<SerROWarrantyNppApprAutoItemDto>? Lst_Ser_ROWarrantyReport { get; set; }
    public DateTime? ApprovedDate { get; set; }
    public string? Note { get; set; }
}

public interface ISerROWarrantyReportNPPService
{
    Task<SerPagedData<object>> SearchHQAsync(
        string? dealerCode, string? rowNo, string? htcRowNo, string? frameNo, string? plateNo,
        DateTime? createdDateFrom, DateTime? createdDateTo, DateTime? approvedDateFrom, DateTime? approvedDateTo,
        string? rowTypeCode, string? rowTypeDtlCode, string? warrantyStatus, string? hmcApiStatus,
        int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByROWIDHQAsync(int rowId);
    Task<SerApiResult<object>> ApprAutoHQAsync(SerROWarrantyNppApprAutoRqDto? rq, string actor);
    Task<SerApiResult<object>> SendHMCHQAsync(SerROWarrantyNppActionDto? rq, string actor);
    Task<SerApiResult<object>> UpdStatusSentHQAsync(SerROWarrantyNppActionDto? rq, string actor);
    Task<SerApiResult<object>> ConfirmHQAsync(SerROWarrantyNppActionDto? rq, string actor);
    Task<SerApiResult<object>> AcceptHQAsync(SerROWarrantyNppActionDto? rq, string actor);
    Task<SerApiResult<object>> RevertHQAsync(SerROWarrantyNppActionDto? rq, string actor);
    Task<SerApiResult<object>> RejectHQAsync(SerROWarrantyNppActionDto? rq, string actor);
    Task<SerApiResult<object>> UpdateROAttachmentFlagHMCHQAsync(SerROAttachmentBatchRqDto? rq);
    Task<string> BuildExportCsvAsync(
        string? dealerCode, string? rowNo, string? htcRowNo, string? frameNo, string? plateNo,
        DateTime? createdDateFrom, DateTime? createdDateTo, DateTime? approvedDateFrom, DateTime? approvedDateTo,
        string? rowTypeCode, string? rowTypeDtlCode, string? warrantyStatus, string? hmcApiStatus);
    Task<SerApiResult<object>> BuildPrintHQAsync(int rowId, string template);
}

/// <summary>
/// Port 1:1 SerROWarrantyReportNPPController.cs (17 actions) &amp; BizCarSv.WarrantyReport.cs — Luồng duyệt BCBH phía NPP/HTC.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerROWarrantyReportNPPController.cs
/// </summary>
public class SerROWarrantyReportNPPService(AppDbContext db) : ISerROWarrantyReportNPPService
{
    private static string ResolveHmcApiStatusName(string? warrantyStatus, string? hmcApiStatus)
    {
        if (warrantyStatus != SerWarrantyStatusCode.Accepted) return "";
        return hmcApiStatus switch
        {
            "1" => "Đã gửi thành công",
            "2" => "Gửi Không thành công",
            _ => "Chưa gửi"
        };
    }

    private IQueryable<SerROWarrantyReport> BuildSearchQuery(
        string? dealerCode, string? rowNo, string? htcRowNo, string? frameNo, string? plateNo,
        DateTime? createdDateFrom, DateTime? createdDateTo, DateTime? approvedDateFrom, DateTime? approvedDateTo,
        string? rowTypeCode, string? rowTypeDtlCode, string? warrantyStatus, string? hmcApiStatus)
    {
        var q = db.SerROWarrantyReports.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(dealerCode)) { var dc = dealerCode.Trim(); q = q.Where(x => x.DealerCode == dc); }
        if (!string.IsNullOrWhiteSpace(rowNo)) { var rn = rowNo.Trim(); q = q.Where(x => x.ROWNo == rn); }
        if (!string.IsNullOrWhiteSpace(htcRowNo)) { var hr = htcRowNo.Trim(); q = q.Where(x => x.HTCROWNo == hr); }
        if (!string.IsNullOrWhiteSpace(frameNo)) { var fn = $"%{frameNo.Trim()}%"; q = q.Where(x => EF.Functions.Like(x.FrameNo ?? "", fn)); }
        if (!string.IsNullOrWhiteSpace(plateNo)) { var pn = $"%{plateNo.Trim()}%"; q = q.Where(x => EF.Functions.Like(x.PlateNo ?? "", pn)); }
        if (!string.IsNullOrWhiteSpace(rowTypeCode)) { var tc = rowTypeCode.Trim(); q = q.Where(x => x.ROWTypeCode == tc); }
        if (!string.IsNullOrWhiteSpace(rowTypeDtlCode)) { var dc2 = rowTypeDtlCode.Trim(); q = q.Where(x => x.ROWTypeDtlCode == dc2); }
        if (!string.IsNullOrWhiteSpace(warrantyStatus)) { var ws = warrantyStatus.Trim(); q = q.Where(x => x.WarrantyStatus == ws); }
        if (!string.IsNullOrWhiteSpace(hmcApiStatus)) { var hs = hmcApiStatus.Trim(); q = q.Where(x => x.HMCApiStatus == hs); }
        if (createdDateFrom.HasValue) q = q.Where(x => x.CreatedDate >= createdDateFrom.Value.Date);
        if (createdDateTo.HasValue) q = q.Where(x => x.CreatedDate < createdDateTo.Value.Date.AddDays(1));
        if (approvedDateFrom.HasValue) q = q.Where(x => x.ApprovedDate >= approvedDateFrom.Value.Date);
        if (approvedDateTo.HasValue) q = q.Where(x => x.ApprovedDate < approvedDateTo.Value.Date.AddDays(1));
        return q;
    }

    public async Task<SerPagedData<object>> SearchHQAsync(
        string? dealerCode, string? rowNo, string? htcRowNo, string? frameNo, string? plateNo,
        DateTime? createdDateFrom, DateTime? createdDateTo, DateTime? approvedDateFrom, DateTime? approvedDateTo,
        string? rowTypeCode, string? rowTypeDtlCode, string? warrantyStatus, string? hmcApiStatus,
        int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildSearchQuery(dealerCode, rowNo, htcRowNo, frameNo, plateNo,
            createdDateFrom, createdDateTo, approvedDateFrom, approvedDateTo,
            rowTypeCode, rowTypeDtlCode, warrantyStatus, hmcApiStatus);

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.Id)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var dataList = items.Select(r => (object)new
        {
            rowId = r.Id,
            r.ROWNo,
            htcRowNo = r.HTCROWNo,
            r.DealerCode,
            r.ROId,
            r.RONo,
            r.FrameNo,
            r.PlateNo,
            r.ModelName,
            r.CusId,
            r.CusName,
            r.Km,
            r.ROWTID,
            r.ROWTypeCode,
            r.ROWTypeName,
            r.ROWTypeDtlCode,
            r.ROWTypeDtlName,
            r.ErrorCodePN,
            r.ErrorNamePN,
            r.ErrorCodeCD,
            r.ErrorNameCD,
            r.NaturalCode,
            r.CauseCode,
            r.WarrantyStatus,
            warrantyStatusText = r.WarrantyStatusText,
            r.FlagReadySend,
            r.HMCApiStatus,
            hmcApiStatusName = ResolveHmcApiStatusName(r.WarrantyStatus, r.HMCApiStatus),
            r.ClmRcptNo,
            r.SyncHMCDateTime,
            r.ApprovedDate,
            r.ApprovedBy,
            r.TotalAmount,
            r.Note,
            r.CreatedDate,
            r.CreatedBy,
            r.LogLUDateTime,
            r.LogLUBy
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(dataList, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByROWIDHQAsync(int rowId)
    {
        var r = await db.SerROWarrantyReports.AsNoTracking()
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .Include(x => x.Transactions)
            .FirstOrDefaultAsync(x => x.Id == rowId);
        if (r == null)
            return new(false, 404, "ErrCarSv.Ser_WarrantyReport_NotFound", $"Không tìm thấy BCBH ROWID={rowId}.", null);

        var atts = await db.SerROAttachments.AsNoTracking()
            .Where(a => a.ROId == r.ROId)
            .OrderBy(a => a.Id)
            .Select(a => new { a.Id, a.ROId, a.RONo, a.AttachmentType, a.ImageName, a.ImagePath, a.ROWPTCode, a.Remark, a.FlagHMC })
            .ToListAsync();

        return new(true, 200, "0", "OK", new
        {
            Ser_ROWarrantyReport = new
            {
                rowId = r.Id, r.ROWNo, htcRowNo = r.HTCROWNo, r.DealerCode, r.ROId, r.RONo,
                r.Creator, r.CreatorName, r.CreatedDate, r.CreatedBy, r.Assistant,
                r.CusId, r.CusName, r.CusAddress, r.CusTel, r.CusPhone,
                r.CarId, r.FrameNo, r.PlateNo, r.ModelName, r.BatteryNo, r.SerialNo,
                r.WarrantyRegistrationDate, r.WarrantyExpiresDate, r.CusConfirmedWarrantyDate,
                r.CheckInDate, r.StartDate, r.FinishedDate, r.CusRequest, r.CarStatus,
                r.Km, r.NaturalCode, r.CauseCode, r.WarrantyStatus, r.WarrantyStatusText,
                r.ROWTID, r.ROWTypeCode, r.ROWTypeName, r.ROWTypeDtlCode, r.ROWTypeDtlName,
                r.ErrorCodePN, r.ErrorNamePN, r.ErrorCodeCD, r.ErrorNameCD,
                r.PartIDError, r.PartCodeError, r.PartNameError,
                r.FlagReadySend, r.Note, r.ApprovedDate, r.ApprovedBy,
                r.SyncHMCDateTime, r.HMCApiStatus,
                hmcApiStatusName = ResolveHmcApiStatusName(r.WarrantyStatus, r.HMCApiStatus),
                r.ClmRcptNo, r.TotalAmount, r.LogLUDateTime, r.LogLUBy
            },
            Lst_Ser_ROWarrantyReportServiceItems = r.ServiceItems,
            Lst_Ser_ROWarrantyReportPartItems = r.PartItems,
            Lst_Ser_ROWarrantyReportTransaction = r.Transactions.OrderByDescending(t => t.Id).ToList(),
            Lst_Ser_ROAttachment = atts
        });
    }

    private const string SelfApprovalMsg = "Đại lý không được tự duyệt/xử lý BCBH do chính mình tạo; chỉ NPP/HTC mới có quyền này.";

    private static bool IsSelfApproval(SerROWarrantyReport r, string actor)
        => !string.IsNullOrWhiteSpace(actor) &&
           (string.Equals(r.CreatedBy, actor, StringComparison.OrdinalIgnoreCase)
            || string.Equals(r.UserCode, actor, StringComparison.OrdinalIgnoreCase)
            || string.Equals(r.Creator, actor, StringComparison.OrdinalIgnoreCase));

    private async Task MarkBulletinsFinishedIfAnyAsync(SerROWarrantyReport r)
    {
        if (string.IsNullOrWhiteSpace(r.FrameNo)) return;
        var bulletinIds = r.ServiceItems
            .Where(s => !string.IsNullOrWhiteSpace(s.BulletinID) && int.TryParse(s.BulletinID, out _))
            .Select(s => int.Parse(s.BulletinID!))
            .Distinct()
            .ToList();
        if (bulletinIds.Count == 0 && !string.IsNullOrWhiteSpace(r.BulletinIDCVC) && int.TryParse(r.BulletinIDCVC, out var bid))
            bulletinIds.Add(bid);
        if (bulletinIds.Count == 0) return;

        var vins = await db.BtlBulletinVINs
            .Where(v => bulletinIds.Contains(v.BulletinId) && v.VinNo == r.FrameNo)
            .ToListAsync();
        foreach (var v in vins) v.Status = "F";
    }

    public async Task<SerApiResult<object>> ApprAutoHQAsync(SerROWarrantyNppApprAutoRqDto? rq, string actor)
    {
        if (rq?.Lst_Ser_ROWarrantyReport == null || rq.Lst_Ser_ROWarrantyReport.Count == 0)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPApprAutoHQ_InvalidInput", "Danh sách báo cáo duyệt tự động không hợp lệ.", null);

        var approvedDate = rq.ApprovedDate ?? DateTime.Now;
        var processed = new List<object>();

        foreach (var item in rq.Lst_Ser_ROWarrantyReport)
        {
            if (item.ROWID <= 0)
                return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPApprAutoHQ_InvalidInput", "ROWID không hợp lệ.", null);
            if (string.IsNullOrWhiteSpace(item.DealerCode))
                return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPApprAutoHQ_DealerCodeInvalid", "DealerCode không hợp lệ.", null);

            var r = await db.SerROWarrantyReports
                .Include(x => x.ServiceItems)
                .Include(x => x.PartItems)
                .FirstOrDefaultAsync(x => x.Id == item.ROWID);
            if (r == null)
                return new(false, 404, "ErrCarSv.Ser_WarrantyReport_NotFound", $"Không tìm thấy BCBH ROWID={item.ROWID}.", null);
            if (r.DealerCode != item.DealerCode.Trim())
                return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPApprAutoHQ_DealerCodeInvalid", $"DealerCode của BCBH {r.ROWNo} không khớp.", null);
            if (IsSelfApproval(r, actor))
                return new(false, 403, "ErrCarSv.SerROWarrantyReportNPP_SelfApprovalDenied", SelfApprovalMsg, null);
            if (r.WarrantyStatus != SerWarrantyStatusCode.Sent && r.WarrantyStatus != SerWarrantyStatusCode.Confirmed)
                return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPApprAutoHQ_WarrantyStatusInvalid",
                    $"BCBH {r.ROWNo} ở trạng thái {r.WarrantyStatus}, chỉ duyệt tự động khi SENT hoặc CONF.", null);

            r.WarrantyStatus = SerWarrantyStatusCode.Accepted;
            r.ApprovedDate = approvedDate;
            r.ApprovedBy = actor;
            r.HTCROWNo ??= $"HTC-{r.ROWNo}";
            r.LogLUDateTime = DateTime.Now;
            r.LogLUBy = actor;
            foreach (var s in r.ServiceItems) { s.WarrantyStatus = SerWarrantyStatusCode.Accepted; s.ApprovedDate = approvedDate; s.ApprovedBy = actor; }
            foreach (var p in r.PartItems) { p.WarrantyStatus = SerWarrantyStatusCode.Accepted; p.ApprovedDate = approvedDate; p.ApprovedBy = actor; }

            await MarkBulletinsFinishedIfAnyAsync(r);
            db.SerROWarrantyReportTransactions.Add(new SerROWarrantyReportTransaction
            {
                ROWId = r.Id, ROWNo = r.ROWNo, Creator = actor, CreatedBy = actor,
                CurrentStatus = SerWarrantyStatusCode.Accepted,
                Note = string.IsNullOrWhiteSpace(rq.Note) ? "NPP duyệt tự động" : rq.Note.Trim()
            });
            processed.Add(new { rowId = r.Id, r.ROWNo, r.HTCROWNo, r.WarrantyStatus });
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "Duyệt tự động thành công.", processed);
    }

    public async Task<SerApiResult<object>> SendHMCHQAsync(SerROWarrantyNppActionDto? rq, string actor)
    {
        if (rq == null || rq.ROWID <= 0)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPPrintHQ_ROIDInvalid", "ROWID không hợp lệ.", null);

        var r = await db.SerROWarrantyReports.FirstOrDefaultAsync(x => x.Id == rq.ROWID);
        if (r == null)
            return new(false, 404, "ErrCarSv.Ser_WarrantyReport_NotFound", $"Không tìm thấy BCBH ROWID={rq.ROWID}.", null);

        if (r.WarrantyStatus != SerWarrantyStatusCode.Accepted)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPSendHMC_InvalidStatus", "Chỉ được gửi HMC khi BCBH đã được chấp thuận (ACCE).", null);
        if (r.HMCApiStatus == "1")
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPSendHMC_AlreadySent", "BCBH đã được gửi HMC thành công trước đó.", null);

        var now = DateTime.Now;
        var hmcUrl = Environment.GetEnvironmentVariable("HMC_API_URL");
        string resultMsg;
        if (string.IsNullOrWhiteSpace(hmcUrl) || !Uri.TryCreate(hmcUrl.Trim(), UriKind.Absolute, out var hmcUri))
        {
            // Chưa cấu hình HMC: không giả lập thành công, không sinh mã giả.
            r.HMCApiStatus = "PENDING_HMC";
            resultMsg = "Chưa cấu hình HMC_API_URL nên BCBH được ghi trạng thái PENDING_HMC, chưa gửi sang HMC.";
        }
        else
        {
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
                var payload = System.Text.Json.JsonSerializer.Serialize(new
                {
                    rowId = r.Id, r.ROWNo, r.HTCROWNo, r.DealerCode, r.RONo, r.FrameNo, r.PlateNo,
                    r.ModelName, r.WarrantyStatus, r.ApprovedDate, r.TotalAmount
                });
                using var content = new StringContent(payload, Encoding.UTF8, "application/json");
                using var resp = await http.PostAsync(hmcUri, content);
                var body = await resp.Content.ReadAsStringAsync();
                if (!resp.IsSuccessStatusCode)
                {
                    r.HMCApiStatus = "2";
                    r.LogLUDateTime = now;
                    r.LogLUBy = actor;
                    await db.SaveChangesAsync();
                    return new(false, (int)resp.StatusCode, "ErrCarSv.SerROWarrantyReportNPPSendHMC_Failed",
                        $"HMC trả lỗi HTTP {(int)resp.StatusCode}. BCBH được ghi nhận trạng thái gửi không thành công.", null);
                }
                string? clm = null;
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(body);
                    foreach (var prop in doc.RootElement.EnumerateObject())
                        if (string.Equals(prop.Name, "clmRcptNo", StringComparison.OrdinalIgnoreCase) && prop.Value.ValueKind == System.Text.Json.JsonValueKind.String)
                            clm = prop.Value.GetString();
                }
                catch (Exception ex) { Serilog.Log.Debug(ex, "SerROWarrantyReportNPPService: phản hồi HMC không phải JSON chuẩn."); }

                r.HMCApiStatus = "1";
                r.SyncHMCDateTime = now;
                if (!string.IsNullOrWhiteSpace(clm)) r.ClmRcptNo = clm;
                else if (!string.IsNullOrWhiteSpace(rq.ClmRcptNo)) r.ClmRcptNo = rq.ClmRcptNo.Trim();
                resultMsg = "Đã gửi BCBH lên HMC.";
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                r.HMCApiStatus = "2";
                r.LogLUDateTime = now;
                r.LogLUBy = actor;
                await db.SaveChangesAsync();
                return new(false, 502, "ErrCarSv.SerROWarrantyReportNPPSendHMC_Unreachable", "Không kết nối được tới HMC. Vui lòng thử lại sau.", null);
            }
        }

        r.LogLUDateTime = now;
        r.LogLUBy = actor;
        db.SerROWarrantyReportTransactions.Add(new SerROWarrantyReportTransaction
        {
            ROWId = r.Id, ROWNo = r.ROWNo, Creator = actor, CreatedBy = actor,
            CurrentStatus = r.WarrantyStatus,
            Note = string.IsNullOrWhiteSpace(rq.Note) ? $"Gửi HMC: {r.HMCApiStatus}" : rq.Note.Trim()
        });
        await db.SaveChangesAsync();

        return new(true, 200, "0", resultMsg, new
        {
            rowId = r.Id, r.ROWNo, r.HTCROWNo, r.ClmRcptNo, r.HMCApiStatus,
            hmcApiStatusName = ResolveHmcApiStatusName(r.WarrantyStatus, r.HMCApiStatus),
            r.SyncHMCDateTime
        });
    }

    public async Task<SerApiResult<object>> UpdStatusSentHQAsync(SerROWarrantyNppActionDto? rq, string actor)
    {
        if (rq == null || rq.ROWID <= 0)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPPrintHQ_ROIDInvalid", "ROWID không hợp lệ.", null);

        var r = await db.SerROWarrantyReports
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .FirstOrDefaultAsync(x => x.Id == rq.ROWID);
        if (r == null)
            return new(false, 404, "ErrCarSv.Ser_WarrantyReport_NotFound", $"Không tìm thấy BCBH ROWID={rq.ROWID}.", null);

        if (IsSelfApproval(r, actor))
            return new(false, 403, "ErrCarSv.SerROWarrantyReportNPP_SelfApprovalDenied", SelfApprovalMsg, null);
        if (r.WarrantyStatus != SerWarrantyStatusCode.Confirmed && r.WarrantyStatus != SerWarrantyStatusCode.Accepted)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPUpdStatusSent_InvalidStatus",
                $"Không được chuyển BCBH từ trạng thái {r.WarrantyStatus} về SENT.", null);
        if (r.WarrantyStatus == SerWarrantyStatusCode.Accepted && r.HMCApiStatus == "1")
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPUpdStatusSent_InvalidStatus", "BCBH đã gửi HMC thành công, không thể rollback về SENT.", null);
        if (!string.IsNullOrWhiteSpace(rq.DealerCode) && !string.Equals(r.DealerCode, rq.DealerCode.Trim(), StringComparison.OrdinalIgnoreCase))
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPUpdStatusSent_DealerCodeInvalid", $"DealerCode không khớp với BCBH {r.ROWNo}; không được ghi đè DealerCode.", null);

        r.WarrantyStatus = SerWarrantyStatusCode.Sent;
        r.LogLUDateTime = DateTime.Now;
        r.LogLUBy = actor;
        foreach (var s in r.ServiceItems) s.WarrantyStatus = SerWarrantyStatusCode.Sent;
        foreach (var p in r.PartItems) p.WarrantyStatus = SerWarrantyStatusCode.Sent;

        db.SerROWarrantyReportTransactions.Add(new SerROWarrantyReportTransaction
        {
            ROWId = r.Id, ROWNo = r.ROWNo, Creator = actor, CreatedBy = actor,
            CurrentStatus = SerWarrantyStatusCode.Sent,
            Note = string.IsNullOrWhiteSpace(rq.Note) ? "NPP - Rollback - Sent" : rq.Note.Trim()
        });
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Đã chuyển trạng thái về SENT.", new { rowId = r.Id, r.ROWNo, r.WarrantyStatus });
    }

    public async Task<SerApiResult<object>> ConfirmHQAsync(SerROWarrantyNppActionDto? rq, string actor)
    {
        if (rq == null || rq.ROWID <= 0)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPPrintHQ_ROIDInvalid", "ROWID không hợp lệ.", null);

        var r = await db.SerROWarrantyReports
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .FirstOrDefaultAsync(x => x.Id == rq.ROWID);
        if (r == null)
            return new(false, 404, "ErrCarSv.Ser_WarrantyReport_NotFound", $"Không tìm thấy BCBH ROWID={rq.ROWID}.", null);

        if (IsSelfApproval(r, actor))
            return new(false, 403, "ErrCarSv.SerROWarrantyReportNPP_SelfApprovalDenied", SelfApprovalMsg, null);
        if (r.WarrantyStatus != SerWarrantyStatusCode.Sent)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPConfirmHQ_WarrantyStatusInvalid", $"BCBH {r.ROWNo} ở trạng thái {r.WarrantyStatus}, chỉ xác nhận (CONF) khi SENT.", null);

        r.WarrantyStatus = SerWarrantyStatusCode.Confirmed;
        r.LogLUDateTime = DateTime.Now;
        r.LogLUBy = actor;
        foreach (var s in r.ServiceItems) s.WarrantyStatus = SerWarrantyStatusCode.Confirmed;
        foreach (var p in r.PartItems) p.WarrantyStatus = SerWarrantyStatusCode.Confirmed;

        if (!string.IsNullOrWhiteSpace(rq.Note))
        {
            db.SerROWarrantyReportTransactions.Add(new SerROWarrantyReportTransaction
            {
                ROWId = r.Id, ROWNo = r.ROWNo, Creator = actor, CreatedBy = actor,
                CurrentStatus = SerWarrantyStatusCode.Confirmed, Note = rq.Note.Trim()
            });
        }
        await db.SaveChangesAsync();
        return new(true, 200, "0", "NPP đã xác nhận (CONF) BCBH.", new { rowId = r.Id, r.ROWNo, r.WarrantyStatus });
    }

    public async Task<SerApiResult<object>> AcceptHQAsync(SerROWarrantyNppActionDto? rq, string actor)
    {
        if (rq == null || rq.ROWID <= 0)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPPrintHQ_ROIDInvalid", "ROWID không hợp lệ.", null);
        if (!rq.ApprovedDate.HasValue)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPAcceptHQ_ApprovedDateEmpty", "Ngày chấp thuận bảo hành không được trống.", null);

        var r = await db.SerROWarrantyReports
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .FirstOrDefaultAsync(x => x.Id == rq.ROWID);
        if (r == null)
            return new(false, 404, "ErrCarSv.Ser_WarrantyReport_NotFound", $"Không tìm thấy BCBH ROWID={rq.ROWID}.", null);

        if (rq.ApprovedDate.Value.Date < r.CreatedDate.Date)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPAcceptHQ_ApprovedDateEmpty", "Ngày chấp thuận không được nhỏ hơn ngày tạo BCBH.", null);

        if (IsSelfApproval(r, actor))
            return new(false, 403, "ErrCarSv.SerROWarrantyReportNPP_SelfApprovalDenied", SelfApprovalMsg, null);
        if (r.WarrantyStatus != SerWarrantyStatusCode.Sent && r.WarrantyStatus != SerWarrantyStatusCode.Confirmed)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPAcceptHQ_WarrantyStatusInvalid", $"BCBH {r.ROWNo} ở trạng thái {r.WarrantyStatus}, chỉ chấp thuận khi SENT hoặc CONF.", null);
        if (!string.IsNullOrWhiteSpace(rq.DealerCode) && !string.Equals(r.DealerCode, rq.DealerCode.Trim(), StringComparison.OrdinalIgnoreCase))
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPAcceptHQ_DealerCodeInvalid", $"DealerCode không khớp với BCBH {r.ROWNo}.", null);

        if (rq.CusRequest != null) r.CusRequest = rq.CusRequest;
        if (rq.CarStatus != null) r.CarStatus = rq.CarStatus;
        if (rq.NaturalCode != null) r.NaturalCode = rq.NaturalCode;
        if (rq.CauseCode != null) r.CauseCode = rq.CauseCode;
        if (rq.Note != null) r.Note = rq.Note;

        r.WarrantyStatus = SerWarrantyStatusCode.Accepted;
        r.ApprovedDate = rq.ApprovedDate.Value;
        r.ApprovedBy = actor;
        r.HTCROWNo ??= $"HTC-{r.ROWNo}";
        r.LogLUDateTime = DateTime.Now;
        r.LogLUBy = actor;

        foreach (var s in r.ServiceItems) { s.WarrantyStatus = SerWarrantyStatusCode.Accepted; s.ApprovedDate = rq.ApprovedDate.Value; s.ApprovedBy = actor; }
        foreach (var p in r.PartItems) { p.WarrantyStatus = SerWarrantyStatusCode.Accepted; p.ApprovedDate = rq.ApprovedDate.Value; p.ApprovedBy = actor; }

        await MarkBulletinsFinishedIfAnyAsync(r);

        if (!string.IsNullOrWhiteSpace(rq.Note))
        {
            db.SerROWarrantyReportTransactions.Add(new SerROWarrantyReportTransaction
            {
                ROWId = r.Id, ROWNo = r.ROWNo, Creator = actor, CreatedBy = actor,
                CurrentStatus = SerWarrantyStatusCode.Accepted, Note = rq.Note.Trim()
            });
        }
        await db.SaveChangesAsync();
        return new(true, 200, "0", "NPP đã chấp thuận (ACCE) BCBH.", new
        {
            rowId = r.Id, r.ROWNo, r.HTCROWNo, r.WarrantyStatus, r.ApprovedDate, r.ApprovedBy
        });
    }

    public async Task<SerApiResult<object>> RevertHQAsync(SerROWarrantyNppActionDto? rq, string actor)
    {
        if (rq == null || rq.ROWID <= 0)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPPrintHQ_ROIDInvalid", "ROWID không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.Note))
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPRevertHQ_NoteEmpty", "Lý do trả lại (Note) không được trống.", null);
        if (!rq.ApprovedDate.HasValue)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPRevertHQ_ApprovedDateEmpty", "Ngày xử lý (ApprovedDate) không được trống.", null);

        var r = await db.SerROWarrantyReports
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .FirstOrDefaultAsync(x => x.Id == rq.ROWID);
        if (r == null)
            return new(false, 404, "ErrCarSv.Ser_WarrantyReport_NotFound", $"Không tìm thấy BCBH ROWID={rq.ROWID}.", null);

        if (rq.ApprovedDate.Value.Date < r.CreatedDate.Date)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPRevertHQ_InvalidApprovedDate", "Ngày trả lại không được nhỏ hơn ngày tạo BCBH.", null);

        if (IsSelfApproval(r, actor))
            return new(false, 403, "ErrCarSv.SerROWarrantyReportNPP_SelfApprovalDenied", SelfApprovalMsg, null);
        if (r.WarrantyStatus != SerWarrantyStatusCode.Sent && r.WarrantyStatus != SerWarrantyStatusCode.Confirmed)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPRevertHQ_WarrantyStatusInvalid", $"BCBH {r.ROWNo} ở trạng thái {r.WarrantyStatus}, chỉ trả lại khi SENT hoặc CONF.", null);

        r.WarrantyStatus = SerWarrantyStatusCode.HTCRevert;
        r.ApprovedDate = rq.ApprovedDate.Value;
        r.ApprovedBy = actor;
        r.Note = rq.Note.Trim();
        r.LogLUDateTime = DateTime.Now;
        r.LogLUBy = actor;
        foreach (var s in r.ServiceItems) s.WarrantyStatus = SerWarrantyStatusCode.Rejected;
        foreach (var p in r.PartItems) p.WarrantyStatus = SerWarrantyStatusCode.Rejected;

        db.SerROWarrantyReportTransactions.Add(new SerROWarrantyReportTransaction
        {
            ROWId = r.Id, ROWNo = r.ROWNo, Creator = actor, CreatedBy = actor,
            CurrentStatus = SerWarrantyStatusCode.HTCRevert, Note = rq.Note.Trim()
        });
        await db.SaveChangesAsync();
        return new(true, 200, "0", "NPP đã trả lại đại lý sửa (REVERT).", new { rowId = r.Id, r.ROWNo, r.WarrantyStatus, r.ApprovedDate });
    }

    public async Task<SerApiResult<object>> RejectHQAsync(SerROWarrantyNppActionDto? rq, string actor)
    {
        if (rq == null || rq.ROWID <= 0)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPPrintHQ_ROIDInvalid", "ROWID không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.Note))
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPRejectHQ_NoteEmpty", "Lý do từ chối (Note) không được trống.", null);

        var r = await db.SerROWarrantyReports
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .FirstOrDefaultAsync(x => x.Id == rq.ROWID);
        if (r == null)
            return new(false, 404, "ErrCarSv.Ser_WarrantyReport_NotFound", $"Không tìm thấy BCBH ROWID={rq.ROWID}.", null);

        if (IsSelfApproval(r, actor))
            return new(false, 403, "ErrCarSv.SerROWarrantyReportNPP_SelfApprovalDenied", SelfApprovalMsg, null);
        if (r.WarrantyStatus != SerWarrantyStatusCode.Sent && r.WarrantyStatus != SerWarrantyStatusCode.Confirmed)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPRejectHQ_WarrantyStatusInvalid", $"BCBH {r.ROWNo} ở trạng thái {r.WarrantyStatus}, chỉ từ chối khi SENT hoặc CONF.", null);

        r.WarrantyStatus = SerWarrantyStatusCode.Rejected;
        r.Note = rq.Note.Trim();
        r.LogLUDateTime = DateTime.Now;
        r.LogLUBy = actor;
        foreach (var s in r.ServiceItems) s.WarrantyStatus = SerWarrantyStatusCode.Rejected;
        foreach (var p in r.PartItems) p.WarrantyStatus = SerWarrantyStatusCode.Rejected;

        db.SerROWarrantyReportTransactions.Add(new SerROWarrantyReportTransaction
        {
            ROWId = r.Id, ROWNo = r.ROWNo, Creator = actor, CreatedBy = actor,
            CurrentStatus = SerWarrantyStatusCode.Rejected, Note = rq.Note.Trim()
        });
        await db.SaveChangesAsync();
        return new(true, 200, "0", "NPP đã từ chối (REJ) BCBH.", new { rowId = r.Id, r.ROWNo, r.WarrantyStatus });
    }

    public async Task<SerApiResult<object>> UpdateROAttachmentFlagHMCHQAsync(SerROAttachmentBatchRqDto? rq)
    {
        if (rq?.Lst_Ser_ROAttachment == null || rq.Lst_Ser_ROAttachment.Count == 0)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPUpdateROAttachmentFlagHMCHQ_InvalidInput", "Danh sách ảnh đính kèm rỗng.", null);

        var updated = 0;
        foreach (var it in rq.Lst_Ser_ROAttachment)
        {
            var att = await db.SerROAttachments.FirstOrDefaultAsync(a => a.Id == it.ID);
            if (att == null) continue;
            att.FlagHMC = it.FlagHMC == "1" ? "1" : "0";
            if (it.AttachmentType != null) att.AttachmentType = it.AttachmentType;
            if (it.ROWPTCode != null) att.ROWPTCode = it.ROWPTCode;
            if (it.Remark != null) att.Remark = it.Remark;
            updated++;
        }
        await db.SaveChangesAsync();
        return new(true, 200, "0", $"Đã cập nhật FlagHMC cho {updated} ảnh đính kèm.", new { updated });
    }

    public async Task<string> BuildExportCsvAsync(
        string? dealerCode, string? rowNo, string? htcRowNo, string? frameNo, string? plateNo,
        DateTime? createdDateFrom, DateTime? createdDateTo, DateTime? approvedDateFrom, DateTime? approvedDateTo,
        string? rowTypeCode, string? rowTypeDtlCode, string? warrantyStatus, string? hmcApiStatus)
    {
        var list = await BuildSearchQuery(dealerCode, rowNo, htcRowNo, frameNo, plateNo,
            createdDateFrom, createdDateTo, approvedDateFrom, approvedDateTo,
            rowTypeCode, rowTypeDtlCode, warrantyStatus, hmcApiStatus)
            .OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("ROWID,ROWNo,HTCROWNo,DealerCode,RONo,FrameNo,PlateNo,ModelName,Km,ROWTypeCode,ROWTypeDtlCode,WarrantyStatus,HMCApiStatus,ClmRcptNo,ApprovedDate,TotalAmount");
        foreach (var x in list)
            sb.AppendLine($"{x.Id},{Csv(x.ROWNo)},{Csv(x.HTCROWNo)},{Csv(x.DealerCode)},{Csv(x.RONo)},{Csv(x.FrameNo)},{Csv(x.PlateNo)},{Csv(x.ModelName)},{x.Km},{Csv(x.ROWTypeCode)},{Csv(x.ROWTypeDtlCode)},{Csv(x.WarrantyStatus)},{Csv(ResolveHmcApiStatusName(x.WarrantyStatus, x.HMCApiStatus))},{Csv(x.ClmRcptNo)},{x.ApprovedDate:yyyy-MM-dd},{x.TotalAmount}");
        return sb.ToString();
    }

    public async Task<SerApiResult<object>> BuildPrintHQAsync(int rowId, string template)
    {
        if (rowId <= 0)
            return new(false, 400, "ErrCarSv.SerROWarrantyReportNPPPrintHQ_ROIDInvalid", "ROWID in báo cáo không hợp lệ.", null);

        var r = await db.SerROWarrantyReports.AsNoTracking()
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .FirstOrDefaultAsync(x => x.Id == rowId);
        if (r == null)
            return new(false, 404, "ErrCarSv.Ser_WarrantyReport_NotFound", $"Không tìm thấy BCBH ROWID={rowId}.", null);

        return new(true, 200, "0", "OK", new
        {
            template,
            printedAt = DateTime.Now,
            header = new { r.Id, r.ROWNo, r.HTCROWNo, r.DealerCode, r.RONo, r.FrameNo, r.PlateNo, r.ModelName, r.WarrantyStatus, r.ApprovedDate, r.TotalAmount },
            serviceItems = r.ServiceItems,
            partItems = r.PartItems
        });
    }

    private static string Csv(string? v) => $"\"{(v ?? "").Replace("\"", "\"\"")}\"";
}
