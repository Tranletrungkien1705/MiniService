using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SupportNPPController.cs (GetByQUATATIONNOHQ, UpdateModel, UpdateWarrantyForRO, GetWarrantyForCar) — Nghiệp vụ hỗ trợ NPP/HQ.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SupportNPPController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/support-npp")]
[Produces("application/json")]
public class SupportNPPApiController(ISupportNPPService svc) : SerWave14ControllerBase
{
    [HttpGet("by-quotation-no-hq")]
    public async Task<IActionResult> GetByQUATATIONNOHQ([FromQuery] string? quotationNo, [FromQuery] string? quatationNo)
        => DenyIfDealer() ?? ToActionResult(await svc.GetByQuotationNoHQAsync(quotationNo ?? quatationNo));

    [HttpPost("update-model")]
    [HttpPut("update-model")]
    public async Task<IActionResult> UpdateModel([FromQuery] int? roId, [FromQuery] string? modelId)
        => DenyIfDealer() ?? ToActionResult(await svc.UpdateModelHQAsync(roId, modelId, Actor));

    [HttpPost("update-warranty-for-ro")]
    [HttpPut("update-warranty-for-ro")]
    public async Task<IActionResult> UpdateWarrantyForRO([FromQuery] string? roNo)
        => DenyIfDealer() ?? ToActionResult(await svc.UpdateWarrantyForRoHQAsync(roNo, Actor));

    [HttpGet("warranty-for-car")]
    public async Task<IActionResult> GetWarrantyForCar([FromQuery] string? vin)
        => DenyIfDealer() ?? ToActionResult(await svc.GetWarrantyForCarHQAsync(vin));
}
