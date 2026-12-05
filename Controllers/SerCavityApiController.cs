using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerCavityController.cs (12 actions) — Khoang sửa chữa xưởng (Ser_Cavity).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerCavityController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-cavity")]
[Produces("application/json")]
public class SerCavityApiController(ISerCavityService svc) : ControllerBase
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
        [FromQuery] string? cavityNo, [FromQuery] string? cavityName, [FromQuery] string? cavityType,
        [FromQuery] string? dealerCode, [FromQuery] string? isActive, [FromQuery] string? statusUse,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(cavityNo, cavityName, cavityType, dealerCode, isActive, statusUse, ft_PageIndex, ft_PageSize));

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? cavityNo, [FromQuery] string? cavityName, [FromQuery] string? cavityType,
        [FromQuery] string? dealerCode, [FromQuery] string? isActive, [FromQuery] string? statusUse,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(cavityNo, cavityName, cavityType, ResolveDealerScope(dealerCode), isActive, statusUse, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetAllActiveAsync(ResolveDealerScope(dealerCode)));

    [HttpGet("by-no-hq/{cavityNo}")]
    public async Task<IActionResult> GetByCavityNoHQ(string cavityNo, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByCavityNoHQAsync(cavityNo, dealerCode));

    [HttpGet("by-no-dl/{cavityNo}")]
    public async Task<IActionResult> GetByCavityNoDL(string cavityNo, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByCavityNoDLAsync(cavityNo, ResolveDealerScope(dealerCode)));

    [HttpGet("status-hq")]
    public async Task<IActionResult> GetCavityStatusHQ(
        [FromQuery] string? cavityNo, [FromQuery] string? cavityName, [FromQuery] string? cavityType,
        [FromQuery] string? dealerCode, [FromQuery] string? status, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.GetCavityStatusHQAsync(cavityNo, cavityName, cavityType, dealerCode, status, ft_PageIndex, ft_PageSize, isActive));

    [HttpGet("status-dl")]
    public async Task<IActionResult> GetCavityStatusDL(
        [FromQuery] string? cavityNo, [FromQuery] string? cavityName, [FromQuery] string? cavityType,
        [FromQuery] string? dealerCode, [FromQuery] string? status, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.GetCavityStatusDLAsync(cavityNo, cavityName, cavityType, ResolveDealerScope(dealerCode), status, ft_PageIndex, ft_PageSize, isActive));

    [HttpGet("for-assignment-dl")]
    public async Task<IActionResult> GetForSerAssignmentWorkDL([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetForSerAssignmentWorkDLAsync(ResolveDealerScope(dealerCode)));

    [HttpGet("for-app")]
    public async Task<IActionResult> GetForSerApp([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetForSerAppAsync(ResolveDealerScope(dealerCode)));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerCavityDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateAsync(rq, Actor));
    }

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerCavityDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.UpdateAsync(rq, Actor, scoped));
    }

    [HttpDelete("{cavityId:int}")]
    public async Task<IActionResult> Delete(int cavityId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteAsync(cavityId, ResolveDealerScope(dealerCode), Actor));
}
