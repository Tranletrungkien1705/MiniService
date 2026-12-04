using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerInvStockInController.cs (20 actions) — Ser_Inv_StockIn &amp; Ser_Inv_StockInDetail &amp; Ser_CusDebit.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerInvStockInController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-inv-stockin")]
[Produces("application/json")]
public class SerInvStockInApiController(ISerInvStockInService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? stockInNo, [FromQuery] string? supplierID,
        [FromQuery] string? truckNo, [FromQuery] DateTime? stockDateFrom, [FromQuery] DateTime? stockDateTo,
        [FromQuery] string? orderNo, [FromQuery] string? isPending, [FromQuery] string? isExecuting,
        [FromQuery] string? isFinished, [FromQuery] string? isAdjustment, [FromQuery] string? isReject,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(dealerCode, stockInNo, supplierID, truckNo, stockDateFrom, stockDateTo, orderNo,
            isPending, isExecuting, isFinished, isAdjustment, isReject, ft_PageIndex, ft_PageSize));

    [HttpGet("{stockInId:int}")]
    public async Task<IActionResult> GetByStockInIDDL(int stockInId)
        => ToActionResult(await svc.GetByIdAsync(stockInId));

    [HttpGet("max-stockin-no")]
    public async Task<IActionResult> GetMaxStockInNo([FromQuery] string? dealerCode)
        => Ok(new { ok = true, errorCode = "0", data = await svc.GetMaxStockInNoAsync(dealerCode) });

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerInvStockInRqDto? rq)
        => ToActionResult(await svc.CreateAsync(rq, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerInvStockInRqDto? rq)
        => ToActionResult(await svc.UpdateAsync(rq, Actor));

    [HttpPost("{stockInId:int}/reject")]
    [HttpPost("reject")]
    public async Task<IActionResult> Reject(int? stockInId, [FromBody] SerInvStockInHeaderDto? body, [FromQuery] string? rejectDescription)
        => ToActionResult(await svc.RejectAsync(stockInId ?? body?.StockInID ?? 0, body?.RejectDescription ?? rejectDescription, Actor));

    [HttpDelete("{stockInId:int}")]
    public async Task<IActionResult> Delete(int stockInId)
        => ToActionResult(await svc.DeleteAsync(stockInId));

    [HttpPost("{stockInId:int}/executing")]
    [HttpPost("status-executing")]
    public async Task<IActionResult> StatusUpdateToExecuting(int? stockInId, [FromBody] SerInvStockInRqDto? rq)
        => ToActionResult(await svc.StatusUpdateToExecutingAsync(rq, stockInId, Actor));

    [HttpPost("{stockInId:int}/pending")]
    [HttpPost("status-pending")]
    public async Task<IActionResult> StatusUpdateToPending(int? stockInId, [FromBody] SerInvStockInRqDto? rq)
        => ToActionResult(await svc.StatusUpdateToPendingAsync(rq, stockInId, Actor));

    [HttpPost("{stockInId:int}/finished")]
    [HttpPost("status-finished")]
    public async Task<IActionResult> StatusUpdateToFinished(int? stockInId, [FromBody] SerInvStockInRqDto? rq)
        => ToActionResult(await svc.StatusUpdateToFinishedAsync(rq, stockInId, Actor));

    [HttpGet("{stockInId:int}/supplier-debit-detail")]
    public async Task<IActionResult> SerSupplierDebitDetailGet_DL(int stockInId)
        => ToActionResult(await svc.GetSupplierDebitDetailAsync(stockInId));

    [HttpGet("cus-debit")]
    public async Task<IActionResult> Ser_CusDebit_Get_DL([FromQuery] int? stockInID, [FromQuery] string? supplierID, [FromQuery] int? cusDebitID)
        => ToActionResult(await svc.GetCusDebitsAsync(stockInID, supplierID, cusDebitID));

    [HttpPost("cus-debit/create")]
    public async Task<IActionResult> Ser_CusDebit_Create([FromBody] SerStockInCusDebitDto? dto)
        => ToActionResult(await svc.CreateCusDebitAsync(dto, Actor));

    [HttpPut("cus-debit/update")]
    [HttpPost("cus-debit/update")]
    public async Task<IActionResult> Ser_CusDebit_Update([FromBody] SerStockInCusDebitDto? dto)
        => ToActionResult(await svc.UpdateCusDebitAsync(dto, Actor));

    [HttpDelete("cus-debit/{cusDebitId:int}")]
    public async Task<IActionResult> Ser_CusDebit_Delete(int cusDebitId)
        => ToActionResult(await svc.DeleteCusDebitAsync(cusDebitId));

    [HttpPost("{stockInId:int}/import")]
    public async Task<IActionResult> Import(int stockInId, [FromBody] List<SerInvStockInDetailDto>? rows)
        => ToActionResult(await svc.ImportDetailsAsync(stockInId, rows, Actor));

    [HttpGet("export-template")]
    public IActionResult ExportTemplate()
    {
        var csv = "PartCode,Quantity,Price,VAT,PlanLocationCode,ActualLocationID,Description\r\nPT001,2,480000,10,K1-A01,LOC01,Nhap kho\r\n";
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Ser_Inv_StockIn_Template.csv");
    }

    [HttpGet("{stockInId:int}/print")]
    public async Task<IActionResult> PrintDL(int stockInId)
        => ToActionResult(await svc.BuildPrintAsync(stockInId));

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportExcelDL(
        [FromQuery] string? dealerCode, [FromQuery] string? stockInNo, [FromQuery] string? supplierID,
        [FromQuery] DateTime? stockDateFrom, [FromQuery] DateTime? stockDateTo)
    {
        var csv = await svc.BuildExportCsvAsync(dealerCode, stockInNo, supplierID, stockDateFrom, stockDateTo);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "Ser_Inv_StockIn_DL.csv");
    }
}
