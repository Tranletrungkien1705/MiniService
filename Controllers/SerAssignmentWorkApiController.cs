using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerAssignmentWorkController.cs (3 actions + SearchDL) — Phân công công việc KTV (Ser_AssignmentWork).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerAssignmentWorkController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-assignment-work")]
[Produces("application/json")]
public class SerAssignmentWorkApiController(ISerAssignmentWorkService svc) : ControllerBase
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
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? roNo, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(roNo, plateNo, frameNo, ResolveDealerScope(dealerCode), ft_PageIndex, ft_PageSize));

    [HttpGet("by-ro-dl/{roId:int}")]
    public async Task<IActionResult> GetByROIDDL(int roId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByROIDDLAsync(roId, ResolveDealerScope(dealerCode)));

    [HttpPost("create-dl")]
    public async Task<IActionResult> CreateDL([FromBody] SerAssignmentWorkDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateDLAsync(rq, scoped, Actor));
    }

    [HttpPut("update-dl")]
    [HttpPost("update-dl")]
    public async Task<IActionResult> UpdateDL([FromBody] SerAssignmentWorkDto? rq)
    {
        var scoped = ResolveDealerScope(rq?.DealerCode);
        return ToActionResult(await svc.UpdateDLAsync(rq, scoped, Actor));
    }
}
