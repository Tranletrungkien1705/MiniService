using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 MstCarModelStdController.cs (9 actions) — Danh mục Model xe tiêu chuẩn (Mst_CarModelStd).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/MstCarModelStdController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-car-model-std")]
[Produces("application/json")]
public class MstCarModelStdApiController(IMstCarModelStdService svc) : ControllerBase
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
        [FromQuery] string? modelCode, [FromQuery] string? modelName, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(modelCode, modelName, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive()
        => Ok(await svc.GetAllActiveAsync());

    [HttpGet("by-code")]
    public async Task<IActionResult> GetByModelCodeQuery([FromQuery] string? modelCode)
        => ToActionResult(await svc.GetByModelCodeAsync(modelCode));

    [HttpGet("{modelCode}")]
    public async Task<IActionResult> GetByModelCode(string modelCode)
        => ToActionResult(await svc.GetByModelCodeAsync(modelCode));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] MstCarModelStdDto? rq)
        => ToActionResult(await svc.CreateAsync(rq, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] MstCarModelStdDto? rq, [FromQuery] string? colsUpd = null)
        => ToActionResult(await svc.UpdateAsync(rq, colsUpd, Actor));

    [HttpDelete("{modelCode}")]
    public async Task<IActionResult> Delete(string modelCode)
        => ToActionResult(await svc.DeleteAsync(modelCode));

    [HttpPost("import")]
    public async Task<IActionResult> ImportExcel([FromBody] List<MstCarModelStdDto>? rows)
        => ToActionResult(await svc.ImportExcelAsync(rows, Actor));

    [HttpGet("export")]
    public async Task<IActionResult> ExportExcel([FromQuery] string? modelCode, [FromQuery] string? modelName, [FromQuery] string? flagActive)
        => CsvFile(await svc.BuildExportCsvAsync(modelCode, modelName, flagActive), "Mst_CarModelStd.csv");

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => CsvFile(svc.BuildTemplateCsv(), "Mst_CarModelStd_Template.csv");

    private FileContentResult CsvFile(string csv, string fileName)
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", fileName);
}
