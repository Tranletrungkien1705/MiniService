using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerTechnicalLibraryController.cs (17 actions) — Ser_Technical_Library.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerTechnicalLibraryController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-technical-library")]
[Produces("application/json")]
public class SerTechnicalLibraryApiController(ISerTechnicalLibraryService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-dl")]
    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? userDealerCode,
        [FromQuery] string? model, [FromQuery] string? engine, [FromQuery] string? remark,
        [FromQuery] string? type, [FromQuery] string? version,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] string? isActive, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(dealerCode, userDealerCode ?? dealerCode, true, model, engine, remark, type, version, createdDateFrom, createdDateTo, isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("search-hq")]
    [HttpGet("search-wh-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? model, [FromQuery] string? engine, [FromQuery] string? remark,
        [FromQuery] string? type, [FromQuery] string? version,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] string? isActive, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(dealerCode, "HTC", false, model, engine, remark, type, version, createdDateFrom, createdDateTo, isActive, ft_PageIndex, ft_PageSize));

    [HttpPost("approve-hq")]
    public async Task<IActionResult> ApproveHQ([FromQuery] string? technicalLibraryCode, [FromQuery] string? remark, [FromQuery] string? dealerCode, [FromBody] SerTechnicalLibraryApproveReq? body)
        => ToActionResult(await svc.ApproveHQAsync(
            body?.TechnicalLibraryCode ?? technicalLibraryCode,
            body?.Remark ?? remark,
            body?.DealerCode ?? dealerCode ?? "HTC",
            Actor));

    [HttpPost("delete-dl")]
    public async Task<IActionResult> DeleteDL([FromBody] SerTechnicalLibraryDeleteRqDto? rq, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteAsync(rq, dealerCode ?? "VNN054", true));

    [HttpPost("delete-hq")]
    public async Task<IActionResult> DeleteHQ([FromBody] SerTechnicalLibraryDeleteRqDto? rq)
        => ToActionResult(await svc.DeleteAsync(rq, "HTC", false));

    [HttpPost("import-re-repair-dl")]
    [HttpPost("import-re-repair-hq")]
    public async Task<IActionResult> ImportExReRepair([FromBody] List<SerTechnicalLibraryDto>? rows, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.ImportExReRepairAsync(rows, dealerCode, Actor));

    [HttpPost("import-normal-dl")]
    [HttpPost("import-normal-hq")]
    public async Task<IActionResult> ImportExNormal([FromBody] List<SerTechnicalLibraryDto>? rows, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.ImportExNormalAsync(rows, dealerCode, Actor));

    [HttpGet("export-dl")]
    [HttpGet("export-wh-dl")]
    public async Task<IActionResult> ExportDL(
        [FromQuery] string? dealerCode, [FromQuery] string? userDealerCode,
        [FromQuery] string? model, [FromQuery] string? engine,
        [FromQuery] string? type, [FromQuery] string? isActive)
    {
        var csv = await svc.BuildExportCsvAsync(dealerCode, userDealerCode ?? dealerCode, true, model, engine, type, isActive);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Ser_Technical_Library.csv");
    }

    [HttpGet("export-hq")]
    [HttpGet("export-wh-hq")]
    public async Task<IActionResult> ExportHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? model, [FromQuery] string? engine,
        [FromQuery] string? type, [FromQuery] string? isActive)
    {
        var csv = await svc.BuildExportCsvAsync(dealerCode, "HTC", false, model, engine, type, isActive);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Ser_Technical_Library.csv");
    }

    [HttpGet("export-tpl-re-repair")]
    public IActionResult ExportTplExReRepair()
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(svc.BuildTemplateCsv(true))).ToArray(), "text/csv; charset=utf-8", "Template_PhanTu.csv");

    [HttpGet("export-tpl-normal")]
    public IActionResult ExportTplExNormal()
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(svc.BuildTemplateCsv(false))).ToArray(), "text/csv; charset=utf-8", "Template_ThongThuong.csv");
}

public class SerTechnicalLibraryApproveReq
{
    public string? TechnicalLibraryCode { get; set; }
    public string? Remark { get; set; }
    public string? DealerCode { get; set; }
}
