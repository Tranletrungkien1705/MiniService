using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerInvStockController.cs (12 actions) — Kho phụ tùng (Ser_Inv_Stock).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerInvStockController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-inv-stock")]
[Produces("application/json")]
public class SerInvStockApiController(ISerInvStockService svc) : ControllerBase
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
        [FromQuery] string? stockNo, [FromQuery] string? dealerCode, [FromQuery] string? stockName, [FromQuery] string? address, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền truy cập endpoint HQ." });
        return Ok(await svc.SearchHQAsync(stockNo, dealerCode, stockName, address, isActive, ft_PageIndex, ft_PageSize));
    }

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? stockNo, [FromQuery] string? dealerCode, [FromQuery] string? stockName, [FromQuery] string? address, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(stockNo, ResolveDealerScope(dealerCode), stockName, address, isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetAllActiveAsync(ResolveDealerScope(dealerCode)));

    [HttpGet("by-code-hq/{stockNo?}")]
    public async Task<IActionResult> GetByStockNoHQ(string? stockNo, [FromQuery] string? dealerCode)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền truy cập endpoint HQ." });
        return ToActionResult(await svc.GetByStockNoHQAsync(stockNo, dealerCode));
    }

    [HttpGet("by-code-dl/{stockNo?}")]
    public async Task<IActionResult> GetByStockNoDL(string? stockNo, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByStockNoDLAsync(stockNo, ResolveDealerScope(dealerCode)));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerInvStockDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateAsync(rq, Actor, isHq: false));
    }

    [HttpPost("create-hq")]
    public async Task<IActionResult> CreateHQ([FromBody] SerInvStockDto? rq)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền tạo kho qua endpoint HQ." });
        return ToActionResult(await svc.CreateAsync(rq, Actor, isHq: true));
    }

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerInvStockDto? rq)
    {
        var scoped = ResolveDealerScope(rq?.DealerCode);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.UpdateAsync(rq, scoped, Actor));
    }

    [HttpDelete("{stockNo}")]
    public async Task<IActionResult> Delete(string stockNo, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteAsync(stockNo, ResolveDealerScope(dealerCode), Actor));

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<SerInvStockDto>? rows, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.ImportAsync(rows, ResolveDealerScope(dealerCode), Actor));

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => File(svc.ExportTemplateCsv(), "text/csv; charset=utf-8", "Ser_Inv_Stock_Template.csv");

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? stockNo, [FromQuery] string? dealerCode, [FromQuery] string? stockName, [FromQuery] string? address, [FromQuery] string? isActive)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền truy cập endpoint HQ." });
        return File(await svc.ExportCsvAsync(stockNo, dealerCode, stockName, address, isActive, dealerExact: false), "text/csv; charset=utf-8", "Ser_Inv_Stock_HQ.csv");
    }

    [HttpGet("export")]
    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? stockNo, [FromQuery] string? dealerCode, [FromQuery] string? stockName, [FromQuery] string? address, [FromQuery] string? isActive)
        => File(await svc.ExportCsvAsync(stockNo, ResolveDealerScope(dealerCode), stockName, address, isActive, dealerExact: true), "text/csv; charset=utf-8", "Ser_Inv_Stock_DL.csv");
}
