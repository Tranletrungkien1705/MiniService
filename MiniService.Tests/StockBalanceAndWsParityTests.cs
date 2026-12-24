using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniService.Controllers;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

public class StockBalanceAndWsParityTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "MiniService.csproj")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    [Fact]
    public void Migration_PdfSharpCore_And_CatalogRegistry_Complete()
    {
        var root = FindRepoRoot();
        var legacyPdfPkg = "Quest" + "PDF";
        var csproj = File.ReadAllText(Path.Combine(root, "MiniService.csproj"));
        Assert.DoesNotContain(legacyPdfPkg, csproj, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PdfSharpCore", csproj);
        Assert.Contains("1.3.65", csproj);

        var dockerfile = File.ReadAllText(Path.Combine(root, "Dockerfile"));
        Assert.Contains("DOTNET_GCHeapHardLimit=0x10000000", dockerfile);
        Assert.Contains("fonts-dejavu-core", dockerfile);
        Assert.Contains("-p:LangVersion=12.0", dockerfile);

        var csFiles = Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                     && !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));
        foreach (var file in csFiles)
        {
            var txt = File.ReadAllText(file);
            Assert.DoesNotContain(legacyPdfPkg, txt, StringComparison.OrdinalIgnoreCase);
        }

        // Verify catalogRegistry.js has zero missing or thin (<=4) modules and zero legacy tokens
        var regPath = Path.Combine(root, "clientapp", "src", "data", "catalogRegistry.js");
        var regTxt = File.ReadAllText(regPath);
        Assert.DoesNotContain("idoc" + "Net", regTxt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ecore" + "-", regTxt, StringComparison.OrdinalIgnoreCase);
        var startIdx = regTxt.IndexOf('[');
        var endIdx = regTxt.LastIndexOf(';');
        var json = regTxt.Substring(startIdx, endIdx - startIdx);
        using var doc = JsonDocument.Parse(json);
        Assert.True(doc.RootElement.GetArrayLength() >= 111);
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            var id = item.GetProperty("id").GetString();
            Assert.True(item.TryGetProperty("fields", out var fields), $"Missing fields on {id}");
            Assert.True(fields.GetArrayLength() >= 5, $"Thin fields ({fields.GetArrayLength()}) on {id}");
        }
    }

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

    private sealed class TestWebHost : IAsyncDisposable
    {
        public SqliteConnection Connection { get; }
        public WebApplication App { get; }
        public HttpClient Client { get; }

        private TestWebHost(SqliteConnection cn, WebApplication app, HttpClient client)
        {
            Connection = cn;
            App = app;
            Client = client;
        }

        public static async Task<TestWebHost> CreateAsync()
        {
            var cn = new SqliteConnection("DataSource=:memory:");
            await cn.OpenAsync();

            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(cn));
            builder.Services.AddScoped<ITenantContext, TenantContext>();
            builder.Services.AddScoped<IServiceExportService, ServiceExportService>();
            builder.Services.AddScoped<ISerInvStockBalanceService, SerInvStockBalanceService>();
            builder.Services.AddScoped<IServiceWsParityService, ServiceWsParityService>();
            builder.Services.AddTurboBWave1Reports();
            builder.Services.AddTurboBWave2Reports();
            builder.Services.AddScoped<IDlrPDIRequestService, DlrPDIRequestService>();
            builder.Services.AddScoped<IMstCarModelStdService, MstCarModelStdService>();
            builder.Services.AddScoped<ISerCustomerCare72hService, SerCustomerCare72hService>();
            builder.Services.AddScoped<ISerGroupRepairService, SerGroupRepairService>();
            builder.Services.AddScoped<ISerInvStockInService, SerInvStockInService>();
            builder.Services.AddScoped<ISerInvStockOutService, SerInvStockOutService>();
            builder.Services.AddScoped<ISerMstROMaintanceSettingService, SerMstROMaintanceSettingService>();
            builder.Services.AddScoped<ISerMstPartTypeService, SerMstPartTypeService>();
            builder.Services.AddScoped<ISerMstServiceTypeService, SerMstServiceTypeService>();
            builder.Services.AddScoped<ISerROWarrantyReportHTCRLUUService, SerROWarrantyReportHTCRLUUService>();
            builder.Services.AddScoped<ISerROWarrantyReportDealerService, SerROWarrantyReportDealerService>();
            builder.Services.AddScoped<ITSTMstExchangeUnitService, TSTMstExchangeUnitService>();
            builder.Services.AddScoped<ITSTMstPartService, TSTMstPartService>();
            builder.Services.AddScoped<ISerAppService, SerAppService>();
            builder.Services.AddScoped<ISerMstFilePathVideoService, SerMstFilePathVideoService>();
            builder.Services.AddScoped<ISerMstModelAudImageService, SerMstModelAudImageService>();
            builder.Services.AddScoped<ISerMstROComplaintDiagnosticErrorService, SerMstROComplaintDiagnosticErrorService>();
            builder.Services.AddScoped<ISupportDealerService, SupportDealerService>();
            builder.Services.AddControllers().AddApplicationPart(typeof(SerInvStockBalanceApiController).Assembly);
            builder.Services.AddAuthentication("Test")
                .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            builder.Services.AddAuthorization();

            var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            await app.StartAsync();

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await Seeder.SeedAsync(db);
            }

            var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
            return new TestWebHost(cn, app, client);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
            await Connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task SerInvStockBalance_EndToEnd_QueryCrudAndExports()
    {
        await using var host = await TestWebHost.CreateAsync();

        // 1. SearchDL with 15 pagination
        var searchResp = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/ser-inv-stock-balance/search-dl?ft_PageIndex=0&ft_PageSize=15");
        Assert.True(searchResp.GetProperty("ok").GetBoolean());
        var items = searchResp.GetProperty("data").GetProperty("items");
        Assert.True(items.GetArrayLength() > 0);
        var firstPartId = items[0].GetProperty("partID").GetInt32();

        // 2. Canonical GetByPartID & GetStockBalance actions
        var byPart = await host.Client.GetFromJsonAsync<JsonElement>($"/api/v1/ser-inv-stock-balance/by-part-id?partId={firstPartId}");
        Assert.True(byPart.GetProperty("ok").GetBoolean());
        Assert.True(byPart.GetProperty("data").GetProperty("lst_Ser_Inv_StockBalance").GetArrayLength() >= 1);

        var stockBal = await host.Client.GetFromJsonAsync<JsonElement>($"/api/v1/ser-inv-stock-balance/get-stock-balance?partId={firstPartId}");
        Assert.True(stockBal.GetProperty("ok").GetBoolean());
        Assert.True(stockBal.GetProperty("data").GetProperty("lst_Ser_Inv_StockBalance").GetArrayLength() >= 1);

        // 3. Create -> Update -> Delete CRUD
        var createResp = await host.Client.PostAsJsonAsync("/api/v1/ser-inv-stock-balance/create", new
        {
            dealerCode = "VNN054",
            partCode = "SB-TEST-9901",
            vieName = "Lọc dầu test StockBalance",
            unit = "cái",
            locationCode = "KE-Z9",
            locationName = "Kệ Z9",
            inStockQuantity = 25,
            stockOutQuantity = 5,
            price = 320000,
            vat = 10
        });
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        var createdJson = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var createdData = createdJson.GetProperty("data");
        var newPartId = createdData.GetProperty("partID").GetInt32();
        Assert.Equal(20m, createdData.GetProperty("availableQuantity").GetDecimal());

        var updResp = await host.Client.PutAsJsonAsync("/api/v1/ser-inv-stock-balance/update", new
        {
            partID = newPartId,
            inStockQuantity = 40,
            stockOutQuantity = 8,
            price = 350000
        });
        Assert.Equal(HttpStatusCode.OK, updResp.StatusCode);
        var updJson = await updResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(32m, updJson.GetProperty("data").GetProperty("availableQuantity").GetDecimal());

        // Còn tồn thì không được xóa; đưa tồn về 0 rồi mới xóa.
        Assert.Equal(HttpStatusCode.Conflict, (await host.Client.DeleteAsync($"/api/v1/ser-inv-stock-balance/{newPartId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await host.Client.PutAsJsonAsync("/api/v1/ser-inv-stock-balance/update", new { partID = newPartId, inStockQuantity = 0 })).StatusCode);
        var delResp = await host.Client.DeleteAsync($"/api/v1/ser-inv-stock-balance/{newPartId}");
        Assert.Equal(HttpStatusCode.OK, delResp.StatusCode);

        // 4. Binary XLSX & PDF Exports (PdfSharpCore)
        var xlsxResp = await host.Client.GetAsync("/api/v1/ser-inv-stock-balance/export-xlsx");
        Assert.Equal(HttpStatusCode.OK, xlsxResp.StatusCode);
        var xlsxBytes = await xlsxResp.Content.ReadAsByteArrayAsync();
        Assert.Equal((byte)'P', xlsxBytes[0]);
        Assert.Equal((byte)'K', xlsxBytes[1]);
        using (var ms = new MemoryStream(xlsxBytes))
        using (var wb = new XLWorkbook(ms))
            Assert.True(wb.Worksheet(1).RowsUsed().Count() >= 2);

        var pdfResp = await host.Client.GetAsync("/api/v1/ser-inv-stock-balance/export-pdf");
        Assert.Equal(HttpStatusCode.OK, pdfResp.StatusCode);
        var pdfBytes = await pdfResp.Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
    }

    [Fact]
    public async Task ServiceWsParity_All49WebMethods_And_TabletControls_Work()
    {
        await using var host = await TestWebHost.CreateAsync();

        // 1. Manifest confirms all 49 WebMethods (38 Service + 11 Tablet)
        var manifest = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/service-ws-parity/manifest");
        Assert.True(manifest.GetProperty("ok").GetBoolean());
        Assert.Equal(49, manifest.GetProperty("total").GetInt32());

        // 2. Service Parity checks
        var freq = await host.Client.GetAsync("/api/v1/service-ws-parity/rpt-vehicle-service-frequency-wh");
        Assert.Equal(HttpStatusCode.OK, freq.StatusCode);

        var crr = await host.Client.GetAsync("/api/v1/service-ws-parity/rpt-correct-repair-rate-wh");
        Assert.Equal(HttpStatusCode.OK, crr.StatusCode);

        var pdi = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/service-ws-parity/dlr-pdi-request-get-wh-from-dms-sales");
        Assert.True(pdi.GetProperty("ok").GetBoolean());

        var appWh = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/service-ws-parity/support-ser-app-get-wh");
        Assert.True(appWh.GetProperty("ok").GetBoolean());

        // 3. Session get -> upsert -> remove / clean expired
        var sessGet = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/service-ws-parity/sys-session-get");
        Assert.True(sessGet.GetProperty("data").GetProperty("activeCount").GetInt32() >= 2);
        var cleanSess = await host.Client.PostAsync("/api/v1/service-ws-parity/sys-session-clean-session-expired", null);
        Assert.Equal(HttpStatusCode.OK, cleanSess.StatusCode);

        // 4. RO Queue + Requisition Create/Finish + Tablet FlagPause/Status
        var queue = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/service-ws-parity/tab/ro-queue");
        var roItems = queue.GetProperty("data").GetProperty("items");
        Assert.True(roItems.GetArrayLength() > 0);
        int activeRoId = 0;
        string activeRoDealer = "VNN054";
        foreach (var r in roItems.EnumerateArray())
        {
            var st = r.GetProperty("status").GetString();
            if (st != "FNS" && st != "REJ")
            {
                activeRoId = r.GetProperty("roID").GetInt32();
                activeRoDealer = r.GetProperty("dealerCode").GetString() ?? "VNN054";
                break;
            }
        }
        Assert.True(activeRoId > 0);

        var reqCreate = await host.Client.PostAsJsonAsync("/api/v1/service-ws-parity/ser-ro-stock-requisition-create", new
        {
            roID = activeRoId,
            dealerCode = activeRoDealer,
            description = "Test req"
        });
        Assert.Equal(HttpStatusCode.OK, reqCreate.StatusCode);
        var reqId = (await reqCreate.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("stockRequisitionID").GetInt32();

        var reqFinish = await host.Client.PostAsJsonAsync("/api/v1/service-ws-parity/ser-ro-stock-requisition-finish", new
        {
            stockRequisitionID = reqId,
            dealerCode = activeRoDealer
        });
        Assert.Equal(HttpStatusCode.OK, reqFinish.StatusCode);

        // Toggle Pause -> "1" then "0"
        var pauseResp = await host.Client.PostAsJsonAsync("/api/v1/service-ws-parity/tab/ro-update-flag-pause", new
        {
            roID = activeRoId,
            flagPause = "1",
            dealerCode = activeRoDealer,
            note = "Chờ vật tư Tablet"
        });
        Assert.Equal(HttpStatusCode.OK, pauseResp.StatusCode);
        Assert.Equal("1", (await pauseResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("flagPause").GetString());

        var resumeResp = await host.Client.PostAsJsonAsync("/api/v1/service-ws-parity/tab/ro-update-flag-pause", new
        {
            roID = activeRoId,
            flagPause = "0",
            dealerCode = activeRoDealer
        });
        Assert.Equal(HttpStatusCode.OK, resumeResp.StatusCode);
        Assert.Equal("0", (await resumeResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("flagPause").GetString());

        // 5. All 9 other Tablet query endpoints return 200 OK
        foreach (var tabEndpoint in new[]
        {
            "/api/v1/service-ws-parity/tab/rpt-ro-exptp-rotp-by-cvdv",
            "/api/v1/service-ws-parity/tab/rpt-ro-exptp-rotp-by-dealer",
            "/api/v1/service-ws-parity/tab/rpt-ro-revenue-by-report-type?reportType=MONTH",
            "/api/v1/service-ws-parity/tab/rpt-ro-revenue-by-cvdv",
            "/api/v1/service-ws-parity/tab/rpt-ro-revenue-by-dealer",
            "/api/v1/service-ws-parity/tab/rpt-ro-revenue-part-shell",
            "/api/v1/service-ws-parity/tab/file-path-video",
            "/api/v1/service-ws-parity/tab/model-aud-image",
            "/api/v1/service-ws-parity/tab/reception-error",
            "/api/v1/support-dealer"
        })
        {
            var resp = await host.Client.GetAsync(tabEndpoint);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        }
    }
}
