using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

public abstract class SerWave14ControllerBase : ControllerBase
{
    protected string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    protected string? ResolveDealerScope(string? queryDealerCode = null)
    {
        var claimDealer = User?.FindFirst("dealerCode")?.Value ?? Request?.Headers["X-Dealer-Code"].FirstOrDefault();
        return !string.IsNullOrWhiteSpace(claimDealer) && !string.Equals(claimDealer, "HTC", StringComparison.OrdinalIgnoreCase)
            ? claimDealer.Trim().ToUpperInvariant()
            : queryDealerCode;
    }

    protected IActionResult? DenyIfDealer(string message = "Người dùng đại lý không có quyền truy cập endpoint HQ.")
        => ResolveDealerScope() != null
            ? StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = message })
            : null;

    protected IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        409 => Conflict(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };
}

/// <summary>
/// Port 1:1 SerCustomerCare24hController.cs (9 actions) — Chăm sóc khách hàng 24h (Ser_CustomerCare24h).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerCustomerCare24hController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-customer-care-24h")]
[Produces("application/json")]
public class SerCustomerCare24hApiController(ISerCustomerCare24hService svc) : SerWave14ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? status,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(ResolveDealerScope(dealerCode), cusName, plateNo, frameNo, status, isWarehouse: false, ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL(
        [FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? status,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(ResolveDealerScope(dealerCode), cusName, plateNo, frameNo, status, isWarehouse: true, ft_PageIndex, ft_PageSize));

    [HttpGet("by-id-dl/{cusCareId:int}")]
    public async Task<IActionResult> GetByCusCareIDDL(int cusCareId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByIdAsync(cusCareId, ResolveDealerScope(dealerCode), isWarehouse: false));

    [HttpGet("by-id-wh-dl/{cusCareId:int}")]
    public async Task<IActionResult> GetByCusCareIDWHDL(int cusCareId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByIdAsync(cusCareId, ResolveDealerScope(dealerCode), isWarehouse: true));

    [HttpPut("update-contacted-need-fb-dl")]
    [HttpPost("update-contacted-need-fb-dl")]
    public async Task<IActionResult> UpdateContactedINeedFBDL([FromBody] SerCustomerCareSurveyDto? rq)
        => ToActionResult(await svc.UpdateStatusAsync(rq, ResolveDealerScope(), "CINFB", Actor));

    [HttpPut("update-contacted-fb-dl")]
    [HttpPost("update-contacted-fb-dl")]
    public async Task<IActionResult> UpdateContactedIFNoBDL([FromBody] SerCustomerCareSurveyDto? rq)
        => ToActionResult(await svc.UpdateStatusAsync(rq, ResolveDealerScope(), "CIFB", Actor));

    [HttpPut("update-reject-dl")]
    [HttpPost("update-reject-dl")]
    public async Task<IActionResult> UpdateRejectDL([FromBody] SerCustomerCareSurveyDto? rq)
        => ToActionResult(await svc.UpdateStatusAsync(rq, ResolveDealerScope(), "REJ", Actor));

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? status)
        => File(await svc.ExportCsvAsync(ResolveDealerScope(dealerCode), cusName, plateNo, frameNo, status, isWarehouse: false), "text/csv; charset=utf-8", "Ser_CustomerCare24h_DL.csv");

    [HttpGet("export-wh-dl")]
    public async Task<IActionResult> ExportWHDL([FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? status)
        => File(await svc.ExportCsvAsync(ResolveDealerScope(dealerCode), cusName, plateNo, frameNo, status, isWarehouse: true), "text/csv; charset=utf-8", "Ser_CustomerCare24h_WHDL.csv");
}
