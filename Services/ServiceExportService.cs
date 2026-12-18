using System.Globalization;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;
using PdfSharpCore;
using PdfSharpCore.Drawing;
using PdfSharpCore.Fonts;
using PdfSharpCore.Pdf;

namespace MiniService.Services;

public sealed record TableExportRequest(
    string? Title,
    string? SheetName,
    List<string>? Columns,
    List<List<object?>>? Rows);

public interface IServiceExportService
{
    byte[] ExportTableXlsx(TableExportRequest req);
    byte[] ExportTablePdf(TableExportRequest req);
    Task<byte[]> ExportRoWorkbookAsync(string? dealerCode = null, string? plateNo = null, string? roNo = null, string? cusName = null, CancellationToken ct = default);
    Task<byte[]?> ExportRoSlipPdfAsync(int roId, CancellationToken ct = default);
    Task<byte[]> ExportServiceSummaryPdfAsync(string? dealerCode = null, CancellationToken ct = default);
    Task<byte[]> ExportWarrantyWorkbookAsync(string? dealerCode = null, string? plateNo = null, string? frameNo = null, CancellationToken ct = default);
    Task<byte[]> ExportWorkshopBiWorkbookAsync(string? dealerCode = null, CancellationToken ct = default);
    Task<byte[]> ExportWorkshopBiPdfAsync(string? dealerCode = null, CancellationToken ct = default);
}

internal sealed class UnicodePdfFontResolver : IFontResolver
{
    private static readonly Lazy<(byte[] Regular, byte[] Bold, byte[] Italic, byte[] BoldItalic)> Fonts = new(LoadFontBytes);

    public string DefaultFontName => "DejaVu Sans";

    public byte[] GetFont(string faceName)
    {
        var f = Fonts.Value;
        return faceName switch
        {
            "DejaVuSans#Bold" => f.Bold,
            "DejaVuSans#Italic" => f.Italic,
            "DejaVuSans#BoldItalic" => f.BoldItalic,
            _ => f.Regular
        };
    }

    public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
    {
        if (isBold && isItalic) return new FontResolverInfo("DejaVuSans#BoldItalic");
        if (isBold) return new FontResolverInfo("DejaVuSans#Bold");
        if (isItalic) return new FontResolverInfo("DejaVuSans#Italic");
        return new FontResolverInfo("DejaVuSans#Regular");
    }

    private static (byte[] Regular, byte[] Bold, byte[] Italic, byte[] BoldItalic) LoadFontBytes()
    {
        string[] regularCandidates =
        [
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
            "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
            @"C:\Windows\Fonts\segoeui.ttf",
            @"C:\Windows\Fonts\arial.ttf"
        ];
        string[] boldCandidates =
        [
            "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
            "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
            @"C:\Windows\Fonts\segoeuib.ttf",
            @"C:\Windows\Fonts\arialbd.ttf"
        ];
        string[] italicCandidates =
        [
            "/usr/share/fonts/truetype/dejavu/DejaVuSans-Oblique.ttf",
            "/usr/share/fonts/truetype/liberation/LiberationSans-Italic.ttf",
            @"C:\Windows\Fonts\segoeuii.ttf",
            @"C:\Windows\Fonts\ariali.ttf"
        ];
        string[] boldItalicCandidates =
        [
            "/usr/share/fonts/truetype/dejavu/DejaVuSans-BoldOblique.ttf",
            "/usr/share/fonts/truetype/liberation/LiberationSans-BoldItalic.ttf",
            @"C:\Windows\Fonts\segoeuiz.ttf",
            @"C:\Windows\Fonts\arialbi.ttf"
        ];

        var reg = ReadFirstExisting(regularCandidates)
            ?? throw new InvalidOperationException("Không tìm thấy font Unicode cho PDF (DejaVu Sans / Liberation Sans / Segoe UI / Arial).");
        var bold = ReadFirstExisting(boldCandidates) ?? reg;
        var italic = ReadFirstExisting(italicCandidates) ?? reg;
        var boldItalic = ReadFirstExisting(boldItalicCandidates) ?? bold;
        return (reg, bold, italic, boldItalic);
    }

    private static byte[]? ReadFirstExisting(string[] paths)
    {
        foreach (var p in paths)
        {
            if (File.Exists(p)) return File.ReadAllBytes(p);
        }
        return null;
    }
}

public sealed class ServiceExportService(AppDbContext db) : IServiceExportService
{
    public const int MaxColumns = 50;
    public const int MaxRows = 10_000;

    private const string PdfFontFamily = "DejaVu Sans";
    private static readonly object FontLock = new();
    private static bool _fontResolverInitialized;

    private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly XLColor TealHeaderColor = XLColor.FromHtml("#0F766E");
    private static readonly XLColor BorderColor = XLColor.FromHtml("#CBD5E1");
    private static readonly XLColor ZebraRowColor = XLColor.FromHtml("#F8FAFC");

    private static readonly XColor BrandTeal = XColor.FromArgb(0x0F, 0x76, 0x6E);
    private static readonly XColor BrandSky = XColor.FromArgb(0x03, 0x69, 0xA1);
    private static readonly XColor BrandSubInk = XColor.FromArgb(0xCC, 0xFB, 0xF1);
    private static readonly XColor DarkInk = XColor.FromArgb(0x0F, 0x17, 0x2A);
    private static readonly XColor MutedInk = XColor.FromArgb(0x64, 0x74, 0x8B);
    private static readonly XColor PdfZebraBg = XColor.FromArgb(0xF8, 0xFA, 0xFC);
    private static readonly XColor PdfBorderClr = XColor.FromArgb(0xCB, 0xD5, 0xE1);
    private static readonly XColor PdfRowLineClr = XColor.FromArgb(0xE2, 0xE8, 0xF0);
    private static readonly XColor PdfSoftTealBg = XColor.FromArgb(0xF0, 0xFD, 0xFA);

    static ServiceExportService()
    {
        EnsureFontResolver();
    }

    private static void EnsureFontResolver()
    {
        if (_fontResolverInitialized) return;
        lock (FontLock)
        {
            if (_fontResolverInitialized) return;
            try
            {
                GlobalFontSettings.FontResolver = new UnicodePdfFontResolver();
            }
            catch (InvalidOperationException ex)
            {
                // FontResolver already settled in process
                Serilog.Log.Debug(ex, "ServiceExportService: FontResolver đã được khóa trước đó, giữ nguyên cấu hình hiện hành.");
            }
            _fontResolverInitialized = true;
        }
    }

