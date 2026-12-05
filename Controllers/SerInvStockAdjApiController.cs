using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerInvStockAdjController.cs (8 actions) — Điều chỉnh tồn kho (Ser_Inv_StockAdj).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerInvStockAdjController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-inv-stock-adj")]
[Produces("application/json")]
public class SerInvStockAdjApiController(ISerInvStockAdjService svc) : ControllerBase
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
        [FromQuery] string? stockAdjNo, [FromQuery] string? dealerCode, [FromQuery] string? status,
        [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(stockAdjNo, ResolveDealerScope(dealerCode), status, fromDate, toDate, ft_PageIndex, ft_PageSize));

    [HttpGet("{stockAdjId:int}")]
    [HttpGet("by-id-wh-dl/{stockAdjId:int}")]
    public async Task<IActionResult> GetByIdDL(int stockAdjId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByIdDLAsync(stockAdjId, ResolveDealerScope(dealerCode)));

    [HttpPost("create-dl")]
    public async Task<IActionResult> CreateDL([FromBody] SerInvStockAdjDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateDLAsync(rq, scoped, Actor));
    }

    [HttpPut("update-dl")]
    [HttpPost("update-dl")]
    public async Task<IActionResult> UpdateDL([FromBody] SerInvStockAdjDto? rq)
    {
        var scoped = ResolveDealerScope(rq?.DealerCode);
        return ToActionResult(await svc.UpdateDLAsync(rq, scoped, Actor));
    }

    [HttpPost("finish-dl")]
    public async Task<IActionResult> FinishDL([FromBody] SerInvStockAdjDto? rq)
    {
        var scoped = ResolveDealerScope(rq?.DealerCode);
        return ToActionResult(await svc.FinishDLAsync(rq, scoped, Actor));
    }

    [HttpDelete("{stockAdjId:int}")]
    public async Task<IActionResult> DeleteDL(int stockAdjId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteDLAsync(stockAdjId, ResolveDealerScope(dealerCode), Actor));
}
