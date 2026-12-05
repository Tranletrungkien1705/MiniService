using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMstSupplierController.cs (13 actions) — Ser_Mst_Supplier (14 cột).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMstSupplierController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-supplier")]
[Produces("application/json")]
public class SerMstSupplierApiController(ISerMstSupplierService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-hq")]
    [HttpGet("search-dl")]
    public async Task<IActionResult> Search(
        [FromQuery] string? supplierCode, [FromQuery] string? supplierName,
        [FromQuery] string? address, [FromQuery] string? dealerCode, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(supplierCode, supplierName, dealerCode, isActive, ft_PageIndex, ft_PageSize, address));

    [HttpGet("all-active")]
    [HttpGet("all-active-dl")]
    [HttpGet("by-dealer-dl")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? dealerCode)
        => Ok(new { ok = true, errorCode = "0", data = await svc.GetAllActiveAsync(dealerCode) });

    [HttpGet("for-order-part-dl")]
    public async Task<IActionResult> GetForSerOrderPartDL([FromQuery] string? dealerCode)
        => Ok(new { ok = true, errorCode = "0", data = await svc.GetForSerOrderPartDLAsync(dealerCode) });

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerMstSupplierDto? dto)
        => ToActionResult(await svc.CreateAsync(dto, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerMstSupplierDto? dto)
        => ToActionResult(await svc.UpdateAsync(dto, Actor));

    [HttpDelete("{supplierId}")]
    public async Task<IActionResult> Delete(string supplierId, [FromQuery] string? supplierCode)
        => ToActionResult(await svc.DeleteAsync(supplierId, supplierCode));

    [HttpGet("export-hq")]
    [HttpGet("export-dl")]
    public async Task<IActionResult> Export(
        [FromQuery] string? supplierCode, [FromQuery] string? supplierName,
        [FromQuery] string? address, [FromQuery] string? dealerCode, [FromQuery] string? isActive)
    {
        var csv = await svc.BuildExportCsvAsync(supplierCode, supplierName, dealerCode, isActive, address);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(),
            "text/csv; charset=utf-8", "Ser_Mst_Supplier.csv");
    }

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(svc.BuildTemplateCsv())).ToArray(),
            "text/csv; charset=utf-8", "Ser_Mst_Supplier_Template.csv");

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<SerMstSupplierDto>? rows)
        => ToActionResult(await svc.ImportAsync(rows, Actor));
}
