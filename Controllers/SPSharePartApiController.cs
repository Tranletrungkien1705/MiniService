using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SPSharePartController.cs (5 actions) — Chia sẻ phụ tùng giữa các đại lý (SP_SharePart_Detail).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SPSharePartController.cs
/// </summary>
[ApiController]
[Route("api/v1/sp-share-part")]
[Produces("application/json")]
public class SPSharePartApiController(ISPSharePartService svc) : SerWave14ControllerBase
{
    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? partCode, [FromQuery] string? partName, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 20)
        => Ok(await svc.SearchAsync(partCode, partName, dealerCode, isWarehouse: false, ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh")]
    public async Task<IActionResult> SearchWH(
        [FromQuery] string? partCode, [FromQuery] string? partName, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 20)
        => Ok(await svc.SearchAsync(partCode, partName, dealerCode, isWarehouse: true, ft_PageIndex, ft_PageSize));

    [HttpGet("get-dealer")]
    public async Task<IActionResult> GetDealer()
        => Ok(new { ok = true, data = await svc.GetDealerAsync() });

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] string? partCode, [FromQuery] string? partName, [FromQuery] string? dealerCode)
        => File(await svc.ExportCsvAsync(partCode, partName, dealerCode, isWarehouse: false), "text/csv; charset=utf-8", "SP_SharePart_Detail.csv");

    [HttpGet("export-wh")]
    public async Task<IActionResult> ExportWH([FromQuery] string? partCode, [FromQuery] string? partName, [FromQuery] string? dealerCode)
        => File(await svc.ExportCsvAsync(partCode, partName, dealerCode, isWarehouse: true), "text/csv; charset=utf-8", "SP_SharePart_Detail_WH.csv");
}
