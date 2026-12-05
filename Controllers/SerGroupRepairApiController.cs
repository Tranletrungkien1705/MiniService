using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerGroupRepairController.cs (12 actions) — Tổ sửa chữa / Tổ kỹ thuật (Ser_GroupRepair).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerGroupRepairController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-group-repair")]
[Produces("application/json")]
public class SerGroupRepairApiController(ISerGroupRepairService svc) : ControllerBase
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
        409 => Conflict(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] int? groupRId, [FromQuery] string? dealerCode, [FromQuery] string? groupRNo,
        [FromQuery] string? groupRName, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(groupRId, dealerCode, groupRNo, groupRName, isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] int? groupRId, [FromQuery] string? dealerCode, [FromQuery] string? groupRNo,
        [FromQuery] string? groupRName, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(groupRId, ResolveDealerScope(dealerCode), groupRNo, groupRName, isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("search-keyword-hq")]
    public async Task<IActionResult> SearchByKeyWordHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? keyWord, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchByKeyWordHQAsync(dealerCode, keyWord, isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("search-keyword-dl")]
    public async Task<IActionResult> SearchByKeyWordDL(
        [FromQuery] string? dealerCode, [FromQuery] string? keyWord, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchByKeyWordDLAsync(ResolveDealerScope(dealerCode), keyWord, isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetAllActiveAsync(ResolveDealerScope(dealerCode)));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerGroupRepairDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateAsync(rq, Actor));
    }

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerGroupRepairDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.UpdateAsync(rq, Actor, scoped));
    }

    [HttpDelete("{groupRId:int}")]
    public async Task<IActionResult> Delete(int groupRId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteAsync(groupRId, ResolveDealerScope(dealerCode)));

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<SerGroupRepairDto>? rows)
        => ToActionResult(await svc.ImportAsync(rows, ResolveDealerScope(null), Actor));

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? dealerCode, [FromQuery] string? keyWord, [FromQuery] string? isActive)
        => CsvFile(await svc.BuildExportCsvAsync(dealerCode, keyWord, isActive), "Ser_GroupRepair_HQ.csv");

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? dealerCode, [FromQuery] string? keyWord, [FromQuery] string? isActive)
        => CsvFile(await svc.BuildExportCsvAsync(ResolveDealerScope(dealerCode), keyWord, isActive), "Ser_GroupRepair_DL.csv");

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => CsvFile(svc.BuildTemplateCsv(), "Ser_GroupRepair_Template.csv");

    private FileContentResult CsvFile(string csv, string fileName)
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", fileName);
}
