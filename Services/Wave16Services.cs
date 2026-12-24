using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

// =========================================================================
// 1. RepairOrderController -> IRepairOrderPrintService (16 actions)
// =========================================================================

public class RepairOrderPrintHeaderDto
{
    public int? ROID { get; set; }
    public string? DealerCode { get; set; }
}

public class RepairOrderPrintServiceItemDto
{
    public int? ItemID { get; set; }
    public string? NguyenNhan { get; set; }
    public string? Result { get; set; }
}

public class RepairOrderPrintRqDto
{
    public RepairOrderPrintHeaderDto? Ser_RO { get; set; }
    public List<RepairOrderPrintServiceItemDto>? Lst_Ser_ROServiceItems { get; set; }
    public string? FlagDataWH { get; set; }
}

public interface IRepairOrderPrintService
{
    Task<SerApiResult<object>> BuildPrintAsync(string actionKey, RepairOrderPrintRqDto? rq, string? scopedDealer);
    Task<SerApiResult<(byte[] Bytes, string ContentType, string FileName)>> ExportExcelFileAsync(RepairOrderPrintRqDto? rq, string? scopedDealer);
    Task<SerApiResult<(byte[] Bytes, string ContentType, string FileName)>> ExportWordFileAsync(RepairOrderPrintRqDto? rq, string? scopedDealer);
}

/// <summary>
/// Port 1:1 RepairOrderController.cs (16 actions in/xuất biểu mẫu RO, PDI, KTCL, Excel, Word).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\RepairOrderController.cs
/// </summary>
public class RepairOrderPrintService(AppDbContext db) : IRepairOrderPrintService
{
    public sealed record PrintFormSpec(
        string ActionName,
        string TempPrintType,
        string PayloadKind,
        string ErrorPrefix,
        string TitleVi);

    public static readonly IReadOnlyDictionary<string, PrintFormSpec> Specs =
        new Dictionary<string, PrintFormSpec>(StringComparer.OrdinalIgnoreCase)
        {
            ["PrintSerRODL"] = new("PrintSerRODL", "SERROPRINT", "SerRO", "RepairOrder_PrintSerRODL", "In Lệnh sửa chữa (RO)"),
            ["PrintSerROPDIFontDL"] = new("PrintSerROPDIFontDL", "SERROPDIFONT", "PDIFont", "RepairOrder_PrintSerROPDIFontDL", "In Phiếu PDI"),
            ["PrintSerROPhieuTieuChuanDoanDL"] = new("PrintSerROPhieuTieuChuanDoanDL", "SERROPHIEUTIEUCHANDOAN", "Phieu", "RepairOrder_PrintSerROPhieuTieuChuanDoanDL", "Phiếu điều tra tiền chẩn đoán"),
            ["PrintSerROPhieuCheckSheetBaoDuongDL"] = new("PrintSerROPhieuCheckSheetBaoDuongDL", "SERROPHIEUCHECKSHEETBAODUONG", "Phieu", "RepairOrder_PrintSerROPhieuCheckSheetBaoDuongDL", "CheckSheet Bảo dưỡng"),
            ["PrintSerROPhieuCheckSheetBaoDuongEVDL"] = new("PrintSerROPhieuCheckSheetBaoDuongEVDL", "SERROPHIEUCHECKSHEETBAODUONGEV", "Phieu", "RepairOrder_PrintSerROPhieuCheckSheetBaoDuongEVDL", "Phiếu checksheet bảo dưỡng định kỳ EV"),
            ["PrintSerROKTCLDTDongCoDL"] = new("PrintSerROKTCLDTDongCoDL", "SERROKTCLDONGCO", "KTCLDT", "RepairOrder_PrintSerROKTCLDTDongCoDL", "Phiếu KT chất lượng đại tu động cơ"),
            ["PrintSerROKTCLDTHopSoDL"] = new("PrintSerROKTCLDTHopSoDL", "SERROKTCLDTHOPSO", "KTCLDT", "RepairOrder_PrintSerROKTCLDTHopSoDL", "Phiếu KT chất lượng đại tu hộp số"),
            ["PrintSerROKTCBDSCCDL"] = new("PrintSerROKTCBDSCCDL", "SERROKTCBDSCC", "KTCLDT", "RepairOrder_PrintSerROKTCBDSCCDL", "Phiếu kiểm tra cuối bảo dưỡng / SCC"),
            ["PrintSerROKTCBDSCCEVDL"] = new("PrintSerROKTCBDSCCEVDL", "SERROKTCBDSCCEV", "KTCLDT", "RepairOrder_PrintSerROKTCBDSCCEVDL", "Phiếu kiểm tra cuối SCC EV"),
            ["PrintSerROKTCLBODYDL"] = new("PrintSerROKTCLBODYDL", "SERROKTCLBODY", "KTCLDT", "RepairOrder_PrintSerROKTCLBODYDL", "Phiếu KT chất lượng sửa chữa đồng sơn"),
            ["PrintSerROBangKTCLXXBM01DL"] = new("PrintSerROBangKTCLXXBM01DL", "SERROBANGKTCLXXBM01", "BangKTCLXX", "RepairOrder_PrintSerROBangKTCLXXBM01DL", "Bảng KTCLXX (BM.01)"),
            ["PrintSerROBangKTCLXXBM02DL"] = new("PrintSerROBangKTCLXXBM02DL", "SERROBANGKTCLXXBM02", "BangKTCLXX", "RepairOrder_PrintSerROBangKTCLXXBM02DL", "Bảng KTCLXX (BM.02)"),
            ["PrintSerROBangKTCLXXBM03DL"] = new("PrintSerROBangKTCLXXBM03DL", "SERROBANGKTCLXXBM03", "BangKTCLXX", "RepairOrder_PrintSerROBangKTCLXXBM03DL", "Bảng KTCLXX (BM.03)"),
            ["PrintSerROBangKTCLXXEVDL"] = new("PrintSerROBangKTCLXXEVDL", "SERROBANGKTCLXXEV", "BangKTCLXX", "RepairOrder_PrintSerROBangKTCLXXEVDL", "Bảng KTCLXX EV"),
            ["ExportExcelSerRODL"] = new("ExportExcelSerRODL", "SERROPRINT", "ExportExcel", "RepairOrder_ExportExcelSerRODLL", "Xuất Excel Lệnh sửa chữa (RO)"),
            ["ExportWordSerRODL"] = new("ExportWordSerRODL", "SERROPRINT", "ExportWord", "RepairOrder_PrintSerRODL", "Xuất Word Lệnh sửa chữa (RO)")
        };

