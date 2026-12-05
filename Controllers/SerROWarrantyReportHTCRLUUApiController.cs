using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerROWarrantyReportHTCRLUUController.cs (SearchHQ, ExportSearchHQ) — Báo cáo bảo hành xe SOLATI.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerROWarrantyReportHTCRLUUController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-ro-warranty-report-htc-rluu")]
[Produces("application/json")]
public class SerROWarrantyReportHTCRLUUApiController(ISerROWarrantyReportHTCRLUUService svc) : SerWave14ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode,
        [FromQuery] int? rowId,
        [FromQuery] int? roId,
        [FromQuery] string? flagDataWH,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] string? status,
        [FromQuery] string? frameNo,
        [FromQuery] string? plateNo,
        [FromQuery] string? isGetDetail = "1",
        [FromQuery] int ft_PageIndex = 0,
        [FromQuery] int ft_PageSize = 10)
    {
        var deny = DenyIfDealer();
        if (deny != null) return deny;

        return ToActionResult(await svc.SearchHQAsync(dealerCode, rowId, roId, fromDate, toDate, status, frameNo, plateNo, isGetDetail, flagDataWH == "1", ft_PageIndex, ft_PageSize));
    }

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ(
        [FromQuery] string? dealerCode,
        [FromQuery] int? rowId,
        [FromQuery] int? roId,
        [FromQuery] string? flagDataWH,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] string? status,
        [FromQuery] string? frameNo,
        [FromQuery] string? plateNo,
        [FromQuery] string? isGetDetail = "1")
    {
        var deny = DenyIfDealer();
        if (deny != null) return deny;

        var res = await svc.ExportSearchHQAsync(dealerCode, rowId, roId, fromDate, toDate, status, frameNo, plateNo, isGetDetail, flagDataWH == "1");
        if (!res.Ok) return ToActionResult(res);
        return File(res.Data!, "text/csv; charset=utf-8", "Bao_cao_bao_hanh_Xe_SOLATI.csv");
    }
}
