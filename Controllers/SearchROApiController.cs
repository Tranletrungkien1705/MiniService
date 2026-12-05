using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SearchROController.cs (SearchDL, SearchDL2, SearchWHDL) — Tra cứu báo giá / lệnh sửa chữa đại lý.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SearchROController.cs
/// </summary>
[ApiController]
[Route("api/v1/search-ro")]
[Produces("application/json")]
public class SearchROApiController(ISearchROService svc) : SerWave14ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] DateTime? checkInDateFrom, [FromQuery] DateTime? checkInDateTo,
        [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? cusName, [FromQuery] string? userName,
        [FromQuery] string? flagChoSua, [FromQuery] string? flagDangSua, [FromQuery] string? flagRepaired, [FromQuery] string? flagCheckEnd,
        [FromQuery] string? flagPaid, [FromQuery] string? flagFinished, [FromQuery] string? flagReject, [FromQuery] string? flagKhongDung,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(ResolveDealerScope(dealerCode), checkInDateFrom, checkInDateTo, plateNo, frameNo, cusName, userName,
            flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung, isWh: false, isV2: false, ft_PageIndex, ft_PageSize));

    [HttpGet("search-dl2")]
    public async Task<IActionResult> SearchDL2(
        [FromQuery] string? dealerCode, [FromQuery] DateTime? checkInDateFrom, [FromQuery] DateTime? checkInDateTo,
        [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? cusName, [FromQuery] string? userName,
        [FromQuery] string? flagChoSua, [FromQuery] string? flagDangSua, [FromQuery] string? flagRepaired, [FromQuery] string? flagCheckEnd,
        [FromQuery] string? flagPaid, [FromQuery] string? flagFinished, [FromQuery] string? flagReject, [FromQuery] string? flagKhongDung,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(ResolveDealerScope(dealerCode), checkInDateFrom, checkInDateTo, plateNo, frameNo, cusName, userName,
            flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung, isWh: false, isV2: true, ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL(
        [FromQuery] string? dealerCode, [FromQuery] DateTime? checkInDateFrom, [FromQuery] DateTime? checkInDateTo,
        [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? cusName, [FromQuery] string? userName,
        [FromQuery] string? flagChoSua, [FromQuery] string? flagDangSua, [FromQuery] string? flagRepaired, [FromQuery] string? flagCheckEnd,
        [FromQuery] string? flagPaid, [FromQuery] string? flagFinished, [FromQuery] string? flagReject, [FromQuery] string? flagKhongDung,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(ResolveDealerScope(dealerCode), checkInDateFrom, checkInDateTo, plateNo, frameNo, cusName, userName,
            flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung, isWh: true, isV2: false, ft_PageIndex, ft_PageSize));
}
