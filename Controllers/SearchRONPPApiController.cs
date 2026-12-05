using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SearchRONPPController.cs (SearchHQ, SearchWHHQ, ExportHQ, ExportWHHQ) — Tra cứu RO toàn mạng lưới (HQ).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SearchRONPPController.cs
/// </summary>
[ApiController]
[Route("api/v1/search-ro-npp")]
[Produces("application/json")]
public class SearchRONPPApiController(ISearchRONPPService svc) : SerWave14ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] DateTime? checkInDateFrom, [FromQuery] DateTime? checkInDateTo,
        [FromQuery] DateTime? actualDeliveryDateFrom, [FromQuery] DateTime? actualDeliveryDateTo,
        [FromQuery] string? plateNo, [FromQuery] string? frameNo,
        [FromQuery] string? flagChoSua, [FromQuery] string? flagDangSua, [FromQuery] string? flagRepaired, [FromQuery] string? flagCheckEnd,
        [FromQuery] string? flagPaid, [FromQuery] string? flagFinished, [FromQuery] string? flagReject, [FromQuery] string? flagKhongDung,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => DenyIfDealer() ?? Ok(await svc.SearchHQAsync(dealerCode, checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo,
            plateNo, frameNo, flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung, isWh: false, ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-hq")]
    public async Task<IActionResult> SearchWHHQ(
        [FromQuery] string? dealerCode, [FromQuery] DateTime? checkInDateFrom, [FromQuery] DateTime? checkInDateTo,
        [FromQuery] DateTime? actualDeliveryDateFrom, [FromQuery] DateTime? actualDeliveryDateTo,
        [FromQuery] string? plateNo, [FromQuery] string? frameNo,
        [FromQuery] string? flagChoSua, [FromQuery] string? flagDangSua, [FromQuery] string? flagRepaired, [FromQuery] string? flagCheckEnd,
        [FromQuery] string? flagPaid, [FromQuery] string? flagFinished, [FromQuery] string? flagReject, [FromQuery] string? flagKhongDung,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => DenyIfDealer() ?? Ok(await svc.SearchHQAsync(dealerCode, checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo,
            plateNo, frameNo, flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung, isWh: true, ft_PageIndex, ft_PageSize));

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ(
        [FromQuery] string? dealerCode, [FromQuery] DateTime? checkInDateFrom, [FromQuery] DateTime? checkInDateTo,
        [FromQuery] DateTime? actualDeliveryDateFrom, [FromQuery] DateTime? actualDeliveryDateTo,
        [FromQuery] string? plateNo, [FromQuery] string? frameNo,
        [FromQuery] string? flagChoSua, [FromQuery] string? flagDangSua, [FromQuery] string? flagRepaired, [FromQuery] string? flagCheckEnd,
        [FromQuery] string? flagPaid, [FromQuery] string? flagFinished, [FromQuery] string? flagReject, [FromQuery] string? flagKhongDung)
        => DenyIfDealer() ?? File(await svc.ExportHQAsync(dealerCode, checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo,
            plateNo, frameNo, flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung, isWh: false), "text/csv; charset=utf-8", "SearchRONPP_HQ.csv");

    [HttpGet("export-wh-hq")]
    public async Task<IActionResult> ExportWHHQ(
        [FromQuery] string? dealerCode, [FromQuery] DateTime? checkInDateFrom, [FromQuery] DateTime? checkInDateTo,
        [FromQuery] DateTime? actualDeliveryDateFrom, [FromQuery] DateTime? actualDeliveryDateTo,
        [FromQuery] string? plateNo, [FromQuery] string? frameNo,
        [FromQuery] string? flagChoSua, [FromQuery] string? flagDangSua, [FromQuery] string? flagRepaired, [FromQuery] string? flagCheckEnd,
        [FromQuery] string? flagPaid, [FromQuery] string? flagFinished, [FromQuery] string? flagReject, [FromQuery] string? flagKhongDung)
        => DenyIfDealer() ?? File(await svc.ExportHQAsync(dealerCode, checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo,
            plateNo, frameNo, flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung, isWh: true), "text/csv; charset=utf-8", "SearchRONPP_WHHQ.csv");
}
