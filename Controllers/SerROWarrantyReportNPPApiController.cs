using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerROWarrantyReportNPPController.cs (17 actions) — Luồng duyệt &amp; gửi HMC phía NPP/HTC.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerROWarrantyReportNPPController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-ro-warranty-report-npp")]
[Produces("application/json")]
public class SerROWarrantyReportNPPApiController(ISerROWarrantyReportNPPService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => StatusCode(r.HttpStatus, new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-hq")]
    [HttpGet("search-wh-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? rowNo, [FromQuery] string? htcRowNo,
        [FromQuery] string? frameNo, [FromQuery] string? plateNo,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] DateTime? approvedDateFrom, [FromQuery] DateTime? approvedDateTo,
        [FromQuery] string? rowTypeCode, [FromQuery] string? rowTypeDtlCode,
        [FromQuery] string? warrantyStatus, [FromQuery] string? hmcApiStatus,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(dealerCode, rowNo, htcRowNo, frameNo, plateNo,
            createdDateFrom, createdDateTo, approvedDateFrom, approvedDateTo,
            rowTypeCode, rowTypeDtlCode, warrantyStatus, hmcApiStatus, ft_PageIndex, ft_PageSize));

    [HttpGet("{rowId:int}/hq")]
    [HttpGet("{rowId:int}/wh-hq")]
    public async Task<IActionResult> GetByROWIDHQ(int rowId) => ToActionResult(await svc.GetByROWIDHQAsync(rowId));

    [HttpPost("appr-auto-hq")]
    public async Task<IActionResult> ApprAutoHQ([FromBody] SerROWarrantyNppApprAutoRqDto? rq)
        => ToActionResult(await svc.ApprAutoHQAsync(rq, Actor));

    [HttpPost("send-hmc-hq")]
    public async Task<IActionResult> SendHMCHQ([FromBody] SerROWarrantyNppActionDto? rq)
        => ToActionResult(await svc.SendHMCHQAsync(rq, Actor));

    [HttpPost("upd-status-sent-hq")]
    public async Task<IActionResult> UpdStatusSentHQ([FromBody] SerROWarrantyNppActionDto? rq)
        => ToActionResult(await svc.UpdStatusSentHQAsync(rq, Actor));

    [HttpPost("confirm-hq")]
    public async Task<IActionResult> ConfirmHQ([FromBody] SerROWarrantyNppActionDto? rq)
        => ToActionResult(await svc.ConfirmHQAsync(rq, Actor));

    [HttpPost("accept-hq")]
    public async Task<IActionResult> AcceptHQ([FromBody] SerROWarrantyNppActionDto? rq)
        => ToActionResult(await svc.AcceptHQAsync(rq, Actor));

    [HttpPost("revert-hq")]
    public async Task<IActionResult> RevertHQ([FromBody] SerROWarrantyNppActionDto? rq)
        => ToActionResult(await svc.RevertHQAsync(rq, Actor));

    [HttpPost("reject-hq")]
    public async Task<IActionResult> RejectHQ([FromBody] SerROWarrantyNppActionDto? rq)
        => ToActionResult(await svc.RejectHQAsync(rq, Actor));

    [HttpPost("update-attachment-flag-hmc-hq")]
    public async Task<IActionResult> UpdateROAttachmentFlagHMCHQ([FromBody] SerROAttachmentBatchRqDto? rq)
        => ToActionResult(await svc.UpdateROAttachmentFlagHMCHQAsync(rq));

    [HttpGet("export-hq")]
    [HttpGet("export-wh-hq")]
    public async Task<IActionResult> ExportHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? rowNo, [FromQuery] string? htcRowNo,
        [FromQuery] string? frameNo, [FromQuery] string? plateNo,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] DateTime? approvedDateFrom, [FromQuery] DateTime? approvedDateTo,
        [FromQuery] string? rowTypeCode, [FromQuery] string? rowTypeDtlCode,
        [FromQuery] string? warrantyStatus, [FromQuery] string? hmcApiStatus)
    {
        var csv = await svc.BuildExportCsvAsync(dealerCode, rowNo, htcRowNo, frameNo, plateNo,
            createdDateFrom, createdDateTo, approvedDateFrom, approvedDateTo,
            rowTypeCode, rowTypeDtlCode, warrantyStatus, hmcApiStatus);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(),
            "text/csv; charset=utf-8", "Ser_ROWarrantyReport_NPP_HQ.csv");
    }

    [HttpGet("{rowId:int}/print-hq")]
    public async Task<IActionResult> PrintHQ(int rowId)
        => ToActionResult(await svc.BuildPrintHQAsync(rowId, "Ser_ROWarrantyReport_HQ"));

    [HttpGet("{rowId:int}/print-wh-hq")]
    public async Task<IActionResult> PrintWHHQ(int rowId)
        => ToActionResult(await svc.BuildPrintHQAsync(rowId, "Ser_ROWarrantyReport_WHHQ"));
}
