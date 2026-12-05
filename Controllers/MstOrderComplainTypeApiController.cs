using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 Mst_OrderComplainTypeController.cs (3 actions) — Phân loại khiếu nại đơn hàng (Mst_OrderComplainType).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/Mst_OrderComplainTypeController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-order-complain-type")]
[Produces("application/json")]
public class MstOrderComplainTypeApiController(IMstOrderComplainTypeService svc) : ControllerBase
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
        [FromQuery] string? orderComplainType, [FromQuery] string? orderComplainTypeName, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(orderComplainType, orderComplainTypeName, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive()
        => Ok(await svc.GetAllActiveAsync());

    [HttpGet("{orderComplainType}")]
    public async Task<IActionResult> GetByCode(string orderComplainType)
        => ToActionResult(await svc.GetByCodeAsync(orderComplainType));

    [HttpPost("save")]
    [HttpPut("save")]
    public async Task<IActionResult> Save([FromBody] MstOrderComplainTypeDto? rq)
        => ToActionResult(await svc.SaveAsync(rq, Actor));

    [HttpGet("export")]
    public async Task<IActionResult> ExportExcel(
        [FromQuery] string? orderComplainType, [FromQuery] string? orderComplainTypeName, [FromQuery] string? flagActive)
    {
        var csv = await svc.BuildExportCsvAsync(orderComplainType, orderComplainTypeName, flagActive);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Mst_OrderComplainType.csv");
    }
}
