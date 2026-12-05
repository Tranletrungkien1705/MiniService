using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 DealerHistoryShareMngController.cs (8 actions) — Lịch sử sửa chữa chia sẻ liên đại lý &amp; Khiếu nại iCIC.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/DealerHistoryShareMngController.cs
/// </summary>
[ApiController]
[Route("api/v1/dealer-history-share")]
[Produces("application/json")]
public class DealerHistoryShareMngApiController(IDealerHistoryShareMngService svc) : ControllerBase
{
    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        var r = await svc.SearchAsync(plateNo, frameNo, ft_PageIndex, ft_PageSize, "DL");
        return r.Ok ? Ok(r.Data) : ToActionResult(r);
    }

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL([FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        var r = await svc.SearchAsync(plateNo, frameNo, ft_PageIndex, ft_PageSize, "WHDL");
        return r.Ok ? Ok(r.Data) : ToActionResult(r);
    }

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        var r = await svc.SearchAsync(plateNo, frameNo, ft_PageIndex, ft_PageSize, "HQ");
        return r.Ok ? Ok(r.Data) : ToActionResult(r);
    }

    [HttpGet("search-wh-hq")]
    public async Task<IActionResult> SearchWHHQ([FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        var r = await svc.SearchAsync(plateNo, frameNo, ft_PageIndex, ft_PageSize, "WHHQ");
        return r.Ok ? Ok(r.Data) : ToActionResult(r);
    }

    [HttpGet("claims-by-plate-hq")]
    public async Task<IActionResult> GetListClaimByPlateNoHQ([FromQuery] string? plateNo)
        => ToActionResult(await svc.GetListClaimByPlateNoHQAsync(plateNo));

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExporExcelDL([FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? flagDataWH)
    {
        var r = await svc.BuildExportCsvAsync(plateNo, frameNo, flagDataWH, "DL");
        if (!r.Ok) return ToActionResult(r);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(r.Data!)).ToArray(), "text/csv; charset=utf-8", "DealerHistoryShare_DL.csv");
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExporExcelHQ([FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? flagDataWH)
    {
        var r = await svc.BuildExportCsvAsync(plateNo, frameNo, flagDataWH, "HQ");
        if (!r.Ok) return ToActionResult(r);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(r.Data!)).ToArray(), "text/csv; charset=utf-8", "DealerHistoryShare_HQ.csv");
    }

    [HttpGet("export-claims-hq")]
    public async Task<IActionResult> ExporExcelListClaimByPlateNoHQ([FromQuery] string? plateNo)
    {
        var csv = await svc.BuildExportClaimsCsvAsync(plateNo);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Claim_ByPlateNo_HQ.csv");
    }
}
