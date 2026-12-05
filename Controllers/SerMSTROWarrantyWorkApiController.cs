using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMSTROWarrantyWorkController.cs (9 actions) — Danh mục Công việc bảo hành (Ser_MST_ROWarrantyWork).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMSTROWarrantyWorkController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-ro-warranty-work")]
[Produces("application/json")]
public class SerMSTROWarrantyWorkApiController(ISerMstROWarrantyWorkService svc) : ControllerBase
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

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? rowWorkCode, [FromQuery] string? rowWorkName, [FromQuery] string? modelCode, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(rowWorkCode, rowWorkName, modelCode, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("by-code/{rowWorkCode?}")]
    public async Task<IActionResult> GetByROWWorkCode(string? rowWorkCode)
        => ToActionResult(await svc.GetByROWWorkCodeAsync(rowWorkCode));

    [HttpPost("save")]
    [HttpPut("save")]
    public async Task<IActionResult> Save([FromBody] SerMstROWarrantyWorkBatchRequest? rq)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền thao tác danh mục công việc bảo hành toàn hãng." });
        return ToActionResult(await svc.SaveAsync(rq, Actor));
    }

    [HttpPost("save-dealer")]
    public async Task<IActionResult> SaveDealer([FromQuery] string? dealerCode, [FromBody] SerMstROWarrantyWorkBatchRequest? rq)
        => ToActionResult(await svc.SaveDealerAsync(ResolveDealerScope(dealerCode), rq, Actor));

    [HttpPost("delete")]
    [HttpDelete("delete")]
    public async Task<IActionResult> Delete([FromBody] SerMstROWarrantyWorkBatchRequest? rq)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền xóa danh mục công việc bảo hành toàn hãng." });
        return ToActionResult(await svc.DeleteAsync(rq, Actor));
    }

    [HttpPost("delete-dealer")]
    public async Task<IActionResult> DeleteDealer([FromQuery] string? dealerCode, [FromBody] SerMstROWarrantyWorkBatchRequest? rq)
        => ToActionResult(await svc.DeleteDealerAsync(ResolveDealerScope(dealerCode), rq, Actor));

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<SerMstROWarrantyWorkDto>? rows)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền import danh mục công việc bảo hành toàn hãng." });
        return ToActionResult(await svc.ImportAsync(rows, Actor));
    }

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => File(svc.ExportTemplateCsv(), "text/csv; charset=utf-8", "Ser_MST_ROWarrantyWork_Template.csv");

    [HttpGet("export")]
    public async Task<IActionResult> Export(
        [FromQuery] string? rowWorkCode, [FromQuery] string? rowWorkName, [FromQuery] string? modelCode, [FromQuery] string? flagActive)
        => File(await svc.ExportCsvAsync(rowWorkCode, rowWorkName, modelCode, flagActive), "text/csv; charset=utf-8", "Ser_MST_ROWarrantyWork.csv");
}
