using System.Globalization;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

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

public sealed class ServiceExportService(AppDbContext db) : IServiceExportService
{
    public const int MaxColumns = 50;
    public const int MaxRows = 10_000;

    private static readonly string PdfFont = OperatingSystem.IsLinux() ? "DejaVu Sans" : "Arial";
    private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly XLColor TealHeaderColor = XLColor.FromHtml("#0F766E");
    private static readonly XLColor BorderColor = XLColor.FromHtml("#CBD5E1");
    private static readonly XLColor ZebraRowColor = XLColor.FromHtml("#F8FAFC");

    static ServiceExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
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
        var cols = (req.Columns ?? [])
            .Take(MaxColumns)
            .Select((c, i) => string.IsNullOrWhiteSpace(c) ? $"Cột {i + 1}" : c.Trim())
            .ToList();
        if (cols.Count == 0) cols.Add("Dữ liệu");

        var rows = (req.Rows ?? []).Take(MaxRows).ToList();
        var title = string.IsNullOrWhiteSpace(req.Title) ? "Báo cáo dữ liệu" : req.Title.Trim();
        var isLandscape = cols.Count > 6;

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(isLandscape ? PageSizes.A4.Landscape() : PageSizes.A4);
                page.Margin(22);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(8.5f).FontColor("#0F172A"));

                page.Header().PaddingBottom(8).Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text(title).FontSize(14).Bold().FontColor("#0F766E");
                        row.AutoItem().AlignRight().Text($"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8).FontColor("#475569");
                    });
                    col.Item().PaddingTop(2).Text($"Tổng số dòng: {rows.Count:N0}").FontSize(8).FontColor("#64748B");
                    col.Item().PaddingTop(4).LineHorizontal(1).LineColor("#0F766E");
                });

                page.Content().PaddingTop(6).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        for (var i = 0; i < cols.Count; i++)
                            columns.RelativeColumn();
                    });

                    table.Header(header =>
                    {
                        foreach (var c in cols)
                        {
                            header.Cell()
                                .Background("#0F766E")
                                .Border(0.5f).BorderColor("#0D9488")
                                .PaddingVertical(5).PaddingHorizontal(4)
                                .Text(c)
                                .FontColor("#FFFFFF").Bold().FontSize(8);
                        }
                    });

                    if (rows.Count == 0)
                    {
                        table.Cell().ColumnSpan((uint)cols.Count)
                            .Border(0.5f).BorderColor("#CBD5E1")
                            .Padding(12).AlignCenter()
                            .Text("Không có dữ liệu.").FontColor("#64748B");
                    }
                    else
                    {
                        for (var rIdx = 0; rIdx < rows.Count; rIdx++)
                        {
                            var bg = rIdx % 2 == 1 ? "#F8FAFC" : "#FFFFFF";
                            var rowVals = rows[rIdx] ?? [];
                            for (var cIdx = 0; cIdx < cols.Count; cIdx++)
                            {
                                var val = cIdx < rowVals.Count ? FormatPdfText(rowVals[cIdx]) : "";
                                table.Cell()
                                    .Background(bg)
                                    .Border(0.5f).BorderColor("#E2E8F0")
                                    .PaddingVertical(4).PaddingHorizontal(4)
                                    .Text(val).FontSize(8);
                            }
                        }
                    }
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(8).FontColor("#64748B"));
                    t.Span("Trang ");
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });
            });
        });

        return doc.GeneratePdf();
    }

    public async Task<byte[]> ExportServiceSummaryPdfAsync(string? dealerCode = null, CancellationToken ct = default)
    {
        var roQuery = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            roQuery = roQuery.Where(r => r.DealerCode != null && r.DealerCode.ToUpper() == dc);
        }

        var ros = await roQuery.OrderByDescending(r => r.Id).Take(100).ToListAsync(ct);
        var totalAfterVat = ros.Sum(r => r.TotalAfterVat);
        var dealerTitle = string.IsNullOrWhiteSpace(dealerCode) ? "Tất cả đại lý" : dealerCode.Trim().ToUpperInvariant();

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(22);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(8.5f).FontColor("#0F172A"));

                page.Header().PaddingBottom(8).Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text("HYUNDAI SERVICE WORKSHOP PRO")
                                .FontSize(8).Bold().FontColor("#0F766E");
                            left.Item().PaddingTop(2).Text("BÁO CÁO TỔNG HỢP LỆNH SỬA CHỮA & XƯỞNG DỊCH VỤ")
                                .FontSize(13.5f).Bold().FontColor("#0F172A");
                            left.Item().PaddingTop(2).Text($"Phạm vi: {dealerTitle} · Số lệnh RO: {ros.Count:N0} · Tổng doanh thu sau VAT: {FormatMoney(totalAfterVat)} đ")
                                .FontSize(8.5f).FontColor("#475569");
                        });
                        row.AutoItem().AlignRight().Column(right =>
                        {
                            right.Item().AlignRight().Text($"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}")
                                .FontSize(8).FontColor("#475569");
                        });
                    });
                    col.Item().PaddingTop(5).LineHorizontal(1.2f).LineColor("#0F766E");
                });

                page.Content().PaddingTop(4).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(1.2f);
                        columns.RelativeColumn(0.8f);
                        columns.RelativeColumn(1.0f);
                        columns.RelativeColumn(1.3f);
                        columns.RelativeColumn(1.6f);
                        columns.RelativeColumn(1.2f);
                        columns.RelativeColumn(1.0f);
                        columns.RelativeColumn(1.0f);
                        columns.RelativeColumn(1.1f);
                        columns.RelativeColumn(1.1f);
                    });

                    table.Header(h =>
                    {
                        AddSlipHeaderCell(h, "Số RO");
                        AddSlipHeaderCell(h, "Đại lý", true);
                        AddSlipHeaderCell(h, "Biển số");
                        AddSlipHeaderCell(h, "Model xe");
                        AddSlipHeaderCell(h, "Khách hàng");
                        AddSlipHeaderCell(h, "Ngày vào xưởng");
                        AddSlipHeaderCell(h, "Tiền công", false, true);
                        AddSlipHeaderCell(h, "Phụ tùng", false, true);
                        AddSlipHeaderCell(h, "Tổng sau VAT", false, true);
                        AddSlipHeaderCell(h, "Trạng thái");
                    });

                    if (ros.Count == 0)
                    {
                        table.Cell().ColumnSpan(10).Border(0.5f).BorderColor("#CBD5E1").Padding(14)
                            .AlignCenter().Text("Chưa có dữ liệu Lệnh sửa chữa.").FontColor("#64748B");
                    }
                    else
                    {
                        for (var i = 0; i < ros.Count; i++)
                        {
                            var r = ros[i];
                            var bg = i % 2 == 1 ? "#F8FAFC" : "#FFFFFF";
                            var st = Ui.Status(r.Status);
                            AddSlipBodyCell(table, r.Code, bg, bold: true);
                            AddSlipBodyCell(table, r.DealerCode ?? "—", bg, center: true);
                            AddSlipBodyCell(table, r.PlateNo ?? r.Car?.Plate ?? "—", bg);
                            AddSlipBodyCell(table, r.ModelName ?? r.Car?.Model ?? "—", bg);
                            AddSlipBodyCell(table, r.CusName ?? r.Customer?.Name ?? "—", bg);
                            AddSlipBodyCell(table, (r.IntakeAt ?? r.CreatedAt).ToString("dd/MM/yyyy HH:mm"), bg);
                            AddSlipBodyCell(table, FormatMoney(r.LaborTotal), bg, right: true);
                            AddSlipBodyCell(table, FormatMoney(r.PartTotal), bg, right: true);
                            AddSlipBodyCell(table, FormatMoney(r.TotalAfterVat), bg, right: true, bold: true);
                            AddSlipBodyCell(table, $"{st.code} - {st.text}", bg);
                        }
                    }
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(8).FontColor("#64748B"));
                    t.Span("Trang ");
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });
            });
        });

        return doc.GeneratePdf();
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

        var ros = await roQuery.OrderByDescending(r => r.Id).Take(MaxRows).ToListAsync(ct);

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
        var warranties = await warQuery.OrderByDescending(w => w.Id).Take(MaxRows).ToListAsync(ct);

        using var wb = new XLWorkbook();

        // Sheet 1: LenhSuaChua_RO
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

        // Sheet 2: HangMucCongViec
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

        // Sheet 3: PhuTungThayThe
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

        // Sheet 4: BaoHanh_Warranty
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

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(9).FontColor("#0F172A"));

                page.Header().PaddingBottom(8).Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem(3).Column(left =>
                        {
                            left.Item().Text(dealerTitle).FontSize(11).Bold().FontColor("#0F766E");
                            left.Item().Text(dealerAddress).FontSize(8).FontColor("#475569");
                            if (!string.IsNullOrWhiteSpace(dealerPhone))
                                left.Item().Text($"Hotline: {dealerPhone}").FontSize(8).FontColor("#475569");
                        });
                        row.RelativeItem(2).AlignRight().Column(right =>
                        {
                            right.Item().Text($"Số RO: {ro.Code}").FontSize(11).Bold().FontColor("#0F172A");
                            right.Item().Text($"Trạng thái: {statusTuple.code} · {statusTuple.text}").FontSize(8.5f).FontColor("#0F766E").Bold();
                            right.Item().Text($"Ngày lập: {ro.CreatedAt:dd/MM/yyyy HH:mm}").FontSize(8).FontColor("#475569");
                        });
                    });

                    col.Item().PaddingTop(8).PaddingBottom(4).AlignCenter()
                        .Text("LỆNH SỬA CHỮA & BÁO GIÁ XƯỞNG DỊCH VỤ (RO)")
                        .FontSize(14).Bold().FontColor("#0F766E");

                    col.Item().LineHorizontal(1.5f).LineColor("#0F766E");
                });

                page.Content().PaddingTop(6).Column(col =>
                {
                    // Customer & Vehicle info
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Border(0.75f).BorderColor("#CBD5E1").Background("#F8FAFC").Padding(8).Column(c =>
                        {
                            c.Item().Text("THÔNG TIN KHÁCH HÀNG").FontSize(8.5f).Bold().FontColor("#0F766E");
                            c.Item().PaddingTop(3).Text($"Khách hàng: {cusName}");
                            c.Item().Text($"Điện thoại: {cusPhone}");
                            c.Item().Text($"Địa chỉ: {cusAddress}");
                            c.Item().Text($"Mã số thuế: {cusTax}");
                            c.Item().Text($"Cố vấn DV: {ro.ServiceAdvisor ?? ro.CreatedBy}");
                        });

                        row.ConstantItem(10);

                        row.RelativeItem().Border(0.75f).BorderColor("#CBD5E1").Background("#F8FAFC").Padding(8).Column(c =>
                        {
                            c.Item().Text("THÔNG TIN XE & TIẾP NHẬN").FontSize(8.5f).Bold().FontColor("#0F766E");
                            c.Item().PaddingTop(3).Text($"Biển số: {plate}   |   Số KM: {ro.Odometer:N0} km");
                            c.Item().Text($"Model: {model}");
                            c.Item().Text($"Số khung (VIN): {vin}");
                            c.Item().Text($"Số máy: {engineNo}");
                            c.Item().Text($"Vào xưởng: {(ro.IntakeAt ?? ro.CreatedAt):dd/MM/yyyy HH:mm}   |   Dự kiến giao: {(ro.ExpectedDelivery?.ToString("dd/MM/yyyy HH:mm") ?? "—")}");
                        });
                    });

                    if (!string.IsNullOrWhiteSpace(ro.CustomerRequest) || !string.IsNullOrWhiteSpace(ro.IntakeNote))
                    {
                        col.Item().PaddingTop(6).Border(0.75f).BorderColor("#E2E8F0").Padding(7).Column(noteCol =>
                        {
                            if (!string.IsNullOrWhiteSpace(ro.CustomerRequest))
                                noteCol.Item().Text($"Yêu cầu khách hàng: {ro.CustomerRequest}").FontSize(8.5f);
                            if (!string.IsNullOrWhiteSpace(ro.IntakeNote))
                                noteCol.Item().Text($"Tình trạng tiếp nhận: {ro.IntakeNote}").FontSize(8.5f);
                        });
                    }

                    // Service Jobs table
                    col.Item().PaddingTop(10).PaddingBottom(4)
                        .Text($"1. HẠNG MỤC CÔNG VIỆC SỬA CHỮA ({laborLines.Count})")
                        .FontSize(10).Bold().FontColor("#0F766E");

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(26);   // STT
                            columns.ConstantColumn(68);   // Ma CV
                            columns.RelativeColumn(4);    // Ten CV
                            columns.ConstantColumn(44);   // SL / Gio
                            columns.ConstantColumn(74);   // Don gia
                            columns.ConstantColumn(42);   // VAT%
                            columns.ConstantColumn(86);   // Thanh tien
                        });

                        table.Header(h =>
                        {
                            AddSlipHeaderCell(h, "STT", true);
                            AddSlipHeaderCell(h, "Mã CV");
                            AddSlipHeaderCell(h, "Nội dung công việc");
                            AddSlipHeaderCell(h, "SL/Giờ", false, true);
                            AddSlipHeaderCell(h, "Đơn giá", false, true);
                            AddSlipHeaderCell(h, "VAT %", false, true);
                            AddSlipHeaderCell(h, "Thành tiền", false, true);
                        });

                        if (laborLines.Count == 0)
                        {
                            table.Cell().ColumnSpan(7).Border(0.5f).BorderColor("#CBD5E1").Padding(8)
                                .AlignCenter().Text("Không có hạng mục công việc.").FontColor("#64748B");
                        }
                        else
                        {
                            for (var i = 0; i < laborLines.Count; i++)
                            {
                                var l = laborLines[i];
                                var bg = i % 2 == 1 ? "#F8FAFC" : "#FFFFFF";
                                AddSlipBodyCell(table, (i + 1).ToString(), bg, center: true);
                                AddSlipBodyCell(table, l.ItemCode ?? "—", bg);
                                AddSlipBodyCell(table, l.Name, bg);
                                AddSlipBodyCell(table, FormatDec(l.Quantity), bg, right: true);
                                AddSlipBodyCell(table, FormatMoney(l.UnitPrice), bg, right: true);
                                AddSlipBodyCell(table, $"{FormatDec(l.VAT)}%", bg, right: true);
                                AddSlipBodyCell(table, FormatMoney(l.AfterVatAmount), bg, right: true, bold: true);
                            }
                        }
                    });

                    // Parts table
                    col.Item().PaddingTop(10).PaddingBottom(4)
                        .Text($"2. PHỤ TÙNG & VẬT TƯ THAY THẾ ({partLines.Count})")
                        .FontSize(10).Bold().FontColor("#0F766E");

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(26);   // STT
                            columns.ConstantColumn(68);   // Ma PT
                            columns.RelativeColumn(4);    // Ten PT
                            columns.ConstantColumn(38);   // DVT
                            columns.ConstantColumn(38);   // SL
                            columns.ConstantColumn(70);   // Don gia
                            columns.ConstantColumn(40);   // VAT%
                            columns.ConstantColumn(82);   // Thanh tien
                        });

                        table.Header(h =>
                        {
                            AddSlipHeaderCell(h, "STT", true);
                            AddSlipHeaderCell(h, "Mã PT");
                            AddSlipHeaderCell(h, "Tên phụ tùng / vật tư");
                            AddSlipHeaderCell(h, "ĐVT", true);
                            AddSlipHeaderCell(h, "SL", false, true);
                            AddSlipHeaderCell(h, "Đơn giá", false, true);
                            AddSlipHeaderCell(h, "VAT %", false, true);
                            AddSlipHeaderCell(h, "Thành tiền", false, true);
                        });

                        if (partLines.Count == 0)
                        {
                            table.Cell().ColumnSpan(8).Border(0.5f).BorderColor("#CBD5E1").Padding(8)
                                .AlignCenter().Text("Không có phụ tùng thay thế.").FontColor("#64748B");
                        }
                        else
                        {
                            for (var i = 0; i < partLines.Count; i++)
                            {
                                var p = partLines[i];
                                var bg = i % 2 == 1 ? "#F8FAFC" : "#FFFFFF";
                                AddSlipBodyCell(table, (i + 1).ToString(), bg, center: true);
                                AddSlipBodyCell(table, p.ItemCode ?? "—", bg);
                                AddSlipBodyCell(table, p.Name, bg);
                                AddSlipBodyCell(table, p.Unit ?? "Cái", bg, center: true);
                                AddSlipBodyCell(table, FormatDec(p.Quantity), bg, right: true);
                                AddSlipBodyCell(table, FormatMoney(p.UnitPrice), bg, right: true);
                                AddSlipBodyCell(table, $"{FormatDec(p.VAT)}%", bg, right: true);
                                AddSlipBodyCell(table, FormatMoney(p.AfterVatAmount), bg, right: true, bold: true);
                            }
                        }
                    });

                    // Totals summary
                    col.Item().PaddingTop(10).AlignRight().Width(260).Border(0.75f).BorderColor("#0F766E")
                        .Background("#F0FDFA").Padding(8).Column(sum =>
                        {
                            AddSummaryRow(sum, "Tiền công sửa chữa (trước VAT):", FormatMoney(laborBefore));
                            AddSummaryRow(sum, "Tiền phụ tùng (trước VAT):", FormatMoney(partBefore));
                            AddSummaryRow(sum, "Tổng tiền trước thuế (Subtotal):", FormatMoney(subtotal));
                            AddSummaryRow(sum, "Tổng tiền thuế VAT:", FormatMoney(totalVat));
                            sum.Item().PaddingVertical(3).LineHorizontal(0.75f).LineColor("#0F766E");
                            sum.Item().Row(r =>
                            {
                                r.RelativeItem().Text("TỔNG CỘNG THANH TOÁN:").FontSize(9.5f).Bold().FontColor("#0F766E");
                                r.AutoItem().AlignRight().Text(FormatMoney(grandTotal) + " đ").FontSize(10.5f).Bold().FontColor("#0F766E");
                            });
                        });

                    // Signature blocks
                    col.Item().PaddingTop(20).Row(sig =>
                    {
                        AddSignatureBlock(sig, "CỐ VẤN DỊCH VỤ", ro.ServiceAdvisor ?? ro.CreatedBy);
                        AddSignatureBlock(sig, "KỸ THUẬT VIÊN", ro.Technician ?? "");
                        AddSignatureBlock(sig, "KHÁCH HÀNG", cusName);
                    });
                });

                page.Footer().PaddingTop(6).Row(row =>
                {
                    row.RelativeItem().Text($"In lúc {DateTime.Now:dd/MM/yyyy HH:mm} — Phiếu RO #{ro.Code}")
                        .FontSize(7.5f).FontColor("#64748B");
                    row.AutoItem().Text(t =>
                    {
                        t.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(7.5f).FontColor("#64748B"));
                        t.Span("Trang ");
                        t.CurrentPageNumber();
                        t.Span(" / ");
                        t.TotalPages();
                    });
                });
            });
        });

        return doc.GeneratePdf();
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

        var list = await query.OrderByDescending(w => w.Id).Take(MaxRows).ToListAsync(ct);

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
        var bi = await WorkshopBiService.ComputeAsync(db, dealerCode, ct);

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(22);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(8.5f).FontColor("#0F172A"));

                page.Header().PaddingBottom(8).Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("BÁO CÁO BI HIỆU SUẤT XƯỞNG DỊCH VỤ & KỸ THUẬT VIÊN").FontSize(14).Bold().FontColor("#0369A1");
                            c.Item().Text($"Phạm vi: {bi.DealerScope}  |  Ngày tổng hợp: {bi.GeneratedAt:dd/MM/yyyy HH:mm}").FontSize(8.5f).FontColor("#475569");
                        });
                        row.ConstantItem(280).AlignRight().Column(c =>
                        {
                            c.Item().AlignRight().Text("Hyundai Service Workshop Pro · BI").FontSize(9).Bold().FontColor("#0369A1");
                            c.Item().AlignRight().Text($"RO: {bi.TotalROs} · FTFR: {bi.FirstTimeFixRatePct}% · Doanh thu: {FormatMoney(bi.TotalRevenueVnd)} đ").FontSize(8).FontColor("#64748B");
                        });
                    });
                    col.Item().PaddingTop(5).LineHorizontal(1.2f).LineColor("#0369A1");
                });

                page.Content().PaddingTop(6).Column(col =>
                {
                    col.Spacing(10);

                    col.Item().Text("1. Phễu Công suất Lệnh Sửa chữa theo Trạng thái").FontSize(10).Bold().FontColor("#0369A1");
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            for (int i = 0; i < bi.StageFunnel.Count; i++) cols.RelativeColumn();
                        });
                        table.Header(h =>
                        {
                            foreach (var st in bi.StageFunnel)
                                h.Cell().Background("#0369A1").Padding(4).AlignCenter().Text(st.StageName).FontColor("#FFFFFF").Bold().FontSize(7.5f);
                        });
                        foreach (var st in bi.StageFunnel)
                        {
                            table.Cell().Border(0.5f).BorderColor("#CBD5E1").Padding(5).AlignCenter().Text($"{st.Count} ({st.SharePct}%)").Bold();
                        }
                    });

                    col.Item().Text($"2. Hiệu suất Kỹ thuật viên ({bi.Technicians.Count} KTV) & Khôi phục Bảo hành ({bi.Warranty.TotalClaims} yêu cầu · Duyệt: {bi.Warranty.OemApprovalRatePct}%)").FontSize(10).Bold().FontColor("#0369A1");
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(70);
                            cols.RelativeColumn(1.8f);
                            cols.RelativeColumn(1.2f);
                            cols.ConstantColumn(55);
                            cols.ConstantColumn(55);
                            cols.ConstantColumn(55);
                            cols.ConstantColumn(55);
                            cols.ConstantColumn(70);
                            cols.ConstantColumn(95);
                        });
                        table.Header(h =>
                        {
                            foreach (var t in new[] { "Mã KTV", "Họ và tên", "Chức danh", "Số RO", "CV OK", "Giờ TC", "Giờ TT", "Hiệu suất", "Doanh thu công" })
                                h.Cell().Background("#0369A1").Padding(5).Text(t).FontColor("#FFFFFF").Bold().FontSize(8);
                        });
                        for (int i = 0; i < bi.Technicians.Count; i++)
                        {
                            var t = bi.Technicians[i];
                            var bg = i % 2 == 1 ? "#F8FAFC" : "#FFFFFF";
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(4).Text(t.EngineerKey).Bold();
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(4).Text(t.EngineerName);
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(4).Text(t.JobTitle);
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(4).AlignRight().Text(t.RoCount.ToString());
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(4).AlignRight().Text(t.CompletedTasks.ToString());
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(4).AlignRight().Text(FormatDec(t.StdManHours));
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(4).AlignRight().Text(FormatDec(t.ActManHours));
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(4).AlignRight().Text($"{t.EfficiencyPct}%").Bold();
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(4).AlignRight().Text(FormatMoney(t.LaborRevenue) + " đ");
                        }
                    });
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(8).FontColor("#64748B"));
                    t.Span("Báo cáo BI Xưởng Dịch vụ MiniService — Trang ");
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });
            });
        });

        return doc.GeneratePdf();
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

    private static void AddSlipHeaderCell(TableCellDescriptor h, string text, bool center = false, bool right = false)
    {
        var c = h.Cell()
            .Background("#0F766E")
            .Border(0.5f).BorderColor("#0D9488")
            .PaddingVertical(5).PaddingHorizontal(4);
        if (center) c = c.AlignCenter();
        else if (right) c = c.AlignRight();
        c.Text(text).FontColor("#FFFFFF").Bold().FontSize(8.5f);
    }

    private static void AddSlipBodyCell(
        TableDescriptor table,
        string text,
        string bg,
        bool center = false,
        bool right = false,
        bool bold = false)
    {
        var c = table.Cell()
            .Background(bg)
            .Border(0.5f).BorderColor("#E2E8F0")
            .PaddingVertical(4).PaddingHorizontal(4);
        if (center) c = c.AlignCenter();
        else if (right) c = c.AlignRight();
        var t = c.Text(text).FontSize(8.5f);
        if (bold) t.Bold();
    }

    private static void AddSummaryRow(ColumnDescriptor col, string label, string value)
    {
        col.Item().PaddingVertical(1).Row(r =>
        {
            r.RelativeItem().Text(label).FontSize(8.5f).FontColor("#334155");
            r.AutoItem().AlignRight().Text(value + " đ").FontSize(8.5f).Bold();
        });
    }

    private static void AddSignatureBlock(RowDescriptor row, string roleTitle, string signerName)
    {
        row.RelativeItem().AlignCenter().Column(c =>
        {
            c.Item().AlignCenter().Text(roleTitle).FontSize(9).Bold().FontColor("#0F172A");
            c.Item().AlignCenter().Text("(Ký, ghi rõ họ tên)").FontSize(7.5f).Italic().FontColor("#64748B");
            c.Item().PaddingTop(34).AlignCenter().Text(string.IsNullOrWhiteSpace(signerName) ? "________________________" : signerName)
                .FontSize(8.5f).Bold();
        });
    }

    private static string FormatMoney(decimal value) => value.ToString("#,##0", ViCulture);
    private static string FormatDec(decimal value) => value.ToString("0.##", ViCulture);
}
