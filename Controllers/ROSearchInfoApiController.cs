using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 ROSearchInfoController.cs (2 actions) — Tra cứu trạng thái Lệnh sửa chữa (ROSearchInfo).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/ROSearchInfoController.cs
/// </summary>
[ApiController]
[Route("api/v1/ro-search-info")]
[Produces("application/json")]
public class ROSearchInfoApiController(IROSearchInfoService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode,
        [FromQuery] DateTime? checkInDateFrom, [FromQuery] DateTime? checkInDateTo,
        [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? cusName,
        [FromQuery] string? flagChoSua, [FromQuery] string? flagDangSua, [FromQuery] string? flagRepaired,
        [FromQuery] string? flagCheckEnd, [FromQuery] string? flagPaid, [FromQuery] string? flagFinished,
        [FromQuery] string? flagReject, [FromQuery] string? flagKhongDung,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(dealerCode, checkInDateFrom, checkInDateTo, plateNo, frameNo, cusName,
            flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung,
            isWh: false, ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL(
        [FromQuery] string? dealerCode,
        [FromQuery] DateTime? checkInDateFrom, [FromQuery] DateTime? checkInDateTo,
        [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? cusName,
        [FromQuery] string? flagChoSua, [FromQuery] string? flagDangSua, [FromQuery] string? flagRepaired,
        [FromQuery] string? flagCheckEnd, [FromQuery] string? flagPaid, [FromQuery] string? flagFinished,
        [FromQuery] string? flagReject, [FromQuery] string? flagKhongDung,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(dealerCode, checkInDateFrom, checkInDateTo, plateNo, frameNo, cusName,
            flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung,
            isWh: true, ft_PageIndex, ft_PageSize));
}
