using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Parity Controller cho toàn bộ 38 Service WebMethods (WSCarSv) + 11 Workshop Tablet WebMethods (WSCarSvTab).
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/service-ws-parity")]
[Produces("application/json")]
public class ServiceWsParityController(IServiceWsParityService svc) : SerWave14ControllerBase
{
    [HttpGet("manifest")]
    public IActionResult GetManifest()
        => Ok(new { ok = true, total = svc.GetParityManifest().Count, methods = svc.GetParityManifest() });

    // === 1. Missing Service WebMethods ===

    [HttpGet("rpt-vehicle-service-frequency-wh")]
    [HttpPost("rpt-vehicle-service-frequency-wh")]
    public async Task<IActionResult> Rpt_Vehicle_Service_Frequency_WH([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate)
        => ToActionResult(await svc.RptVehicleServiceFrequencyWHAsync(dealerCode, fromDate, toDate));

    [HttpPost("ser-ro-warranty-report-htc-approved-for-dealer-auto")]
    public async Task<IActionResult> Ser_ROWarrantyReport_HTCApproved_ForDealerAuto([FromBody] WsWarrantyAutoApproveRqDto? rq)
        => ToActionResult(await svc.WarrantyHtcApprovedForDealerAutoAsync(rq, Actor));

    [HttpPost("sys-session-clean-session-expired")]
    public IActionResult SysSessionCleanSessionExpired()
        => ToActionResult(svc.SysSessionCleanSessionExpired());

    // === 2. Remaining Service Parity WebMethods ===

    [HttpGet("dlr-pdi-request-get-wh-from-dms-sales")]
    [HttpPost("dlr-pdi-request-get-wh-from-dms-sales")]
    public async Task<IActionResult> DlrPDIRequest_GetWH_FromDMSSales(
        [FromQuery] string? dealerCode, [FromQuery] string? dlrPDIReqNo, [FromQuery] string? vin,
        [FromQuery] string? dlrContractNo, [FromQuery] string? status,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.DlrPdiRequestGetWHFromDmsSalesAsync(dealerCode, dlrPDIReqNo, vin, dlrContractNo, status, ft_PageIndex, ft_PageSize));

    [HttpPost("mst-car-model-std-add")]
    public async Task<IActionResult> Mst_CarModelStd_Add([FromBody] MstCarModelStdDto? rq)
        => ToActionResult(await svc.MstCarModelStdAddAsync(rq, Actor));

    [HttpPost("os-common-save-master-data")]
    public async Task<IActionResult> OS_CommonSaveMasterData([FromBody] WsCommonSaveMasterDataRqDto? rq)
        => ToActionResult(await svc.OsCommonSaveMasterDataAsync(rq, Actor));

    [HttpPost("os-ser-customer-care-72h-update-status")]
    public async Task<IActionResult> OS_Ser_CustomerCare72h_UpdateStatus([FromBody] WsOsCare72hUpdateRqDto? rq)
        => ToActionResult(await svc.OsSerCustomerCare72hUpdateStatusAsync(rq, ResolveDealerScope(rq?.DealerCode), Actor));

    [HttpPost("os-ser-customer-update-car-create")]
    public async Task<IActionResult> OS_Ser_CustomerUpdateCarCreate([FromBody] WsOsCustomerCreateRqDto? rq)
        => ToActionResult(await svc.OsSerCustomerUpdateCarCreateAsync(rq, ResolveDealerScope(rq?.DealerCode), Actor));

    [HttpPost("os-ser-customer-create-01")]
    public async Task<IActionResult> OS_Ser_Customer_Create01([FromBody] WsOsCustomerCreateRqDto? rq)
        => ToActionResult(await svc.OsSerCustomerCreate01Async(rq, ResolveDealerScope(rq?.DealerCode), Actor));

    [HttpGet("rpt-correct-repair-rate-wh")]
    [HttpPost("rpt-correct-repair-rate-wh")]
    public async Task<IActionResult> Rpt_Correct_Repair_Rate_WH([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate)
        => ToActionResult(await svc.RptCorrectRepairRateWHAsync(dealerCode, fromDate, toDate));

    [HttpGet("ser-group-repair-get")]
    [HttpPost("ser-group-repair-get")]
    public async Task<IActionResult> SerGroupRepairGet(
        [FromQuery] int? groupRId, [FromQuery] string? dealerCode, [FromQuery] string? groupRNo,
        [FromQuery] string? groupRName, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.SerGroupRepairGetAsync(groupRId, ResolveDealerScope(dealerCode), groupRNo, groupRName, isActive, ft_PageIndex, ft_PageSize));

    [HttpPost("ser-insurance-attachment-create")]
    public async Task<IActionResult> SerInsuranceAttachmentCreate([FromBody] WsInsuranceAttachmentCreateRqDto? rq)
        => ToActionResult(await svc.SerInsuranceAttachmentCreateAsync(rq, ResolveDealerScope(rq?.DealerCode), Actor));

    [HttpGet("ser-insurance-attachment-get")]
    [HttpPost("ser-insurance-attachment-get")]
    public async Task<IActionResult> SerInsuranceAttachmentGet([FromQuery] string? dealerCode, [FromQuery] int? roId, [FromQuery] int? cusId)
        => ToActionResult(await svc.SerInsuranceAttachmentGetAsync(ResolveDealerScope(dealerCode), roId, cusId));

    [HttpPost("ser-stock-in-status-update-to-executing")]
    public async Task<IActionResult> SerStockInStatusUpdateToExecuting([FromBody] SerInvStockInRqDto? rq, [FromQuery] int? stockInId)
        => ToActionResult(await svc.SerStockInStatusUpdateAsync(rq, stockInId ?? rq?.Ser_Inv_StockIn?.StockInID, "EXECUTING", Actor));

    [HttpPost("ser-stock-in-status-update-to-pending")]
    public async Task<IActionResult> SerStockInStatusUpdateToPending([FromBody] SerInvStockInRqDto? rq, [FromQuery] int? stockInId)
        => ToActionResult(await svc.SerStockInStatusUpdateAsync(rq, stockInId ?? rq?.Ser_Inv_StockIn?.StockInID, "PENDING", Actor));

    [HttpGet("ser-stock-out-get-wh")]
    [HttpPost("ser-stock-out-get-wh")]
    public async Task<IActionResult> SerStockOutGetWH(
        [FromQuery] string? stockOutNo, [FromQuery] string? stockOutOrderNo, [FromQuery] string? dealerCode,
        [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo, [FromQuery] string? status,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.SerStockOutGetWHAsync(stockOutNo, stockOutOrderNo, dealerCode, dateFrom, dateTo, status, ft_PageIndex, ft_PageSize));

    [HttpGet("ser-stock-out-order-get-01")]
    [HttpPost("ser-stock-out-order-get-01")]
    public async Task<IActionResult> SerStockOutOrderGet01([FromQuery] int? stockOutOrderId, [FromQuery] string? dealerCode, [FromQuery] int? roId)
        => ToActionResult(await svc.SerStockOutOrderGet01Async(stockOutOrderId, ResolveDealerScope(dealerCode), roId));

    [HttpPost("ser-stock-out-status-update-to-executing")]
    public async Task<IActionResult> SerStockOutStatusUpdateToExecuting([FromBody] SerInvStockOutRequestDto? rq)
        => ToActionResult(await svc.SerStockOutStatusUpdateAsync(rq, "EXECUTING", Actor));

    [HttpPost("ser-stock-out-status-update-to-finished-01")]
    public async Task<IActionResult> SerStockOutStatusUpdateToFinished01([FromBody] SerInvStockOutRequestDto? rq)
        => ToActionResult(await svc.SerStockOutStatusUpdateAsync(rq, "FINISHED", Actor));

    [HttpPost("ser-stock-out-status-update-to-pending")]
    public async Task<IActionResult> SerStockOutStatusUpdateToPending([FromBody] SerInvStockOutRequestDto? rq)
        => ToActionResult(await svc.SerStockOutStatusUpdateAsync(rq, "PENDING", Actor));

    [HttpGet("ser-campaign-marketing-get-for-cus-upd-ro")]
    [HttpPost("ser-campaign-marketing-get-for-cus-upd-ro")]
    public async Task<IActionResult> Ser_CampaignMarketing_GetForCusUpdRO([FromQuery] int? roId, [FromQuery] int? carId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.SerCampaignMarketingGetForCusUpdROAsync(roId, carId, ResolveDealerScope(dealerCode)));

    [HttpPost("ser-customer-care-bth-create")]
    public async Task<IActionResult> Ser_CustomerCareBth_Create([FromBody] WsCustomerCareBthCreateRqDto? rq)
        => ToActionResult(await svc.SerCustomerCareBthCreateAsync(rq, ResolveDealerScope(rq?.DealerCode), Actor));

    [HttpPost("ser-mst-part-extra-delete")]
    public async Task<IActionResult> Ser_MST_PartExtra_Delete([FromBody] WsPartExtraDeleteRqDto? rq)
        => ToActionResult(await svc.SerMstPartExtraDeleteAsync(rq, ResolveDealerScope(), Actor));

    [HttpGet("ser-mst-ro-maintance-setting-get")]
    [HttpPost("ser-mst-ro-maintance-setting-get")]
    public async Task<IActionResult> Ser_MST_ROMaintanceSetting_Get([FromQuery] int? romsid, [FromQuery] int? km, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.SerMstRoMaintanceSettingGetAsync(romsid, km, ft_PageIndex, ft_PageSize));

    [HttpPost("ser-mst-ro-warranty-renewal-delete")]
    public async Task<IActionResult> Ser_MST_ROWarrantyRenewal_Delete([FromBody] WsWarrantyRenewalDeleteRqDto? rq)
        => ToActionResult(await svc.SerMstRoWarrantyRenewalDeleteAsync(rq, ResolveDealerScope()));

    [HttpPost("ser-mst-ro-work-arising-quota-delete")]
    public async Task<IActionResult> Ser_MST_ROWorkArisingQuota_Delete([FromBody] WsWorkArisingDeleteRqDto? rq)
        => ToActionResult(await svc.SerMstRoWorkArisingQuotaDeleteAsync(rq, ResolveDealerScope()));

    [HttpPost("ser-mst-part-type-update")]
    [HttpPut("ser-mst-part-type-update")]
    public async Task<IActionResult> Ser_Mst_PartType_Update([FromBody] SerMstPartTypeDto? rq)
        => ToActionResult(await svc.SerMstPartTypeUpdateAsync(rq, ResolveDealerScope(rq?.DealerCode), Actor));

    [HttpPost("ser-mst-service-type-delete")]
    [HttpDelete("ser-mst-service-type-delete")]
    public async Task<IActionResult> Ser_Mst_ServiceType_Delete([FromQuery] string? typeId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.SerMstServiceTypeDeleteAsync(typeId, ResolveDealerScope(dealerCode)));

    [HttpPost("ser-ro-stock-requisition-create")]
    public async Task<IActionResult> Ser_ROStockRequisition_Create([FromBody] WsRoStockRequisitionCreateRqDto? rq)
        => ToActionResult(await svc.SerRoStockRequisitionCreateAsync(rq, ResolveDealerScope(rq?.DealerCode), Actor));

    [HttpPost("ser-ro-stock-requisition-finish")]
    public async Task<IActionResult> Ser_ROStockRequisition_Finish([FromBody] WsRoStockRequisitionFinishRqDto? rq)
        => ToActionResult(await svc.SerRoStockRequisitionFinishAsync(rq, ResolveDealerScope(rq?.DealerCode), Actor));

    [HttpGet("ser-ro-warranty-report-htc-rluu-get-wh")]
    [HttpPost("ser-ro-warranty-report-htc-rluu-get-wh")]
    public async Task<IActionResult> Ser_ROWarrantyReportHTC_RLUU_Get_WH(
        [FromQuery] string? dealerCode, [FromQuery] int? rowId, [FromQuery] int? roId,
        [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, [FromQuery] string? status,
        [FromQuery] string? frameNo, [FromQuery] string? plateNo,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.SerRoWarrantyReportHtcRluuGetWHAsync(dealerCode, rowId, roId, fromDate, toDate, status, frameNo, plateNo, ft_PageIndex, ft_PageSize));

    [HttpPost("ser-ro-warranty-report-create-v2")]
    public async Task<IActionResult> Ser_ROWarrantyReport_Create_V2([FromBody] WsWarrantyCreateV2RqDto? rq)
        => ToActionResult(await svc.SerRoWarrantyReportCreateV2Async(rq, Actor));

    [HttpPost("ser-ro-planed-delivery-date-his-delete")]
    public async Task<IActionResult> Ser_Ro_PlanedDeliveryDate_HisDelete([FromBody] WsPlanedDeliveryHisDeleteRqDto? rq)
        => ToActionResult(await svc.SerRoPlanedDeliveryDateHisDeleteAsync(rq, ResolveDealerScope()));

    [HttpGet("sys-session-get")]
    [HttpPost("sys-session-get")]
    public IActionResult SysSessionGet([FromQuery] string? filterCondition, [FromQuery] bool includeExpired = true)
        => ToActionResult(svc.SysSessionGet(filterCondition, includeExpired));

    [HttpPost("sys-session-upsert")]
    public IActionResult SysSessionUpsert([FromBody] WsSessionMutationRqDto? rq)
        => ToActionResult(svc.SysSessionUpsert(rq));

    [HttpPost("sys-session-remove")]
    public IActionResult SysSessionRemove([FromQuery] string? sessionId, [FromBody] WsSessionMutationRqDto? rq = null)
        => ToActionResult(svc.SysSessionRemove(sessionId ?? rq?.SessionIdRemove ?? rq?.SessionId));

    [HttpGet("tst-mst-exchange-unit-get")]
    [HttpPost("tst-mst-exchange-unit-get")]
    public async Task<IActionResult> TST_Mst_Exchange_Unit_Get([FromQuery] string? tstPartCode, [FromQuery] string? vieName, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.TstMstExchangeUnitGetAsync(tstPartCode, vieName, ft_PageIndex, ft_PageSize));

    [HttpPost("tst-mst-part-htv-update-for-dealer-only-part-name")]
    public async Task<IActionResult> TST_Mst_Part_HTVUpdateForDealerOnlyPartName([FromBody] TSTMstPartHtvUpdateRequest? rq)
        => ToActionResult(await svc.TstMstPartHtvUpdateForDealerOnlyPartNameAsync(rq, Actor));

    [HttpGet("support-ser-app-get-wh")]
    [HttpPost("support-ser-app-get-wh")]
    public async Task<IActionResult> Support_Ser_App_GetWH(
        [FromQuery] string? dealerCode, [FromQuery] string? appNo, [FromQuery] string? plateNo, [FromQuery] string? appStatus,
        [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.SupportSerAppGetWHAsync(dealerCode, appNo, plateNo, appStatus, dateFrom, dateTo, ft_PageIndex, ft_PageSize));

    // === 3. All 11 Workshop Tablet WebMethods + Queue ===

    [HttpGet("tab/ro-queue")]
    public async Task<IActionResult> GetTabRoQueue(
        [FromQuery] string? dealerCode, [FromQuery] string? keyword, [FromQuery] string? status,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.GetTabRoQueueAsync(ResolveDealerScope(dealerCode), keyword, status, ft_PageIndex, ft_PageSize));

    [HttpGet("tab/rpt-ro-exptp-rotp-by-cvdv")]
    [HttpPost("tab/rpt-ro-exptp-rotp-by-cvdv")]
    public async Task<IActionResult> Rpt_Ser_RO_ExpTpAndROTpGroupByCVDVForTab([FromQuery] string? dealerCode, [FromQuery] string? reportDateFrom, [FromQuery] string? reportDateTo)
        => ToActionResult(await svc.RptSerRoExpTpAndRoTpGroupByCvdvForTabAsync(new WsTabReportFilterDto { DealerCode = ResolveDealerScope(dealerCode), ReportDateFrom = reportDateFrom, ReportDateTo = reportDateTo }));

    [HttpGet("tab/rpt-ro-exptp-rotp-by-dealer")]
    [HttpPost("tab/rpt-ro-exptp-rotp-by-dealer")]
    public async Task<IActionResult> Rpt_Ser_RO_ExpTpAndROTpGroupByDealerForTab([FromQuery] string? dealerCode, [FromQuery] string? reportDateFrom, [FromQuery] string? reportDateTo)
        => ToActionResult(await svc.RptSerRoExpTpAndRoTpGroupByDealerForTabAsync(new WsTabReportFilterDto { DealerCode = ResolveDealerScope(dealerCode), ReportDateFrom = reportDateFrom, ReportDateTo = reportDateTo }));

    [HttpGet("tab/rpt-ro-revenue-by-report-type")]
    [HttpPost("tab/rpt-ro-revenue-by-report-type")]
    public async Task<IActionResult> Rpt_Ser_RO_RevenueByReportTypeForTab([FromQuery] string? dealerCode, [FromQuery] string? reportType, [FromQuery] string? reportDateFrom, [FromQuery] string? reportDateTo)
        => ToActionResult(await svc.RptSerRoRevenueByReportTypeForTabAsync(new WsTabReportFilterDto { DealerCode = ResolveDealerScope(dealerCode), ReportType = reportType, ReportDateFrom = reportDateFrom, ReportDateTo = reportDateTo }));

    [HttpGet("tab/rpt-ro-revenue-by-cvdv")]
    [HttpPost("tab/rpt-ro-revenue-by-cvdv")]
    public async Task<IActionResult> Rpt_Ser_RO_RevenueGroupByCVDVForTab([FromQuery] string? dealerCode, [FromQuery] string? reportDateFrom, [FromQuery] string? reportDateTo)
        => ToActionResult(await svc.RptSerRoRevenueGroupByCvdvForTabAsync(new WsTabReportFilterDto { DealerCode = ResolveDealerScope(dealerCode), ReportDateFrom = reportDateFrom, ReportDateTo = reportDateTo }));

    [HttpGet("tab/rpt-ro-revenue-by-dealer")]
    [HttpPost("tab/rpt-ro-revenue-by-dealer")]
    public async Task<IActionResult> Rpt_Ser_RO_RevenueGroupByDealerForTab([FromQuery] string? dealerCode, [FromQuery] string? reportDateFrom, [FromQuery] string? reportDateTo)
        => ToActionResult(await svc.RptSerRoRevenueGroupByDealerForTabAsync(new WsTabReportFilterDto { DealerCode = ResolveDealerScope(dealerCode), ReportDateFrom = reportDateFrom, ReportDateTo = reportDateTo }));

    [HttpGet("tab/rpt-ro-revenue-part-shell")]
    [HttpPost("tab/rpt-ro-revenue-part-shell")]
    public async Task<IActionResult> Rpt_Ser_RO_RevenuePartShellForTab([FromQuery] string? dealerCode, [FromQuery] string? reportDateFrom, [FromQuery] string? reportDateTo)
        => ToActionResult(await svc.RptSerRoRevenuePartShellForTabAsync(new WsTabReportFilterDto { DealerCode = ResolveDealerScope(dealerCode), ReportDateFrom = reportDateFrom, ReportDateTo = reportDateTo }));

    [HttpGet("tab/file-path-video")]
    [HttpPost("tab/file-path-video")]
    public async Task<IActionResult> Ser_Mst_FilePathVideo_GetForTab([FromQuery] string? code, [FromQuery] string? name, [FromQuery] string? flagActive, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.SerMstFilePathVideoGetForTabAsync(code, name, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("tab/model-aud-image")]
    [HttpPost("tab/model-aud-image")]
    public async Task<IActionResult> Ser_Mst_ModelAudImage_GetForTab([FromQuery] string? receptionFAudType, [FromQuery] string? modelCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.SerMstModelAudImageGetForTabAsync(receptionFAudType, modelCode, ft_PageIndex, ft_PageSize));

    [HttpGet("tab/reception-error")]
    [HttpPost("tab/reception-error")]
    public async Task<IActionResult> Ser_Mst_ReceptionError_GetForTab([FromQuery] string? errorCode, [FromQuery] string? errorType, [FromQuery] string? flagActive, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.SerMstReceptionErrorGetForTabAsync(errorCode, errorType, flagActive, ft_PageIndex, ft_PageSize));

    [HttpPost("tab/ro-update-flag-pause")]
    [HttpPut("tab/ro-update-flag-pause")]
    public async Task<IActionResult> Ser_RO_UpdateFlagPause_ForTab([FromBody] WsTabUpdatePauseRqDto? rq)
        => ToActionResult(await svc.SerRoUpdateFlagPauseForTabAsync(rq, ResolveDealerScope(rq?.DealerCode), Actor));

    [HttpPost("tab/ro-update-status")]
    [HttpPut("tab/ro-update-status")]
    public async Task<IActionResult> Ser_RO_UpdateStatus_ForTab([FromBody] WsTabUpdateStatusRqDto? rq)
        => ToActionResult(await svc.SerRoUpdateStatusForTabAsync(rq, ResolveDealerScope(rq?.DealerCode), Actor));
}
