using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 MstDealerController.cs (6 actions) — Danh mục Đại lý (Mst_Dealer).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/MstDealerController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-dealer")]
[Produces("application/json")]
public class MstDealerApiController(IMstDealerService svc) : ControllerBase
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
        [FromQuery] string? dealerCode, [FromQuery] string? dealerName, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(dealerCode, dealerName, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive()
        => Ok(await svc.GetAllActiveAsync());

    [HttpGet("of-htc")]
    public async Task<IActionResult> GetAllDealerOfHTC()
        => Ok(await svc.GetAllDealerOfHTCAsync());

    [HttpGet("for-ser-campaign-marketing")]
    public async Task<IActionResult> GetForSerCampaignMarketing()
        => Ok(await svc.GetForSerCampaignMarketingAsync());

    [HttpGet("warranty-staff-in-charge-hq")]
    public async Task<IActionResult> GetAllWarrantyStaffInChargeHQ()
        => Ok(await svc.GetAllWarrantyStaffInChargeHQAsync());

    [HttpGet("search-from-sales")]
    public async Task<IActionResult> SearchFromSales()
        => Ok(await svc.SearchFromSalesAsync());

    [HttpGet("{dealerCode}")]
    public async Task<IActionResult> GetByDealerCode(string dealerCode)
        => ToActionResult(await svc.GetByDealerCodeAsync(dealerCode));

    [HttpPost("save")]
    [HttpPut("save")]
    public async Task<IActionResult> Save([FromBody] MstDealerDto? rq)
        => ToActionResult(await svc.SaveAsync(rq, Actor));
}
