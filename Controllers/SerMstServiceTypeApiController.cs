using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMstServiceTypeController.cs (9 actions) — Loại công việc dịch vụ (Ser_Mst_ServiceType).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMstServiceTypeController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-service-type")]
[Produces("application/json")]
public class SerMstServiceTypeApiController(ISerMstServiceTypeService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    private string? ResolveDealerScope(string? queryDealerCode)
    {
        var claimDealer = User?.FindFirst("dealerCode")?.Value ?? Request?.Headers["X-Dealer-Code"].FirstOrDefault();
        return !string.IsNullOrWhiteSpace(claimDealer) && !string.Equals(claimDealer, "HTC", StringComparison.OrdinalIgnoreCase)
            ? claimDealer.Trim()
            : queryDealerCode;
    }

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        409 => Conflict(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? typeId, [FromQuery] string? dealerCode, [FromQuery] string? typeName,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(typeId, dealerCode, typeName, ft_PageIndex, ft_PageSize));

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? typeId, [FromQuery] string? dealerCode, [FromQuery] string? typeName,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(typeId, ResolveDealerScope(dealerCode), typeName, ft_PageIndex, ft_PageSize));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerMstServiceTypeDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateAsync(rq, Actor));
    }

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerMstServiceTypeDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.UpdateAsync(rq, Actor, scoped));
    }

    [HttpDelete("{typeId}")]
    public async Task<IActionResult> Delete(string typeId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteAsync(typeId, ResolveDealerScope(dealerCode)));

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<SerMstServiceTypeDto>? rows)
        => ToActionResult(await svc.ImportAsync(rows, ResolveDealerScope(null), Actor));

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? typeId, [FromQuery] string? dealerCode, [FromQuery] string? typeName)
        => CsvFile(await svc.BuildExportCsvAsync(typeId, dealerCode, typeName), "Ser_Mst_ServiceType_HQ.csv");

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? typeId, [FromQuery] string? dealerCode, [FromQuery] string? typeName)
        => CsvFile(await svc.BuildExportCsvAsync(typeId, ResolveDealerScope(dealerCode), typeName), "Ser_Mst_ServiceType_DL.csv");

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => CsvFile(svc.BuildTemplateCsv(), "Ser_Mst_ServiceType_Template.csv");

    private FileContentResult CsvFile(string csv, string fileName)
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", fileName);
}
