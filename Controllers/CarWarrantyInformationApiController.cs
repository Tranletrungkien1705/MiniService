using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 CarWarrantyInformationController.cs (2 actions) — Car_Warranty_Information + Car_Warranty_InformationDtl.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/CarWarrantyInformationController.cs
/// </summary>
[ApiController]
[Route("api/v1/car-warranty-info")]
[Produces("application/json")]
public class CarWarrantyInformationApiController(ICarWarrantyInformationService svc) : ControllerBase
{
    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("by-plate-vin")]
    public async Task<IActionResult> GetByPlateNoVIN(
        [FromQuery] string? dealerCode, [FromQuery] string? plateNo, [FromQuery] string? vin)
        => ToActionResult(await svc.GetByPlateNoVINAsync(dealerCode, plateNo, vin, isWh: false));

    [HttpGet("wh-by-plate-vin")]
    public async Task<IActionResult> GetWHByPlateNoVIN(
        [FromQuery] string? dealerCode, [FromQuery] string? plateNo, [FromQuery] string? vin)
        => ToActionResult(await svc.GetByPlateNoVINAsync(dealerCode, plateNo, vin, isWh: true));
}
