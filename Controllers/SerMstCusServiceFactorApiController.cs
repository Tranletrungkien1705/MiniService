using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMstCusServiceFactorController.cs (3 actions) — Hệ số dịch vụ theo loại khách hàng (Ser_Mst_CusServiceFactor).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMstCusServiceFactorController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-cus-service-factor")]
[Produces("application/json")]
public class SerMstCusServiceFactorApiController(ISerMstCusServiceFactorService svc) : ControllerBase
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

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] int? serId, [FromQuery] string? dealerCode, [FromQuery] int? cusTypeId, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 20)
    {
        var r = await svc.SearchHQAsync(serId, dealerCode, cusTypeId, isActive, ft_PageIndex, ft_PageSize);
        return r.HttpStatus == 200 ? Ok(r.Data) : ToActionResult(r);
    }

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] int? serId, [FromQuery] string? dealerCode, [FromQuery] int? cusTypeId, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 20)
    {
        var r = await svc.SearchDLAsync(serId, ResolveDealerScope(dealerCode) ?? "VNN054", cusTypeId, isActive, ft_PageIndex, ft_PageSize);
        return r.HttpStatus == 200 ? Ok(r.Data) : ToActionResult(r);
    }

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerMstCusServiceFactorUpdateRequest? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.UpdateAsync(rq, Actor));
    }
}
