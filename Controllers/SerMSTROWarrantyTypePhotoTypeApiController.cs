using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMSTROWarrantyTypePhotoTypeController.cs (1 action + list helper) — Map Loại BCBH - Loại ảnh (Ser_MST_ROWarrantyType_PhotoType).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMSTROWarrantyTypePhotoTypeController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-ro-warranty-type-photo-type")]
[Produces("application/json")]
public class SerMSTROWarrantyTypePhotoTypeApiController(ISerMSTROWarrantyTypePhotoTypeService svc) : SerWave14ControllerBase
{
    [HttpGet("by-rowt-id")]
    public async Task<IActionResult> GetByROWTID([FromQuery] string? rowtId, [FromQuery] string? rowTypeCode, [FromQuery] string? rowTypeDtlCode)
        => ToActionResult(await svc.GetByROWTIDAsync(rowtId, rowTypeCode, rowTypeDtlCode));

    [HttpGet("warranty-types")]
    public async Task<IActionResult> ListWarrantyTypes()
        => Ok(new { ok = true, data = await svc.ListWarrantyTypesAsync() });
}
