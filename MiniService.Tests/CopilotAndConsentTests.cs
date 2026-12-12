using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using VinaCore.Core;
using Xunit;

namespace MiniService.Tests;

public sealed class CopilotAndConsentTests
{
    private sealed class PlatformTestHost : IAsyncDisposable
    {
        private readonly string _dbPath;
        public WebApplication App { get; }
        public HttpClient Client { get; }

        private PlatformTestHost(string dbPath, WebApplication app, HttpClient client)
        {
            _dbPath = dbPath;
            App = app;
            Client = client;
        }

        public static async Task<PlatformTestHost> CreateAsync()
        {
            var dbPath = Path.Combine(Path.GetTempPath(), $"msv_copilot_{Guid.NewGuid():N}.db");
            var connStr = $"Data Source={dbPath}";

            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(connStr));
            builder.Services.AddScoped<ITenantContext, TenantContext>();
            builder.Services.AddHttpClient();
            builder.Services.AddSingleton<ICache, RedisCache>();
            builder.Services.AddScoped<IIntegrationService, IntegrationService>();
            builder.Services.AddScoped<IRoService, RoService>();
            builder.Services.AddScoped<ISerInvStockBalanceService, SerInvStockBalanceService>();
            builder.Services.AddScoped<ITurboBWave2RptVehicleServiceFrequencyService, TurboBWave2RptVehicleServiceFrequencyService>();
            builder.Services.AddScoped<ITurboBWave1RptCorrectRepairRateService, TurboBWave1RptCorrectRepairRateService>();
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
            builder.Services.AddScoped<IServiceWsParityService, ServiceWsParityService>();
            builder.Services.AddMiniServiceVinaPlatform(connStr);

            var app = builder.Build();
            using (var scope = app.Services.CreateScope())
            {
                await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
            }

            app.MapPost("/api/v1/auth/test-session", (TestSessionReq req, HttpContext http, Microsoft.AspNetCore.DataProtection.IDataProtectionProvider dp) =>
            {
                var token = WorkshopCopilotPlatformExtensions.ProtectSessionCookie(dp, req.UserName, $"{req.UserName}@miniservice.vn", "VNN054", req.Role);
                http.Response.Cookies.Append(WorkshopCopilotPlatformExtensions.SessionCookieName, token, new CookieOptions { Path = "/" });
                return Results.Ok(new { ok = true });
            });
            app.UseVinaCorePlatform();
            await app.StartAsync();

