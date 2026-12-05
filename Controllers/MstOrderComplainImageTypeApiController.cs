using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 Mst_OrderComplainImageTypeController.cs (3 actions) — Loại ảnh khiếu nại (Mst_OrderComplainImageType).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/Mst_OrderComplainImageTypeController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-order-complain-image-type")]
[Produces("application/json")]
public class MstOrderComplainImageTypeApiController(IMstOrderComplainImageTypeService svc) : ControllerBase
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
        [FromQuery] string? orderComplainTypeCode, [FromQuery] string? orderComplainTypeName, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(orderComplainTypeCode, orderComplainTypeName, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive()
        => Ok(await svc.GetAllActiveAsync());

    [HttpGet("{orderComplainImageType}")]
    public async Task<IActionResult> GetByCode(string orderComplainImageType)
        => ToActionResult(await svc.GetByCodeAsync(orderComplainImageType));

    [HttpPost("save")]
    [HttpPut("save")]
    public async Task<IActionResult> Save([FromBody] MstOrderComplainImageTypeDto? rq)
        => ToActionResult(await svc.SaveAsync(rq, Actor));

    [HttpGet("export")]
    public async Task<IActionResult> ExportExcel(
        [FromQuery] string? orderComplainTypeCode, [FromQuery] string? orderComplainTypeName, [FromQuery] string? flagActive)
    {
        var csv = await svc.BuildExportCsvAsync(orderComplainTypeCode, orderComplainTypeName, flagActive);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Mst_OrderComplainImageType.csv");
    }
}
