using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMSTPartGroupController.cs (11 actions) — Nhóm phụ tùng / vật tư (Ser_MST_PartGroup).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMSTPartGroupController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-part-group")]
[Produces("application/json")]
public class SerMSTPartGroupApiController(ISerMstPartGroupService svc) : ControllerBase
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
        [FromQuery] string? partGroupId, [FromQuery] string? groupCode, [FromQuery] string? groupName,
        [FromQuery] string? dealerCode, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(partGroupId, groupCode, groupName, dealerCode, isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? partGroupId, [FromQuery] string? groupCode, [FromQuery] string? groupName,
        [FromQuery] string? dealerCode, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(partGroupId, groupCode, groupName, ResolveDealerScope(dealerCode), isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetAllActiveAsync(ResolveDealerScope(dealerCode)));

    [HttpGet("for-order-part-dl")]
    public async Task<IActionResult> GetForSerOrderPartDL([FromQuery] string? dealerCode, [FromQuery] string? flagTST)
        => ToActionResult(await svc.GetForSerOrderPartDLAsync(ResolveDealerScope(dealerCode), flagTST));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerMstPartGroupDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateAsync(rq, Actor));
    }

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerMstPartGroupDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.UpdateAsync(rq, Actor, scoped));
    }

    [HttpDelete("{partGroupId}")]
    public async Task<IActionResult> Delete(string partGroupId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteAsync(partGroupId, ResolveDealerScope(dealerCode)));

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<SerMstPartGroupDto>? rows)
        => ToActionResult(await svc.ImportAsync(rows, ResolveDealerScope(null), Actor));

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ(
        [FromQuery] string? partGroupId, [FromQuery] string? groupCode, [FromQuery] string? groupName,
        [FromQuery] string? dealerCode, [FromQuery] string? isActive)
        => CsvFile(await svc.BuildExportCsvAsync(partGroupId, groupCode, groupName, dealerCode, isActive), "Ser_MST_PartGroup_HQ.csv");

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL(
        [FromQuery] string? partGroupId, [FromQuery] string? groupCode, [FromQuery] string? groupName,
        [FromQuery] string? dealerCode, [FromQuery] string? isActive)
        => CsvFile(await svc.BuildExportCsvAsync(partGroupId, groupCode, groupName, ResolveDealerScope(dealerCode), isActive), "Ser_MST_PartGroup_DL.csv");

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => CsvFile(svc.BuildTemplateCsv(), "Ser_MST_PartGroup_Template.csv");

    private FileContentResult CsvFile(string csv, string fileName)
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", fileName);
}
