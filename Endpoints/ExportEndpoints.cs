using MiniService.Services;

namespace MiniService.Endpoints;

public static class ExportEndpoints
{
    private const string XlsxMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string PdfMime = "application/pdf";

    public static IEndpointRouteBuilder MapExportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/export").WithTags("Export").RequireAuthorization();

        group.MapPost("/table.xlsx", (TableExportRequest req, IServiceExportService exportSvc) =>
        {
            if (req.Columns == null || req.Columns.Count == 0)
                return Results.BadRequest(new { ok = false, error = "Cần danh sách cột (columns)." });

            var bytes = exportSvc.ExportTableXlsx(req);
            var fileName = SanitizeFileName(req.SheetName ?? req.Title ?? "export") + ".xlsx";
            return Results.File(bytes, XlsxMime, fileName);
        });

        group.MapPost("/table.pdf", (TableExportRequest req, IServiceExportService exportSvc) =>
        {
            if (req.Columns == null || req.Columns.Count == 0)
                return Results.BadRequest(new { ok = false, error = "Cần danh sách cột (columns)." });

            var bytes = exportSvc.ExportTablePdf(req);
            var fileName = SanitizeFileName(req.SheetName ?? req.Title ?? "export") + ".pdf";
            return Results.File(bytes, PdfMime, fileName);
        });

        group.MapGet("/ro.xlsx", async (
            HttpContext http,
            string? dealerCode,
            string? plateNo,
            string? roNo,
            string? cusName,
            IServiceExportService exportSvc,
            CancellationToken ct) =>
        {
            var effectiveDealer = ResolveDealer(http, dealerCode);
            var bytes = await exportSvc.ExportRoWorkbookAsync(effectiveDealer, plateNo, roNo, cusName, ct);
            var fileName = $"LenhSuaChua_RO_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
            return Results.File(bytes, XlsxMime, fileName);
        });

        group.MapGet("/service.pdf", async (
            HttpContext http,
            string? dealerCode,
            IServiceExportService exportSvc,
            CancellationToken ct) =>
        {
            var effectiveDealer = ResolveDealer(http, dealerCode);
            var bytes = await exportSvc.ExportServiceSummaryPdfAsync(effectiveDealer, ct);
            var fileName = $"BaoCao_XuongDichVu_{DateTime.Now:yyyyMMdd_HHmm}.pdf";
            return Results.File(bytes, PdfMime, fileName);
        });

        group.MapGet("/ro/{id:int}/slip.pdf", async (
            int id,
            IServiceExportService exportSvc,
            CancellationToken ct) =>
        {
            var bytes = await exportSvc.ExportRoSlipPdfAsync(id, ct);
            if (bytes is null)
                return Results.NotFound(new { ok = false, error = $"Không tìm thấy Lệnh sửa chữa #{id}." });

            var fileName = $"Phieu_RO_{id}.pdf";
            return Results.File(bytes, PdfMime, fileName);
        });

        group.MapGet("/warranty.xlsx", async (
            HttpContext http,
            string? dealerCode,
            string? plateNo,
            string? frameNo,
            IServiceExportService exportSvc,
            CancellationToken ct) =>
        {
            var effectiveDealer = ResolveDealer(http, dealerCode);
            var bytes = await exportSvc.ExportWarrantyWorkbookAsync(effectiveDealer, plateNo, frameNo, ct);
            var fileName = $"BaoCaoBaoHanh_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
            return Results.File(bytes, XlsxMime, fileName);
        });

        group.MapGet("/workshop-bi.xlsx", async (
            HttpContext http,
            string? dealerCode,
            IServiceExportService exportSvc,
            CancellationToken ct) =>
        {
            var effectiveDealer = ResolveDealer(http, dealerCode);
            var bytes = await exportSvc.ExportWorkshopBiWorkbookAsync(effectiveDealer, ct);
            var fileName = $"MiniService-Workshop-BI-{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
            return Results.File(bytes, XlsxMime, fileName);
        });

        group.MapGet("/workshop-bi.pdf", async (
            HttpContext http,
            string? dealerCode,
            IServiceExportService exportSvc,
            CancellationToken ct) =>
        {
            var effectiveDealer = ResolveDealer(http, dealerCode);
            var bytes = await exportSvc.ExportWorkshopBiPdfAsync(effectiveDealer, ct);
            var fileName = $"MiniService-Workshop-BI-{DateTime.Now:yyyyMMdd_HHmm}.pdf";
            return Results.File(bytes, PdfMime, fileName);
        });

        return app;
    }

    private static string? ResolveDealer(HttpContext http, string? queryDealer)
    {
        // P0-3: user thuộc đại lý cụ thể → luôn ép theo claim, bỏ qua query/header X-Dealer-Code.
        var claimDealer = (http.User.FindFirst("DealerCode")?.Value ?? http.User.FindFirst("dealer_code")?.Value)?.Trim();
        if (!string.IsNullOrWhiteSpace(claimDealer))
            return claimDealer.Equals("HTC", StringComparison.OrdinalIgnoreCase) ? ResolveRequested(http, queryDealer) : claimDealer;

        return ResolveRequested(http, queryDealer);
    }

    // Chỉ dùng cho user cấp HQ (claim HTC) hoặc user chưa gắn đại lý.
    private static string? ResolveRequested(HttpContext http, string? queryDealer)
    {
        if (!string.IsNullOrWhiteSpace(queryDealer))
            return queryDealer.Trim().Equals("HTC", StringComparison.OrdinalIgnoreCase) ? null : queryDealer.Trim();

        var hdr = http.Request.Headers["X-Dealer-Code"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(hdr) && !hdr.Trim().Equals("HTC", StringComparison.OrdinalIgnoreCase))
            return hdr.Trim();

        return null;
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Trim().Select(c => invalid.Contains(c) || char.IsWhiteSpace(c) ? '_' : c).ToArray());
        while (cleaned.Contains("__", StringComparison.Ordinal))
            cleaned = cleaned.Replace("__", "_", StringComparison.Ordinal);
        cleaned = cleaned.Trim('_');
        return string.IsNullOrWhiteSpace(cleaned) ? "export" : (cleaned.Length > 64 ? cleaned[..64] : cleaned);
    }
}