    private sealed record ResolvedPrintContext(
        PrintFormSpec Spec,
        RepairOrder Ro,
        MstDealer DealerHeader,
        DlrMstDealerContractFormPrint? Template,
        string FinishedDateFormat,
        string PTCu,
        List<object> SerService,
        List<object> SerPart,
        object ReportData);

    private async Task<(SerApiResult<object>? Error, ResolvedPrintContext? Ctx)> ResolveContextAsync(
        string actionKey,
        RepairOrderPrintRqDto? rq,
        string? scopedDealer,
        bool requireTemplate)
    {
        if (!Specs.TryGetValue(actionKey, out var spec))
            return (new(false, 400, "ErrCarSv.RepairOrder_PrintSerRODL_InvalidInput", "Loại biểu mẫu in không hợp lệ.", null), null);

        if (rq == null || rq.Ser_RO == null)
            return (new(false, 400, $"ErrCarSv.{spec.ErrorPrefix}_InvalidInput", "Dữ liệu đầu vào Ser_RO không hợp lệ.", null), null);

        if (!rq.Ser_RO.ROID.HasValue || rq.Ser_RO.ROID.Value <= 0)
            return (new(false, 400, $"ErrCarSv.{spec.ErrorPrefix}_InvalidROID", "ROID không được trống.", null), null);

        if (rq.Lst_Ser_ROServiceItems == null || rq.Lst_Ser_ROServiceItems.Count <= 0)
            return (new(false, 400, $"ErrCarSv.{spec.ErrorPrefix}_InvalidSer_ROServiceItems", "Danh sách hạng mục công việc không được rỗng.", null), null);

        foreach (var it in rq.Lst_Ser_ROServiceItems)
        {
            if (!it.ItemID.HasValue || it.ItemID.Value <= 0)
                return (new(false, 400, $"ErrCarSv.{spec.ErrorPrefix}_Dtl_InvalidItemID", "ItemID chi tiết công việc không được trống.", null), null);
        }

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.Ser_RO.DealerCode);
        var roQ = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .Where(r => r.Id == rq.Ser_RO.ROID.Value);

        if (!string.IsNullOrWhiteSpace(dc))
            roQ = roQ.Where(r => r.DealerCode == dc);

        var ro = await roQ.FirstOrDefaultAsync();
        if (ro == null)
            return (new(false, 404, "ErrCarSv.Ser_RO_NotFound", $"Không tìm thấy RO ID={rq.Ser_RO.ROID.Value}.", null), null);

        var roDealer = SerDebitPaymentCore.NormalizeDealer(ro.DealerCode);
        var dealerHeader = await db.MstDealers.AsNoTracking()
            .FirstOrDefaultAsync(d => d.DealerCode == roDealer)
            ?? (string.IsNullOrWhiteSpace(dc) ? null : await db.MstDealers.AsNoTracking().FirstOrDefaultAsync(d => d.DealerCode == dc));

        if (dealerHeader == null)
            return (new(false, 404, "ErrHTC.Mst_ReportHeader_IsNotFound", $"Không tìm thấy thông tin tiêu đề báo cáo cho đại lý {roDealer}.", null), null);

        DlrMstDealerContractFormPrint? tpl = null;
        if (requireTemplate)
        {
            var templates = await db.DlrMstDealerContractFormPrints.AsNoTracking()
                .Where(t => t.TempPrintType == spec.TempPrintType)
                .OrderByDescending(t => t.DealerCode == roDealer)
                .ThenBy(t => t.Id)
                .ToListAsync();

            if (templates.Count == 0)
                return (new(false, 404, "ErridNDMSSales.Dlr_Mst_DealerContractFormPrint_TempPrintTypeNotFound",
                    $"Không tìm thấy mẫu in {spec.TempPrintType}.", null), null);

            tpl = templates.FirstOrDefault(t => t.FlagActive == "1");
            if (tpl == null)
                return (new(false, 409, "ErridNDMSSales.Dlr_Mst_DealerContractFormPrint_TempPrintTypeNotFound",
                    $"Mẫu in {spec.TempPrintType} đang bị vô hiệu hóa.", null), null);
        }

        var inputMap = rq.Lst_Ser_ROServiceItems
            .GroupBy(x => x.ItemID!.Value)
            .ToDictionary(g => g.Key, g => g.Last());

        var svcLines = ro.Lines.Where(l => l.Type == LineType.Labor).OrderBy(l => l.Id).ToList();
        var partLines = ro.Lines.Where(l => l.Type == LineType.Part).OrderBy(l => l.Id).ToList();

        var serService = svcLines.Select((s, idx) =>
        {
            inputMap.TryGetValue(s.Id, out var inp);
            return (object)new
            {
                sTT = (idx + 1).ToString(CultureInfo.InvariantCulture),
                itemID = s.Id,
                serCode = s.ItemCode ?? s.SerId ?? "",
                serName = s.Name,
                nguyenNhan = inp?.NguyenNhan ?? s.NguyenNhan ?? "",
                result = inp?.Result ?? s.Result ?? "",
                flagAccrual = s.FlagAccrual == "0" ? "" : "V"
            };
        }).ToList();

