using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerSupplierDebitPaymentController.cs (10 actions) — Quản lý công nợ &amp; chi trả nhà cung cấp.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerSupplierDebitPaymentController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-supplier-debit-payment")]
[Produces("application/json")]
public class SerSupplierDebitPaymentApiController(ISerSupplierDebitPaymentService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "dl-user";

    private string? ResolveDealerScope(string? queryDealerCode)
    {
        var claimDealer = User?.FindFirst("dealerCode")?.Value ?? Request?.Headers["X-Dealer-Code"].FirstOrDefault();
        return !string.IsNullOrWhiteSpace(claimDealer) && !string.Equals(claimDealer, "HTC", StringComparison.OrdinalIgnoreCase)
            ? claimDealer.Trim().ToUpperInvariant()
            : queryDealerCode?.Trim().ToUpperInvariant();
    }

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        409 => Conflict(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-dl")]
    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? supplierName, [FromQuery] string? isDebit,
        [FromQuery] string? supplierCode, [FromQuery] int? supplierId,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(ResolveDealerScope(dealerCode), supplierName, isDebit, ft_PageIndex, ft_PageSize, supplierCode, supplierId));

    [HttpGet("by-supplier/{supplierId:int}")]
    [HttpGet("by-supplier-wh/{supplierId:int}")]
    public async Task<IActionResult> GetBySupplierIdDL(int supplierId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetBySupplierIdDLAsync(supplierId, ResolveDealerScope(dealerCode)));

    [HttpPost("create-dl")]
    public async Task<IActionResult> CreateDL([FromBody] SerDebitPaymentCreateDto? rq)
    {
        var scoped = ResolveDealerScope(rq?.DealerCode);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateDLAsync(rq, scoped, Actor));
    }

    [HttpPut("update-dl")]
    [HttpPost("update-dl")]
    public async Task<IActionResult> UpdateDL([FromBody] SerDebitPaymentCreateDto? rq)
    {
        var scoped = ResolveDealerScope(rq?.DealerCode);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.UpdateDLAsync(rq, scoped, Actor));
    }

    [HttpDelete("{paymentId:int}")]
    public async Task<IActionResult> DeleteDL(int paymentId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteDLAsync(paymentId, ResolveDealerScope(dealerCode)));

    [HttpDelete("debit/{cusDebitId:int}")]
    public async Task<IActionResult> DeleteDebitDL(int cusDebitId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteDebitDLAsync(cusDebitId, ResolveDealerScope(dealerCode)));

    [HttpGet("print/{paymentId:int}")]
    [HttpGet("print-wh/{paymentId:int}")]
    public async Task<IActionResult> PrintDL(int paymentId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.PrintDLAsync(paymentId, ResolveDealerScope(dealerCode)));
}
