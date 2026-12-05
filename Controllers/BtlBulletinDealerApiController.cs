using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 BtlBulletinDealerController.cs (6 actions) — Tra cứu bản tin kỹ thuật đại lý theo VIN &amp; gắn vào RO.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/BtlBulletinDealerController.cs
/// </summary>
[ApiController]
[Route("api/v1/btl-bulletin-dealer")]
[Produces("application/json")]
public class BtlBulletinDealerApiController(IBtlBulletinDealerService svc) : ControllerBase
{
    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? vin,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        var r = await svc.SearchDLAsync(dealerCode, vin, ft_PageIndex, ft_PageSize);
        if (!r.Ok) return ToActionResult(r);
        return Ok(r.Data);
    }

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL(
        [FromQuery] string? dealerCode, [FromQuery] string? vin,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        var r = await svc.SearchWHDLAsync(dealerCode, vin, ft_PageIndex, ft_PageSize);
        if (!r.Ok) return ToActionResult(r);
        return Ok(r.Data);
    }

    [HttpGet("active-by-vin")]
    public async Task<IActionResult> GetAllActiveByVIN([FromQuery] string? vin)
        => Ok(await svc.GetAllActiveByVINAsync(vin));

    [HttpGet("active-by-vin-pending")]
    public async Task<IActionResult> GetAllActiveByVINMapStatusP([FromQuery] string? vin)
        => Ok(await svc.GetAllActiveByVINMapStatusPAsync(vin));

    [HttpGet("for-ro")]
    public async Task<IActionResult> GetForRO(
        [FromQuery] string? vin, [FromQuery] string? roId,
        [FromQuery] string? flagDataWH, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetForROAsync(vin, roId, flagDataWH, dealerCode));

    [HttpGet("{bulletinId:int}/attachment-dl")]
    public async Task<IActionResult> GetFileAttachmentDL(int bulletinId)
        => ToActionResult(await svc.GetFileAttachmentDLAsync(bulletinId));

    [HttpGet("attachment-dl")]
    public async Task<IActionResult> GetFileAttachmentDLQuery([FromQuery] int? bulletinId)
        => ToActionResult(await svc.GetFileAttachmentDLAsync(bulletinId));
}
