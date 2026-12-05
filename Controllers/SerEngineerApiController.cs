using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerEngineerController.cs (12 actions) — Cố vấn dịch vụ / Kỹ thuật viên xưởng (Ser_Engineer).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerEngineerController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-engineer")]
[Produces("application/json")]
public class SerEngineerApiController(ISerEngineerService svc) : ControllerBase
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
        [FromQuery] int? engineerId, [FromQuery] int? groupRId, [FromQuery] string? dealerCode,
        [FromQuery] string? engineerNo, [FromQuery] string? engineerName, [FromQuery] string? isActive, [FromQuery] string? isEngineer,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(engineerId, groupRId, dealerCode, engineerNo, engineerName, isActive, isEngineer, ft_PageIndex, ft_PageSize));

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] int? engineerId, [FromQuery] int? groupRId, [FromQuery] string? dealerCode,
        [FromQuery] string? engineerNo, [FromQuery] string? engineerName, [FromQuery] string? isActive, [FromQuery] string? isEngineer,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(engineerId, groupRId, ResolveDealerScope(dealerCode), engineerNo, engineerName, isActive, isEngineer, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetAllActiveAsync(ResolveDealerScope(dealerCode)));

    [HttpGet("by-no-hq/{engineerNo}")]
    public async Task<IActionResult> GetByEngineerNoHQ(string engineerNo, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByEngineerNoHQAsync(engineerNo, dealerCode));

    [HttpGet("by-no-dl/{engineerNo}")]
    public async Task<IActionResult> GetByEngineerNoDL(string engineerNo, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByEngineerNoDLAsync(engineerNo, ResolveDealerScope(dealerCode)));

    [HttpGet("for-assignment-dl")]
    public async Task<IActionResult> GetForSerAssignmentWorkDL([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetForSerAssignmentWorkDLAsync(ResolveDealerScope(dealerCode)));

    [HttpGet("status-hq")]
    public async Task<IActionResult> GetByStatusHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? engineerNo, [FromQuery] string? engineerName,
        [FromQuery] string? isEngineer, [FromQuery] string? isActive, [FromQuery] string? status,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.GetByStatusHQAsync(dealerCode, engineerNo, engineerName, isEngineer, isActive, ft_PageIndex, ft_PageSize, status));

    [HttpGet("status-dl")]
    public async Task<IActionResult> GetByStatusDL(
        [FromQuery] string? dealerCode, [FromQuery] string? engineerNo, [FromQuery] string? engineerName,
        [FromQuery] string? isEngineer, [FromQuery] string? isActive, [FromQuery] string? status,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.GetByStatusDLAsync(ResolveDealerScope(dealerCode), engineerNo, engineerName, isEngineer, isActive, ft_PageIndex, ft_PageSize, status));

    [HttpGet("for-app-dl")]
    public async Task<IActionResult> GetForSerAppDL([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetForSerAppDLAsync(ResolveDealerScope(dealerCode)));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerEngineerDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateAsync(rq, Actor));
    }

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerEngineerDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.UpdateAsync(rq, Actor, scoped));
    }

    [HttpDelete("{engineerId:int}")]
    public async Task<IActionResult> Delete(int engineerId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteAsync(engineerId, ResolveDealerScope(dealerCode), Actor));
}
