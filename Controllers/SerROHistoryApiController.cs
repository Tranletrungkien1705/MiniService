using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerROHistoryController.cs (GetForROReject) — Lịch sử báo giá bị từ chối (Ser_ROHistory).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerROHistoryController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/ser-ro-history")]
[Produces("application/json")]
public class SerROHistoryApiController(ISerROHistoryService svc) : SerWave14ControllerBase
{
    [HttpGet("for-ro-reject")]
    public async Task<IActionResult> GetForROReject([FromQuery] int? roId, [FromQuery] string? status, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetForRORejectAsync(roId, status, ResolveDealerScope(dealerCode)));

    [HttpPost("create-dl")]
    public async Task<IActionResult> CreateDL([FromBody] SerROHistoryCreateDto? rq)
        => ToActionResult(await svc.CreateDLAsync(rq, ResolveDealerScope(), Actor));
}
