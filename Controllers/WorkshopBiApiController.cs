using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class WorkshopBiApiController(IWorkshopBiService biSvc) : ControllerBase
{
    [HttpGet("reports/workshop-bi")]
    public async Task<IActionResult> GetWorkshopBi([FromQuery] string? dealerCode = null, CancellationToken ct = default)
        => Ok(new { ok = true, data = await biSvc.GetBiReportAsync(dealerCode, ct) });

    [HttpGet("ser-ro/{roId:int}/workflow-timeline")]
    public async Task<IActionResult> GetRoWorkflowTimeline(int roId, CancellationToken ct = default)
    {
        var data = await biSvc.GetRoWorkflowTimelineAsync(roId, ct);
        return data == null ? NotFound(new { ok = false, error = $"Không tìm thấy RO #{roId}." }) : Ok(new { ok = true, data });
    }
}
