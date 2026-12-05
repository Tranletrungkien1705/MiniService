using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 MstDeliveryLocationController.cs (9 actions) — Danh mục Địa điểm giao nhận (Mst_DeliveryLocation).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/MstDeliveryLocationController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-delivery-location")]
[Produces("application/json")]
public class MstDeliveryLocationApiController(IMstDeliveryLocationService svc) : ControllerBase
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
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? deliveryLocationCode, [FromQuery] string? dealerCode, [FromQuery] string? deliveryLocationName, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(deliveryLocationCode, dealerCode, deliveryLocationName, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? deliveryLocationCode, [FromQuery] string? dealerCode, [FromQuery] string? deliveryLocationName, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(deliveryLocationCode, ResolveDealerScope(dealerCode), deliveryLocationName, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetAllActiveAsync(ResolveDealerScope(dealerCode)));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] MstDeliveryLocationDto? rq)
        => ToActionResult(await svc.CreateAsync(rq, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] MstDeliveryLocationDto? rq, [FromQuery] string? colsUpd = null)
        => ToActionResult(await svc.UpdateAsync(rq, colsUpd, Actor));

    [HttpDelete("delete")]
    public async Task<IActionResult> Delete([FromQuery] string? deliveryLocationCode, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteAsync(deliveryLocationCode, ResolveDealerScope(dealerCode)));

    [HttpPost("import")]
    public async Task<IActionResult> ImportExcel([FromBody] List<MstDeliveryLocationDto>? rows)
        => ToActionResult(await svc.ImportExcelAsync(rows, Actor));

    [HttpGet("export")]
    public async Task<IActionResult> ExportExcel(
        [FromQuery] string? deliveryLocationCode, [FromQuery] string? dealerCode, [FromQuery] string? deliveryLocationName, [FromQuery] string? flagActive)
        => CsvFile(await svc.BuildExportCsvAsync(deliveryLocationCode, dealerCode, deliveryLocationName, flagActive), "Mst_DeliveryLocation.csv");

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => CsvFile(svc.BuildTemplateCsv(), "Mst_DeliveryLocation_Template.csv");

    private FileContentResult CsvFile(string csv, string fileName)
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", fileName);
}