    public byte[] ExportTableXlsx(TableExportRequest req)
    {
        var cols = (req.Columns ?? [])
            .Take(MaxColumns)
            .Select((c, i) => string.IsNullOrWhiteSpace(c) ? $"Cot_{i + 1}" : c.Trim())
            .ToList();
        if (cols.Count == 0) cols.Add("DuLieu");

        var rows = (req.Rows ?? []).Take(MaxRows).ToList();
        var sheetName = SanitizeSheetName(req.SheetName ?? req.Title ?? "Export");

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(sheetName);
        WriteStyledSheet(ws, cols, rows.Select(r => NormalizeRowValues(r, cols.Count)).ToList());

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] ExportTablePdf(TableExportRequest req)
    {
        EnsureFontResolver();

        var cols = (req.Columns ?? [])
            .Take(MaxColumns)
            .Select((c, i) => string.IsNullOrWhiteSpace(c) ? $"Cột {i + 1}" : c.Trim())
            .ToList();
        if (cols.Count == 0) cols.Add("Dữ liệu");

        var rows = (req.Rows ?? []).Take(MaxRows).ToList();
        var title = string.IsNullOrWhiteSpace(req.Title) ? "Báo cáo dữ liệu" : req.Title.Trim();
        var isLandscape = cols.Count > 6;

        using var pdf = new PdfBuilder(
            landscape: isLandscape,
            title: title,
            subtitle: $"Tổng số dòng: {rows.Count:N0}",
            brandAccent: BrandTeal,
            brandLabel: "Hyundai Service Workshop Pro",
            footerLabel: $"MiniService · {Truncate(title, 60)}");

        var tableCols = cols.Select(c => (c, 1.0, false)).ToArray();
        var tableRows = rows.Select(r =>
        {
            var arr = new string[cols.Count];
            for (var i = 0; i < cols.Count; i++)
                arr[i] = i < (r?.Count ?? 0) ? FormatPdfText(r![i]) : "";
            return arr;
        }).ToList();

        pdf.DrawTable(tableCols, tableRows, "Không có dữ liệu.");
        return pdf.SaveBytes();
    }

    public async Task<byte[]> ExportServiceSummaryPdfAsync(string? dealerCode = null, CancellationToken ct = default)
    {
        EnsureFontResolver();

        // Chỉ tổng hợp RO đã thanh toán/quyết toán (PAID/FNS) — loại báo giá (CRE) và RO đã hủy (REJ) khỏi doanh thu.
        var roQuery = db.ROs.AsNoTracking()
            .Where(r => r.Status == ROStatus.Paid || r.Status == ROStatus.Finished);

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            roQuery = roQuery.Where(r => r.DealerCode != null && r.DealerCode.ToUpper() == dc);
        }

        var ros = await roQuery
            .OrderByDescending(r => r.Id)
            .Take(100)
            .Select(r => new
            {
                r.Code,
                r.DealerCode,
                Plate = r.PlateNo ?? (r.Car != null ? r.Car.Plate : null),
                Model = r.ModelName ?? (r.Car != null ? r.Car.Model : null),
                CustomerName = r.CusName ?? (r.Customer != null ? r.Customer.Name : null),
                IntakeTime = r.IntakeAt ?? r.CreatedAt,
                r.LaborTotal,
                r.PartTotal,
                r.TotalAfterVat,
                r.Status
            })
            .ToListAsync(ct);
        var totalAfterVat = ros.Sum(r => r.TotalAfterVat);
        var dealerTitle = string.IsNullOrWhiteSpace(dealerCode) ? "Tất cả đại lý" : dealerCode.Trim().ToUpperInvariant();

        using var pdf = new PdfBuilder(
            landscape: true,
            title: "BÁO CÁO TỔNG HỢP LỆNH SỬA CHỮA & XƯỞNG DỊCH VỤ",
            subtitle: $"Phạm vi: {dealerTitle} · Số lệnh RO: {ros.Count:N0} · Tổng doanh thu sau VAT: {FormatMoney(totalAfterVat)} đ",
            brandAccent: BrandTeal,
            brandLabel: "HYUNDAI SERVICE WORKSHOP PRO",
            footerLabel: $"Báo cáo tổng hợp xưởng dịch vụ ({dealerTitle})");

        var cols = new (string Header, double Weight, bool Right)[]
        {
            ("Số RO", 1.2, false),
            ("Đại lý", 0.8, false),
            ("Biển số", 1.0, false),
            ("Model xe", 1.3, false),
            ("Khách hàng", 1.6, false),
            ("Ngày vào xưởng", 1.2, false),
            ("Tiền công", 1.0, true),
            ("Phụ tùng", 1.0, true),
            ("Tổng sau VAT", 1.1, true),
            ("Trạng thái", 1.2, false)
        };

        var rows = ros.Select(r =>
        {
            var st = Ui.Status(r.Status);
            return new[]
            {
                r.Code,
                r.DealerCode ?? "—",
                r.Plate ?? "—",
                r.Model ?? "—",
                r.CustomerName ?? "—",
                r.IntakeTime.ToString("dd/MM/yyyy HH:mm"),
                FormatMoney(r.LaborTotal),
                FormatMoney(r.PartTotal),
                FormatMoney(r.TotalAfterVat),
                $"{st.code} - {st.text}"
            };
        }).ToList();

