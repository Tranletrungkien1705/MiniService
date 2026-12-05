using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerInvStockOutOrderStockOutController.cs (GetByROIDDL) — Liên kết lệnh xuất kho và phiếu xuất kho.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerInvStockOutOrderStockOutController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-inv-stock-out-order-stock-out")]
[Produces("application/json")]
public class SerInvStockOutOrderStockOutApiController(ISerInvStockOutOrderStockOutService svc) : SerWave14ControllerBase
{
    [HttpGet("by-roid-dl")]
    public async Task<IActionResult> GetByROIDDL([FromQuery] int? roId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByROIDDLAsync(roId, ResolveDealerScope(dealerCode)));
}
