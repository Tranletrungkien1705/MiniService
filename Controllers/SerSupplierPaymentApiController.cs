using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerSupplierPaymentController.cs (12 actions) — Ser_SupplierPayment + Ser_SupplierPaymentDtl.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerSupplierPaymentController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-supplier-payment")]
[Produces("application/json")]
public class SerSupplierPaymentApiController(ISerSupplierPaymentService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("seq")]
    public async Task<IActionResult> GetSeqForSupplierPayment([FromQuery] string? dealerCode)
        => Ok(new { ok = true, errorCode = "0", data = await svc.GetSeqAsync(dealerCode) });

    [HttpGet("more-info-part-dl")]
    public async Task<IActionResult> GetMoreInforPartDL([FromQuery] string? supplierId, [FromQuery] string? partCode)
        => Ok(new { ok = true, errorCode = "0", data = await svc.GetMoreInforPartDLAsync(supplierId, partCode) });

    [HttpGet("search-dl")]
    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? supplierPaymentNo, [FromQuery] string? supplierId,
        [FromQuery] string? status, [FromQuery] DateTime? createFrom, [FromQuery] DateTime? createTo,
        [FromQuery] DateTime? paymentFrom, [FromQuery] DateTime? paymentTo, [FromQuery] string? partCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(supplierPaymentNo, supplierId, status, createFrom, createTo, ft_PageIndex, ft_PageSize, paymentFrom, paymentTo, partCode));

    [HttpGet("{supplierPaymentNo}")]
    [HttpGet("{supplierPaymentNo}/dl")]
    [HttpGet("{supplierPaymentNo}/wh-dl")]
    public async Task<IActionResult> GetBySupplierPaymentNo(string supplierPaymentNo)
        => ToActionResult(await svc.GetByNoAsync(supplierPaymentNo));

    [HttpPost("create-dl")]
    public async Task<IActionResult> CreateDL([FromBody] SerSupplierPaymentRqDto? rq)
        => ToActionResult(await svc.CreateDLAsync(rq, Actor));

    [HttpPut("update-dl")]
    [HttpPost("update-dl")]
    public async Task<IActionResult> UpdateDL([FromBody] SerSupplierPaymentRqDto? rq)
        => ToActionResult(await svc.UpdateDLAsync(rq, Actor));

    [HttpDelete("{supplierPaymentNo}")]
    public async Task<IActionResult> DeleteDL(string supplierPaymentNo)
        => ToActionResult(await svc.DeleteDLAsync(supplierPaymentNo));

    [HttpPost("{supplierPaymentNo}/approve-dl")]
    [HttpPost("approve-dl")]
    public async Task<IActionResult> ApproveDL(string? supplierPaymentNo, [FromBody] SerSupplierPaymentHeaderDto? dto)
        => ToActionResult(await svc.ApproveDLAsync(supplierPaymentNo ?? dto?.SupplierPaymentNo ?? "", Actor));

    [HttpGet("export-dl")]
    [HttpGet("export-wh-dl")]
    public async Task<IActionResult> ExportDL(
        [FromQuery] string? supplierPaymentNo, [FromQuery] string? supplierId,
        [FromQuery] string? status, [FromQuery] DateTime? createFrom, [FromQuery] DateTime? createTo,
        [FromQuery] DateTime? paymentFrom, [FromQuery] DateTime? paymentTo, [FromQuery] string? partCode)
    {
        var csv = await svc.BuildExportCsvAsync(supplierPaymentNo, supplierId, status, createFrom, createTo, paymentFrom, paymentTo, partCode);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(),
            "text/csv; charset=utf-8", "Ser_SupplierPayment.csv");
    }
}
