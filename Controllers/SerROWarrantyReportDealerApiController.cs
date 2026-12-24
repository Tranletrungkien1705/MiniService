using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerROWarrantyReportDealerController.cs (24 actions) — Ser_ROWarrantyReport + Items + Transactions.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerROWarrantyReportDealerController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-ro-warranty-report")]
[Produces("application/json")]
public class SerROWarrantyReportDealerApiController(ISerROWarrantyReportDealerService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => StatusCode(r.HttpStatus, new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("meta")]
    public async Task<IActionResult> GetMeta() => Ok(new { ok = true, data = await svc.GetMetaAsync() });

    // 1-2. SearchDL / SearchWHDL
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? frameNo, [FromQuery] string? plateNo,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] string? rowTypeCode, [FromQuery] string? rowTypeDtlCode,
        [FromQuery] string? isPending, [FromQuery] string? isSent, [FromQuery] string? isConfirmed,
        [FromQuery] string? isHTCRevert, [FromQuery] string? isAccept, [FromQuery] string? isReject,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(dealerCode, frameNo, plateNo, createdDateFrom, createdDateTo,
            rowTypeCode, rowTypeDtlCode, isPending, isSent, isConfirmed, isHTCRevert, isAccept, isReject,
            ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-dl")]
    public Task<IActionResult> SearchWHDL(
        [FromQuery] string? dealerCode, [FromQuery] string? frameNo, [FromQuery] string? plateNo,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] string? rowTypeCode, [FromQuery] string? rowTypeDtlCode,
        [FromQuery] string? isPending, [FromQuery] string? isSent, [FromQuery] string? isConfirmed,
        [FromQuery] string? isHTCRevert, [FromQuery] string? isAccept, [FromQuery] string? isReject,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SearchDL(dealerCode, frameNo, plateNo, createdDateFrom, createdDateTo,
            rowTypeCode, rowTypeDtlCode, isPending, isSent, isConfirmed, isHTCRevert, isAccept, isReject,
            ft_PageIndex, ft_PageSize);

    // 3-5. GetByROWIDDL / GetByROWIDWHDL / GetByROIDDL
    [HttpGet("{rowId:int}")]
    [HttpGet("{rowId:int}/dl")]
    public async Task<IActionResult> GetByROWIDDL(int rowId) => ToActionResult(await svc.GetByRowIdAsync(rowId));

    [HttpGet("{rowId:int}/wh-dl")]
    public Task<IActionResult> GetByROWIDWHDL(int rowId) => GetByROWIDDL(rowId);

    [HttpGet("by-ro/{roId:int}")]
    public async Task<IActionResult> GetByROIDDL(int roId) => ToActionResult(await svc.GetByRoIdAsync(roId));

    // 6-10. CreateDL / UpdateDL / SentNPPDL / ApprCheckDL / DeleteDL
    [HttpPost("create")]
    public async Task<IActionResult> CreateDL([FromBody] SerROWarrantyReportRqDto? rq)
        => ToActionResult(await svc.CreateAsync(rq, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> UpdateDL([FromBody] SerROWarrantyReportRqDto? rq)
        => ToActionResult(await svc.UpdateAsync(rq, Actor));

    [HttpPost("sent-npp")]
    public async Task<IActionResult> SentNPPDL([FromBody] SerROWarrantyReportRqDto? rq)
        => ToActionResult(await svc.SentNppAsync(rq, Actor));

    [HttpPost("appr-check")]
    public async Task<IActionResult> ApprCheckDL([FromBody] SerROWarrantyReportRqDto? rq)
        => ToActionResult(await svc.ApprCheckAsync(rq, Actor));

    [HttpDelete("{rowId:int}")]
    public async Task<IActionResult> DeleteDL(int rowId)
        => ToActionResult(await svc.DeleteAsync(rowId, Actor));

    // 11-12. ExportDL / ExportWHDL
    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL(
        [FromQuery] string? dealerCode, [FromQuery] string? frameNo, [FromQuery] string? plateNo,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] string? rowTypeCode, [FromQuery] string? rowTypeDtlCode,
        [FromQuery] string? isPending, [FromQuery] string? isSent, [FromQuery] string? isConfirmed,
        [FromQuery] string? isHTCRevert, [FromQuery] string? isAccept, [FromQuery] string? isReject)
    {
        var csv = await svc.BuildExportCsvAsync(dealerCode, frameNo, plateNo, createdDateFrom, createdDateTo,
            rowTypeCode, rowTypeDtlCode, isPending, isSent, isConfirmed, isHTCRevert, isAccept, isReject);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(),
            "text/csv; charset=utf-8", "Ser_ROWarrantyReport_DL.csv");
    }

    [HttpGet("export-wh-dl")]
    public Task<IActionResult> ExportWHDL(
        [FromQuery] string? dealerCode, [FromQuery] string? frameNo, [FromQuery] string? plateNo,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] string? rowTypeCode, [FromQuery] string? rowTypeDtlCode,
        [FromQuery] string? isPending, [FromQuery] string? isSent, [FromQuery] string? isConfirmed,
        [FromQuery] string? isHTCRevert, [FromQuery] string? isAccept, [FromQuery] string? isReject)
        => ExportDL(dealerCode, frameNo, plateNo, createdDateFrom, createdDateTo,
            rowTypeCode, rowTypeDtlCode, isPending, isSent, isConfirmed, isHTCRevert, isAccept, isReject);

    // 13-16. PrintDL / PrintWHDL / PrintPNDPTBHDL / PrintPNDPTBHWHDL
    [HttpGet("{rowId:int}/print/dl")]
    public async Task<IActionResult> PrintDL(int rowId) => ToActionResult(await svc.BuildPrintAsync(rowId, "Ser_ROWarrantyReport_DL"));

    [HttpGet("{rowId:int}/print/wh-dl")]
    public async Task<IActionResult> PrintWHDL(int rowId) => ToActionResult(await svc.BuildPrintAsync(rowId, "Ser_ROWarrantyReport_WHDL"));

    [HttpGet("{rowId:int}/print-pndptbh/dl")]
    public async Task<IActionResult> PrintPNDPTBHDL(int rowId) => ToActionResult(await svc.BuildPrintAsync(rowId, "Ser_ROWarrantyReport_PNDPTBH_DL"));

    [HttpGet("{rowId:int}/print-pndptbh/wh-dl")]
    public async Task<IActionResult> PrintPNDPTBHWHDL(int rowId) => ToActionResult(await svc.BuildPrintAsync(rowId, "Ser_ROWarrantyReport_PNDPTBH_WHDL"));

    // 17-24. Attachment & NPP/HTC Workflow actions
    [HttpPost("update-attachment-type")]
    public async Task<IActionResult> UpdateAttachmentTypeDL([FromBody] SerROAttachmentBatchRqDto? rq)
        => ToActionResult(await svc.UpdateAttachmentTypeAsync(rq));

    [HttpPost("npp/appr-auto")]
    public async Task<IActionResult> NPPApprAutoDL([FromBody] SerROWarrantyReportRqDto? rq)
        => ToActionResult(await svc.NppApprAutoAsync(rq, Actor));

    [HttpPost("{rowId:int}/npp/send-hmc")]
    public async Task<IActionResult> NPPSendHMCDL(int rowId)
        => ToActionResult(await svc.NppSendHmcAsync(rowId, Actor));

    [HttpPost("{rowId:int}/npp/upd-status-sent")]
    public async Task<IActionResult> NPPUpdStatusSentDL(int rowId, [FromBody] WarrantyStatusActionReq? req)
        => ToActionResult(await svc.NppUpdStatusSentAsync(rowId, req?.DealerCode, req?.NewStatus, req?.Creator, req?.Note, Actor));

    [HttpPost("{rowId:int}/npp/confirm")]
    public async Task<IActionResult> NPPConfirmDL(int rowId, [FromBody] WarrantyStatusActionReq? req)
        => ToActionResult(await svc.NppConfirmAsync(rowId, req?.Creator, req?.Note, Actor));

    [HttpPost("npp/accept-revert")]
    public async Task<IActionResult> NPPAcceptRevertDL([FromBody] SerROWarrantyReportRqDto? rq)
        => ToActionResult(await svc.NppAcceptRevertAsync(rq, Actor));

    [HttpPost("{rowId:int}/npp/reject")]
    public async Task<IActionResult> NPPRejectDL(int rowId, [FromBody] WarrantyStatusActionReq? req)
        => ToActionResult(await svc.NppRejectAsync(rowId, req?.Creator, req?.Note, Actor));

    [HttpPost("npp/update-attachment-flag-hmc")]
    public async Task<IActionResult> NPPUpdateROAttachmentFlagHMCDL([FromBody] SerROAttachmentBatchRqDto? rq)
        => ToActionResult(await svc.NppUpdateAttachmentFlagHmcAsync(rq));
}

public record WarrantyStatusActionReq(string? DealerCode, string? NewStatus, string? Creator, string? Note);
