using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 DashboardController.cs (GetDL) — Dashboard tổng hợp đại lý (Dashboard, Dashboard_Month).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/DashboardController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-dashboard")]
[Produces("application/json")]
public class DashboardApiController(IDashboardCanonicalService svc) : SerWave14ControllerBase
{
    /// <summary>Truy vấn số liệu tổng hợp xưởng dịch vụ theo ngày/tháng/quý/năm và biểu đồ 12 tháng gần nhất.</summary>
    /// <param name="dealerCode">Mã đại lý cần tra cứu (tự động ép theo phạm vi đại lý nếu không phải HQ).</param>
    [HttpGet("dl")]
    public async Task<IActionResult> GetDL([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetDLAsync(ResolveDealerScope(dealerCode)));

    /// <summary>Tình trạng xưởng lúc này cho bảng điều hành: số xe theo khâu, lệnh trễ hẹn, chờ phụ tùng, phụ tùng sắp hết, số khoang.</summary>
    [HttpGet("workshop")]
    public async Task<IActionResult> GetWorkshop([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetWorkshopAsync(ResolveDealerScope(dealerCode)));
}
