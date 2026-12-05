using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 NPPSearchCarController.cs (4 actions) — NPP tra cứu xe (Ser_CustomerCar).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/NPPSearchCarController.cs
/// </summary>
[ApiController]
[Route("api/v1/npp-search-car")]
[Produces("application/json")]
public class NPPSearchCarApiController(INPPSearchCarService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? isHyundai,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(dealerCode, plateNo, frameNo, isHyundai, ft_PageIndex, ft_PageSize, isWh: false));

    [HttpGet("search-wh-hq")]
    public async Task<IActionResult> SearchWHHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? isHyundai,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchHQAsync(dealerCode, plateNo, frameNo, isHyundai, ft_PageIndex, ft_PageSize, isWh: true));

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? isHyundai)
        => CsvFile(await svc.BuildExportCsvAsync(dealerCode, plateNo, frameNo, isHyundai, isWh: false), "NPPSearchCar_HQ.csv");

    [HttpGet("export-wh-hq")]
    public async Task<IActionResult> ExportWHHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? plateNo, [FromQuery] string? frameNo, [FromQuery] string? isHyundai)
        => CsvFile(await svc.BuildExportCsvAsync(dealerCode, plateNo, frameNo, isHyundai, isWh: true), "NPPSearchCar_WH_HQ.csv");

    private FileContentResult CsvFile(string csv, string fileName)
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", fileName);
}
