using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerROWarrantyReportHTCRLUController.cs (SearchHQ, ExportHQ) — Báo cáo bảo hành xe CKD.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerROWarrantyReportHTCRLUController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-ro-warranty-report-htc-rlu")]
[Produces("application/json")]
public class SerROWarrantyReportHTCRLUApiController(ISerROWarrantyReportHTCRLUService svc) : SerWave14ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode,
        [FromQuery] string? frameNo,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] string? flagDataWH,
        [FromQuery] int ft_PageIndex = 0,
        [FromQuery] int ft_PageSize = 10)
    {
        var deny = DenyIfDealer();
        if (deny != null) return deny;

        var res = await svc.SearchHQAsync(dealerCode, frameNo, fromDate, toDate, flagDataWH == "1", ft_PageIndex, ft_PageSize);
        if (!res.Ok) return ToActionResult(res);
        return Ok(res.Data);
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ(
        [FromQuery] string? dealerCode,
        [FromQuery] string? frameNo,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] string? flagDataWH)
    {
        var deny = DenyIfDealer();
        if (deny != null) return deny;

        var res = await svc.ExportHQAsync(dealerCode, frameNo, fromDate, toDate, flagDataWH == "1");
        if (!res.Ok) return ToActionResult(res);
        return File(res.Data!, "text/csv; charset=utf-8", "Bao_cao_bao_hanh_Xe_CKD.csv");
    }
}
