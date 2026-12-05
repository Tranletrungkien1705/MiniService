using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 ReqPartPriceController.cs (11 actions) — Đề nghị cung cấp giá phụ tùng (Req_PartPrice + Req_PartPriceDtl).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/ReqPartPriceController.cs
/// </summary>
[ApiController]
[Route("api/v1/req-part-price")]
[Produces("application/json")]
public class ReqPartPriceApiController(IReqPartPriceService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "dl-user";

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
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("seq")]
    public async Task<IActionResult> GetReqPartPriceNo([FromQuery] string? dealerCode)
        => Ok(new { ok = true, reqPartPriceNo = await svc.GetReqPartPriceNoAsync(ResolveDealerScope(dealerCode)) });

    [HttpPost("create-dl")]
    public async Task<IActionResult> CreateDL([FromBody] ReqPartPriceSaveRqDto? rq)
    {
        var scoped = ResolveDealerScope(null);
        if (!string.IsNullOrWhiteSpace(scoped) && rq != null)
        {
            rq.Req_PartPrice ??= new ReqPartPriceHeaderDto();
            rq.Req_PartPrice.DealerCode = scoped;
        }
        return ToActionResult(await svc.CreateDLAsync(rq, Actor));
    }

    [HttpPut("update-dl")]
    [HttpPost("update-dl")]
    public async Task<IActionResult> UpdateDL([FromBody] ReqPartPriceSaveRqDto? rq)
        => ToActionResult(await svc.UpdateDLAsync(rq, Actor, ResolveDealerScope(null)));

    [HttpDelete("delete-dl/{reqPartPriceNo}")]
    public async Task<IActionResult> DeleteDL(string reqPartPriceNo)
        => ToActionResult(await svc.DeleteDLAsync(reqPartPriceNo, ResolveDealerScope(null)));

    [HttpPost("send-dl/{reqPartPriceNo}")]
    public async Task<IActionResult> SendDL(string reqPartPriceNo)
        => ToActionResult(await svc.SendDLAsync(reqPartPriceNo, Actor, ResolveDealerScope(null)));

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? reqPartPriceNo, [FromQuery] DateTime? createDTimeFrom, [FromQuery] DateTime? createDTimeTo,
        [FromQuery] string? dmsReqPartPriceStatus, [FromQuery] string? tstReqPartPriceStatus,
        [FromQuery] string? dmsPartCode, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(reqPartPriceNo, createDTimeFrom, createDTimeTo, dmsReqPartPriceStatus, tstReqPartPriceStatus, dmsPartCode, ResolveDealerScope(dealerCode), ft_PageIndex, ft_PageSize, isWh: false));

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL(
        [FromQuery] string? reqPartPriceNo, [FromQuery] DateTime? createDTimeFrom, [FromQuery] DateTime? createDTimeTo,
        [FromQuery] string? dmsReqPartPriceStatus, [FromQuery] string? tstReqPartPriceStatus,
        [FromQuery] string? dmsPartCode, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchDLAsync(reqPartPriceNo, createDTimeFrom, createDTimeTo, dmsReqPartPriceStatus, tstReqPartPriceStatus, dmsPartCode, ResolveDealerScope(dealerCode), ft_PageIndex, ft_PageSize, isWh: true));

    [HttpGet("by-no-dl/{reqPartPriceNo}")]
    public async Task<IActionResult> GetByReqPartPriceNoDL(string reqPartPriceNo)
        => ToActionResult(await svc.GetByNoAsync(reqPartPriceNo, isWh: false, ResolveDealerScope(null)));

    [HttpGet("by-no-wh-dl/{reqPartPriceNo}")]
    public async Task<IActionResult> GetByReqPartPriceNoWHDL(string reqPartPriceNo)
        => ToActionResult(await svc.GetByNoAsync(reqPartPriceNo, isWh: true, ResolveDealerScope(null)));

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL(
        [FromQuery] string? reqPartPriceNo, [FromQuery] DateTime? createDTimeFrom, [FromQuery] DateTime? createDTimeTo,
        [FromQuery] string? dmsReqPartPriceStatus, [FromQuery] string? tstReqPartPriceStatus,
        [FromQuery] string? dmsPartCode, [FromQuery] string? dealerCode)
        => CsvFile(await svc.BuildExportCsvAsync(reqPartPriceNo, createDTimeFrom, createDTimeTo, dmsReqPartPriceStatus, tstReqPartPriceStatus, dmsPartCode, ResolveDealerScope(dealerCode), isWh: false), "DeNghiCungCapGia_DL.csv");

    [HttpGet("export-wh-dl")]
    public async Task<IActionResult> ExportWHDL(
        [FromQuery] string? reqPartPriceNo, [FromQuery] DateTime? createDTimeFrom, [FromQuery] DateTime? createDTimeTo,
        [FromQuery] string? dmsReqPartPriceStatus, [FromQuery] string? tstReqPartPriceStatus,
        [FromQuery] string? dmsPartCode, [FromQuery] string? dealerCode)
        => CsvFile(await svc.BuildExportCsvAsync(reqPartPriceNo, createDTimeFrom, createDTimeTo, dmsReqPartPriceStatus, tstReqPartPriceStatus, dmsPartCode, ResolveDealerScope(dealerCode), isWh: true), "DeNghiCungCapGia_WH_DL.csv");

    private FileContentResult CsvFile(string csv, string fileName)
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", fileName);
}