        var serPart = partLines.Count > 0
            ? partLines.Select((p, idx) => (object)new
            {
                sTT = (idx + 1).ToString(CultureInfo.InvariantCulture),
                itemID = p.Id,
                partCode = p.ItemCode ?? "",
                vieName = p.Name,
                unit = p.Unit ?? "",
                need = p.Need.ToString("0.##", CultureInfo.InvariantCulture),
                note = p.Note ?? "",
                flagAccrual = p.FlagAccrual == "0" ? "" : "V"
            }).ToList()
            : [new { sTT = "1", itemID = 0, partCode = "", vieName = "", unit = "", need = "", note = "", flagAccrual = "" }];

        var ptCuParts = new List<string>();
        if (ro.CusWaiting == "1") ptCuParts.Add("Khách hàng chờ.");
        if (ro.CarWashRequested == "1") ptCuParts.Add("Khách hàng yêu cầu rửa xe.");
        if (ro.UseSHPart == "1") ptCuParts.Add("Khách hàng lấy lại phụ tùng cũ.");
        if (ro.PayByCard == "1") ptCuParts.Add("Khách hàng thanh toán bằng thẻ.");
        if (ro.IsReRepair == "1") ptCuParts.Add("Phản tu.");
        var ptCu = string.Join(" ", ptCuParts);

        var finishedFmt = ro.FinishedDate?.ToString("HH:mm - dd/MM/yyyy") ?? "";
        var checkInFmt = (ro.IntakeAt ?? ro.CreatedAt).ToString("HH:mm - dd/MM/yyyy");
        var planedFmt = ro.ExpectedDelivery?.ToString("HH:mm - dd/MM/yyyy") ?? "";
        var warrantyRegDate = ro.Car?.WarrantyRegistrationDate?.ToString("yyyy-MM-dd") ?? "";
        var plateNo = !string.IsNullOrWhiteSpace(ro.PlateNo) ? ro.PlateNo : (ro.Car?.Plate ?? "");
        var frameNo = !string.IsNullOrWhiteSpace(ro.FrameNo) ? ro.FrameNo : (ro.Car?.Vin ?? "");
        var modelName = !string.IsNullOrWhiteSpace(ro.ModelName) ? ro.ModelName : (ro.Car?.Model ?? "");
        var colorCode = !string.IsNullOrWhiteSpace(ro.ColorCode) ? ro.ColorCode : (ro.Car?.Color ?? "");
        var kmStr = ro.Odometer.ToString("#,##0", CultureInfo.InvariantCulture);

        object reportData = spec.PayloadKind switch
        {
            "PDIFont" => new
            {
                dealerName = dealerHeader.DealerName,
                model = modelName,
                colorName = colorCode,
                frameNo,
                km = kmStr,
                pdiDate = ""
            },
            "Phieu" => new
            {
                plateNo,
                dateNow = DateTime.Now.ToString("dd/MM/yyyy"),
                km = kmStr,
                modelName
            },
            "KTCLDT" => new
            {
                plateNo,
                dateNow = DateTime.Now.ToString("dd/MM/yyyy"),
                km = kmStr,
                modelName
            },
            "BangKTCLXX" => new
            {
                plateNo,
                finishedDate = finishedFmt,
                km = kmStr,
                model = modelName
            },
            _ => new
            {
                dealerName = dealerHeader.DealerName,
                companyName = dealerHeader.CompanyName ?? "",
                companyAddress = dealerHeader.CompanyAddress ?? "",
                strT = "T ",
                companyTel = dealerHeader.PhoneNo ?? "",
                strF = "F ",
                companyFax = dealerHeader.FaxNo ?? "",
                strM = "M ",
                companyMobile = dealerHeader.GaragePhoneNo ?? "",
                companywebsite = "",
                roNo = $"LS-{ro.Code}",
                cusName = ro.CusName ?? ro.Customer?.Name ?? "",
                address = ro.CusAddress ?? ro.Customer?.Address ?? "",
                tel = ro.CusTel ?? ro.CusMobile ?? ro.Customer?.Tel ?? ro.Customer?.Phone ?? "",
                taxCode = ro.CusTaxCode ?? ro.Customer?.TaxCode ?? "",
                plateNo,
                model = modelName,
                frameNo,
                engineNo = ro.EngineNo ?? ro.Car?.EngineNo ?? "",
                tradeMarkName = ro.TradeMarkCode ?? ro.Car?.TradeMarkCode ?? "",
                productYear = ro.Car?.Year.ToString(CultureInfo.InvariantCulture) ?? "",
                colorCode,
                km = ro.Odometer.ToString(CultureInfo.InvariantCulture),
                cusRequest = ro.CustomerRequest ?? "",
                carStatus = ro.IntakeNote ?? "",
                checkInDate = checkInFmt,
                planedDeliveryDate = planedFmt,
                levelOfInspection = ro.LevelOfInspection ?? "",
                ptCu,
                warrantyRegistrationDate = warrantyRegDate,
                serService,
                serPart
            }
        };

