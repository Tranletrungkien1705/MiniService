using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 Mst_DeliveryFormController.cs (2 actions) — Hình thức đặt hàng (Mst_DeliveryForm).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/Mst_DeliveryFormController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-delivery-form")]
[Produces("application/json")]
public class MstDeliveryFormApiController(IMstDeliveryFormService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? deliveryFormCode, [FromQuery] string? deliveryFormName, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(deliveryFormCode, deliveryFormName, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive()
        => ToActionResult(await svc.GetAllActiveAsync());

    [HttpGet("{deliveryFormCode}")]
    public async Task<IActionResult> GetByCode(string deliveryFormCode)
        => ToActionResult(await svc.GetByCodeAsync(deliveryFormCode));

    [HttpPost("save")]
    [HttpPut("save")]
    public async Task<IActionResult> Save([FromBody] MstDeliveryFormDto? rq)
        => ToActionResult(await svc.SaveAsync(rq, Actor));
}
