using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 StatusServiceAdminController.cs (SearchDL) — Màn hình theo dõi trạng thái dịch vụ cho KH (Đang sửa / Chờ giao / Tạm dừng).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/StatusServiceAdminController.cs
/// </summary>
[ApiController]
[Route("api/v1/status-service-admin")]
[Produces("application/json")]
public class StatusServiceAdminApiController(IStatusServiceAdminService svc) : SerWave14ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(ResolveDealerScope(dealerCode), ft_PageIndex, ft_PageSize));
}
