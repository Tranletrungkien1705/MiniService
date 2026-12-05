using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 MapSGSOController.cs (2 actions DL + HQ) — Phân quyền Nhóm người dùng - Đối tượng chức năng (Map_SG_SO).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/MapSGSOController.cs
/// </summary>
[ApiController]
[Route("api/v1/map-sg-so")]
[Produces("application/json")]
public class MapSGSOApiController(IMapSGSOService svc) : ControllerBase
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
        [FromQuery] string? keyWord, [FromQuery] string? groupCode, [FromQuery] string? objectCode, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 20)
        => Ok(await svc.SearchAsync(keyWord, groupCode, objectCode, dealerCode, ft_PageIndex, ft_PageSize));

    [HttpGet("by-group-dl")]
    public async Task<IActionResult> GetByGroupCodeDL([FromQuery] string? groupCode, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByGroupCodeAsync(groupCode, dealerCode, isHq: false));

    [HttpGet("by-group-hq")]
    public async Task<IActionResult> GetByGroupCodeHQ([FromQuery] string? groupCode)
        => ToActionResult(await svc.GetByGroupCodeAsync(groupCode, null, isHq: true));

    [HttpPost("save-dl")]
    [HttpPut("save-dl")]
    public async Task<IActionResult> SaveDL([FromBody] MapSGSOSaveRqDto? rq)
        => ToActionResult(await svc.SaveAsync(rq, Actor, isHq: false));

    [HttpPost("save-hq")]
    [HttpPut("save-hq")]
    public async Task<IActionResult> SaveHQ([FromBody] MapSGSOSaveRqDto? rq)
        => ToActionResult(await svc.SaveAsync(rq, Actor, isHq: true));
}
