using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMSTCustomerTypeController.cs (6 actions) — Loại khách hàng (Ser_MST_CustomerType).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMSTCustomerTypeController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-customer-type")]
[Produces("application/json")]
public class SerMSTCustomerTypeApiController(ISerMstCustomerTypeService svc) : ControllerBase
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
        [FromQuery] int? cusTypeId, [FromQuery] string? dealerCode, [FromQuery] string? cusTypeName, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(cusTypeId, dealerCode, cusTypeName, isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] int? cusTypeId, [FromQuery] string? dealerCode, [FromQuery] string? cusTypeName, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(cusTypeId, ResolveDealerScope(dealerCode), cusTypeName, isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("for-customer-car")]
    public async Task<IActionResult> GetForCustomerCar([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetForCustomerCarAsync(ResolveDealerScope(dealerCode)));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerMstCustomerTypeDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateAsync(rq, Actor));
    }

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerMstCustomerTypeDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.UpdateAsync(rq, Actor));
    }

    [HttpDelete("{cusTypeId:int}")]
    public async Task<IActionResult> Delete(int cusTypeId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteAsync(cusTypeId, ResolveDealerScope(dealerCode), Actor));
}
