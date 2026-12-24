using System.Net;
using System.Net.Http.Json;
using System.Text;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniService.Data;
using MiniService.Endpoints;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

public class ExportEndpointsTests
{
    private sealed class TestAuthHandler : Microsoft.AspNetCore.Authentication.AuthenticationHandler<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions>
    {
        public TestAuthHandler(
            Microsoft.Extensions.Options.IOptionsMonitor<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions> options,
            Microsoft.Extensions.Logging.ILoggerFactory logger,
            System.Text.Encodings.Web.UrlEncoder encoder)
            : base(options, logger, encoder) { }

        protected override Task<Microsoft.AspNetCore.Authentication.AuthenticateResult> HandleAuthenticateAsync()
        {
            var claims = new[]
            {
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, "test-user"),
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, "test-user"),
                new System.Security.Claims.Claim("DealerCode", "VNN054"),
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, "Advisor"),
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, "Admin"),
            };
            var principal = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(claims, "Test"));
            return Task.FromResult(Microsoft.AspNetCore.Authentication.AuthenticateResult.Success(
                new Microsoft.AspNetCore.Authentication.AuthenticationTicket(principal, "Test")));
        }
    }

    private sealed class TestExportHost : IAsyncDisposable
    {
        public SqliteConnection Connection { get; }
        public WebApplication App { get; }
        public HttpClient Client { get; }

        private TestExportHost(SqliteConnection connection, WebApplication app, HttpClient client)
        {
            Connection = connection;
            App = app;
            Client = client;
        }

        public static async Task<TestExportHost> CreateAsync()
        {
            var cn = new SqliteConnection("DataSource=:memory:");
            await cn.OpenAsync();

            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(cn));
            builder.Services.AddScoped<ITenantContext, TenantContext>();
            builder.Services.AddScoped<IServiceExportService, ServiceExportService>();

            builder.Services.AddAuthentication("Test")
                .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            builder.Services.AddAuthorization();

            var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapExportEndpoints();
            await app.StartAsync();

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await Seeder.SeedAsync(db);
            }

            var baseAddress = app.Urls.First();
            return new TestExportHost(cn, app, new HttpClient { BaseAddress = new Uri(baseAddress) });
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
            await Connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task PostTableXlsx_ReturnsValidStyledWorkbook_AndRespectsCaps()
    {
        await using var host = await TestExportHost.CreateAsync();

        var cols = Enumerable.Range(1, 55).Select(i => $"Cột {i}").ToList();
        var row = Enumerable.Range(1, 55).Select(i => (object?)$"Giá trị {i}").ToList();
        var payload = new
        {
            title = "Báo cáo Kiểm thử",
            sheetName = "Test/Sheet:Name",
            columns = cols,
            rows = new[] { row }
        };

        var resp = await host.Client.PostAsJsonAsync("/api/v1/export/table.xlsx", payload);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var bytes = await resp.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 100);
        // PK\x03\x04 ZIP/XLSX magic header
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);
        Assert.Equal(0x03, bytes[2]);
        Assert.Equal(0x04, bytes[3]);

        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);
        var ws = wb.Worksheets.First();
        Assert.Equal("TestSheetName", ws.Name);
        Assert.Equal(50, ws.ColumnsUsed().Count());
        Assert.Equal("Cột 1", ws.Cell(1, 1).GetString());
        Assert.Equal("Giá trị 1", ws.Cell(2, 1).GetString());
        Assert.True(ws.Cell(1, 1).Style.Font.Bold);
        Assert.Equal(1, ws.SheetView.SplitRow);
    }

    [Fact]
    public async Task PostTablePdf_ReturnsValidPdf_ForPortraitAndLandscape()
    {
        await using var host = await TestExportHost.CreateAsync();

        // <= 6 columns -> Portrait; > 6 columns -> Auto Landscape
        foreach (var colCount in new[] { 4, 8 })
        {
            var payload = new
            {
                title = $"Báo cáo Tiếng Việt ({colCount} cột)",
                sheetName = "BaoCao",
                columns = Enumerable.Range(1, colCount).Select(i => $"Cột {i}").ToList(),
                rows = new[]
                {
                    Enumerable.Range(1, colCount).Select(i => (object?)$"Dữ liệu {i}").ToList()
                }
            };

            var resp = await host.Client.PostAsJsonAsync("/api/v1/export/table.pdf", payload);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

            var bytes = await resp.Content.ReadAsByteArrayAsync();
            Assert.True(bytes.Length > 500);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
        }
    }

    /// <summary>Báo cáo nhiều cột, cột ngắn đứng cạnh cột dài: trước đây cột ngắn có bề rộng âm nên trả lỗi 500.</summary>
    [Theory]
    [InlineData(24)]
    [InlineData(50)]
    public async Task PostTablePdf_WideTableWithMixedColumns_ReturnsPdf(int colCount)
    {
        await using var host = await TestExportHost.CreateAsync();
        var payload = new
        {
            title = "Báo cáo nhiều cột",
            columns = Enumerable.Range(1, colCount).Select(i => $"C{i}").ToList(),
            rows = new[] { Enumerable.Range(1, colCount).Select(i => (object?)(i == 1 ? "1" : new string('x', 60))).ToList() }
        };

        var resp = await host.Client.PostAsJsonAsync("/api/v1/export/table.pdf", payload);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(await resp.Content.ReadAsByteArrayAsync(), 0, 5));
    }

    [Fact]
    public async Task GetRoXlsx_ReturnsMultiSheetWorkbookWithExpected4Sheets()
    {
        await using var host = await TestExportHost.CreateAsync();

        var resp = await host.Client.GetAsync("/api/v1/export/ro.xlsx");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var bytes = await resp.Content.ReadAsByteArrayAsync();
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);
        Assert.Equal(0x03, bytes[2]);
        Assert.Equal(0x04, bytes[3]);

        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);
        Assert.True(wb.Worksheets.Contains("LenhSuaChua_RO"));
        Assert.True(wb.Worksheets.Contains("HangMucCongViec"));
        Assert.True(wb.Worksheets.Contains("PhuTungThayThe"));
        Assert.True(wb.Worksheets.Contains("BaoHanh_Warranty"));

        var roSheet = wb.Worksheet("LenhSuaChua_RO");
        Assert.True(roSheet.RowsUsed().Count() >= 2);
        Assert.Equal(1, roSheet.SheetView.SplitRow);
    }

    [Fact]
    public async Task GetRoSlipPdf_ReturnsPdfForValidId_And404ForMissingId()
    {
        await using var host = await TestExportHost.CreateAsync();

        int roId;
        using (var scope = host.App.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            roId = await db.ROs.Select(r => r.Id).FirstAsync();
        }

        var okResp = await host.Client.GetAsync($"/api/v1/export/ro/{roId}/slip.pdf");
        Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);
        var pdfBytes = await okResp.Content.ReadAsByteArrayAsync();
        Assert.True(pdfBytes.Length > 1000);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));

        var notFoundResp = await host.Client.GetAsync("/api/v1/export/ro/999999/slip.pdf");
        Assert.Equal(HttpStatusCode.NotFound, notFoundResp.StatusCode);
    }

    [Fact]
    public async Task GetWarrantyXlsx_ReturnsValidWorkbook()
    {
        await using var host = await TestExportHost.CreateAsync();

        var resp = await host.Client.GetAsync("/api/v1/export/warranty.xlsx");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var bytes = await resp.Content.ReadAsByteArrayAsync();
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);
        Assert.Equal(0x03, bytes[2]);
        Assert.Equal(0x04, bytes[3]);

        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);
        Assert.True(wb.Worksheets.Contains("BaoCaoBaoHanh"));
        Assert.Equal(1, wb.Worksheet("BaoCaoBaoHanh").SheetView.SplitRow);
    }

    [Fact]
    public async Task GetServiceSummaryPdf_ReturnsValidPdf()
    {
        await using var host = await TestExportHost.CreateAsync();

        var resp = await host.Client.GetAsync("/api/v1/export/service.pdf");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var bytes = await resp.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 1000);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
    }
}
