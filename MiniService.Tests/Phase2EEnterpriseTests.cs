using System.Net;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniService.Data;
using MiniService.Endpoints;
using MiniService.Services;
using QuestPDF.Infrastructure;
using Xunit;

namespace MiniService.Tests;

public class Phase2EEnterpriseTests
{
    static Phase2EEnterpriseTests()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "MiniService.csproj")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    [Fact]
    public void PureReactSpa_HasZeroNonShellHtml_ZeroCshtml_ZeroIframe_ZeroLegacyTokens()
    {
        var root = FindRepoRoot();
        var wwwroot = Path.Combine(root, "wwwroot");
        var htmlFiles = Directory.GetFiles(wwwroot, "*.html", SearchOption.AllDirectories)
            .Select(p => Path.GetRelativePath(wwwroot, p).Replace('\\', '/'))
            .ToList();
        Assert.Equal(new[] { "index.html" }, htmlFiles);

        var cshtmlFiles = Directory.GetFiles(root, "*.cshtml", SearchOption.AllDirectories);
        Assert.Empty(cshtmlFiles);
        Assert.False(Directory.Exists(Path.Combine(root, "Views")));

        var clientSrc = Path.Combine(root, "clientapp", "src");
        var srcFiles = Directory.GetFiles(clientSrc, "*.*", SearchOption.AllDirectories);
        Assert.NotEmpty(srcFiles);
        foreach (var file in srcFiles)
        {
            var content = File.ReadAllText(file);
            Assert.DoesNotContain("<iframe", content, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("ecore-", content, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("idocNet", content, StringComparison.OrdinalIgnoreCase);
        }

        var programCs = File.ReadAllText(Path.Combine(root, "Program.cs"));
        Assert.Contains("UseForwardedHeaders", programCs);
        Assert.Contains("MapFallbackToFile(\"index.html\")", programCs);
        Assert.DoesNotContain("AddControllersWithViews", programCs);
        Assert.DoesNotContain("MapControllerRoute", programCs);
    }

    [Fact]
    public async Task WorkshopBiService_ComputesRealThroughputBaysTechniciansAndWarranty()
    {
        await using var cn = new SqliteConnection("DataSource=:memory:");
        await cn.OpenAsync();
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(cn).Options;
        await using var db = new AppDbContext(opts, new TenantContext());
        await db.Database.EnsureCreatedAsync();
        await Seeder.SeedAsync(db);

        var svc = new WorkshopBiService(db);
        var bi = await svc.GetBiReportAsync();

        Assert.True(bi.TotalROs > 0);
        Assert.Equal(8, bi.StageFunnel.Count);
        Assert.True(bi.Bays.Count > 0);
        Assert.True(bi.Technicians.Count > 0);
        Assert.True(bi.Warranty.TotalClaims > 0);

        var firstRo = await db.ROs.AsNoTracking().OrderBy(r => r.Id).FirstAsync();
        var tl = await svc.GetRoWorkflowTimelineAsync(firstRo.Id);
        Assert.NotNull(tl);
        var json = JsonSerializer.Serialize(tl);
        Assert.Contains("RECEPTION", json);
        Assert.Contains("DELIVERED", json);
    }

    [Fact]
    public async Task ExportWorkshopBi_EndpointsReturnValidXlsxAndPdf()
    {
        await using var cn = new SqliteConnection("DataSource=:memory:");
        await cn.OpenAsync();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(cn));
        builder.Services.AddScoped<ITenantContext, TenantContext>();
        builder.Services.AddScoped<IServiceExportService, ServiceExportService>();
        builder.Services.AddScoped<IWorkshopBiService, WorkshopBiService>();

        var app = builder.Build();
        app.MapExportEndpoints();
        await app.StartAsync();

        try
        {
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Database.EnsureCreatedAsync();
                await Seeder.SeedAsync(db);
            }

            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

            var xlsxResp = await client.GetAsync("/api/v1/export/workshop-bi.xlsx");
            Assert.Equal(HttpStatusCode.OK, xlsxResp.StatusCode);
            var xlsxBytes = await xlsxResp.Content.ReadAsByteArrayAsync();
            Assert.True(xlsxBytes.Length > 100);
            Assert.Equal((byte)'P', xlsxBytes[0]);
            Assert.Equal((byte)'K', xlsxBytes[1]);
            using (var ms = new MemoryStream(xlsxBytes))
            using (var wb = new XLWorkbook(ms))
            {
                Assert.True(wb.Worksheets.Count >= 3);
                Assert.NotNull(wb.Worksheet("TongQuan_Xuong_BI"));
                Assert.NotNull(wb.Worksheet("HieuSuat_KTV"));
                Assert.NotNull(wb.Worksheet("Khoang_SuaChua"));
            }

            var pdfResp = await client.GetAsync("/api/v1/export/workshop-bi.pdf");
            Assert.Equal(HttpStatusCode.OK, pdfResp.StatusCode);
            var pdfBytes = await pdfResp.Content.ReadAsByteArrayAsync();
            Assert.True(pdfBytes.Length > 200);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
        }
        finally
        {
            await app.DisposeAsync();
            await cn.DisposeAsync();
        }
    }
}
