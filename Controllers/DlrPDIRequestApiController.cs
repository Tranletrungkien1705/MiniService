using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 DlrPDIRequestController.cs (13 actions) — Yêu cầu PDI giao xe từ DMS Sales.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/DlrPDIRequestController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/dlr-pdi-request")]
[Produces("application/json")]
public class DlrPDIRequestApiController(IDlrPDIRequestService svc) : ControllerBase
{
    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? dlrPDIReqNo,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] string? vin, [FromQuery] string? dlrContractNo, [FromQuery] string? dlrPDIReqStatus,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(dealerCode, dlrPDIReqNo, createdDateFrom, createdDateTo, vin, dlrContractNo, dlrPDIReqStatus, isHq: false, isWh: false, ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL(
        [FromQuery] string? dealerCode, [FromQuery] string? dlrPDIReqNo,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] string? vin, [FromQuery] string? dlrContractNo, [FromQuery] string? dlrPDIReqStatus,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(dealerCode, dlrPDIReqNo, createdDateFrom, createdDateTo, vin, dlrContractNo, dlrPDIReqStatus, isHq: false, isWh: true, ft_PageIndex, ft_PageSize));

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? dlrPDIReqNo,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] string? vin, [FromQuery] string? dlrContractNo, [FromQuery] string? dlrPDIReqStatus,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(dealerCode, dlrPDIReqNo, createdDateFrom, createdDateTo, vin, dlrContractNo, dlrPDIReqStatus, isHq: true, isWh: false, ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-hq")]
    public async Task<IActionResult> SearchWHHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? dlrPDIReqNo,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] string? vin, [FromQuery] string? dlrContractNo, [FromQuery] string? dlrPDIReqStatus,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(dealerCode, dlrPDIReqNo, createdDateFrom, createdDateTo, vin, dlrContractNo, dlrPDIReqStatus, isHq: true, isWh: true, ft_PageIndex, ft_PageSize));

    [HttpGet("by-no-dl")]
    public async Task<IActionResult> GetByDlrPDIReqNoDL([FromQuery] string? dlrPDIReqNo, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByDlrPDIReqNoAsync(dlrPDIReqNo, dealerCode, isHq: false, isWh: false));

    [HttpGet("by-no-wh-dl")]
    public async Task<IActionResult> GetByDlrPDIReqNoWHDL([FromQuery] string? dlrPDIReqNo, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByDlrPDIReqNoAsync(dlrPDIReqNo, dealerCode, isHq: false, isWh: true));

    [HttpGet("by-no-hq")]
    public async Task<IActionResult> GetByDlrPDIReqNoHQ([FromQuery] string? dlrPDIReqNo)
        => ToActionResult(await svc.GetByDlrPDIReqNoAsync(dlrPDIReqNo, null, isHq: true, isWh: false));

    [HttpGet("by-no-wh-hq")]
    public async Task<IActionResult> GetByDlrPDIReqNoWHHQ([FromQuery] string? dlrPDIReqNo)
        => ToActionResult(await svc.GetByDlrPDIReqNoAsync(dlrPDIReqNo, null, isHq: true, isWh: true));

    [HttpGet("get-ro-for-create-dl")]
    [HttpPost("get-ro-for-create-dl")]
    public async Task<IActionResult> GetROForCreateDL([FromQuery] string? dlrPDIReqNo, [FromQuery] string? vin, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetROForCreateDLAsync(dlrPDIReqNo, vin, dealerCode));

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? dealerCode, [FromQuery] string? dlrPDIReqNo, [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo, [FromQuery] string? vin, [FromQuery] string? dlrContractNo, [FromQuery] string? dlrPDIReqStatus)
        => CsvFile(await svc.BuildExportCsvAsync(dealerCode, dlrPDIReqNo, createdDateFrom, createdDateTo, vin, dlrContractNo, dlrPDIReqStatus, isHq: false, isWh: false), "Dlr_PDIRequest_DL.csv");

    [HttpGet("export-wh-dl")]
    public async Task<IActionResult> ExportWHDL([FromQuery] string? dealerCode, [FromQuery] string? dlrPDIReqNo, [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo, [FromQuery] string? vin, [FromQuery] string? dlrContractNo, [FromQuery] string? dlrPDIReqStatus)
        => CsvFile(await svc.BuildExportCsvAsync(dealerCode, dlrPDIReqNo, createdDateFrom, createdDateTo, vin, dlrContractNo, dlrPDIReqStatus, isHq: false, isWh: true), "Dlr_PDIRequest_WHDL.csv");

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? dealerCode, [FromQuery] string? dlrPDIReqNo, [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo, [FromQuery] string? vin, [FromQuery] string? dlrContractNo, [FromQuery] string? dlrPDIReqStatus)
        => CsvFile(await svc.BuildExportCsvAsync(dealerCode, dlrPDIReqNo, createdDateFrom, createdDateTo, vin, dlrContractNo, dlrPDIReqStatus, isHq: true, isWh: false), "Dlr_PDIRequest_HQ.csv");

    [HttpGet("export-wh-hq")]
    public async Task<IActionResult> ExportWHHQ([FromQuery] string? dealerCode, [FromQuery] string? dlrPDIReqNo, [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo, [FromQuery] string? vin, [FromQuery] string? dlrContractNo, [FromQuery] string? dlrPDIReqStatus)
        => CsvFile(await svc.BuildExportCsvAsync(dealerCode, dlrPDIReqNo, createdDateFrom, createdDateTo, vin, dlrContractNo, dlrPDIReqStatus, isHq: true, isWh: true), "Dlr_PDIRequest_WHHQ.csv");

    private FileContentResult CsvFile(string csv, string fileName)
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", fileName);
}
