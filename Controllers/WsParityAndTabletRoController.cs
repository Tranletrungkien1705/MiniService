using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Services;

namespace MiniService.Controllers;

public class TabletPauseFlagReq
{
    // Optional identity assertion for clients using the canonical RO number.
    public int? ExpectedRoId { get; set; }
    public string? FlagPause { get; set; }
    public bool? IsPaused { get; set; }
    public string? DealerCode { get; set; }
    public string? Note { get; set; }
}

public class TabletStockRequisitionReq
{
    // Optional identity assertion for clients using the canonical RO number.
    public int? ExpectedRoId { get; set; }
    public string? Action { get; set; }
    public bool Finish { get; set; }
    public int? StockRequisitionID { get; set; }
    public string? DealerCode { get; set; }
    public string? Description { get; set; }
}

public class TabletRoStatusReq
{
    // Optional identity assertion for clients using the canonical RO number.
    public int? ExpectedRoId { get; set; }
    public string? Status { get; set; }
    public string? DealerCode { get; set; }
    public string? Note { get; set; }
}

/// <summary>
/// Canonical REST Endpoints cho:
/// 1. 3 Missing ASMX WebMethods (/api/v1/ws-parity/*)
/// 2. 11 Workshop Tablet RO Endpoints (/api/v1/tablet-ro/*)
/// </summary>
[Authorize]
[ApiController]
[Produces("application/json")]
public class WsParityAndTabletRoController(IServiceWsParityService svc, AppDbContext db) : SerWave14ControllerBase
{
    // ═══════════════════════════════════════════════════════════════════════
    // 1. 3 Missing ASMX WebMethods (/api/v1/ws-parity/*)
    // ═══════════════════════════════════════════════════════════════════════

    [HttpGet("/api/v1/ws-parity/vehicle-service-frequency")]
    public async Task<IActionResult> VehicleServiceFrequency(
        [FromQuery] string? dealerCode,
        [FromQuery] string? fromDate,
        [FromQuery] string? toDate)
        => ToActionResult(await svc.RptVehicleServiceFrequencyWHAsync(dealerCode, fromDate, toDate));

    [HttpPost("/api/v1/ws-parity/warranty-report-htc-auto-approve")]
    public async Task<IActionResult> WarrantyReportHtcAutoApprove([FromBody] WsWarrantyAutoApproveRqDto? rq = null)
        => ToActionResult(await svc.WarrantyHtcApprovedForDealerAutoAsync(rq, Actor));

    [HttpPost("/api/v1/ws-parity/clean-expired-sessions")]
    public IActionResult CleanExpiredSessions()
        => ToActionResult(svc.SysSessionCleanSessionExpired());

    // ═══════════════════════════════════════════════════════════════════════
    // 2. 11 Tablet Workshop RO Endpoints (/api/v1/tablet-ro/*)
    // ═══════════════════════════════════════════════════════════════════════

    [HttpGet("/api/v1/tablet-ro/revenue-by-report-type")]
    public async Task<IActionResult> RevenueByReportType(
        [FromQuery] string? dealerCode,
        [FromQuery] string? reportType,
        [FromQuery] string? reportDateFrom,
        [FromQuery] string? reportDateTo)
        => ToActionResult(await svc.RptSerRoRevenueByReportTypeForTabAsync(new WsTabReportFilterDto
        {
            DealerCode = ResolveDealerScope(dealerCode),
            ReportType = reportType,
            ReportDateFrom = reportDateFrom,
            ReportDateTo = reportDateTo
        }));

    [HttpPost("/api/v1/tablet-ro/{roNo}/pause-flag")]
    [HttpPut("/api/v1/tablet-ro/{roNo}/pause-flag")]
    public async Task<IActionResult> UpdatePauseFlag(string roNo, [FromBody] TabletPauseFlagReq? rq = null)
    {
        var ro = await ResolveRoAsync(roNo, rq?.ExpectedRoId, rq?.DealerCode);
        if (ro == null && rq?.ExpectedRoId.HasValue == true) return IdentityMismatch();
        if (ro == null)
            return NotFound(new { ok = false, errorCode = "ErrCarSv.RO_NotFound", message = $"Không tìm thấy Lệnh sửa chữa '{roNo}'." });

        var flag = rq?.FlagPause;
        if (string.IsNullOrWhiteSpace(flag))
        {
            flag = rq?.IsPaused.HasValue == true
                ? (rq.IsPaused.Value ? "1" : "0")
                : (ro.FlagPause == "1" ? "0" : "1");
        }

        return ToActionResult(await svc.SerRoUpdateFlagPauseForTabAsync(new WsTabUpdatePauseRqDto
        {
            ROID = ro.Id,
            FlagPause = flag,
            DealerCode = ResolveDealerScope(rq?.DealerCode ?? ro.DealerCode),
            Note = rq?.Note
        }, ResolveDealerScope(rq?.DealerCode ?? ro.DealerCode), Actor));
    }

