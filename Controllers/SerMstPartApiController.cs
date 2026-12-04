using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerMSTPartController.cs (26 actions) — Ser_MST_Part (43 cột nghiệp vụ).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMSTPartController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-mst-part")]
[Produces("application/json")]
public class SerMstPartApiController(ISerMstPartService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("meta")]
    public async Task<IActionResult> Meta() => Ok(await svc.GetMetaAsync());

    [HttpGet("{partId:int}")]
    public async Task<IActionResult> GetById(int partId) => ToActionResult(await svc.GetByIdAsync(partId));

    // 1. SearchHQ
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? partID, [FromQuery] string? dealerCode, [FromQuery] string? partCode,
        [FromQuery] string? engName, [FromQuery] string? vieName, [FromQuery] string? cusTypeID,
        [FromQuery] string? freqUsed, [FromQuery] string? isActive, [FromQuery] string? partGroupID,
        [FromQuery] string? partTypeID, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(partID, dealerCode, partCode, engName, vieName, cusTypeID, freqUsed, isActive, partGroupID, partTypeID, false, false, ft_PageIndex, ft_PageSize));

    // 2. SearchDL
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? partID, [FromQuery] string? dealerCode, [FromQuery] string? partCode,
        [FromQuery] string? engName, [FromQuery] string? vieName, [FromQuery] string? cusTypeID,
        [FromQuery] string? freqUsed, [FromQuery] string? isActive, [FromQuery] string? partGroupID,
        [FromQuery] string? partTypeID, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(partID, dealerCode, partCode, engName, vieName, cusTypeID, freqUsed, isActive, partGroupID, partTypeID, false, false, ft_PageIndex, ft_PageSize));

    // 3. SearchForSerInvStockInDL
    [HttpGet("search-stockin-dl")]
    public async Task<IActionResult> SearchForSerInvStockInDL(
        [FromQuery] string? partCode, [FromQuery] string? vieName,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(null, null, partCode, null, vieName, null, null, "1", null, null, true, false, ft_PageIndex, ft_PageSize));

    // 4. SearchForInvDL
    [HttpGet("search-inv-dl")]
    public async Task<IActionResult> SearchForInvDL(
        [FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? vieName,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(null, dealerCode, partCode, null, vieName, null, null, "1", null, null, true, true, ft_PageIndex, ft_PageSize));

    // 5. SearchForCommonDL
    [HttpGet("search-common-dl")]
    public async Task<IActionResult> SearchForCommonDL(
        [FromQuery] string? partCode, [FromQuery] string? vieName, [FromQuery] string? partGroupID,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(null, null, partCode, null, vieName, null, null, "1", partGroupID, null, true, false, ft_PageIndex, ft_PageSize));

    // 6. GetAllActive
    [HttpGet("all-active")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? dealerCode)
        => Ok(await svc.GetAllActiveAsync(dealerCode));

    // 7. SearchForSerOrderPartDL
    [HttpGet("search-order-part-dl")]
    public async Task<IActionResult> SearchForSerOrderPartDL(
        [FromQuery] string? partCode, [FromQuery] string? vieName, [FromQuery] string? partGroupID, [FromQuery] string? partTypeID,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        if (string.IsNullOrWhiteSpace(partTypeID))
            return BadRequest(new { ok = false, errorCode = "SerMstPart_SearchForSerOrderPartDL_PartTypeIDNullOrEmpty", error = "Thiếu mã loại hàng (PartTypeID)." });
        return Ok(await svc.SearchAsync(null, null, partCode, null, vieName, null, null, "1", partGroupID, partTypeID, true, false, ft_PageIndex, ft_PageSize));
    }

    // 8. GetForSerROWarrantyReport
    [HttpGet("warranty-report")]
    public async Task<IActionResult> GetForSerROWarrantyReport(
        [FromQuery] string? partCode, [FromQuery] string? vieName,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        if (string.IsNullOrWhiteSpace(partCode))
            return BadRequest(new { ok = false, errorCode = "SerMSTPartGetForSerROWarrantyReport_InvalidPartCode", error = "Thiếu mã phụ tùng (PartCode)." });
        return Ok(await svc.SearchAsync(null, null, partCode, null, vieName, null, null, "1", null, null, true, false, ft_PageIndex, ft_PageSize));
    }

    // 9. SearchForSupplierPaymentDL
    [HttpGet("search-supplier-payment-dl")]
    public async Task<IActionResult> SearchForSupplierPaymentDL(
        [FromQuery] string? partCode, [FromQuery] string? vieName,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(null, null, partCode, null, vieName, null, null, "1", null, null, true, false, ft_PageIndex, ft_PageSize));

    // 10. SearchMultiCommonDL
    [HttpPost("search-multi-common-dl")]
    [HttpGet("search-multi-common-dl")]
    public async Task<IActionResult> SearchMultiCommonDL(
        [FromQuery] string? keywords, [FromQuery] string? dealerCode,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        var keys = (keywords ?? "").Split([',', ';', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        return Ok(await svc.SearchMultiCommonAsync(keys, dealerCode, ft_PageIndex, ft_PageSize));
    }

    // 11-12. Create & CreateForCommonDL
    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] SerMstPartDto dto)
        => ToActionResult(await svc.CreateAsync(dto, Actor, isCommonMode: false));

    [HttpPost("create-common-dl")]
    public async Task<IActionResult> CreateForCommonDL([FromBody] SerMstPartDto dto)
        => ToActionResult(await svc.CreateAsync(dto, Actor, isCommonMode: true));

    // 13-14. Update & UpdateForCommonDL
    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] SerMstPartDto dto)
        => ToActionResult(await svc.UpdateAsync(dto, Actor, isCommonMode: false));

    [HttpPut("update-common-dl")]
    [HttpPost("update-common-dl")]
    public async Task<IActionResult> UpdateForCommonDL([FromBody] SerMstPartDto dto)
        => ToActionResult(await svc.UpdateAsync(dto, Actor, isCommonMode: true));

    // 15. UpdateActive
    [HttpPost("update-active")]
    [HttpPut("update-active")]
    public async Task<IActionResult> UpdateActive([FromBody] SerMstPartUpdateActiveDto dto)
        => ToActionResult(await svc.UpdateActiveAsync(dto, Actor));

    // 16. Delete
    [HttpDelete("{partId:int}")]
    public async Task<IActionResult> Delete(int partId)
        => ToActionResult(await svc.DeleteAsync(partId));

    // 17-22. Exports & Templates
    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ(
        [FromQuery] string? partID, [FromQuery] string? dealerCode, [FromQuery] string? partCode,
        [FromQuery] string? engName, [FromQuery] string? vieName, [FromQuery] string? freqUsed,
        [FromQuery] string? isActive, [FromQuery] string? partGroupID)
        => CsvFile(await svc.ExportCsvAsync(partID, dealerCode, partCode, engName, vieName, freqUsed, isActive, partGroupID), "Ser_MST_Part_HQ.csv");

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL(
        [FromQuery] string? partID, [FromQuery] string? dealerCode, [FromQuery] string? partCode,
        [FromQuery] string? engName, [FromQuery] string? vieName, [FromQuery] string? freqUsed,
        [FromQuery] string? isActive, [FromQuery] string? partGroupID)
        => CsvFile(await svc.ExportCsvAsync(partID, dealerCode, partCode, engName, vieName, freqUsed, isActive, partGroupID), "Ser_MST_Part_DL.csv");

    [HttpGet("export-template")]
    public IActionResult ExportTemplate() => CsvFile(svc.ExportTemplateCsv("MASTER"), "Template_Ser_MST_Part.csv");

    [HttpGet("export-tpl-order-part-tst")]
    public IActionResult ExportTplForSerOrderPartTSTDL() => CsvFile(svc.ExportTemplateCsv("ORDER_PART_TST"), "Template_OrderPart_TST.csv");

    [HttpGet("export-tpl-order-part")]
    public IActionResult ExportTplForSerOrderPartDL() => CsvFile(svc.ExportTemplateCsv("ORDER_PART"), "Template_OrderPart.csv");

    [HttpGet("export-tpl-stock-adj")]
    public IActionResult ExportTplForSerInvStockAdjDL() => CsvFile(svc.ExportTemplateCsv("STOCK_ADJ"), "Template_StockAdj.csv");

    // 23-26. Imports
    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] List<SerMstPartImportRowDto> rows)
        => ToActionResult(await svc.ImportAsync(rows, "MASTER", null, Actor));

    [HttpPost("import-order-part-tst")]
    public async Task<IActionResult> ImportForSerOrderPartTSTDL([FromQuery] string? partGroupID, [FromBody] List<SerMstPartImportRowDto> rows)
        => ToActionResult(await svc.ImportAsync(rows, "ORDER_PART_TST", partGroupID, Actor));

    [HttpPost("import-order-part")]
    public async Task<IActionResult> ImportForSerOrderPartDL([FromQuery] string? partGroupID, [FromBody] List<SerMstPartImportRowDto> rows)
        => ToActionResult(await svc.ImportAsync(rows, "ORDER_PART", partGroupID, Actor));

    [HttpPost("import-stock-adj")]
    public async Task<IActionResult> ImportForSerInvStockAdjDL([FromBody] List<SerMstPartImportRowDto> rows)
        => ToActionResult(await svc.ImportAsync(rows, "STOCK_ADJ", null, Actor));

    private FileContentResult CsvFile(string csv, string name)
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", name);
}
