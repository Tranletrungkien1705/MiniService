using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMstFilePathVideoController.cs (7 actions) — Danh mục video hướng dẫn (Ser_Mst_FilePathVideo).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMstFilePathVideoController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/ser-mst-file-path-video")]
[Produces("application/json")]
public class SerMstFilePathVideoApiController(ISerMstFilePathVideoService svc) : SerWave14ControllerBase
{
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? filePathVideoCode, [FromQuery] string? filePathVideoName, [FromQuery] string? flagActive, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 20)
        => Ok(await svc.SearchAsync(filePathVideoCode, filePathVideoName, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive()
        => Ok(new { ok = true, data = await svc.GetAllActiveAsync() });

    [HttpGet("by-code/{filePathVideoCode?}")]
    public async Task<IActionResult> GetByFilePathVideoCode(string? filePathVideoCode)
        => ToActionResult(await svc.GetByCodeAsync(filePathVideoCode));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerMstFilePathVideoDto? rq)
        => DenyIfDealer("Người dùng đại lý không có quyền tạo danh mục video.") ?? ToActionResult(await svc.CreateAsync(rq, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerMstFilePathVideoDto? rq)
        => DenyIfDealer("Người dùng đại lý không có quyền sửa danh mục video.") ?? ToActionResult(await svc.UpdateAsync(rq, Actor));

    [HttpDelete("{filePathVideoCode}")]
    public async Task<IActionResult> Delete(string filePathVideoCode)
        => DenyIfDealer("Người dùng đại lý không có quyền xóa danh mục video.") ?? ToActionResult(await svc.DeleteAsync(filePathVideoCode));

    [HttpGet("export-excel")]
    public async Task<IActionResult> ExportExcel([FromQuery] string? filePathVideoCode, [FromQuery] string? filePathVideoName, [FromQuery] string? flagActive)
        => File(await svc.ExportCsvAsync(filePathVideoCode, filePathVideoName, flagActive), "text/csv; charset=utf-8", "Ser_Mst_FilePathVideo.csv");
}
