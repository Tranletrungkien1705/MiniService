using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerInsuranceContractController.cs (9 actions) — Hợp đồng bảo hiểm (Ser_InsuranceContract).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerInsuranceContractController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-insurance-contract")]
[Produces("application/json")]
public class SerInsuranceContractApiController(ISerInsuranceContractService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    private string? ResolveDealerScope(string? queryDealerCode)
    {
        var claimDealer = User?.FindFirst("dealerCode")?.Value ?? Request?.Headers["X-Dealer-Code"].FirstOrDefault();
        return !string.IsNullOrWhiteSpace(claimDealer) && !string.Equals(claimDealer, "HTC", StringComparison.OrdinalIgnoreCase)
            ? claimDealer.Trim()
            : queryDealerCode;
    }

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        409 => Conflict(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? inContractNo, [FromQuery] string? insNo, [FromQuery] string? insVieName, [FromQuery] string? dealerCode, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        if (ResolveDealerScope(null) != null)
            return StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền truy cập endpoint HQ." });
        return Ok(await svc.SearchHQAsync(inContractNo, insNo, insVieName, dealerCode, isActive, ft_PageIndex, ft_PageSize));
    }

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? inContractNo, [FromQuery] string? insNo, [FromQuery] string? insVieName, [FromQuery] string? dealerCode, [FromQuery] string? isActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(inContractNo, insNo, insVieName, ResolveDealerScope(dealerCode), isActive, ft_PageIndex, ft_PageSize));

    [HttpGet("for-ro-dl")]
    public async Task<IActionResult> GetByInsNoForRODL(
        [FromQuery] string? insNo, [FromQuery] int? cusId, [FromQuery] int? carId, [FromQuery] decimal? insuranceAmount, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByInsNoForRODLAsync(insNo, cusId, carId, insuranceAmount, ResolveDealerScope(dealerCode)));

    [HttpPost("create-dl")]
    public async Task<IActionResult> CreateDL([FromBody] SerInsuranceContractDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateDLAsync(rq, scoped, Actor));
    }

    [HttpPut("update-dl")]
    [HttpPost("update-dl")]
    public async Task<IActionResult> UpdateDL([FromBody] SerInsuranceContractDto? rq)
    {
        var scoped = ResolveDealerScope(rq?.DealerCode);
        return ToActionResult(await svc.UpdateDLAsync(rq, scoped, Actor));
    }

    [HttpDelete("{inContractId:int}")]
    public async Task<IActionResult> DeleteDL(int inContractId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteDLAsync(inContractId, ResolveDealerScope(dealerCode), Actor));

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<SerInsuranceContractDto>? rows, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.ImportAsync(rows, ResolveDealerScope(dealerCode), Actor));

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => File(svc.ExportTemplateCsv(), "text/csv; charset=utf-8", "Ser_InsuranceContract_Template.csv");

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] string? inContractNo, [FromQuery] string? insNo, [FromQuery] string? dealerCode, [FromQuery] string? isActive)
        => File(await svc.ExportCsvAsync(inContractNo, insNo, ResolveDealerScope(dealerCode), isActive, dealerExact: true), "text/csv; charset=utf-8", "Ser_InsuranceContract.csv");
}
