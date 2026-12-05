using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 TSTPartController.cs (Search, SearchHQ, SearchForProductDL) — Tra cứu phụ tùng TST &amp; chi tiết giao hàng phụ tùng.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/TSTPartController.cs
/// </summary>
[ApiController]
[Route("api/v1/tst-part")]
[Produces("application/json")]
public class TSTPartApiController(ITSTPartService svc) : SerWave14ControllerBase
{
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? partCode)
        => ToActionResult(await svc.SearchAsync(partCode, isHq: false));

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? partCode)
        => DenyIfDealer() ?? ToActionResult(await svc.SearchAsync(partCode, isHq: true));

    [HttpGet("search-for-product-dl")]
    public async Task<IActionResult> SearchForProductDL(
        [FromQuery] string? actualReceiptDTimeFrom, [FromQuery] string? actualReceiptDTimeTo,
        [FromQuery] string? if_InvOutNo, [FromQuery] string? orderDLNo, [FromQuery] string? shpNoteNo,
        [FromQuery] string? partCode, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => ToActionResult(await svc.SearchForProductDLAsync(
            actualReceiptDTimeFrom, actualReceiptDTimeTo, if_InvOutNo, orderDLNo, shpNoteNo, partCode,
            ResolveDealerScope(dealerCode), ft_PageIndex, ft_PageSize));
}
