using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerInvStockBalanceController.cs (GetByPartID, GetStockBalance) + Search/CRUD/Export XLSX &amp; PDF.
/// </summary>
[ApiController]
[Route("api/v1/ser-inv-stock-balance")]
[Produces("application/json")]
public class SerInvStockBalanceApiController(ISerInvStockBalanceService svc, IServiceExportService exportSvc) : SerWave14ControllerBase
{
    [HttpGet("by-part-id")]
    public async Task<IActionResult> GetByPartID([FromQuery] string? partId, [FromQuery] string? dealerCode, [FromQuery] string? locationId)
        => ToActionResult(await svc.GetByPartIdAsync(partId, ResolveDealerScope(dealerCode), locationId));

    [HttpGet("get-stock-balance")]
    public async Task<IActionResult> GetStockBalance([FromQuery] string? partId, [FromQuery] string? dealerCode, [FromQuery] string? locationId)
        => ToActionResult(await svc.GetStockBalanceAsync(partId, ResolveDealerScope(dealerCode), locationId));

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? locationCode, [FromQuery] string? keyword,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 15)
        => ToActionResult(await svc.SearchDLAsync(ResolveDealerScope(dealerCode), partCode, locationCode, keyword, ft_PageIndex, ft_PageSize));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerInvStockBalanceUpsertDto? rq)
        => ToActionResult(await svc.UpsertAsync(rq, ResolveDealerScope(rq?.DealerCode), Actor, isCreate: true));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerInvStockBalanceUpsertDto? rq)
        => ToActionResult(await svc.UpsertAsync(rq, ResolveDealerScope(rq?.DealerCode), Actor, isCreate: false));

    [HttpDelete("{partId:int}")]
    public async Task<IActionResult> Delete(int partId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteAsync(partId, ResolveDealerScope(dealerCode), Actor));

    [HttpGet("export-xlsx")]
    public async Task<IActionResult> ExportXlsx([FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? locationCode, [FromQuery] string? keyword)
    {
        var bytes = await svc.ExportXlsxAsync(exportSvc, ResolveDealerScope(dealerCode), partCode, locationCode, keyword);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"StockBalance_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }

    [HttpGet("export-pdf")]
    public async Task<IActionResult> ExportPdf([FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? locationCode, [FromQuery] string? keyword)
    {
        var bytes = await svc.ExportPdfAsync(exportSvc, ResolveDealerScope(dealerCode), partCode, locationCode, keyword);
        return File(bytes, "application/pdf", $"StockBalance_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
    }
}
