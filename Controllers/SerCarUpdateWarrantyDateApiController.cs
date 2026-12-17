using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerCarUpdateWarrantyDateController.cs (4 actions + Search) — Cập nhật ngày bảo hành xe (Ser_Car).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerCarUpdateWarrantyDateController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/ser-car-update-warranty-date")]
[Produces("application/json")]
public class SerCarUpdateWarrantyDateApiController(ISerCarUpdateWarrantyDateService svc) : SerWave14ControllerBase
{
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? frameNo, [FromQuery] string? plateNo, [FromQuery] string? dealerCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 20)
        => Ok(await svc.SearchAsync(frameNo, plateNo, ResolveDealerScope(dealerCode), ft_PageIndex, ft_PageSize));

    [HttpPut("update-hq")]
    [HttpPost("update-hq")]
    public async Task<IActionResult> UpdateHQ([FromBody] SerCarWarrantyDateBatchDto? rq)
        => DenyIfDealer("Người dùng đại lý không có quyền cập nhật ngày bảo hành toàn hãng (HQ).") ?? ToActionResult(await svc.UpdateHQAsync(rq, Actor, isImport: false));

    [HttpPut("update-dl")]
    [HttpPost("update-dl")]
    public async Task<IActionResult> UpdateDL([FromBody] SerCarWarrantyDateBatchDto? rq)
        => ToActionResult(await svc.UpdateDLAsync(rq, ResolveDealerScope(), Actor));

    [HttpPost("import-excel-hq")]
    public async Task<IActionResult> ImportExcelHQ([FromBody] SerCarWarrantyDateBatchDto? rq)
        => DenyIfDealer("Người dùng đại lý không có quyền import ngày bảo hành toàn hãng (HQ).") ?? ToActionResult(await svc.UpdateHQAsync(rq, Actor, isImport: true));

    [HttpGet("export-tpl")]
    public IActionResult ExportTpl()
        => File(svc.ExportTemplateCsv(), "text/csv; charset=utf-8", "SerCarUpdateWarrantyDate_Template.csv");
}
