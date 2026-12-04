using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerAppController.cs (18 actions) — Ser_App, Ser_AppServiceItems &amp; Ser_AppPartItems.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerAppController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-app")]
[Produces("application/json")]
public class SerAppApiController(ISerAppService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("meta")]
    public async Task<IActionResult> GetMeta()
        => Ok(new { ok = true, data = await svc.GetMetaAsync() });

    [HttpGet("search-dl")]
    [HttpGet("search-wh-dl")]
    [HttpGet("search-hq")]
    [HttpGet("search-wh-hq")]
    public async Task<IActionResult> Search(
        [FromQuery] string? appNo, [FromQuery] string? plateNo, [FromQuery] string? cusName,
        [FromQuery] string? appTypeCode, [FromQuery] string? appStatus, [FromQuery] string? cavityId,
        [FromQuery] string? dealerCode, [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(appNo, plateNo, cusName, appTypeCode, appStatus, cavityId, dealerCode, dateFrom, dateTo, ft_PageIndex, ft_PageSize));

    [HttpGet("{appId:int}")]
    [HttpGet("{appId:int}/dl")]
    [HttpGet("{appId:int}/hq")]
    [HttpGet("{appId:int}/wh-dl")]
    [HttpGet("{appId:int}/wh-hq")]
    public async Task<IActionResult> GetByAppId(int appId)
        => ToActionResult(await svc.GetByIdAsync(appId));

    [HttpGet("for-cavity")]
    public async Task<IActionResult> GetForCavityDL([FromQuery] string? cavityId, [FromQuery] DateTime? date)
        => ToActionResult(await svc.GetForCavityAsync(cavityId, date));

    [HttpGet("for-care-72h")]
    public async Task<IActionResult> GetForSerCustomerCare72hDL([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetForCustomerCare72hAsync(dealerCode));

    [HttpPost("create")]
    public async Task<IActionResult> CreateDL([FromBody] SerAppRqDto? rq)
        => ToActionResult(await svc.CreateDLAsync(rq, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> UpdateDL([FromBody] SerAppRqDto? rq)
        => ToActionResult(await svc.UpdateDLAsync(rq, Actor));

    [HttpPost("{appId:int}/confirm")]
    [HttpPost("confirm")]
    public async Task<IActionResult> ConfirmDL(int? appId, [FromQuery] int? id)
        => ToActionResult(await svc.ConfirmDLAsync(appId ?? id ?? 0, Actor));

    [HttpPost("{appId:int}/cancel")]
    [HttpPost("cancel")]
    public async Task<IActionResult> CancelDL(int? appId, [FromQuery] int? id)
        => ToActionResult(await svc.CancelDLAsync(appId ?? id ?? 0, Actor));

    [HttpGet("export-dl")]
    [HttpGet("export-wh-dl")]
    [HttpGet("export-hq")]
    [HttpGet("export-wh-hq")]
    public async Task<IActionResult> Export([FromQuery] string? appNo, [FromQuery] string? plateNo, [FromQuery] string? appStatus, [FromQuery] string? dealerCode)
    {
        var csv = await svc.BuildExportCsvAsync(appNo, plateNo, appStatus, dealerCode);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Ser_App.csv");
    }
}
