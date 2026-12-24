using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

#region WS Parity DTOs

public class WsWarrantyAutoApproveItemDto
{
    public int? ROWID { get; set; }
    public string? ROWNo { get; set; }
    public string? DealerCode { get; set; }
    public string? HTCROWNo { get; set; }
}

public class WsWarrantyAutoApproveRqDto
{
    public List<WsWarrantyAutoApproveItemDto>? Lst_Ser_ROWarrantyReport { get; set; }
    public string? Note { get; set; }
    public DateTime? ApprovedDate { get; set; }
}

public class WsSessionRecord
{
    public string SessionId { get; set; } = "";
    public string PartnerCode { get; set; } = "HTC";
    public string UserCode { get; set; } = "";
    public string DealerCode { get; set; } = "";
    public string ClientType { get; set; } = "WEB";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastAccessUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; } = DateTime.UtcNow.AddHours(8);
    public bool IsExpired => ExpiresAtUtc <= DateTime.UtcNow;
}

public class WsSessionMutationRqDto
{
    public string? SessionId { get; set; }
    public string? SessionIdRemove { get; set; }
    public string? PartnerCode { get; set; }
    public string? UserCode { get; set; }
    public string? DealerCode { get; set; }
    public int? TtlMinutes { get; set; }
}

public class WsCommonMasterSaveItemDto
{
    public string? TableName { get; set; }
    public string? Code { get; set; }
    public string? Name { get; set; }
    public string? ParentCode { get; set; }
    public string? DealerCode { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
}

public class WsCommonSaveMasterDataRqDto
{
    public string? PartnerCode { get; set; }
    public string? PartnerUserCode { get; set; }
    public List<string>? TableNames { get; set; }
    public List<WsCommonMasterSaveItemDto>? Items { get; set; }
}

public class WsOsCustomerCarItemDto
{
    public string? PlateNo { get; set; }
    public string? FrameNo { get; set; }
    public string? EngineNo { get; set; }
    public string? ModelName { get; set; }
    public string? ModelCode { get; set; }
    public string? TradeMarkCode { get; set; }
    public string? ColorCode { get; set; }
    public int? ProductYear { get; set; }
}

public class WsOsCustomerCreateRqDto
{
    public int? CusID { get; set; }
    public string? DealerCode { get; set; }
    public string? CusName { get; set; }
    public string? Sex { get; set; }
    public string? Address { get; set; }
    public string? Mobile { get; set; }
    public string? Note { get; set; }
    public string? ContName { get; set; }
    public string? ContSex { get; set; }
    public string? ContMobile { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public List<WsOsCustomerCarItemDto>? Lst_Ser_Car { get; set; }
}

public class WsOsCare72hUpdateRqDto
{
    public int CusCareID { get; set; }
    public int? ROID { get; set; }
    public string? DealerCode { get; set; }
    public DateTime? ContactDate { get; set; }
    public string? Note { get; set; }
    public string? Status { get; set; }
    public string? FyourCSSH { get; set; }
    public string? WFBasicNeeds { get; set; }
    public string? YourCarProblem { get; set; }
    public string? YourRIWN { get; set; }
    public string? YourSatisfyQSv { get; set; }
    public string? YourHopeOfOur { get; set; }
    public string? DanhGiaCuaKH { get; set; }
    public string? YKienCuaKH { get; set; }
}

public class WsInsuranceAttachmentCreateRqDto
{
    public string? DealerCode { get; set; }
    public int ROID { get; set; }
    public List<SerInsuranceAttachmentItemDto>? Lst_Ser_InsuranceAttachment { get; set; }
}

public class WsCustomerCareBthCreateRqDto
{
    public string? DealerCode { get; set; }
    public string? CusName { get; set; }
    public DateTime? DateBth { get; set; }
    public string? Tel { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? PlateNo { get; set; }
    public string? FrameNo { get; set; }
    public string? TradeMarkCode { get; set; }
    public string? ModelName { get; set; }
    public string? Remark { get; set; }
}

public class WsPartExtraDeleteItemDto
{
    public int? PartID { get; set; }
    public string? PartCode { get; set; }
    public string? DealerCode { get; set; }
}

public class WsPartExtraDeleteRqDto
{
    public List<WsPartExtraDeleteItemDto>? Lst_Ser_MST_PartExtra { get; set; }
}

public class WsWarrantyRenewalDeleteItemDto
{
    public int? Id { get; set; }
    public string? VIN { get; set; }
    public string? WrtReneCateCode { get; set; }
}

public class WsWarrantyRenewalDeleteRqDto
{
    public List<WsWarrantyRenewalDeleteItemDto>? Lst_Ser_MST_ROWarrantyRenewal { get; set; }
}

public class WsWorkArisingDeleteItemDto
{
    public int? ItemID { get; set; }
    public int? ROID { get; set; }
    public string? SerCode { get; set; }
}

public class WsWorkArisingDeleteRqDto
{
    public List<WsWorkArisingDeleteItemDto>? Lst_Ser_MST_ROWorkArisingQuota { get; set; }
}

public class WsRoStockRequisitionCreateRqDto
{
    public string? DealerCode { get; set; }
    public int ROID { get; set; }
    public string? Description { get; set; }
}

public class WsRoStockRequisitionFinishRqDto
{
    public int StockRequisitionID { get; set; }
    public string? DealerCode { get; set; }
}

public class WsPlanedDeliveryHisDeleteRqDto
{
    public int? AutoID { get; set; }
    public int? ROID { get; set; }
    public string? PlanedDeliveryDate { get; set; }
}

public class WsTabReportFilterDto
{
    public string? DealerCode { get; set; }
    public string? ReportType { get; set; }
    public string? ReportDateFrom { get; set; }
    public string? ReportDateTo { get; set; }
}

public class WsTabUpdatePauseRqDto
{
    public int ROID { get; set; }
    public string? FlagPause { get; set; }
    public string? DealerCode { get; set; }
    public string? Note { get; set; }
}

public class WsTabUpdateStatusRqDto
{
    public int ROID { get; set; }
    public string? Status { get; set; }
    public string? DealerCode { get; set; }
    public string? Note { get; set; }
}

public class WsWarrantyCreateV2RqDto
{
    public string? ROWNo { get; set; }
    public int ROID { get; set; }
    public string? DealerCode { get; set; }
    public string? Creator { get; set; }
    public string? Assistant { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? FinishedDate { get; set; }
    public string? ROWTID { get; set; }
    public string? ROWTypeCode { get; set; }
    public string? ROWTypeDtlCode { get; set; }
    public string? ErrorCodePN { get; set; }
    public string? ErrorCodeCD { get; set; }
    public int? PartIDError { get; set; }
    public string? CusRequest { get; set; }
    public string? CarStatus { get; set; }
    public string? NaturalCode { get; set; }
    public string? CauseCode { get; set; }
    public string? Note { get; set; }
    public List<SerROWarrantyServiceItemDto>? Lst_Ser_ROWarrantyReportServiceItems { get; set; }
    public List<SerROWarrantyPartItemDto>? Lst_Ser_ROWarrantyReportPartItems { get; set; }
}

#endregion

public interface IServiceWsParityService
{
    // A. Missing & Parity Service WebMethods (38)
    Task<SerApiResult<object>> RptVehicleServiceFrequencyWHAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> WarrantyHtcApprovedForDealerAutoAsync(WsWarrantyAutoApproveRqDto? rq, string actor);
    SerApiResult<object> SysSessionGet(string? filterCondition, bool includeExpired = true);
    SerApiResult<object> SysSessionUpsert(WsSessionMutationRqDto? rq);
    SerApiResult<object> SysSessionRemove(string? sessionId);
    SerApiResult<object> SysSessionCleanSessionExpired();
    Task<SerApiResult<object>> DlrPdiRequestGetWHFromDmsSalesAsync(string? dealerCode, string? dlrPdiReqNo, string? vin, string? dlrContractNo, string? status, int pageIndex, int pageSize);
    Task<SerApiResult<object>> MstCarModelStdAddAsync(MstCarModelStdDto? rq, string actor);
    Task<SerApiResult<object>> OsCommonSaveMasterDataAsync(WsCommonSaveMasterDataRqDto? rq, string actor);
    Task<SerApiResult<object>> OsSerCustomerCare72hUpdateStatusAsync(WsOsCare72hUpdateRqDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> OsSerCustomerUpdateCarCreateAsync(WsOsCustomerCreateRqDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> OsSerCustomerCreate01Async(WsOsCustomerCreateRqDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> RptCorrectRepairRateWHAsync(string? dealerCode, string? fromDate, string? toDate);
    Task<SerApiResult<object>> SerGroupRepairGetAsync(int? groupRId, string? dealerCode, string? groupRNo, string? groupRName, string? isActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> SerInsuranceAttachmentCreateAsync(WsInsuranceAttachmentCreateRqDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> SerInsuranceAttachmentGetAsync(string? dealerCode, int? roId, int? cusId);
    Task<SerApiResult<object>> SerStockInStatusUpdateAsync(SerInvStockInRqDto? rq, int? stockInId, string targetStatus, string actor);
    Task<SerApiResult<object>> SerStockOutGetWHAsync(string? stockOutNo, string? stockOutOrderNo, string? dealerCode, DateTime? dateFrom, DateTime? dateTo, string? status, int pageIndex, int pageSize);
    Task<SerApiResult<object>> SerStockOutOrderGet01Async(int? stockOutOrderId, string? dealerCode, int? roId);
    Task<SerApiResult<object>> SerStockOutStatusUpdateAsync(SerInvStockOutRequestDto? rq, string targetStatus, string actor);
    Task<SerApiResult<object>> SerCampaignMarketingGetForCusUpdROAsync(int? roId, int? carId, string? dealerCode);
    Task<SerApiResult<object>> SerCustomerCareBthCreateAsync(WsCustomerCareBthCreateRqDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> SerMstPartExtraDeleteAsync(WsPartExtraDeleteRqDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> SerMstRoMaintanceSettingGetAsync(int? romsid, int? km, int pageIndex, int pageSize);
    Task<SerApiResult<object>> SerMstRoWarrantyRenewalDeleteAsync(WsWarrantyRenewalDeleteRqDto? rq, string? scopedDealer);
    Task<SerApiResult<object>> SerMstRoWorkArisingQuotaDeleteAsync(WsWorkArisingDeleteRqDto? rq, string? scopedDealer);
    Task<SerApiResult<object>> SerMstPartTypeUpdateAsync(SerMstPartTypeDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> SerMstServiceTypeDeleteAsync(string? typeId, string? dealerCode);
    Task<SerApiResult<object>> SerRoStockRequisitionCreateAsync(WsRoStockRequisitionCreateRqDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> SerRoStockRequisitionFinishAsync(WsRoStockRequisitionFinishRqDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> SerRoWarrantyReportHtcRluuGetWHAsync(string? dealerCode, int? rowId, int? roId, DateTime? fromDate, DateTime? toDate, string? status, string? frameNo, string? plateNo, int pageIndex, int pageSize);
    Task<SerApiResult<object>> SerRoWarrantyReportCreateV2Async(WsWarrantyCreateV2RqDto? rq, string actor);
    Task<SerApiResult<object>> SerRoPlanedDeliveryDateHisDeleteAsync(WsPlanedDeliveryHisDeleteRqDto? rq, string? scopedDealer);
    Task<SerApiResult<object>> TstMstExchangeUnitGetAsync(string? tstPartCode, string? vieName, int pageIndex, int pageSize);
    Task<SerApiResult<object>> TstMstPartHtvUpdateForDealerOnlyPartNameAsync(TSTMstPartHtvUpdateRequest? rq, string actor);
    Task<SerApiResult<object>> SupportSerAppGetWHAsync(string? dealerCode, string? appNo, string? plateNo, string? appStatus, DateTime? dateFrom, DateTime? dateTo, int pageIndex, int pageSize);

    // B. Workshop Tablet WebMethods (11) + Tablet Queue helper
    Task<SerApiResult<object>> GetTabRoQueueAsync(string? dealerCode, string? keyword, string? status, int pageIndex, int pageSize);
    Task<SerApiResult<object>> RptSerRoExpTpAndRoTpGroupByCvdvForTabAsync(WsTabReportFilterDto? filter);
    Task<SerApiResult<object>> RptSerRoExpTpAndRoTpGroupByDealerForTabAsync(WsTabReportFilterDto? filter);
    Task<SerApiResult<object>> RptSerRoRevenueByReportTypeForTabAsync(WsTabReportFilterDto? filter);
    Task<SerApiResult<object>> RptSerRoRevenueGroupByCvdvForTabAsync(WsTabReportFilterDto? filter);
    Task<SerApiResult<object>> RptSerRoRevenueGroupByDealerForTabAsync(WsTabReportFilterDto? filter);
    Task<SerApiResult<object>> RptSerRoRevenuePartShellForTabAsync(WsTabReportFilterDto? filter);
    Task<SerApiResult<object>> SerMstFilePathVideoGetForTabAsync(string? code, string? name, string? flagActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> SerMstModelAudImageGetForTabAsync(string? receptionFAudType, string? modelCode, int pageIndex, int pageSize);
    Task<SerApiResult<object>> SerMstReceptionErrorGetForTabAsync(string? errorCode, string? errorType, string? flagActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> SerRoUpdateFlagPauseForTabAsync(WsTabUpdatePauseRqDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> SerRoUpdateStatusForTabAsync(WsTabUpdateStatusRqDto? rq, string? scopedDealer, string actor);
    IReadOnlyList<object> GetParityManifest();
}

/// <summary>
/// Port đầy đủ 38 Service WebMethods (WSCarSv.asmx) + 11 Workshop Tablet WebMethods (WSCarSvTab.asmx) = 49 WebMethods.
/// </summary>
public class ServiceWsParityService(
    AppDbContext db,
    ITurboBWave2RptVehicleServiceFrequencyService vehicleFreqSvc,
    ITurboBWave1RptCorrectRepairRateService correctRateSvc,
    IDlrPDIRequestService pdiSvc,
    IMstCarModelStdService modelStdSvc,
    ISerCustomerCare72hService care72Svc,
    ISerGroupRepairService groupRepairSvc,
    ISerInvStockInService stockInSvc,
    ISerInvStockOutService stockOutSvc,
    ISerMstROMaintanceSettingService maintanceSettingSvc,
    ISerMstPartTypeService partTypeSvc,
    ISerMstServiceTypeService serviceTypeSvc,
    ISerROWarrantyReportHTCRLUUService rluuSvc,
    ISerROWarrantyReportDealerService warrantyDealerSvc,
    ITSTMstExchangeUnitService tstExchangeSvc,
    ITSTMstPartService tstPartSvc,
    ISerAppService appSvc,
    ISerMstFilePathVideoService videoSvc,
    ISerMstModelAudImageService audImageSvc,
    ISerMstROComplaintDiagnosticErrorService diagErrSvc,
    IServiceProvider services) : IServiceWsParityService
{
    private static readonly ConcurrentDictionary<string, WsSessionRecord> Sessions = new(StringComparer.OrdinalIgnoreCase);

    static ServiceWsParityService()
    {
        var now = DateTime.UtcNow;
        Sessions["WS-HTC-DEFAULT-01"] = new WsSessionRecord
        {
            SessionId = "WS-HTC-DEFAULT-01",
            PartnerCode = "HTC",
            UserCode = "htc-admin",
            DealerCode = "HTC",
            ClientType = "WEB",
            CreatedAtUtc = now.AddMinutes(-20),
            LastAccessUtc = now,
            ExpiresAtUtc = now.AddHours(12)
        };
        Sessions["TAB-VNN054-ACTIVE-01"] = new WsSessionRecord
        {
            SessionId = "TAB-VNN054-ACTIVE-01",
            PartnerCode = "HTC",
            UserCode = "cvdv-vnn054",
            DealerCode = "VNN054",
            ClientType = "TABLET",
            CreatedAtUtc = now.AddMinutes(-10),
            LastAccessUtc = now,
            ExpiresAtUtc = now.AddHours(8)
        };
    }

    #region 1-38 Service WebMethods

    public Task<SerApiResult<object>> RptVehicleServiceFrequencyWHAsync(string? dealerCode, string? fromDate, string? toDate)
        => vehicleFreqSvc.SearchAsync(
            string.IsNullOrWhiteSpace(dealerCode) ? "ALL" : dealerCode,
            string.IsNullOrWhiteSpace(fromDate) ? DateTime.Today.AddMonths(-6).ToString("yyyy-MM-dd") : fromDate,
            string.IsNullOrWhiteSpace(toDate) ? DateTime.Today.ToString("yyyy-MM-dd") : toDate,
            isHq: true);

    public async Task<SerApiResult<object>> WarrantyHtcApprovedForDealerAutoAsync(WsWarrantyAutoApproveRqDto? rq, string actor)
    {
        var items = rq?.Lst_Ser_ROWarrantyReport;
        if (items == null || items.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_ROWarrantyReport_HTCApproved_InvalidInput", "Danh sách báo cáo bảo hành cần duyệt không được trống.", null);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var approvedList = new List<object>();
            var apprDate = rq?.ApprovedDate ?? DateTime.Now;
            foreach (var it in items)
            {
                SerROWarrantyReport? r = null;
                if (it.ROWID is > 0)
                    r = await db.SerROWarrantyReports.Include(x => x.ServiceItems).Include(x => x.PartItems).FirstOrDefaultAsync(x => x.Id == it.ROWID.Value);
                if (r == null && !string.IsNullOrWhiteSpace(it.ROWNo))
                {
                    var no = it.ROWNo.Trim();
                    r = await db.SerROWarrantyReports.Include(x => x.ServiceItems).Include(x => x.PartItems).FirstOrDefaultAsync(x => x.ROWNo == no);
                }
                if (r == null)
                {
                    await tx.RollbackAsync();
                    return new(false, 404, "ErrCarSv.Ser_ROWarrantyReport_NotFound", $"Không tìm thấy báo cáo bảo hành ROWID={it.ROWID} / ROWNo={it.ROWNo}.", null);
                }

                if (r.WarrantyStatus == SerWarrantyStatusCode.Cancelled)
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_WarrantyReport_AlreadyCancelled", $"Báo cáo bảo hành {r.ROWNo} đã hủy, không duyệt được.", null);
                }

                r.WarrantyStatus = SerWarrantyStatusCode.Accepted;
                r.ApprovedDate = apprDate;
                r.ApprovedBy = actor;
                r.HTCROWNo = !string.IsNullOrWhiteSpace(it.HTCROWNo) ? it.HTCROWNo.Trim() : (r.HTCROWNo ?? $"HTC-{r.Id:D6}");
                if (string.IsNullOrWhiteSpace(r.HMCApiStatus)) r.HMCApiStatus = "0";
                r.LogLUDateTime = DateTime.Now;
                r.LogLUBy = actor;

                foreach (var s in r.ServiceItems) s.WarrantyStatus = SerWarrantyStatusCode.Accepted;
                foreach (var p in r.PartItems) p.WarrantyStatus = SerWarrantyStatusCode.Accepted;

                db.SerROWarrantyReportTransactions.Add(new SerROWarrantyReportTransaction
                {
                    OrgId = r.OrgId,
                    ROWId = r.Id,
                    ROWNo = r.ROWNo,
                    Creator = actor,
                    CreatedDate = DateTime.Now,
                    CurrentStatus = SerWarrantyStatusCode.Accepted,
                    Note = rq?.Note ?? "Duyệt tự động HTCApproved_ForDealerAuto",
                    CreatedBy = actor
                });

                approvedList.Add(new { r.Id, rowId = r.Id, r.ROWNo, r.HTCROWNo, r.DealerCode, r.WarrantyStatus, r.ApprovedDate, r.ApprovedBy });
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", $"Đã duyệt {approvedList.Count} báo cáo bảo hành.", new { approvedCount = approvedList.Count, lst_Ser_ROWarrantyReport = approvedList });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public SerApiResult<object> SysSessionGet(string? filterCondition, bool includeExpired = true)
    {
        var q = Sessions.Values.AsEnumerable();
        if (!includeExpired) q = q.Where(s => !s.IsExpired);
        if (!string.IsNullOrWhiteSpace(filterCondition))
        {
            var kw = filterCondition.Trim();
            q = q.Where(s =>
                s.SessionId.Contains(kw, StringComparison.OrdinalIgnoreCase)
                || s.UserCode.Contains(kw, StringComparison.OrdinalIgnoreCase)
                || s.DealerCode.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }
        var items = q.OrderByDescending(s => s.LastAccessUtc).ToList();
        return new(true, 200, "0", "OK", new { activeCount = items.Count(s => !s.IsExpired), total = items.Count, lst_Sys_Session = items });
    }

    public SerApiResult<object> SysSessionUpsert(WsSessionMutationRqDto? rq)
    {
        var sid = string.IsNullOrWhiteSpace(rq?.SessionId) ? $"WS-{Guid.NewGuid():N}"[..16].ToUpperInvariant() : rq.SessionId.Trim();
        var now = DateTime.UtcNow;
        var ttl = rq?.TtlMinutes ?? 480;
        var rec = new WsSessionRecord
        {
            SessionId = sid,
            PartnerCode = string.IsNullOrWhiteSpace(rq?.PartnerCode) ? "HTC" : rq.PartnerCode.Trim().ToUpperInvariant(),
            UserCode = string.IsNullOrWhiteSpace(rq?.UserCode) ? "htc-admin" : rq.UserCode.Trim(),
            DealerCode = string.IsNullOrWhiteSpace(rq?.DealerCode) ? "HTC" : rq.DealerCode.Trim().ToUpperInvariant(),
            CreatedAtUtc = now,
            LastAccessUtc = now,
            ExpiresAtUtc = now.AddMinutes(ttl)
        };
        Sessions[sid] = rec;
        return new(true, 200, "0", "OK", rec);
    }

    public SerApiResult<object> SysSessionRemove(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return new(false, 400, "ErrHTC.SysSessionRemove_InvalidSessionId", "SessionId cần xóa không được trống.", null);

        var removed = Sessions.TryRemove(sessionId.Trim(), out _);
        if (!removed)
            return new(false, 404, "ErrHTC.SysSessionRemove_NotFound", $"Không tìm thấy session '{sessionId.Trim()}'.", null);

        return new(true, 200, "0", "Đã hủy phiên làm việc.", new { removed = true, sessionId = sessionId.Trim() });
    }

    public SerApiResult<object> SysSessionCleanSessionExpired()
    {
        var expiredKeys = Sessions.Where(kv => kv.Value.IsExpired).Select(kv => kv.Key).ToList();
        var cleaned = 0;
        foreach (var k in expiredKeys)
        {
            if (Sessions.TryRemove(k, out _)) cleaned++;
        }
        return new(true, 200, "0", $"Đã dọn {cleaned} phiên hết hạn.", new { cleanedCount = cleaned, remainingActive = Sessions.Count });
    }

    public async Task<SerApiResult<object>> DlrPdiRequestGetWHFromDmsSalesAsync(
        string? dealerCode, string? dlrPdiReqNo, string? vin, string? dlrContractNo, string? status, int pageIndex, int pageSize)
    {
        var paged = await pdiSvc.SearchAsync(dealerCode, dlrPdiReqNo, null, null, vin, dlrContractNo, status, isHq: true, isWh: true, pageIndex, pageSize);
        var details = await db.DlrPDIRequestDtls.AsNoTracking()
            .Where(d => string.IsNullOrWhiteSpace(dlrPdiReqNo) || d.DlrPDIReqNo == dlrPdiReqNo.Trim())
            .Where(d => string.IsNullOrWhiteSpace(vin) || EF.Functions.Like(d.VIN, $"%{vin.Trim()}%"))
            .OrderBy(d => d.Id)
            .Take(200)
            .Select(d => new
            {
                d.Id, d.DlrPDIReqNo, d.VIN, d.CVModelCode, d.MCMModelName, d.CVSpecCode, d.MCSSpecDescription,
                d.MCCColorNameVn, d.DCDDlvExpectedDate, d.DlrContractNo, d.DDCFullName, d.RONo, d.ROCreatedDate, d.ROStatus
            }).ToListAsync();

        return new(true, 200, "0", "OK", new { paged.ItemCount, paged.PageIndex, paged.PageSize, Dlr_PDIRequest = paged.Items, Lst_Dlr_PDIRequestDtl = details });
    }

    public Task<SerApiResult<object>> MstCarModelStdAddAsync(MstCarModelStdDto? rq, string actor)
        => modelStdSvc.CreateAsync(rq, actor);

    public async Task<SerApiResult<object>> OsCommonSaveMasterDataAsync(WsCommonSaveMasterDataRqDto? rq, string actor)
    {
        if (rq == null || rq.Items == null || rq.Items.Count == 0)
            return new(false, 400, "ErrCarSv.OS_CommonSaveMasterData_InvalidInput", "Danh sách Master Data cần đồng bộ không được trống.", null);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var saved = 0;
            var now = DateTime.Now;
            foreach (var it in rq.Items)
            {
                if (string.IsNullOrWhiteSpace(it.Code) || string.IsNullOrWhiteSpace(it.Name)) continue;
                var tbl = (it.TableName ?? "Mst_CarModelStd").Trim();
                var code = it.Code.Trim().ToUpperInvariant();
                var name = it.Name.Trim();
                var active = string.IsNullOrWhiteSpace(it.FlagActive) ? "1" : it.FlagActive.Trim();

                switch (tbl.ToUpperInvariant())
                {
                    case "MST_PROVINCE":
                        var prov = await db.MstProvinces.FirstOrDefaultAsync(x => x.ProvinceCode == code);
                        if (prov == null)
                            db.MstProvinces.Add(new MstProvince { ProvinceCode = code, ProvinceName = name, AreaCode = it.ParentCode ?? "MB", FlagActive = active, CreatedDate = now, CreatedBy = actor, LogLUDateTime = now, LogLUBy = actor });
                        else
                        {
                            prov.ProvinceName = name; prov.FlagActive = active; prov.LogLUDateTime = now; prov.LogLUBy = actor;
                        }
                        saved++;
                        break;
                    case "MST_DISTRICT":
                        var pCode = (it.ParentCode ?? "01").Trim().ToUpperInvariant();
                        var dist = await db.MstDistricts.FirstOrDefaultAsync(x => x.ProvinceCode == pCode && x.DistrictCode == code);
                        if (dist == null)
                            db.MstDistricts.Add(new MstDistrict { ProvinceCode = pCode, DistrictCode = code, DistrictName = name, FlagActive = active, CreatedDate = now, CreatedBy = actor, LogLUDateTime = now, LogLUBy = actor });
                        else
                        {
                            dist.DistrictName = name; dist.FlagActive = active; dist.LogLUDateTime = now; dist.LogLUBy = actor;
                        }
                        saved++;
                        break;
                    case "SER_MST_SERVICETYPE":
                        var dc = SerDebitPaymentCore.NormalizeDealer(it.DealerCode);
                        if (string.IsNullOrWhiteSpace(dc)) dc = "HTC";
                        var st = await db.SerMstServiceTypes.FirstOrDefaultAsync(x => x.TypeID == code && x.DealerCode == dc);
                        if (st == null)
                            db.SerMstServiceTypes.Add(new SerMstServiceType { TypeID = code, DealerCode = dc, TypeName = name, CreatedDate = now, CreatedBy = actor, LogLUDateTime = now, LogLuBy = actor });
                        else
                        {
                            st.TypeName = name; st.LogLUDateTime = now; st.LogLuBy = actor;
                        }
                        saved++;
                        break;
                    default:
                        var std = await db.MstCarModelStds.FirstOrDefaultAsync(x => x.ModelCode == code);
                        if (std == null)
                            db.MstCarModelStds.Add(new MstCarModelStd { ModelCode = code, ModelName = name, Remark = it.Remark?.Trim(), FlagActive = active, LogLUDateTime = now, LogLUBy = actor });
                        else
                        {
                            std.ModelName = name; std.Remark = it.Remark?.Trim() ?? std.Remark; std.FlagActive = active; std.LogLUDateTime = now; std.LogLUBy = actor;
                        }
                        saved++;
                        break;
                }
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", $"Đã đồng bộ {saved} bản ghi danh mục chuẩn.", new { savedCount = saved });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public Task<SerApiResult<object>> OsSerCustomerCare72hUpdateStatusAsync(WsOsCare72hUpdateRqDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return Task.FromResult(new SerApiResult<object>(false, 400, "ErrCarSv.OS_Ser_CustomerCare72h_UpdateStatus_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null));

        var dto = new SerCustomerCareSurveyDto
        {
            CusCareID = rq.CusCareID,
            DealerCode = rq.DealerCode,
            ContactDate = rq.ContactDate,
            YourCarProblem24 = rq.YourCarProblem,
            YourSatisfyQSv24 = rq.YourSatisfyQSv,
            FyourCSSH24 = rq.FyourCSSH,
            YourRIWN24 = rq.YourRIWN,
            WFBasicNeeds24 = rq.WFBasicNeeds,
            YourHopeOfOur24 = rq.YourHopeOfOur,
            DanhGiaCuaKH = rq.DanhGiaCuaKH,
            YKienCuaKH = rq.YKienCuaKH ?? rq.Note
        };
        var targetStatus = string.IsNullOrWhiteSpace(rq.Status) ? "CIFB" : rq.Status.Trim().ToUpperInvariant();
        return care72Svc.UpdateStatusAsync(dto, scopedDealer, targetStatus, actor);
    }

    public async Task<SerApiResult<object>> OsSerCustomerUpdateCarCreateAsync(WsOsCustomerCreateRqDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || rq.CusID is null or <= 0)
            return new(false, 400, "ErrCarSv.OS_Ser_CustomerUpdateCarCreate_InvalidCusID", "CusID không hợp lệ.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var cus = await db.Customers.Include(c => c.Cars).FirstOrDefaultAsync(c => c.Id == rq.CusID.Value);
            if (cus == null)
                return new(false, 404, "ErrCarSv.Ser_Customer_NotFound", $"Không tìm thấy khách hàng ID={rq.CusID.Value}.", null);

            if (!string.IsNullOrWhiteSpace(dc) && !string.IsNullOrWhiteSpace(cus.DealerCode)
                && !string.Equals(cus.DealerCode, dc, StringComparison.OrdinalIgnoreCase))
                return new(false, 403, "ErrCarSv.Sys_Access_CheckDeny", "Khách hàng không thuộc đại lý hiện hành.", null);

            if (!string.IsNullOrWhiteSpace(rq.CusName)) cus.Name = rq.CusName.Trim();
            if (!string.IsNullOrWhiteSpace(rq.Sex)) cus.Sex = rq.Sex.Trim();
            if (!string.IsNullOrWhiteSpace(rq.Address)) cus.Address = rq.Address.Trim();
            if (!string.IsNullOrWhiteSpace(rq.Mobile)) { cus.Mobile = rq.Mobile.Trim(); cus.Phone = rq.Mobile.Trim(); }
            if (!string.IsNullOrWhiteSpace(rq.ContName)) cus.ContName = rq.ContName.Trim();
            if (!string.IsNullOrWhiteSpace(rq.ContMobile)) cus.ContMobile = rq.ContMobile.Trim();
            if (!string.IsNullOrWhiteSpace(rq.ProvinceCode)) cus.ProvinceCode = rq.ProvinceCode.Trim();
            if (!string.IsNullOrWhiteSpace(rq.DistrictCode)) cus.DistrictCode = rq.DistrictCode.Trim();
            if (!string.IsNullOrWhiteSpace(rq.Note)) cus.Note = rq.Note.Trim();
            cus.LogLUDateTime = DateTime.Now;
            cus.LogLUBy = actor;

            var attachedCars = new List<object>();
            foreach (var cItem in rq.Lst_Ser_Car ?? [])
            {
                if (string.IsNullOrWhiteSpace(cItem.PlateNo) && string.IsNullOrWhiteSpace(cItem.FrameNo)) continue;
                var plate = (cItem.PlateNo ?? cItem.FrameNo!).Trim().ToUpperInvariant();
                var existing = await db.Cars.FirstOrDefaultAsync(x => x.Plate == plate);
                if (existing == null)
                {
                    existing = new Car
                    {
                        OrgId = cus.OrgId,
                        CustomerId = cus.Id,
                        DealerCode = string.IsNullOrWhiteSpace(dc) ? (cus.DealerCode ?? "VNN054") : dc,
                        Plate = plate,
                        Vin = cItem.FrameNo?.Trim().ToUpperInvariant(),
                        EngineNo = cItem.EngineNo?.Trim().ToUpperInvariant(),
                        Model = cItem.ModelName?.Trim() ?? cItem.ModelCode?.Trim() ?? "Hyundai",
                        ModelCode = cItem.ModelCode?.Trim(),
                        TradeMarkCode = cItem.TradeMarkCode?.Trim() ?? "HYUNDAI",
                        Color = cItem.ColorCode?.Trim(),
                        Year = cItem.ProductYear ?? DateTime.Now.Year,
                        CreatedBy = actor,
                        LogLUDateTime = DateTime.Now,
                        LogLUBy = actor
                    };
                    db.Cars.Add(existing);
                    await db.SaveChangesAsync();
                }
                attachedCars.Add(new { carID = existing.Id, existing.Plate, existing.Vin, existing.Model });
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "Đã cập nhật khách hàng và đồng bộ xe.", new { cusID = cus.Id, cusName = cus.Name, cars = attachedCars });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> OsSerCustomerCreate01Async(WsOsCustomerCreateRqDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.CusName))
            return new(false, 400, "ErrCarSv.OS_Ser_Customer_Create01_InvalidCusName", "Tên khách hàng không được trống.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        if (string.IsNullOrWhiteSpace(dc)) dc = "VNN054";

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var code = $"KH-{dc}-{DateTime.UtcNow:yyMMddHHmmssff}";
            var cus = new Customer
            {
                Code = code,
                DealerCode = dc,
                Name = rq.CusName.Trim(),
                Sex = rq.Sex?.Trim() ?? "1",
                Address = rq.Address?.Trim(),
                Mobile = rq.Mobile?.Trim(),
                Phone = rq.Mobile?.Trim(),
                Note = rq.Note?.Trim(),
                ContName = rq.ContName?.Trim(),
                ContSex = rq.ContSex?.Trim(),
                ContMobile = rq.ContMobile?.Trim(),
                ProvinceCode = rq.ProvinceCode?.Trim(),
                DistrictCode = rq.DistrictCode?.Trim(),
                IsActive = "1",
                CreatedBy = actor,
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            };
            db.Customers.Add(cus);
            await db.SaveChangesAsync();

            var cars = new List<object>();
            foreach (var cItem in rq.Lst_Ser_Car ?? [])
            {
                if (string.IsNullOrWhiteSpace(cItem.PlateNo) && string.IsNullOrWhiteSpace(cItem.FrameNo)) continue;
                var plate = (cItem.PlateNo ?? cItem.FrameNo!).Trim().ToUpperInvariant();
                if (!await db.Cars.AnyAsync(x => x.Plate == plate))
                {
                    var car = new Car
                    {
                        OrgId = cus.OrgId,
                        CustomerId = cus.Id,
                        DealerCode = dc,
                        Plate = plate,
                        Vin = cItem.FrameNo?.Trim().ToUpperInvariant(),
                        EngineNo = cItem.EngineNo?.Trim().ToUpperInvariant(),
                        Model = cItem.ModelName?.Trim() ?? cItem.ModelCode?.Trim() ?? "Hyundai",
                        ModelCode = cItem.ModelCode?.Trim(),
                        TradeMarkCode = cItem.TradeMarkCode?.Trim() ?? "HYUNDAI",
                        Color = cItem.ColorCode?.Trim(),
                        Year = cItem.ProductYear ?? DateTime.Now.Year,
                        CreatedBy = actor,
                        LogLUDateTime = DateTime.Now,
                        LogLUBy = actor
                    };
                    db.Cars.Add(car);
                    await db.SaveChangesAsync();
                    cars.Add(new { carID = car.Id, car.Plate, car.Vin, car.Model });
                }
            }
            await tx.CommitAsync();
            return new(true, 200, "0", "Đã khởi tạo khách hàng & phương tiện.", new { cusID = cus.Id, cus.Code, cus.Name, cus.DealerCode, cars });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public Task<SerApiResult<object>> RptCorrectRepairRateWHAsync(string? dealerCode, string? fromDate, string? toDate)
        => correctRateSvc.SearchAsync(
            string.IsNullOrWhiteSpace(dealerCode) ? "ALL" : dealerCode,
            string.IsNullOrWhiteSpace(fromDate) ? DateTime.Today.AddMonths(-6).ToString("yyyy-MM-dd") : fromDate,
            string.IsNullOrWhiteSpace(toDate) ? DateTime.Today.ToString("yyyy-MM-dd") : toDate,
            isHq: true);

    public async Task<SerApiResult<object>> SerGroupRepairGetAsync(
        int? groupRId, string? dealerCode, string? groupRNo, string? groupRName, string? isActive, int pageIndex, int pageSize)
        => new(true, 200, "0", "OK", await groupRepairSvc.SearchDLAsync(groupRId, dealerCode, groupRNo, groupRName, isActive, pageIndex, pageSize));

    public async Task<SerApiResult<object>> SerInsuranceAttachmentCreateAsync(WsInsuranceAttachmentCreateRqDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || rq.ROID <= 0)
            return new(false, 400, "ErrCarSv.SerInsuranceAttachmentCreate_InvalidROID", "ROID không hợp lệ.", null);
        if (rq.Lst_Ser_InsuranceAttachment == null || rq.Lst_Ser_InsuranceAttachment.Count == 0)
            return new(false, 400, "ErrCarSv.SerInsuranceAttachmentCreate_EmptyList", "Danh sách hồ sơ ảnh bảo hiểm trống.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var ro = await db.ROs.AsNoTracking().FirstOrDefaultAsync(r => r.Id == rq.ROID);
            if (ro == null)
                return new(false, 404, "ErrCarSv.Ser_RO_NotFound", $"Không tìm thấy ROID={rq.ROID}.", null);

            var effDealer = string.IsNullOrWhiteSpace(dc) ? (ro.DealerCode ?? "VNN054") : dc;
            var added = new List<SerInsuranceAttachment>();
            foreach (var it in rq.Lst_Ser_InsuranceAttachment)
            {
                var ent = new SerInsuranceAttachment
                {
                    OrgId = ro.OrgId,
                    ROId = ro.Id,
                    DealerCode = effDealer,
                    Code = string.IsNullOrWhiteSpace(it.Code) ? $"INS-{DateTime.UtcNow:yyMMddHHmmss}" : it.Code.Trim(),
                    Name = it.Name?.Trim(),
                    Note = it.Note?.Trim(),
                    MstAttachmentID = string.IsNullOrWhiteSpace(it.MstAttachmentID) ? "OTHER" : it.MstAttachmentID.Trim(),
                    CreatedDate = DateTime.Now,
                    CreatedBy = actor
                };
                db.SerInsuranceAttachments.Add(ent);
                added.Add(ent);
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "Đã lưu đính kèm hồ sơ bảo hiểm.", new { count = added.Count, lst_Ser_InsuranceAttachment = added });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> SerInsuranceAttachmentGetAsync(string? dealerCode, int? roId, int? cusId)
    {
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        var q = db.SerInsuranceAttachments.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dc)) q = q.Where(x => x.DealerCode == dc);
        if (roId is > 0) q = q.Where(x => x.ROId == roId.Value);
        if (cusId is > 0)
        {
            var cusRoIds = await db.ROs.AsNoTracking().Where(r => r.CustomerId == cusId.Value).Select(r => r.Id).ToListAsync();
            q = q.Where(x => cusRoIds.Contains(x.ROId));
        }

        var items = await q.OrderByDescending(x => x.Id).ToListAsync();
        return new(true, 200, "0", "OK", new { lst_Ser_InsuranceAttachment = items });
    }

    public Task<SerApiResult<object>> SerStockInStatusUpdateAsync(SerInvStockInRqDto? rq, int? stockInId, string targetStatus, string actor)
        => targetStatus switch
        {
            "EXECUTING" => stockInSvc.StatusUpdateToExecutingAsync(rq, stockInId, actor),
            _ => stockInSvc.StatusUpdateToPendingAsync(rq, stockInId, actor)
        };

    public async Task<SerApiResult<object>> SerStockOutGetWHAsync(
        string? stockOutNo, string? stockOutOrderNo, string? dealerCode, DateTime? dateFrom, DateTime? dateTo, string? status, int pageIndex, int pageSize)
    {
        var p = string.Equals(status, "1", StringComparison.OrdinalIgnoreCase) ? "1" : null;
        var e = string.Equals(status, "2", StringComparison.OrdinalIgnoreCase) ? "1" : null;
        var f = string.Equals(status, "3", StringComparison.OrdinalIgnoreCase) ? "1" : null;
        var data = await stockOutSvc.SearchAsync(stockOutNo, stockOutOrderNo, dealerCode, dateFrom, dateTo, null, p, e, f, null, null, pageIndex, pageSize);
        return new(true, 200, "0", "OK", data);
    }

    public async Task<SerApiResult<object>> SerStockOutOrderGet01Async(int? stockOutOrderId, string? dealerCode, int? roId)
    {
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        var q = db.SerInvStockOutOrders.AsNoTracking().Include(x => x.Details).AsQueryable();
        if (stockOutOrderId is > 0) q = q.Where(x => x.Id == stockOutOrderId.Value);
        if (!string.IsNullOrWhiteSpace(dc)) q = q.Where(x => x.DealerCode == dc);
        if (roId is > 0) q = q.Where(x => x.ROID == roId.Value);

        var items = await q.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        return new(true, 200, "0", "OK", new { lst_Ser_Inv_StockOutOrder = items });
    }

    public Task<SerApiResult<object>> SerStockOutStatusUpdateAsync(SerInvStockOutRequestDto? rq, string targetStatus, string actor)
        => targetStatus switch
        {
            "EXECUTING" => stockOutSvc.ExecutingServiceAsync(rq ?? new SerInvStockOutRequestDto(), actor),
            "FINISHED" => stockOutSvc.FinishAsync(rq ?? new SerInvStockOutRequestDto(), serviceMode: true, actor),
            _ => stockOutSvc.RevertServiceAsync(rq ?? new SerInvStockOutRequestDto(), actor)
        };

    public async Task<SerApiResult<object>> SerCampaignMarketingGetForCusUpdROAsync(int? roId, int? carId, string? dealerCode)
    {
        string? vin = null;
        string? plate = null;
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);

        if (roId is > 0)
        {
            var ro = await db.ROs.AsNoTracking().Include(r => r.Car).FirstOrDefaultAsync(r => r.Id == roId.Value);
            if (ro != null)
            {
                vin = ro.FrameNo ?? ro.Car?.Vin;
                plate = ro.PlateNo ?? ro.Car?.Plate;
                if (string.IsNullOrWhiteSpace(dc)) dc = SerDebitPaymentCore.NormalizeDealer(ro.DealerCode);
            }
        }
        else if (carId is > 0)
        {
            var car = await db.Cars.AsNoTracking().FirstOrDefaultAsync(c => c.Id == carId.Value);
            if (car != null)
            {
                vin = car.Vin;
                plate = car.Plate;
                if (string.IsNullOrWhiteSpace(dc)) dc = SerDebitPaymentCore.NormalizeDealer(car.DealerCode);
            }
        }

        var now = DateTime.Now;
        var all = await db.SerCampaignMarketings.AsNoTracking()
            .Include(x => x.Parts).Include(x => x.FullVINs).Include(x => x.Dealers).Include(x => x.PlateNos)
            .Where(x => x.CamMarketingStatus == "A"
                     && (x.EffDateStart == null || x.EffDateStart <= now)
                     && (x.EffDateEnd == null || x.EffDateEnd >= now.Date))
            .ToListAsync();

        var matched = all.Where(c =>
        {
            var dOk = string.IsNullOrWhiteSpace(dc) || c.Dealers.Count == 0 || c.Dealers.Any(d => string.Equals(d.DealerCode, dc, StringComparison.OrdinalIgnoreCase));
            var vOk = string.IsNullOrWhiteSpace(vin) || (c.FullVINs.Count == 0 && c.PlateNos.Count == 0)
                   || c.FullVINs.Any(fv => string.Equals(fv.FullVIN, vin, StringComparison.OrdinalIgnoreCase))
                   || (!string.IsNullOrWhiteSpace(plate) && c.PlateNos.Any(p => !string.IsNullOrWhiteSpace(p.StartPlateNo) && plate.StartsWith(p.StartPlateNo, StringComparison.OrdinalIgnoreCase)));
            return dOk && vOk;
        }).ToList();

        return new(true, 200, "0", "OK", new
        {
            roId,
            carId,
            dealerCode = dc,
            frameNo = vin,
            plateNo = plate,
            lst_Ser_CampaignMarketing = matched.Select(c => new
            {
                c.Id, c.CamMarketingNo, c.CamMarketingName, c.CamMarketingDesc, c.EffDateStart, c.EffDateEnd,
                parts = c.Parts.Select(p => new { p.PartCode, p.PercentDiscount })
            }).ToList()
        });
    }

    public async Task<SerApiResult<object>> SerCustomerCareBthCreateAsync(WsCustomerCareBthCreateRqDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.CusName))
            return new(false, 400, "ErrCarSv.Ser_CustomerCareBth_Create_InvalidInput", "Tên khách hàng CSKH sinh nhật không được trống.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        if (string.IsNullOrWhiteSpace(dc)) dc = "VNN054";

        var entity = new SerCustomerCareBth
        {
            DealerCode = dc,
            CusName = rq.CusName.Trim(),
            DateBth = rq.DateBth ?? DateTime.Today,
            Tel = rq.Tel?.Trim(),
            Mobile = rq.Mobile?.Trim(),
            Email = rq.Email?.Trim(),
            PlateNo = rq.PlateNo?.Trim().ToUpperInvariant(),
            FrameNo = rq.FrameNo?.Trim().ToUpperInvariant(),
            TradeMarkCode = rq.TradeMarkCode?.Trim().ToUpperInvariant() ?? "HYUNDAI",
            ModelName = rq.ModelName?.Trim(),
            Status = "0",
            StatusText = "Chưa liên hệ",
            Remark = rq.Remark?.Trim(),
            CreatedDate = DateTime.Now,
            CreatedBy = actor,
            LogLUDateTime = DateTime.Now,
            LogLUBy = actor
        };
        db.SerCustomerCareBths.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Đã tạo phiếu nhắc sinh nhật khách hàng.", entity);
    }

    public async Task<SerApiResult<object>> SerMstPartExtraDeleteAsync(WsPartExtraDeleteRqDto? rq, string? scopedDealer, string actor)
    {
        var list = rq?.Lst_Ser_MST_PartExtra;
        if (list == null || list.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_MST_PartExtra_Delete_EmptyList", "Danh sách phụ tùng cần xóa cấu hình mở rộng trống.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var cleared = 0;
            foreach (var it in list)
            {
                Part? p = null;
                if (it.PartID is > 0) p = await db.Parts.FirstOrDefaultAsync(x => x.Id == it.PartID.Value);
                else if (!string.IsNullOrWhiteSpace(it.PartCode))
                {
                    var pc = it.PartCode.Trim().ToUpperInvariant();
                    p = await db.Parts.FirstOrDefaultAsync(x => x.Code == pc);
                }
                if (p == null) continue;
                if (!string.IsNullOrWhiteSpace(dc) && !string.IsNullOrWhiteSpace(p.DealerCode) && !string.Equals(p.DealerCode, dc, StringComparison.OrdinalIgnoreCase))
                    continue;

                p.FreqUsed = "0";
                p.LocationCode = null;
                p.LocationId = null;
                p.BalanceLocationCode = null;
                p.BalanceLocationId = null;
                p.CusDebt = null;
                p.Note = null;
                p.LogLUDateTime = DateTime.Now;
                p.LogLUBy = actor;
                cleared++;
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", $"Đã xóa thuộc tính mở rộng cho {cleared} phụ tùng.", new { deletedCount = cleared });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> SerMstRoMaintanceSettingGetAsync(int? romsid, int? km, int pageIndex, int pageSize)
    {
        if (romsid is > 0) return await maintanceSettingSvc.GetByROMSIDAsync(romsid);
        return new(true, 200, "0", "OK", await maintanceSettingSvc.SearchAsync(km, pageIndex, pageSize));
    }

    public async Task<SerApiResult<object>> SerMstRoWarrantyRenewalDeleteAsync(WsWarrantyRenewalDeleteRqDto? rq, string? scopedDealer)
    {
        var list = rq?.Lst_Ser_MST_ROWarrantyRenewal;
        if (list == null || list.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_MST_ROWarrantyRenewal_Delete_EmptyList", "Danh sách gia hạn bảo hành cần xóa trống.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var removed = 0;
            foreach (var it in list)
            {
                SerMstROWarrantyRenewal? ent = null;
                if (it.Id is > 0) ent = await db.SerMstROWarrantyRenewals.FirstOrDefaultAsync(x => x.Id == it.Id.Value);
                else if (!string.IsNullOrWhiteSpace(it.VIN))
                {
                    var vin = it.VIN.Trim().ToUpperInvariant();
                    var q = db.SerMstROWarrantyRenewals.Where(x => x.VIN == vin);
                    if (!string.IsNullOrWhiteSpace(it.WrtReneCateCode))
                        q = q.Where(x => x.WrtReneCateCode == it.WrtReneCateCode.Trim());
                    ent = await q.FirstOrDefaultAsync();
                }
                if (ent == null) continue;
                if (!string.IsNullOrWhiteSpace(dc) && !string.IsNullOrWhiteSpace(ent.DealerCode) && !string.Equals(ent.DealerCode, dc, StringComparison.OrdinalIgnoreCase))
                    continue;
                db.SerMstROWarrantyRenewals.Remove(ent);
                removed++;
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", $"Đã xóa {removed} bản ghi gia hạn bảo hành.", new { deletedCount = removed });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> SerMstRoWorkArisingQuotaDeleteAsync(WsWorkArisingDeleteRqDto? rq, string? scopedDealer)
    {
        var list = rq?.Lst_Ser_MST_ROWorkArisingQuota;
        if (list == null || list.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_MST_ROWorkArisingQuota_Delete_EmptyList", "Danh sách công việc phát sinh cần xóa trống.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var removed = 0;
            foreach (var it in list)
            {
                RepairLine? line = null;
                if (it.ItemID is > 0)
                    line = await db.Lines.Include(l => l.RO).FirstOrDefaultAsync(l => l.Id == it.ItemID.Value && l.FlagAccrual == "1");
                else if (it.ROID is > 0 && !string.IsNullOrWhiteSpace(it.SerCode))
                {
                    var sc = it.SerCode.Trim().ToUpperInvariant();
                    line = await db.Lines.Include(l => l.RO).FirstOrDefaultAsync(l => l.ROId == it.ROID.Value && l.ItemCode == sc && l.FlagAccrual == "1");
                }
                if (line == null) continue;
                if (line.RO.Status is ROStatus.Paid or ROStatus.Finished) continue;
                if (!string.IsNullOrWhiteSpace(dc) && !string.IsNullOrWhiteSpace(line.RO.DealerCode) && !string.Equals(line.RO.DealerCode, dc, StringComparison.OrdinalIgnoreCase))
                    continue;

                db.Lines.Remove(line);
                removed++;
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", $"Đã xóa {removed} định mức công việc phát sinh.", new { deletedCount = removed });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public Task<SerApiResult<object>> SerMstPartTypeUpdateAsync(SerMstPartTypeDto? rq, string? scopedDealer, string actor)
        => partTypeSvc.UpdateAsync(rq, actor, scopedDealer);

    public Task<SerApiResult<object>> SerMstServiceTypeDeleteAsync(string? typeId, string? dealerCode)
        => serviceTypeSvc.DeleteAsync(typeId, dealerCode);

    public async Task<SerApiResult<object>> SerRoStockRequisitionCreateAsync(WsRoStockRequisitionCreateRqDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || rq.ROID <= 0)
            return new(false, 400, "ErrCarSv.Ser_ROStockRequisition_Create_InvalidROID", "ROID không hợp lệ.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        await using var tx = await StockTx.BeginAsync(db);
        try
        {
            var roQ = db.ROs.Include(r => r.Lines).Where(r => r.Id == rq.ROID);
            if (!string.IsNullOrWhiteSpace(dc)) roQ = roQ.Where(r => r.DealerCode == dc);
            var ro = await roQ.FirstOrDefaultAsync();
            if (ro == null)
                return new(false, 404, "ErrCarSv.Ser_RO_NotFound", $"Không tìm thấy ROID={rq.ROID}.", null);

            // Mỗi RO chỉ có một lệnh đang mở; bấm lại thì trả về lệnh đó, không giữ hàng hai lần.
            var open = await PartStock.OpenRequests(db).Include(o => o.Details).FirstOrDefaultAsync(o => o.ROID == ro.Id);
            if (open != null)
                return new(true, 200, "0", $"Lệnh {ro.Code} đã có lệnh {open.StockOutOrderNo} đang chờ kho.", RequisitionData(open, ro));

            var partLines = ro.Lines.Where(l => l.Type == LineType.Part && l.Quantity > 0).ToList();
            var lineIds = partLines.Where(l => l.PartId.HasValue).Select(l => l.PartId!.Value).ToList();
            var lineCodes = partLines.Where(l => !l.PartId.HasValue && !string.IsNullOrWhiteSpace(l.ItemCode)).Select(l => l.ItemCode!.Trim()).ToList();
            var parts = await db.Parts.Where(p => lineIds.Contains(p.Id) || (lineCodes.Contains(p.Code) && p.DealerCode == ro.DealerCode)).ToListAsync();
            var issuedQty = await PartStock.IssuedForRoAsync(db, ro.Id);
            var need = new List<(Part part, RepairLine line, decimal qty)>();
            foreach (var g in partLines.GroupBy(l => parts.FirstOrDefault(p => l.PartId.HasValue ? p.Id == l.PartId : p.Code == l.ItemCode?.Trim())?.Id ?? 0))
            {
                if (g.Key == 0) continue;
                var left = g.Sum(l => l.Quantity) - issuedQty.GetValueOrDefault(g.Key);
                if (left > 0) need.Add((parts.First(p => p.Id == g.Key), g.First(), left));
            }
            if (need.Count == 0)
                return new(false, 400, "ErrCarSv.Ser_ROStockRequisition_Create_NoPart", partLines.Count == 0
                    ? $"Lệnh {ro.Code} chưa có dòng phụ tùng nào để yêu cầu xuất kho."
                    : $"Lệnh {ro.Code} không còn phụ tùng nào cần xuất, hoặc phụ tùng không có trong danh mục kho.", null);

            var effDealer = string.IsNullOrWhiteSpace(dc) ? (ro.DealerCode ?? "VNN054") : dc;
            var day = DateTime.Now.ToString("yyMMdd", CultureInfo.InvariantCulture);
            var prefix = $"LXK-{effDealer}-{day}-";
            var last = (await db.SerInvStockOutOrders.Where(x => x.StockOutOrderNo.StartsWith(prefix)).Select(x => x.StockOutOrderNo).ToListAsync())
                .Select(no => int.TryParse(no[prefix.Length..], out var n) ? n : 0).DefaultIfEmpty().Max();
            var orderNo = $"{prefix}{(last + 1):D3}";

            var order = new SerInvStockOutOrder
            {
                OrgId = ro.OrgId,
                DealerCode = effDealer,
                StockOutOrderNo = orderNo,
                StockOutOrderTime = DateTime.Now,
                RequestDeliveryTime = DateTime.Now.AddMinutes(30),
                Priority = 1,
                Description = rq.Description ?? $"Yêu cầu xuất kho tự động từ RO {ro.Code}",
                Status = "1", // CRE / Mới tạo
                StockOutType = "1",
                UserCode = actor,
                CusID = ro.CustomerId,
                CusName = ro.CusName,
                ROID = ro.Id,
                RONo = ro.Code,
                PlateNo = ro.PlateNo,
                CreatedDate = DateTime.Now,
                CreatedBy = actor,
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            };

            foreach (var (part, pl, qty) in need)
            {
                order.Details.Add(new SerInvStockOutOrderDetail
                {
                    OrgId = ro.OrgId,
                    StockOutOrderNo = orderNo,
                    PartID = part.Id,
                    PartCode = part.Code,
                    VieName = pl.Name,
                    Unit = pl.Unit ?? "cái",
                    OrderQuantity = qty,
                    Quantity = qty,
                    SOOQuantity = qty,
                    Price = pl.UnitPrice,
                    VAT = pl.VAT,
                    Description = pl.Note
                });
            }

            db.SerInvStockOutOrders.Add(order);
            await db.SaveChangesAsync();

            // Không ghi ro.StockOutOrderID: cột đó trỏ SerStockOutOrders, ghi ID lệnh này sẽ mở nhầm RO khác.
            ro.ModifyDate = DateTime.Now;
            ro.ModifyBy = actor;
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            var held = await PartStock.ReservedByOthersAsync(db, need.Select(n => n.part.Id).ToList(), ro.Id, null, order.Id);
            var lack = need.Select(n => (n.part, n.qty, free: Math.Max(0m, PartStock.Qty(n.part) - held.GetValueOrDefault(n.part.Id)))).Where(n => n.free < n.qty)
                .Select(n => $"{n.part.Code} cần {n.qty:0.##}, có thể xuất {n.free:0.##}").ToList();
            return new(true, 200, "0", $"Đã gửi lệnh {orderNo} sang kho, giữ {need.Count} phụ tùng."
                + (lack.Count == 0 ? "" : $" Thiếu tồn: {string.Join("; ", lack)}."), RequisitionData(order, ro));
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> SerRoStockRequisitionFinishAsync(WsRoStockRequisitionFinishRqDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || rq.StockRequisitionID <= 0)
            return new(false, 400, "ErrCarSv.Ser_ROStockRequisition_Finish_InvalidID", "StockRequisitionID không hợp lệ.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        await using var tx = await StockTx.BeginAsync(db);
        try
        {
            var q = db.SerInvStockOutOrders.Where(x => x.Id == rq.StockRequisitionID);
            if (!string.IsNullOrWhiteSpace(dc)) q = q.Where(x => x.DealerCode == dc);
            var order = await q.FirstOrDefaultAsync();
            if (order == null)
                return new(false, 404, "ErrCarSv.SerInvStockOutOrder_NotFound", $"Không tìm thấy lệnh yêu cầu xuất kho ID={rq.StockRequisitionID}.", null);

            // Lệnh chỉ kết thúc khi kho đã xuất đủ; còn thiếu thì giữ mở để kho xuất tiếp.
            await db.Entry(order).Collection(o => o.Details).LoadAsync();
            if (order.Status == "3")
                return new(false, 400, "ErrCarSv.Ser_ROStockRequisition_Finish_Closed", $"Lệnh {order.StockOutOrderNo} đã hủy.", null);
            var done = order.Status == "7" || order.Details.All(d => d.SOQuantity >= d.OrderQuantity);
            if (done) order.Status = "7";
            order.LogLUDateTime = DateTime.Now;
            order.LogLUBy = actor;
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return new(true, 200, "0", done ? "Đã hoàn tất lệnh yêu cầu xuất kho." : $"Kho chưa xuất đủ, lệnh {order.StockOutOrderNo} vẫn đang mở.", new
            {
                stockRequisitionID = order.Id,
                order.StockOutOrderNo,
                order.DealerCode,
                order.ROID,
                order.Status,
                order.LogLUDateTime
            });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private static object RequisitionData(SerInvStockOutOrder order, RepairOrder ro) => new
    {
        stockRequisitionID = order.Id,
        stockOutOrderID = order.Id,
        order.StockOutOrderNo,
        order.DealerCode,
        roID = ro.Id,
        roNo = ro.Code,
        order.Status,
        detailCount = order.Details.Count
    };

    public Task<SerApiResult<object>> SerRoWarrantyReportHtcRluuGetWHAsync(
        string? dealerCode, int? rowId, int? roId, DateTime? fromDate, DateTime? toDate, string? status, string? frameNo, string? plateNo, int pageIndex, int pageSize)
        => rluuSvc.SearchHQAsync(dealerCode, rowId, roId, fromDate ?? DateTime.Today.AddMonths(-6), toDate, status, frameNo, plateNo, "1", true, pageIndex, pageSize);

    public Task<SerApiResult<object>> SerRoWarrantyReportCreateV2Async(WsWarrantyCreateV2RqDto? rq, string actor)
    {
        if (rq == null)
            return Task.FromResult(new SerApiResult<object>(false, 400, "ErrCarSv.Ser_ROWarrantyReport_Create_V2_InvalidInput", "Dữ liệu đầu vào V2 không hợp lệ.", null));

        var wrapped = new SerROWarrantyReportRqDto
        {
            Ser_ROWarrantyReport = new SerROWarrantyReportHeaderDto
            {
                ROWNo = rq.ROWNo,
                ROID = rq.ROID,
                DealerCode = rq.DealerCode,
                Creator = rq.Creator,
                Assistant = rq.Assistant,
                StartDate = rq.StartDate,
                FinishedDate = rq.FinishedDate,
                ROWTypeCode = rq.ROWTypeCode,
                ROWTypeDtlCode = rq.ROWTypeDtlCode,
                ErrorCodePN = rq.ErrorCodePN,
                ErrorCodeCD = rq.ErrorCodeCD,
                PartIDError = rq.PartIDError,
                CusRequest = rq.CusRequest,
                CarStatus = rq.CarStatus,
                NaturalCode = rq.NaturalCode,
                CauseCode = rq.CauseCode,
                Note = rq.Note
            },
            Lst_Ser_ROWarrantyReportServiceItems = rq.Lst_Ser_ROWarrantyReportServiceItems,
            Lst_Ser_ROWarrantyReportPartItems = rq.Lst_Ser_ROWarrantyReportPartItems
        };
        return warrantyDealerSvc.CreateAsync(wrapped, actor);
    }

    public async Task<SerApiResult<object>> SerRoPlanedDeliveryDateHisDeleteAsync(WsPlanedDeliveryHisDeleteRqDto? rq, string? scopedDealer)
    {
        if (rq == null || (rq.AutoID is null or <= 0 && rq.ROID is null or <= 0))
            return new(false, 400, "ErrCarSv.Ser_Ro_PlanedDeliveryDate_HisDelete_InvalidInput", "Cần cung cấp AutoID hoặc ROID.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var q = db.SerROHistories.Where(h => h.Status == "PDD" || h.Status == "PLANED_DELIVERY");
            if (!string.IsNullOrWhiteSpace(dc)) q = q.Where(h => h.DealerCode == dc);
            if (rq.AutoID is > 0) q = q.Where(h => h.Id == rq.AutoID.Value);
            if (rq.ROID is > 0) q = q.Where(h => h.ROID == rq.ROID.Value);

            var rows = await q.ToListAsync();
            if (rows.Count > 0) db.SerROHistories.RemoveRange(rows);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", $"Đã xóa {rows.Count} lịch sử hẹn giao xe.", new { deletedCount = rows.Count });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> TstMstExchangeUnitGetAsync(string? tstPartCode, string? vieName, int pageIndex, int pageSize)
        => new(true, 200, "0", "OK", await tstExchangeSvc.SearchAsync(tstPartCode, vieName, pageIndex, pageSize));

    public Task<SerApiResult<object>> TstMstPartHtvUpdateForDealerOnlyPartNameAsync(TSTMstPartHtvUpdateRequest? rq, string actor)
        => tstPartSvc.HTVUpdateForDealerOnlyPartNameAsync(rq, actor);

    public async Task<SerApiResult<object>> SupportSerAppGetWHAsync(
        string? dealerCode, string? appNo, string? plateNo, string? appStatus, DateTime? dateFrom, DateTime? dateTo, int pageIndex, int pageSize)
        => new(true, 200, "0", "OK", await appSvc.SearchAsync(appNo, plateNo, null, null, appStatus, null, dealerCode, dateFrom, dateTo, pageIndex, pageSize));

    #endregion

    #region 39-49 Workshop Tablet WebMethods

    private async Task<(List<RepairOrder> Ros, DateTime From, DateTime To)> LoadTabletRosAsync(WsTabReportFilterDto? filter)
    {
        var from = TurboBWave1Helper.TryParseDate(filter?.ReportDateFrom, out var f) ? f.Date : DateTime.Today.AddMonths(-6);
        var to = TurboBWave1Helper.TryParseDate(filter?.ReportDateTo, out var t) ? t.Date.AddDays(1).AddTicks(-1) : DateTime.Today.AddDays(1).AddTicks(-1);
        var dc = SerDebitPaymentCore.NormalizeDealer(filter?.DealerCode);

        var q = db.ROs.AsNoTracking().Include(r => r.Lines).Include(r => r.Car).Include(r => r.Customer)
            .Where(r => (r.Status == ROStatus.Paid || r.Status == ROStatus.Finished)
                && (r.PaidCreatedDate ?? r.FinishedAt ?? r.CreatedAt) >= from && (r.PaidCreatedDate ?? r.FinishedAt ?? r.CreatedAt) <= to);
        if (!string.IsNullOrWhiteSpace(dc) && dc != "ALL")
            q = q.Where(r => r.DealerCode == dc);

        var ros = await q.OrderByDescending(r => r.Id).ToListAsync();
        return (ros, from, to);
    }

    public async Task<SerApiResult<object>> GetTabRoQueueAsync(string? dealerCode, string? keyword, string? status, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 15;
        if (pageIndex < 0) pageIndex = 0;

        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        var q = db.ROs.AsNoTracking().Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines).AsQueryable();
        if (!string.IsNullOrWhiteSpace(dc) && dc != "ALL") q = q.Where(r => r.DealerCode == dc);

        if (!string.IsNullOrWhiteSpace(status))
        {
            var parsed = SerRoStageCode.FromCode(status);
            if (parsed.HasValue) q = q.Where(r => r.Status == parsed.Value);
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = SerDebitPaymentCore.LikePattern(keyword);
            q = q.Where(r =>
                EF.Functions.Like(r.Code, pat, "\\")
                || (r.PlateNo != null && EF.Functions.Like(r.PlateNo, pat, "\\"))
                || (r.FrameNo != null && EF.Functions.Like(r.FrameNo, pat, "\\"))
                || (r.CusName != null && EF.Functions.Like(r.CusName, pat, "\\"))
                || (r.ServiceAdvisor != null && EF.Functions.Like(r.ServiceAdvisor, pat, "\\")));
        }

        var total = await q.CountAsync();
        var list = await q.OrderByDescending(r => r.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var items = list.Select(r => new
        {
            roID = r.Id,
            roNo = r.Code,
            r.DealerCode,
            plateNo = !string.IsNullOrWhiteSpace(r.PlateNo) ? r.PlateNo : r.Car?.Plate,
            frameNo = !string.IsNullOrWhiteSpace(r.FrameNo) ? r.FrameNo : r.Car?.Vin,
            cusName = !string.IsNullOrWhiteSpace(r.CusName) ? r.CusName : r.Customer?.Name,
            modelName = !string.IsNullOrWhiteSpace(r.ModelName) ? r.ModelName : r.Car?.Model,
            serviceAdvisor = !string.IsNullOrWhiteSpace(r.ServiceAdvisor) ? r.ServiceAdvisor : r.CreatedBy,
            technician = r.Technician,
            status = SerRoStageCode.ToCode(r.Status),
            statusName = SerRoStageCode.StatusNameVi(r.Status),
            nextStatus = RoStatusFlow.Next(r.Status).Where(s => s is ROStatus.HasPart or ROStatus.HasRO or ROStatus.InGarage or ROStatus.Repaired or ROStatus.CheckEnd)
                .Select(s => new { code = SerRoStageCode.ToCode(s), name = SerRoStageCode.StatusNameVi(s) }),
            flagPause = r.FlagPause ?? "0",
            intakeAt = r.IntakeAt ?? r.CreatedAt,
            expectedDelivery = r.ExpectedDelivery,
            totalAfterVat = Math.Round(r.Lines.Sum(l => l.AfterVatAmount), 0)
        }).ToList();

        return new(true, 200, "0", "OK", new
        {
            items,
            pageIndex,
            pageSize,
            itemCount = total,
            pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1
        });
    }

    public async Task<SerApiResult<object>> RptSerRoExpTpAndRoTpGroupByCvdvForTabAsync(WsTabReportFilterDto? filter)
    {
        var (ros, from, to) = await LoadTabletRosAsync(filter);
        var items = ros
            .GroupBy(r => new
            {
                DealerCode = r.DealerCode ?? "VNN054",
                CVDV = string.IsNullOrWhiteSpace(r.ServiceAdvisor) ? r.CreatedBy : r.ServiceAdvisor,
                ROType = string.IsNullOrWhiteSpace(r.ROType) ? "SCC" : r.ROType,
                ExpenseType = r.Lines.FirstOrDefault()?.ExpenseType ?? "ROREPAIR"
            })
            .Select(g => new
            {
                g.Key.DealerCode,
                g.Key.CVDV,
                g.Key.ROType,
                g.Key.ExpenseType,
                QtyRO = g.Count(),
                RevenueBeforeVat = Math.Round(g.Sum(x => RoService.Revenue(x, beforeVat: true)), 0),
                RevenueAfterVat = Math.Round(g.Sum(x => RoService.Revenue(x)), 0)
            })
            .OrderByDescending(x => x.RevenueAfterVat)
            .ToList();

        return new(true, 200, "0", "OK", new { from, to, lst_Rpt_Tab = items });
    }

    public async Task<SerApiResult<object>> RptSerRoExpTpAndRoTpGroupByDealerForTabAsync(WsTabReportFilterDto? filter)
    {
        var (ros, from, to) = await LoadTabletRosAsync(filter);
        var items = ros
            .GroupBy(r => new
            {
                DealerCode = r.DealerCode ?? "VNN054",
                ROType = string.IsNullOrWhiteSpace(r.ROType) ? "SCC" : r.ROType,
                ExpenseType = r.Lines.FirstOrDefault()?.ExpenseType ?? "ROREPAIR"
            })
            .Select(g => new
            {
                g.Key.DealerCode,
                g.Key.ROType,
                g.Key.ExpenseType,
                QtyRO = g.Count(),
                RevenueBeforeVat = Math.Round(g.Sum(x => RoService.Revenue(x, beforeVat: true)), 0),
                RevenueAfterVat = Math.Round(g.Sum(x => RoService.Revenue(x)), 0)
            })
            .OrderByDescending(x => x.RevenueAfterVat)
            .ToList();

        return new(true, 200, "0", "OK", new { from, to, lst_Rpt_Tab = items });
    }

    public async Task<SerApiResult<object>> RptSerRoRevenueByReportTypeForTabAsync(WsTabReportFilterDto? filter)
    {
        var (ros, from, to) = await LoadTabletRosAsync(filter);
        var reportType = (filter?.ReportType ?? "MONTH").Trim().ToUpperInvariant();

        var items = ros
            .GroupBy(r => reportType switch
            {
                "DAY" => RoService.RevenueDate(r).ToString("yyyy-MM-dd"),
                "EXPENSE" => r.Lines.FirstOrDefault()?.ExpenseType ?? "ROREPAIR",
                "ROTYPE" => string.IsNullOrWhiteSpace(r.ROType) ? "SCC" : r.ROType!,
                _ => RoService.RevenueDate(r).ToString("yyyy-MM")
            })
            .Select(g => new
            {
                PeriodKey = g.Key,
                ReportType = reportType,
                QtyRO = g.Count(),
                LaborAfterVat = Math.Round(g.Sum(x => RoService.Revenue(x, l => l.Type == LineType.Labor)), 0),
                PartAfterVat = Math.Round(g.Sum(x => RoService.Revenue(x, l => l.Type == LineType.Part)), 0),
                RevenueAfterVat = Math.Round(g.Sum(x => RoService.Revenue(x)), 0)
            })
            .OrderBy(x => x.PeriodKey)
            .ToList();

        return new(true, 200, "0", "OK", new { reportType, from, to, lst_Rpt_Tab = items });
    }

    public async Task<SerApiResult<object>> RptSerRoRevenueGroupByCvdvForTabAsync(WsTabReportFilterDto? filter)
    {
        var (ros, from, to) = await LoadTabletRosAsync(filter);
        var items = ros
            .GroupBy(r => new
            {
                DealerCode = r.DealerCode ?? "VNN054",
                CVDV = string.IsNullOrWhiteSpace(r.ServiceAdvisor) ? r.CreatedBy : r.ServiceAdvisor
            })
            .Select(g => new
            {
                g.Key.DealerCode,
                g.Key.CVDV,
                QtyRO = g.Count(),
                LaborRevenue = Math.Round(g.Sum(x => RoService.Revenue(x, l => l.Type == LineType.Labor)), 0),
                PartRevenue = Math.Round(g.Sum(x => RoService.Revenue(x, l => l.Type == LineType.Part)), 0),
                RevenueBeforeVat = Math.Round(g.Sum(x => RoService.Revenue(x, beforeVat: true)), 0),
                RevenueAfterVat = Math.Round(g.Sum(x => RoService.Revenue(x)), 0)
            })
            .OrderByDescending(x => x.RevenueAfterVat)
            .ToList();

        return new(true, 200, "0", "OK", new { from, to, lst_Rpt_Tab = items });
    }

    public async Task<SerApiResult<object>> RptSerRoRevenueGroupByDealerForTabAsync(WsTabReportFilterDto? filter)
    {
        var (ros, from, to) = await LoadTabletRosAsync(filter);
        var dealerNames = await db.MstDealers.AsNoTracking().ToDictionaryAsync(d => d.DealerCode, d => d.DealerName);
        var items = ros
            .GroupBy(r => r.DealerCode ?? "VNN054")
            .Select(g => new
            {
                DealerCode = g.Key,
                DealerName = dealerNames.TryGetValue(g.Key, out var dn) ? dn : g.Key,
                QtyRO = g.Count(),
                LaborRevenue = Math.Round(g.Sum(x => RoService.Revenue(x, l => l.Type == LineType.Labor)), 0),
                PartRevenue = Math.Round(g.Sum(x => RoService.Revenue(x, l => l.Type == LineType.Part)), 0),
                RevenueBeforeVat = Math.Round(g.Sum(x => RoService.Revenue(x, beforeVat: true)), 0),
                RevenueAfterVat = Math.Round(g.Sum(x => RoService.Revenue(x)), 0)
            })
            .OrderByDescending(x => x.RevenueAfterVat)
            .ToList();

        return new(true, 200, "0", "OK", new { from, to, lst_Rpt_Tab = items });
    }

    public async Task<SerApiResult<object>> RptSerRoRevenuePartShellForTabAsync(WsTabReportFilterDto? filter)
    {
        var (ros, from, to) = await LoadTabletRosAsync(filter);
        var allPartLines = ros
            .SelectMany(r => r.Lines.Where(l => l.Type == LineType.Part).Select(l => new { r.DealerCode, Line = l, Before = RoService.Revenue(r, x => x == l, beforeVat: true), After = RoService.Revenue(r, x => x == l) }))
            .ToList();
        var oilLines = allPartLines
            .Where(x =>
                x.Line.Name.Contains("Dầu", StringComparison.OrdinalIgnoreCase)
                || x.Line.Name.Contains("Nhớt", StringComparison.OrdinalIgnoreCase)
                || x.Line.Name.Contains("Shell", StringComparison.OrdinalIgnoreCase)
                || (x.Line.ItemCode ?? "").Contains("OIL", StringComparison.OrdinalIgnoreCase)
                || (x.Line.ItemCode ?? "").Contains("SH", StringComparison.OrdinalIgnoreCase))
            .ToList();
        var shellLines = oilLines.Count > 0 ? oilLines : allPartLines;

        var items = shellLines
            .GroupBy(x => new
            {
                DealerCode = x.DealerCode ?? "VNN054",
                PartCode = x.Line.ItemCode ?? "OIL-SHELL",
                PartName = x.Line.Name,
                Unit = x.Line.Unit ?? "lít"
            })
            .Select(g => new
            {
                g.Key.DealerCode,
                g.Key.PartCode,
                g.Key.PartName,
                g.Key.Unit,
                TotalQty = Math.Round(g.Sum(x => x.Line.Quantity), 2),
                RevenueBeforeVat = Math.Round(g.Sum(x => x.Before), 0),
                RevenueAfterVat = Math.Round(g.Sum(x => x.After), 0)
            })
            .OrderByDescending(x => x.RevenueAfterVat)
            .Take(50)
            .ToList();

        return new(true, 200, "0", "OK", new { from, to, lst_Rpt_Tab = items });
    }

    public async Task<SerApiResult<object>> SerMstFilePathVideoGetForTabAsync(string? code, string? name, string? flagActive, int pageIndex, int pageSize)
        => new(true, 200, "0", "OK", await videoSvc.SearchAsync(code, name, string.IsNullOrWhiteSpace(flagActive) ? "1" : flagActive, pageIndex, pageSize));

    public async Task<SerApiResult<object>> SerMstModelAudImageGetForTabAsync(string? receptionFAudType, string? modelCode, int pageIndex, int pageSize)
        => new(true, 200, "0", "OK", await audImageSvc.SearchAsync(receptionFAudType, modelCode, pageIndex, pageSize));

    public async Task<SerApiResult<object>> SerMstReceptionErrorGetForTabAsync(string? errorCode, string? errorType, string? flagActive, int pageIndex, int pageSize)
        => new(true, 200, "0", "OK", await diagErrSvc.SearchAsync(errorCode, null, errorType, string.IsNullOrWhiteSpace(flagActive) ? "1" : flagActive, pageIndex, pageSize));

    public async Task<SerApiResult<object>> SerRoUpdateFlagPauseForTabAsync(WsTabUpdatePauseRqDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || rq.ROID <= 0)
            return new(false, 400, "ErrCarSv.Ser_RO_UpdateFlagPause_ForTab_InvalidROID", "ROID không hợp lệ.", null);

        var pauseFlag = rq.FlagPause?.Trim();
        if (pauseFlag != "0" && pauseFlag != "1")
            return new(false, 400, "ErrCarSv.Ser_RO_UpdateFlagPause_ForTab_InvalidFlagPause", "FlagPause chỉ nhận giá trị '0' hoặc '1'.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var roQ = db.ROs.Where(r => r.Id == rq.ROID);
            if (!string.IsNullOrWhiteSpace(dc) && dc != "ALL") roQ = roQ.Where(r => r.DealerCode == dc);
            var ro = await roQ.FirstOrDefaultAsync();
            if (ro == null)
                return new(false, 404, "ErrCarSv.Ser_RO_NotFound", $"Không tìm thấy ROID={rq.ROID}.", null);

            if (ro.Status is ROStatus.Finished or ROStatus.Rejected)
                return new(false, 409, "ErrCarSv.Ser_RO_UpdateFlagPause_LockedStatus", $"Lệnh {ro.Code} đang ở trạng thái {SerRoStageCode.ToCode(ro.Status)} không thể tạm dừng.", null);

            ro.FlagPause = pauseFlag;
            ro.ModifyDate = DateTime.Now;
            ro.ModifyBy = actor;
            if (!string.IsNullOrWhiteSpace(rq.Note)) ro.Remark = rq.Note.Trim();

            db.SerROHistories.Add(new SerROHistory
            {
                OrgId = ro.OrgId,
                DealerCode = ro.DealerCode ?? "VNN054",
                ROID = ro.Id,
                RONo = ro.Code,
                Status = pauseFlag == "1" ? "PAUSE" : "RESUME",
                HistoryDate = DateTime.Now,
                Note = rq.Note ?? (pauseFlag == "1" ? "Tablet tạm dừng sửa chữa" : "Tablet tiếp tục sửa chữa"),
                CreatedBy = actor,
                CreatedDate = DateTime.Now
            });

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return new(true, 200, "0", pauseFlag == "1" ? $"Đã tạm dừng lệnh {ro.Code}." : $"Đã tiếp tục lệnh {ro.Code}.", new
            {
                roID = ro.Id,
                roNo = ro.Code,
                ro.DealerCode,
                ro.FlagPause,
                status = SerRoStageCode.ToCode(ro.Status),
                statusName = SerRoStageCode.StatusNameVi(ro.Status),
                ro.ModifyDate,
                ro.ModifyBy
            });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> SerRoUpdateStatusForTabAsync(WsTabUpdateStatusRqDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || rq.ROID <= 0)
            return new(false, 400, "ErrCarSv.Ser_RO_UpdateStatus_ForTab_InvalidROID", "ROID không hợp lệ.", null);

        var nextStatus = SerRoStageCode.FromCode(rq.Status);
        if (!nextStatus.HasValue)
            return new(false, 400, "ErrCarSv.Ser_RO_UpdateStatus_ForTab_InvalidStatus", $"Mã trạng thái '{rq.Status}' không hợp lệ.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        var ro = await db.ROs.AsNoTracking().FirstOrDefaultAsync(r => r.Id == rq.ROID && (string.IsNullOrWhiteSpace(dc) || dc == "ALL" || r.DealerCode == dc));
        if (ro == null)
            return new(false, 404, "ErrCarSv.Ser_RO_NotFound", $"Không tìm thấy ROID={rq.ROID}.", null);
        return await services.GetRequiredService<ISerRoCanonicalService>().MoveStatusAsync(ro.Id, nextStatus.Value, rq.Note, actor);
    }

    public IReadOnlyList<object> GetParityManifest() => new object[]
    {
        new { method = "Rpt_Vehicle_Service_Frequency_WH", group = "Service", route = "rpt-vehicle-service-frequency-wh" },
        new { method = "Ser_ROWarrantyReport_HTCApproved_ForDealerAuto", group = "Service", route = "ser-ro-warranty-report-htc-approved-for-dealer-auto" },
        new { method = "SysSessionCleanSessionExpired", group = "Service", route = "sys-session-clean-session-expired" },
        new { method = "DlrPDIRequest_GetWH_FromDMSSales", group = "Service", route = "dlr-pdi-request-get-wh-from-dms-sales" },
        new { method = "Mst_CarModelStd_Add", group = "Service", route = "mst-car-model-std-add" },
        new { method = "OS_CommonSaveMasterData", group = "Service", route = "os-common-save-master-data" },
        new { method = "OS_Ser_CustomerCare72h_UpdateStatus", group = "Service", route = "os-ser-customer-care-72h-update-status" },
        new { method = "OS_Ser_CustomerUpdateCarCreate", group = "Service", route = "os-ser-customer-update-car-create" },
        new { method = "OS_Ser_Customer_Create01", group = "Service", route = "os-ser-customer-create-01" },
        new { method = "Rpt_Correct_Repair_Rate_WH", group = "Service", route = "rpt-correct-repair-rate-wh" },
        new { method = "SerGroupRepairGet", group = "Service", route = "ser-group-repair-get" },
        new { method = "SerInsuranceAttachmentCreate", group = "Service", route = "ser-insurance-attachment-create" },
        new { method = "SerInsuranceAttachmentGet", group = "Service", route = "ser-insurance-attachment-get" },
        new { method = "SerStockInStatusUpdateToExecuting", group = "Service", route = "ser-stock-in-status-update-to-executing" },
        new { method = "SerStockInStatusUpdateToPending", group = "Service", route = "ser-stock-in-status-update-to-pending" },
        new { method = "SerStockOutGetWH", group = "Service", route = "ser-stock-out-get-wh" },
        new { method = "SerStockOutOrderGet01", group = "Service", route = "ser-stock-out-order-get-01" },
        new { method = "SerStockOutStatusUpdateToExecuting", group = "Service", route = "ser-stock-out-status-update-to-executing" },
        new { method = "SerStockOutStatusUpdateToFinished01", group = "Service", route = "ser-stock-out-status-update-to-finished-01" },
        new { method = "SerStockOutStatusUpdateToPending", group = "Service", route = "ser-stock-out-status-update-to-pending" },
        new { method = "Ser_CampaignMarketing_GetForCusUpdRO", group = "Service", route = "ser-campaign-marketing-get-for-cus-upd-ro" },
        new { method = "Ser_CustomerCareBth_Create", group = "Service", route = "ser-customer-care-bth-create" },
        new { method = "Ser_MST_PartExtra_Delete", group = "Service", route = "ser-mst-part-extra-delete" },
        new { method = "Ser_MST_ROMaintanceSetting_Get", group = "Service", route = "ser-mst-ro-maintance-setting-get" },
        new { method = "Ser_MST_ROWarrantyRenewal_Delete", group = "Service", route = "ser-mst-ro-warranty-renewal-delete" },
        new { method = "Ser_MST_ROWorkArisingQuota_Delete", group = "Service", route = "ser-mst-ro-work-arising-quota-delete" },
        new { method = "Ser_Mst_PartType_Update", group = "Service", route = "ser-mst-part-type-update" },
        new { method = "Ser_Mst_ServiceType_Delete", group = "Service", route = "ser-mst-service-type-delete" },
        new { method = "Ser_ROStockRequisition_Create", group = "Service", route = "ser-ro-stock-requisition-create" },
        new { method = "Ser_ROStockRequisition_Finish", group = "Service", route = "ser-ro-stock-requisition-finish" },
        new { method = "Ser_ROWarrantyReportHTC_RLUU_Get_WH", group = "Service", route = "ser-ro-warranty-report-htc-rluu-get-wh" },
        new { method = "Ser_ROWarrantyReport_Create_V2", group = "Service", route = "ser-ro-warranty-report-create-v2" },
        new { method = "Ser_Ro_PlanedDeliveryDate_HisDelete", group = "Service", route = "ser-ro-planed-delivery-date-his-delete" },
        new { method = "SysSessionGet", group = "Service", route = "sys-session-get" },
        new { method = "SysSessionRemove", group = "Service", route = "sys-session-remove" },
        new { method = "TST_Mst_Exchange_Unit_Get", group = "Service", route = "tst-mst-exchange-unit-get" },
        new { method = "TST_Mst_Part_HTVUpdateForDealerOnlyPartName", group = "Service", route = "tst-mst-part-htv-update-for-dealer-only-part-name" },
        new { method = "Support_Ser_App_GetWH", group = "Service", route = "support-ser-app-get-wh" },
        new { method = "Rpt_Ser_RO_ExpTpAndROTpGroupByCVDVForTab", group = "Tablet", route = "tab/rpt-ro-exptp-rotp-by-cvdv" },
        new { method = "Rpt_Ser_RO_ExpTpAndROTpGroupByDealerForTab", group = "Tablet", route = "tab/rpt-ro-exptp-rotp-by-dealer" },
        new { method = "Rpt_Ser_RO_RevenueByReportTypeForTab", group = "Tablet", route = "tab/rpt-ro-revenue-by-report-type" },
        new { method = "Rpt_Ser_RO_RevenueGroupByCVDVForTab", group = "Tablet", route = "tab/rpt-ro-revenue-by-cvdv" },
        new { method = "Rpt_Ser_RO_RevenueGroupByDealerForTab", group = "Tablet", route = "tab/rpt-ro-revenue-by-dealer" },
        new { method = "Rpt_Ser_RO_RevenuePartShellForTab", group = "Tablet", route = "tab/rpt-ro-revenue-part-shell" },
        new { method = "Ser_Mst_FilePathVideo_GetForTab", group = "Tablet", route = "tab/file-path-video" },
        new { method = "Ser_Mst_ModelAudImage_GetForTab", group = "Tablet", route = "tab/model-aud-image" },
        new { method = "Ser_Mst_ReceptionError_GetForTab", group = "Tablet", route = "tab/reception-error" },
        new { method = "Ser_RO_UpdateFlagPause_ForTab", group = "Tablet", route = "tab/ro-update-flag-pause" },
        new { method = "Ser_RO_UpdateStatus_ForTab", group = "Tablet", route = "tab/ro-update-status" }
    };

    #endregion
}
