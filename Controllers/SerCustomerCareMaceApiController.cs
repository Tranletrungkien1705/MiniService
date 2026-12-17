using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerCustomerCareMaceController.cs (7 actions) — Chăm sóc khách hàng nhắc bảo dưỡng (Ser_CustomerCareMace).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerCustomerCareMaceController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/ser-customer-care-mace")]
[Produces("application/json")]
public class SerCustomerCareMaceApiController(ISerCustomerCareMaceService svc) : SerWave14ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? status,
        [FromQuery] DateTime? maceRecomentDateFrom = null, [FromQuery] DateTime? maceRecomentDateTo = null,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(ResolveDealerScope(dealerCode), cusName, plateNo, frameNo, status, isWarehouse: false, ft_PageIndex, ft_PageSize, maceRecomentDateFrom, maceRecomentDateTo));

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL(
        [FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? status,
        [FromQuery] DateTime? maceRecomentDateFrom = null, [FromQuery] DateTime? maceRecomentDateTo = null,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(ResolveDealerScope(dealerCode), cusName, plateNo, frameNo, status, isWarehouse: true, ft_PageIndex, ft_PageSize, maceRecomentDateFrom, maceRecomentDateTo));

    [HttpGet("by-id-dl/{maceId:int}")]
    public async Task<IActionResult> GetByMaceIdDL(int maceId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByIdAsync(maceId, ResolveDealerScope(dealerCode)));

    [HttpGet("by-id-wh-dl/{maceId:int}")]
    public async Task<IActionResult> GetByMaceIdWHDL(int maceId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByIdAsync(maceId, ResolveDealerScope(dealerCode)));

    [HttpPut("update-dl")]
    [HttpPost("update-dl")]
    public async Task<IActionResult> UpdateDL([FromBody] SerCustomerCareMaceUpdateDto? rq)
        => ToActionResult(await svc.UpdateDLAsync(rq, ResolveDealerScope(), Actor));

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? status)
        => File(await svc.ExportCsvAsync(ResolveDealerScope(dealerCode), cusName, plateNo, frameNo, status, isWarehouse: false), "text/csv; charset=utf-8", "Ser_CustomerCareMace_DL.csv");

    [HttpGet("export-wh-dl")]
    public async Task<IActionResult> ExportWHDL([FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? status)
        => File(await svc.ExportCsvAsync(ResolveDealerScope(dealerCode), cusName, plateNo, frameNo, status, isWarehouse: true), "text/csv; charset=utf-8", "Ser_CustomerCareMace_WHDL.csv");
}
