using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerCampaignController.cs (14 actions) — Ser_Campaign + Ser_CamContact.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerCampaignController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-campaign")]
[Produces("application/json")]
public class SerCampaignApiController(ISerCampaignService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? camNo, [FromQuery] string? camName, [FromQuery] string? dealerCode,
        [FromQuery] string? isActive, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(camNo, camName, dealerCode, isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? camNo, [FromQuery] string? camName, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(camNo, camName, dealerCode, "1", ft_PageIndex, ft_PageSize));

    [HttpGet("all-active")]
    [HttpGet("all-active-hq")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? dealerCode)
        => Ok(new { ok = true, errorCode = "0", data = await svc.GetAllActiveAsync(dealerCode) });

    [HttpGet("{camId:int}/dl")]
    [HttpGet("{camId:int}/hq")]
    [HttpGet("{camId:int}")]
    public async Task<IActionResult> GetByCamID(int camId)
        => ToActionResult(await svc.GetByCamIDAsync(camId));

    [HttpGet("dealer-rpt-hq")]
    public async Task<IActionResult> SearchForDealerRptHQ(
        [FromQuery] string? camNo, [FromQuery] string? camName, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchForDealerRptHQAsync(camNo, camName, dealerCode, ft_PageIndex, ft_PageSize));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerCampaignRqDto? rq)
        => ToActionResult(await svc.CreateAsync(rq, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerCampaignRqDto? rq)
        => ToActionResult(await svc.UpdateAsync(rq, Actor));

    [HttpDelete("{camId:int}")]
    public async Task<IActionResult> Delete(int camId)
        => ToActionResult(await svc.DeleteAsync(camId));

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ(
        [FromQuery] string? camNo, [FromQuery] string? camName, [FromQuery] string? dealerCode, [FromQuery] string? isActive)
    {
        var csv = await svc.BuildExportCsvAsync(camNo, camName, dealerCode, isActive);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(),
            "text/csv; charset=utf-8", "Ser_Campaign.csv");
    }

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL(
        [FromQuery] string? camNo, [FromQuery] string? camName, [FromQuery] string? dealerCode)
    {
        var csv = await svc.BuildExportCsvAsync(camNo, camName, dealerCode, "1");
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(),
            "text/csv; charset=utf-8", "Ser_Campaign_DL.csv");
    }

    [HttpGet("{camId:int}/export-customers-dl")]
    [HttpGet("{camId:int}/export-customers-hq")]
    public async Task<IActionResult> ExportCustomers(int camId)
    {
        var csv = await svc.BuildExportCustomerCsvAsync(camId);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(),
            "text/csv; charset=utf-8", $"Ser_CamContact_{camId}.csv");
    }
}
