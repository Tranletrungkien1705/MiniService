using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 JDPMstJDPowerTermController.cs (10 actions) — Quản lý kỳ khảo sát J.D. Power &amp; danh sách VIN.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/JDPMstJDPowerTermController.cs
/// </summary>
[ApiController]
[Route("api/v1/jdp-mst-jdpower-term")]
[Produces("application/json")]
public class JDPMstJDPowerTermApiController(IJDPMstJDPowerTermService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? jdpTermCode, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(jdpTermCode, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-hq")]
    public async Task<IActionResult> SearchWHHQ(
        [FromQuery] string? jdpTermCode, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(jdpTermCode, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("by-code-hq")]
    public async Task<IActionResult> GetByJDPTermCodeHQ([FromQuery] string? jdpTermCode)
        => ToActionResult(await svc.GetByJDPTermCodeAsync(jdpTermCode));

    [HttpGet("by-code-wh-hq")]
    public async Task<IActionResult> GetByJDPTermCodeWHHQ([FromQuery] string? jdpTermCode)
        => ToActionResult(await svc.GetByJDPTermCodeAsync(jdpTermCode));

    [HttpPost("create-hq")]
    public async Task<IActionResult> CreateHQ([FromBody] JdpTermRqDto? rq)
        => ToActionResult(await svc.CreateHQAsync(rq, Actor));

    [HttpPut("update-hq")]
    [HttpPost("update-hq")]
    public async Task<IActionResult> UpdateHQ([FromBody] JdpTermRqDto? rq)
        => ToActionResult(await svc.UpdateHQAsync(rq, Actor));

    [HttpDelete("{jdpTermCode}")]
    public async Task<IActionResult> DeleteHQ(string jdpTermCode)
        => ToActionResult(await svc.DeleteHQAsync(jdpTermCode));

    [HttpPost("import")]
    public IActionResult Import([FromBody] List<JdpTermDtlDto>? rows)
        => ToActionResult(svc.ValidateImport(rows));

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? jdpTermCode, [FromQuery] string? flagActive)
        => CsvFile(await svc.BuildExportCsvAsync(jdpTermCode, flagActive), "JDP_Mst_JDPowerTerm_HQ.csv");

    [HttpGet("export-wh-hq")]
    public async Task<IActionResult> ExportWHHQ([FromQuery] string? jdpTermCode, [FromQuery] string? flagActive)
        => CsvFile(await svc.BuildExportCsvAsync(jdpTermCode, flagActive), "JDP_Mst_JDPowerTerm_WHHQ.csv");

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => CsvFile(svc.BuildTemplateCsv(), "JDP_Mst_JDPowerTerm_Template.csv");

    private FileContentResult CsvFile(string csv, string fileName)
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", fileName);
}
