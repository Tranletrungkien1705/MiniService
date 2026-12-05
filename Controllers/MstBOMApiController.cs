using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 MstBOMController.cs (9 actions) — Mst_BOM + Mst_BOMDtl.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/MstBOMController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-bom")]
[Produces("application/json")]
public class MstBOMApiController(IMstBOMService svc) : ControllerBase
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
        [FromQuery] string? bomCode, [FromQuery] string? bomDesc, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(bomCode, bomDesc, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive()
        => Ok(await svc.GetAllActiveAsync());

    [HttpGet("by-code")]
    public async Task<IActionResult> GetByBOMCodeQuery([FromQuery] string? bomCode)
        => ToActionResult(await svc.GetByBOMCodeAsync(bomCode));

    [HttpGet("{bomCode}")]
    public async Task<IActionResult> GetByBOMCode(string bomCode)
        => ToActionResult(await svc.GetByBOMCodeAsync(bomCode));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] MstBomRqDto? rq)
        => ToActionResult(await svc.CreateAsync(rq, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] MstBomRqDto? rq)
        => ToActionResult(await svc.UpdateAsync(rq, Actor));

    [HttpDelete("{bomCode}")]
    public async Task<IActionResult> Delete(string bomCode)
        => ToActionResult(await svc.DeleteAsync(bomCode));

    [HttpPost("import")]
    public IActionResult Import([FromBody] List<MstBomDtlDto>? rows)
        => ToActionResult(svc.ValidateImport(rows));

    [HttpGet("export")]
    public async Task<IActionResult> ExportExcel([FromQuery] string? bomCode, [FromQuery] string? bomDesc, [FromQuery] string? flagActive)
    {
        var csv = await svc.BuildExportCsvAsync(bomCode, bomDesc, flagActive);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Mst_BOM.csv");
    }

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
    {
        var csv = svc.BuildTemplateCsv();
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Mst_BOM_Template.csv");
    }
}