            var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
            var handler = new HttpClientHandler { CookieContainer = new CookieContainer(), UseCookies = true };
            var client = new HttpClient(handler) { BaseAddress = new Uri(addr) };
            return new PlatformTestHost(dbPath, app, client);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.StopAsync();
            await App.DisposeAsync();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (File.Exists(_dbPath)) File.Delete(_dbPath);
        }
    }

    private sealed record TestSessionReq(string UserName, string Role);

    [Fact]
    public async Task ConsentEndpoints_ReturnPolicy_Enforce400_AndAccept200()
    {
        await using var host = await PlatformTestHost.CreateAsync();

        var policy = await host.Client.GetAsync("/api/v1/consent/policy");
        Assert.Equal(HttpStatusCode.OK, policy.StatusCode);
        Assert.Contains("2026.1", await policy.Content.ReadAsStringAsync());

        var bad = await host.Client.PostAsJsonAsync("/api/v1/consent/accept", new
        {
            userId = "cvdv-01",
            email = "cvdv@vinacore.vn",
            fullName = "Nguyễn Văn Nam",
            consentProfileAndLogin = false,
            consentPreferencesAndAiHistory = true
        });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        var ok = await host.Client.PostAsJsonAsync("/api/v1/consent/accept", new
        {
            userId = "cvdv-01",
            email = "cvdv@vinacore.vn",
            fullName = "Nguyễn Văn Nam",
            role = "Cố vấn dịch vụ",
            consentProfileAndLogin = true,
            consentPreferencesAndAiHistory = true
        });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var json = await ok.Content.ReadAsStringAsync();
        Assert.Contains("MiniService", json);
        Assert.Contains("\"consentProfileAndLogin\":true", json);
    }

    [Fact]
    public async Task WorkshopCopilot_Meta_ReadTools_Rbac_And_ConfirmBeforeWrite_WorkAgainstRealDb()
    {
        await using var host = await PlatformTestHost.CreateAsync();

        // 1. Guest meta + read-only RO search & parts stock balance
        var guestMeta = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/copilot/meta");
        Assert.Equal("WorkshopCopilot", guestMeta.GetProperty("persona").GetProperty("botName").GetString());
        Assert.Contains("Guest", guestMeta.GetProperty("actorRoles").EnumerateArray().Select(x => x.GetString()));

        // P0-2: Guest chưa đăng nhập bị chặn (401 Unauthorized) ở lớp bảo vệ Copilot
        var guestRoSearch = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tra cứu RO biển số 30A-123.45" });
        Assert.Equal(HttpStatusCode.Unauthorized, guestRoSearch.StatusCode);
        var guestMutate = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Lập nháp RO mới cho xe 51G-678.90" });
        Assert.Equal(HttpStatusCode.Unauthorized, guestMutate.StatusCode);

        // Đăng nhập role hợp lệ (Cố vấn dịch vụ) cho bước đọc RO
        await host.Client.PostAsJsonAsync("/api/v1/auth/test-session", new TestSessionReq("cvdv-nam", "dealer"));
        var roSearch = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tra cứu RO biển số 30A-123.45" });
        Assert.Equal(HttpStatusCode.OK, roSearch.StatusCode);
        var roJson = await roSearch.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("search_ro_by_plate_vin", roJson.GetProperty("toolExecuted").GetString());
        Assert.Contains("ROSEED-001", roJson.ToString());

        var stockSearch = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Kiểm tra tồn kho phụ tùng" });
        Assert.Equal(HttpStatusCode.OK, stockSearch.StatusCode);
        var stockJson = await stockSearch.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("check_parts_stock_balance", stockJson.GetProperty("toolExecuted").GetString());

        // 2. RBAC: Guest blocked from mutating RO tools — đã kiểm tra ở bước 1 (trước khi đăng nhập)

        // 3. RBAC: KTV blocked from create_ro_draft (403)
        await host.Client.PostAsJsonAsync("/api/v1/auth/test-session", new TestSessionReq("ktv-hung", "ktv"));
        var ktvBlocked = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Lập nháp RO mới cho xe 51G-678.90" });
        Assert.Equal(HttpStatusCode.Forbidden, ktvBlocked.StatusCode);

        // 4. Service Advisor: create_ro_draft stages PendingAction without DB insert, then Confirm executes real DB insert!
        await host.Client.PostAsJsonAsync("/api/v1/auth/test-session", new TestSessionReq("cvdv-nam", "dealer"));
        int roCountBefore;
        using (var s1 = host.App.Services.CreateScope())
        {
            roCountBefore = await s1.ServiceProvider.GetRequiredService<AppDbContext>().ROs.CountAsync();
        }

        var draftResp = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Lập nháp RO mới cho xe 51G-678.90 bảo dưỡng 40.000km" });
        Assert.Equal(HttpStatusCode.OK, draftResp.StatusCode);
        var draftJson = await draftResp.Content.ReadFromJsonAsync<JsonElement>();
        var actionId = draftJson.GetProperty("pendingAction").GetProperty("actionId").GetString()!;

        using (var s2 = host.App.Services.CreateScope())
        {
            Assert.Equal(roCountBefore, await s2.ServiceProvider.GetRequiredService<AppDbContext>().ROs.CountAsync());
        }

        var confirmResp = await host.Client.PostAsync($"/api/v1/copilot/confirm/{actionId}", null);
        Assert.Equal(HttpStatusCode.OK, confirmResp.StatusCode);
        var confirmJson = await confirmResp.Content.ReadFromJsonAsync<JsonElement>();
        var createdCode = confirmJson.GetProperty("entityCode").GetString()!;

        using (var s3 = host.App.Services.CreateScope())
        {
            var db = s3.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(roCountBefore + 1, await db.ROs.CountAsync());
            Assert.True(await db.ROs.AnyAsync(r => r.Code == createdCode));
        }

        // 5. pause_or_resume_ro Confirm-Before-Write updates FlagPause in real DB
        var pauseDraft = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tạm dừng lệnh sửa chữa ROSEED-001" });
        Assert.Equal(HttpStatusCode.OK, pauseDraft.StatusCode);
        var pauseActionId = (await pauseDraft.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("pendingAction").GetProperty("actionId").GetString()!;
        var pauseConfirm = await host.Client.PostAsync($"/api/v1/copilot/confirm/{pauseActionId}", null);
        Assert.Equal(HttpStatusCode.OK, pauseConfirm.StatusCode);

        using (var s4 = host.App.Services.CreateScope())
        {
            var roSeed = await s4.ServiceProvider.GetRequiredService<AppDbContext>().ROs.AsNoTracking().FirstAsync(r => r.Code == "ROSEED-001");
            Assert.Equal("1", roSeed.FlagPause);
        }
    }
}
