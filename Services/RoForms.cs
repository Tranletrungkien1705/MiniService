using System.Globalization;
using System.Net;
using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MiniService.Models;

namespace MiniService.Services;

public sealed record RoFormTable(string Title, (string Header, double Weight, bool Right)[] Cols, List<string[]> Rows, string Empty = "Không có dòng nào.");

/// <summary>Nội dung một phiếu in của lệnh sửa chữa. PDF, Excel, Word cùng dựng từ đây nên số liệu không thể lệch nhau.</summary>
public sealed record RoForm(string Title, string Subtitle, string DealerName, string DealerContact, string[] Customer, string[] Car,
    List<string> Notes, List<RoFormTable> Tables, List<(string Label, string Value)> Totals, (string Label, string Value)? Grand, string[] Signers)
{
    public string ToHtml()
    {
        static string H(string? s) => WebUtility.HtmlEncode(s ?? "");
        var sb = new StringBuilder("<!DOCTYPE html><html lang=\"vi\"><head><meta charset=\"utf-8\"><style>body{font:11pt Arial}table{border-collapse:collapse;width:100%}.g td,.g th{border:1px solid #888;padding:4px}</style></head><body>");
        sb.Append($"<p><b>{H(DealerName)}</b><br>{H(DealerContact)}</p><h2 style=\"text-align:center\">{H(Title)}</h2><p style=\"text-align:center\">{H(Subtitle)}</p>");
        sb.Append($"<table><tr><td valign=\"top\">{string.Join("<br>", Customer.Select(H))}</td><td valign=\"top\">{string.Join("<br>", Car.Select(H))}</td></tr></table>");
        foreach (var n in Notes) sb.Append($"<p>{H(n)}</p>");
        foreach (var t in Tables)
        {
            sb.Append($"<h3>{H(t.Title)}</h3><table class=\"g\"><tr>{string.Concat(t.Cols.Select(c => $"<th>{H(c.Header)}</th>"))}</tr>");
            foreach (var r in t.Rows) sb.Append($"<tr>{string.Concat(r.Select((c, i) => $"<td{(t.Cols[i].Right ? " align=\"right\"" : "")}>{H(c)}</td>"))}</tr>");
            if (t.Rows.Count == 0) sb.Append($"<tr><td colspan=\"{t.Cols.Length}\">{H(t.Empty)}</td></tr>");
            sb.Append("</table>");
        }
        foreach (var (l, v) in Totals) sb.Append($"<p align=\"right\">{H(l)} {H(v)}</p>");
        if (Grand is { } g) sb.Append($"<p align=\"right\"><b>{H(g.Label)} {H(g.Value)}</b></p>");
        sb.Append($"<table><tr>{string.Concat(Signers.Select(s => $"<td align=\"center\"><b>{H(s)}</b><br><i>(Ký, ghi rõ họ tên)</i><br><br><br></td>"))}</tr></table></body></html>");
        return sb.ToString();
    }

    public byte[] ToXlsx()
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Phieu");
        var row = 1;
        void Line(string text, bool bold = false) { ws.Cell(row, 1).SetValue(text); ws.Cell(row++, 1).Style.Font.Bold = bold; }
        Line(DealerName, true); Line(DealerContact); Line(Title, true); Line(Subtitle);
        foreach (var s in Customer.Concat(Car).Concat(Notes)) Line(s);
        foreach (var t in Tables)
        {
            row++; Line(t.Title, true);
            for (var c = 0; c < t.Cols.Length; c++) ws.Cell(row, c + 1).SetValue(t.Cols[c].Header);
            ws.Range(row, 1, row, t.Cols.Length).Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.FromHtml("#E2E8F0"));
            row++;
            foreach (var r in t.Rows)
            {
                for (var c = 0; c < r.Length; c++) Put(ws.Cell(row, c + 1), r[c], t.Cols[c].Right);
                row++;
            }
            if (t.Rows.Count == 0) Line(t.Empty);
        }
        row++;
        foreach (var (l, v) in Grand is { } g ? Totals.Append(g) : Totals) { ws.Cell(row, 1).SetValue(l); Put(ws.Cell(row++, 2), v.Replace(" đ", ""), true); }
        ws.Column(1).Width = 34; for (var c = 2; c <= 10; c++) ws.Column(c).Width = c == 3 ? 38 : 20;
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    // Cột số ghi thành số thật để cộng được; còn lại luôn là chữ nên "=..." không chạy thành công thức.
    private static void Put(IXLCell cell, string text, bool number)
    {
        if (number && decimal.TryParse(text, NumberStyles.Number, RoForms.Vi, out var n)) { cell.Value = n; cell.Style.NumberFormat.Format = "#,##0.##"; }
        else cell.SetValue(text);
    }
}

