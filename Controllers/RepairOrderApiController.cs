using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 RepairOrderController.cs (16 actions: 14 biểu mẫu in PDF/ReportBro + ExportExcelSerRODL + ExportWordSerRODL).
/// Tách route riêng khỏi RoController (/RO) và SerROApiController (/api/v1/ser-ro).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/RepairOrderController.cs
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/repair-order")]
[Produces("application/json")]
public class RepairOrderApiController(IRepairOrderPrintService svc) : SerWave14ControllerBase
{
    private string? ScopeFor(RepairOrderPrintRqDto? rq) => ResolveDealerScope(rq?.Ser_RO?.DealerCode);

    [HttpGet("templates")]
    public IActionResult GetTemplates()
        => Ok(new
        {
            ok = true,
            data = RepairOrderPrintService.Specs.Values.Select(s => new
            {
                action = s.ActionName,
                tempPrintType = s.TempPrintType,
                payloadKind = s.PayloadKind,
                title = s.TitleVi
            })
        });

    [HttpPost("print-ser-ro-dl")]
    public async Task<IActionResult> PrintSerRODL([FromBody] RepairOrderPrintRqDto? rq)
        => ToActionResult(await svc.BuildPrintAsync("PrintSerRODL", rq, ScopeFor(rq)));

    [HttpPost("print-ser-ro-pdi-font-dl")]
    public async Task<IActionResult> PrintSerROPDIFontDL([FromBody] RepairOrderPrintRqDto? rq)
        => ToActionResult(await svc.BuildPrintAsync("PrintSerROPDIFontDL", rq, ScopeFor(rq)));

    [HttpPost("print-ser-ro-phieu-tieu-chuan-doan-dl")]
    public async Task<IActionResult> PrintSerROPhieuTieuChuanDoanDL([FromBody] RepairOrderPrintRqDto? rq)
        => ToActionResult(await svc.BuildPrintAsync("PrintSerROPhieuTieuChuanDoanDL", rq, ScopeFor(rq)));

    [HttpPost("print-ser-ro-phieu-check-sheet-bao-duong-dl")]
    public async Task<IActionResult> PrintSerROPhieuCheckSheetBaoDuongDL([FromBody] RepairOrderPrintRqDto? rq)
        => ToActionResult(await svc.BuildPrintAsync("PrintSerROPhieuCheckSheetBaoDuongDL", rq, ScopeFor(rq)));

    [HttpPost("print-ser-ro-phieu-check-sheet-bao-duong-ev-dl")]
    public async Task<IActionResult> PrintSerROPhieuCheckSheetBaoDuongEVDL([FromBody] RepairOrderPrintRqDto? rq)
        => ToActionResult(await svc.BuildPrintAsync("PrintSerROPhieuCheckSheetBaoDuongEVDL", rq, ScopeFor(rq)));

    [HttpPost("print-ser-ro-ktcl-dt-dong-co-dl")]
    public async Task<IActionResult> PrintSerROKTCLDTDongCoDL([FromBody] RepairOrderPrintRqDto? rq)
        => ToActionResult(await svc.BuildPrintAsync("PrintSerROKTCLDTDongCoDL", rq, ScopeFor(rq)));

    [HttpPost("print-ser-ro-ktcl-dt-hop-so-dl")]
    public async Task<IActionResult> PrintSerROKTCLDTHopSoDL([FromBody] RepairOrderPrintRqDto? rq)
        => ToActionResult(await svc.BuildPrintAsync("PrintSerROKTCLDTHopSoDL", rq, ScopeFor(rq)));

    [HttpPost("print-ser-ro-ktcbdscc-dl")]
    public async Task<IActionResult> PrintSerROKTCBDSCCDL([FromBody] RepairOrderPrintRqDto? rq)
        => ToActionResult(await svc.BuildPrintAsync("PrintSerROKTCBDSCCDL", rq, ScopeFor(rq)));

    [HttpPost("print-ser-ro-ktcbdscc-ev-dl")]
    public async Task<IActionResult> PrintSerROKTCBDSCCEVDL([FromBody] RepairOrderPrintRqDto? rq)
        => ToActionResult(await svc.BuildPrintAsync("PrintSerROKTCBDSCCEVDL", rq, ScopeFor(rq)));

    [HttpPost("print-ser-ro-ktcl-body-dl")]
    public async Task<IActionResult> PrintSerROKTCLBODYDL([FromBody] RepairOrderPrintRqDto? rq)
        => ToActionResult(await svc.BuildPrintAsync("PrintSerROKTCLBODYDL", rq, ScopeFor(rq)));

    [HttpPost("print-ser-ro-bang-ktclxx-bm01-dl")]
    public async Task<IActionResult> PrintSerROBangKTCLXXBM01DL([FromBody] RepairOrderPrintRqDto? rq)
        => ToActionResult(await svc.BuildPrintAsync("PrintSerROBangKTCLXXBM01DL", rq, ScopeFor(rq)));

    [HttpPost("print-ser-ro-bang-ktclxx-bm02-dl")]
    public async Task<IActionResult> PrintSerROBangKTCLXXBM02DL([FromBody] RepairOrderPrintRqDto? rq)
        => ToActionResult(await svc.BuildPrintAsync("PrintSerROBangKTCLXXBM02DL", rq, ScopeFor(rq)));

    [HttpPost("print-ser-ro-bang-ktclxx-bm03-dl")]
    public async Task<IActionResult> PrintSerROBangKTCLXXBM03DL([FromBody] RepairOrderPrintRqDto? rq)
        => ToActionResult(await svc.BuildPrintAsync("PrintSerROBangKTCLXXBM03DL", rq, ScopeFor(rq)));

    [HttpPost("print-ser-ro-bang-ktclxx-ev-dl")]
    public async Task<IActionResult> PrintSerROBangKTCLXXEVDL([FromBody] RepairOrderPrintRqDto? rq)
        => ToActionResult(await svc.BuildPrintAsync("PrintSerROBangKTCLXXEVDL", rq, ScopeFor(rq)));

    [HttpPost("export-excel-ser-ro-dl")]
    public async Task<IActionResult> ExportExcelSerRODL([FromBody] RepairOrderPrintRqDto? rq, [FromQuery] bool download = false)
    {
        if (!download) return ToActionResult(await svc.BuildPrintAsync("ExportExcelSerRODL", rq, ScopeFor(rq)));
        var res = await svc.ExportExcelFileAsync(rq, ScopeFor(rq));
        return res.Ok
            ? File(res.Data.Bytes, res.Data.ContentType, res.Data.FileName)
            : ToActionResult(new SerApiResult<object>(false, res.HttpStatus, res.ErrorCode, res.Message, null));
    }

    [HttpPost("export-word-ser-ro-dl")]
    public async Task<IActionResult> ExportWordSerRODL([FromBody] RepairOrderPrintRqDto? rq, [FromQuery] bool download = false)
    {
        if (!download) return ToActionResult(await svc.BuildPrintAsync("ExportWordSerRODL", rq, ScopeFor(rq)));
        var res = await svc.ExportWordFileAsync(rq, ScopeFor(rq));
        return res.Ok
            ? File(res.Data.Bytes, res.Data.ContentType, res.Data.FileName)
            : ToActionResult(new SerApiResult<object>(false, res.HttpStatus, res.ErrorCode, res.Message, null));
    }
}
