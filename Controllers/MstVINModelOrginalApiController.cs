using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 Mst_VINModelOrginalController.cs (8 actions) — Thiết lập nguồn gốc, model theo đầu số VIN (Mst_VINModelOrginal).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/Mst_VINModelOrginalController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-vin-model-orginal")]
[Produces("application/json")]
public class MstVINModelOrginalApiController(IMstVINModelOrginalService svc) : ControllerBase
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
        [FromQuery] string? modelCode, [FromQuery] string? keyWork, [FromQuery] string? isActive, [FromQuery] string? orginalCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(modelCode, keyWork, isActive, orginalCode, ft_PageIndex, ft_PageSize));

    [HttpGet("all-model")]
    public async Task<IActionResult> GetAllModel()
        => Ok(await svc.GetAllModelAsync());

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] MstVINModelOrginalDto? rq)
        => ToActionResult(await svc.CreateAsync(rq, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] MstVINModelOrginalDto? rq)
        => ToActionResult(await svc.UpdateAsync(rq, Actor));

    [HttpDelete("{vinCode}")]
    public async Task<IActionResult> Delete(string vinCode)
        => ToActionResult(await svc.DeleteAsync(vinCode));

    [HttpPost("delete-multiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] List<MstVINModelOrginalDto>? items)
        => ToActionResult(await svc.DeleteMultipleAsync(items));

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<MstVINModelOrginalDto>? rows)
        => ToActionResult(await svc.ImportAsync(rows, Actor));

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
    {
        var csv = svc.BuildTemplateCsv();
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Mst_VINModelOrginal_Template.csv");
    }
}
