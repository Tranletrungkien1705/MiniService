using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 TSTMstPartController.cs (7 actions) — Quản lý phụ tùng chính hãng TST (TST_Mst_Part).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/TSTMstPartController.cs
/// </summary>
[ApiController]
[Route("api/v1/tst-mst-part")]
[Produces("application/json")]
public class TSTMstPartApiController(ITSTMstPartService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    private string? ResolveDealerScope()
    {
        var claimDealer = User?.FindFirst("dealerCode")?.Value ?? Request?.Headers["X-Dealer-Code"].FirstOrDefault();
        return !string.IsNullOrWhiteSpace(claimDealer) && !string.Equals(claimDealer, "HTC", StringComparison.OrdinalIgnoreCase)
            ? claimDealer.Trim().ToUpperInvariant()
            : null;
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
        [FromQuery] string? tstPartCode, [FromQuery] string? tstPartName, [FromQuery] string? groupCode, [FromQuery] string? typeCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(tstPartCode, tstPartName, groupCode, typeCode, ft_PageIndex, ft_PageSize));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] TSTMstPartUpdateRequest? rq)
    {
        if (ResolveDealerScope() != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền cập nhật phụ tùng TST toàn hãng." });
        return ToActionResult(await svc.UpdateAsync(rq, Actor));
    }

    [HttpPut("htv-update-dealer-part-name")]
    [HttpPost("htv-update-dealer-part-name")]
    public async Task<IActionResult> HTVUpdateForDealerOnlyPartName([FromBody] TSTMstPartHtvUpdateRequest? rq)
    {
        if (ResolveDealerScope() != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền đồng bộ tên phụ tùng HTV." });
        return ToActionResult(await svc.HTVUpdateForDealerOnlyPartNameAsync(rq, Actor));
    }

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<TSTMstPartDto>? rows)
    {
        if (ResolveDealerScope() != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền import danh mục TST toàn hãng." });
        return ToActionResult(await svc.ImportAsync(rows, Actor));
    }

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => File(svc.ExportTemplateCsv(), "text/csv; charset=utf-8", "TST_Mst_Part_Template.csv");

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? tstPartCode, [FromQuery] string? tstPartName, [FromQuery] string? groupCode, [FromQuery] string? typeCode)
        => File(await svc.ExportCsvAsync(tstPartCode, tstPartName, groupCode, typeCode), "text/csv; charset=utf-8", "TST_Mst_Part_DL.csv");

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? tstPartCode, [FromQuery] string? tstPartName, [FromQuery] string? groupCode, [FromQuery] string? typeCode)
    {
        if (ResolveDealerScope() != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền export HQ." });
        return File(await svc.ExportCsvAsync(tstPartCode, tstPartName, groupCode, typeCode), "text/csv; charset=utf-8", "TST_Mst_Part_HQ.csv");
    }
}
