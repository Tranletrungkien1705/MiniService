using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 TSTMstPartTypeController.cs — Phân nhóm vật tư phụ tùng TST (TST_Mst_PartType).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/TSTMstPartTypeController.cs
/// </summary>
[ApiController]
[Route("api/v1/tst-mst-part-type")]
[Produces("application/json")]
public class TSTMstPartTypeApiController(ITSTMstPartTypeService svc) : ControllerBase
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
        [FromQuery] string? typeCode, [FromQuery] string? typeName, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(typeCode, typeName, flagActive, ft_PageIndex, ft_PageSize));

    [HttpPost("save-hq")]
    public async Task<IActionResult> SaveHQ([FromBody] TSTMstPartTypeDto? rq)
    {
        if (ResolveDealerScope() != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền chỉnh sửa danh mục toàn hãng." });
        return ToActionResult(await svc.SaveHQAsync(rq, Actor));
    }

    [HttpDelete("{typeCode}")]
    public async Task<IActionResult> DeleteHQ(string typeCode)
    {
        if (ResolveDealerScope() != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền xóa danh mục toàn hãng." });
        return ToActionResult(await svc.DeleteHQAsync(typeCode));
    }
}