        return (null, new ResolvedPrintContext(spec, ro, dealerHeader, tpl, finishedFmt, ptCu, serService, serPart, reportData));
    }

    public async Task<SerApiResult<object>> BuildPrintAsync(string actionKey, RepairOrderPrintRqDto? rq, string? scopedDealer)
    {
        var requireTpl = !string.Equals(actionKey, "ExportExcelSerRODL", StringComparison.OrdinalIgnoreCase)
                      && !string.Equals(actionKey, "ExportWordSerRODL", StringComparison.OrdinalIgnoreCase);

        var (err, ctx) = await ResolveContextAsync(actionKey, rq, scopedDealer, requireTemplate: requireTpl);
        if (err != null) return err;

        var c = ctx!;
        var flagDataWh = rq?.FlagDataWH == "1";
        return new(true, 200, "0", "OK", new
        {
            action = c.Spec.ActionName,
            title = c.Spec.TitleVi,
            tempPrintType = c.Spec.TempPrintType,
            tempPrint = c.Template?.TempPrint ?? "",
            flagDataWH = flagDataWh,
            roId = c.Ro.Id,
            roNo = c.Ro.Code,
            dealerCode = c.Ro.DealerCode,
            printedAt = DateTime.Now,
            data = c.ReportData
        });
    }

    public async Task<SerApiResult<(byte[] Bytes, string ContentType, string FileName)>> ExportExcelFileAsync(RepairOrderPrintRqDto? rq, string? scopedDealer)
    {
        var (err, ctx) = await ResolveContextAsync("ExportExcelSerRODL", rq, scopedDealer, requireTemplate: false);
        if (err != null) return new(false, err.HttpStatus, err.ErrorCode, err.Message, default);

        var c = ctx!;
        var sb = new StringBuilder();
        sb.AppendLine($"BG-{c.Ro.Code},{Csv(c.DealerHeader.DealerName)},{Csv(c.DealerHeader.CompanyName)},{Csv(c.Ro.PlateNo ?? c.Ro.Car?.Plate)},{Csv(c.Ro.FrameNo ?? c.Ro.Car?.Vin)},{Csv(c.Ro.CusName ?? c.Ro.Customer?.Name)}");
        static string Money(RepairLine l) => string.Create(CultureInfo.InvariantCulture, $"{l.UnitPrice:0.##},{l.VAT:0.##},{l.AfterVatAmount:0}");
        sb.AppendLine("Loại,STT,Mã,Tên,Đơn vị / Nguyên nhân,Số lượng / Kết quả,Ghi chú,Phát sinh,Đơn giá,VAT %,Thành tiền");
        var inputMap = rq!.Lst_Ser_ROServiceItems!.GroupBy(x => x.ItemID!.Value).ToDictionary(g => g.Key, g => g.Last());
        var iSvc = 1;
        foreach (var s in c.Ro.Lines.Where(l => l.Type == LineType.Labor).OrderBy(l => l.Id))
        {
            inputMap.TryGetValue(s.Id, out var inp);
            sb.AppendLine($"SERVICE,{iSvc++},{Csv(s.ItemCode ?? s.SerId)},{Csv(s.Name)},{Csv(inp?.NguyenNhan ?? s.NguyenNhan)},{Csv(inp?.Result ?? s.Result)},{Csv(s.Note)},{Csv(s.FlagAccrual == "0" ? "" : "V")},{Money(s)}");
        }
        var iPart = 1;
        foreach (var p in c.Ro.Lines.Where(l => l.Type == LineType.Part).OrderBy(l => l.Id))
        {
            sb.AppendLine($"PART,{iPart++},{Csv(p.ItemCode)},{Csv(p.Name)},{Csv(p.Unit)},{p.Need.ToString("0.##", CultureInfo.InvariantCulture)},{Csv(p.Note)},{Csv(p.FlagAccrual == "0" ? "" : "V")},{Money(p)}");
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return new(true, 200, "0", "OK", (bytes, "text/csv; charset=utf-8", $"BG-{c.Ro.Code}.csv"));
    }

    public async Task<SerApiResult<(byte[] Bytes, string ContentType, string FileName)>> ExportWordFileAsync(RepairOrderPrintRqDto? rq, string? scopedDealer)
    {
        var (err, ctx) = await ResolveContextAsync("ExportWordSerRODL", rq, scopedDealer, requireTemplate: false);
        if (err != null) return new(false, err.HttpStatus, err.ErrorCode, err.Message, default);

        var c = ctx!;
        var inputMap = rq!.Lst_Ser_ROServiceItems!.GroupBy(x => x.ItemID!.Value).ToDictionary(g => g.Key, g => g.Last());
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html><html lang=\"vi\"><head><meta charset=\"utf-8\" /><title>Lệnh Sửa Chữa</title></head><body>");
        sb.AppendLine($"<h2>{Html(c.DealerHeader.DealerName)} - LS-{Html(c.Ro.Code)}</h2>");
        sb.AppendLine($"<p>Công ty: {Html(c.DealerHeader.CompanyName)} | Địa chỉ: {Html(c.DealerHeader.CompanyAddress)}</p>");
        sb.AppendLine($"<p>Khách hàng: {Html(c.Ro.CusName ?? c.Ro.Customer?.Name)} | Biển số: {Html(c.Ro.PlateNo ?? c.Ro.Car?.Plate)} | VIN: {Html(c.Ro.FrameNo ?? c.Ro.Car?.Vin)} | Km: {c.Ro.Odometer}</p>");
        sb.AppendLine("<h3>Công việc</h3><table border=\"1\" cellspacing=\"0\" cellpadding=\"4\"><tr><th>STT</th><th>Mã</th><th>Tên CV</th><th>Nguyên nhân</th><th>Kết quả</th><th>P/S</th></tr>");
        var iSvc = 1;
        foreach (var s in c.Ro.Lines.Where(l => l.Type == LineType.Labor).OrderBy(l => l.Id))
        {
            inputMap.TryGetValue(s.Id, out var inp);
            sb.AppendLine($"<tr><td>{iSvc++}</td><td>{Html(s.ItemCode ?? s.SerId)}</td><td>{Html(s.Name)}</td><td>{Html(inp?.NguyenNhan ?? s.NguyenNhan)}</td><td>{Html(inp?.Result ?? s.Result)}</td><td>{Html(s.FlagAccrual == "0" ? "" : "V")}</td></tr>");
        }
        sb.AppendLine("</table><h3>Phụ tùng</h3><table border=\"1\" cellspacing=\"0\" cellpadding=\"4\"><tr><th>STT</th><th>Mã</th><th>Tên PT</th><th>ĐVT</th><th>SL</th><th>Ghi chú</th><th>P/S</th></tr>");
        var iPart = 1;
        foreach (var p in c.Ro.Lines.Where(l => l.Type == LineType.Part).OrderBy(l => l.Id))
        {
            sb.AppendLine($"<tr><td>{iPart++}</td><td>{Html(p.ItemCode)}</td><td>{Html(p.Name)}</td><td>{Html(p.Unit)}</td><td>{p.Need:0.##}</td><td>{Html(p.Note)}</td><td>{Html(p.FlagAccrual == "0" ? "" : "V")}</td></tr>");
        }
        sb.AppendLine("</table></body></html>");

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return new(true, 200, "0", "OK", (bytes, "application/msword; charset=utf-8", $"LS-{c.Ro.Code}.doc"));
    }

    private static string Csv(string? v) => $"\"{(v ?? "").Replace("\"", "\"\"")}\"";
    private static string Html(string? v) => System.Net.WebUtility.HtmlEncode(v ?? "");
}

