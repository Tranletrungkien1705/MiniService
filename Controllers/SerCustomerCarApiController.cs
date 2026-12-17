using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerCustomerCarController.cs (13 actions) — Khách hàng &amp; Xe, tra cứu công khai, lịch sử sửa chữa, truy vấn hội viên &amp; chiến dịch.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerCustomerCarController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/ser-customer-car")]
[Produces("application/json")]
public class SerCustomerCarApiController(ISerCustomerCarCanonicalService svc) : SerWave14ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? phone,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(ResolveDealerScope(dealerCode), cusName, plateNo, frameNo, phone, includeInactive: false, ft_PageIndex, ft_PageSize));

    [HttpGet("search-all-dl")]
    public async Task<IActionResult> SearchAllDL(
        [FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? phone,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(ResolveDealerScope(dealerCode), cusName, plateNo, frameNo, phone, includeInactive: true, ft_PageIndex, ft_PageSize));

    [HttpGet("by-cus-id-dl/{cusId:int}")]
    public async Task<IActionResult> GetByCusIDDL(int cusId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByCusIdDLAsync(cusId, ResolveDealerScope(dealerCode)));

    [HttpGet("search-public-dl")]
    public async Task<IActionResult> SearchPublicDL([FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => ToActionResult(await svc.SearchPublicAsync(plateNo, frameNo, allStatus: false, ft_PageIndex, ft_PageSize));

    [HttpGet("search-public-all-dl")]
    public async Task<IActionResult> SearchPublicAllDL([FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => ToActionResult(await svc.SearchPublicAsync(plateNo, frameNo, allStatus: true, ft_PageIndex, ft_PageSize));

    [HttpGet("repair-history-dl")]
    public async Task<IActionResult> GetRepairHistoryDL([FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? dealerCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => ToActionResult(await svc.GetRepairHistoryDLAsync(plateNo, frameNo, ResolveDealerScope(dealerCode), isWh: false, ft_PageIndex, ft_PageSize));

    [HttpGet("repair-history-wh-dl")]
    public async Task<IActionResult> GetRepairHistoryWHDL([FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? dealerCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => ToActionResult(await svc.GetRepairHistoryDLAsync(plateNo, frameNo, ResolveDealerScope(dealerCode), isWh: true, ft_PageIndex, ft_PageSize));

    [HttpGet("dl/{cusId:int}")]
    public async Task<IActionResult> GetDL(int cusId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetDLAsync(cusId, ResolveDealerScope(dealerCode)));

    [HttpGet("check-truy-van-dl")]
    public async Task<IActionResult> CheckTruyVanDL([FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.CheckTruyVanDLAsync(plateNo, frameNo, ResolveDealerScope(dealerCode)));

    [HttpGet("search-for-camp-dl")]
    public async Task<IActionResult> SearchForCampDL(
        [FromQuery] string? dealerCode, [FromQuery] string? cusName, [FromQuery] string? cusAddress, [FromQuery] string? plateNo,
        [FromQuery] string? tradeMarkCode, [FromQuery] string? modelId, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchForCampDLAsync(ResolveDealerScope(dealerCode), cusName, cusAddress, plateNo, tradeMarkCode, modelId, ft_PageIndex, ft_PageSize));

    [HttpGet("export-repair-history-dl")]
    public async Task<IActionResult> ExportRepairHistoryDL([FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? dealerCode)
    {
        var r = await svc.ExportRepairHistoryDLAsync(plateNo, frameNo, ResolveDealerScope(dealerCode));
        return r.Ok
            ? File(r.Data!, "text/csv; charset=utf-8", "SerCustomerCar_RepairHistory.csv")
            : ToActionResult(r);
    }

    [HttpPost("save-dl")]
    [HttpPut("save-dl")]
    public async Task<IActionResult> SaveDL([FromBody] SerCustomerCarSaveDto? rq)
        => ToActionResult(await svc.SaveDLAsync(rq, ResolveDealerScope(), Actor));

    [HttpDelete("dl/{cusId:int}")]
    public async Task<IActionResult> DeleteDL(int cusId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteDLAsync(cusId, ResolveDealerScope(dealerCode)));
}
