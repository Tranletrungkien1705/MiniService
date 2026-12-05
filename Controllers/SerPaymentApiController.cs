using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerPaymentController.cs (3 actions) — Báo cáo bảng kê phiếu thu nợ.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerPaymentController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-payment")]
[Produces("application/json")]
public class SerPaymentApiController(ISerPaymentService svc) : ControllerBase
{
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
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode,
        [FromQuery] DateTime? paymentFromDate,
        [FromQuery] DateTime? paymentDate,
        [FromQuery] string? paymentType,
        [FromQuery] int ft_PageIndex = 0,
        [FromQuery] int ft_PageSize = 10)
        => ToActionResult(await svc.SearchDLAsync(ResolveDealerScope(dealerCode), paymentFromDate, paymentDate, paymentType, ft_PageIndex, ft_PageSize));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL(
        [FromQuery] string? dealerCode,
        [FromQuery] DateTime? paymentFromDate,
        [FromQuery] DateTime? paymentDate,
        [FromQuery] string? paymentType)
    {
        var res = await svc.ExportSearchDLAsync(ResolveDealerScope(dealerCode), paymentFromDate, paymentDate, paymentType);
        if (!res.Ok) return ToActionResult(res);
        return File(res.Data!, "text/csv; charset=utf-8", "BangKePhieuThuNo.csv");
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL(
        [FromQuery] string? dealerCode,
        [FromQuery] DateTime? paymentFromDate,
        [FromQuery] DateTime? paymentDate,
        [FromQuery] string? paymentType)
        => ToActionResult(await svc.PrintDLAsync(ResolveDealerScope(dealerCode), paymentFromDate, paymentDate, paymentType));
}
