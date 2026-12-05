using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerCustomerGroupController.cs (8 actions) — Nhóm khách hàng / Khách đoàn (Ser_CustomerGroup).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerCustomerGroupController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-customer-group")]
[Produces("application/json")]
public class SerCustomerGroupApiController(ISerCustomerGroupService svc) : ControllerBase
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
        [FromQuery] string? groupNo, [FromQuery] string? groupName, [FromQuery] string? address, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền truy cập endpoint HQ." });
        return Ok(await svc.SearchHQAsync(groupNo, groupName, address, dealerCode, ft_PageIndex, ft_PageSize));
    }

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? groupNo, [FromQuery] string? groupName, [FromQuery] string? address, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(groupNo, groupName, address, ResolveDealerScope(dealerCode), ft_PageIndex, ft_PageSize));

    [HttpGet("by-code/{groupNo?}")]
    public async Task<IActionResult> GetByCustomerGroupNo(string? groupNo, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByCustomerGroupNoAsync(groupNo, ResolveDealerScope(dealerCode)));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerCustomerGroupDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateAsync(rq, scoped, Actor));
    }

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerCustomerGroupDto? rq)
    {
        var scoped = ResolveDealerScope(rq?.DealerCode);
        return ToActionResult(await svc.UpdateAsync(rq, scoped, Actor));
    }

    [HttpDelete("{groupNo}")]
    public async Task<IActionResult> Delete(string groupNo, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteAsync(groupNo, ResolveDealerScope(dealerCode), Actor));

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? groupNo, [FromQuery] string? groupName, [FromQuery] string? address, [FromQuery] string? dealerCode)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền truy cập endpoint HQ." });
        return File(await svc.ExportCsvAsync(groupNo, groupName, address, dealerCode, dealerExact: false), "text/csv; charset=utf-8", "Ser_CustomerGroup_HQ.csv");
    }

    [HttpGet("export")]
    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? groupNo, [FromQuery] string? groupName, [FromQuery] string? address, [FromQuery] string? dealerCode)
        => File(await svc.ExportCsvAsync(groupNo, groupName, address, ResolveDealerScope(dealerCode), dealerExact: true), "text/csv; charset=utf-8", "Ser_CustomerGroup_DL.csv");
}