/// <summary>14 mẫu phiếu xưởng và các chứng từ của lệnh, dựng từ dữ liệu thật của lệnh.</summary>
public static class RoForms
{
    internal static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
    private enum Body { Order, Pdi, Diagnosis, Check, Final }

    private static readonly Dictionary<string, (string Title, Body Body, string[] Signers)> Workshop = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SERROPRINT"] = ("LỆNH SỬA CHỮA", Body.Order, ["CỐ VẤN DỊCH VỤ", "QUẢN ĐỐC", "KỸ THUẬT VIÊN", "KHÁCH HÀNG"]),
        ["SERROPDIFONT"] = ("PHIẾU KIỂM TRA XE TRƯỚC KHI GIAO (PDI)", Body.Pdi, ["KỸ THUẬT VIÊN", "QUẢN ĐỐC", "NGƯỜI NHẬN XE"]),
        ["SERROPHIEUTIEUCHANDOAN"] = ("PHIẾU ĐIỀU TRA TIỀN CHẨN ĐOÁN", Body.Diagnosis, ["CỐ VẤN DỊCH VỤ", "KỸ THUẬT VIÊN", "KHÁCH HÀNG"]),
        ["SERROPHIEUCHECKSHEETBAODUONG"] = ("PHIẾU KIỂM TRA BẢO DƯỠNG", Body.Check, ["KỸ THUẬT VIÊN", "TỔ TRƯỞNG", "CỐ VẤN DỊCH VỤ"]),
        ["SERROPHIEUCHECKSHEETBAODUONGEV"] = ("PHIẾU KIỂM TRA BẢO DƯỠNG XE ĐIỆN", Body.Check, ["KỸ THUẬT VIÊN", "TỔ TRƯỞNG", "CỐ VẤN DỊCH VỤ"]),
        ["SERROKTCLDONGCO"] = ("PHIẾU KIỂM TRA CHẤT LƯỢNG ĐẠI TU ĐỘNG CƠ", Body.Check, ["KỸ THUẬT VIÊN", "KIỂM TRA CHẤT LƯỢNG", "QUẢN ĐỐC"]),
        ["SERROKTCLDTHOPSO"] = ("PHIẾU KIỂM TRA CHẤT LƯỢNG ĐẠI TU HỘP SỐ", Body.Check, ["KỸ THUẬT VIÊN", "KIỂM TRA CHẤT LƯỢNG", "QUẢN ĐỐC"]),
        ["SERROKTCBDSCC"] = ("PHIẾU KIỂM TRA CUỐI BẢO DƯỠNG, SỬA CHỮA CHUNG", Body.Final, ["KỸ THUẬT VIÊN", "KIỂM TRA CHẤT LƯỢNG", "CỐ VẤN DỊCH VỤ"]),
        ["SERROKTCBDSCCEV"] = ("PHIẾU KIỂM TRA CUỐI XE ĐIỆN", Body.Final, ["KỸ THUẬT VIÊN", "KIỂM TRA CHẤT LƯỢNG", "CỐ VẤN DỊCH VỤ"]),
        ["SERROKTCLBODY"] = ("PHIẾU KIỂM TRA CHẤT LƯỢNG ĐỒNG SƠN", Body.Check, ["KỸ THUẬT VIÊN", "KIỂM TRA CHẤT LƯỢNG", "QUẢN ĐỐC"]),
        ["SERROBANGKTCLXXBM01"] = ("BẢNG KIỂM TRA CHẤT LƯỢNG XUẤT XƯỞNG (BM.01)", Body.Final, ["KIỂM TRA CHẤT LƯỢNG", "QUẢN ĐỐC", "CỐ VẤN DỊCH VỤ"]),
        ["SERROBANGKTCLXXBM02"] = ("BẢNG KIỂM TRA CHẤT LƯỢNG XUẤT XƯỞNG (BM.02)", Body.Final, ["KIỂM TRA CHẤT LƯỢNG", "QUẢN ĐỐC", "CỐ VẤN DỊCH VỤ"]),
        ["SERROBANGKTCLXXBM03"] = ("BẢNG KIỂM TRA CHẤT LƯỢNG XUẤT XƯỞNG (BM.03)", Body.Final, ["KIỂM TRA CHẤT LƯỢNG", "QUẢN ĐỐC", "CỐ VẤN DỊCH VỤ"]),
        ["SERROBANGKTCLXXEV"] = ("BẢNG KIỂM TRA CHẤT LƯỢNG XUẤT XƯỞNG XE ĐIỆN", Body.Final, ["KIỂM TRA CHẤT LƯỢNG", "QUẢN ĐỐC", "CỐ VẤN DỊCH VỤ"])
    };

    // Chứng từ giao khách. Paid = chỉ in được sau quyết toán.
    private static readonly Dictionary<string, (string Title, bool Paid, string[] Signers)> Office = new(StringComparer.OrdinalIgnoreCase)
    {
        ["QUOTATION"] = ("BÁO GIÁ SỬA CHỮA", false, ["CỐ VẤN DỊCH VỤ", "KHÁCH HÀNG"]),
        ["INVOICE"] = ("BẢNG KÊ THANH TOÁN", false, ["THU NGÂN", "CỐ VẤN DỊCH VỤ", "KHÁCH HÀNG"]),
        ["RECEIPT"] = ("PHIẾU THU", true, ["THU NGÂN", "KẾ TOÁN", "NGƯỜI NỘP TIỀN"]),
        ["EXIT-TICKET"] = ("PHIẾU RA CỔNG", true, ["CỐ VẤN DỊCH VỤ", "THU NGÂN", "BẢO VỆ"]),
        ["BBNT"] = ("BIÊN BẢN NGHIỆM THU", false, ["ĐẠI DIỆN XƯỞNG", "KHÁCH HÀNG"]),
        ["INSURANCE"] = ("BẢNG KÊ PHẦN BẢO HIỂM CHI TRẢ", false, ["CỐ VẤN DỊCH VỤ", "GIÁM ĐỊNH VIÊN", "KHÁCH HÀNG"]),
        ["LOCAL"] = ("BẢNG KÊ CHI PHÍ NỘI BỘ", false, ["CỐ VẤN DỊCH VỤ", "KẾ TOÁN", "QUẢN ĐỐC"])
    };

    public static IEnumerable<(string Key, string Title)> List => Workshop.Select(x => (x.Key, x.Value.Title)).Concat(Office.Select(x => (x.Key, x.Value.Title)));
    public static bool Exists(string key) => Workshop.ContainsKey(key) || Office.ContainsKey(key);
    public static bool NeedsPaid(string key) => Office.TryGetValue(key, out var f) && f.Paid;

    public static RoForm Build(RepairOrder ro, MstDealer? dealer, string key, string? accountNo = null)
    {
        static string Or(params string?[] v) => v.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim() ?? "";
        static string Day(DateTime? d) => d?.ToString("dd/MM/yyyy HH:mm") ?? "";
        static string M(decimal v) => v.ToString("#,##0", Vi);
        static string Q(decimal v) => v.ToString("0.##", Vi);

        var labor = ro.Lines.Where(l => l.Type == LineType.Labor).OrderBy(l => l.Id).ToList();
        var parts = ro.Lines.Where(l => l.Type == LineType.Part).OrderBy(l => l.Id).ToList();
        var isWorkshop = Workshop.TryGetValue(key, out var ws);
        var office = isWorkshop ? default : Office[key];
        var paid = ro.Status is ROStatus.Paid or ROStatus.Finished;

        var customer = new List<string>
        {
            $"Khách hàng: {Or(ro.CusName, ro.Customer?.Name)}", $"Điện thoại: {Or(ro.CusMobile, ro.CusTel, ro.Customer?.Phone, ro.Customer?.Mobile)}",
            $"Địa chỉ: {Or(ro.CusAddress, ro.Customer?.Address)}", $"Mã số thuế: {Or(ro.CusTaxCode, ro.Customer?.TaxCode)}",
            $"Cố vấn dịch vụ: {Or(ro.ServiceAdvisor, ro.CreatedBy)}"
        };
        var car = new List<string>
        {
            $"Biển số: {Or(ro.PlateNo, ro.Car?.Plate)}   Số km: {ro.Odometer.ToString("#,##0", Vi)}", $"Dòng xe: {Or(ro.ModelName, ro.Car?.Model)}   Màu: {Or(ro.ColorCode, ro.Car?.Color)}",
            $"Số khung: {Or(ro.FrameNo, ro.Car?.Vin)}", $"Số máy: {Or(ro.EngineNo, ro.Car?.EngineNo)}",
            $"Vào xưởng: {Day(ro.IntakeAt ?? ro.CreatedAt)}   Hẹn giao: {Day(ro.ExpectedDelivery)}"
        };
        if (key.EndsWith("EV", StringComparison.OrdinalIgnoreCase)) car.Add($"Số pin: {Or(ro.BatteryNo, ro.Car?.BatteryNo)}   Serial: {Or(ro.SerialNo, ro.Car?.SerialNo)}");

        var notes = new List<string>();
        if (Or(ro.CustomerRequest) is { Length: > 0 } request) notes.Add($"Yêu cầu của khách: {request}");
        if (Or(ro.IntakeNote) is { Length: > 0 } state) notes.Add($"Tình trạng xe khi nhận: {state}");

        var tables = new List<RoFormTable>();
        var totals = new List<(string, string)>();
        (string, string)? grand = null;
        // Dòng trống để kỹ thuật viên viết tay hạng mục phát sinh.
        static void Blank(List<string[]> rows, int cols, int extra) { for (var i = 0; i < extra; i++) rows.Add([(rows.Count + 1).ToString(), .. Enumerable.Repeat("", cols - 1)]); }

        if (isWorkshop)
        {
            if (ws.Body == Body.Diagnosis)
            {
                var asks = Or(ro.CustomerRequest).Split(['\n', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select((s, i) => new[] { $"{i + 1}", s, "", "", "" }).ToList();
                Blank(asks, 5, Math.Max(3, 8 - asks.Count));
                tables.Add(new("Hiện tượng khách mô tả", [("STT", 0.5, false), ("Hiện tượng", 3, false), ("Xảy ra khi nào", 1.8, false), ("Kết quả kiểm tra", 2, false), ("Hướng xử lý", 1.8, false)], asks));
            }
            else if (ws.Body == Body.Order)
            {
                tables.Add(new($"Công việc ({labor.Count})", [("STT", 0.5, false), ("Mã", 1.1, false), ("Nội dung", 3, false), ("Kỹ thuật viên", 1.4, false), ("Nguyên nhân", 1.7, false), ("Kết quả", 1.7, false)],
                    labor.Select((l, i) => new[] { $"{i + 1}", Or(l.ItemCode, l.SerId), l.Name, Or(l.EngineerName), Or(l.NguyenNhan), Or(l.Result) }).ToList()));
                tables.Add(new($"Phụ tùng ({parts.Count})", [("STT", 0.5, false), ("Mã", 1.3, false), ("Tên phụ tùng", 3.4, false), ("ĐVT", 0.7, false), ("SL", 0.6, true), ("Ghi chú", 1.8, false)],
                    parts.Select((l, i) => new[] { $"{i + 1}", Or(l.ItemCode), l.Name, Or(l.Unit), Q(l.Quantity), Or(l.Note) }).ToList()));
            }
            else
            {
                var done = ws.Body == Body.Final;   // phiếu cuối điền sẵn kết quả xưởng đã ghi, phiếu kiểm để trống cho kỹ thuật viên
                var rows = labor.Select(l => (Or(l.ItemCode, l.SerId), l.Name, l)).Concat(parts.Select(l => (Or(l.ItemCode), "Phụ tùng: " + l.Name + " x " + Q(l.Quantity), l)))
                    .Select((x, i) => new[] { $"{i + 1}", x.Item1, x.Item2, Or(x.l.EngineerName), "", "", done ? Or(x.l.Result, x.l.Status == "1" ? "Đã xong" : null) : "" }).ToList();
                Blank(rows, 7, ws.Body == Body.Pdi ? 10 : 6);
                tables.Add(new("Hạng mục kiểm tra", [("STT", 0.5, false), ("Mã", 1.1, false), ("Hạng mục", 3.4, false), ("Kỹ thuật viên", 1.3, false), ("Đạt", 0.6, false), ("Không đạt", 1.1, false), ("Kết quả, ghi chú", 1.8, false)], rows));
                if (done) notes.Add($"Hoàn thành: {Day(ro.FinishedDate ?? ro.CheckEndDate)}   Người kiểm tra: {Or(ro.QA)}   Kết luận:  [  ] Đạt, giao xe    [  ] Làm lại");
            }
        }
        else
        {
            var money = new (string, double, bool)[] { ("STT", 0.5, false), ("Mã", 1.2, false), ("Nội dung", 3.3, false), ("ĐVT", 0.7, false), ("SL", 0.6, true), ("Đơn giá", 1.2, true), ("VAT %", 0.7, true), ("Thành tiền", 1.4, true) };
            List<string[]> Money(IEnumerable<RepairLine> src, Func<RepairLine, decimal> amount) => src.Select((l, i) => new[]
                { $"{i + 1}", Or(l.ItemCode, l.SerId), l.Name, l.Type == LineType.Labor ? "Công" : Or(l.Unit), Q(l.Type == LineType.Labor ? l.Factor : l.Quantity), M(l.Type == LineType.Labor ? l.UnitPrice : l.UnitPrice * l.Factor), Q(l.VAT), M(amount(l)) }).ToList();
            bool Is(RepairLine l, string code) => string.Equals(l.ExpenseType, code, StringComparison.OrdinalIgnoreCase);
            void PayTotals()
            {
                var all = ro.TotalAfterVat;
                var mine = RoService.CustomerPayable(ro).after;
                totals.Add(("Tổng giá trị sửa chữa:", M(all) + " đ"));
                if (all != mine) totals.Add(("Hãng, bảo hiểm, nội bộ chịu:", "-" + M(all - mine) + " đ"));
                if (ro.InsuranceDeductible > 0) totals.Add(("Miễn thường khách chịu:", M(ro.InsuranceDeductible) + " đ"));
                var due = RoService.AmountDue(ro);
                var off = mine + ro.InsuranceDeductible - due;
                if (off > 0) totals.Add(("Giảm giá, điểm, thẻ:", "-" + M(off) + " đ"));
                grand = ("KHÁCH PHẢI TRẢ:", M(due) + " đ");
            }
            switch (key.ToUpperInvariant())
            {
                case "QUOTATION":
                    tables.Add(new($"Công việc ({labor.Count})", money, Money(labor, l => l.AfterVatAmount)));
                    tables.Add(new($"Phụ tùng ({parts.Count})", money, Money(parts, l => l.AfterVatAmount)));
                    PayTotals();
                    break;
                case "INVOICE":
                    var lines = RoService.InvoiceLines(ro);
                    tables.Add(new("Phần khách thanh toán", [("STT", 0.5, false), ("Nội dung", 3.6, false), ("SL", 0.6, true), ("Trước thuế", 1.3, true), ("VAT %", 0.7, true), ("Tiền thuế", 1.2, true), ("Thành tiền", 1.4, true)],
                        lines.Select((l, i) => new[] { $"{i + 1}", l.Name, Q(l.Quantity), M(l.Amount), Q(l.VatRate), M(l.VatAmount), M(l.TotalAmount) }).ToList(), "Khách không phải trả khoản nào."));
                    PayTotals();
                    if (!string.IsNullOrWhiteSpace(accountNo)) notes.Add($"Số tài khoản nhận tiền: {accountNo.Trim()}");
                    if (Or(ro.EInvoiceCode) is { Length: > 0 } inv) notes.Add($"Hóa đơn điện tử: {inv}");
                    break;
                case "RECEIPT":
                    notes.Add($"Nội dung: Thu tiền dịch vụ theo lệnh {ro.Code}   Ngày thu: {Day(ro.PaidCreatedDate ?? ro.FinishedAt)}   Hình thức: {(ro.PayByCard == "1" ? "Thẻ" : "")}");
                    grand = ("SỐ TIỀN ĐÃ THU:", M(RoService.AmountDue(ro)) + " đ");
                    break;
                case "EXIT-TICKET":
                    notes.Add("Xe đã quyết toán, được phép ra khỏi xưởng.");
                    notes.Add("Giờ ra: ____ : ____   Ngày ____ / ____ / ______");
                    break;
                case "BBNT":
                    tables.Add(new("Công việc và phụ tùng đã thực hiện", [("STT", 0.5, false), ("Mã", 1.2, false), ("Nội dung", 3.6, false), ("ĐVT", 0.7, false), ("SL", 0.6, true), ("Kết quả", 2, false)],
                        labor.Concat(parts).Select((l, i) => new[] { $"{i + 1}", Or(l.ItemCode, l.SerId), l.Name, l.Type == LineType.Labor ? "Công" : Or(l.Unit), Q(l.Quantity), Or(l.Result, l.Status == "1" ? "Đã xong" : null) }).ToList()));
                    notes.Add("Hai bên thống nhất xe đã được sửa chữa theo các hạng mục dưới đây.");
                    break;
                default:
                    var code = key.Equals("INSURANCE", StringComparison.OrdinalIgnoreCase) ? "ROINSURANCE" : "LOCAL";
                    decimal Part(RepairLine l) => code == "ROINSURANCE" && l.InsurancePrice > 0 ? Math.Min(l.InsurancePrice, l.AfterVatAmount) : l.AfterVatAmount;
                    var mineLines = labor.Concat(parts).Where(l => Is(l, code)).ToList();
                    tables.Add(new(code == "LOCAL" ? "Chi phí nội bộ" : "Hạng mục bảo hiểm", money, Money(mineLines, Part)));
                    var sum = mineLines.Sum(Part);
                    if (code == "ROINSURANCE")
                    {
                        notes.Add($"Bảo hiểm: {Or(ro.InsName, ro.Car?.InsName)}   Số hợp đồng: {Or(ro.InsNo, ro.Car?.InsNo)}");
                        if (ro.InsuranceDeductible > 0) totals.Add(("Miễn thường khách chịu:", "-" + M(ro.InsuranceDeductible) + " đ"));
                        sum = Math.Max(0, sum - ro.InsuranceDeductible);
                    }
                    grand = (code == "LOCAL" ? "TỔNG CHI PHÍ NỘI BỘ:" : "BẢO HIỂM CHI TRẢ:", M(sum) + " đ");
                    break;
            }
        }

        var draft = !isWorkshop && !paid && !key.Equals("QUOTATION", StringComparison.OrdinalIgnoreCase) ? "BẢN NHÁP, CHƯA QUYẾT TOÁN · " : "";
        return new(isWorkshop ? ws.Title : office.Title, $"{draft}Số lệnh: {ro.Code} · Trạng thái: {Ui.Status(ro.Status).text}",
            Or(dealer?.DealerName, ro.DealerCode, "MiniService"), string.Join(" · ", new[] { Or(dealer?.GarageAddress, dealer?.CompanyAddress), Or(dealer?.GaragePhoneNo, dealer?.PhoneNo) }.Where(x => x != "")),
            [.. customer], [.. car], notes, tables, totals, grand, isWorkshop ? ws.Signers : office.Signers);
    }
}
