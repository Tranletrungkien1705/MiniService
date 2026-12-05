using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 MstParamController.cs (7 actions) — Tham số hệ thống / đại lý (Mst_Param).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/MstParamController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-param")]
[Produces("application/json")]
public class MstParamApiController(IMstParamService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    private string? ResolveDealerScope(string? queryDealerCode)
    {
        var claimDealer = User?.FindFirst("dealerCode")?.Value ?? Request?.Headers["X-Dealer-Code"].FirstOrDefault();
        return !string.IsNullOrWhiteSpace(claimDealer) && !string.Equals(claimDealer, "HTC", StringComparison.OrdinalIgnoreCase)
            ? claimDealer.Trim()
            : queryDealerCode;
    }

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? paramCode, [FromQuery] string? paramType, [FromQuery] string? dealerCode, [FromQuery] string? paramValue,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(paramCode, paramType, dealerCode, paramValue, ft_PageIndex, ft_PageSize));

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? paramCode, [FromQuery] string? paramType, [FromQuery] string? dealerCode, [FromQuery] string? paramValue,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(paramCode, paramType, ResolveDealerScope(dealerCode), paramValue, ft_PageIndex, ft_PageSize));

    [HttpPost("save")]
    [HttpPut("save")]
    public async Task<IActionResult> Save([FromBody] MstParamSaveRqDto? rq)
    {
        var scopedDealer = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scopedDealer) && rq?.Lst_Mst_Param != null)
            foreach (var row in rq.Lst_Mst_Param) row.DealerCode = scopedDealer;
        return ToActionResult(await svc.SaveAsync(rq, Actor));
    }

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<MstParamDto>? rows)
    {
        var scopedDealer = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scopedDealer) && rows != null)
            foreach (var row in rows) row.DealerCode = scopedDealer;
        return ToActionResult(await svc.ImportAsync(rows, Actor));
    }

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => CsvFile(svc.BuildTemplateCsv(), "Mst_Param_Template.csv");

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ(
        [FromQuery] string? paramCode, [FromQuery] string? paramType, [FromQuery] string? dealerCode, [FromQuery] string? paramValue)
        => CsvFile(await svc.BuildExportCsvAsync(paramCode, paramType, dealerCode, paramValue), "Mst_Param_HQ.csv");

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL(
        [FromQuery] string? paramCode, [FromQuery] string? paramType, [FromQuery] string? dealerCode, [FromQuery] string? paramValue)
        => CsvFile(await svc.BuildExportCsvAsync(paramCode, paramType, ResolveDealerScope(dealerCode), paramValue), "Mst_Param_DL.csv");

    private FileContentResult CsvFile(string csv, string fileName)
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", fileName);
}