// =========================================================================
// Helper dùng chung cho 3 màn Báo cáo Bảo hành HQ (HTCRLU / HTCRLUU / HTMV)
// =========================================================================

internal static class WarrantyReportHtcQueryHelper
{
    internal static IQueryable<SerROWarrantyReport> BaseAcceptedQuery(AppDbContext db, string segment)
    {
        var q = db.SerROWarrantyReports.AsNoTracking()
            .Where(x => x.WarrantyStatus == SerWarrantyStatusCode.Accepted);

        return segment switch
        {
            "RLUU" => q.Where(x => x.ModelName != null && EF.Functions.Like(x.ModelName, "%SOLATI%", "\\")),
            "HTMV" => q.Where(x => x.ModelName != null && EF.Functions.Like(x.ModelName, "%HTMV%", "\\")),
            _ => q.Where(x => x.ModelName == null || (!EF.Functions.Like(x.ModelName, "%SOLATI%", "\\") && !EF.Functions.Like(x.ModelName, "%HTMV%", "\\")))
        };
    }

    internal static async Task<Dictionary<string, string>> LoadDealerNamesAsync(AppDbContext db)
    {
        var list = await db.MstDealers.AsNoTracking()
            .Select(d => new { d.DealerCode, d.DealerName })
            .ToListAsync();
        return list.GroupBy(d => d.DealerCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().DealerName, StringComparer.OrdinalIgnoreCase);
    }

    internal static object ProjectHeader(SerROWarrantyReport r, IReadOnlyDictionary<string, string> dealerNames)
    {
        var dealerName = !string.IsNullOrWhiteSpace(r.DealerCode) && dealerNames.TryGetValue(r.DealerCode, out var dn) ? dn : "";
        return new
        {
            rowID = r.Id,
            rowNo = r.ROWNo,
            htcrowNo = r.HTCROWNo,
            dealerCode = r.DealerCode,
            dealerName,
            roID = r.ROId,
            roNo = r.RONo,
            frameNo = r.FrameNo,
            plateNo = r.PlateNo,
            modelName = r.ModelName,
            warrantyRegistrationDate = r.WarrantyRegistrationDate,
            km = r.Km,
            naturalCode = r.NaturalCode,
            causeCode = r.CauseCode,
            carStatus = r.CarStatus,
            totalAmount = r.TotalAmount,
            warrantyStatus = r.WarrantyStatus,
            warrantyStatusText = r.WarrantyStatusText,
            cusRequest = r.CusRequest,
            startDate = r.StartDate,
            finishedDate = r.FinishedDate,
            createdDate = r.CreatedDate,
            creator = r.Creator,
            assistant = r.Assistant,
            cusID = r.CusId,
            cusName = r.CusName,
            cusAddress = r.CusAddress,
            cusTel = r.CusTel,
            checkInDate = r.CheckInDate,
            approvedDate = r.ApprovedDate,
            approvedBy = r.ApprovedBy,
            rowtid = r.ROWTID,
            rowTypeCode = r.ROWTypeCode,
            rowTypeName = r.ROWTypeName,
            rowTypeDtlCode = r.ROWTypeDtlCode,
            rowTypeDtlName = r.ROWTypeDtlName,
            errorCodeCD = r.ErrorCodeCD,
            errorCodePN = r.ErrorCodePN,
            flagReadySend = r.FlagReadySend,
            partIDError = r.PartIDError,
            partCodeError = r.PartCodeError,
            partNameError = r.PartNameError,
            syncHMCDateTime = r.SyncHMCDateTime,
            hmcApiStatus = r.HMCApiStatus,
            clmRcptNo = r.ClmRcptNo,
            batteryNo = r.BatteryNo,
            serialNo = r.SerialNo,
            warrantyExpiresDate = r.WarrantyExpiresDate,
            cusConfirmedWarrantyDate = r.CusConfirmedWarrantyDate,
            createdBy = r.CreatedBy,
            carID = r.CarId,
            logLUDateTime = r.LogLUDateTime,
            logLUBy = r.LogLUBy
        };
    }

    internal static object ProjectServiceItem(SerROWarrantyReportServiceItem s, SerROWarrantyReport r)
    {
        var beforeVat = Math.Round(s.Factor * s.Price, 2, MidpointRounding.AwayFromZero);
        return new
        {
            itemID = s.Id,
            serID = s.SerId,
            serCode = s.SerCode,
            serName = s.SerName,
            factor = s.Factor,
            price = s.Price,
            vat = s.VAT,
            warrantyStatus = s.WarrantyStatus,
            amountBeforeVat = beforeVat,
            bulletinID = s.BulletinID,
            bulletinNo = s.BulletinNo,
            bulletinNoHMC = s.BulletinNoHMC,
            amount = s.Amount,
            roID = s.ROId,
            dealerCode = r.DealerCode,
            rowNo = r.ROWNo,
            htcrowNo = r.HTCROWNo,
            frameNo = r.FrameNo,
            plateNo = r.PlateNo,
            modelName = r.ModelName,
            stdManHour = s.StdManHour,
            actManHour = s.ActManHour,
            note = s.Note,
            expenseType = s.ExpenseType,
            rowSerType = s.ROWSerType,
            flagAdd = s.FlagAdd
        };
    }

