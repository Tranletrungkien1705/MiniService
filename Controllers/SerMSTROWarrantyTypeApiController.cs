using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMSTROWarrantyTypeController.cs (3 actions) — Danh mục Loại bảo hành (Ser_MST_ROWarrantyType).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMSTROWarrantyTypeController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-ro-warranty-type")]
[Produces("application/json")]
public class SerMSTROWarrantyTypeApiController(ISerMstROWarrantyTypeService svc) : ControllerBase
{
    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        409 => Conflict(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? rowtid, [FromQuery] string? rowTypeCode, [FromQuery] string? rowTypeDtlCode, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 20)
        => Ok(await svc.SearchAsync(rowtid, rowTypeCode, rowTypeDtlCode, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive()
        => ToActionResult(await svc.GetAllActiveAsync());

    [HttpGet("dtl-by-type/{rowTypeCode?}")]
    public async Task<IActionResult> GetDtlByROWTypeCode(string? rowTypeCode)
        => ToActionResult(await svc.GetDtlByROWTypeCodeAsync(rowTypeCode));
}
