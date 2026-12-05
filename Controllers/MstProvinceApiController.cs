using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 MstProvinceController.cs (2 actions) — Danh mục Tỉnh / Thành phố (Mst_Province).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/MstProvinceController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-province")]
[Produces("application/json")]
public class MstProvinceApiController(IMstProvinceService svc) : ControllerBase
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
        [FromQuery] string? provinceCode, [FromQuery] string? provinceName, [FromQuery] string? flagActive,
        [FromQuery] string? createdDate, [FromQuery] string? createdBy, [FromQuery] string? areaCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(provinceCode, provinceName, flagActive, createdDate, createdBy, areaCode, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive()
        => Ok(await svc.GetAllActiveAsync());

    [HttpPost("save")]
    [HttpPut("save")]
    public async Task<IActionResult> Save([FromBody] MstProvinceDto? rq)
        => ToActionResult(await svc.SaveAsync(rq, Actor));
}
