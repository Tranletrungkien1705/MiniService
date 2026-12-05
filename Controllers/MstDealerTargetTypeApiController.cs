using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 MstDealerTargetTypeController.cs — Danh mục Loại chỉ tiêu đại lý (Mst_DealerTargetType).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/MstDealerTargetTypeController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-dealer-target-type")]
[Produces("application/json")]
public class MstDealerTargetTypeApiController(IMstDealerTargetTypeService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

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
        [FromQuery] string? targetTypeCode, [FromQuery] string? targetTypeName, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(targetTypeCode, targetTypeName, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("{targetTypeCode}")]
    public async Task<IActionResult> GetByCode(string targetTypeCode)
        => ToActionResult(await svc.GetByCodeAsync(targetTypeCode));

    [HttpPost("save")]
    [HttpPut("save")]
    public async Task<IActionResult> Save([FromBody] MstDealerTargetTypeDto? rq)
        => ToActionResult(await svc.SaveAsync(rq, Actor));
}
