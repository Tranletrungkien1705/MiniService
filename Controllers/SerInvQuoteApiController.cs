using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerInvQuoteController.cs (27 actions + workflow chuyển SOO/RO) — Ser_Inv_Quote &amp; Ser_Inv_QuotePartItems (45 cột).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerInvQuoteController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-inv-quote")]
[Produces("application/json")]
public class SerInvQuoteApiController(ISerInvQuoteService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    // 1-4. SearchDL / SearchHQ / SearchWHDL / SearchWHHQ
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? quoteNo, [FromQuery] string? cusName, [FromQuery] string? dealerCode,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] string? flagCreated, [FromQuery] string? flagSOO, [FromQuery] string? flagSO,
        [FromQuery] string? flagSOAdjusted, [FromQuery] string? flagSORejected,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(quoteNo, cusName, dealerCode, createdDateFrom, createdDateTo, flagCreated, flagSOO, flagSO, flagSOAdjusted, flagSORejected, true, ft_PageIndex, ft_PageSize));

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? quoteNo, [FromQuery] string? cusName, [FromQuery] string? dealerCode,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] string? flagCreated, [FromQuery] string? flagSOO, [FromQuery] string? flagSO,
        [FromQuery] string? flagSOAdjusted, [FromQuery] string? flagSORejected,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(quoteNo, cusName, dealerCode, createdDateFrom, createdDateTo, flagCreated, flagSOO, flagSO, flagSOAdjusted, flagSORejected, false, ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-dl")]
    public Task<IActionResult> SearchWHDL(
        [FromQuery] string? quoteNo, [FromQuery] string? cusName, [FromQuery] string? dealerCode,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] string? flagCreated, [FromQuery] string? flagSOO, [FromQuery] string? flagSO,
        [FromQuery] string? flagSOAdjusted, [FromQuery] string? flagSORejected,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SearchDL(quoteNo, cusName, dealerCode, createdDateFrom, createdDateTo, flagCreated, flagSOO, flagSO, flagSOAdjusted, flagSORejected, ft_PageIndex, ft_PageSize);

    [HttpGet("search-wh-hq")]
    public Task<IActionResult> SearchWHHQ(
        [FromQuery] string? quoteNo, [FromQuery] string? cusName, [FromQuery] string? dealerCode,
        [FromQuery] DateTime? createdDateFrom, [FromQuery] DateTime? createdDateTo,
        [FromQuery] string? flagCreated, [FromQuery] string? flagSOO, [FromQuery] string? flagSO,
        [FromQuery] string? flagSOAdjusted, [FromQuery] string? flagSORejected,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SearchHQ(quoteNo, cusName, dealerCode, createdDateFrom, createdDateTo, flagCreated, flagSOO, flagSO, flagSOAdjusted, flagSORejected, ft_PageIndex, ft_PageSize);

    // 5-8. GetByQuoteIDDL / WHDL / HQ / WHHQ
    [HttpGet("{quoteId:int}")]
    [HttpGet("{quoteId:int}/dl")]
    public async Task<IActionResult> GetByQuoteIDDL(int quoteId) => ToActionResult(await svc.GetByQuoteIdAsync(quoteId));

    [HttpGet("{quoteId:int}/wh-dl")]
    public Task<IActionResult> GetByQuoteIDWHDL(int quoteId) => GetByQuoteIDDL(quoteId);

    [HttpGet("{quoteId:int}/hq")]
    public Task<IActionResult> GetByQuoteIDHQ(int quoteId) => GetByQuoteIDDL(quoteId);

    [HttpGet("{quoteId:int}/wh-hq")]
    public Task<IActionResult> GetByQuoteIDWHHQ(int quoteId) => GetByQuoteIDDL(quoteId);

    // 9-11. CreateDL / UpdateDL / DeleteDL
    [HttpPost("create")]
    public async Task<IActionResult> CreateDL([FromBody] SerInvQuoteCreateUpdateDto dto)
        => ToActionResult(await svc.CreateAsync(dto, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> UpdateDL([FromBody] SerInvQuoteCreateUpdateDto dto)
        => ToActionResult(await svc.UpdateAsync(dto, Actor));

    [HttpDelete("{quoteId:int}")]
    public async Task<IActionResult> DeleteDL(int quoteId)
        => ToActionResult(await svc.DeleteAsync(quoteId));

    // Workflow actions (Hủy / Tạo YC xuất kho / Chuyển thành RO)
    [HttpPost("{quoteId:int}/cancel")]
    public async Task<IActionResult> Cancel(int quoteId, [FromBody] QuoteCancelReq? req)
        => ToActionResult(await svc.CancelAsync(quoteId, req?.Note, Actor));

    [HttpPost("{quoteId:int}/create-soo")]
    public async Task<IActionResult> CreateStockOutOrder(int quoteId)
        => ToActionResult(await svc.CreateStockOutOrderAsync(quoteId, Actor));

    [HttpPost("{quoteId:int}/convert-ro")]
    public async Task<IActionResult> ConvertToRo(int quoteId, [FromBody] QuoteConvertRoReq? req)
        => ToActionResult(await svc.ConvertToRoAsync(quoteId, req?.CarId ?? 0, Actor));

    // 12-15. PrintDL / HQ / WHDL / WHHQ
    [HttpGet("{quoteId:int}/print/dl")]
    public async Task<IActionResult> PrintDL(int quoteId)
        => ToActionResult(await svc.BuildPrintDataAsync(quoteId, "Ser_Inv_Quote", "SerInvQuote_PrintDL"));

    [HttpGet("{quoteId:int}/print/hq")]
    public async Task<IActionResult> PrintHQ(int quoteId)
        => ToActionResult(await svc.BuildPrintDataAsync(quoteId, "Ser_Inv_Quote", "SerInvQuote_PrintHQ"));

    [HttpGet("{quoteId:int}/print/wh-dl")]
    public async Task<IActionResult> PrintWHDL(int quoteId)
        => ToActionResult(await svc.BuildPrintDataAsync(quoteId, "Ser_Inv_Quote", "SerInvQuote_PrintWHDL"));

    [HttpGet("{quoteId:int}/print/wh-hq")]
    public async Task<IActionResult> PrintWHHQ(int quoteId)
        => ToActionResult(await svc.BuildPrintDataAsync(quoteId, "Ser_Inv_Quote", "SerInvQuote_PrintWHHQ"));

    // 16-19. PrintPhieuRaCong DL / HQ / WHDL / WHHQ
    [HttpGet("{quoteId:int}/print-racong/dl")]
    public async Task<IActionResult> PrintPhieuRaCongDL(int quoteId)
        => ToActionResult(await svc.BuildPrintDataAsync(quoteId, "Ser_Inv_Quote_RaCong", "SerInvQuote_PrintPhieuRaCongDL"));

    [HttpGet("{quoteId:int}/print-racong/hq")]
    public async Task<IActionResult> PrintPhieuRaCongHQ(int quoteId)
        => ToActionResult(await svc.BuildPrintDataAsync(quoteId, "Ser_Inv_Quote_RaCong", "SerInvQuote_PrintPhieuRaCongHQ"));

    [HttpGet("{quoteId:int}/print-racong/wh-dl")]
    public async Task<IActionResult> PrintPhieuRaCongWHDL(int quoteId)
        => ToActionResult(await svc.BuildPrintDataAsync(quoteId, "Ser_Inv_Quote_RaCong", "SerInvQuote_PrintPhieuRaCongWHDL"));

    [HttpGet("{quoteId:int}/print-racong/wh-hq")]
    public async Task<IActionResult> PrintPhieuRaCongWHHQ(int quoteId)
        => ToActionResult(await svc.BuildPrintDataAsync(quoteId, "Ser_Inv_Quote_RaCong", "SerInvQuote_PrintPhieuRaCongWHHQ"));

    // 20-23. PrintPhieuBan DL / HQ / WHDL / WHHQ
    [HttpGet("{quoteId:int}/print-phieuban/dl")]
    public async Task<IActionResult> PrintPhieuBanDL(int quoteId)
        => ToActionResult(await svc.BuildPrintDataAsync(quoteId, "Ser_Inv_Quote_PhieuBan", "SerInvQuote_PrintPhieuBanDL"));

    [HttpGet("{quoteId:int}/print-phieuban/hq")]
    public async Task<IActionResult> PrintPhieuBanHQ(int quoteId)
        => ToActionResult(await svc.BuildPrintDataAsync(quoteId, "Ser_Inv_Quote_PhieuBan", "SerInvQuote_PrintPhieuBanHQ"));

    [HttpGet("{quoteId:int}/print-phieuban/wh-dl")]
    public async Task<IActionResult> PrintPhieuBanWHDL(int quoteId)
        => ToActionResult(await svc.BuildPrintDataAsync(quoteId, "Ser_Inv_Quote_PhieuBan", "SerInvQuote_PrintPhieuBanWHDL"));

    [HttpGet("{quoteId:int}/print-phieuban/wh-hq")]
    public async Task<IActionResult> PrintPhieuBanWHHQ(int quoteId)
        => ToActionResult(await svc.BuildPrintDataAsync(quoteId, "Ser_Inv_Quote_PhieuBan", "SerInvQuote_PrintPhieuBanWHHQ"));

    // 24-27. ExportExcel DL / HQ / WHDL / WHHQ
    [HttpGet("{quoteId:int}/export/dl")]
    public Task<IActionResult> ExportExcelDL(int quoteId) => ExportCsv(quoteId, "SerInvQuote_ExportExcelDL");

    [HttpGet("{quoteId:int}/export/hq")]
    public Task<IActionResult> ExportExcelHQ(int quoteId) => ExportCsv(quoteId, "SerInvQuote_ExportExcelHQ");

    [HttpGet("{quoteId:int}/export/wh-dl")]
    public Task<IActionResult> ExportExcelWHDL(int quoteId) => ExportCsv(quoteId, "SerInvQuote_ExportExcelWHDL");

    [HttpGet("{quoteId:int}/export/wh-hq")]
    public Task<IActionResult> ExportExcelWHHQ(int quoteId) => ExportCsv(quoteId, "SerInvQuote_ExportExcelWHHQ");

    private async Task<IActionResult> ExportCsv(int quoteId, string errPrefix)
    {
        var r = await svc.BuildExportCsvAsync(quoteId, errPrefix);
        if (!r.Ok) return ToActionResult(r);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(r.Data ?? "")).ToArray(),
            "text/csv; charset=utf-8", $"Ser_Inv_Quote_{quoteId}.csv");
    }
}

public record QuoteCancelReq(string? Note);
public record QuoteConvertRoReq(int CarId);
