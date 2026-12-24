using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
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
            builder.Services.AddDataProtection();
            builder.Services.AddHttpContextAccessor();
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

            // Thay cho token MiniSSO đã kiểm chữ ký và bước chọn tổ chức của Program.cs.
            app.Use(async (http, next) =>
            {
                if (Uri.UnescapeDataString(http.Request.Headers["X-Test-User"].ToString()).Split('|') is [var name, var role, var dealer])
                    http.User = new ClaimsPrincipal(new ClaimsIdentity([new("sub", name), new("name", name), new("role", role), new("dealerCode", dealer)], "test"));
                if (http.Request.Headers["X-Api-Key"].FirstOrDefault() is { } key)
                    http.RequestServices.GetRequiredService<ITenantContext>().OrgId = await http.RequestServices.GetRequiredService<AppDbContext>().Orgs.Where(o => o.ApiKey == key).Select(o => o.Id).FirstAsync();
                await next(http);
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

    private static void SignIn(PlatformTestHost host, string user, string role, string dealer = "VNN054", string? orgKey = null)
    {
        host.Client.DefaultRequestHeaders.Remove("X-Test-User");
        host.Client.DefaultRequestHeaders.Remove("X-Api-Key");
        host.Client.DefaultRequestHeaders.Add("X-Test-User", Uri.EscapeDataString($"{user}|{role}|{dealer}"));
        if (orgKey != null) host.Client.DefaultRequestHeaders.Add("X-Api-Key", orgKey);
    }

    private static async Task<(HttpStatusCode code, JsonElement body)> SendAsync(PlatformTestHost host, string path, object? body = null)
    {
        var res = await host.Client.PostAsJsonAsync("/api/v1/copilot/" + path, body ?? new { });
        return (res.StatusCode, await res.Content.ReadFromJsonAsync<JsonElement>());
    }

    private static async Task<(HttpStatusCode code, JsonElement body)> ChatAndConfirmAsync(PlatformTestHost host, string message)
    {
        var (_, draft) = await SendAsync(host, "chat", new { message });
        return await SendAsync(host, "confirm/" + draft.GetProperty("pendingAction").GetProperty("actionId").GetString());
    }

    [Fact]
    public async Task Copilot_khach_va_cookie_tu_khai_deu_401()
    {
        await using var host = await PlatformTestHost.CreateAsync();
        // Cookie của bản cũ, ký đúng bằng khóa của máy chủ, không còn được nhận.
        var old = host.App.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("MiniService.CopilotSession.v1")
            .Protect(JsonSerializer.Serialize(new { UserName = "giam-doc", Email = "giam-doc@vinacore.vn", DealerCode = "VNN054", Role = "dealer", Exp = DateTimeOffset.UtcNow.AddHours(12).ToUnixTimeSeconds() }));
        host.Client.DefaultRequestHeaders.Add("Cookie", "msv_session=" + old);
        host.Client.DefaultRequestHeaders.Add("X-Tenant-Id", TenantContext.DefaultOrgId.ToString());

        foreach (var path in new[] { "chat", "confirm/ABC", "cancel/ABC" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(host, path, new { message = "Tra cứu RO danh sách hiện có", role = "Admin" })).code);
        foreach (var path in new[] { "history", "audit", "apis" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await host.Client.GetAsync("/api/v1/copilot/" + path)).StatusCode);
        Assert.False((await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/copilot/meta")).GetProperty("authenticated").GetBoolean());
    }

    [Fact]
    public async Task Copilot_hai_to_chuc_khong_thay_va_khong_ghi_du_lieu_cua_nhau()
    {
        await using var host = await PlatformTestHost.CreateAsync();
        const string keyB = "svc_test_org_b";
        using (var s = host.App.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Orgs.Add(new Org { Name = "Tổ chức B", ApiKey = keyB });
            await db.SaveChangesAsync();
        }
        async Task<int> CountAsync()
        {
            using var s = host.App.Services.CreateScope();
            return await s.ServiceProvider.GetRequiredService<AppDbContext>().ROs.IgnoreQueryFilters().CountAsync();
        }
        var before = await CountAsync();

        SignIn(host, "quan-tri", "Admin");
        var (_, seenByA) = await SendAsync(host, "chat", new { message = "Tra cứu RO danh sách hiện có" });
        Assert.Contains("ROSEED-001", seenByA.ToString());
        var (_, draftA) = await SendAsync(host, "chat", new { message = "Lập nháp RO mới cho xe 51G-678.90" });
        var actionA = draftA.GetProperty("pendingAction").GetProperty("actionId").GetString();

        // Cùng một người, chuyển sang tổ chức B.
        SignIn(host, "quan-tri", "Admin", orgKey: keyB);
        var (_, ros) = await SendAsync(host, "chat", new { message = "Tra cứu RO danh sách hiện có" });
        Assert.Equal("search_ro_by_plate_vin", ros.GetProperty("toolExecuted").GetString());
        Assert.DoesNotContain("ROSEED", ros.ToString());
        var (_, stock) = await SendAsync(host, "chat", new { message = "Kiểm tra tồn kho phụ tùng" });
        Assert.Equal("check_parts_stock_balance", stock.GetProperty("toolExecuted").GetString());
        Assert.Equal(JsonValueKind.Null, stock.GetProperty("table").ValueKind);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(host, "confirm/" + actionA)).code);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await ChatAndConfirmAsync(host, "Lập nháp RO mới cho xe 51G-678.90")).code);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await ChatAndConfirmAsync(host, "Tạm dừng lệnh sửa chữa ROSEED-001")).code);
        Assert.Equal(before, await CountAsync());
    }

    [Fact]
    public async Task Copilot_ghi_theo_vai_va_dai_ly_nhu_API_thuong()
    {
        await using var host = await PlatformTestHost.CreateAsync();
        string? foreign;
        using (var s = host.App.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            var ro = await db.ROs.FirstAsync(r => r.Code == "ROSEED-001");
            ro.DealerCode = "VNN054"; ro.FlagPause = "0";
            foreign = ro.Code;
            await db.SaveChangesAsync();
        }
        async Task<string?> FlagAsync()
        {
            using var s = host.App.Services.CreateScope();
            return (await s.ServiceProvider.GetRequiredService<AppDbContext>().ROs.AsNoTracking().FirstAsync(r => r.Code == foreign)).FlagPause;
        }

        SignIn(host, "tu-dang-ky", "User", "VinaCore");
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(host, "chat", new { message = "Tạm dừng lệnh sửa chữa ROSEED-001" })).code);

        SignIn(host, "dai-ly-khac", "Dealer", "VNN001");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await ChatAndConfirmAsync(host, "Tạm dừng lệnh sửa chữa ROSEED-001")).code);
        Assert.Equal("0", await FlagAsync());

        SignIn(host, "dai-ly", "Dealer");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await ChatAndConfirmAsync(host, "Tạm dừng RO")).code);   // không nêu số lệnh thì không đoán
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await ChatAndConfirmAsync(host, "Lập nháp RO mới")).code);
        Assert.Equal(HttpStatusCode.OK, (await ChatAndConfirmAsync(host, "Tạm dừng lệnh sửa chữa ROSEED-001")).code);
        Assert.Equal("1", await FlagAsync());
    }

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
        SignIn(host, "cvdv-nam", "Cố vấn dịch vụ");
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
        SignIn(host, "ktv-hung", "KTV");
        var ktvBlocked = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Lập nháp RO mới cho xe 51G-678.90" });
        Assert.Equal(HttpStatusCode.Forbidden, ktvBlocked.StatusCode);

        // 4. Service Advisor: create_ro_draft stages PendingAction without DB insert, then Confirm executes real DB insert!
        SignIn(host, "cvdv-nam", "Cố vấn dịch vụ");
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
