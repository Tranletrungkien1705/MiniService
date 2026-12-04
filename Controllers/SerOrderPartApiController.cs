using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerOrderPartController.cs (14 actions) — Ser_Order_Part &amp; Ser_Order_PartDtl.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerOrderPartController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-order-part")]
[Produces("application/json")]
public class SerOrderPartApiController(ISerOrderPartService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    // 1. GetSeqForSerOrderPart
    [HttpGet("seq")]
    public async Task<IActionResult> GetSeqForSerOrderPart([FromQuery] string? dealerCode)
        => Ok(new { ok = true, errorCode = "0", data = await svc.GetSeqAsync(dealerCode) });

    // 2. CreateDL
    [HttpPost("create")]
    public async Task<IActionResult> CreateDL([FromBody] SerOrderPartRqDto? rq)
        => ToActionResult(await svc.CreateAsync(rq, Actor));

    // 3. CreateStockInDL
    [HttpPost("create-stockin")]
    public async Task<IActionResult> CreateStockInDL([FromBody] SerOrderPartRqDto? rq)
        => ToActionResult(await svc.CreateStockInAsync(rq));

    // 4. UpdateDL
    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> UpdateDL([FromBody] SerOrderPartRqDto? rq)
        => ToActionResult(await svc.UpdateAsync(rq, Actor));

    // 5. DeleteDL (hỗ trợ cả DELETE /{orderPartNo} lẫn POST /delete với RQ_Ser_Order_Part)
    [HttpDelete("{orderPartNo}")]
    public async Task<IActionResult> DeleteByNo(string orderPartNo)
        => ToActionResult(await svc.DeleteAsync(orderPartNo));

    [HttpPost("delete")]
    public async Task<IActionResult> DeleteDL([FromBody] SerOrderPartRqDto? rq)
        => ToActionResult(await svc.DeleteAsync(
            rq?.Ser_Order_Part?.OrderPartNo ?? "",
            requireDetailCheck: true,
            detailCount: rq?.Lst_Ser_Order_PartDtl?.Count ?? 0));

    // 6. ApproveTSTDL
    [HttpPost("approve-tst")]
    public async Task<IActionResult> ApproveTSTDL([FromBody] OrderPartApproveTstReq? req, [FromQuery] string? orderPartNo, [FromQuery] string? remark)
        => ToActionResult(await svc.ApproveTstAsync(req?.OrderPartNo ?? orderPartNo ?? "", req?.Remark ?? remark, Actor));

    // 7. ApproveDL
    [HttpPost("approve")]
    public async Task<IActionResult> ApproveDL([FromBody] SerOrderPartRqDto? rq)
        => ToActionResult(await svc.ApproveAsync(rq, Actor));

    // 8-11. SearchDL / SearchHQ / SearchWHDL / SearchWHHQ
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? orderPartNo, [FromQuery] string? orderSuppierNo,
        [FromQuery] DateTime? createDTimeFrom, [FromQuery] DateTime? createDTimeTo,
        [FromQuery] string? supplierID, [FromQuery] string? orderPartStatus, [FromQuery] string? supplierStatus,
        [FromQuery] string? partCode, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        var r = await svc.SearchAsync(orderPartNo, orderSuppierNo, createDTimeFrom, createDTimeTo,
            supplierID, orderPartStatus, supplierStatus, partCode, dealerCode, true, ft_PageIndex, ft_PageSize);
        if (!r.Ok) return BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message });
        return Ok(r.Data);
    }

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? orderPartNo, [FromQuery] string? orderSuppierNo,
        [FromQuery] DateTime? createDTimeFrom, [FromQuery] DateTime? createDTimeTo,
        [FromQuery] string? supplierID, [FromQuery] string? orderPartStatus, [FromQuery] string? supplierStatus,
        [FromQuery] string? partCode, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        var r = await svc.SearchAsync(orderPartNo, orderSuppierNo, createDTimeFrom, createDTimeTo,
            supplierID, orderPartStatus, supplierStatus, partCode, dealerCode, false, ft_PageIndex, ft_PageSize);
        if (!r.Ok) return BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message });
        return Ok(r.Data);
    }

    [HttpGet("search-wh-dl")]
    public Task<IActionResult> SearchWHDL(
        [FromQuery] string? orderPartNo, [FromQuery] string? orderSuppierNo,
        [FromQuery] DateTime? createDTimeFrom, [FromQuery] DateTime? createDTimeTo,
        [FromQuery] string? supplierID, [FromQuery] string? orderPartStatus, [FromQuery] string? supplierStatus,
        [FromQuery] string? partCode, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SearchDL(orderPartNo, orderSuppierNo, createDTimeFrom, createDTimeTo, supplierID, orderPartStatus, supplierStatus, partCode, dealerCode, ft_PageIndex, ft_PageSize);

    [HttpGet("search-wh-hq")]
    public Task<IActionResult> SearchWHHQ(
        [FromQuery] string? orderPartNo, [FromQuery] string? orderSuppierNo,
        [FromQuery] DateTime? createDTimeFrom, [FromQuery] DateTime? createDTimeTo,
        [FromQuery] string? supplierID, [FromQuery] string? orderPartStatus, [FromQuery] string? supplierStatus,
        [FromQuery] string? partCode, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SearchHQ(orderPartNo, orderSuppierNo, createDTimeFrom, createDTimeTo, supplierID, orderPartStatus, supplierStatus, partCode, dealerCode, ft_PageIndex, ft_PageSize);

    // 12. GetByOrderPartNo
    [HttpGet("{orderPartNo}")]
    public async Task<IActionResult> GetByOrderPartNo(string orderPartNo)
        => ToActionResult(await svc.GetByOrderPartNoAsync(orderPartNo));

    // 13-14. ExportDL / ExportHQ
    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL(
        [FromQuery] string? orderPartNo, [FromQuery] string? orderSuppierNo,
        [FromQuery] DateTime? createDTimeFrom, [FromQuery] DateTime? createDTimeTo,
        [FromQuery] string? supplierID, [FromQuery] string? orderPartStatus, [FromQuery] string? supplierStatus,
        [FromQuery] string? partCode)
    {
        var r = await svc.BuildExportCsvAsync(orderPartNo, orderSuppierNo, createDTimeFrom, createDTimeTo,
            supplierID, orderPartStatus, supplierStatus, partCode, null, true);
        if (!r.Ok) return BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message });
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(r.Data ?? "")).ToArray(),
            "text/csv; charset=utf-8", "Quan_ly_don_dat_hang_NCC_DL.csv");
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ(
        [FromQuery] string? orderPartNo, [FromQuery] string? orderSuppierNo,
        [FromQuery] DateTime? createDTimeFrom, [FromQuery] DateTime? createDTimeTo,
        [FromQuery] string? supplierID, [FromQuery] string? orderPartStatus, [FromQuery] string? supplierStatus,
        [FromQuery] string? partCode, [FromQuery] string? dealerCode)
    {
        var r = await svc.BuildExportCsvAsync(orderPartNo, orderSuppierNo, createDTimeFrom, createDTimeTo,
            supplierId: supplierID, orderPartStatus, supplierStatus, partCode, dealerCode, scopeDealer: false);
        if (!r.Ok) return BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message });
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(r.Data ?? "")).ToArray(),
            "text/csv; charset=utf-8", "Quan_ly_don_dat_hang_NCC_HQ.csv");
    }
}

public record OrderPartApproveTstReq(string? OrderPartNo, string? Remark);
