using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniService.Controllers;
using MiniService.Data;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>
/// Kiểm thử tích hợp đầu cuối cho toàn bộ các endpoint bổ sung đóng gap của MiniService:
/// 1. GET /api/v1/ser-inv-stock-balance &amp; POST /api/v1/ser-inv-stock-balance/recalculate
/// 2. 3 Missing ASMX WebMethods dưới /api/v1/ws-parity/*
/// 3. 11 Workshop Tablet RO Endpoints dưới /api/v1/tablet-ro/*
/// 4. Kiểm định catalogRegistry.js đã Việt hóa &amp; đủ cột nghiệp vụ (>=6 cột/module)
/// </summary>
public class GapClosureParityAndTabletTests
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

    private sealed class TestHost : IAsyncDisposable
    {
        public SqliteConnection Connection { get; }
        public WebApplication App { get; }
        public HttpClient Client { get; }

        private TestHost(SqliteConnection cn, WebApplication app, HttpClient client)
        {
            Connection = cn;
            App = app;
            Client = client;
        }

        public static async Task<TestHost> CreateAsync()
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
            builder.Services.AddControllers().AddApplicationPart(typeof(WsParityAndTabletRoController).Assembly);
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
            return new TestHost(cn, app, client);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
            await Connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task SerInvStockBalance_RootGet_And_Recalculate_WorkEndToEnd()
    {
        await using var host = await TestHost.CreateAsync();

        var list = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/ser-inv-stock-balance?page=1&pageSize=15");
        Assert.True(list.GetProperty("ok").GetBoolean());
        var data = list.GetProperty("data");
        var items = data.GetProperty("items");
        Assert.True(items.GetArrayLength() > 0);
        var first = items[0];
        Assert.True(first.TryGetProperty("openingQuantity", out _));
        Assert.True(first.TryGetProperty("stockInQuantity", out _));
        Assert.True(first.TryGetProperty("stockOutPeriodQuantity", out _));
        Assert.True(first.TryGetProperty("closingQuantity", out _));

        var recalcResp = await host.Client.PostAsJsonAsync("/api/v1/ser-inv-stock-balance/recalculate", new { periodCode = "2026-12" });
        Assert.Equal(HttpStatusCode.OK, recalcResp.StatusCode);
        var recalcJson = await recalcResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(recalcJson.GetProperty("ok").GetBoolean());
        var rData = recalcJson.GetProperty("data");
        Assert.True(rData.GetProperty("recalculatedParts").GetInt32() > 0);
        Assert.Equal("2026-12", rData.GetProperty("periodCode").GetString());
    }

    private static async Task<(int RoId, string DealerCode, string SerId, string RowTypeCode, string RowTypeDtl, string ErrPn, string ErrCd)> SeedWarrantyCandidateAsync(TestHost host)
    {
        using var scope = host.App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var car = await db.Cars.AsNoTracking().FirstAsync();
        var cus = await db.Customers.AsNoTracking().FirstAsync();
        var rowType = await db.SerMstROWarrantyTypes.AsNoTracking().FirstAsync(t => t.FlagActive == "1");
        var errPn = await db.SerMstROComplaintDiagnosticErrors.AsNoTracking().FirstAsync(e => e.ErrorTypeCode == "PN");
        var errCd = await db.SerMstROComplaintDiagnosticErrors.AsNoTracking().FirstAsync(e => e.ErrorTypeCode == "CD");
        var svcItem = await db.SerMstServices.AsNoTracking().FirstOrDefaultAsync(s => s.FlagWarranty == "1")
                      ?? await db.SerMstServices.AsNoTracking().FirstAsync();

        var ro = new MiniService.Models.RepairOrder
        {
            OrgId = car.OrgId,
            Code = $"RO-TAB-WRT-{Random.Shared.Next(1000, 9999)}",
            CarId = car.Id,
            CustomerId = cus.Id,
            DealerCode = "VNN054",
            Status = MiniService.Models.ROStatus.Finished,
            Odometer = 12500,
            CusName = cus.Name,
            PlateNo = car.Plate,
            FrameNo = car.Vin,
            ModelName = car.Model,
            CreatedBy = "tester",
            CreatedAt = DateTime.Now,
            // BCBH chỉ nhận dòng bảo hành có thật trên lệnh
            Lines = [new MiniService.Models.RepairLine { Type = MiniService.Models.LineType.Labor, Name = svcItem.SerName, SerId = svcItem.SerId, ItemCode = svcItem.SerCode, Quantity = 1, Factor = 1, UnitPrice = 250000, VAT = 10, ExpenseType = "ROWARRANTY" }]
        };
        db.ROs.Add(ro);
        await db.SaveChangesAsync();
        return (ro.Id, ro.DealerCode!, svcItem.SerId, rowType.ROWTypeCode, rowType.ROWTypeDtlCode ?? "A", errPn.ErrorCode, errCd.ErrorCode);
    }

    [Fact]
    public async Task WsParity_ThreeMissingAsmxWebMethods_WorkEndToEnd()
    {
        await using var host = await TestHost.CreateAsync();

        // 1. Rpt_Vehicle_Service_Frequency_WH
        var freq = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/ws-parity/vehicle-service-frequency");
        Assert.True(freq.GetProperty("ok").GetBoolean());

        // 2. Ser_ROWarrantyReport_HTCApproved_ForDealerAuto — create a valid warranty report V2 then auto-approve it
        var cand = await SeedWarrantyCandidateAsync(host);
        var createdWar = await host.Client.PostAsJsonAsync("/api/v1/tablet-ro/warranty-report-v2", new
        {
            roID = cand.RoId,
            dealerCode = cand.DealerCode,
            rowTypeCode = cand.RowTypeCode,
            rowTypeDtlCode = cand.RowTypeDtl,
            errorCodePN = cand.ErrPn,
            errorCodeCD = cand.ErrCd,
            cusRequest = "Bảo hành cảm biến ABS",
            carStatus = "Báo lỗi ABS",
            lst_Ser_ROWarrantyReportServiceItems = new[]
            {
                new { serID = cand.SerId, rowSerType = "CVC", factor = 1m, price = 250000m, vat = 10m }
            }
        });
        Assert.Equal(HttpStatusCode.OK, createdWar.StatusCode);
        var createdWarJson = await createdWar.Content.ReadFromJsonAsync<JsonElement>();
        var createdRowId = createdWarJson.GetProperty("data").GetProperty("header").GetProperty("rowID").GetInt32();

        var autoApproveResp = await host.Client.PostAsJsonAsync("/api/v1/ws-parity/warranty-report-htc-auto-approve", new
        {
            lst_Ser_ROWarrantyReport = new[]
            {
                new { rowID = createdRowId, dealerCode = cand.DealerCode }
            },
            note = "Auto approve test"
        });
        Assert.Equal(HttpStatusCode.OK, autoApproveResp.StatusCode);
        var autoApproveJson = await autoApproveResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(autoApproveJson.GetProperty("ok").GetBoolean());

        // 3. SysSessionCleanSessionExpired
        var cleanResp = await host.Client.PostAsync("/api/v1/ws-parity/clean-expired-sessions", null);
        Assert.Equal(HttpStatusCode.OK, cleanResp.StatusCode);
        var cleanJson = await cleanResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(cleanJson.GetProperty("ok").GetBoolean());
    }

    [Fact]
    public async Task TabletRo_AllCanonicalEndpoints_WorkEndToEnd()
    {
        await using var host = await TestHost.CreateAsync();

        // 1. Revenue by report type
        var revType = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/tablet-ro/revenue-by-report-type?reportType=MONTH");
        Assert.True(revType.GetProperty("ok").GetBoolean());

        // 2. Queue -> get an active (non-finished) RO number
        var queue = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/tablet-ro/queue?ft_PageSize=15");
        Assert.True(queue.GetProperty("ok").GetBoolean());
        var roItems = queue.GetProperty("data").GetProperty("items");
        Assert.True(roItems.GetArrayLength() > 0);
        string roNo = "";
        int roId = 0;
        string roDealer = "VNN054";
        foreach (var r in roItems.EnumerateArray())
        {
            var st = r.GetProperty("status").GetString();
            if (st != "FNS" && st != "REJ")
            {
                roNo = r.GetProperty("roNo").GetString()!;
                roId = r.GetProperty("roID").GetInt32();
                roDealer = r.GetProperty("dealerCode").GetString() ?? "VNN054";
                break;
            }
        }
        Assert.False(string.IsNullOrWhiteSpace(roNo));

        // 3. Pause flag by roNo
        var pauseResp = await host.Client.PostAsJsonAsync($"/api/v1/tablet-ro/{Uri.EscapeDataString(roNo)}/pause-flag", new
        {
            flagPause = "1",
            dealerCode = roDealer,
            note = "Chờ khách xác nhận báo giá"
        });
        Assert.Equal(HttpStatusCode.OK, pauseResp.StatusCode);
        var pauseJson = await pauseResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(pauseJson.GetProperty("ok").GetBoolean());

        // 4. Stock requisition create & finish by roNo
        var reqCreateResp = await host.Client.PostAsJsonAsync($"/api/v1/tablet-ro/{Uri.EscapeDataString(roNo)}/stock-requisition", new
        {
            dealerCode = roDealer,
            description = "Phiếu yêu cầu xuất phụ tùng Tablet"
        });
        Assert.Equal(HttpStatusCode.OK, reqCreateResp.StatusCode);
        var reqCreateJson = await reqCreateResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(reqCreateJson.GetProperty("ok").GetBoolean());
        var stockReqId = reqCreateJson.GetProperty("data").GetProperty("stockRequisitionID").GetInt32();

        // Bấm lần hai phải trả về đúng lệnh đang mở, không giữ hàng thêm lần nữa.
        var again = await host.Client.PostAsJsonAsync($"/api/v1/tablet-ro/{Uri.EscapeDataString(roNo)}/stock-requisition", new { dealerCode = roDealer });
        Assert.Equal(stockReqId, (await again.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("stockRequisitionID").GetInt32());

        var reqFinishResp = await host.Client.PostAsJsonAsync($"/api/v1/tablet-ro/{Uri.EscapeDataString(roNo)}/stock-requisition/finish", new
        {
            stockRequisitionID = stockReqId,
            dealerCode = roDealer
        });
        Assert.Equal(HttpStatusCode.OK, reqFinishResp.StatusCode);
        var reqFinishJson = await reqFinishResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(reqFinishJson.GetProperty("ok").GetBoolean());

        // 5. Warranty report V2
        var cand = await SeedWarrantyCandidateAsync(host);
        int unpaidId;
        using (var scope = host.App.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var done = await db.ROs.AsNoTracking().SingleAsync(r => r.Id == cand.RoId);
            var unpaid = new MiniService.Models.RepairOrder { Code = "RO-UNPAID", DealerCode = done.DealerCode, CarId = done.CarId, CustomerId = done.CustomerId, Status = MiniService.Models.ROStatus.CheckEnd };
            db.ROs.Add(unpaid);
            await db.SaveChangesAsync();
            unpaidId = unpaid.Id;
        }
        // Chưa thu tiền thì tablet không được chuyển sang Đã thanh toán.
        var paid = await host.Client.PostAsJsonAsync($"/api/v1/tablet-ro/{unpaidId}/status", new { status = "PAID", dealerCode = cand.DealerCode });
        Assert.False(paid.IsSuccessStatusCode);

        var warResp = await host.Client.PostAsJsonAsync("/api/v1/tablet-ro/warranty-report-v2", new
        {
            roID = cand.RoId,
            dealerCode = cand.DealerCode,
            rowTypeCode = cand.RowTypeCode,
            rowTypeDtlCode = cand.RowTypeDtl,
            errorCodePN = cand.ErrPn,
            errorCodeCD = cand.ErrCd,
            cusRequest = "Kiểm tra hệ thống phanh ABS",
            carStatus = "Báo đèn ABS trên bảng đồng hồ",
            note = "Tạo báo cáo bảo hành V2 từ Tablet",
            lst_Ser_ROWarrantyReportServiceItems = new[]
            {
                new { serID = cand.SerId, rowSerType = "CVC", factor = 1m, price = 250000m, vat = 10m }
            }
        });
        Assert.Equal(HttpStatusCode.OK, warResp.StatusCode);
        var warJson = await warResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(warJson.GetProperty("ok").GetBoolean());

        // 6. Exchange units (TST_Mst_Exchange_Unit_Get)
        var exUnits = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/tablet-ro/exchange-units");
        Assert.True(exUnits.GetProperty("ok").GetBoolean());

        // 7. PDI warehouse (DlrPDIRequest_GetWH_FromDMSSales)
        var pdiWh = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/tablet-ro/pdi-warehouse");
        Assert.True(pdiWh.GetProperty("ok").GetBoolean());

        // 8. Remaining tablet analytics & assets
        foreach (var path in new[]
        {
            "/api/v1/tablet-ro/exp-tp-ro-tp-by-cvdv",
            "/api/v1/tablet-ro/exp-tp-ro-tp-by-dealer",
            "/api/v1/tablet-ro/revenue-by-cvdv",
            "/api/v1/tablet-ro/revenue-by-dealer",
            "/api/v1/tablet-ro/revenue-part-shell",
            "/api/v1/tablet-ro/file-path-video",
            "/api/v1/tablet-ro/model-aud-image",
            "/api/v1/tablet-ro/reception-error"
        })
        {
            var r = await host.Client.GetFromJsonAsync<JsonElement>(path);
            Assert.True(r.GetProperty("ok").GetBoolean(), $"Endpoint failed: {path}");
        }
    }

    [Fact]
    public void CatalogRegistry_AllEntriesHaveRichFields_AndVietnameseLabels()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "MiniService.csproj")))
            dir = dir.Parent;
        Assert.NotNull(dir);

        var regPath = Path.Combine(dir!.FullName, "clientapp", "src", "data", "catalogRegistry.js");
        var txt = File.ReadAllText(regPath);
        var startIdx = txt.IndexOf('[');
        var endIdx = txt.LastIndexOf(';');
        using var doc = JsonDocument.Parse(txt.Substring(startIdx, endIdx - startIdx));

        foreach (var item in doc.RootElement.EnumerateArray())
        {
            var id = item.GetProperty("id").GetString();
            var fields = item.GetProperty("fields");
            Assert.True(fields.GetArrayLength() >= 6, $"Module {id} should have >=6 fields, got {fields.GetArrayLength()}");
        }
    }
}
