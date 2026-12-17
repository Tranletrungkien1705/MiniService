using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerPartOOController.cs (10 actions) — Phụ tùng nợ khách hàng (Ser_Part_OO).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerPartOOController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/ser-part-oo")]
[Produces("application/json")]
public class SerPartOOApiController(ISerPartOOService svc) : SerWave14ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? plateNo, [FromQuery] string? cvdv,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(ResolveDealerScope(dealerCode), partCode, plateNo, cvdv, isWarehouse: false, ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL(
        [FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? plateNo, [FromQuery] string? cvdv,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(ResolveDealerScope(dealerCode), partCode, plateNo, cvdv, isWarehouse: true, ft_PageIndex, ft_PageSize));

    [HttpGet("by-key-dl")]
    public async Task<IActionResult> GetByKeyDL([FromQuery] string? dealerCode, [FromQuery] string? ooPlateNo, [FromQuery] string? partCode)
        => ToActionResult(await svc.GetByKeyAsync(ResolveDealerScope(dealerCode), ooPlateNo, partCode));

    [HttpGet("by-key-wh-dl")]
    public async Task<IActionResult> GetByKeyWHDL([FromQuery] string? dealerCode, [FromQuery] string? ooPlateNo, [FromQuery] string? partCode)
        => ToActionResult(await svc.GetByKeyAsync(ResolveDealerScope(dealerCode), ooPlateNo, partCode));

    [HttpPost("create-dl")]
    public async Task<IActionResult> CreateDL([FromBody] SerPartOODto? rq)
        => ToActionResult(await svc.CreateDLAsync(rq, ResolveDealerScope(), Actor));

    [HttpPut("update-dl")]
    [HttpPost("update-dl")]
    public async Task<IActionResult> UpdateDL([FromBody] SerPartOODto? rq)
        => ToActionResult(await svc.UpdateDLAsync(rq, ResolveDealerScope(), Actor));

    [HttpPost("import-dl")]
    public async Task<IActionResult> ImportDL([FromBody] List<SerPartOODto>? rows)
        => ToActionResult(await svc.ImportDLAsync(rows, ResolveDealerScope(), Actor));

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? plateNo, [FromQuery] string? cvdv)
        => File(await svc.ExportCsvAsync(ResolveDealerScope(dealerCode), partCode, plateNo, cvdv, isWarehouse: false), "text/csv; charset=utf-8", "Ser_Part_OO_DL.csv");

    [HttpGet("export-wh-dl")]
    public async Task<IActionResult> ExportWHDL([FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? plateNo, [FromQuery] string? cvdv)
        => File(await svc.ExportCsvAsync(ResolveDealerScope(dealerCode), partCode, plateNo, cvdv, isWarehouse: true), "text/csv; charset=utf-8", "Ser_Part_OO_WHDL.csv");

    [HttpGet("export-tpl")]
    public IActionResult ExportTpl()
        => File(svc.ExportTemplateCsv(), "text/csv; charset=utf-8", "Ser_Part_OO_Template.csv");
}
