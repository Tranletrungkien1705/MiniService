using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMstModelAudImageController.cs (7 actions) — Danh mục ảnh kiểm tra model (Ser_Mst_ModelAudImage).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMstModelAudImageController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/ser-mst-model-aud-image")]
[Produces("application/json")]
public class SerMstModelAudImageApiController(ISerMstModelAudImageService svc) : SerWave14ControllerBase
{
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? receptionFAudType, [FromQuery] string? modelCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 20)
        => Ok(await svc.SearchAsync(receptionFAudType, modelCode, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive()
        => Ok(new { ok = true, data = await svc.GetAllActiveAsync() });

    [HttpGet("detail")]
    public async Task<IActionResult> GetDetail([FromQuery] string? receptionFAudType, [FromQuery] string? modelCode)
        => ToActionResult(await svc.GetDetailAsync(receptionFAudType, modelCode));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerMstModelAudImageDto? rq)
        => DenyIfDealer("Người dùng đại lý không có quyền tạo ảnh kiểm tra model.") ?? ToActionResult(await svc.CreateAsync(rq, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerMstModelAudImageDto? rq)
        => DenyIfDealer("Người dùng đại lý không có quyền sửa ảnh kiểm tra model.") ?? ToActionResult(await svc.UpdateAsync(rq, Actor));

    [HttpDelete]
    public async Task<IActionResult> Delete([FromQuery] string? modelCode, [FromQuery] string? receptionFAudType)
        => DenyIfDealer("Người dùng đại lý không có quyền xóa ảnh kiểm tra model.") ?? ToActionResult(await svc.DeleteAsync(receptionFAudType, modelCode));

    [HttpGet("export-excel")]
    public async Task<IActionResult> ExportExcel([FromQuery] string? receptionFAudType, [FromQuery] string? modelCode)
        => File(await svc.ExportCsvAsync(receptionFAudType, modelCode), "text/csv; charset=utf-8", "Ser_Mst_ModelAudImage.csv");
}
