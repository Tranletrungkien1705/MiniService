using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMSTServiceController.cs (13 actions) — Ser_MST_Service (21 cột) + Ser_Mst_ServiceType.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMSTServiceController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-service")]
[Produces("application/json")]
public class SerMstServiceApiController(ISerMstServiceService svc) : ControllerBase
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

    [HttpGet("search-hq")]
    [HttpGet("search-dl")]
    public async Task<IActionResult> Search(
        [FromQuery] string? serCode, [FromQuery] string? serName, [FromQuery] string? dealerCode,
        [FromQuery] string? roType, [FromQuery] string? isActive, [FromQuery] string? flagWarranty,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(serCode, serName, dealerCode, roType, isActive, flagWarranty, ft_PageIndex, ft_PageSize));

    [HttpGet("search-common-dl")]
    public async Task<IActionResult> SearchForCommonDL(
        [FromQuery] string? serCode, [FromQuery] string? serName, [FromQuery] string? roType,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(serCode, serName, "HTC", roType, "1", null, ft_PageIndex, ft_PageSize));

    [HttpGet("all-active")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? dealerCode)
        => Ok(new { ok = true, errorCode = "0", data = await svc.GetAllActiveAsync(dealerCode) });

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerMstServiceDto? dto)
        => ToActionResult(await svc.CreateAsync(dto, Actor, false));

    [HttpPost("create-common-dl")]
    public async Task<IActionResult> CreateForCommonDL([FromBody] SerMstServiceDto? dto)
        => ToActionResult(await svc.CreateAsync(dto, Actor, true));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerMstServiceDto? dto)
        => ToActionResult(await svc.UpdateAsync(dto, Actor, false));

    [HttpPut("update-common-dl")]
    [HttpPost("update-common-dl")]
    public async Task<IActionResult> UpdateForCommonDL([FromBody] SerMstServiceDto? dto)
        => ToActionResult(await svc.UpdateAsync(dto, Actor, true));

    [HttpDelete("{serId}")]
    public async Task<IActionResult> Delete(string serId)
        => ToActionResult(await svc.DeleteAsync(serId));

    [HttpGet("export-hq")]
    [HttpGet("export-dl")]
    public async Task<IActionResult> Export(
        [FromQuery] string? serCode, [FromQuery] string? serName, [FromQuery] string? dealerCode,
        [FromQuery] string? roType, [FromQuery] string? isActive)
    {
        var csv = await svc.BuildExportCsvAsync(serCode, serName, dealerCode, roType, isActive);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(),
            "text/csv; charset=utf-8", "Ser_MST_Service.csv");
    }

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(svc.BuildTemplateCsv())).ToArray(),
            "text/csv; charset=utf-8", "Ser_MST_Service_Template.csv");

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<SerMstServiceDto>? rows)
        => ToActionResult(await svc.ImportAsync(rows, Actor));
}
