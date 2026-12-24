using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerCampaignMarketingController.cs (17 actions) — Ser_CampaignMarketing + 5 bảng con.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerCampaignMarketingController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-campaign-marketing")]
[Produces("application/json")]
public class SerCampaignMarketingApiController(ISerCampaignMarketingService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("seq")]
    public async Task<IActionResult> GetCamMarketingNo()
        => Ok(new { ok = true, errorCode = "0", data = await svc.GetSeqAsync() });

    [HttpGet("search-hq")]
    [HttpGet("search-wh-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? camMarketingNo, [FromQuery] string? camMarketingName,
        [FromQuery] string? conditionDealer, [FromQuery] string? status,
        [FromQuery] DateTime? effFrom, [FromQuery] DateTime? effTo,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(camMarketingNo, camMarketingName, conditionDealer, status, effFrom, effTo, ft_PageIndex, ft_PageSize));

    [HttpGet("search-dl")]
    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? camMarketingNo, [FromQuery] string? camMarketingName,
        [FromQuery] string? conditionDealer,
        [FromQuery] DateTime? effFrom, [FromQuery] DateTime? effTo,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(camMarketingNo, camMarketingName, conditionDealer, "A", effFrom, effTo, ft_PageIndex, ft_PageSize));

    [HttpGet("{camMarketingNo}")]
    [HttpGet("{camMarketingNo}/hq")]
    [HttpGet("{camMarketingNo}/dl")]
    [HttpGet("{camMarketingNo}/wh-hq")]
    [HttpGet("{camMarketingNo}/wh-dl")]
    public async Task<IActionResult> GetByCamMarketingNo(string camMarketingNo)
        => ToActionResult(await svc.GetByNoAsync(camMarketingNo));

    [HttpPost("create-hq")]
    public async Task<IActionResult> CreateHQ([FromBody] SerCampaignMarketingRqDto? rq)
        => ToActionResult(await svc.CreateHQAsync(rq, Actor));

    [HttpPut("update-hq")]
    [HttpPost("update-hq")]
    public async Task<IActionResult> UpdateHQ([FromBody] SerCampaignMarketingRqDto? rq)
        => ToActionResult(await svc.UpdateHQAsync(rq, Actor));

    [HttpPost("{camMarketingNo}/approve-hq")]
    [HttpPost("approve-hq")]
    public async Task<IActionResult> ApproveHQ(string? camMarketingNo, [FromBody] SerCampaignMarketingDto? dto)
        => ToActionResult(await svc.ApproveHQAsync(camMarketingNo ?? dto?.CamMarketingNo ?? "", Actor));

    [HttpPost("{camMarketingNo}/stop-hq")]
    public async Task<IActionResult> StopHQ(string camMarketingNo)
        => ToActionResult(await svc.StopHQAsync(camMarketingNo, Actor));

    [HttpDelete("{camMarketingNo}")]
    public async Task<IActionResult> DeleteHQ(string camMarketingNo)
        => ToActionResult(await svc.DeleteHQAsync(camMarketingNo));

    [HttpGet("export-vin-template")]
    public IActionResult ExportVinTemplate()
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(svc.BuildVinTemplateCsv())).ToArray(), "text/csv; charset=utf-8", "ImportVINChienDich.csv");

    [HttpGet("export-part-template")]
    public IActionResult ExportPartTemplate()
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(svc.BuildPartTemplateCsv())).ToArray(), "text/csv; charset=utf-8", "ImportPhuTungChienDich.csv");

    [HttpPost("import-vin")]
    public IActionResult ImportVin([FromBody] List<string>? vins)
        => ToActionResult(svc.ValidateImportVin(vins));

    [HttpPost("import-part")]
    public IActionResult ImportPart([FromBody] List<SerCampaignMarketingPartDto>? parts)
        => ToActionResult(svc.ValidateImportPart(parts));
}