    internal static object ProjectPartItem(SerROWarrantyReportPartItem p, SerROWarrantyReport r)
    {
        var beforeVat = Math.Round(p.Need * p.Factor * p.Price, 2, MidpointRounding.AwayFromZero);
        return new
        {
            itemID = p.Id,
            partID = p.PartId,
            partCode = p.PartCode,
            vieName = p.VieName,
            need = p.Need,
            factor = p.Factor,
            price = p.Price,
            unit = p.Unit,
            vat = p.VAT,
            warrantyStatus = p.WarrantyStatus,
            amountBeforeVat = beforeVat,
            amount = p.Amount,
            roID = p.ROId,
            dealerCode = r.DealerCode,
            rowNo = r.ROWNo,
            htcrowNo = r.HTCROWNo,
            frameNo = r.FrameNo,
            plateNo = r.PlateNo,
            modelName = r.ModelName,
            note = p.Note,
            expenseType = p.ExpenseType,
            rowPartType = p.ROWPartType,
            flagInTST = p.FlagInTST,
            flagAdd = p.FlagAdd,
            partOrderType = p.PartOrderType,
            partOrderNo = p.PartOrderNo,
            flagMainPart = p.FlagMainPart
        };
    }

    internal static byte[] BuildWarrantyCsv(List<SerROWarrantyReport> rows, IReadOnlyDictionary<string, string> dealerNames)
    {
        var sb = new StringBuilder();
        sb.AppendLine("RONo,HTCROWNo,DealerCode,DealerName,FrameNo,PlateNo,WarrantyRegistrationDate,Km,NaturalCode,CauseCode,CarStatus,TotalAmount,WarrantyStatusText,CusRequest,StartDate,FinishedDate,CreatedDate,Creator,Assistant,CusID,CusName,CusAddress,CusTel,CheckInDate,ApprovedDate,ApprovedBy,ROWTID,ErrorCodeCD,ErrorCodePN,FlagReadySend,PartIDError,SyncHMCDateTime,HMCApiStatus,ClmRcptNo,ModelName");
        foreach (var r in rows)
        {
            var dn = !string.IsNullOrWhiteSpace(r.DealerCode) && dealerNames.TryGetValue(r.DealerCode, out var name) ? name : "";
            sb.AppendLine(string.Join(",",
                Csv(r.RONo), Csv(r.HTCROWNo), Csv(r.DealerCode), Csv(dn), Csv(r.FrameNo), Csv(r.PlateNo),
                Csv(r.WarrantyRegistrationDate?.ToString("yyyy-MM-dd")), r.Km.ToString(CultureInfo.InvariantCulture),
                Csv(r.NaturalCode), Csv(r.CauseCode), Csv(r.CarStatus), r.TotalAmount.ToString("0.##", CultureInfo.InvariantCulture),
                Csv(r.WarrantyStatusText), Csv(r.CusRequest), Csv(r.StartDate?.ToString("yyyy-MM-dd")),
                Csv(r.FinishedDate?.ToString("yyyy-MM-dd")), Csv(r.CreatedDate.ToString("yyyy-MM-dd HH:mm:ss")),
                Csv(r.Creator), Csv(r.Assistant), r.CusId.ToString(CultureInfo.InvariantCulture),
                Csv(r.CusName), Csv(r.CusAddress), Csv(r.CusTel), Csv(r.CheckInDate?.ToString("yyyy-MM-dd")),
                Csv(r.ApprovedDate?.ToString("yyyy-MM-dd")), Csv(r.ApprovedBy), Csv(r.ROWTID),
                Csv(r.ErrorCodeCD), Csv(r.ErrorCodePN), Csv(r.FlagReadySend),
                Csv(r.PartIDError?.ToString(CultureInfo.InvariantCulture)), Csv(r.SyncHMCDateTime?.ToString("yyyy-MM-dd HH:mm:ss")),
                Csv(r.HMCApiStatus), Csv(r.ClmRcptNo), Csv(r.ModelName)));
        }
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private static string Csv(string? v) => $"\"{(v ?? "").Replace("\"", "\"\"")}\"";
}

// =========================================================================
// 2. SerROWarrantyReportHTCRLUController -> ISerROWarrantyReportHTCRLUService
// =========================================================================

public interface ISerROWarrantyReportHTCRLUService
{
    Task<SerApiResult<SerPagedData<object>>> SearchHQAsync(string? dealerCode, string? frameNo, DateTime? fromDate, DateTime? toDate, bool flagDataWh, int pageIndex, int pageSize);
    Task<SerApiResult<byte[]>> ExportHQAsync(string? dealerCode, string? frameNo, DateTime? fromDate, DateTime? toDate, bool flagDataWh);
}

