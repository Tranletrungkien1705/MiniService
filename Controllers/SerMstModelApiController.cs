using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMstModelController.cs (10 actions) — Model xe theo đại lý (Ser_Mst_Model).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMstModelController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-model")]
[Produces("application/json")]
public class SerMstModelApiController(ISerMstModelService svc) : ControllerBase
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
        [FromQuery] string? tradeMarkCode, [FromQuery] string? modelName,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(tradeMarkCode, modelName, ft_PageIndex, ft_PageSize));

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? tradeMarkCode, [FromQuery] string? modelName, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(tradeMarkCode, modelName, ResolveDealerScope(dealerCode), ft_PageIndex, ft_PageSize));

    [HttpGet("by-id/{modelId:int}")]
    public async Task<IActionResult> GetByModelID(int modelId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByModelIDAsync(modelId, ResolveDealerScope(dealerCode)));

    [HttpGet("by-trademark/{tradeMarkCode?}")]
    public async Task<IActionResult> GetByTradeMarkCode(string? tradeMarkCode, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByTradeMarkCodeAsync(tradeMarkCode, ResolveDealerScope(dealerCode)));

    [HttpPost("create-dl")]
    public async Task<IActionResult> CreateDL([FromBody] SerMstModelDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.CreateDLAsync(rq, Actor));
    }

    [HttpPut("update-dl")]
    [HttpPost("update-dl")]
    public async Task<IActionResult> UpdateDL([FromBody] SerMstModelDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null) rq.DealerCode = scoped;
        return ToActionResult(await svc.UpdateDLAsync(rq, Actor));
    }

    [HttpDelete("delete-dl/{modelId:int}")]
    public async Task<IActionResult> DeleteDL(int modelId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.DeleteDLAsync(modelId, ResolveDealerScope(dealerCode), Actor));

    [HttpPost("import-dl")]
    public async Task<IActionResult> ImportDL([FromBody] List<SerMstModelDto>? rows, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.ImportDLAsync(rows, ResolveDealerScope(dealerCode), Actor));

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
        => File(svc.ExportTemplateCsv(), "text/csv; charset=utf-8", "Ser_Mst_Model_Template.csv");

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportExcelDL([FromQuery] string? tradeMarkCode, [FromQuery] string? modelName, [FromQuery] string? dealerCode)
        => File(await svc.ExportCsvDLAsync(tradeMarkCode, modelName, ResolveDealerScope(dealerCode)), "text/csv; charset=utf-8", "Ser_Mst_Model_DL.csv");
}
