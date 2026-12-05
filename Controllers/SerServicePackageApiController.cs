using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerServicePackageController.cs (9 actions) — Gói dịch vụ (Ser_ServicePackage).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerServicePackageController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-service-package")]
[Produces("application/json")]
public class SerServicePackageApiController(ISerServicePackageService svc) : ControllerBase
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
        [FromQuery] string? servicePackageNo, [FromQuery] string? servicePackageName, [FromQuery] string? dealerCode, [FromQuery] string? isPublicFlag,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền truy cập endpoint HQ." });
        return Ok(await svc.SearchHQAsync(servicePackageNo, servicePackageName, dealerCode, isPublicFlag, ft_PageIndex, ft_PageSize));
    }

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? servicePackageNo, [FromQuery] string? servicePackageName, [FromQuery] string? dealerCode, [FromQuery] string? isPublicFlag,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(servicePackageNo, servicePackageName, ResolveDealerScope(dealerCode), isPublicFlag, ft_PageIndex, ft_PageSize));

    [HttpGet("search-create-ro-dl")]
    public async Task<IActionResult> SearchCreateRODL(
        [FromQuery] string? servicePackageNo, [FromQuery] string? servicePackageName, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchCreateRODLAsync(servicePackageNo, servicePackageName, ResolveDealerScope(dealerCode), ft_PageIndex, ft_PageSize));

    [HttpGet("by-id-hq/{servicePackageId:int}")]
    public async Task<IActionResult> GetByIdHQ(int servicePackageId, [FromQuery] string? dealerCode)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền truy cập endpoint HQ." });
        return ToActionResult(await svc.GetByIdHQAsync(servicePackageId, dealerCode));
    }

    [HttpGet("{servicePackageId:int}")]
    public async Task<IActionResult> GetByIdDL(int servicePackageId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByIdDLAsync(servicePackageId, ResolveDealerScope(dealerCode), forCreateRo: false));

    [HttpGet("create-ro/{servicePackageId:int}")]
    public async Task<IActionResult> GetSearchCreateROByIdDL(int servicePackageId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByIdDLAsync(servicePackageId, ResolveDealerScope(dealerCode), forCreateRo: true));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerServicePackageDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateAsync(rq, scoped, Actor));
    }

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerServicePackageDto? rq)
    {
        var scoped = ResolveDealerScope(rq?.DealerCode);
        return ToActionResult(await svc.UpdateAsync(rq, scoped, Actor));
    }

    [HttpDelete("{servicePackageId:int}")]
    public async Task<IActionResult> Delete(int servicePackageId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteAsync(servicePackageId, ResolveDealerScope(dealerCode), Actor));
}
