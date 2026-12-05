using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 MstCalendarController.cs (3 actions) — Mst_Calendar.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/MstCalendarController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-calendar")]
[Produces("application/json")]
public class MstCalendarApiController(IMstCalendarService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? year, [FromQuery] string? calendarType,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(year, calendarType, ft_PageIndex, ft_PageSize));

    [HttpPost("reset-year")]
    public async Task<IActionResult> ResetYear([FromBody] MstCalendarResetYearRqDto? rq)
        => ToActionResult(await svc.ResetYearAsync(rq, Actor));

    [HttpPut("update-status")]
    [HttpPost("update-status")]
    public async Task<IActionResult> UpdateStatusValue([FromBody] MstCalendarUpdateStatusRqDto? rq)
        => ToActionResult(await svc.UpdateStatusValueAsync(rq?.CalendarType, rq?.Date, rq?.StatusValue, Actor));
}
