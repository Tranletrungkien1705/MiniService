using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMSTROComplaintDiagnosticErrorController.cs (9 actions) — Mã lỗi Phàn nàn / Chẩn đoán (Ser_MST_ROComplaintDiagnosticError).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMSTROComplaintDiagnosticErrorController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-ro-complaint-diagnostic-error")]
[Produces("application/json")]
public class SerMSTROComplaintDiagnosticErrorApiController(ISerMstROComplaintDiagnosticErrorService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        409 => Conflict(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? errorCode, [FromQuery] string? errorName, [FromQuery] string? errorType, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(errorCode, errorName, errorType, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive()
        => ToActionResult(await svc.GetAllActiveAsync());

    [HttpGet("active-pn")]
    public async Task<IActionResult> GetPNAllActive()
        => ToActionResult(await svc.GetPNAllActiveAsync());

    [HttpGet("active-cd")]
    public async Task<IActionResult> GetCDAllActive()
        => ToActionResult(await svc.GetCDAllActiveAsync());

    [HttpPost("save")]
    [HttpPut("save")]
    public async Task<IActionResult> Save([FromBody] SerMstROComplaintDiagnosticErrorBatchRq? rq)
        => ToActionResult(await svc.SaveAsync(rq, Actor));

    [HttpPost("delete")]
    [HttpDelete("delete")]
    public async Task<IActionResult> Delete([FromBody] SerMstROComplaintDiagnosticErrorBatchRq? rq)
        => ToActionResult(await svc.DeleteAsync(rq));

    [HttpPost("import")]
    public async Task<IActionResult> ImportExcel([FromBody] List<SerMstROComplaintDiagnosticErrorDto>? rows)
        => ToActionResult(await svc.ImportExcelAsync(rows, Actor));

    [HttpGet("export")]
    public async Task<IActionResult> ExportExcel(
        [FromQuery] string? errorCode, [FromQuery] string? errorName, [FromQuery] string? errorType, [FromQuery] string? flagActive)
        => CsvFile(await svc.BuildExportCsvAsync(errorCode, errorName, errorType, flagActive), "Ser_MST_ROComplaintDiagnosticError.csv");

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => CsvFile(svc.BuildTemplateCsv(), "Ser_MST_ROComplaintDiagnosticError_Template.csv");

    private FileContentResult CsvFile(string csv, string fileName)
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", fileName);
}
