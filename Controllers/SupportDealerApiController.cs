using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SupportDealerController.cs (NPPUpdateModelDL, NPPUpdateWarrantyForRODL) — Đại lý cập nhật Model / Bảo hành cho RO.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SupportDealerController.cs
/// </summary>
[ApiController]
[Route("api/v1/support-dealer")]
[Produces("application/json")]
public class SupportDealerApiController(ISupportDealerService svc) : SerWave14ControllerBase
{
    [HttpPost("update-model-dl")]
    [HttpPut("update-model-dl")]
    public async Task<IActionResult> NPPUpdateModelDL([FromBody] SupportUpdateModelDto? rq)
        => ToActionResult(await svc.UpdateModelDLAsync(rq, ResolveDealerScope(), Actor));

    [HttpPost("update-warranty-for-ro-dl")]
    [HttpPut("update-warranty-for-ro-dl")]
    public async Task<IActionResult> NPPUpdateWarrantyForRODL([FromBody] SupportUpdateWarrantyForRoDto? rq)
        => ToActionResult(await svc.UpdateWarrantyForRoDLAsync(rq, ResolveDealerScope(), Actor));
}
