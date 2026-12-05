using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 MstCompartmentController.cs (5 actions) — Mst_Compartment.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/MstCompartmentController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-compartment")]
[Produces("application/json")]
public class MstCompartmentApiController(IMstCompartmentService svc) : ControllerBase
{
    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? keyWord, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(keyWord, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("by-code")]
    public async Task<IActionResult> GetByCompartmentCodeQuery([FromQuery] string? compartmentCode)
        => ToActionResult(await svc.GetByCompartmentCodeAsync(compartmentCode));

    [HttpGet("{compartmentCode}")]
    public async Task<IActionResult> GetByCompartmentCode(string compartmentCode)
        => ToActionResult(await svc.GetByCompartmentCodeAsync(compartmentCode));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive()
        => Ok(await svc.GetAllActiveAsync());

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
    {
        var csv = svc.BuildTemplateCsv();
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Mst_Compartment_Template.csv");
    }

    [HttpGet("export")]
    public async Task<IActionResult> ExportExcel([FromQuery] string? keyWord, [FromQuery] string? flagActive)
    {
        var csv = await svc.BuildExportCsvAsync(keyWord, flagActive);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Mst_Compartment.csv");
    }
}
