using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMstPartSPController.cs (5 actions) — Phụ tùng chậm luân chuyển đề xuất chia sẻ (Ser_Mst_Part_SP).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMstPartSPController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/ser-mst-part-sp")]
[Produces("application/json")]
public class SerMstPartSPApiController(ISerMstPartSPService svc) : SerWave14ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? vieName, [FromQuery] int? notRotateFrom, [FromQuery] int? notRotateTo = null,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(ResolveDealerScope(dealerCode), partCode, vieName, notRotateFrom, isWarehouse: false, ft_PageIndex, ft_PageSize, notRotateTo));

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL(
        [FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? vieName, [FromQuery] int? notRotateFrom, [FromQuery] int? notRotateTo = null,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(ResolveDealerScope(dealerCode), partCode, vieName, notRotateFrom, isWarehouse: true, ft_PageIndex, ft_PageSize, notRotateTo));

    [HttpPost("create-dl")]
    public async Task<IActionResult> CreateDL([FromBody] SerMstPartSPCreateDto? rq)
        => ToActionResult(await svc.CreateDLAsync(rq, ResolveDealerScope(), Actor));

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? vieName, [FromQuery] int? notRotateFrom)
        => File(await svc.ExportCsvAsync(ResolveDealerScope(dealerCode), partCode, vieName, notRotateFrom, isWarehouse: false), "text/csv; charset=utf-8", "Ser_Mst_Part_SP_DL.csv");

    [HttpGet("export-wh-dl")]
    public async Task<IActionResult> ExportWHDL([FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? vieName, [FromQuery] int? notRotateFrom)
        => File(await svc.ExportCsvAsync(ResolveDealerScope(dealerCode), partCode, vieName, notRotateFrom, isWarehouse: true), "text/csv; charset=utf-8", "Ser_Mst_Part_SP_WHDL.csv");
}