    [HttpPost("/api/v1/tablet-ro/{roNo}/stock-requisition")]
    public async Task<IActionResult> StockRequisition(string roNo, [FromBody] TabletStockRequisitionReq? rq = null)
    {
        var ro = await ResolveRoAsync(roNo, rq?.ExpectedRoId, rq?.DealerCode);
        if (ro == null && rq?.ExpectedRoId.HasValue == true) return IdentityMismatch();
        if (ro == null)
            return NotFound(new { ok = false, errorCode = "ErrCarSv.RO_NotFound", message = $"Không tìm thấy Lệnh sửa chữa '{roNo}'." });

        var scopedDealer = ResolveDealerScope(rq?.DealerCode ?? ro.DealerCode);
        var isFinish = rq != null && (rq.Finish
            || string.Equals(rq.Action, "finish", StringComparison.OrdinalIgnoreCase)
            || (rq.StockRequisitionID is > 0 && string.Equals(rq.Action, "complete", StringComparison.OrdinalIgnoreCase)));

        if (isFinish)
        {
            var reqId = rq!.StockRequisitionID ?? await db.SerInvStockOutOrders.AsNoTracking()
                .Where(o => o.ROID == ro.Id)
                .OrderByDescending(o => o.Id)
                .Select(o => (int?)o.Id)
                .FirstOrDefaultAsync() ?? 0;

            if (rq!.ExpectedRoId.HasValue && !await RequisitionMatchesRoAsync(reqId, ro.Id, scopedDealer)) return IdentityMismatch();
            return ToActionResult(await svc.SerRoStockRequisitionFinishAsync(new WsRoStockRequisitionFinishRqDto
            {
                StockRequisitionID = reqId,
                DealerCode = scopedDealer
            }, scopedDealer, Actor));
        }

        return ToActionResult(await svc.SerRoStockRequisitionCreateAsync(new WsRoStockRequisitionCreateRqDto
        {
            ROID = ro.Id,
            DealerCode = scopedDealer,
            Description = rq?.Description ?? $"Yêu cầu xuất kho Tablet cho RO {ro.Code}"
        }, scopedDealer, Actor));
    }

    [HttpPost("/api/v1/tablet-ro/{roNo}/stock-requisition/finish")]
    public async Task<IActionResult> FinishStockRequisition(string roNo, [FromBody] TabletStockRequisitionReq? rq = null)
    {
        var ro = await ResolveRoAsync(roNo, rq?.ExpectedRoId, rq?.DealerCode);
        if (ro == null && rq?.ExpectedRoId.HasValue == true) return IdentityMismatch();
        if (ro == null)
            return NotFound(new { ok = false, errorCode = "ErrCarSv.RO_NotFound", message = $"Không tìm thấy Lệnh sửa chữa '{roNo}'." });

        var scopedDealer = ResolveDealerScope(rq?.DealerCode ?? ro.DealerCode);
        var reqId = rq?.StockRequisitionID ?? await db.SerInvStockOutOrders.AsNoTracking()
            .Where(o => o.ROID == ro.Id)
            .OrderByDescending(o => o.Id)
            .Select(o => (int?)o.Id)
            .FirstOrDefaultAsync() ?? 0;

        if (rq?.ExpectedRoId.HasValue == true && !await RequisitionMatchesRoAsync(reqId, ro.Id, scopedDealer)) return IdentityMismatch();
        return ToActionResult(await svc.SerRoStockRequisitionFinishAsync(new WsRoStockRequisitionFinishRqDto
        {
            StockRequisitionID = reqId,
            DealerCode = scopedDealer
        }, scopedDealer, Actor));
    }

    [HttpPost("/api/v1/tablet-ro/warranty-report-v2")]
    public async Task<IActionResult> CreateWarrantyReportV2([FromBody] WsWarrantyCreateV2RqDto? rq)
        => ToActionResult(await svc.SerRoWarrantyReportCreateV2Async(rq, Actor));

