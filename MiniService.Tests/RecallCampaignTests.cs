using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MiniService.Data;
using MiniService.Endpoints;
using MiniService.Models;
using Xunit;

namespace MiniService.Tests;

public class RecallCampaignTests
{
    private sealed class RecallTestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public RecallTestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            System.Text.Encodings.Web.UrlEncoder encoder)
            : base(options, logger, encoder) { }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "advisor-01"),
                new Claim(ClaimTypes.Name, "Cố vấn Nguyễn Văn An"),
                new Claim("name", "Cố vấn Nguyễn Văn An"),
                new Claim("DealerCode", "VNN054"),
                new Claim(ClaimTypes.Role, "ServiceAdvisor"),
                new Claim("role", "ServiceAdvisor")
            };
            // Chỉ Hãng được lập chiến dịch: yêu cầu có header này chạy bằng tài khoản Hãng.
            if (Request.Headers.ContainsKey("X-Test-Hq"))
                claims = [new Claim(ClaimTypes.Name, "Hãng"), new Claim("name", "Hãng"), new Claim("role", "Manager")];
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "Test")));
        }
    }

    private static async Task<(WebApplication app, SqliteConnection cn, HttpClient client)> CreateTestServerAsync()
    {
        var cn = new SqliteConnection("DataSource=:memory:");
        await cn.OpenAsync();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(cn));
        builder.Services.AddScoped<ITenantContext, TenantContext>();
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, RecallTestAuthHandler>("Test", _ => { });
        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapRecallCampaignEndpoints();
        await app.StartAsync();
        using (var scope = app.Services.CreateScope())
        {
            // Khóa và hoàn thành triệu hồi đòi lệnh sửa chữa có thật, đúng số khung.
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();
            var cus = new Customer { Code = "K1", Name = "Khách", DealerCode = "VNN054" };
            foreach (var (no, vin) in new[] { ("RO-2026-0412", "RLUAB81C8RN001421"), ("RO-AUTO-99", "RLUTEST2026000001") })
                db.ROs.Add(new RepairOrder
                {
                    Code = no, FrameNo = vin, DealerCode = "VNN054", Status = ROStatus.InGarage, Customer = cus,
                    Car = new Car { Plate = no, Vin = vin, Model = "Tucson", Customer = cus, DealerCode = "VNN054" }
                });
            await db.SaveChangesAsync();
        }

        var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        return (app, cn, client);
    }

    [Fact]
    public async Task RecallCampaigns_SeedsAtLeast6CampaignsAnd14Vins_AndComputesSummaryKpis()
    {
        var (app, cn, client) = await CreateTestServerAsync();
        try
        {
            var summaryResp = await client.GetAsync("/api/v1/recalls/summary");
            Assert.Equal(HttpStatusCode.OK, summaryResp.StatusCode);
            using var sumDoc = JsonDocument.Parse(await summaryResp.Content.ReadAsStringAsync());
            var root = sumDoc.RootElement;
            Assert.True(root.GetProperty("ok").GetBoolean());
            Assert.True(root.GetProperty("openCampaigns").GetInt32() >= 6);
            Assert.True(root.GetProperty("totalAffectedVins").GetInt32() >= 14);
            Assert.True(root.GetProperty("lockedOnRoVins").GetInt32() >= 1);
            Assert.True(root.GetProperty("reportedToVrVins").GetInt32() >= 1);
            Assert.Contains("25/2019", root.GetProperty("regulationRef").GetString());

            var campResp = await client.GetAsync("/api/v1/recalls/campaigns");
            Assert.Equal(HttpStatusCode.OK, campResp.StatusCode);
            using var campDoc = JsonDocument.Parse(await campResp.Content.ReadAsStringAsync());
            var camps = campDoc.RootElement.GetProperty("items");
            Assert.True(camps.GetArrayLength() >= 6);

            var vinsResp = await client.GetAsync("/api/v1/recalls/vins");
            Assert.Equal(HttpStatusCode.OK, vinsResp.StatusCode);
            using var vinsDoc = JsonDocument.Parse(await vinsResp.Content.ReadAsStringAsync());
            Assert.True(vinsDoc.RootElement.GetProperty("items").GetArrayLength() >= 14);
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await cn.DisposeAsync();
        }
    }

    [Fact]
    public async Task RecallCheckVin_DetectsMandatorySafetyLock_AndUnlocksOnComplete_AndBatchReportsVr()
    {
        var (app, cn, client) = await CreateTestServerAsync();
        try
        {
            // 1. Check critical open VIN -> mustLockRo = true
            var checkResp = await client.GetAsync("/api/v1/recalls/check-vin/RLUAB81C8RN001421");
            Assert.Equal(HttpStatusCode.OK, checkResp.StatusCode);
            using var checkDoc = JsonDocument.Parse(await checkResp.Content.ReadAsStringAsync());
            Assert.True(checkDoc.RootElement.GetProperty("found").GetBoolean());
            Assert.True(checkDoc.RootElement.GetProperty("mustLockRo").GetBoolean());
            var firstAlert = checkDoc.RootElement.GetProperty("alerts")[0];
            var alertId = firstAlert.GetProperty("id").GetInt32();
            Assert.Equal("LockedOnRo", firstAlert.GetProperty("status").GetString());
            Assert.True(firstAlert.GetProperty("isRoLocked").GetBoolean());

            // 2. Check unknown VIN -> mustLockRo = false
            var cleanResp = await client.GetAsync("/api/v1/recalls/check-vin/VIN-SAFE-999999999");
            Assert.Equal(HttpStatusCode.OK, cleanResp.StatusCode);
            using var cleanDoc = JsonDocument.Parse(await cleanResp.Content.ReadAsStringAsync());
            Assert.False(cleanDoc.RootElement.GetProperty("found").GetBoolean());
            Assert.False(cleanDoc.RootElement.GetProperty("mustLockRo").GetBoolean());

            // 3. Complete recall on RO -> unlocks RO + writes before/after audit diff
            var completeResp = await client.PostAsJsonAsync($"/api/v1/recalls/vins/{alertId}/complete", new
            {
                roNo = "RO-2026-0412",
                technicianName = "KTV Trần Quốc Bảo",
                remedyNotes = "Đã cập nhật firmware ABS v4.12 đạt chuẩn KCS."
            });
            Assert.Equal(HttpStatusCode.OK, completeResp.StatusCode);
            using var compDoc = JsonDocument.Parse(await completeResp.Content.ReadAsStringAsync());
            var item = compDoc.RootElement.GetProperty("item");
            Assert.Equal("Completed", item.GetProperty("status").GetString());
            Assert.False(item.GetProperty("isRoLocked").GetBoolean());
            var diff = compDoc.RootElement.GetProperty("diff");
            Assert.Equal("LockedOnRo", diff.GetProperty("before").GetProperty("status").GetString());
            Assert.True(diff.GetProperty("before").GetProperty("isRoLocked").GetBoolean());
            Assert.Equal("Completed", diff.GetProperty("after").GetProperty("status").GetString());
            Assert.False(diff.GetProperty("after").GetProperty("isRoLocked").GetBoolean());

            // 4. Re-check VIN -> mustLockRo is now false
            var recheckResp = await client.GetAsync("/api/v1/recalls/check-vin/RLUAB81C8RN001421");
            using var recheckDoc = JsonDocument.Parse(await recheckResp.Content.ReadAsStringAsync());
            Assert.False(recheckDoc.RootElement.GetProperty("mustLockRo").GetBoolean());

            // 5. Batch report to Cục Đăng kiểm VN (TT 25/2019/TT-BGTVT)
            var batchResp = await client.PostAsJsonAsync("/api/v1/recalls/vins/batch-report-vr", new
            {
                ids = new[] { alertId },
                reportBatchNo = "VR-TT25-2026-TEST01"
            });
            Assert.Equal(HttpStatusCode.OK, batchResp.StatusCode);
            using var batchDoc = JsonDocument.Parse(await batchResp.Content.ReadAsStringAsync());
            Assert.Equal(1, batchDoc.RootElement.GetProperty("reportedCount").GetInt32());
            Assert.Equal("VR-TT25-2026-TEST01", batchDoc.RootElement.GetProperty("batchNo").GetString());
            Assert.Equal("ReportedToVr", batchDoc.RootElement.GetProperty("items")[0].GetProperty("status").GetString());
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await cn.DisposeAsync();
        }
    }

    [Fact]
    public async Task Trieu_hoi_khong_bia_so_lenh_khong_ghi_khi_tra_cuu_va_khong_cho_dai_ly_lap_chien_dich()
    {
        var (app, cn, client) = await CreateTestServerAsync();
        try
        {
            async Task<JsonElement> Vin(string vin) =>
                (await client.GetFromJsonAsync<JsonElement>($"/api/v1/recalls/check-vin/{vin}")).GetProperty("alerts")[0];

            // Đại lý không lập được chiến dịch; Hãng nhập số khung sai bị từ chối.
            var body = new { campaignCode = "RC-X", title = "Thử", initialVins = new[] { "ABC" } };
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/recalls/campaigns", body)).StatusCode);
            using (var hq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/recalls/campaigns") { Content = JsonContent.Create(body) })
            {
                hq.Headers.Add("X-Test-Hq", "1");
                Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(hq)).StatusCode);
            }

            // GET kèm tham số khóa không được đổi dữ liệu.
            const string pending = "RLUHC41C4KN018902";
            await client.GetAsync($"/api/v1/recalls/check-vin/{pending}?autoLockRo=true&roNo=RO-2026-0412");
            var before = await Vin(pending);
            Assert.Equal("PendingAlert", before.GetProperty("status").GetString());

            // Không có lệnh, lệnh không tồn tại, lệnh của xe khác: đều bị từ chối.
            var id = before.GetProperty("id").GetInt32();
            foreach (var roNo in new[] { "", "RO-KHONG-CO", "RO-2026-0412" })
                foreach (var act in new[] { "lock-ro", "complete" })
                    Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/v1/recalls/vins/{id}/{act}", new { roNo, technicianName = "A" })).StatusCode);
            Assert.Equal("PendingAlert", (await Vin(pending)).GetProperty("status").GetString());

            // Hoàn thành lần hai không ghi đè kỹ thuật viên.
            var locked = (await Vin("RLUAB81C8RN001421")).GetProperty("id").GetInt32();
            var url = $"/api/v1/recalls/vins/{locked}/complete";
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(url, new { roNo = "RO-2026-0412", technicianName = "KTV A" })).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(url, new { roNo = "RO-2026-0412", technicianName = "KTV B" })).StatusCode);
            Assert.Equal("KTV A", (await Vin("RLUAB81C8RN001421")).GetProperty("technicianName").GetString());

            // Ghi nhận báo cáo phải có số hồ sơ thật.
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/recalls/vins/batch-report-vr", new { ids = new[] { locked } })).StatusCode);
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await cn.DisposeAsync();
        }
    }

    [Fact]
    public async Task Xe_dang_khoa_trieu_hoi_khong_quyet_toan_khong_giao_duoc()
    {
        var (app, cn, client) = await CreateTestServerAsync();
        try
        {
            await client.GetAsync("/api/v1/recalls/summary");   // tạo bảng và dữ liệu mẫu
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var ro = await db.ROs.Include(r => r.Lines).FirstAsync(r => r.Code == "RO-2026-0412");
            Assert.Contains("RC-2026-ABS01", await MiniService.Services.RecallLock.BlockReasonAsync(db, ro));

            var svc = new MiniService.Services.RoService(db, null!);
            foreach (var (from, to) in new[] { (ROStatus.CheckEnd, ROStatus.Paid), (ROStatus.Paid, ROStatus.Finished) })
            {
                ro.Status = from; await db.SaveChangesAsync();
                var (ok, msg) = await svc.TransitionAsync(ro.Id, to);
                Assert.False(ok); Assert.Contains("triệu hồi", msg);
            }
            var fin = await new MiniService.Services.SerRoCanonicalService(db, svc).UpdateStatusToFinishedAsync(ro.Id, "x");
            Assert.False(fin.Ok);
            ro.Lines.Add(new RepairLine { Type = LineType.Labor, Name = "Công", Quantity = 1, UnitPrice = 100_000 });
            ro.Status = ROStatus.CheckEnd; await db.SaveChangesAsync();
            var settle = await new MiniService.Services.InventoryService(db, Microsoft.Extensions.Logging.Abstractions.NullLogger<MiniService.Services.InventoryService>.Instance, new PonytailReviewFixTests.StubRoService())
                .SettleAsync(ro.Id, PayMethod.Cash, null);
            Assert.False(settle.ok); Assert.Contains("triệu hồi", settle.msg);
            Assert.Empty(await db.SerROHistories.Where(h => h.ROID == ro.Id && (h.Status == "PAID" || h.Status == "FNS")).ToListAsync());   // bị chặn thì không có nhật ký giả
            ro.Status = ROStatus.Paid; await db.SaveChangesAsync();

            var id = (await client.GetFromJsonAsync<JsonElement>("/api/v1/recalls/check-vin/RLUAB81C8RN001421")).GetProperty("alerts")[0].GetProperty("id").GetInt32();
            (await client.PostAsJsonAsync($"/api/v1/recalls/vins/{id}/complete", new { roNo = ro.Code, technicianName = "KTV A" })).EnsureSuccessStatusCode();
            Assert.True((await svc.TransitionAsync(ro.Id, ROStatus.Finished)).ok);
            Assert.Single(await db.SerROHistories.Where(h => h.ROID == ro.Id && h.Status == "FNS").ToListAsync());
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await cn.DisposeAsync();
        }
    }

    [Fact]
    public async Task RecallCampaign_CreateAndFilter_WorksEndToEnd()
    {
        var (app, cn, client) = await CreateTestServerAsync();
        try
        {
            client.DefaultRequestHeaders.Add("X-Test-Hq", "1");
            var createResp = await client.PostAsJsonAsync("/api/v1/recalls/campaigns", new
            {
                campaignCode = "RC-2026-TEST99",
                title = "Kiểm tra cảm biến áp suất dầu phanh",
                severity = "Critical",
                mandatorySafetyLock = true,
                affectedModels = "Tucson 2025",
                remedyAction = "Thay cảm biến áp suất dầu phanh chính hãng",
                standardLaborHours = 1.2,
                partKitCode = "58510-TEST-99",
                initialVins = new[] { "RLUTEST2026000001" }
            });
            Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);

            // Duplicate code returns 409 Conflict
            var dupResp = await client.PostAsJsonAsync("/api/v1/recalls/campaigns", new
            {
                campaignCode = "RC-2026-TEST99",
                title = "Trùng mã"
            });
            Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);

            // Filter VINs by campaignCode & status
            var filteredResp = await client.GetAsync("/api/v1/recalls/vins?campaignCode=RC-2026-TEST99&status=PendingAlert");
            Assert.Equal(HttpStatusCode.OK, filteredResp.StatusCode);
            using var filtDoc = JsonDocument.Parse(await filteredResp.Content.ReadAsStringAsync());
            var items = filtDoc.RootElement.GetProperty("items");
            Assert.Equal(1, items.GetArrayLength());
            Assert.Equal("RLUTEST2026000001", items[0].GetProperty("vin").GetString());

            // Khóa lệnh là thao tác ghi nên đi POST; GET chỉ đọc
            var lockResp = await client.PostAsJsonAsync("/api/v1/recalls/check-vin/RLUTEST2026000001/lock", new { roNo = "RO-AUTO-99" });
            Assert.Equal(HttpStatusCode.OK, lockResp.StatusCode);
            using var lockDoc = JsonDocument.Parse(await lockResp.Content.ReadAsStringAsync());
            Assert.True(lockDoc.RootElement.GetProperty("mustLockRo").GetBoolean());
            Assert.Equal("LockedOnRo", lockDoc.RootElement.GetProperty("alerts")[0].GetProperty("status").GetString());
            Assert.Equal("RO-AUTO-99", lockDoc.RootElement.GetProperty("alerts")[0].GetProperty("roNo").GetString());
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await cn.DisposeAsync();
        }
    }
}