        pdf.DrawTable(cols, rows, "Chưa có dữ liệu Lệnh sửa chữa.");
        return pdf.SaveBytes();
    }

    public async Task<byte[]> ExportRoWorkbookAsync(
        string? dealerCode = null,
        string? plateNo = null,
        string? roNo = null,
        string? cusName = null,
        CancellationToken ct = default)
    {
        var roQuery = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            roQuery = roQuery.Where(r => r.DealerCode != null && r.DealerCode.ToUpper() == dc);
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pl = plateNo.Trim().ToLowerInvariant();
            roQuery = roQuery.Where(r =>
                (r.PlateNo != null && r.PlateNo.ToLower().Contains(pl)) ||
                (r.Car != null && r.Car.Plate.ToLower().Contains(pl)));
        }
        if (!string.IsNullOrWhiteSpace(roNo))
        {
            var rn = roNo.Trim().ToLowerInvariant();
            roQuery = roQuery.Where(r => r.Code.ToLower().Contains(rn));
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var cn = cusName.Trim().ToLowerInvariant();
            roQuery = roQuery.Where(r =>
                (r.CusName != null && r.CusName.ToLower().Contains(cn)) ||
                (r.Customer != null && r.Customer.Name.ToLower().Contains(cn)));
        }

        var ros = await roQuery.OrderByDescending(r => r.Id).Take(MaxRows).AsNoTracking().ToListAsync(ct);

        var warQuery = db.SerROWarrantyReports.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            warQuery = warQuery.Where(w => w.DealerCode != null && w.DealerCode.ToUpper() == dc);
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pl = plateNo.Trim().ToLowerInvariant();
            warQuery = warQuery.Where(w => w.PlateNo != null && w.PlateNo.ToLower().Contains(pl));
        }
        if (!string.IsNullOrWhiteSpace(roNo))
        {
            var rn = roNo.Trim().ToLowerInvariant();
            warQuery = warQuery.Where(w => w.RONo != null && w.RONo.ToLower().Contains(rn));
        }
        var warranties = await warQuery.OrderByDescending(w => w.Id).Take(MaxRows).AsNoTracking().ToListAsync(ct);

        using var wb = new XLWorkbook();

        var roHeaders = new List<string>
        {
            "ROID", "Số RO", "Đại lý", "Trạng thái", "Biển số", "Model", "Số khung (VIN)",
            "Khách hàng", "SĐT", "Số KM", "CVDV", "Kỹ thuật viên", "Ngày vào xưởng",
            "Dự kiến giao", "Tiền công", "Tiền phụ tùng", "Tổng sau VAT"
        };
        var roRows = ros.Select(r => new List<object?>
        {
            r.Id,
            r.Code,
            r.DealerCode ?? "",
            $"{Ui.Status(r.Status).code} - {Ui.Status(r.Status).text}",
            r.PlateNo ?? r.Car?.Plate ?? "",
            r.ModelName ?? r.Car?.Model ?? "",
            r.FrameNo ?? r.Car?.Vin ?? "",
            r.CusName ?? r.Customer?.Name ?? "",
            r.CusMobile ?? r.CusTel ?? r.Customer?.Phone ?? "",
            r.Odometer,
            r.ServiceAdvisor ?? r.CreatedBy,
            r.Technician ?? "",
            (r.IntakeAt ?? r.CreatedAt).ToString("dd/MM/yyyy HH:mm"),
            r.ExpectedDelivery?.ToString("dd/MM/yyyy HH:mm") ?? "",
            r.LaborTotal,
            r.PartTotal,
            r.TotalAfterVat
        }).ToList();
        WriteStyledSheet(wb.Worksheets.Add("LenhSuaChua_RO"), roHeaders, roRows, new double[]
        {
            10, 18, 12, 20, 14, 22, 20, 24, 15, 12, 18, 18, 18, 18, 16, 16, 18
        });

        var svcHeaders = new List<string>
        {
            "ROID", "Số RO", "Biển số", "Mã công việc", "Tên công việc", "Loại SC",
            "Đối tượng", "Giờ ĐM", "Đơn giá", "Hệ số", "VAT %", "Trước VAT", "Sau VAT", "Kỹ thuật viên", "Trạng thái"
        };
        var svcRows = new List<List<object?>>();
        foreach (var r in ros)
        {
            foreach (var l in r.Lines.Where(x => x.Type == LineType.Labor))
            {
                svcRows.Add(
                [
                    r.Id, r.Code, r.PlateNo ?? r.Car?.Plate ?? "",
                    l.ItemCode ?? "", l.Name, l.ROType ?? "", l.ExpenseType,
                    l.StdManHour, l.UnitPrice, l.Factor, l.VAT,
                    l.BeforeVatAmount, l.AfterVatAmount, l.EngineerName ?? "",
                    l.Status == "1" ? "Hoàn thành" : "Đang xử lý"
                ]);
                if (svcRows.Count >= MaxRows) break;
            }
            if (svcRows.Count >= MaxRows) break;
        }
        WriteStyledSheet(wb.Worksheets.Add("HangMucCongViec"), svcHeaders, svcRows, new double[]
        {
            10, 18, 14, 15, 34, 12, 14, 10, 15, 10, 10, 16, 16, 18, 14
        });

        var partHeaders = new List<string>
        {
            "ROID", "Số RO", "Biển số", "Mã phụ tùng", "Tên phụ tùng", "ĐVT",
            "Số lượng", "Đơn giá", "Hệ số", "VAT %", "Trước VAT", "Sau VAT", "Đối tượng", "PT chính"
        };
        var partRows = new List<List<object?>>();
        foreach (var r in ros)
        {
            foreach (var l in r.Lines.Where(x => x.Type == LineType.Part))
            {
                partRows.Add(
                [
                    r.Id, r.Code, r.PlateNo ?? r.Car?.Plate ?? "",
                    l.ItemCode ?? "", l.Name, l.Unit ?? "Cái",
                    l.Quantity, l.UnitPrice, l.Factor, l.VAT,
                    l.BeforeVatAmount, l.AfterVatAmount, l.ExpenseType,
                    l.FlagPTC == "1" ? "Có" : "Không"
                ]);
                if (partRows.Count >= MaxRows) break;
            }
            if (partRows.Count >= MaxRows) break;
        }
        WriteStyledSheet(wb.Worksheets.Add("PhuTungThayThe"), partHeaders, partRows, new double[]
        {
            10, 18, 14, 16, 34, 10, 12, 15, 10, 10, 16, 16, 14, 12
        });

        var warHeaders = new List<string>
        {
            "ROWID", "Số BCBH", "Số RO", "Đại lý", "Biển số", "Số khung (VIN)",
            "Khách hàng", "Loại BH", "Lỗi PN", "Lỗi CD", "Tổng tiền BH", "Trạng thái", "Ngày tạo"
        };
        var warRows = warranties.Select(w => new List<object?>
        {
            w.Id, w.ROWNo, w.RONo ?? "", w.DealerCode ?? "",
            w.PlateNo ?? "", w.FrameNo ?? "", w.CusName ?? "",
            w.ROWTypeName ?? w.ROWTypeCode, w.ErrorCodePN, w.ErrorCodeCD,
            w.TotalAmount, w.WarrantyStatusText, w.CreatedDate.ToString("dd/MM/yyyy HH:mm")
        }).ToList();
        WriteStyledSheet(wb.Worksheets.Add("BaoHanh_Warranty"), warHeaders, warRows, new double[]
        {
            10, 20, 18, 12, 14, 20, 24, 22, 12, 12, 16, 18, 18
        });

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]?> ExportRoSlipPdfAsync(int roId, CancellationToken ct = default)
    {
        EnsureFontResolver();

        var ro = await db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == roId, ct);

        if (ro is null) return null;

        MstDealer? dealer = null;
        if (!string.IsNullOrWhiteSpace(ro.DealerCode))
        {
            dealer = await db.MstDealers.AsNoTracking()
                .FirstOrDefaultAsync(d => d.DealerCode == ro.DealerCode, ct);
        }

        var laborLines = ro.Lines.Where(l => l.Type == LineType.Labor).OrderBy(l => l.Id).ToList();
        var partLines = ro.Lines.Where(l => l.Type == LineType.Part).OrderBy(l => l.Id).ToList();

        var laborBefore = laborLines.Sum(l => l.BeforeVatAmount);
        var laborVat = laborLines.Sum(l => l.VatAmount);
        var partBefore = partLines.Sum(l => l.BeforeVatAmount);
        var partVat = partLines.Sum(l => l.VatAmount);
        var subtotal = laborBefore + partBefore;
        var totalVat = laborVat + partVat;
        var grandTotal = subtotal + totalVat;

        var cusName = ro.CusName ?? ro.Customer?.Name ?? "—";
        var cusPhone = ro.CusMobile ?? ro.CusTel ?? ro.Customer?.Phone ?? ro.Customer?.Mobile ?? "—";
        var cusAddress = ro.CusAddress ?? ro.Customer?.Address ?? "—";
        var cusTax = ro.CusTaxCode ?? ro.Customer?.TaxCode ?? "—";

        var plate = ro.PlateNo ?? ro.Car?.Plate ?? "—";
        var model = ro.ModelName ?? ro.Car?.Model ?? "—";
        var vin = ro.FrameNo ?? ro.Car?.Vin ?? "—";
        var engineNo = ro.EngineNo ?? ro.Car?.EngineNo ?? "—";
        var statusTuple = Ui.Status(ro.Status);

        var dealerTitle = dealer?.DealerName ?? $"Xưởng Dịch Vụ Ô Tô ({ro.DealerCode ?? "VNN054"})";
        var dealerAddress = dealer?.GarageAddress ?? dealer?.CompanyAddress ?? "Trung tâm Dịch vụ Sửa chữa & Bảo dưỡng Chính hãng";
        var dealerPhone = dealer?.GaragePhoneNo ?? dealer?.PhoneNo ?? "";

        using var pdf = new PdfBuilder(
            landscape: false,
            title: "LỆNH SỬA CHỮA & BÁO GIÁ XƯỞNG DỊCH VỤ (RO)",
            subtitle: $"Số RO: {ro.Code} · Trạng thái: {statusTuple.code} ({statusTuple.text}) · Lập lúc: {ro.CreatedAt:dd/MM/yyyy HH:mm}",
            brandAccent: BrandTeal,
            brandLabel: dealerTitle,
            footerLabel: $"Phiếu RO #{ro.Code} — {(string.IsNullOrWhiteSpace(dealerPhone) ? dealerAddress : $"Hotline: {dealerPhone}")}");

        pdf.DrawTwoColumnBoxes(
            "THÔNG TIN KHÁCH HÀNG",
            [
                $"Khách hàng: {cusName}",
                $"Điện thoại: {cusPhone}",
                $"Địa chỉ: {cusAddress}",
                $"Mã số thuế: {cusTax}",
                $"Cố vấn DV: {ro.ServiceAdvisor ?? ro.CreatedBy}"
            ],
            "THÔNG TIN XE & TIẾP NHẬN",
            [
                $"Biển số: {plate}   |   Số KM: {ro.Odometer:N0} km",
                $"Model: {model}",
                $"Số khung (VIN): {vin}",
                $"Số máy: {engineNo}",
                $"Vào xưởng: {(ro.IntakeAt ?? ro.CreatedAt):dd/MM/yyyy HH:mm} | Hẹn giao: {(ro.ExpectedDelivery?.ToString("dd/MM/yyyy HH:mm") ?? "—")}"
            ]);

        if (!string.IsNullOrWhiteSpace(ro.CustomerRequest) || !string.IsNullOrWhiteSpace(ro.IntakeNote))
        {
            var noteLines = new List<string>();
            if (!string.IsNullOrWhiteSpace(ro.CustomerRequest)) noteLines.Add($"Yêu cầu khách hàng: {ro.CustomerRequest}");
            if (!string.IsNullOrWhiteSpace(ro.IntakeNote)) noteLines.Add($"Tình trạng tiếp nhận: {ro.IntakeNote}");
            pdf.DrawInfoLines(noteLines);
        }

        pdf.DrawSectionTitle($"1. HẠNG MỤC CÔNG VIỆC SỬA CHỮA ({laborLines.Count})");
        pdf.DrawTable(
            [
                ("STT", 0.5, false),
                ("Mã CV", 1.1, false),
                ("Nội dung công việc", 3.4, false),
                ("SL/Giờ", 0.8, true),
                ("Đơn giá", 1.2, true),
                ("VAT %", 0.7, true),
                ("Thành tiền", 1.4, true)
            ],
            laborLines.Select((l, i) => new[]
            {
                (i + 1).ToString(CultureInfo.InvariantCulture),
                l.ItemCode ?? "—",
                l.Name,
                FormatDec(l.Quantity),
                FormatMoney(l.UnitPrice),
                $"{FormatDec(l.VAT)}%",
                FormatMoney(l.AfterVatAmount)
            }).ToList(),
            "Không có hạng mục công việc.");

        pdf.DrawSectionTitle($"2. PHỤ TÙNG & VẬT TƯ THAY THẾ ({partLines.Count})");
        pdf.DrawTable(
            [
                ("STT", 0.5, false),
                ("Mã PT", 1.1, false),
                ("Tên phụ tùng / vật tư", 3.1, false),
                ("ĐVT", 0.7, false),
                ("SL", 0.6, true),
                ("Đơn giá", 1.1, true),
                ("VAT %", 0.7, true),
                ("Thành tiền", 1.3, true)
            ],
            partLines.Select((p, i) => new[]
            {
                (i + 1).ToString(CultureInfo.InvariantCulture),
                p.ItemCode ?? "—",
                p.Name,
                p.Unit ?? "Cái",
                FormatDec(p.Quantity),
                FormatMoney(p.UnitPrice),
                $"{FormatDec(p.VAT)}%",
                FormatMoney(p.AfterVatAmount)
            }).ToList(),
            "Không có phụ tùng thay thế.");

        pdf.DrawTotalsBox(
        [
            ("Tiền công sửa chữa (trước VAT):", FormatMoney(laborBefore) + " đ"),
            ("Tiền phụ tùng (trước VAT):", FormatMoney(partBefore) + " đ"),
            ("Tổng tiền trước thuế (Subtotal):", FormatMoney(subtotal) + " đ"),
            ("Tổng tiền thuế VAT:", FormatMoney(totalVat) + " đ")
        ], "TỔNG CỘNG THANH TOÁN:", FormatMoney(grandTotal) + " đ");

        pdf.DrawSignatures(
        [
            ("CỐ VẤN DỊCH VỤ", ro.ServiceAdvisor ?? ro.CreatedBy),
            ("KỸ THUẬT VIÊN", ro.Technician ?? ""),
            ("KHÁCH HÀNG", cusName)
        ]);

        return pdf.SaveBytes();
    }

    public async Task<byte[]> ExportWarrantyWorkbookAsync(
        string? dealerCode = null,
        string? plateNo = null,
        string? frameNo = null,
        CancellationToken ct = default)
    {
        var query = db.SerROWarrantyReports.AsNoTracking()
            .Include(w => w.ServiceItems)
            .Include(w => w.PartItems)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            query = query.Where(w => w.DealerCode != null && w.DealerCode.ToUpper() == dc);
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pl = plateNo.Trim().ToLowerInvariant();
            query = query.Where(w => w.PlateNo != null && w.PlateNo.ToLower().Contains(pl));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var fn = frameNo.Trim().ToLowerInvariant();
            query = query.Where(w => w.FrameNo != null && w.FrameNo.ToLower().Contains(fn));
        }

        var list = await query.OrderByDescending(w => w.Id).Take(MaxRows).AsNoTracking().ToListAsync(ct);

        using var wb = new XLWorkbook();

        var headers = new List<string>
        {
            "ROWID", "Số BCBH", "Số RO", "Đại lý", "Biển số", "Số khung (VIN)",
            "Khách hàng", "Model", "Km", "Loại BH", "Chi tiết loại", "Mã lỗi PN", "Mã lỗi CD",
            "Triệu chứng", "Chẩn đoán", "Tổng tiền BH", "Trạng thái", "Ngày tạo", "Ngày duyệt", "Người duyệt", "Ghi chú"
        };
        var rows = list.Select(w => new List<object?>
        {
            w.Id, w.ROWNo, w.RONo ?? "", w.DealerCode ?? "",
            w.PlateNo ?? "", w.FrameNo ?? "", w.CusName ?? "", w.ModelName ?? "", w.Km,
            w.ROWTypeName ?? w.ROWTypeCode, w.ROWTypeDtlName ?? w.ROWTypeDtlCode,
            w.ErrorCodePN, w.ErrorCodeCD, w.CusRequest, w.CarStatus,
            w.TotalAmount, w.WarrantyStatusText,
            w.CreatedDate.ToString("dd/MM/yyyy HH:mm"),
            w.ApprovedDate?.ToString("dd/MM/yyyy HH:mm") ?? "",
            w.ApprovedBy ?? "", w.Note ?? ""
        }).ToList();

        WriteStyledSheet(wb.Worksheets.Add("BaoCaoBaoHanh"), headers, rows, new double[]
        {
            10, 20, 18, 12, 14, 20, 22, 20, 10, 18, 18, 12, 12, 28, 28, 16, 18, 18, 18, 16, 24
        });

        var svcHeaders = new List<string>
        {
            "ROWID", "Số BCBH", "Mã CV", "Tên công việc", "Loại CV", "Giờ ĐM", "Giờ TT",
            "Hệ số", "Đơn giá", "VAT %", "Thành tiền", "Trạng thái"
        };
        var svcRows = new List<List<object?>>();
        foreach (var w in list)
        {
            foreach (var s in w.ServiceItems)
            {
                svcRows.Add(
                [
                    w.Id, w.ROWNo, s.SerCode ?? s.SerId, s.SerName ?? "", s.ROWSerType,
                    s.StdManHour, s.ActManHour, s.Factor, s.Price, s.VAT, s.Amount,
                    SerWarrantyStatusCode.ToTextVi(s.WarrantyStatus)
                ]);
                if (svcRows.Count >= MaxRows) break;
            }
            if (svcRows.Count >= MaxRows) break;
        }
        WriteStyledSheet(wb.Worksheets.Add("CongViecBaoHanh"), svcHeaders, svcRows, new double[]
        {
            10, 20, 15, 32, 12, 10, 10, 10, 15, 10, 16, 16
        });

        var partHeaders = new List<string>
        {
            "ROWID", "Số BCBH", "Mã PT", "Tên phụ tùng", "ĐVT", "Loại PT",
            "SL", "Đơn giá", "VAT %", "Thành tiền", "Số ĐH NCC", "Trạng thái"
        };
        var partRows = new List<List<object?>>();
        foreach (var w in list)
        {
            foreach (var p in w.PartItems)
            {
                partRows.Add(
                [
                    w.Id, w.ROWNo, p.PartCode ?? "", p.VieName ?? "", p.Unit ?? "Cái",
                    p.ROWPartType, p.Quantity, p.Price, p.VAT, p.Amount,
                    p.PartOrderNo ?? "", SerWarrantyStatusCode.ToTextVi(p.WarrantyStatus)
                ]);
                if (partRows.Count >= MaxRows) break;
            }
            if (partRows.Count >= MaxRows) break;
        }
        WriteStyledSheet(wb.Worksheets.Add("PhuTungBaoHanh"), partHeaders, partRows, new double[]
        {
            10, 20, 16, 32, 10, 12, 10, 15, 10, 16, 18, 16
        });

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]> ExportWorkshopBiWorkbookAsync(string? dealerCode = null, CancellationToken ct = default)
    {
        var bi = await WorkshopBiService.ComputeAsync(db, dealerCode, ct);
        using var wb = new XLWorkbook();

        var kpiRows = new List<List<object?>>
        {
            new() { "Công suất Xưởng", "Tổng số Lệnh sửa chữa (RO)", bi.TotalROs, bi.DealerScope },
            new() { "Công suất Xưởng", "RO đang mở tại xưởng", bi.ActiveWorkshopROs, "Đang xử lý" },
            new() { "Công suất Xưởng", "RO đã bàn giao xe (FNS)", bi.FinishedROs, "Hoàn tất" },
            new() { "Chất lượng & SLA", "Tỷ lệ Sửa xong lần đầu (FTFR %)", bi.FirstTimeFixRatePct, "First-Time Fix Rate" },
            new() { "Chất lượng & SLA", "Tỷ lệ Giao xe đúng hẹn (%)", bi.OnTimeDeliveryPct, "On-Time Delivery" },
            new() { "Chất lượng & SLA", "Thời gian chu kỳ RO TB (giờ)", bi.AvgCycleHours, "Intake -> Finish" },
            new() { "Doanh thu Xưởng", "Tổng doanh thu quyết toán (sau VAT)", bi.TotalRevenueVnd, "PAID + FNS" },
            new() { "Bảo hành NPP/OEM", "Tổng Yêu cầu Bảo hành", bi.Warranty.TotalClaims, $"Chờ={bi.Warranty.PendingCount} / Gửi NPP={bi.Warranty.SentNppCount} / XN={bi.Warranty.ConfirmedCount}" },
            new() { "Bảo hành NPP/OEM", "Đã chấp thuận bồi thường (ACCE)", bi.Warranty.ApprovedCount, $"Tỷ lệ duyệt {bi.Warranty.OemApprovalRatePct}%" },
            new() { "Bảo hành NPP/OEM", "Tổng giá trị yêu cầu / Được duyệt (VNĐ)", bi.Warranty.TotalClaimedAmount, $"Duyệt thu hồi: {bi.Warranty.ApprovedRecoveryAmount:N0} đ" }
        };
        foreach (var s in bi.StageFunnel)
        {
            kpiRows.Add(new List<object?> { "Phễu Chặng RO", s.StageName, s.Count, $"{s.SharePct}% ({s.Code})" });
        }
        WriteStyledSheet(wb.Worksheets.Add("TongQuan_Xuong_BI"), ["Nhóm", "Chỉ số", "Giá trị", "Chi tiết / Tỷ lệ"], kpiRows, new double[] { 22, 38, 18, 36 });

        var techRows = bi.Technicians.Select(t => new List<object?>
        {
            t.EngineerKey, t.EngineerName, t.JobTitle, t.DealerCode, t.RoCount, t.CompletedTasks,
            t.StdManHours, t.ActManHours, t.EfficiencyPct, t.LaborRevenue
        }).ToList();
        WriteStyledSheet(wb.Worksheets.Add("HieuSuat_KTV"),
            ["Mã KTV", "Họ và tên", "Chức danh", "Đại lý", "Số RO", "CV OK", "Giờ TC", "Giờ TT", "Hiệu suất (%)", "Doanh thu công"],
            techRows, new double[] { 14, 24, 18, 12, 10, 10, 10, 10, 14, 18 });

        var bayRows = bi.Bays.Select(b => new List<object?>
        {
            b.CavityNo, b.CavityName, b.CavityType, b.DealerCode, b.Status, b.AssignedJobs, b.InUseNow ? "Đang hoạt động" : "Trống"
        }).ToList();
        WriteStyledSheet(wb.Worksheets.Add("Khoang_SuaChua"),
            ["Mã khoang", "Tên khoang", "Loại", "Đại lý", "Trạng thái", "Số phân công", "Đang sử dụng"],
            bayRows, new double[] { 14, 26, 12, 12, 16, 14, 16 });

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]> ExportWorkshopBiPdfAsync(string? dealerCode = null, CancellationToken ct = default)
    {
        EnsureFontResolver();

        var bi = await WorkshopBiService.ComputeAsync(db, dealerCode, ct);

        using var pdf = new PdfBuilder(
            landscape: true,
            title: "BÁO CÁO BI HIỆU SUẤT XƯỞNG DỊCH VỤ & KỸ THUẬT VIÊN",
            subtitle: $"Phạm vi: {bi.DealerScope}  |  RO: {bi.TotalROs} · FTFR: {bi.FirstTimeFixRatePct}% · Doanh thu: {FormatMoney(bi.TotalRevenueVnd)} đ",
            brandAccent: BrandSky,
            brandLabel: "Hyundai Service Workshop Pro · BI",
            footerLabel: $"Báo cáo BI Xưởng Dịch vụ MiniService ({bi.DealerScope})");

        pdf.DrawSectionTitle("1. Phễu Công suất Lệnh Sửa chữa theo Trạng thái");
        if (bi.StageFunnel.Count > 0)
        {
            var funnelCols = bi.StageFunnel.Select(st => (st.StageName, 1.0, false)).ToArray();
            var funnelRow = bi.StageFunnel.Select(st => $"{st.Count} ({st.SharePct}%)").ToArray();
            pdf.DrawTable(funnelCols, [funnelRow], "Chưa có dữ liệu trạng thái RO.");
        }

        pdf.DrawSectionTitle($"2. Hiệu suất Kỹ thuật viên ({bi.Technicians.Count} KTV) & Khôi phục Bảo hành ({bi.Warranty.TotalClaims} yêu cầu · Duyệt: {bi.Warranty.OemApprovalRatePct}%)");
        pdf.DrawTable(
            [
                ("Mã KTV", 0.9, false),
                ("Họ và tên", 1.8, false),
                ("Chức danh", 1.3, false),
                ("Số RO", 0.7, true),
                ("CV OK", 0.7, true),
                ("Giờ TC", 0.7, true),
                ("Giờ TT", 0.7, true),
                ("Hiệu suất", 0.9, true),
                ("Doanh thu công", 1.3, true)
            ],
            bi.Technicians.Select(t => new[]
            {
                t.EngineerKey,
                t.EngineerName,
                t.JobTitle,
                t.RoCount.ToString(CultureInfo.InvariantCulture),
                t.CompletedTasks.ToString(CultureInfo.InvariantCulture),
                FormatDec(t.StdManHours),
                FormatDec(t.ActManHours),
                $"{t.EfficiencyPct}%",
                FormatMoney(t.LaborRevenue) + " đ"
            }).ToList(),
            "Chưa có dữ liệu phân công Kỹ thuật viên.");

        return pdf.SaveBytes();
    }

    private sealed class PdfBuilder : IDisposable
    {
        public const int MaxPdfRows = 2000;
        private const string TruncatedFooterNote = "Hiển thị 2.000 dòng đầu; xuất Excel để lấy toàn bộ dữ liệu";

        private static readonly XSolidBrush BrushBrandSubInk = new(BrandSubInk);
        private static readonly XSolidBrush BrushDarkInk = new(DarkInk);
        private static readonly XSolidBrush BrushMutedInk = new(MutedInk);
        private static readonly XSolidBrush BrushZebraBg = new(PdfZebraBg);
        private static readonly XSolidBrush BrushSoftTealBg = new(PdfSoftTealBg);
        private static readonly XPen PenBorder075 = new(PdfBorderClr, 0.75);
        private static readonly XPen PenBorder05 = new(PdfBorderClr, 0.5);
        private static readonly XPen PenRowLine075 = new(PdfRowLineClr, 0.75);
        private static readonly XPen PenRowLine05 = new(PdfRowLineClr, 0.5);

        private sealed class FontSet
        {
            public XFont Title { get; } = new(PdfFontFamily, 12.5, XFontStyle.Bold);
            public XFont Sub { get; } = new(PdfFontFamily, 8.5, XFontStyle.Regular);
            public XFont Brand { get; } = new(PdfFontFamily, 8.5, XFontStyle.Bold);
            public XFont Sec { get; } = new(PdfFontFamily, 9.5, XFontStyle.Bold);
            public XFont Head { get; } = new(PdfFontFamily, 8, XFontStyle.Bold);
            public XFont Body { get; } = new(PdfFontFamily, 8, XFontStyle.Regular);
            public XFont Bold { get; } = new(PdfFontFamily, 8.5, XFontStyle.Bold);
            public XFont Italic { get; } = new(PdfFontFamily, 7.5, XFontStyle.Italic);
            public XFont Small { get; } = new(PdfFontFamily, 7.5, XFontStyle.Regular);
        }

        private static readonly Lazy<FontSet> CachedFonts = new(() =>
        {
            EnsureFontResolver();
            return new FontSet();
        });

        private readonly PdfDocument _doc = new();
        private readonly bool _landscape;
        private readonly string _title;
        private readonly string _subtitle;
        private readonly XSolidBrush _bAccent;
        private readonly XPen _pAccent08;
        private readonly XPen _pAccent075;
        private readonly string _brandLabel;
        private readonly string _footerLabel;
        private readonly double _margin = 24;
        private readonly double _headerHeight = 48;
        private readonly double _footerHeight = 24;
        private readonly List<PdfPage> _pages = [];
        private bool _rowsTruncated;

        private readonly XFont _fTitle;
        private readonly XFont _fSub;
        private readonly XFont _fBrand;
        private readonly XFont _fSec;
        private readonly XFont _fHead;
        private readonly XFont _fBody;
        private readonly XFont _fBold;
        private readonly XFont _fItalic;
        private readonly XFont _fSmall;

        private XGraphics? _g;
        private double _pageW;
        private double _pageH;
        private double _contentW;
        private double _y;

        public PdfBuilder(bool landscape, string title, string subtitle, XColor brandAccent, string brandLabel, string footerLabel)
        {
            _landscape = landscape;
            _title = title;
            _subtitle = subtitle;
            _bAccent = new XSolidBrush(brandAccent);
            _pAccent08 = new XPen(brandAccent, 0.8);
            _pAccent075 = new XPen(brandAccent, 0.75);
            _brandLabel = brandLabel;
            _footerLabel = footerLabel;

            var fonts = CachedFonts.Value;
            _fTitle = fonts.Title;
            _fSub = fonts.Sub;
            _fBrand = fonts.Brand;
            _fSec = fonts.Sec;
            _fHead = fonts.Head;
            _fBody = fonts.Body;
            _fBold = fonts.Bold;
            _fItalic = fonts.Italic;
            _fSmall = fonts.Small;

            NewPage();
        }

        private double BottomLimit => _pageH - _margin - _footerHeight;

        private void EnsureSpace(double needed)
        {
            if (_y + needed > BottomLimit) NewPage();
        }

        private void NewPage()
        {
            _g?.Dispose();
            var page = _doc.AddPage();
            page.Size = PageSize.A4;
            page.Orientation = _landscape ? PageOrientation.Landscape : PageOrientation.Portrait;
            _pageW = page.Width.Point;
            _pageH = page.Height.Point;
            _contentW = _pageW - (_margin * 2);

            var g = XGraphics.FromPdfPage(page);
            _pages.Add(page);
            _g = g;

            g.DrawRectangle(_bAccent, _margin, _margin, _contentW, _headerHeight);
            g.DrawString(Truncate(_title, 85), _fTitle, XBrushes.White,
                new XRect(_margin + 10, _margin + 7, _contentW - 190, 18), XStringFormats.TopLeft);
            g.DrawString(Truncate(_subtitle, 115), _fSub, BrushBrandSubInk,
                new XRect(_margin + 10, _margin + 27, _contentW - 190, 14), XStringFormats.TopLeft);

            g.DrawString(Truncate(_brandLabel, 38), _fBrand, XBrushes.White,
                new XRect(_pageW - _margin - 185, _margin + 9, 175, 14), XStringFormats.TopRight);
            g.DrawString($"Xuất lúc: {DateTime.Now:dd/MM/yyyy HH:mm}", _fSmall, BrushBrandSubInk,
                new XRect(_pageW - _margin - 185, _margin + 26, 175, 12), XStringFormats.TopRight);

            _y = _margin + _headerHeight + 12;
        }

        public void DrawTwoColumnBoxes(string leftTitle, string[] leftLines, string rightTitle, string[] rightLines)
        {
            var maxLines = Math.Max(leftLines.Length, rightLines.Length);
            var h = 24 + maxLines * 14;
            EnsureSpace(h + 8);
            var gap = 10.0;
            var boxW = (_contentW - gap) / 2.0;

            void DrawBox(double x, string title, string[] lines)
            {
                _g!.DrawRectangle(PenBorder075, BrushZebraBg, x, _y, boxW, h);
                _g.DrawString(title, _fBold, _bAccent, new XRect(x + 8, _y + 6, boxW - 16, 14), XStringFormats.TopLeft);
                var ly = _y + 22;
                foreach (var ln in lines)
                {
                    _g.DrawString(FitText(ln, boxW - 16, _fBody), _fBody, BrushDarkInk, new XRect(x + 8, ly, boxW - 16, 13), XStringFormats.TopLeft);
                    ly += 14;
                }
            }

            DrawBox(_margin, leftTitle, leftLines);
            DrawBox(_margin + boxW + gap, rightTitle, rightLines);
            _y += h + 10;
        }

        public void DrawInfoLines(IReadOnlyList<string> lines)
        {
            if (lines.Count == 0) return;
            var h = lines.Count * 14 + 10;
            EnsureSpace(h + 6);
            _g!.DrawRectangle(PenRowLine075, XBrushes.White, _margin, _y, _contentW, h);
            var ly = _y + 6;
            foreach (var ln in lines)
            {
                _g.DrawString(FitText(ln, _contentW - 16, _fBody), _fBody, BrushDarkInk,
                    new XRect(_margin + 8, ly, _contentW - 16, 13), XStringFormats.TopLeft);
                ly += 14;
            }
            _y += h + 8;
        }

        public void DrawSectionTitle(string title)
        {
            EnsureSpace(24);
            _g!.DrawString(title, _fSec, _bAccent,
                new XRect(_margin, _y, _contentW, 15), XStringFormats.TopLeft);
            _y += 18;
        }

        public void DrawTable((string Header, double Weight, bool Right)[] cols, List<string[]> rows, string emptyMessage)
        {
            if (cols.Length == 0) return;
            var totalWeight = cols.Sum(c => Math.Max(0.5, c.Weight));
            var colWidths = cols.Select(c => _contentW * (Math.Max(0.5, c.Weight) / totalWeight)).ToArray();

            void DrawTableHeader()
            {
                EnsureSpace(22);
                var x = _margin;
                for (var i = 0; i < cols.Length; i++)
                {
                    _g!.DrawRectangle(_bAccent, x, _y, colWidths[i], 20);
                    var fmt = cols[i].Right ? XStringFormats.CenterRight : XStringFormats.CenterLeft;
                    _g.DrawString(FitText(cols[i].Header, colWidths[i] - 8, _fHead), _fHead, XBrushes.White,
                        new XRect(x + 4, _y, colWidths[i] - 8, 20), fmt);
                    x += colWidths[i];
                }
                _y += 20;
            }

            DrawTableHeader();

            if (rows.Count == 0)
            {
                EnsureSpace(24);
                _g!.DrawRectangle(PenBorder05, XBrushes.White, _margin, _y, _contentW, 22);
                _g.DrawString(emptyMessage, _fBody, BrushMutedInk,
                    new XRect(_margin, _y, _contentW, 22), XStringFormats.Center);
                _y += 28;
                return;
            }

            var rowLimit = Math.Min(rows.Count, MaxPdfRows);
            if (rows.Count > MaxPdfRows) _rowsTruncated = true;

            for (var r = 0; r < rowLimit; r++)
            {
                if (_y + 18 > BottomLimit)
                {
                    NewPage();
                    DrawTableHeader();
                }

                var rowBrush = r % 2 == 1 ? BrushZebraBg : XBrushes.White;
                _g!.DrawRectangle(rowBrush, _margin, _y, _contentW, 18);
                _g.DrawLine(PenRowLine05, _margin, _y + 18, _margin + _contentW, _y + 18);

                var x = _margin;
                var row = rows[r];
                for (var c = 0; c < cols.Length; c++)
                {
                    var val = c < row.Length ? row[c] : "";
                    var fmt = cols[c].Right ? XStringFormats.CenterRight : XStringFormats.CenterLeft;
                    _g.DrawString(FitText(val, colWidths[c] - 8, _fBody), _fBody, BrushDarkInk,
                        new XRect(x + 4, _y, colWidths[c] - 8, 18), fmt);
                    x += colWidths[c];
                }
                _y += 18;
            }
            _y += 10;
        }

        public void DrawTotalsBox((string Label, string Value)[] items, string grandLabel, string grandValue)
        {
            var h = items.Length * 15 + 32;
            var boxW = Math.Min(280.0, _contentW * 0.55);
            EnsureSpace(h + 10);
            var bx = _pageW - _margin - boxW;
            _g!.DrawRectangle(_pAccent08, BrushSoftTealBg, bx, _y, boxW, h);

            var ly = _y + 8;
            foreach (var (lbl, val) in items)
            {
                _g.DrawString(lbl, _fBody, BrushDarkInk, new XRect(bx + 10, ly, boxW - 105, 13), XStringFormats.TopLeft);
                _g.DrawString(val, _fBold, BrushDarkInk, new XRect(bx + boxW - 105, ly, 95, 13), XStringFormats.TopRight);
                ly += 15;
            }
            _g.DrawLine(_pAccent075, bx + 10, ly + 2, bx + boxW - 10, ly + 2);
            ly += 6;
            _g.DrawString(grandLabel, _fBold, _bAccent, new XRect(bx + 10, ly, boxW - 115, 15), XStringFormats.TopLeft);
            _g.DrawString(grandValue, _fSec, _bAccent, new XRect(bx + boxW - 115, ly, 105, 15), XStringFormats.TopRight);
            _y += h + 14;
        }

        public void DrawSignatures((string RoleTitle, string SignerName)[] signers)
        {
            if (signers.Length == 0) return;
            EnsureSpace(72);
            var colW = _contentW / signers.Length;
            for (var i = 0; i < signers.Length; i++)
            {
                var x = _margin + i * colW;
                _g!.DrawString(signers[i].RoleTitle, _fBold, BrushDarkInk, new XRect(x, _y, colW, 13), XStringFormats.TopCenter);
                _g.DrawString("(Ký, ghi rõ họ tên)", _fItalic, BrushMutedInk, new XRect(x, _y + 14, colW, 12), XStringFormats.TopCenter);
                var name = string.IsNullOrWhiteSpace(signers[i].SignerName) ? "________________________" : signers[i].SignerName;
                _g.DrawString(FitText(name, colW - 12, _fBold), _fBold, BrushDarkInk, new XRect(x, _y + 52, colW, 14), XStringFormats.TopCenter);
            }
            _y += 72;
        }

        private string FitText(string? raw, double maxWidth, XFont font)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            if (maxWidth <= 8) return "";
            if (raw.Length * font.Size * 0.85 <= maxWidth) return raw;
            if (_g!.MeasureString(raw, font).Width <= maxWidth) return raw;
            var lo = 1;
            var hi = raw.Length - 1;
            var best = 0;
            while (lo <= hi)
            {
                var mid = (lo + hi) >> 1;
                if (_g.MeasureString(string.Concat(raw.AsSpan(0, mid), "…"), font).Width <= maxWidth)
                {
                    best = mid;
                    lo = mid + 1;
                }
                else
                {
                    hi = mid - 1;
                }
            }
            return best > 0 ? string.Concat(raw.AsSpan(0, best), "…") : "…";
        }

        public byte[] SaveBytes()
        {
            _g?.Dispose();
            _g = null;

            var totalPages = _pages.Count;
            var nowStr = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);
            var leftFooter = _rowsTruncated
                ? $"{_footerLabel} ({nowStr}) · {TruncatedFooterNote}"
                : $"{_footerLabel} ({nowStr})";

            for (var i = 0; i < totalPages; i++)
            {
                var page = _pages[i];
                using var g = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append);
                var pw = page.Width.Point;
                var ph = page.Height.Point;
                var fy = ph - _margin - 16;
                g.DrawLine(PenBorder05, _margin, fy - 4, pw - _margin, fy - 4);
                g.DrawString(leftFooter, _fSmall, BrushMutedInk,
                    new XRect(_margin, fy, pw - (_margin * 2) - 90, 14), XStringFormats.TopLeft);
                g.DrawString($"Trang {i + 1} / {totalPages}", _fSmall, BrushMutedInk,
                    new XRect(pw - _margin - 90, fy, 90, 14), XStringFormats.TopRight);
            }

            using var ms = new MemoryStream();
            _doc.Save(ms, false);
            return ms.ToArray();
        }

        public void Dispose()
        {
            _g?.Dispose();
            _doc.Dispose();
        }
    }

    private static void WriteStyledSheet(
        IXLWorksheet ws,
        IReadOnlyList<string> headers,
        IReadOnlyList<List<object?>> rows,
        double[]? explicitWidths = null)
    {
        ws.SheetView.FreezeRows(1);
        ws.Row(1).Height = 24;

        var colWidths = new double[headers.Count];
        for (var c = 0; c < headers.Count; c++)
        {
            var h = headers[c];
            var cell = ws.Cell(1, c + 1);
            cell.Value = h;
            cell.Style.Fill.BackgroundColor = TealHeaderColor;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.OutsideBorderColor = BorderColor;

            colWidths[c] = explicitWidths != null && c < explicitWidths.Length
                ? explicitWidths[c]
                : Math.Clamp(h.Length + 5, 12, 42);
        }

        for (var r = 0; r < rows.Count; r++)
        {
            var rowData = rows[r];
            var excelRow = r + 2;
            for (var c = 0; c < headers.Count; c++)
            {
                var raw = c < rowData.Count ? rowData[c] : null;
                var cell = ws.Cell(excelRow, c + 1);
                var textLen = SetTypedCellValue(cell, raw);

                if (r % 2 == 1)
                    cell.Style.Fill.BackgroundColor = ZebraRowColor;

                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = BorderColor;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                if (explicitWidths == null || c >= explicitWidths.Length)
                {
                    var candidate = Math.Clamp(textLen + 4, 12, 42);
                    if (candidate > colWidths[c]) colWidths[c] = candidate;
                }
            }
        }

        // Always set explicit column widths; never call AdjustToContents().
        for (var c = 0; c < headers.Count; c++)
        {
            ws.Column(c + 1).Width = colWidths[c];
        }
    }

    private static int SetTypedCellValue(IXLCell cell, object? raw)
    {
        if (raw is null)
        {
            cell.Value = "";
            return 0;
        }

        if (raw is JsonElement je)
        {
            switch (je.ValueKind)
            {
                case JsonValueKind.Null:
                case JsonValueKind.Undefined:
                    cell.Value = "";
                    return 0;
                case JsonValueKind.String:
                    var s = je.GetString() ?? "";
                    cell.Value = s;
                    return s.Length;
                case JsonValueKind.Number:
                    if (je.TryGetDecimal(out var dec))
                    {
                        cell.Value = dec;
                        cell.Style.NumberFormat.Format = "#,##0.##";
                        return dec.ToString("#,##0.##", ViCulture).Length;
                    }
                    var numStr = je.ToString();
                    cell.Value = numStr;
                    return numStr.Length;
                case JsonValueKind.True:
                    cell.Value = true;
                    return 4;
                case JsonValueKind.False:
                    cell.Value = false;
                    return 5;
                default:
                    var jsonStr = je.ToString();
                    cell.Value = jsonStr;
                    return jsonStr.Length;
            }
        }

        switch (raw)
        {
            case decimal d:
                cell.Value = d;
                cell.Style.NumberFormat.Format = "#,##0.##";
                return d.ToString("#,##0.##", ViCulture).Length;
            case double dbl:
                cell.Value = dbl;
                cell.Style.NumberFormat.Format = "#,##0.##";
                return dbl.ToString("#,##0.##", ViCulture).Length;
            case float flt:
                cell.Value = flt;
                cell.Style.NumberFormat.Format = "#,##0.##";
                return flt.ToString("#,##0.##", ViCulture).Length;
            case int i:
                cell.Value = i;
                cell.Style.NumberFormat.Format = "#,##0";
                return i.ToString("#,##0", ViCulture).Length;
            case long l:
                cell.Value = l;
                cell.Style.NumberFormat.Format = "#,##0";
                return l.ToString("#,##0", ViCulture).Length;
            case bool b:
                cell.Value = b;
                return b ? 4 : 5;
            case DateTime dt:
                cell.Value = dt;
                cell.Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
                return 16;
            default:
                var str = raw.ToString() ?? "";
                cell.Value = str;
                return str.Length;
        }
    }

    private static List<object?> NormalizeRowValues(List<object?>? row, int colCount)
    {
        if (row is null) return Enumerable.Repeat<object?>(null, colCount).ToList();
        return row.Take(colCount).ToList();
    }

    private static string FormatPdfText(object? raw)
    {
        if (raw is null) return "";
        if (raw is JsonElement je)
        {
            return je.ValueKind switch
            {
                JsonValueKind.Null or JsonValueKind.Undefined => "",
                JsonValueKind.String => je.GetString() ?? "",
                JsonValueKind.Number => je.TryGetDecimal(out var dec)
                    ? dec.ToString("#,##0.##", ViCulture)
                    : je.ToString(),
                JsonValueKind.True => "Có",
                JsonValueKind.False => "Không",
                _ => je.ToString()
            };
        }
        return raw switch
        {
            decimal d => d.ToString("#,##0.##", ViCulture),
            double dbl => dbl.ToString("#,##0.##", ViCulture),
            float flt => flt.ToString("#,##0.##", ViCulture),
            int i => i.ToString("#,##0", ViCulture),
            long l => l.ToString("#,##0", ViCulture),
            DateTime dt => dt.ToString("dd/MM/yyyy HH:mm"),
            bool b => b ? "Có" : "Không",
            _ => raw.ToString() ?? ""
        };
    }

    private static string SanitizeSheetName(string name)
    {
        var invalid = new[] { '\\', '/', '?', '*', '[', ']', ':' };
        var cleaned = new string(name.Trim().Where(ch => !invalid.Contains(ch)).ToArray());
        if (string.IsNullOrWhiteSpace(cleaned)) cleaned = "Data";
        return cleaned.Length > 31 ? cleaned[..31] : cleaned;
    }

    private static string Truncate(string? s, int max)
        => string.IsNullOrEmpty(s) ? "" : (s.Length <= max ? s : s[..max] + "…");

    private static string FormatMoney(decimal value) => value.ToString("#,##0", ViCulture);
    private static string FormatDec(decimal value) => value.ToString("0.##", ViCulture);
}
