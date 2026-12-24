using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerInvStockOutController.cs (27 actions) — Ser_Inv_StockOut &amp; Ser_Inv_StockOutDetail (60 cột).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerInvStockOutController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-inv-stockout")]
[Produces("application/json")]
public class SerInvStockOutApiController(ISerInvStockOutService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    // 1. GetMaxStockOutNo
    [HttpGet("max-stockout-no")]
    public async Task<IActionResult> GetMaxStockOutNo([FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetMaxStockOutNoAsync(dealerCode));

    // 2-3. SearchDL / SearchWHDL
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? stockOutNo, [FromQuery] string? stockOutOrderNo, [FromQuery] string? dealerCode,
        [FromQuery] DateTime? stockOutDateFrom, [FromQuery] DateTime? stockOutDateTo, [FromQuery] string? stockOutType,
        [FromQuery] string? flagPending, [FromQuery] string? flagExcuting, [FromQuery] string? flagFinished,
        [FromQuery] string? flagAdjustment, [FromQuery] string? flagReject,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(stockOutNo, stockOutOrderNo, dealerCode, stockOutDateFrom, stockOutDateTo, stockOutType,
            flagPending, flagExcuting, flagFinished, flagAdjustment, flagReject, ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-dl")]
    public Task<IActionResult> SearchWHDL(
        [FromQuery] string? stockOutNo, [FromQuery] string? stockOutOrderNo, [FromQuery] string? dealerCode,
        [FromQuery] DateTime? stockOutDateFrom, [FromQuery] DateTime? stockOutDateTo, [FromQuery] string? stockOutType,
        [FromQuery] string? flagPending, [FromQuery] string? flagExcuting, [FromQuery] string? flagFinished,
        [FromQuery] string? flagAdjustment, [FromQuery] string? flagReject,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SearchDL(stockOutNo, stockOutOrderNo, dealerCode, stockOutDateFrom, stockOutDateTo, stockOutType,
            flagPending, flagExcuting, flagFinished, flagAdjustment, flagReject, ft_PageIndex, ft_PageSize);

    // 4-7. GetByStockOutIDDL / WHDL / GetServiceByStockOutIDDL / WHDL
    [HttpGet("{stockOutId:int}")]
    [HttpGet("{stockOutId:int}/dl")]
    public async Task<IActionResult> GetByStockOutIDDL(int stockOutId)
        => ToActionResult(await svc.GetByStockOutIdAsync(stockOutId, requireService: false));

    [HttpGet("{stockOutId:int}/wh-dl")]
    public Task<IActionResult> GetByStockOutIDWHDL(int stockOutId) => GetByStockOutIDDL(stockOutId);

    [HttpGet("{stockOutId:int}/service-dl")]
    public async Task<IActionResult> GetServiceByStockOutIDDL(int stockOutId)
        => ToActionResult(await svc.GetByStockOutIdAsync(stockOutId, requireService: true));

    [HttpGet("{stockOutId:int}/service-wh-dl")]
    public Task<IActionResult> GetServiceByStockOutIDWHDL(int stockOutId) => GetServiceByStockOutIDDL(stockOutId);

    // 8-10. Load order/quote for Create
    [HttpGet("for-create/order/{stockOutOrderId:int}")]
    public async Task<IActionResult> GetByStockOutOrderIDForCreateDL(int stockOutOrderId)
        => ToActionResult(await svc.GetByStockOutOrderIdForCreateAsync(stockOutOrderId, serviceMode: false));

    [HttpGet("for-create/quote/{quoteId:int}")]
    public async Task<IActionResult> GetByQuoteIDForCreateDL(int quoteId)
        => ToActionResult(await svc.GetByQuoteIdForCreateAsync(quoteId, Actor));

    [HttpGet("for-create/request/{requestId:int}")]
    public async Task<IActionResult> GetByRequestIDForCreateDL(int requestId)
        => ToActionResult(await svc.GetByRequestIdForCreateAsync(requestId, Actor));

    [HttpGet("for-create/service-order/{stockOutOrderId:int}")]
    public async Task<IActionResult> GetByStockOutOrderIDForCreateServiceDL(int stockOutOrderId)
        => ToActionResult(await svc.GetByStockOutOrderIdForCreateAsync(stockOutOrderId, serviceMode: true));

    // 11-12. ExportDL / ExportWHDL
    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL(
        [FromQuery] string? stockOutNo, [FromQuery] string? stockOutOrderNo, [FromQuery] string? dealerCode,
        [FromQuery] DateTime? stockOutDateFrom, [FromQuery] DateTime? stockOutDateTo, [FromQuery] string? stockOutType,
        [FromQuery] string? flagPending, [FromQuery] string? flagExcuting, [FromQuery] string? flagFinished,
        [FromQuery] string? flagAdjustment, [FromQuery] string? flagReject)
    {
        var r = await svc.BuildExportCsvAsync(stockOutNo, stockOutOrderNo, dealerCode, stockOutDateFrom, stockOutDateTo,
            stockOutType, flagPending, flagExcuting, flagFinished, flagAdjustment, flagReject);
        if (!r.Ok) return ToActionResult(r);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(r.Data ?? "")).ToArray(),
            "text/csv; charset=utf-8", "Ser_Inv_StockOut.csv");
    }

    [HttpGet("export-wh-dl")]
    public Task<IActionResult> ExportWHDL(
        [FromQuery] string? stockOutNo, [FromQuery] string? stockOutOrderNo, [FromQuery] string? dealerCode,
        [FromQuery] DateTime? stockOutDateFrom, [FromQuery] DateTime? stockOutDateTo, [FromQuery] string? stockOutType,
        [FromQuery] string? flagPending, [FromQuery] string? flagExcuting, [FromQuery] string? flagFinished,
        [FromQuery] string? flagAdjustment, [FromQuery] string? flagReject)
        => ExportDL(stockOutNo, stockOutOrderNo, dealerCode, stockOutDateFrom, stockOutDateTo, stockOutType,
            flagPending, flagExcuting, flagFinished, flagAdjustment, flagReject);

    // 13-15. CreateDL / UpdateDL / UpdateServiceDL
    [HttpPost("create")]
    public async Task<IActionResult> CreateDL([FromBody] SerInvStockOutRequestDto dto)
        => ToActionResult(await svc.CreateAsync(dto, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> UpdateDL([FromBody] SerInvStockOutRequestDto dto)
        => ToActionResult(await svc.UpdateAsync(dto, serviceMode: false, Actor));

    [HttpPut("update-service")]
    [HttpPost("update-service")]
    public async Task<IActionResult> UpdateServiceDL([FromBody] SerInvStockOutRequestDto dto)
        => ToActionResult(await svc.UpdateAsync(dto, serviceMode: true, Actor));

    // 16-21. FinishDL / FinishServiceDL / ExecutingServiceDL / RevertServiceDL / RejectDL / DeleteDL
    [HttpPost("finish")]
    public async Task<IActionResult> FinishDL([FromBody] SerInvStockOutRequestDto dto)
        => ToActionResult(await svc.FinishAsync(dto, serviceMode: false, Actor));

    [HttpPost("finish-service")]
    public async Task<IActionResult> FinishServiceDL([FromBody] SerInvStockOutRequestDto dto)
        => ToActionResult(await svc.FinishAsync(dto, serviceMode: true, Actor));

    [HttpPost("executing-service")]
    public async Task<IActionResult> ExecutingServiceDL([FromBody] SerInvStockOutRequestDto dto)
        => ToActionResult(await svc.ExecutingServiceAsync(dto, Actor));

    [HttpPost("revert-service")]
    public async Task<IActionResult> RevertServiceDL([FromBody] SerInvStockOutRequestDto dto)
        => ToActionResult(await svc.RevertServiceAsync(dto, Actor));

    [HttpPost("{stockOutId:int}/reject")]
    public async Task<IActionResult> RejectDL(int stockOutId, [FromBody] StockOutRejectReq? req)
        => ToActionResult(await svc.RejectAsync(stockOutId, req?.Note, Actor));

    [HttpDelete("{stockOutId:int}")]
    public async Task<IActionResult> DeleteDL(int stockOutId)
        => ToActionResult(await svc.DeleteAsync(stockOutId));

    // 22-27. PrintDL / WHDL / PrintServiceDL / WHDL / PrintInvoiceDL / WHDL
    [HttpGet("{stockOutId:int}/print/dl")]
    public async Task<IActionResult> PrintDL(int stockOutId)
        => ToActionResult(await svc.BuildPrintDataAsync(stockOutId, "Ser_Inv_StockOut", "SerInvStockOut_PrintDL"));

    [HttpGet("{stockOutId:int}/print/wh-dl")]
    public async Task<IActionResult> PrintWHDL(int stockOutId)
        => ToActionResult(await svc.BuildPrintDataAsync(stockOutId, "Ser_Inv_StockOut", "SerInvStockOut_PrintWHDL"));

    [HttpGet("{stockOutId:int}/print-service/dl")]
    public async Task<IActionResult> PrintServiceDL(int stockOutId)
        => ToActionResult(await svc.BuildPrintDataAsync(stockOutId, "Ser_Inv_StockOut_Service", "SerInvStockOut_PrintServiceDL"));

    [HttpGet("{stockOutId:int}/print-service/wh-dl")]
    public async Task<IActionResult> PrintServiceWHDL(int stockOutId)
        => ToActionResult(await svc.BuildPrintDataAsync(stockOutId, "Ser_Inv_StockOut_Service", "SerInvStockOut_PrintServiceWHDL"));

    [HttpGet("{stockOutId:int}/print-invoice/dl")]
    public async Task<IActionResult> PrintInvoiceDL(int stockOutId)
        => ToActionResult(await svc.BuildPrintDataAsync(stockOutId, "Ser_Inv_StockOut_Invoice", "SerInvStockOut_PrintInvoiceDL"));

    [HttpGet("{stockOutId:int}/print-invoice/wh-dl")]
    public async Task<IActionResult> PrintInvoiceWHDL(int stockOutId)
        => ToActionResult(await svc.BuildPrintDataAsync(stockOutId, "Ser_Inv_StockOut_Invoice", "SerInvStockOut_PrintInvoiceWHDL"));
}

public record StockOutRejectReq(string? Note);
