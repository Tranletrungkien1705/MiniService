using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 MstSerAppTypeController.cs (1 action + Search/Save) — Loại cuộc hẹn dịch vụ (Mst_Ser_AppType).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/MstSerAppTypeController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/mst-ser-app-type")]
[Produces("application/json")]
public class MstSerAppTypeApiController(IMstSerAppTypeService svc) : ControllerBase
{
    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive()
        => Ok(await svc.GetAllActiveAsync());

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? appTypeCode, [FromQuery] string? appTypeName,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(appTypeCode, appTypeName, ft_PageIndex, ft_PageSize));

    [HttpPost("save")]
    [HttpPut("save")]
    public async Task<IActionResult> Save([FromBody] MstSerAppTypeDto? rq)
        => ToActionResult(await svc.SaveAsync(rq));
}
