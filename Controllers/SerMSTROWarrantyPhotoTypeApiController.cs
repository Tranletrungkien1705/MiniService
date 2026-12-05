using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMSTROWarrantyPhotoTypeController.cs (2 actions) — Danh mục Loại ảnh bảo hành (Ser_MST_ROWarrantyPhotoType).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMSTROWarrantyPhotoTypeController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-ro-warranty-photo-type")]
[Produces("application/json")]
public class SerMSTROWarrantyPhotoTypeApiController(ISerMstROWarrantyPhotoTypeService svc) : ControllerBase
{
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? rowptCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 20)
        => Ok(await svc.SearchAsync(rowptCode, ft_PageIndex, ft_PageSize));

    [HttpGet("export-excel")]
    public async Task<IActionResult> ExportExcel([FromQuery] string? rowptCode)
        => File(await svc.ExportExcelCsvAsync(rowptCode), "text/csv; charset=utf-8", "Ser_MST_ROWarrantyPhotoType.csv");
}
