using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 TSTMstPartGroupController.cs (2 actions) — Nhóm vật tư phụ tùng TST (TST_Mst_PartGroup).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/TSTMstPartGroupController.cs
/// </summary>
[ApiController]
[Route("api/v1/tst-mst-part-group")]
[Produces("application/json")]
public class TSTMstPartGroupApiController(ITSTMstPartGroupService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    private string? ResolveDealerScope()
    {
        var claimDealer = User?.FindFirst("dealerCode")?.Value ?? Request?.Headers["X-Dealer-Code"].FirstOrDefault();
        return !string.IsNullOrWhiteSpace(claimDealer) && !string.Equals(claimDealer, "HTC", StringComparison.OrdinalIgnoreCase)
            ? claimDealer.Trim().ToUpperInvariant()
            : null;
    }

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? groupCode, [FromQuery] string? groupName, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(groupCode, groupName, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive()
        => ToActionResult(await svc.GetAllActiveAsync());

    [HttpPost("save-hq")]
    public async Task<IActionResult> SaveHQ([FromBody] TSTMstPartGroupDto? rq)
    {
        if (ResolveDealerScope() != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền chỉnh sửa danh mục toàn hãng." });
        return ToActionResult(await svc.SaveHQAsync(rq, Actor));
    }

    [HttpDelete("{groupCode}")]
    public async Task<IActionResult> DeleteHQ(string groupCode)
    {
        if (ResolveDealerScope() != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền xóa danh mục toàn hãng." });
        return ToActionResult(await svc.DeleteHQAsync(groupCode));
    }
}
