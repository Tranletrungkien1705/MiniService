using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMstLocationController.cs (11 actions) — Vị trí lưu kho phụ tùng (Ser_Mst_Location).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMstLocationController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-location")]
[Produces("application/json")]
public class SerMstLocationApiController(ISerMstLocationService svc) : ControllerBase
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
        [FromQuery] int? locationId, [FromQuery] string? locationCode, [FromQuery] string? dealerCode,
        [FromQuery] string? locationName, [FromQuery] string? locationType, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(locationId, locationCode, dealerCode, locationName, locationType, isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] int? locationId, [FromQuery] string? locationCode, [FromQuery] string? dealerCode,
        [FromQuery] string? locationName, [FromQuery] string? locationType, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(locationId, locationCode, ResolveDealerScope(dealerCode), locationName, locationType, isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetAllActiveAsync(ResolveDealerScope(dealerCode)));

    [HttpGet("all")]
    public async Task<IActionResult> GetAll([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetAllAsync(ResolveDealerScope(dealerCode)));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerMstLocationDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateAsync(rq, Actor));
    }

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerMstLocationDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.UpdateAsync(rq, Actor));
    }

    [HttpDelete("{locationId:int}")]
    public async Task<IActionResult> Delete(int locationId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteAsync(locationId, ResolveDealerScope(dealerCode), Actor));

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<SerMstLocationDto>? rows)
        => ToActionResult(await svc.ImportAsync(rows, ResolveDealerScope(null), Actor));

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ(
        [FromQuery] string? locationCode, [FromQuery] string? dealerCode,
        [FromQuery] string? locationName, [FromQuery] string? locationType, [FromQuery] string? isActive)
        => CsvFile(await svc.BuildExportCsvAsync(locationCode, dealerCode, locationName, locationType, isActive), "Ser_Mst_Location_HQ.csv");

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL(
        [FromQuery] string? locationCode, [FromQuery] string? dealerCode,
        [FromQuery] string? locationName, [FromQuery] string? locationType, [FromQuery] string? isActive)
        => CsvFile(await svc.BuildExportCsvAsync(locationCode, ResolveDealerScope(dealerCode), locationName, locationType, isActive), "Ser_Mst_Location_DL.csv");

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => CsvFile(svc.BuildTemplateCsv(), "Ser_Mst_Location_Template.csv");

    private FileContentResult CsvFile(string csv, string fileName)
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", fileName);
}
