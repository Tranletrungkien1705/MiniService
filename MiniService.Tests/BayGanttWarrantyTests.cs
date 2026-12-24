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

public class BayGanttWarrantyTests
{
    private sealed class BayWarrantyTestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public BayWarrantyTestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            System.Text.Encodings.Web.UrlEncoder encoder)
            : base(options, logger, encoder) { }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "foreman-01"),
                new Claim(ClaimTypes.Name, "Quản đốc Trần Minh Đức"),
                new Claim("name", "Quản đốc Trần Minh Đức"),
                new Claim("DealerCode", "VNN054"),
                new Claim(ClaimTypes.Role, "WorkshopForeman"),
                new Claim("role", "WorkshopForeman")
            };
            // Chỉ Hãng được thẩm định và duyệt tiền: yêu cầu có header này chạy bằng tài khoản Hãng.
            if (Request.Headers.ContainsKey("X-Test-Hq"))
                claims = [new Claim(ClaimTypes.Name, "Hãng"), new Claim("name", "Hãng"), new Claim("role", "Manager")];
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "Test")));
        }
    }

    private static async Task<(WebApplication app, SqliteConnection cn, HttpClient client)> CreateTestServerAsync(bool withRos = false)
    {
        // Tệp tạm, mỗi yêu cầu một kết nối như khi chạy thật: ca bấm cùng lúc không giẫm nhau trên một kết nối.
        var file = Path.Combine(Path.GetTempPath(), $"baywarranty-{Guid.NewGuid():N}.db");
        var cn = new SqliteConnection($"Data Source={file};Pooling=False");
        cn.Disposed += (_, _) => File.Delete(file);

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(cn.ConnectionString));
        builder.Services.AddScoped<ITenantContext, TenantContext>();
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, BayWarrantyTestAuthHandler>("Test", _ => { });
        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapBayGanttWarrantyEndpoints();
        await app.StartAsync();
        using (var scope = app.Services.CreateScope())
        {
            // Có lệnh thật thì màn hình bỏ dữ liệu mẫu, nên chỉ ca nào cần lệnh mới thêm.
            // Yêu cầu bồi hoàn phải gắn lệnh có thật và không vượt phần bảo hành ghi trên lệnh.
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();
            var cus = new Customer { Code = "K1", Name = "Khách", DealerCode = "VNN054" };
            if (withRos) foreach (var (no, vin, labor, parts) in new[] { ("RO-2026-9001", "RLUAB81C8RN999001", 700_000m, 3_300_000m), ("RO-2026-9002", "RLUAB81C8RN999002", 560_000m, 1_440_000m) })
                db.ROs.Add(new RepairOrder
                {
                    Code = no, FrameNo = vin, DealerCode = "VNN054", Status = ROStatus.CheckEnd, Customer = cus,
                    Car = new Car { Plate = no, Vin = vin, Model = "Tucson", Customer = cus, DealerCode = "VNN054" },
                    Lines =
                    [
                        new RepairLine { Type = LineType.Labor, Name = "Công", UnitPrice = labor, Quantity = 1, Factor = 1, VAT = 0, ExpenseType = "ROWARRANTY" },
                        new RepairLine { Type = LineType.Part, Name = "PT", UnitPrice = parts, Quantity = 1, Factor = 1, VAT = 0, ExpenseType = "ROWARRANTY" },
                        new RepairLine { Type = LineType.Part, Name = "Khách trả", UnitPrice = 9_000_000, Quantity = 1, Factor = 1, VAT = 0 }
                    ]
                });
            await db.SaveChangesAsync();
        }

        var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        return (app, cn, client);
    }

    [Fact]
    public async Task BayWarranty_Seeds10BayJobsAcross6Bays_And8WarrantyClaims_AndComputesSummaryKpis()
    {
        var (app, cn, client) = await CreateTestServerAsync();
        try
        {
            var sumResp = await client.GetAsync("/api/v1/bay-warranty/summary");
            Assert.Equal(HttpStatusCode.OK, sumResp.StatusCode);
            using var sumDoc = JsonDocument.Parse(await sumResp.Content.ReadAsStringAsync());
            var s = sumDoc.RootElement;
            Assert.True(s.GetProperty("ok").GetBoolean());
            Assert.Equal(6, s.GetProperty("totalBays").GetInt32());
            Assert.Equal(10, s.GetProperty("totalBayJobs").GetInt32());
            Assert.Equal(8, s.GetProperty("totalWarrantyClaims").GetInt32());
            Assert.True(s.GetProperty("bayCapacityPct").GetDouble() > 0);
            Assert.True(s.GetProperty("avgFrtEfficiencyPct").GetDouble() > 0);
            Assert.True(s.GetProperty("pendingOemClaimsCount").GetInt32() >= 2);
            Assert.True(s.GetProperty("oemApprovalRatePct").GetDouble() > 0);
            Assert.True(s.GetProperty("totalApprovedVnd").GetDecimal() > 0);

            var baysResp = await client.GetAsync("/api/v1/bay-warranty/bays");
            Assert.Equal(HttpStatusCode.OK, baysResp.StatusCode);
            using var baysDoc = JsonDocument.Parse(await baysResp.Content.ReadAsStringAsync());
            var bayItems = baysDoc.RootElement.GetProperty("items");
            Assert.Equal(10, bayItems.GetArrayLength());
            var distinctBays = bayItems.EnumerateArray().Select(x => x.GetProperty("bayCode").GetString()).Distinct().Count();
            Assert.Equal(6, distinctBays);

            var claimsResp = await client.GetAsync("/api/v1/bay-warranty/warranty-claims");
            Assert.Equal(HttpStatusCode.OK, claimsResp.StatusCode);
            using var claimsDoc = JsonDocument.Parse(await claimsResp.Content.ReadAsStringAsync());
            Assert.Equal(8, claimsDoc.RootElement.GetProperty("items").GetArrayLength());
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await cn.DisposeAsync();
        }
    }

    [Fact]
    public async Task BayClockAction_ClockInPauseComplete_ComputesFrtEfficiencyAndWritesAuditDiff()
    {
        var (app, cn, client) = await CreateTestServerAsync();
        try
        {
            var listResp = await client.GetAsync("/api/v1/bay-warranty/bays?status=Scheduled");
            Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
            using var listDoc = JsonDocument.Parse(await listResp.Content.ReadAsStringAsync());
            var scheduledJob = listDoc.RootElement.GetProperty("items").EnumerateArray().First(x => x.GetProperty("jobCode").GetString() == "BJ-2026-003");
            var jobId = scheduledJob.GetProperty("id").GetInt32();
            Assert.Equal(1.5, scheduledJob.GetProperty("frtHours").GetDouble());

            // 1. Clock-in
            var inResp = await client.PostAsJsonAsync($"/api/v1/bay-warranty/bays/{jobId}/clock-action", new
            {
                action = "clock_in",
                notes = "KTV bắt đầu nhận xe tại khoang 01"
            });
            Assert.Equal(HttpStatusCode.OK, inResp.StatusCode);
            using var inDoc = JsonDocument.Parse(await inResp.Content.ReadAsStringAsync());
            Assert.Equal("ClockedIn", inDoc.RootElement.GetProperty("item").GetProperty("status").GetString());
            Assert.True(inDoc.RootElement.GetProperty("item").GetProperty("actualHours").GetDouble() > 0);

            // 2. Pause with explicit actualHours = 0.75 -> 1.5 / 0.75 * 100 = 200.0%
            var pauseResp = await client.PostAsJsonAsync($"/api/v1/bay-warranty/bays/{jobId}/clock-action", new
            {
                action = "pause",
                actualHours = 0.75,
                notes = "Tạm dừng chờ kho xuất má phanh"
            });
            Assert.Equal(HttpStatusCode.OK, pauseResp.StatusCode);
            using var pauseDoc = JsonDocument.Parse(await pauseResp.Content.ReadAsStringAsync());
            Assert.Equal("Paused", pauseDoc.RootElement.GetProperty("item").GetProperty("status").GetString());
            Assert.Equal(200.0, pauseDoc.RootElement.GetProperty("item").GetProperty("efficiencyPct").GetDouble());

            // 3. Complete with actualHours = 1.25 -> 1.5 / 1.25 * 100 = 120.0%
            var compResp = await client.PostAsJsonAsync($"/api/v1/bay-warranty/bays/{jobId}/clock-action", new
            {
                action = "complete",
                actualHours = 1.25,
                notes = "Hoàn tất thay má phanh & đảo lốp"
            });
            Assert.Equal(HttpStatusCode.OK, compResp.StatusCode);
            using var compDoc = JsonDocument.Parse(await compResp.Content.ReadAsStringAsync());
            var item = compDoc.RootElement.GetProperty("item");
            Assert.Equal("Completed", item.GetProperty("status").GetString());
            Assert.Equal(1.25, item.GetProperty("actualHours").GetDouble());
            Assert.Equal(120.0, item.GetProperty("efficiencyPct").GetDouble());

            var diff = compDoc.RootElement.GetProperty("diff");
            Assert.Equal("Paused", diff.GetProperty("before").GetProperty("status").GetString());
            Assert.Equal("Completed", diff.GetProperty("after").GetProperty("status").GetString());
            Assert.Equal(120.0, diff.GetProperty("after").GetProperty("efficiencyPct").GetDouble());

            // 4. Verify audit endpoint contains all 3 transitions
            var audResp = await client.GetAsync($"/api/v1/bay-warranty/audit?entityType=BayJob&entityId={jobId}");
            Assert.Equal(HttpStatusCode.OK, audResp.StatusCode);
            using var audDoc = JsonDocument.Parse(await audResp.Content.ReadAsStringAsync());
            Assert.True(audDoc.RootElement.GetProperty("items").GetArrayLength() >= 3);
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await cn.DisposeAsync();
        }
    }

    [Fact]
    public async Task WarrantyClaim_BlocksSubmitWhenFailedPartNotReturned_ThenAllowsReturnSubmitApprove_AndWritesAuditDiff()
    {
        var (app, cn, client) = await CreateTestServerAsync();
        try
        {
            // Seeded WC-2026-002 is Draft with FailedPartReturned = false
            var missingResp = await client.GetAsync("/api/v1/bay-warranty/warranty-claims?missingReturnPart=true");
            Assert.Equal(HttpStatusCode.OK, missingResp.StatusCode);
            using var missingDoc = JsonDocument.Parse(await missingResp.Content.ReadAsStringAsync());
            var claim = missingDoc.RootElement.GetProperty("items").EnumerateArray().First(c => c.GetProperty("claimCode").GetString() == "WC-2026-002");
            var claimId = claim.GetProperty("id").GetInt32();
            Assert.False(claim.GetProperty("failedPartReturned").GetBoolean());

            // 1. Attempt to submit to OEM without returning failed part & without waiverReason -> HTTP 400 FAILED_PART_NOT_RETURNED
            var blockedResp = await client.PostAsJsonAsync($"/api/v1/bay-warranty/warranty-claims/{claimId}/transition", new
            {
                targetStatus = "SubmittedToOem"
            });
            Assert.Equal(HttpStatusCode.BadRequest, blockedResp.StatusCode);
            using var blockedDoc = JsonDocument.Parse(await blockedResp.Content.ReadAsStringAsync());
            Assert.Equal("FAILED_PART_NOT_RETURNED", blockedDoc.RootElement.GetProperty("errorCode").GetString());

            // 2. Confirm failed part returned
            var returnResp = await client.PostAsJsonAsync($"/api/v1/bay-warranty/warranty-claims/{claimId}/transition", new
            {
                failedPartReturned = true,
                partReturnTrackingNo = "RTN-OEM-TEST-002"
            });
            Assert.Equal(HttpStatusCode.OK, returnResp.StatusCode);
            using var returnDoc = JsonDocument.Parse(await returnResp.Content.ReadAsStringAsync());
            Assert.True(returnDoc.RootElement.GetProperty("item").GetProperty("failedPartReturned").GetBoolean());
            Assert.Equal("RTN-OEM-TEST-002", returnDoc.RootElement.GetProperty("item").GetProperty("partReturnTrackingNo").GetString());

            // 3. Submit to OEM -> succeeds now
            var submitResp = await client.PostAsJsonAsync($"/api/v1/bay-warranty/warranty-claims/{claimId}/transition", new
            {
                targetStatus = "SubmittedToOem",
                note = "Nộp hồ sơ bảo hành thước lái kèm mã vận đơn RTN-OEM-TEST-002"
            });
            Assert.Equal(HttpStatusCode.OK, submitResp.StatusCode);
            using var submitDoc = JsonDocument.Parse(await submitResp.Content.ReadAsStringAsync());
            Assert.Equal("SubmittedToOem", submitDoc.RootElement.GetProperty("item").GetProperty("oemStatus").GetString());

            // 4. Approve reimbursement (chỉ Hãng)
            client.DefaultRequestHeaders.Add("X-Test-Hq", "1");
            var approveResp = await client.PostAsJsonAsync($"/api/v1/bay-warranty/warranty-claims/{claimId}/transition", new
            {
                targetStatus = "ApprovedReimbursed",
                approvedAmountVnd = 20_500_000m,
                note = "Hãng duyệt quyết toán bồi hoàn 20.5 triệu VND"
            });
            Assert.Equal(HttpStatusCode.OK, approveResp.StatusCode);
            using var approveDoc = JsonDocument.Parse(await approveResp.Content.ReadAsStringAsync());
            var approvedItem = approveDoc.RootElement.GetProperty("item");
            Assert.Equal("ApprovedReimbursed", approvedItem.GetProperty("oemStatus").GetString());
            Assert.Equal(20_500_000m, approvedItem.GetProperty("approvedAmountVnd").GetDecimal());

            var diff = approveDoc.RootElement.GetProperty("diff");
            Assert.Equal("SubmittedToOem", diff.GetProperty("before").GetProperty("oemStatus").GetString());
            Assert.Equal("ApprovedReimbursed", diff.GetProperty("after").GetProperty("oemStatus").GetString());

            // 5. Audit endpoint records all transitions for this warranty claim
            var audResp = await client.GetAsync($"/api/v1/bay-warranty/audit?entityType=WarrantyClaim&entityId={claimId}");
            Assert.Equal(HttpStatusCode.OK, audResp.StatusCode);
            using var audDoc = JsonDocument.Parse(await audResp.Content.ReadAsStringAsync());
            Assert.True(audDoc.RootElement.GetProperty("items").GetArrayLength() >= 3);
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await cn.DisposeAsync();
        }
    }

    [Fact]
    public async Task Boi_hoan_chi_Hang_duyet_khong_vuot_de_nghi_khong_trung_khong_bia_lenh()
    {
        var (app, cn, client) = await CreateTestServerAsync(withRos: true);
        try
        {
            const string url = "/api/v1/bay-warranty/warranty-claims";
            async Task<(HttpStatusCode code, JsonElement body)> Post(string path, object body, bool hq = false)
            {
                using var m = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
                if (hq) m.Headers.Add("X-Test-Hq", "1");
                using var r = await client.SendAsync(m);
                return (r.StatusCode, await r.Content.ReadFromJsonAsync<JsonElement>());
            }
            object Claim(string ro = "RO-2026-9001", string vin = "RLUAB81C8RN999001", decimal labor = 100_000, decimal parts = 900_000, string serial = "S1") =>
                new { roCode = ro, vin, defectCode = "P1", failedPartSerial = serial, laborFrtClaimedVnd = labor, partsClaimedVnd = parts, failedPartReturned = true };

            Assert.Equal(HttpStatusCode.BadRequest, (await Post(url, Claim(ro: "RO-BIA"))).code);                 // lệnh không có thật
            Assert.Equal(HttpStatusCode.BadRequest, (await Post(url, Claim(vin: "RLUAB81C8RN999002"))).code);     // sai xe
            Assert.Equal(HttpStatusCode.BadRequest, (await Post(url, Claim(labor: -1))).code);
            Assert.Equal("CLAIM_OVER_RO", (await Post(url, Claim(parts: 3_300_001))).body.GetProperty("errorCode").GetString());

            var both = await Task.WhenAll(Post(url, Claim(serial: "S1")), Post(url, Claim(ro: "RO-2026-9002", vin: "RLUAB81C8RN999002", serial: "S2")));
            Assert.All(both, x => Assert.Equal(HttpStatusCode.Created, x.code));                                  // lập cùng lúc không lỗi 500
            Assert.StartsWith($"WC-{DateTime.UtcNow.AddHours(7):yyyy}-", both[0].body.GetProperty("item").GetProperty("claimCode").GetString());
            Assert.Equal(HttpStatusCode.Conflict, (await Post(url, Claim())).code);                               // trùng y hệt
            Assert.Equal(HttpStatusCode.BadRequest, (await Post(url, Claim(serial: "S3", parts: 2_500_000))).code); // vượt phần còn lại
            var race = await Task.WhenAll(Post(url, Claim(serial: "S4", parts: 1_500_000)), Post(url, Claim(serial: "S5", parts: 1_500_000)));
            Assert.Equal([HttpStatusCode.Created, HttpStatusCode.BadRequest], race.Select(x => x.code).Order());   // còn 2,4 triệu: chỉ một yêu cầu được nhận

            var id = both[0].body.GetProperty("item").GetProperty("id").GetInt32();
            var move = $"{url}/{id}/transition";
            Assert.Equal(HttpStatusCode.Conflict, (await Post(move, new { targetStatus = "ApprovedReimbursed", approvedAmountVnd = 1 }, hq: true)).code); // chưa gửi
            Assert.Equal(HttpStatusCode.OK, (await Post(move, new { targetStatus = "SubmittedToOem" })).code);
            foreach (var to in new[] { "UnderReview", "ApprovedReimbursed", "RejectedNeedsEvidence" })
                Assert.Equal(HttpStatusCode.Forbidden, (await Post(move, new { targetStatus = to, approvedAmountVnd = 1, note = "x" })).code);
            Assert.Equal(HttpStatusCode.BadRequest, (await Post(move, new { targetStatus = "ApprovedReimbursed", approvedAmountVnd = 50_000_000 }, hq: true)).code);
            Assert.Equal(HttpStatusCode.BadRequest, (await Post(move, new { targetStatus = "RejectedNeedsEvidence" }, hq: true)).code);                 // thiếu lý do
            var zero = await Post(move, new { targetStatus = "ApprovedReimbursed", approvedAmountVnd = 0 }, hq: true);
            Assert.Equal(HttpStatusCode.OK, zero.code);
            Assert.Equal(0, zero.body.GetProperty("item").GetProperty("approvedAmountVnd").GetDecimal());         // 0 là 0
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await cn.DisposeAsync();
        }
    }

    [Fact]
    public async Task Gio_cong_la_gio_do_duoc_tu_luc_vao_khoang()
    {
        var (app, cn, client) = await CreateTestServerAsync();
        try
        {
            var jobs = (await client.GetFromJsonAsync<JsonElement>("/api/v1/bay-warranty/bays?status=Scheduled")).GetProperty("items");
            var url = $"/api/v1/bay-warranty/bays/{jobs[0].GetProperty("id").GetInt32()}/clock-action";
            Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(url, new { action = "pause" })).StatusCode);   // chưa vào khoang
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(url, new { action = "clock_in" })).StatusCode);
            var done = await (await client.PostAsJsonAsync(url, new { action = "complete" })).Content.ReadFromJsonAsync<JsonElement>();
            Assert.InRange(done.GetProperty("item").GetProperty("actualHours").GetDouble(), 0.01, 0.05);   // vài giây, không phải 0,25 hay đúng định mức
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await cn.DisposeAsync();
        }
    }

    [Fact]
    public async Task WarrantyClaim_CreateBatchSubmitAndWaiverOverride_WorkEndToEnd()
    {
        var (app, cn, client) = await CreateTestServerAsync(withRos: true);
        try
        {
            // Create Claim A (failedPartReturned = true)
            var createA = await client.PostAsJsonAsync("/api/v1/bay-warranty/warranty-claims", new
            {
                roCode = "RO-2026-9001",
                plateNo = "30K-111.22",
                vin = "RLUAB81C8RN999001",
                modelName = "Tucson 2025",
                customerName = "Khách Test A",
                defectCode = "P0101-AF",
                defectDescription = "Lỗi cảm biến lưu lượng khí nạp MAF",
                failedPartCode = "28164-2F000",
                failedPartName = "Cảm biến MAF",
                failedPartSerial = "SN-MAF-001",
                laborFrtHours = 1.0,
                laborFrtClaimedVnd = 700_000m,
                partsClaimedVnd = 3_300_000m,
                failedPartReturned = true,
                partReturnTrackingNo = "RTN-BATCH-001"
            });
            Assert.Equal(HttpStatusCode.Created, createA.StatusCode);
            using var docA = JsonDocument.Parse(await createA.Content.ReadAsStringAsync());
            var idA = docA.RootElement.GetProperty("item").GetProperty("id").GetInt32();
            Assert.Equal(4_000_000m, docA.RootElement.GetProperty("item").GetProperty("totalClaimedVnd").GetDecimal());

            // Create Claim B (failedPartReturned = false)
            var createB = await client.PostAsJsonAsync("/api/v1/bay-warranty/warranty-claims", new
            {
                roCode = "RO-2026-9002",
                plateNo = "30K-333.44",
                vin = "RLUAB81C8RN999002",
                modelName = "Accent 2025",
                customerName = "Khách Test B",
                defectCode = "P0302-IG",
                defectDescription = "Bỏ máy xi-lanh số 2 do bô-bin đánh lửa",
                failedPartCode = "27301-2B010",
                failedPartName = "Bô-bin đánh lửa",
                failedPartSerial = "SN-IGN-002",
                laborFrtHours = 0.8,
                laborFrtClaimedVnd = 560_000m,
                partsClaimedVnd = 1_440_000m,
                failedPartReturned = false
            });
            Assert.Equal(HttpStatusCode.Created, createB.StatusCode);
            using var docB = JsonDocument.Parse(await createB.Content.ReadAsStringAsync());
            var idB = docB.RootElement.GetProperty("item").GetProperty("id").GetInt32();

            // Batch submit [A, B] -> submits A (1), skips B (1) because failedPartReturned=false
            var batchResp = await client.PostAsJsonAsync("/api/v1/bay-warranty/warranty-claims/batch-submit", new
            {
                ids = new[] { idA, idB },
                note = "Đẩy lô hồ sơ bảo hành cuối ngày"
            });
            Assert.Equal(HttpStatusCode.OK, batchResp.StatusCode);
            using var batchDoc = JsonDocument.Parse(await batchResp.Content.ReadAsStringAsync());
            Assert.Equal(1, batchDoc.RootElement.GetProperty("submittedCount").GetInt32());
            Assert.Equal(1, batchDoc.RootElement.GetProperty("skippedCount").GetInt32());
            Assert.Equal("SubmittedToOem", batchDoc.RootElement.GetProperty("items")[0].GetProperty("oemStatus").GetString());

            // Claim B can still submit when explicit waiverReason is supplied
            var waiverResp = await client.PostAsJsonAsync($"/api/v1/bay-warranty/warranty-claims/{idB}/transition", new
            {
                targetStatus = "SubmittedToOem",
                waiverReason = "Công văn OEM-WVR-2026 miễn hoàn trả bô-bin giá trị nhỏ"
            });
            Assert.Equal(HttpStatusCode.OK, waiverResp.StatusCode);
            using var waiverDoc = JsonDocument.Parse(await waiverResp.Content.ReadAsStringAsync());
            Assert.Equal("SubmittedToOem", waiverDoc.RootElement.GetProperty("item").GetProperty("oemStatus").GetString());
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await cn.DisposeAsync();
        }
    }
}
