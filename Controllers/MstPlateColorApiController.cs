using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 MstPlateColorController.cs — Danh mục Màu biển số (Mst_PlateColor).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/MstPlateColorController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/mst-plate-color")]
[Produces("application/json")]
public class MstPlateColorApiController(IMstPlateColorService svc) : ControllerBase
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
        [FromQuery] string? plateColorCode, [FromQuery] string? plateColorName,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(plateColorCode, plateColorName, ft_PageIndex, ft_PageSize));

    [HttpPost("save")]
    [HttpPut("save")]
    public async Task<IActionResult> Save([FromBody] MstPlateColorDto? rq)
        => ToActionResult(await svc.SaveAsync(rq));
}
