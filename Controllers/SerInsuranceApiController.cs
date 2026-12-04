using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerInsuranceController.cs (9 actions) — Ser_Insurance (16 cột).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerInsuranceController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-insurance")]
[Produces("application/json")]
public class SerInsuranceApiController(ISerInsuranceService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    // 1. SearchHQ
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? insNo, [FromQuery] string? insVieName,
        [FromQuery] string? address, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(insNo, insVieName, address, dealerCode, false, ft_PageIndex, ft_PageSize));

    // 2. SearchDL
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? insNo, [FromQuery] string? insVieName,
        [FromQuery] string? address, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(insNo, insVieName, address, dealerCode, true, ft_PageIndex, ft_PageSize));

    // 3. GetAllActive
    [HttpGet("get-all-active")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? dealerCode)
        => Ok(await svc.GetAllActiveAsync(dealerCode));

    // 4. GetByInsNo
    [HttpGet("{insNo}")]
    public async Task<IActionResult> GetByInsNo(string insNo)
        => ToActionResult(await svc.GetByInsNoAsync(insNo));

    // 5. Create (hỗ trợ cả payload phẳng lẫn bọc Ser_Insurance theo RQ_Ser_Insurance)
    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerInsuranceDto? dto)
        => ToActionResult(await svc.CreateAsync(dto, Actor));

    [HttpPost("create-rq")]
    public async Task<IActionResult> CreateRq([FromBody] SerInsuranceRqDto? rq)
        => ToActionResult(await svc.CreateAsync(rq?.Ser_Insurance, Actor));

    // 6. Update
    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerInsuranceDto? dto)
        => ToActionResult(await svc.UpdateAsync(dto, Actor));

    [HttpPut("update-rq")]
    [HttpPost("update-rq")]
    public async Task<IActionResult> UpdateRq([FromBody] SerInsuranceRqDto? rq)
        => ToActionResult(await svc.UpdateAsync(rq?.Ser_Insurance, Actor));

    // 7. Delete
    [HttpDelete("{insNo}")]
    public async Task<IActionResult> Delete(string insNo)
        => ToActionResult(await svc.DeleteAsync(insNo));

    // 8-9. ExportHQ / ExportDL
    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ(
        [FromQuery] string? insNo, [FromQuery] string? insVieName,
        [FromQuery] string? address, [FromQuery] string? dealerCode)
    {
        var csv = await svc.BuildExportCsvAsync(insNo, insVieName, address, dealerCode, false);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(),
            "text/csv; charset=utf-8", "Quan_Ly_Hang_Bao_Hiem_HQ.csv");
    }

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL(
        [FromQuery] string? insNo, [FromQuery] string? insVieName,
        [FromQuery] string? address)
    {
        var csv = await svc.BuildExportCsvAsync(insNo, insVieName, address, null, true);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(),
            "text/csv; charset=utf-8", "Quan_Ly_Hang_Bao_Hiem_DL.csv");
    }
}
