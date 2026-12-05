using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerInvStockOutOrderServiceController.cs (SearchDL, SearchWHDL) — Yêu cầu xuất kho cho dịch vụ (StockOutType = "1").
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerInvStockOutOrderServiceController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-inv-stock-out-order-service")]
[Produces("application/json")]
public class SerInvStockOutOrderServiceApiController(ISerInvStockOutOrderServiceService svc) : SerWave14ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? stockOutOrderNo, [FromQuery] string? cusName,
        [FromQuery] DateTime? stockOutOrderTimeFrom, [FromQuery] DateTime? stockOutOrderTimeTo,
        [FromQuery] string? flagPending, [FromQuery] string? flagAccept, [FromQuery] string? flagRejected, [FromQuery] string? flagFinish,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(ResolveDealerScope(dealerCode), stockOutOrderNo, cusName, stockOutOrderTimeFrom, stockOutOrderTimeTo,
            flagPending, flagAccept, flagRejected, flagFinish, isWh: false, ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL(
        [FromQuery] string? dealerCode, [FromQuery] string? stockOutOrderNo, [FromQuery] string? cusName,
        [FromQuery] DateTime? stockOutOrderTimeFrom, [FromQuery] DateTime? stockOutOrderTimeTo,
        [FromQuery] string? flagPending, [FromQuery] string? flagAccept, [FromQuery] string? flagRejected, [FromQuery] string? flagFinish,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(ResolveDealerScope(dealerCode), stockOutOrderNo, cusName, stockOutOrderTimeFrom, stockOutOrderTimeTo,
            flagPending, flagAccept, flagRejected, flagFinish, isWh: true, ft_PageIndex, ft_PageSize));
}
