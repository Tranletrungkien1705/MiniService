using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MiniService.Controllers;
using MiniService.Data;
using MiniService.Endpoints;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

public class DomainWorkflowE2ETests
{
    private sealed class HeaderTestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "Test";
        public const string HeaderName = "X-Test-Auth";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(HeaderName, out var val) || val != "1")
                return Task.FromResult(AuthenticateResult.NoResult());

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "e2e-advisor"),
                new Claim(ClaimTypes.Name, "e2e-advisor"),
                new Claim("sub", "e2e-advisor"),
                new Claim("DealerCode", "VNN054"),
                new Claim(ClaimTypes.Role, "Advisor"),
                new Claim(ClaimTypes.Role, "Admin"),
            };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
        }
    }

    private sealed class StubIntegrationService : IIntegrationService
    {
        public Task<EInvoiceResult> PushEInvoiceAsync(RepairOrder ro)
            => Task.FromResult(new EInvoiceResult(true, "Issued", "TCT-E2E-001", null));

        public Task NotifyCustomerAsync(RepairOrder ro) => Task.CompletedTask;

        public Task<VehicleStatus> LookupVehicleAsync(string? plate, string? vin)
            => Task.FromResult(new VehicleStatus(false, false, null, null, null, false, false, null, null, null));

        public Task<ClaimResult> FileInsuranceClaimAsync(string? plate, decimal amount, string? description)
            => Task.FromResult(new ClaimResult(true, "CLM-E2E-001", "Submitted", null));

        public Task<string?> EarnLoyaltyAsync(string? phone, string? name, decimal amount, string? refNo)
            => Task.FromResult<string?>("LOY-E2E-100");
    }

    private sealed class E2EHost : IAsyncDisposable
    {
        public SqliteConnection Connection { get; }
        public WebApplication App { get; }
        public Uri BaseAddress { get; }

        private E2EHost(SqliteConnection connection, WebApplication app, Uri baseAddress)
        {
            Connection = connection;
            App = app;
            BaseAddress = baseAddress;
        }

        public HttpClient CreateGuestClient() => new() { BaseAddress = BaseAddress };

        public HttpClient CreateAuthenticatedClient()
        {
            var c = new HttpClient { BaseAddress = BaseAddress };
            c.DefaultRequestHeaders.Add(HeaderTestAuthHandler.HeaderName, "1");
            return c;
        }

        public static async Task<E2EHost> CreateAsync()
        {
            var cn = new SqliteConnection("DataSource=:memory:");
            await cn.OpenAsync();

            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(cn));
            builder.Services.AddScoped<ITenantContext, TenantContext>();
            builder.Services.AddSingleton<ICache, RedisCache>();
            builder.Services.AddScoped<IIntegrationService, StubIntegrationService>();
            builder.Services.AddScoped<IRoService, RoService>();
            builder.Services.AddScoped<IInventoryService, InventoryService>();
            builder.Services.AddScoped<ISerAppService, SerAppService>();
            builder.Services.AddScoped<IServiceExportService, ServiceExportService>();

            builder.Services.AddAuthentication(HeaderTestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, HeaderTestAuthHandler>(HeaderTestAuthHandler.SchemeName, _ => { });

            var lockedPolicy = new AuthorizationPolicyBuilder()
                .RequireAssertion(ctx => ctx.User.Identity?.IsAuthenticated == true)
                .Build();
            builder.Services.AddAuthorization(o => o.FallbackPolicy = lockedPolicy);
            builder.Services.AddControllers(o => o.Filters.Add(new AuthorizeFilter(lockedPolicy)))
                .AddApplicationPart(typeof(ApiV1Controller).Assembly);

            var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            app.MapExportEndpoints();
            await app.StartAsync();

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await Seeder.SeedAsync(db);
            }

            return new E2EHost(cn, app, new Uri(app.Urls.First()));
        }

        public async ValueTask DisposeAsync()
        {
            await App.DisposeAsync();
            await Connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task EndToEnd_AppointmentToRO_PartsIssue_QcPass_SettlementInvoice_Export_And_Guest401()
    {
        await using var host = await E2EHost.CreateAsync();

        // 0. Guest 401 checks on protected endpoints
        using (var guest = host.CreateGuestClient())
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/v1/ros")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await guest.PostAsJsonAsync("/api/v1/ser-app/create", new { })).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await guest.PostAsJsonAsync("/api/v1/inventory/settle", new { roId = 1, method = 0 })).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/v1/export/ro.xlsx")).StatusCode);
        }

        using var client = host.CreateAuthenticatedClient();

        // 1. Create Customer & Car
        var cusRes = await client.PostAsJsonAsync("/api/v1/customers", new
        {
            name = "Lê Hoàng Anh E2E",
            phone = "0908123456",
            mobile = "0908123456",
            address = "100 Nguyễn Trãi, Hà Nội",
            dealerCode = "VNN054"
        });
        Assert.Equal(HttpStatusCode.OK, cusRes.StatusCode);
        var cusId = (await cusRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var carRes = await client.PostAsJsonAsync("/api/v1/cars", new
        {
            plate = "30K-889.99",
            vin = "KMH81E2ESVC0001",
            model = "Hyundai Santa Fe 2024",
            year = 2024,
            color = "WHT",
            currentKm = 18500,
            customerId = cusId,
            dealerCode = "VNN054"
        });
        Assert.Equal(HttpStatusCode.OK, carRes.StatusCode);
        var carId = (await carRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        // 2. Service Appointment -> Confirm
        var apptDate = DateTime.Today.AddDays(5).ToString("yyyy-MM-dd");
        var appRes = await client.PostAsJsonAsync("/api/v1/ser-app/create", new
        {
            ser_App = new
            {
                dealerCode = "VNN054",
                cusID = cusId,
                carID = carId,
                cavityID = "K02",
                appTypeCode = "BDD",
                appDateTimeFrom = apptDate,
                appTimeFrom = "09:00",
                appDateTime = apptDate,
                appTime = "11:00",
                cusRequest = "Bảo dưỡng định kỳ 20.000km E2E"
            }
        });
        Assert.Equal(HttpStatusCode.OK, appRes.StatusCode);
        var appJson = await appRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(appJson.GetProperty("ok").GetBoolean());
        var appId = appJson.GetProperty("data").GetProperty("appId").GetInt32();

        var confirmRes = await client.PostAsync($"/api/v1/ser-app/{appId}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, confirmRes.StatusCode);

        // 3. Create Repair Order RO -> Add Labor & Part Lines -> InGarage
        var roRes = await client.PostAsJsonAsync("/api/v1/ros", new
        {
            carId,
            odometer = 18500,
            intakeNote = "Tiếp nhận từ lịch hẹn E2E",
            technician = "KTV Minh",
            customerRequest = "Thay dầu + lọc nhớt",
            serviceAdvisor = "CVDV Lan"
        });
        Assert.Equal(HttpStatusCode.OK, roRes.StatusCode);
        var roId = (await roRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var laborRes = await client.PostAsJsonAsync($"/api/v1/ros/{roId}/lines", new
        {
            type = 0, // LineType.Labor
            name = "Công bảo dưỡng 20.000km",
            quantity = 1m,
            unitPrice = 600_000m
        });
        Assert.Equal(HttpStatusCode.OK, laborRes.StatusCode);

        var partLineRes = await client.PostAsJsonAsync($"/api/v1/ros/{roId}/lines", new
        {
            type = 1, // LineType.Part
            name = "Lọc nhớt chính hãng",
            quantity = 1m,
            unitPrice = 250_000m
        });
        Assert.Equal(HttpStatusCode.OK, partLineRes.StatusCode);

        // Created(0) -> Printed(1) -> HasRO(4) -> InGarage(5)
        foreach (var status in new[] { 1, 4, 5 })
        {
            var tr = await client.PostAsJsonAsync($"/api/v1/ros/{roId}/transition", new { to = status });
            Assert.Equal(HttpStatusCode.OK, tr.StatusCode);
        }

        // 4. Parts Issue from Inventory
        var createPartRes = await client.PostAsJsonAsync("/api/v1/inventory/parts", new
        {
            code = "PT-E2E-001",
            name = "Lọc nhớt E2E",
            unit = "cái",
            price = 250_000m,
            cost = 180_000m,
            onHand = 10,
            minStock = 2,
            dealerCode = "VNN054",
            isActive = "1"
        });
        Assert.Equal(HttpStatusCode.OK, createPartRes.StatusCode);
        var partId = (await createPartRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var issueRes = await client.PostAsJsonAsync("/api/v1/inventory/issue", new
        {
            partId,
            qty = 2,
            roId,
            reason = "Xuất phụ tùng cho RO E2E"
        });
        Assert.Equal(HttpStatusCode.OK, issueRes.StatusCode);

        var stockoutsRes = await client.GetAsync($"/api/v1/inventory/stockouts?roId={roId}");
        Assert.Equal(HttpStatusCode.OK, stockoutsRes.StatusCode);
        var stockoutsJson = await stockoutsRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(stockoutsJson.GetArrayLength() >= 1);

        // 5. QC Pass: InGarage(5) -> Repaired(6) -> CheckEnd(7)
        foreach (var status in new[] { 6, 7 })
        {
            var tr = await client.PostAsJsonAsync($"/api/v1/ros/{roId}/transition", new { to = status });
            Assert.Equal(HttpStatusCode.OK, tr.StatusCode);
        }
        var qcDetail = await client.GetFromJsonAsync<JsonElement>($"/api/v1/ros/{roId}");
        Assert.Equal("CEND", qcDetail.GetProperty("statusCode").GetString());

        // 6. Settlement & E-Invoice -> Finished(9)
        var settleRes = await client.PostAsJsonAsync("/api/v1/inventory/settle", new
        {
            roId,
            method = 0, // PayMethod.Cash
            note = "Quyết toán E2E"
        });
        Assert.Equal(HttpStatusCode.OK, settleRes.StatusCode);
        var settleJson = await settleRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(settleJson.GetProperty("ok").GetBoolean());
        Assert.True(settleJson.GetProperty("total").GetDecimal() > 0);

        Assert.Contains("TCT-E2E-001", settleJson.GetProperty("msg").GetString());   // quyết toán đã phát hành hóa đơn

        var einvRes = await client.PostAsync($"/api/v1/ros/{roId}/einvoice", null);
        Assert.Equal(HttpStatusCode.BadRequest, einvRes.StatusCode);                  // bấm thêm không phát hành lần hai

        var finishRes = await client.PostAsJsonAsync($"/api/v1/ros/{roId}/transition", new { to = 9 });
        Assert.Equal(HttpStatusCode.OK, finishRes.StatusCode);

        var finalDetail = await client.GetFromJsonAsync<JsonElement>($"/api/v1/ros/{roId}");
        Assert.Equal("FNS", finalDetail.GetProperty("statusCode").GetString());
        Assert.Equal("TCT-E2E-001", finalDetail.GetProperty("eInvoice").GetProperty("code").GetString());

        // 7. Exports: RO Excel (.xlsx) & Slip / Service PDF (.pdf)
        var xlsxRes = await client.GetAsync("/api/v1/export/ro.xlsx");
        Assert.Equal(HttpStatusCode.OK, xlsxRes.StatusCode);
        var xlsxBytes = await xlsxRes.Content.ReadAsByteArrayAsync();
        Assert.True(xlsxBytes.Length > 100);
        Assert.Equal((byte)'P', xlsxBytes[0]);
        Assert.Equal((byte)'K', xlsxBytes[1]);
        using (var ms = new MemoryStream(xlsxBytes))
        using (var wb = new XLWorkbook(ms))
        {
            Assert.True(wb.Worksheets.Count >= 1);
        }

        var slipPdfRes = await client.GetAsync($"/api/v1/export/ro/{roId}/slip.pdf");
        Assert.Equal(HttpStatusCode.OK, slipPdfRes.StatusCode);
        var slipPdfBytes = await slipPdfRes.Content.ReadAsByteArrayAsync();
        Assert.True(slipPdfBytes.Length > 100);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(slipPdfBytes, 0, 5));

        var svcPdfRes = await client.GetAsync("/api/v1/export/service.pdf");
        Assert.Equal(HttpStatusCode.OK, svcPdfRes.StatusCode);
        var svcPdfBytes = await svcPdfRes.Content.ReadAsByteArrayAsync();
        Assert.True(svcPdfBytes.Length > 100);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(svcPdfBytes, 0, 5));
    }
}