/// <summary>
/// Port 1:1 SerROWarrantyReportHTCRLUController.cs (SearchHQ, ExportHQ) — Báo cáo bảo hành xe CKD.
/// </summary>
public class SerROWarrantyReportHTCRLUService(AppDbContext db) : ISerROWarrantyReportHTCRLUService
{
    private IQueryable<SerROWarrantyReport> BuildQuery(string? dealerCode, string? frameNo, DateTime fromDate, DateTime? toDate)
    {
        var q = WarrantyReportHtcQueryHelper.BaseAcceptedQuery(db, "RLU")
            .Where(x => x.CreatedDate >= fromDate.Date);

        if (toDate.HasValue)
            q = q.Where(x => x.CreatedDate < toDate.Value.Date.AddDays(1));

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(frameNo);
            q = q.Where(x => x.FrameNo != null && EF.Functions.Like(x.FrameNo, pat, "\\"));
        }
        return q;
    }

    public async Task<SerApiResult<SerPagedData<object>>> SearchHQAsync(string? dealerCode, string? frameNo, DateTime? fromDate, DateTime? toDate, bool flagDataWh, int pageIndex, int pageSize)
    {
        if (!fromDate.HasValue)
            return new(false, 400, "ErrCarSv.Ser_ROWarrantyReportHTCRLU_SearchHQ_InvalidFromDate", "Từ ngày không được trống.", null);
        if (toDate.HasValue && toDate.Value.Date < fromDate.Value.Date)
            return new(false, 400, "ErrCarSv.Ser_ROWarrantyReportHTCRLU_SearchHQ_InvalidToDate", "Đến ngày không được nhỏ hơn Từ ngày.", null);

        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(dealerCode, frameNo, fromDate.Value, toDate);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var dealerNames = await WarrantyReportHtcQueryHelper.LoadDealerNamesAsync(db);

        var items = rows.Select(r => WarrantyReportHtcQueryHelper.ProjectHeader(r, dealerNames)).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new(true, 200, "0", "OK", new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount));
    }

    public async Task<SerApiResult<byte[]>> ExportHQAsync(string? dealerCode, string? frameNo, DateTime? fromDate, DateTime? toDate, bool flagDataWh)
    {
        if (!fromDate.HasValue)
            return new(false, 400, "ErrCarSv.Ser_ROWarrantyReportHTCRLU_ExportHQ_InvalidFromDate", "Từ ngày không được trống.", null);
        if (toDate.HasValue && toDate.Value.Date < fromDate.Value.Date)
            return new(false, 400, "ErrCarSv.Ser_ROWarrantyReportHTCRLU_ExportHQ_InvalidToDate", "Đến ngày không được nhỏ hơn Từ ngày.", null);

        var rows = await BuildQuery(dealerCode, frameNo, fromDate.Value, toDate)
            .OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id).AsNoTracking().ToListAsync();
        var dealerNames = await WarrantyReportHtcQueryHelper.LoadDealerNamesAsync(db);
        return new(true, 200, "0", "OK", WarrantyReportHtcQueryHelper.BuildWarrantyCsv(rows, dealerNames));
    }
}

// =========================================================================
// 3. SerROWarrantyReportHTCRLUUController -> ISerROWarrantyReportHTCRLUUService
// =========================================================================

public interface ISerROWarrantyReportHTCRLUUService
{
    Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, int? rowId, int? roId, DateTime? fromDate, DateTime? toDate, string? status, string? frameNo, string? plateNo, string? isGetDetail, bool flagDataWh, int pageIndex, int pageSize);
    Task<SerApiResult<byte[]>> ExportSearchHQAsync(string? dealerCode, int? rowId, int? roId, DateTime? fromDate, DateTime? toDate, string? status, string? frameNo, string? plateNo, string? isGetDetail, bool flagDataWh);
}

/// <summary>
/// Port 1:1 SerROWarrantyReportHTCRLUUController.cs (SearchHQ, ExportSearchHQ) — Báo cáo bảo hành xe SOLATI.
/// </summary>
public class SerROWarrantyReportHTCRLUUService(AppDbContext db) : ISerROWarrantyReportHTCRLUUService
{
    private IQueryable<SerROWarrantyReport> BuildQuery(string? dealerCode, int? rowId, int? roId, DateTime fromDate, DateTime? toDate, string? frameNo, string? plateNo)
    {
        var q = WarrantyReportHtcQueryHelper.BaseAcceptedQuery(db, "RLUU")
            .Where(x => x.CreatedDate >= fromDate.Date);

        if (toDate.HasValue)
            q = q.Where(x => x.CreatedDate < toDate.Value.Date.AddDays(1));

        if (rowId.HasValue && rowId.Value > 0)
            q = q.Where(x => x.Id == rowId.Value);
        if (roId.HasValue && roId.Value > 0)
            q = q.Where(x => x.ROId == roId.Value);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pn = plateNo.Trim();
            q = q.Where(x => x.PlateNo == pn);
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(frameNo);
            q = q.Where(x => x.FrameNo != null && EF.Functions.Like(x.FrameNo, pat, "\\"));
        }
        return q;
    }

    public async Task<SerApiResult<object>> SearchHQAsync(string? dealerCode, int? rowId, int? roId, DateTime? fromDate, DateTime? toDate, string? status, string? frameNo, string? plateNo, string? isGetDetail, bool flagDataWh, int pageIndex, int pageSize)
    {
        if (!fromDate.HasValue)
            return new(false, 400, "ErrCarSv.Ser_InvReportPartTopVariationPrice_ExportSearchDL_InvalidFromDate", "Từ ngày không được trống.", null);
        if (toDate.HasValue && toDate.Value.Date < fromDate.Value.Date)
            return new(false, 400, "ErrCarSv.Ser_InvReportPartTopVariationPrice_ExportSearchDL_InvalidToDate", "Đến ngày không được nhỏ hơn Từ ngày.", null);

        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(dealerCode, rowId, roId, fromDate.Value, toDate, frameNo, plateNo);
        var total = await q.CountAsync();
        var includeDetail = !string.Equals(isGetDetail, "0", StringComparison.Ordinal);

        var rows = await (includeDetail
                ? q.Include(x => x.ServiceItems).Include(x => x.PartItems).Include(x => x.Transactions)
                : q)
            .OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var dealerNames = await WarrantyReportHtcQueryHelper.LoadDealerNamesAsync(db);
        var sysUsers = await db.SysUsers.AsNoTracking()
            .Select(u => new { u.UserCode, u.UserName, u.SUDealerCode })
            .ToListAsync();

        var hdrList = rows.Select(r => WarrantyReportHtcQueryHelper.ProjectHeader(r, dealerNames)).ToList();
        var svcList = includeDetail
            ? rows.SelectMany(r => r.ServiceItems.Select(s => WarrantyReportHtcQueryHelper.ProjectServiceItem(s, r))).ToList()
            : [];
        var partList = includeDetail
            ? rows.SelectMany(r => r.PartItems.Select(p => WarrantyReportHtcQueryHelper.ProjectPartItem(p, r))).ToList()
            : [];
        var txList = includeDetail
            ? rows.SelectMany(r => r.Transactions.Select(t => (object)new { t.Id, rowId = t.ROWId, t.ROWNo, t.Creator, t.CreatedDate, t.CurrentStatus, t.Note })).ToList()
            : [];

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new(true, 200, "0", "OK", new
        {
            pageIndex,
            pageSize,
            itemCount = total,
            pageCount,
            lst_Ser_ROWarrantyReport = hdrList,
            lst_Ser_ROWarrantyReportTransaction = txList,
            lst_Sys_User = sysUsers,
            lst_Ser_ROWarrantyReportPartItems = partList,
            lst_Ser_ROWarrantyReportServiceItems = svcList
        });
    }

    public async Task<SerApiResult<byte[]>> ExportSearchHQAsync(string? dealerCode, int? rowId, int? roId, DateTime? fromDate, DateTime? toDate, string? status, string? frameNo, string? plateNo, string? isGetDetail, bool flagDataWh)
    {
        if (!fromDate.HasValue)
            return new(false, 400, "ErrCarSv.Ser_InvReportPartTopVariationPrice_ExportSearchDL_InvalidFromDate", "Từ ngày không được trống.", null);
        if (toDate.HasValue && toDate.Value.Date < fromDate.Value.Date)
            return new(false, 400, "ErrCarSv.Ser_InvReportPartTopVariationPrice_ExportSearchDL_InvalidToDate", "Đến ngày không được nhỏ hơn Từ ngày.", null);

        var rows = await BuildQuery(dealerCode, rowId, roId, fromDate.Value, toDate, frameNo, plateNo)
            .OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id).AsNoTracking().ToListAsync();
        var dealerNames = await WarrantyReportHtcQueryHelper.LoadDealerNamesAsync(db);
        return new(true, 200, "0", "OK", WarrantyReportHtcQueryHelper.BuildWarrantyCsv(rows, dealerNames));
    }
}

