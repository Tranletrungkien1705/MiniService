using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerCustomerCare72hController.cs (9 actions) — Chăm sóc khách hàng 72h (Ser_CustomerCare72h).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerCustomerCare72hController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/ser-customer-care-72h")]
[Produces("application/json")]
public class SerCustomerCare72hApiController(ISerCustomerCare72hService svc) : SerWave14ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? status,
        [FromQuery] string? address = null, [FromQuery] DateTime? checkInDateFrom = null, [FromQuery] DateTime? checkInDateTo = null,
        [FromQuery] DateTime? actualDeliveryDateFrom = null, [FromQuery] DateTime? actualDeliveryDateTo = null,
        [FromQuery] string? sex = null, [FromQuery] string? tradeMarkCode = null, [FromQuery] string? modelName = null,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(ResolveDealerScope(dealerCode), cusName, plateNo, frameNo, status, isWarehouse: false, ft_PageIndex, ft_PageSize, address, checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo, sex, tradeMarkCode, modelName));

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL(
        [FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? status,
        [FromQuery] string? address = null, [FromQuery] DateTime? checkInDateFrom = null, [FromQuery] DateTime? checkInDateTo = null,
        [FromQuery] DateTime? actualDeliveryDateFrom = null, [FromQuery] DateTime? actualDeliveryDateTo = null,
        [FromQuery] string? sex = null, [FromQuery] string? tradeMarkCode = null, [FromQuery] string? modelName = null,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(ResolveDealerScope(dealerCode), cusName, plateNo, frameNo, status, isWarehouse: true, ft_PageIndex, ft_PageSize, address, checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo, sex, tradeMarkCode, modelName));

    [HttpGet("by-id-dl/{cusCareId:int}")]
    public async Task<IActionResult> GetByCusCareIDDL(int cusCareId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByIdAsync(cusCareId, ResolveDealerScope(dealerCode), isWarehouse: false));

    [HttpGet("by-id-wh-dl/{cusCareId:int}")]
    public async Task<IActionResult> GetByCusCareIDWHDL(int cusCareId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByIdAsync(cusCareId, ResolveDealerScope(dealerCode), isWarehouse: true));

    [HttpPut("update-contacted-need-fb-dl")]
    [HttpPost("update-contacted-need-fb-dl")]
    public async Task<IActionResult> UpdateContactedINeedFBDL([FromBody] SerCustomerCareSurveyDto? rq)
        => ToActionResult(await svc.UpdateStatusAsync(rq, ResolveDealerScope(), "CINFB", Actor));

    [HttpPut("update-contacted-fb-dl")]
    [HttpPost("update-contacted-fb-dl")]
    public async Task<IActionResult> UpdateContactedIFNoBDL([FromBody] SerCustomerCareSurveyDto? rq)
        => ToActionResult(await svc.UpdateStatusAsync(rq, ResolveDealerScope(), "CIFB", Actor));

    [HttpPut("update-reject-dl")]
    [HttpPost("update-reject-dl")]
    public async Task<IActionResult> UpdateRejectDL([FromBody] SerCustomerCareSurveyDto? rq)
        => ToActionResult(await svc.UpdateStatusAsync(rq, ResolveDealerScope(), "REJ", Actor));

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? status)
        => File(await svc.ExportCsvAsync(ResolveDealerScope(dealerCode), cusName, plateNo, frameNo, status, isWarehouse: false), "text/csv; charset=utf-8", "Ser_CustomerCare72h_DL.csv");

    [HttpGet("export-wh-dl")]
    public async Task<IActionResult> ExportWHDL([FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? status)
        => File(await svc.ExportCsvAsync(ResolveDealerScope(dealerCode), cusName, plateNo, frameNo, status, isWarehouse: true), "text/csv; charset=utf-8", "Ser_CustomerCare72h_WHDL.csv");
}
