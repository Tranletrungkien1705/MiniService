using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 OSHCCController.cs (9 actions) — Tích hợp Tổng đài CSKH OSHCC.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/OSHCCController.cs
/// </summary>
[ApiController]
[Route("api/v1/oshcc")]
[Produces("application/json")]
public class OSHCCApiController(IOSHCCService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "oshcc-api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("ro-history")]
    public async Task<IActionResult> SearchROHistoryList(
        [FromQuery] string? dealerCode, [FromQuery] string? frameNo, [FromQuery] string? plateNo)
        => ToActionResult(await svc.SearchROHistoryListAsync(dealerCode, frameNo, plateNo));

    [HttpGet("ro-detail-history")]
    public async Task<IActionResult> SearchRODetailHistory([FromQuery] int? roId)
        => ToActionResult(await svc.SearchRODetailHistoryAsync(roId));

    [HttpGet("customer-car")]
    public async Task<IActionResult> SearchCustomerCar(
        [FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo,
        [FromQuery] string? frameNo, [FromQuery] string? mobile,
        [FromQuery] int resultRecordStart = 0, [FromQuery] int resultRecordCount = 20)
        => ToActionResult(await svc.SearchCustomerCarAsync(dealerCode, cusName, plateNo, frameNo, mobile, resultRecordStart, resultRecordCount));

    [HttpGet("car")]
    public async Task<IActionResult> SearchCar(
        [FromQuery] string? dealerCode, [FromQuery] string? mobile,
        [FromQuery] int resultRecordStart = 0, [FromQuery] int resultRecordCount = 20)
        => ToActionResult(await svc.SearchCarAsync(dealerCode, mobile, resultRecordStart, resultRecordCount));

    [HttpGet("cvdv")]
    public async Task<IActionResult> SearhCVDV(
        [FromQuery] string? dealerCode, [FromQuery] string? isEngineer, [FromQuery] string? isActive)
        => ToActionResult(await svc.SearhCVDVAsync(dealerCode, isEngineer, isActive));

    [HttpPost("ser-app-create")]
    public async Task<IActionResult> SerAppCreate([FromBody] OSHCCSerAppRqDto? rq)
        => ToActionResult(await svc.SerAppCreateAsync(rq, Actor));

    [HttpPost("ser-app-upd-status")]
    [HttpPut("ser-app-upd-status")]
    public async Task<IActionResult> SerAppUpdAppStatus([FromBody] OSHCCSerAppRqDto? rq)
        => ToActionResult(await svc.SerAppUpdAppStatusAsync(rq, Actor));

    [HttpGet("rpt-service-frequency")]
    public async Task<IActionResult> RptVehicleServiceFrequency(
        [FromQuery] string? dealerCode, [FromQuery] DateTime? checkInDateFrom, [FromQuery] DateTime? checkInDateTo,
        [FromQuery] string? plateNo, [FromQuery] string? frameNo,
        [FromQuery] int? qtyServiceFrom, [FromQuery] int? qtyServiceTo)
        => ToActionResult(await svc.RptVehicleServiceFrequencyAsync(dealerCode, checkInDateFrom, checkInDateTo, plateNo, frameNo, qtyServiceFrom, qtyServiceTo));

    [HttpGet("rpt-service-frequency-dtl")]
    public async Task<IActionResult> RptVehicleServiceFrequencyDtl(
        [FromQuery] string? dealerCode, [FromQuery] DateTime? checkInDateFrom, [FromQuery] DateTime? checkInDateTo,
        [FromQuery] string? plateNo, [FromQuery] string? frameNo)
        => ToActionResult(await svc.RptVehicleServiceFrequencyDtlAsync(dealerCode, checkInDateFrom, checkInDateTo, plateNo, frameNo));
}
