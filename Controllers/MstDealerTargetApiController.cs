using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 MstDealerTargetController.cs (6 actions) — Chỉ tiêu kinh doanh đại lý (Mst_DealerTarget + Mst_DealerTargetDetail).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/MstDealerTargetController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-dealer-target")]
[Produces("application/json")]
public class MstDealerTargetApiController(IMstDealerTargetService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? targetYear,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(targetYear, ft_PageIndex, ft_PageSize));

    [HttpGet("by-year-hq")]
    public async Task<IActionResult> GetByTargetYearHQ([FromQuery] string? targetYear)
        => ToActionResult(await svc.GetByTargetYearHQAsync(targetYear));

    [HttpPost("save-hq")]
    [HttpPut("save-hq")]
    public async Task<IActionResult> SaveHQ([FromBody] MstDealerTargetSaveRqDto? rq)
        => ToActionResult(await svc.SaveHQAsync(rq, Actor));

    [HttpDelete("delete-detail")]
    public async Task<IActionResult> DeleteDetail(
        [FromQuery] string? targetYear, [FromQuery] string? dealerCode, [FromQuery] string? targetMonth)
        => ToActionResult(await svc.DeleteDetailAsync(targetYear, dealerCode, targetMonth));

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<MstDealerTargetDetailDto>? rows)
        => ToActionResult(await svc.ImportAsync(rows, Actor));

    [HttpGet("export-template")]
    public async Task<IActionResult> ExportTemplate()
    {
        var csv = await svc.ExportTemplateCsvAsync();
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Import_chi_tieu_kinh_doanh_dai_ly.csv");
    }
}