    [HttpGet("/api/v1/tablet-ro/exchange-units")]
    public async Task<IActionResult> GetExchangeUnits(
        [FromQuery] string? tstPartCode,
        [FromQuery] string? vieName,
        [FromQuery] int ft_PageIndex = 0,
        [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.TstMstExchangeUnitGetAsync(tstPartCode, vieName, ft_PageIndex, ft_PageSize));

    [HttpGet("/api/v1/tablet-ro/pdi-warehouse")]
    public async Task<IActionResult> GetPdiWarehouse(
        [FromQuery] string? dealerCode,
        [FromQuery] string? dlrPDIReqNo,
        [FromQuery] string? vin,
        [FromQuery] string? dlrContractNo,
        [FromQuery] string? status,
        [FromQuery] int ft_PageIndex = 0,
        [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.DlrPdiRequestGetWHFromDmsSalesAsync(dealerCode, dlrPDIReqNo, vin, dlrContractNo, status, ft_PageIndex, ft_PageSize));

    // Additional Tablet Workshop RO routes (completing all 11 tablet WebMethods under /api/v1/tablet-ro/*)

    [HttpGet("/api/v1/tablet-ro/queue")]
    public async Task<IActionResult> GetQueue(
        [FromQuery] string? dealerCode, [FromQuery] string? keyword, [FromQuery] string? status,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
    {
        var dealer = ResolveDealerScope(dealerCode);
        var result = await svc.GetTabRoQueueAsync(dealer, keyword, status, ft_PageIndex, ft_PageSize);
        if (result.HttpStatus != 200) return ToActionResult(result);
        // Additive metadata: the UI must not infer the signed dealer from a tenant display slug.
        var effective = SerDebitPaymentCore.NormalizeDealer(db.ScopeDealer ?? dealer);
        return Ok(new {
            ok = result.Ok, errorCode = result.ErrorCode, message = result.Message, data = result.Data,
            scope = new {
                dealerCode = effective is "" or "ALL" ? null : effective,
                userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value ?? "",
                tenant = User.FindFirst("tenant")?.Value,
                orgId = db.OrgId.ToString()
            }
        });
    }

    [HttpGet("/api/v1/tablet-ro/exp-tp-ro-tp-by-cvdv")]
    public async Task<IActionResult> ExpTpRoTpByCvdv([FromQuery] string? dealerCode, [FromQuery] string? reportDateFrom, [FromQuery] string? reportDateTo)
        => ToActionResult(await svc.RptSerRoExpTpAndRoTpGroupByCvdvForTabAsync(new WsTabReportFilterDto { DealerCode = ResolveDealerScope(dealerCode), ReportDateFrom = reportDateFrom, ReportDateTo = reportDateTo }));

    [HttpGet("/api/v1/tablet-ro/exp-tp-ro-tp-by-dealer")]
    public async Task<IActionResult> ExpTpRoTpByDealer([FromQuery] string? dealerCode, [FromQuery] string? reportDateFrom, [FromQuery] string? reportDateTo)
        => ToActionResult(await svc.RptSerRoExpTpAndRoTpGroupByDealerForTabAsync(new WsTabReportFilterDto { DealerCode = ResolveDealerScope(dealerCode), ReportDateFrom = reportDateFrom, ReportDateTo = reportDateTo }));

    [HttpGet("/api/v1/tablet-ro/revenue-by-cvdv")]
    public async Task<IActionResult> RevenueByCvdv([FromQuery] string? dealerCode, [FromQuery] string? reportDateFrom, [FromQuery] string? reportDateTo)
        => ToActionResult(await svc.RptSerRoRevenueGroupByCvdvForTabAsync(new WsTabReportFilterDto { DealerCode = ResolveDealerScope(dealerCode), ReportDateFrom = reportDateFrom, ReportDateTo = reportDateTo }));

    [HttpGet("/api/v1/tablet-ro/revenue-by-dealer")]
    public async Task<IActionResult> RevenueByDealer([FromQuery] string? dealerCode, [FromQuery] string? reportDateFrom, [FromQuery] string? reportDateTo)
        => ToActionResult(await svc.RptSerRoRevenueGroupByDealerForTabAsync(new WsTabReportFilterDto { DealerCode = ResolveDealerScope(dealerCode), ReportDateFrom = reportDateFrom, ReportDateTo = reportDateTo }));

    [HttpGet("/api/v1/tablet-ro/revenue-part-shell")]
    public async Task<IActionResult> RevenuePartShell([FromQuery] string? dealerCode, [FromQuery] string? reportDateFrom, [FromQuery] string? reportDateTo)
        => ToActionResult(await svc.RptSerRoRevenuePartShellForTabAsync(new WsTabReportFilterDto { DealerCode = ResolveDealerScope(dealerCode), ReportDateFrom = reportDateFrom, ReportDateTo = reportDateTo }));

    [HttpGet("/api/v1/tablet-ro/file-path-video")]
    public async Task<IActionResult> FilePathVideo([FromQuery] string? code, [FromQuery] string? name, [FromQuery] string? flagActive, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.SerMstFilePathVideoGetForTabAsync(code, name, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("/api/v1/tablet-ro/model-aud-image")]
    public async Task<IActionResult> ModelAudImage([FromQuery] string? receptionFAudType, [FromQuery] string? modelCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.SerMstModelAudImageGetForTabAsync(receptionFAudType, modelCode, ft_PageIndex, ft_PageSize));

    [HttpGet("/api/v1/tablet-ro/reception-error")]
    public async Task<IActionResult> ReceptionError([FromQuery] string? errorCode, [FromQuery] string? errorType, [FromQuery] string? flagActive, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.SerMstReceptionErrorGetForTabAsync(errorCode, errorType, flagActive, ft_PageIndex, ft_PageSize));

    [HttpPost("/api/v1/tablet-ro/{roNo}/status")]
    [HttpPut("/api/v1/tablet-ro/{roNo}/status")]
    public async Task<IActionResult> UpdateStatus(string roNo, [FromBody] TabletRoStatusReq? rq = null)
    {
        var ro = await ResolveRoAsync(roNo, rq?.ExpectedRoId, rq?.DealerCode);
        if (ro == null && rq?.ExpectedRoId.HasValue == true) return IdentityMismatch();
        if (ro == null)
            return NotFound(new { ok = false, errorCode = "ErrCarSv.RO_NotFound", message = $"Không tìm thấy Lệnh sửa chữa '{roNo}'." });

        var scopedDealer = ResolveDealerScope(rq?.DealerCode ?? ro.DealerCode);
        return ToActionResult(await svc.SerRoUpdateStatusForTabAsync(new WsTabUpdateStatusRqDto
        {
            ROID = ro.Id,
            Status = rq?.Status,
            DealerCode = scopedDealer,
            Note = rq?.Note
        }, scopedDealer, Actor));
    }

    private Task<bool> RequisitionMatchesRoAsync(int reqId, int roId, string? dealer)
    {
        var dc = SerDebitPaymentCore.NormalizeDealer(dealer);
        return db.SerInvStockOutOrders.AsNoTracking().AnyAsync(o => o.Id == reqId && o.ROID == roId && o.DealerCode == dc);
    }

    private IActionResult IdentityMismatch() => Conflict(new
    {
        ok = false,
        errorCode = "ErrCarSv.RO_IdentityMismatch",
        message = "Lệnh sửa chữa hoặc đại lý không còn khớp. Hãy tải lại danh sách trước khi thực hiện."
    });

    private async Task<MiniService.Models.RepairOrder?> ResolveRoAsync(string roNo, int? expectedRoId, string? requestDealer)
    {
        var key = (roNo ?? "").Trim();
        if (string.IsNullOrWhiteSpace(key)) return null;
        if (expectedRoId.HasValue)
        {
            // Fail closed: the path is an exact canonical code, never a numeric-ID fallback.
            // The organization query filter remains active. Dealer scope still comes from the authenticated claim.
            var dealer = SerDebitPaymentCore.NormalizeDealer(requestDealer);
            var scopedDealer = SerDebitPaymentCore.NormalizeDealer(ResolveDealerScope(requestDealer));
            if (key != roNo || expectedRoId.Value <= 0 || string.IsNullOrWhiteSpace(dealer) || dealer == "ALL" ||
                dealer != scopedDealer) return null;
            return await db.ROs.AsNoTracking().FirstOrDefaultAsync(r =>
                r.Code == key && r.Id == expectedRoId.Value && r.DealerCode == dealer);
        }
        // Số RO có thể toàn chữ số: tìm theo số RO trước, mã nội bộ sau.
        return await db.ROs.AsNoTracking().FirstOrDefaultAsync(r => r.Code == key)
            ?? (int.TryParse(key, out var numId) ? await db.ROs.AsNoTracking().FirstOrDefaultAsync(r => r.Id == numId) : null);
    }
}
