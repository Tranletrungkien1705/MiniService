using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerReceptionFController.cs (8 actions + CreateDL) — Phiếu tiếp nhận / giao xe (Ser_ReceptionF).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerReceptionFController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/ser-reception-f")]
[Produces("application/json")]
public class SerReceptionFApiController(ISerReceptionFService svc) : SerWave14ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? receptionFNo, [FromQuery] string? dealerCode, [FromQuery] string? plateNo, [FromQuery] string? cusName, [FromQuery] string? status,
        [FromQuery] DateTime? createdDateTimeFrom = null, [FromQuery] DateTime? createdDateTimeTo = null,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(receptionFNo, ResolveDealerScope(dealerCode), plateNo, cusName, status, dealerExact: true, ft_PageIndex, ft_PageSize, createdDateTimeFrom, createdDateTimeTo));

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? receptionFNo, [FromQuery] string? dealerCode, [FromQuery] string? plateNo, [FromQuery] string? cusName, [FromQuery] string? status,
        [FromQuery] DateTime? createdDateTimeFrom = null, [FromQuery] DateTime? createdDateTimeTo = null,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => DenyIfDealer() ?? Ok(await svc.SearchAsync(receptionFNo, dealerCode, plateNo, cusName, status, dealerExact: false, ft_PageIndex, ft_PageSize, createdDateTimeFrom, createdDateTimeTo));

    [HttpGet("get-ro-for-create-dl")]
    public async Task<IActionResult> GetROForCreateDL([FromQuery] string? receptionFNo, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetROForCreateDLAsync(receptionFNo, ResolveDealerScope(dealerCode)));

    [HttpPost("create-dl")]
    public async Task<IActionResult> CreateDL([FromBody] SerReceptionFCreateDto? rq)
        => ToActionResult(await svc.CreateDLAsync(rq, ResolveDealerScope(), Actor));

    [HttpDelete("{receptionFNo}")]
    public async Task<IActionResult> DeleteDL(string receptionFNo, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteDLAsync(receptionFNo, ResolveDealerScope(dealerCode)));

    [HttpGet("print-dl/{receptionFNo?}")]
    public async Task<IActionResult> PrintDL(string? receptionFNo, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.PrintAsync(receptionFNo, ResolveDealerScope(dealerCode), dealerExact: true));

    [HttpGet("print-hq/{receptionFNo?}")]
    public async Task<IActionResult> PrintHQ(string? receptionFNo, [FromQuery] string? dealerCode)
        => DenyIfDealer() ?? ToActionResult(await svc.PrintAsync(receptionFNo, dealerCode, dealerExact: false));

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? receptionFNo, [FromQuery] string? dealerCode, [FromQuery] string? plateNo, [FromQuery] string? cusName, [FromQuery] string? status)
        => File(await svc.ExportCsvAsync(receptionFNo, ResolveDealerScope(dealerCode), plateNo, cusName, status, dealerExact: true), "text/csv; charset=utf-8", "Ser_ReceptionF_DL.csv");

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? receptionFNo, [FromQuery] string? dealerCode, [FromQuery] string? plateNo, [FromQuery] string? cusName, [FromQuery] string? status)
        => DenyIfDealer() ?? File(await svc.ExportCsvAsync(receptionFNo, dealerCode, plateNo, cusName, status, dealerExact: false), "text/csv; charset=utf-8", "Ser_ReceptionF_HQ.csv");
}
