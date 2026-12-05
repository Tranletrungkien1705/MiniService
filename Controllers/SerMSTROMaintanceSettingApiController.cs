using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMSTROMaintanceSettingController.cs (4 actions) — Cài đặt định mức bảo dưỡng (Ser_MST_ROMaintanceSetting).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMSTROMaintanceSettingController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-ro-maintance-setting")]
[Produces("application/json")]
public class SerMSTROMaintanceSettingApiController(ISerMstROMaintanceSettingService svc) : ControllerBase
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

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] int? km, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(km, ft_PageIndex, ft_PageSize));

    [HttpGet("by-id/{romsid:int}")]
    public async Task<IActionResult> GetByROMSID(int romsid)
        => ToActionResult(await svc.GetByROMSIDAsync(romsid));

    [HttpPost("save")]
    [HttpPut("save")]
    public async Task<IActionResult> Save([FromBody] SerMstROMaintanceSettingSaveRequest? rq)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền sửa định mức bảo dưỡng toàn hãng." });
        return ToActionResult(await svc.SaveAsync(rq, Actor));
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] int? km)
        => File(await svc.ExportHqCsvAsync(km), "text/csv; charset=utf-8", "Ser_MST_ROMaintanceSetting.csv");
}
