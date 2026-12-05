using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerInvPartPriceController.cs (9 actions) — Bảng giá phụ tùng (Ser_Inv_PartPrice).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerInvPartPriceController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-inv-part-price")]
[Produces("application/json")]
public class SerInvPartPriceApiController(ISerInvPartPriceService svc) : ControllerBase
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
        [FromQuery] string? partCode, [FromQuery] string? vieName, [FromQuery] string? dealerCode,
        [FromQuery] DateTime? dateEffectFrom, [FromQuery] DateTime? dateEffectTo, [FromQuery] string? isActive,
        [FromQuery] int? partPriceId, [FromQuery] string? partIdList, [FromQuery] string? engName, [FromQuery] string? remark,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền truy cập endpoint HQ." });
        return Ok(await svc.SearchHQAsync(partCode, vieName, dealerCode, dateEffectFrom, dateEffectTo, isActive, partPriceId, partIdList, engName, remark, ft_PageIndex, ft_PageSize));
    }

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? partCode, [FromQuery] string? vieName, [FromQuery] string? dealerCode,
        [FromQuery] DateTime? dateEffectFrom, [FromQuery] DateTime? dateEffectTo, [FromQuery] string? isActive,
        [FromQuery] int? partPriceId, [FromQuery] string? partIdList, [FromQuery] string? engName, [FromQuery] string? remark,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(partCode, vieName, ResolveDealerScope(dealerCode), dateEffectFrom, dateEffectTo, isActive, partPriceId, partIdList, engName, remark, ft_PageIndex, ft_PageSize));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerInvPartPriceDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        return ToActionResult(await svc.CreateAsync(rq, scoped, Actor));
    }

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerInvPartPriceDto? rq)
        => ToActionResult(await svc.UpdateAsync(rq, ResolveDealerScope(null), Actor));

    [HttpDelete("{partPriceId:int}")]
    public async Task<IActionResult> Delete(int partPriceId)
        => ToActionResult(await svc.DeleteAsync(partPriceId, ResolveDealerScope(null), Actor));

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<SerInvPartPriceDto>? rows, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.ImportAsync(rows, ResolveDealerScope(dealerCode), Actor));

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => File(svc.ExportTemplateCsv(), "text/csv; charset=utf-8", "Ser_Inv_PartPrice_Template.csv");

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? partCode, [FromQuery] string? vieName, [FromQuery] string? dealerCode, [FromQuery] DateTime? dateEffectFrom, [FromQuery] DateTime? dateEffectTo, [FromQuery] string? isActive)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền truy cập endpoint HQ." });
        return File(await svc.ExportCsvAsync(partCode, vieName, dealerCode, dateEffectFrom, dateEffectTo, isActive, dealerExact: false), "text/csv; charset=utf-8", "Ser_Inv_PartPrice_HQ.csv");
    }

    [HttpGet("export")]
    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? partCode, [FromQuery] string? vieName, [FromQuery] string? dealerCode, [FromQuery] DateTime? dateEffectFrom, [FromQuery] DateTime? dateEffectTo, [FromQuery] string? isActive)
        => File(await svc.ExportCsvAsync(partCode, vieName, ResolveDealerScope(dealerCode), dateEffectFrom, dateEffectTo, isActive, dealerExact: true), "text/csv; charset=utf-8", "Ser_Inv_PartPrice_DL.csv");
}
