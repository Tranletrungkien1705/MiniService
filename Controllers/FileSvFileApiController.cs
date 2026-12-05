using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 FileSvFileController.cs &amp; FileSv_File.cs — Quản lý tệp đính kèm File Server.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/FileSvFileController.cs
/// </summary>
[ApiController]
[Route("api/v1/file-sv-file")]
[Produces("application/json")]
public class FileSvFileApiController(IFileSvFileService svc) : ControllerBase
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
        [FromQuery] string? fileId, [FromQuery] string? refNo, [FromQuery] string? refType,
        [FromQuery] string? fileFullName, [FromQuery] string? flagIsDeleted,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(fileId, refNo, refType, fileFullName, flagIsDeleted, ft_PageIndex, ft_PageSize));

    [HttpGet("by-id")]
    public async Task<IActionResult> GetByIdQuery([FromQuery] string? fileId)
        => ToActionResult(await svc.GetByFileIdAsync(fileId));

    [HttpGet("{fileId}")]
    public async Task<IActionResult> GetById(string fileId)
        => ToActionResult(await svc.GetByFileIdAsync(fileId));

    [HttpPost("create-local")]
    public async Task<IActionResult> CreateLocal([FromBody] FileSvFileRqDto? rq)
        => ToActionResult(await svc.CreateLocalAsync(rq, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] FileSvFileDto? dto)
        => ToActionResult(await svc.UpdateAsync(dto, Actor));

    [HttpDelete("{fileId}")]
    public async Task<IActionResult> Delete(string fileId)
        => ToActionResult(await svc.DeleteAsync(fileId, Actor));
}
