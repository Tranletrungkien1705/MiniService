using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 TSTMstExchangeUnitController.cs (9 actions) — Quy đổi đơn vị tính phụ tùng TST (TST_Mst_Exchange_Unit).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/TSTMstExchangeUnitController.cs
/// </summary>
[ApiController]
[Route("api/v1/tst-mst-exchange-unit")]
[Produces("application/json")]
public class TSTMstExchangeUnitApiController(ITSTMstExchangeUnitService svc) : ControllerBase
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
        [FromQuery] string? tstPartCode, [FromQuery] string? vieName,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(tstPartCode, vieName, ft_PageIndex, ft_PageSize));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] TSTMstExchangeUnitDto? rq)
    {
        if (ResolveDealerScope() != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền tạo quy đổi đơn vị TST." });
        return ToActionResult(await svc.CreateAsync(rq, Actor));
    }

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] TSTMstExchangeUnitDto? rq)
    {
        if (ResolveDealerScope() != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền sửa quy đổi đơn vị TST." });
        return ToActionResult(await svc.UpdateAsync(rq, Actor));
    }

    [HttpDelete("delete")]
    [HttpPost("delete")]
    public async Task<IActionResult> Delete([FromBody] TSTMstExchangeUnitDto? rq)
    {
        if (ResolveDealerScope() != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền xóa quy đổi đơn vị TST." });
        return ToActionResult(await svc.DeleteAsync(rq));
    }

    [HttpDelete("delete-multiple")]
    [HttpPost("delete-multiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] List<TSTMstExchangeUnitDto>? rows)
    {
        if (ResolveDealerScope() != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền xóa quy đổi đơn vị TST." });
        return ToActionResult(await svc.DeleteMultipleAsync(rows));
    }

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<TSTMstExchangeUnitDto>? rows)
    {
        if (ResolveDealerScope() != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền import quy đổi đơn vị TST." });
        return ToActionResult(await svc.ImportAsync(rows, Actor));
    }

    [HttpPost("update-by-excel")]
    public async Task<IActionResult> UpdateByExcel([FromBody] List<TSTMstExchangeUnitDto>? rows)
    {
        if (ResolveDealerScope() != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền cập nhật quy đổi đơn vị TST." });
        return ToActionResult(await svc.UpdateByExcelAsync(rows, Actor));
    }

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => File(svc.ExportTemplateCsv(), "text/csv; charset=utf-8", "TST_Mst_Exchange_Unit_Template.csv");

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] string? tstPartCode, [FromQuery] string? vieName)
        => File(await svc.ExportCsvAsync(tstPartCode, vieName), "text/csv; charset=utf-8", "TST_Mst_Exchange_Unit.csv");
}
