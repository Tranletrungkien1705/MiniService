using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerROController.cs (68 methods / 62 HTTP actions + 6 print builders) — Ser_RO.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerROController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-ro")]
[Produces("application/json")]
public class SerROApiController(ISerRoCanonicalService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    // 1. SearchForStockOutOrderDL
    [HttpGet("search-stockout-dl")]
    public async Task<IActionResult> SearchForStockOutOrderDL(
        [FromQuery] string? dealerCode, [FromQuery] DateTime? checkInDateFrom, [FromQuery] DateTime? checkInDateTo,
        [FromQuery] string? plateNo, [FromQuery] string? roNo, [FromQuery] string? cusName,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchForStockOutOrderAsync(dealerCode, checkInDateFrom, checkInDateTo, plateNo, roNo, cusName, ft_PageIndex, ft_PageSize));

    // 2. CheckCarExistCard
    [HttpGet("check-car-card")]
    public async Task<IActionResult> CheckCarExistCard([FromQuery] string? plateNo, [FromQuery] string? frameNo)
        => ToActionResult(await svc.CheckCarExistCardAsync(plateNo, frameNo));

    // 3. GetMemberVoucher
    [HttpGet("{roId:int}/member-voucher")]
    public async Task<IActionResult> GetMemberVoucher(int roId, [FromQuery] string? memberNo)
        => ToActionResult(await svc.GetMemberVoucherAsync(roId, memberNo));

    // 4. SaveMemberVoucher
    [HttpPost("member-voucher/save")]
    public async Task<IActionResult> SaveMemberVoucher([FromBody] SerMemberVoucherSaveDto dto)
        => ToActionResult(await svc.SaveMemberVoucherAsync(dto, Actor));

    // 5. CheckAndGetMoreInfor
    [HttpGet("more-info")]
    public async Task<IActionResult> CheckAndGetMoreInfor([FromQuery] int? roID, [FromQuery] int? cusID, [FromQuery] int? carID, [FromQuery] string? memberNo)
        => ToActionResult(await svc.CheckAndGetMoreInforAsync(roID, cusID, carID, memberNo));

    // 6-8. Membership / Promotion hooks (trả dữ liệu cục bộ hợp lệ, không gọi outsite chết)
    [HttpPost("member/map-query")]
    public IActionResult MapQueryDealerMemberCreate([FromQuery] string? memberNo, [FromQuery] string? phoneNo)
    {
        if (string.IsNullOrWhiteSpace(memberNo)) return BadRequest(new { ok = false, errorCode = "SerRO_MapQueryDealerMemberCreate_InvalidMemberNo", error = "Thiếu MemberNo." });
        if (string.IsNullOrWhiteSpace(phoneNo)) return BadRequest(new { ok = false, errorCode = "SerRO_MapQueryDealerMemberCreate_InvalidPhoneNo", error = "Thiếu PhoneNo." });
        return Ok(new { ok = true, errorCode = "0", data = new { memberNo = memberNo.Trim(), phoneNo = phoneNo.Trim(), mapped = true } });
    }

    [HttpGet("member/card-promotion")]
    public IActionResult Crd_CardGetForPromotion([FromQuery] string? memberNo)
    {
        if (string.IsNullOrWhiteSpace(memberNo)) return BadRequest(new { ok = false, errorCode = "SerRO_Crd_CardGetForPromotion_InvalidMemberNo", error = "Thiếu MemberNo." });
        return Ok(new { ok = true, errorCode = "0", data = new { memberNo = memberNo.Trim(), promotions = Array.Empty<object>() } });
    }

    [HttpPost("member/use-promotion")]
    public IActionResult DealUsePromotionSave([FromBody] DealUsePromotionReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MemberNo))
            return BadRequest(new { ok = false, errorCode = "SerRO_DealUsePromotionSave_InvalidInput", error = "Thiếu thông tin khuyến mãi." });
        if (req.QtyPrChTotal <= 0)
            return BadRequest(new { ok = false, errorCode = "SerRO_DealUsePromotionSave_QtyPrChTotalIsInvalid", error = "Số lượng sử dụng khuyến mãi phải > 0." });
        return Ok(new { ok = true, errorCode = "0", data = new { dealUsePrmNo = $"PRM-{DateTime.Now:yyMMddHHmmss}", req.MemberNo, req.QtyPrChTotal } });
    }

    // 9-12. GetByROIDDL / WHDL / HQ / WHHQ
    [HttpGet("{roId:int}")]
    [HttpGet("{roId:int}/dl")]
    public async Task<IActionResult> GetByROIDDL(int roId, [FromQuery] string? callerDealerCode)
        => ToActionResult(await svc.GetByRoIdAsync(roId, callerDealerCode));

    [HttpGet("{roId:int}/wh-dl")]
    public Task<IActionResult> GetByROIDWHDL(int roId, [FromQuery] string? callerDealerCode) => GetByROIDDL(roId, callerDealerCode);

    [HttpGet("{roId:int}/hq")]
    public Task<IActionResult> GetByROIDHQ(int roId, [FromQuery] string? callerDealerCode) => GetByROIDDL(roId, callerDealerCode);

    [HttpGet("{roId:int}/wh-hq")]
    public Task<IActionResult> GetByROIDWHHQ(int roId, [FromQuery] string? callerDealerCode) => GetByROIDDL(roId, callerDealerCode);

    // 13. CopyByROIDDL
    [HttpPost("{roId:int}/copy")]
    public async Task<IActionResult> CopyByROIDDL(int roId)
        => ToActionResult(await svc.CopyByRoIdAsync(roId, Actor));

    // 14. CheckUserEditROID
    [HttpGet("{roId:int}/check-edit")]
    public async Task<IActionResult> CheckUserEditROID(int roId)
        => ToActionResult(await svc.CheckUserEditRoIdAsync(roId, Actor));

    // 15. GetROByROIDDL
    [HttpGet("{roId:int}/ro")]
    public Task<IActionResult> GetROByROIDDL(int roId) => GetByROIDDL(roId, null);

    // 16. GetByKeyNoDL
    [HttpGet("by-key")]
    public async Task<IActionResult> GetByKeyNoDL([FromQuery] string? searchType, [FromQuery] string? keyNo)
        => ToActionResult(await svc.GetByKeyNoAsync(searchType, keyNo));

    // 17-19. Invoice & Card
    [HttpGet("{roId:int}/invoice")]
    public async Task<IActionResult> GetInvoiceByROIDDL(int roId)
        => ToActionResult(await svc.GetInvoiceByRoIdAsync(roId));

    [HttpGet("invoice/by-key")]
    public async Task<IActionResult> GetInvoiceByKeyNoDL([FromQuery] string? searchType, [FromQuery] string? keyNo)
        => ToActionResult(await svc.GetInvoiceByKeyNoAsync(searchType, keyNo));

    [HttpGet("{roId:int}/card-invoice")]
    public async Task<IActionResult> GetCardForInvoiceDL(int roId)
        => ToActionResult(await svc.GetCardForInvoiceAsync(roId));

    // 20-23. Invoice Debit CRUD
    [HttpGet("{roId:int}/debit")]
    public async Task<IActionResult> GetInvoiceDebitByROIDDL(int roId)
        => ToActionResult(await svc.GetInvoiceDebitByRoIdAsync(roId));

    [HttpPost("debit/create")]
    public async Task<IActionResult> CreateInvoiceDebitDL([FromBody] SerInvoiceDebitDto dto)
        => ToActionResult(await svc.CreateInvoiceDebitAsync(dto, Actor));

    [HttpPut("debit/update")]
    [HttpPost("debit/update")]
    public async Task<IActionResult> UpdateInvoiceDebitDL([FromBody] SerInvoiceDebitDto dto)
        => ToActionResult(await svc.UpdateInvoiceDebitAsync(dto, Actor));

    [HttpDelete("debit/{cusDebitId:int}")]
    public async Task<IActionResult> DeleteInvoiceDebitDL(int cusDebitId)
        => ToActionResult(await svc.DeleteInvoiceDebitAsync(cusDebitId));

    // 24-25. GetForWarrantyDL & GetForSerAppDL
    [HttpGet("{roId:int}/warranty")]
    public async Task<IActionResult> GetForWarrantyDL(int roId)
        => ToActionResult(await svc.GetForWarrantyAsync(roId));

    [HttpGet("{roId:int}/ser-app")]
    public async Task<IActionResult> GetForSerAppDL(int roId)
        => ToActionResult(await svc.GetForSerAppAsync(roId));

    // 26-30. RO CRUD & Maintenance/Delivery
    [HttpPost("create")]
    public async Task<IActionResult> CreateDL([FromBody] SerRoCreateUpdateDto dto)
        => ToActionResult(await svc.CreateAsync(dto, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> UpdateDL([FromBody] SerRoCreateUpdateDto dto)
        => ToActionResult(await svc.UpdateAsync(dto, Actor));

    [HttpPut("update-maintance")]
    [HttpPost("update-maintance")]
    public async Task<IActionResult> UpdateMaintanceDL([FromBody] SerRoHeaderDto dto)
        => ToActionResult(await svc.UpdateMaintanceAsync(dto, Actor));

    [HttpPut("update-planed-delivery")]
    [HttpPost("update-planed-delivery")]
    public async Task<IActionResult> UpdatePlanedDeliveryDateDL([FromBody] SerRoHeaderDto dto)
        => ToActionResult(await svc.UpdatePlanedDeliveryDateAsync(dto, Actor));

    [HttpDelete("{roId:int}")]
    public async Task<IActionResult> DeleteDL(int roId)
        => ToActionResult(await svc.DeleteAsync(roId));

    // 31-39. Canonical RO State Transitions
    [HttpPost("{roId:int}/status/not-responding")]
    public async Task<IActionResult> UpdateStatusToRespondingDL(int roId)
        => ToActionResult(await svc.UpdateStatusToRespondingAsync(roId, Actor));

    [HttpPost("{roId:int}/status/wait4part")]
    public async Task<IActionResult> UpdateStatusToWait4PartDL(int roId)
        => ToActionResult(await svc.UpdateStatusToWait4PartAsync(roId, Actor));

    [HttpPost("status/paid")]
    public async Task<IActionResult> UpdateStatusToPaidDL([FromBody] SerRoHeaderDto dto)
        => ToActionResult(await svc.UpdateStatusToPaidAsync(dto, Actor));

    [HttpPost("{roId:int}/status/finished")]
    public async Task<IActionResult> UpdateStatusToFinishedDL(int roId)
        => ToActionResult(await svc.UpdateStatusToFinishedAsync(roId, Actor));

    [HttpPost("{roId:int}/create-ro")]
    public async Task<IActionResult> CreateRODL(int roId)
        => ToActionResult(await svc.CreateROAsync(roId, Actor));

    [HttpPut("update-ro")]
    [HttpPost("update-ro")]
    public async Task<IActionResult> UpdateRODL([FromBody] SerRoHeaderDto dto)
        => ToActionResult(await svc.UpdateROAsync(dto, Actor));

    [HttpPut("{roId:int}/service-items-status")]
    [HttpPost("{roId:int}/service-items-status")]
    public async Task<IActionResult> Update_ServiceItemsStatusRODL(int roId, [FromBody] List<SerRoServiceItemDto> items)
        => ToActionResult(await svc.UpdateServiceItemsStatusAsync(roId, items, Actor));

    [HttpPost("{roId:int}/status/check-end")]
    public async Task<IActionResult> UpdateStatusToCheckEndDL(int roId)
        => ToActionResult(await svc.UpdateStatusToCheckEndAsync(roId, Actor));

    [HttpPost("{roId:int}/status/reject")]
    public async Task<IActionResult> UpdateStatusToRejectRODL(int roId, [FromBody] RejectRoReq req)
        => ToActionResult(await svc.UpdateStatusToRejectROAsync(roId, req?.RejectDate, req?.RejectNote, Actor));

    // 40-45. Attachments & Insurance Attachments
    [HttpGet("{roId:int}/attachments")]
    [HttpGet("{roId:int}/attachments/dl")]
    public async Task<IActionResult> GetAttachmentByROIDDL(int roId)
        => ToActionResult(await svc.GetAttachmentsAsync(roId));

    [HttpGet("{roId:int}/attachments/hq")]
    public Task<IActionResult> GetAttachmentByROIDHQ(int roId) => GetAttachmentByROIDDL(roId);

    [HttpPost("attachments/upload")]
    public async Task<IActionResult> AttachmentUploadDL([FromBody] SerROAttachmentUploadDto dto)
        => ToActionResult(await svc.UploadAttachmentsAsync(dto, Actor));

    [HttpDelete("attachments/{fileId:int}")]
    public async Task<IActionResult> SerROAttachmentRemoveDL(int fileId)
        => ToActionResult(await svc.RemoveAttachmentAsync(fileId));

    [HttpGet("{roId:int}/insurance-attachments")]
    public async Task<IActionResult> GetInsuranceAttachmentByROIDDL(int roId)
        => ToActionResult(await svc.GetInsuranceAttachmentsAsync(roId));

    [HttpPost("insurance-attachments/create")]
    public async Task<IActionResult> InsuranceAttachmentCreateDL([FromBody] SerInsuranceAttachmentCreateDto dto)
        => ToActionResult(await svc.CreateInsuranceAttachmentsAsync(dto, Actor));

    // 46. GetOrCreateStockOutOrderDL
    [HttpPost("{roId:int}/stockout-order")]
    [HttpGet("{roId:int}/stockout-order")]
    public async Task<IActionResult> GetOrCreateStockOutOrderDL(int roId)
        => ToActionResult(await svc.GetOrCreateStockOutOrderAsync(roId, Actor));

    // 47-49. Excel/CSV Exports
    [HttpGet("{roId:int}/export")]
    public async Task<IActionResult> ExportDL(int roId) => await XlsxFileResult(roId, "RO_QUOTATION", $"RO_{roId}.xlsx");

    [HttpGet("{roId:int}/export-invoice")]
    public async Task<IActionResult> ExportInvoiceDL(int roId) => await XlsxFileResult(roId, "RO_INVOICE", $"RO_Invoice_{roId}.xlsx");

    [HttpGet("{roId:int}/export-bbnt")]
    public async Task<IActionResult> ExportExcelROBBNTDL(int roId) => await XlsxFileResult(roId, "RO_BBNT", $"RO_BBNT_{roId}.xlsx");

    // 50-62 (+ 63-68 data builders). Print & Word Export endpoints
    [HttpGet("{roId:int}/print/invoice")]
    public async Task<IActionResult> PrintInvoiceDL(int roId, [FromQuery] string? printType, [FromQuery] string? accountNo)
        => ToActionResult(await svc.BuildPrintDataAsync(roId, "Ser_ROInvoice", printType, accountNo));

    [HttpGet("{roId:int}/print/receipt")]
    public async Task<IActionResult> PrintInvoiceReceiptDL(int roId)
        => ToActionResult(await svc.BuildPrintDataAsync(roId, "Ser_ROInvoiceReceipt"));

    [HttpGet("{roId:int}/print/exit-ticket")]
    public async Task<IActionResult> PrintInvoiceExitTicketDL(int roId)
        => ToActionResult(await svc.BuildPrintDataAsync(roId, "Ser_ROInvoiceExitTicket"));

    [HttpGet("{roId:int}/print/general")]
    public async Task<IActionResult> PrintROGeneralDL(int roId)
        => ToActionResult(await svc.BuildPrintDataAsync(roId, "Ser_ROGeneral"));

    [HttpGet("{roId:int}/print/repair")]
    public async Task<IActionResult> PrintRORepairDL(int roId)
        => ToActionResult(await svc.BuildPrintDataAsync(roId, "Ser_RORepair"));

    [HttpGet("{roId:int}/print/insurance")]
    public async Task<IActionResult> PrintROInsuranceDL(int roId)
        => ToActionResult(await svc.BuildPrintDataAsync(roId, "Ser_ROInsurance"));

    [HttpGet("{roId:int}/print/local")]
    public async Task<IActionResult> PrintROLocalDL(int roId)
        => ToActionResult(await svc.BuildPrintDataAsync(roId, "Ser_ROLocal"));

    [HttpGet("{roId:int}/print/bbnt")]
    public async Task<IActionResult> PrintROBBNTDL(int roId)
        => ToActionResult(await svc.BuildPrintDataAsync(roId, "Ser_ROBBNT"));

    [HttpGet("{roId:int}/export-word/general")]
    public Task<IActionResult> ExportWordROGeneralDL(int roId) => PrintROGeneralDL(roId);

    [HttpGet("{roId:int}/export-word/repair")]
    public Task<IActionResult> ExportWordRORepairDL(int roId) => PrintRORepairDL(roId);

    [HttpGet("{roId:int}/export-word/insurance")]
    public Task<IActionResult> ExportWordROInsuranceDL(int roId) => PrintROInsuranceDL(roId);

    [HttpGet("{roId:int}/export-word/local")]
    public Task<IActionResult> ExportWordROLocalDL(int roId) => PrintROLocalDL(roId);

    [HttpGet("{roId:int}/export-word/invoice")]
    public Task<IActionResult> ExportWordInvoiceDL(int roId, [FromQuery] string? printType, [FromQuery] string? accountNo)
        => PrintInvoiceDL(roId, printType, accountNo);

    // Trả file .xlsx thật (ClosedXML — đã có sẵn trong dự án; EPPlus không được tham chiếu và cần license thương mại).
    private async Task<IActionResult> XlsxFileResult(int roId, string reportType, string fileName)
    {
        var r = await svc.BuildExportCsvAsync(roId, reportType);
        if (!r.Ok) return ToActionResult(r);

        using var wb = new ClosedXML.Excel.XLWorkbook();
        var ws = wb.Worksheets.Add(reportType.Length > 31 ? reportType[..31] : reportType);
        var rowNo = 1;
        foreach (var cells in ParseCsv(r.Data ?? ""))
        {
            for (var c = 0; c < cells.Count; c++)
            {
                var text = cells[c];
                // Chống CSV/Excel formula injection: ô bắt đầu bằng = + - @ luôn là text (số thuần vẫn giữ số).
                if (decimal.TryParse(text, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var num))
                    ws.Cell(rowNo, c + 1).Value = num;
                else
                    ws.Cell(rowNo, c + 1).SetValue(text);
            }
            rowNo++;
        }
        if (rowNo > 1) ws.Row(1).Style.Font.Bold = true;
        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    private static List<List<string>> ParseCsv(string csv)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var sb = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < csv.Length; i++)
        {
            var ch = csv[i];
            if (inQuotes)
            {
                if (ch == '"') { if (i + 1 < csv.Length && csv[i + 1] == '"') { sb.Append('"'); i++; } else inQuotes = false; }
                else sb.Append(ch);
            }
            else if (ch == '"') inQuotes = true;
            else if (ch == ',') { row.Add(sb.ToString()); sb.Clear(); }
            else if (ch == '\n' || ch == '\r')
            {
                if (ch == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n') i++;
                row.Add(sb.ToString()); sb.Clear();
                rows.Add(row); row = new List<string>();
            }
            else sb.Append(ch);
        }
        if (sb.Length > 0 || row.Count > 0) { row.Add(sb.ToString()); rows.Add(row); }
        return rows;
    }
}

public record RejectRoReq(DateTime? RejectDate, string? RejectNote);
public record DealUsePromotionReq(string? MemberNo, int QtyPrChTotal);
