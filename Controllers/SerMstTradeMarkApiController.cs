using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMstTradeMarkController.cs (11 actions) — Hiệu xe / Thương hiệu (Ser_Mst_TradeMark).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMstTradeMarkController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-trade-mark")]
[Produces("application/json")]
public class SerMstTradeMarkApiController(ISerMstTradeMarkService svc) : ControllerBase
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
        [FromQuery] string? keyWork, [FromQuery] string? dealerCode, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(keyWork, dealerCode, isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? keyWork, [FromQuery] string? isActive, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(keyWork, ResolveDealerScope(dealerCode), isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("by-code-dl/{tradeMarkCode?}")]
    public async Task<IActionResult> GetByTradeMarkCodeDL(string? tradeMarkCode, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByTradeMarkCodeDLAsync(tradeMarkCode, ResolveDealerScope(dealerCode)));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetAllActiveAsync(ResolveDealerScope(dealerCode)));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerMstTradeMarkDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateAsync(rq, Actor, isHq: false));
    }

    [HttpPost("create-hq")]
    public async Task<IActionResult> CreateHQ([FromBody] SerMstTradeMarkDto? rq)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền tạo hiệu xe qua endpoint HQ." });
        return ToActionResult(await svc.CreateAsync(rq, Actor, isHq: true));
    }

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerMstTradeMarkDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.UpdateAsync(rq, Actor));
    }

    [HttpDelete("{tradeMarkCode}")]
    public async Task<IActionResult> Delete(string tradeMarkCode, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteAsync(tradeMarkCode, ResolveDealerScope(dealerCode), Actor));

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<SerMstTradeMarkDto>? rows, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.ImportAsync(rows, ResolveDealerScope(dealerCode), Actor));

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => File(svc.ExportTemplateCsv(), "text/csv; charset=utf-8", "Ser_Mst_TradeMark_Template.csv");

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] string? keyWork, [FromQuery] string? dealerCode, [FromQuery] string? isActive)
        => File(await svc.ExportCsvAsync(keyWork, ResolveDealerScope(dealerCode), isActive), "text/csv; charset=utf-8", "Ser_Mst_TradeMark.csv");
}