// =========================================================================
// 4. SerROWarrantyReportHTMVController -> ISerROWarrantyReportHTMVService
// =========================================================================

public interface ISerROWarrantyReportHTMVService
{
    Task<SerApiResult<SerPagedData<object>>> SearchHQAsync(string? dealerCode, string? frameNo, DateTime? fromDate, DateTime? toDate, bool flagDataWh, int pageIndex, int pageSize);
    Task<SerApiResult<byte[]>> ExportHQAsync(string? dealerCode, string? plateNo, DateTime? fromDate, DateTime? toDate, bool flagDataWh);
}

/// <summary>
/// Port 1:1 SerROWarrantyReportHTMVController.cs (SearchHQ, ExportHQ) — Báo cáo bảo hành xe HTMV.
/// </summary>
public class SerROWarrantyReportHTMVService(AppDbContext db) : ISerROWarrantyReportHTMVService
{
    private IQueryable<SerROWarrantyReport> BuildQuery(string? dealerCode, string? frameNo, string? plateNo, DateTime fromDate, DateTime? toDate)
    {
        var q = WarrantyReportHtcQueryHelper.BaseAcceptedQuery(db, "HTMV")
            .Where(x => x.CreatedDate >= fromDate.Date);

        if (toDate.HasValue)
            q = q.Where(x => x.CreatedDate < toDate.Value.Date.AddDays(1));

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(frameNo);
            q = q.Where(x => x.FrameNo != null && EF.Functions.Like(x.FrameNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(x => x.PlateNo != null && EF.Functions.Like(x.PlateNo, pat, "\\"));
        }
        return q;
    }

    public async Task<SerApiResult<SerPagedData<object>>> SearchHQAsync(string? dealerCode, string? frameNo, DateTime? fromDate, DateTime? toDate, bool flagDataWh, int pageIndex, int pageSize)
    {
        if (!fromDate.HasValue)
            return new(false, 400, "ErrCarSv.Ser_ROWarrantyReportHTMV_SearchHQ_InvalidFromDate", "Từ ngày không được trống.", null);
        if (toDate.HasValue && toDate.Value.Date < fromDate.Value.Date)
            return new(false, 400, "ErrCarSv.Ser_ROWarrantyReportHTMV_SearchHQ_Fromdatecannotbelessthanarrivaldate", "Đến ngày không được nhỏ hơn Từ ngày.", null);

        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(dealerCode, frameNo, null, fromDate.Value, toDate);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var dealerNames = await WarrantyReportHtcQueryHelper.LoadDealerNamesAsync(db);

        var items = rows.Select(r => WarrantyReportHtcQueryHelper.ProjectHeader(r, dealerNames)).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new(true, 200, "0", "OK", new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount));
    }

    public async Task<SerApiResult<byte[]>> ExportHQAsync(string? dealerCode, string? plateNo, DateTime? fromDate, DateTime? toDate, bool flagDataWh)
    {
        if (!fromDate.HasValue)
            return new(false, 400, "ErrCarSv.Ser_ROWarrantyReportHTMV_ExportHQ_InvalidFromDate", "Từ ngày không được trống.", null);
        if (toDate.HasValue && toDate.Value.Date < fromDate.Value.Date)
            return new(false, 400, "ErrCarSv.Ser_ROWarrantyReportHTMV_ExportHQ_Fromdatecannotbelessthanarrivaldate", "Đến ngày không được nhỏ hơn Từ ngày.", null);

        var rows = await BuildQuery(dealerCode, null, plateNo, fromDate.Value, toDate)
            .OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id).AsNoTracking().ToListAsync();
        var dealerNames = await WarrantyReportHtcQueryHelper.LoadDealerNamesAsync(db);
        return new(true, 200, "0", "OK", WarrantyReportHtcQueryHelper.BuildWarrantyCsv(rows, dealerNames));
    }
}
