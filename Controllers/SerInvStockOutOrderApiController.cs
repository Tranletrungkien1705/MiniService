using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerInvStockOutOrderController.cs (9 actions) — Lệnh xuất kho (Ser_Inv_StockOutOrder).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerInvStockOutOrderController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-inv-stock-out-order")]
[Produces("application/json")]
public class SerInvStockOutOrderApiController(ISerInvStockOutOrderService svc) : ControllerBase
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

    [HttpGet("search-dl")]
    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? stockOutOrderNo, [FromQuery] string? dealerCode, [FromQuery] string? roNo,
        [FromQuery] string? plateNo, [FromQuery] string? cusName, [FromQuery] DateTime? stockOutOrderTimeFrom,
        [FromQuery] DateTime? stockOutOrderTimeTo, [FromQuery] string? status, [FromQuery] string? stockOutType,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(stockOutOrderNo, ResolveDealerScope(dealerCode), roNo, plateNo, cusName, stockOutOrderTimeFrom, stockOutOrderTimeTo, status, stockOutType, ft_PageIndex, ft_PageSize));

    [HttpGet("{stockOutOrderId:int}")]
    [HttpGet("by-id-wh-dl/{stockOutOrderId:int}")]
    public async Task<IActionResult> GetByIdDL(int stockOutOrderId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByIdDLAsync(stockOutOrderId, ResolveDealerScope(dealerCode)));

    [HttpGet("for-stockout-create/{stockOutOrderId:int}")]
    public async Task<IActionResult> GetForStockOutCreateDL(int stockOutOrderId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetForStockOutCreateDLAsync(stockOutOrderId, ResolveDealerScope(dealerCode)));

    [HttpPost("create-dl")]
    public async Task<IActionResult> CreateDL([FromBody] SerInvStockOutOrderDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateDLAsync(rq, scoped, Actor));
    }

    [HttpPut("update-dl")]
    [HttpPost("update-dl")]
    public async Task<IActionResult> UpdateDL([FromBody] SerInvStockOutOrderDto? rq)
    {
        var scoped = ResolveDealerScope(rq?.DealerCode);
        return ToActionResult(await svc.UpdateDLAsync(rq, scoped, Actor));
    }

    [HttpDelete("{stockOutOrderId:int}")]
    public async Task<IActionResult> DeleteDL(int stockOutOrderId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteDLAsync(stockOutOrderId, ResolveDealerScope(dealerCode), Actor));

    [HttpPost("reject-dl/{stockOutOrderId:int}")]
    public async Task<IActionResult> RejectDL(int stockOutOrderId, [FromQuery] string? dealerCode, [FromQuery] string? reason)
        => ToActionResult(await svc.RejectDLAsync(stockOutOrderId, ResolveDealerScope(dealerCode), reason, Actor));
}
