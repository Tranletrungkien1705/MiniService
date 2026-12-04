using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerOrderComplainController.cs (18 actions) — Ser_OrderComplain &amp; Ser_OrderComplainAttachFile.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerOrderComplainController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-order-complain")]
[Produces("application/json")]
public class SerOrderComplainApiController(ISerOrderComplainService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("seq")]
    public async Task<IActionResult> GetOrderComplainNo([FromQuery] string? dealerCode)
        => Ok(new { ok = true, errorCode = "0", data = await svc.GetOrderComplainNoAsync(dealerCode) });

    [HttpGet("meta")]
    public async Task<IActionResult> GetMeta()
        => Ok(new { ok = true, data = await svc.GetMetaAsync() });

    [HttpGet("part")]
    public async Task<IActionResult> GetPartCode([FromQuery] string? partCode)
        => ToActionResult(await svc.GetPartCodeAsync(partCode));

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? orderComplainNo, [FromQuery] string? orderComplainType, [FromQuery] string? dmsStatus,
        [FromQuery] string? tstStatus, [FromQuery] string? partCode, [FromQuery] string? requestOrderNo,
        [FromQuery] string? dealerCode, [FromQuery] DateTime? createFrom, [FromQuery] DateTime? createTo,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(orderComplainNo, orderComplainType, dmsStatus, tstStatus, partCode, requestOrderNo, dealerCode, createFrom, createTo, ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-hq")]
    public Task<IActionResult> SearchWHHQ(
        [FromQuery] string? orderComplainNo, [FromQuery] string? orderComplainType, [FromQuery] string? dmsStatus,
        [FromQuery] string? tstStatus, [FromQuery] string? partCode, [FromQuery] string? requestOrderNo,
        [FromQuery] string? dealerCode, [FromQuery] DateTime? createFrom, [FromQuery] DateTime? createTo,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SearchHQ(orderComplainNo, orderComplainType, dmsStatus, tstStatus, partCode, requestOrderNo, dealerCode, createFrom, createTo, ft_PageIndex, ft_PageSize);

    [HttpGet("search-dl")]
    public Task<IActionResult> SearchDL(
        [FromQuery] string? orderComplainNo, [FromQuery] string? orderComplainType, [FromQuery] string? dmsStatus,
        [FromQuery] string? tstStatus, [FromQuery] string? partCode, [FromQuery] string? requestOrderNo,
        [FromQuery] string? dealerCode, [FromQuery] DateTime? createFrom, [FromQuery] DateTime? createTo,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SearchHQ(orderComplainNo, orderComplainType, dmsStatus, tstStatus, partCode, requestOrderNo, dealerCode, createFrom, createTo, ft_PageIndex, ft_PageSize);

    [HttpGet("search-wh-dl")]
    public Task<IActionResult> SearchWHDL(
        [FromQuery] string? orderComplainNo, [FromQuery] string? orderComplainType, [FromQuery] string? dmsStatus,
        [FromQuery] string? tstStatus, [FromQuery] string? partCode, [FromQuery] string? requestOrderNo,
        [FromQuery] string? dealerCode, [FromQuery] DateTime? createFrom, [FromQuery] DateTime? createTo,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SearchHQ(orderComplainNo, orderComplainType, dmsStatus, tstStatus, partCode, requestOrderNo, dealerCode, createFrom, createTo, ft_PageIndex, ft_PageSize);

    [HttpGet("{orderComplainNo}")]
    [HttpGet("{orderComplainNo}/dl")]
    [HttpGet("{orderComplainNo}/hq")]
    [HttpGet("{orderComplainNo}/wh-dl")]
    [HttpGet("{orderComplainNo}/wh-hq")]
    public async Task<IActionResult> GetByOrderComplainNo(string orderComplainNo)
        => ToActionResult(await svc.GetByNoAsync(orderComplainNo));

    [HttpPost("create")]
    public async Task<IActionResult> CreateDL([FromBody] SerOrderComplainRqDto? rq)
        => ToActionResult(await svc.CreateDLAsync(rq, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> UpdateDL([FromBody] SerOrderComplainRqDto? rq)
        => ToActionResult(await svc.UpdateDLAsync(rq, Actor));

    [HttpDelete("{orderComplainNo}")]
    public async Task<IActionResult> DeleteDL(string orderComplainNo)
        => ToActionResult(await svc.DeleteDLAsync(orderComplainNo));

    [HttpPost("{orderComplainNo}/send-tst")]
    [HttpPost("send-tst")]
    public async Task<IActionResult> SendTSTDL(string? orderComplainNo, [FromBody] SerOrderComplainDto? dto)
        => ToActionResult(await svc.SendTstDLAsync(orderComplainNo ?? dto?.OrderComplainNo ?? "", Actor));

    [HttpGet("export-dl")]
    [HttpGet("export-hq")]
    [HttpGet("export-wh-dl")]
    [HttpGet("export-wh-hq")]
    public async Task<IActionResult> Export(
        [FromQuery] string? orderComplainNo, [FromQuery] string? orderComplainType,
        [FromQuery] string? dmsStatus, [FromQuery] string? partCode, [FromQuery] string? dealerCode)
    {
        var csv = await svc.BuildExportCsvAsync(orderComplainNo, orderComplainType, dmsStatus, partCode, dealerCode);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Ser_OrderComplain.csv");
    }
}
