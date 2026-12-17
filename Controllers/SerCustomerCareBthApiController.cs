using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerCustomerCareBthController.cs (7 actions) — Chăm sóc khách hàng sinh nhật (Ser_CustomerCareBth).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerCustomerCareBthController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/ser-customer-care-bth")]
[Produces("application/json")]
public class SerCustomerCareBthApiController(ISerCustomerCareBthService svc) : SerWave14ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? status,
        [FromQuery] DateTime? dobFrom = null, [FromQuery] DateTime? dobTo = null, [FromQuery] string? frameNo = null,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(ResolveDealerScope(dealerCode), cusName, plateNo, status, isWarehouse: false, ft_PageIndex, ft_PageSize, dobFrom, dobTo, frameNo));

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL(
        [FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? status,
        [FromQuery] DateTime? dobFrom = null, [FromQuery] DateTime? dobTo = null, [FromQuery] string? frameNo = null,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(ResolveDealerScope(dealerCode), cusName, plateNo, status, isWarehouse: true, ft_PageIndex, ft_PageSize, dobFrom, dobTo, frameNo));

    [HttpGet("by-id-dl/{careBthId:int}")]
    public async Task<IActionResult> GetByCareBthIdDL(int careBthId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByIdAsync(careBthId, ResolveDealerScope(dealerCode)));

    [HttpGet("by-id-wh-dl/{careBthId:int}")]
    public async Task<IActionResult> GetByCareBthIdWHDL(int careBthId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByIdAsync(careBthId, ResolveDealerScope(dealerCode)));

    [HttpPut("update-dl")]
    [HttpPost("update-dl")]
    public async Task<IActionResult> UpdateDL([FromBody] SerCustomerCareBthUpdateDto? rq)
        => ToActionResult(await svc.UpdateDLAsync(rq, ResolveDealerScope(), Actor));

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? status)
        => File(await svc.ExportCsvAsync(ResolveDealerScope(dealerCode), cusName, plateNo, status, isWarehouse: false), "text/csv; charset=utf-8", "Ser_CustomerCareBth_DL.csv");

    [HttpGet("export-wh-dl")]
    public async Task<IActionResult> ExportWHDL([FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? status)
        => File(await svc.ExportCsvAsync(ResolveDealerScope(dealerCode), cusName, plateNo, status, isWarehouse: true), "text/csv; charset=utf-8", "Ser_CustomerCareBth_WHDL.csv");
}
