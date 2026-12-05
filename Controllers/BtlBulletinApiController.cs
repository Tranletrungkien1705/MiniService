using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 BtlBulletinController.cs (12 actions) — Btl_Bulletin + Btl_BulletinDtl + Btl_Bulletin_VIN.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/BtlBulletinController.cs
/// </summary>
[ApiController]
[Route("api/v1/btl-bulletin")]
[Produces("application/json")]
public class BtlBulletinApiController(IBtlBulletinService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? bulletinNo, [FromQuery] string? bulletinNoHMC,
        [FromQuery] string? vinNo, [FromQuery] string? serCode, [FromQuery] string? partCode,
        [FromQuery] string? isActive, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(bulletinNo, bulletinNoHMC, vinNo, serCode, partCode, isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("{bulletinId:int}")]
    [HttpGet("{bulletinId:int}/hq")]
    public async Task<IActionResult> GetByBulletinIDHQ(int bulletinId)
        => ToActionResult(await svc.GetByBulletinIDHQAsync(bulletinId));

    [HttpPost("create-hq")]
    public async Task<IActionResult> CreateHQ([FromBody] BtlBulletinRqDto? rq)
        => ToActionResult(await svc.CreateHQAsync(rq, Actor));

    [HttpPut("update-hq")]
    [HttpPost("update-hq")]
    public async Task<IActionResult> UpdateHQ([FromBody] BtlBulletinRqDto? rq)
        => ToActionResult(await svc.UpdateHQAsync(rq, Actor));

    [HttpDelete("{bulletinId:int}")]
    public async Task<IActionResult> DeleteHQ(int bulletinId)
        => ToActionResult(await svc.DeleteHQAsync(bulletinId));

    [HttpGet("{bulletinId:int}/attachment-hq")]
    public async Task<IActionResult> GetFileAttachmentHQ(int bulletinId)
        => ToActionResult(await svc.GetFileAttachmentAsync(bulletinId, true));

    [HttpGet("{bulletinId:int}/attachment-dl")]
    public async Task<IActionResult> GetFileAttachmentDL(int bulletinId)
        => ToActionResult(await svc.GetFileAttachmentAsync(bulletinId, false));

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ(
        [FromQuery] string? bulletinNo, [FromQuery] string? bulletinNoHMC, [FromQuery] string? isActive)
    {
        var csv = await svc.BuildExportCsvAsync(bulletinNo, bulletinNoHMC, isActive);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(),
            "text/csv; charset=utf-8", "Btl_Bulletin.csv");
    }

    [HttpGet("export-tpl-vin-hq")]
    public IActionResult ExportTplVINHQ()
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(svc.BuildVinTemplateCsv())).ToArray(),
            "text/csv; charset=utf-8", "Btl_Bulletin_VIN_Template.csv");

    [HttpGet("export-tpl-service-hq")]
    public IActionResult ExportTplServiceHQ()
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(svc.BuildServiceTemplateCsv())).ToArray(),
            "text/csv; charset=utf-8", "Btl_Bulletin_Service_Template.csv");

    [HttpPost("import-vin-hq")]
    public IActionResult ImportExVINHQ([FromBody] List<BtlBulletinVinDto>? vins)
        => ToActionResult(svc.ValidateImportVin(vins));

    [HttpPost("import-service-hq")]
    public IActionResult ImportExServiceHQ([FromBody] List<BtlBulletinDtlDto>? dtls)
        => ToActionResult(svc.ValidateImportService(dtls));
}
