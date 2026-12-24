using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniService.Data;
using MiniService.Endpoints;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>Lỗi đã sửa của lệnh sửa chữa (L4) và khách hàng, xe, lịch hẹn (L3): mỗi test một lỗi P0/P1.</summary>
public class RepairFlowFixTests
{
    private sealed class NoIntegration : IIntegrationService
    {
        public Task<EInvoiceResult> PushEInvoiceAsync(RepairOrder ro) => Task.FromResult(new EInvoiceResult(true, "Accepted", "T", null));
        public Task NotifyCustomerAsync(RepairOrder ro) => Task.CompletedTask;
        public Task<VehicleStatus> LookupVehicleAsync(string? plate, string? vin) => Task.FromResult(new VehicleStatus(false, false, null, null, null, false, false, null, null, null));
        public Task<ClaimResult> FileInsuranceClaimAsync(string? plate, decimal amount, string? description) => Task.FromResult(new ClaimResult(true, "C", "S", null));
        public Task<string?> EarnLoyaltyAsync(string? phone, string? name, decimal amount, string? refNo) => Task.FromResult<string?>(null);
    }

    private sealed class Env : IDisposable
    {
        public readonly SqliteConnection Cn = new("DataSource=:memory:");
        public readonly AppDbContext Db;
        public readonly SerRoCanonicalService Ro;
        public Env()
        {
            Cn.Open();
            Db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(Cn).Options, new TenantContext());
            Seeder.SeedAsync(Db).GetAwaiter().GetResult();
            Ro = new SerRoCanonicalService(Db, new RoService(Db, new NoIntegration()));
        }
        public void Dispose() { Db.Dispose(); Cn.Dispose(); }

        public async Task<Car> CarAsync() => await Db.Cars.Include(c => c.Customer).FirstAsync(c => c.Vin != null && c.DealerCode == "VNN054");

        public async Task<SerRoCreateUpdateDto> DtoAsync(Action<SerRoHeaderDto>? edit = null)
        {
            var car = await CarAsync();
            var h = new SerRoHeaderDto
            {
                CarID = car.Id, CusID = car.CustomerId, CusName = car.Customer.Name, PlateNo = car.Plate, FrameNo = car.Vin, ModelID = car.ModelID,
                Km = car.CurrentKm + 1234, CheckInDate = DateTime.Now, PlanedDeliveryDate = DateTime.Now.AddHours(5)
            };
            edit?.Invoke(h);
            return new SerRoCreateUpdateDto
            {
                Ser_RO = h, Lst_Ser_ROPartItems = [],
                Lst_Ser_ROServiceItems = [new SerRoServiceItemDto { SerCode = "S1", SerName = "Thay dầu", Price = 200000, Factor = 1, VAT = 10 }]
            };
        }

        public async Task<RepairOrder> CreateAsync(Action<SerRoHeaderDto>? edit = null)
        {
            var r = await Ro.CreateAsync(await DtoAsync(edit), "cvdv");
            Assert.True(r.Ok, r.Message);
            return await Db.ROs.Include(x => x.Lines).OrderByDescending(x => x.Id).FirstAsync();
        }

        public async Task<SerApp> AppAsync(string status)
        {
            var car = await CarAsync();
            var app = new SerApp { AppNo = "HEN-" + Guid.NewGuid().ToString("N")[..8], DealerCode = "VNN054", CusID = car.CustomerId, CarID = car.Id, AppStatus = status, AppTypeCode = "BDD", AppDateTimeFrom = DateTime.Today, AppDateTime = DateTime.Today, AppTimeFrom = "08:00:00", AppTime = "10:00:00" };
            Db.SerApps.Add(app);
            await Db.SaveChangesAsync();
            return app;
        }
    }

    private static JsonElement J(object? o) => JsonSerializer.SerializeToElement(o, new JsonSerializerOptions(JsonSerializerDefaults.Web));

    [Theory]
    [InlineData(ROStatus.Created, ROStatus.Finished, false)]
    [InlineData(ROStatus.Created, ROStatus.HasRO, true)]
    [InlineData(ROStatus.HasRO, ROStatus.Paid, false)]
    [InlineData(ROStatus.Rejected, ROStatus.InGarage, false)]
    [InlineData(ROStatus.Finished, ROStatus.Paid, false)]
    [InlineData(ROStatus.CheckEnd, ROStatus.InGarage, true)]
    [InlineData(ROStatus.Paid, ROStatus.InGarage, false)]
    public void Bang_chuyen_trang_thai(ROStatus from, ROStatus to, bool ok)
    {
        Assert.Equal(ok, RoStatusFlow.Can(from, to));
        using var env = new Env();
        var ro = new RepairOrder { Code = "X", Status = from };
        if (!ok) { Assert.Throws<InvalidOperationException>(() => RoStatusFlow.Move(env.Db, ro, to, "a")); return; }
        RoStatusFlow.Move(env.Db, ro, to, "a");
        Assert.Equal(to, ro.Status);
        Assert.Single(env.Db.ChangeTracker.Entries<SerROHistory>(), e => e.State == EntityState.Added);
    }

    [Fact]
    public async Task Tablet_va_api_khong_nhay_coc_ca_quy_trinh_ghi_nhat_ky_km_va_viec_goi_khach()
    {
        using var env = new Env();
        var ro = await env.CreateAsync(h => { h.FuelLevel = "1/2"; h.ReceptionChecklist = "body,wheel"; });
        Assert.Equal(("1/2", "body,wheel"), (ro.FuelLevel, ro.ReceptionChecklist));
        foreach (var bad in new[] { ROStatus.Finished, ROStatus.Paid, ROStatus.CheckEnd, ROStatus.Repaired })
            Assert.False((await env.Ro.MoveStatusAsync(ro.Id, bad, null, "tab")).Ok);

        ro.Technician = "KTV"; ro.ReminderMaintanceDate = DateTime.Today.AddMonths(6); ro.ReminderMaintanceKm = 40000; ro.WorkDoneSoon = "Lọc gió";
        await env.Db.SaveChangesAsync();
        Assert.True((await env.Ro.MoveStatusAsync(ro.Id, ROStatus.HasRO, null, "tab")).Ok);
        Assert.True((await env.Ro.MoveStatusAsync(ro.Id, ROStatus.InGarage, null, "tab")).Ok);
        Assert.False((await env.Ro.MoveStatusAsync(ro.Id, ROStatus.Repaired, null, "tab")).Ok);   // việc chưa xong
        var line = await env.Db.Lines.FirstAsync(l => l.ROId == ro.Id);
        line.Status = "1";
        await env.Db.SaveChangesAsync();
        Assert.True((await env.Ro.MoveStatusAsync(ro.Id, ROStatus.Repaired, null, "tab")).Ok);
        Assert.Equal("SerRO_UpdateStatusToCheckEndDL_QcMissing", (await env.Ro.CheckEndAsync(ro.Id, "qc")).ErrorCode);
        Assert.True((await env.Ro.SaveQcAsync(ro.Id, [new SerRoQcDto(line.Id, true)], "qc")).Ok);
        Assert.Equal("qc", (await env.Db.Lines.AsNoTracking().FirstAsync(l => l.Id == line.Id)).QcBy);
        Assert.True((await env.Ro.CheckEndAsync(ro.Id, "qc")).Ok);
        RoStatusFlow.Move(env.Db, ro, ROStatus.Paid, "kt");
        await env.Db.SaveChangesAsync();
        var fin = await env.Ro.UpdateStatusToFinishedAsync(ro.Id, "cvdv");
        Assert.True(fin.Ok, fin.Message);

        var log = await env.Db.SerROHistories.Where(x => x.ROID == ro.Id).OrderBy(x => x.Id).Select(x => x.Status).ToListAsync();
        Assert.Equal(["HRO", "INGA", "RPRD", "CEND", "PAID", "FNS"], log);
        Assert.Equal(ro.Odometer, (await env.Db.Cars.AsNoTracking().FirstAsync(c => c.Id == ro.CarId)).CurrentKm);
        Assert.Equal(1, await env.Db.SerCustomerCare24hs.CountAsync(x => x.ROID == ro.Id));
        Assert.Equal(1, await env.Db.SerCustomerCare72hs.CountAsync(x => x.ROID == ro.Id));
        Assert.Equal(1, await env.Db.SerCustomerCareMaces.CountAsync(x => x.ROID == ro.Id));
        Assert.False((await env.Ro.UpdateStatusToFinishedAsync(ro.Id, "cvdv")).Ok);
    }

    [Fact]
    public async Task Them_viec_sau_nghiem_thu_thi_lenh_quay_lai_dang_sua()
    {
        using var env = new Env();
        var ro = await env.CreateAsync();
        ro.Status = ROStatus.CheckEnd; ro.Lines[0].Status = "1";
        await env.Db.SaveChangesAsync();
        var dto = await env.DtoAsync(h => { h.ROID = ro.Id; h.CheckInDate = ro.IntakeAt; });
        dto.Lst_Ser_ROServiceItems![0].ItemID = ro.Lines[0].Id;
        dto.Lst_Ser_ROServiceItems.Add(new SerRoServiceItemDto { SerCode = "S2", SerName = "Việc mới", Price = 1000, Factor = 1, VAT = 10 });
        var r = await env.Ro.UpdateAsync(dto, "cvdv");
        Assert.True(r.Ok, r.Message);
        Assert.Equal(ROStatus.InGarage, (await env.Db.ROs.AsNoTracking().FirstAsync(x => x.Id == ro.Id)).Status);
    }

    [Fact]
    public async Task Lich_hen_dung_mot_lan_va_lich_huy_khong_lap_duoc_lenh()
    {
        using var env = new Env();
        var app = await env.AppAsync(SerAppStatusCode.Confirm);
        var ro = await env.CreateAsync(h => h.AppId = app.Id.ToString());
        var saved = await env.Db.SerApps.AsNoTracking().FirstAsync(a => a.Id == app.Id);
        Assert.Equal((SerAppStatusCode.Approve, (int?)ro.Id), (saved.AppStatus, saved.ROID));
        var before = await env.Db.ROs.CountAsync();
        Assert.False((await env.Ro.CreateAsync(await env.DtoAsync(h => h.AppId = app.Id.ToString()), "b")).Ok);
        var cancelled = await env.AppAsync(SerAppStatusCode.Cancel);
        Assert.False((await env.Ro.CreateAsync(await env.DtoAsync(h => h.AppId = cancelled.Id.ToString()), "b")).Ok);
        Assert.Equal(before, await env.Db.ROs.CountAsync());
    }

    [Fact]
    public async Task Tim_mot_phan_so_lenh_trung_so_va_anh_rong()
    {
        using var env = new Env();
        var ro = await env.CreateAsync(h => h.RONo = "RO-TIM-7788");
        Assert.Equal(1, (await env.Ro.SearchForStockOutOrderAsync(null, null, null, null, "7788", null, 0, 10)).ItemCount);
        Assert.Equal(0, (await env.Ro.SearchForStockOutOrderAsync(null, null, null, null, "7788", null, 0, 10, "FNS")).ItemCount);
        Assert.Equal(409, (await env.Ro.CreateAsync(await env.DtoAsync(h => h.RONo = "RO-TIM-7788"), "b")).HttpStatus);
        var up = await env.Ro.UploadAttachmentsAsync(new SerROAttachmentUploadDto { ROID = ro.Id, Lst_Ser_ROAttachment = [new SerROAttachmentItemDto { ImageName = "a.png", ImagePath = "" }] }, "cvdv");
        Assert.Equal("SerRO_AttachmentUploadDL_InvalidImagePath", up.ErrorCode);
    }

    [Fact]
    public async Task Duong_cu_chan_gia_am()
    {
        using var env = new Env();
        var ro = await env.CreateAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => new RoService(env.Db, new NoIntegration()).AddLineAsync(ro.Id, LineType.Labor, "x", 1, -5));
    }

    [Fact]
    public async Task Xe_khong_chuyen_sang_khach_khong_hop_le_va_bien_so_dang_dang_dung_luu_duoc()
    {
        using var env = new Env();
        var svc = new SerCustomerCarService(env.Db);
        var car = await env.CarAsync();
        var other = new Customer { Code = "KHX", Name = "Đại lý khác", DealerCode = "VNN001" };
        env.Db.Customers.Add(other);
        await env.Db.SaveChangesAsync();
        SerCarDto Dto(int cus) => new() { CarID = car.Id, CusID = cus, TradeMarkCode = "HYUNDAI", ModelID = "ACCENT", FrameNo = car.Vin, PlateNo = car.Plate, FlagPlateNo = "1" };
        Assert.Equal(404, (await svc.UpdateCarAsync(Dto(999999), "a")).HttpStatus);
        Assert.Equal("Ser_Car_Update_DealerNotMatch", (await svc.UpdateCarAsync(Dto(other.Id), "a")).ErrorCode);

        var cc = new SerCustomerCarCanonicalService(env.Db);
        SerCustomerCarSaveDto Save(string plate, string vin) => new() { CusName = "Khách mới", Mobile = "0900000009", PlateNo = plate, FrameNo = vin };
        var ok = await cc.SaveDLAsync(Save("99H-123.45", "RLHXXTEST00000001"), "VNN054", "a");
        Assert.True(ok.Ok, ok.Message);
        env.Db.ChangeTracker.Clear();   // mỗi yêu cầu thật có DbContext riêng
        Assert.Equal("ErrCarSv.SerCustomerCarSaveDL_DuplicatePlateNo", (await cc.SaveDLAsync(Save("99H-12345", "RLHXXTEST00000002"), "VNN054", "a")).ErrorCode);
        env.Db.ChangeTracker.Clear();
        Assert.Equal("ErrCarSv.SerCustomerCarSaveDL_DuplicateFrameNo", (await cc.SaveDLAsync(Save("99H-123.46", "RLHXXTEST00000001"), "VNN054", "a")).ErrorCode);

        var theft = Save("99H-999.99", "RLHXXTEST00000009");
        theft.CusID = J(ok.Data).GetProperty("cusID").GetInt32();
        theft.CarID = car.Id;
        env.Db.ChangeTracker.Clear();
        Assert.Equal("ErrCarSv.SerCustomerCarSaveDL_CarNotOfCustomer", (await cc.SaveDLAsync(theft, "VNN054", "a")).ErrorCode);
    }

    [Fact]
    public async Task Ma_khach_khong_trung_giua_hai_dai_ly()
    {
        using var env = new Env();
        env.Db.Customers.Add(new Customer { Code = "KH00900", Name = "a", DealerCode = "VNN001" });
        await env.Db.SaveChangesAsync();
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("dealerCode", "VNN054"), new Claim("role", "Dealer")], "T")) };
        await using var dealer = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(env.Cn).Options, new TenantContext(new HttpContextAccessor { HttpContext = http }));
        Assert.Equal("KH00901", await OrgUnique.NextCustomerCodeAsync(dealer));
    }

    [Fact]
    public async Task Csv_khach_xe_khong_dung_o_500_dong()
    {
        using var env = new Env();
        for (var i = 0; i < 620; i++)
        {
            var c = new Customer { Code = $"CSV{i}", Name = $"CSV {i}", DealerCode = "VNN054" };
            c.Cars.Add(new Car { Plate = $"CSV-{i}", Model = "m", DealerCode = "VNN054" });
            env.Db.Customers.Add(c);
        }
        await env.Db.SaveChangesAsync();
        var csv = await new SerCustomerCarService(env.Db).ExportCustomerCarCsvAsync(null, "CSV ", null, null, null, null, null, null, null, null);
        Assert.Equal(621, csv.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
    }

    [Fact]
    public async Task Chien_dich_nguoi_tao_khong_tu_duyet_va_ngung_duoc()
    {
        using var env = new Env();
        env.Db.SerCampaignMarketings.Add(new SerCampaignMarketing { CamMarketingNo = "MK-T1", CamMarketingName = "x", CreateBy = "an" });
        await env.Db.SaveChangesAsync();
        var svc = new SerCampaignMarketingService(env.Db);
        Assert.Equal("ErrCarSv.Ser_CampaignMarketing_Approve_SelfApprove", (await svc.ApproveHQAsync("MK-T1", "an")).ErrorCode);
        Assert.False((await svc.StopHQAsync("MK-T1", "binh")).Ok);
        Assert.True((await svc.ApproveHQAsync("MK-T1", "binh")).Ok);
        Assert.True((await svc.StopHQAsync("MK-T1", "binh")).Ok);
        Assert.Equal("C", (await env.Db.SerCampaignMarketings.AsNoTracking().FirstAsync(x => x.CamMarketingNo == "MK-T1")).CamMarketingStatus);
    }

    [Fact]
    public async Task Tong_dai_dat_lich_phai_du_du_lieu_va_trang_thai_hop_le()
    {
        using var env = new Env();
        var svc = new OSHCCService(env.Db);
        OSHCCSerAppRqDto App(Action<OSHCCSerAppDto>? e = null) { var a = new OSHCCSerAppDto { DealerCode = "VNN054", PlateNo = "99K-111.11", Mobile = "0911222333", CusName = "A" }; e?.Invoke(a); return new() { Ser_App = a }; }
        Assert.False((await svc.SerAppCreateAsync(new OSHCCSerAppRqDto { Ser_App = new OSHCCSerAppDto() }, "t")).Ok);
        Assert.False((await svc.SerAppCreateAsync(App(a => a.AppDateTimeFrom = "2020-01-01"), "t")).Ok);
        var ok = await svc.SerAppCreateAsync(App(a => a.AppStatus = "3"), "t");
        Assert.True(ok.Ok, ok.Message);
        Assert.Equal("1", J(ok.Data).GetProperty("appStatus").GetString());
        Assert.Equal("ErrCarSv.OSHCCSerAppCreate_Duplicate", (await svc.SerAppCreateAsync(App(), "t")).ErrorCode);
        var no = J(ok.Data).GetProperty("appNo").GetString()!;
        Task<SerApiResult<object>> Set(string s) => svc.SerAppUpdAppStatusAsync(new OSHCCSerAppRqDto { Ser_App = new OSHCCSerAppDto { AppNo = no, AppStatus = s } }, "t");
        Assert.False((await Set("99")).Ok);
        Assert.False((await Set("3")).Ok);
        Assert.True((await Set("4")).Ok);
        Assert.False((await Set("1")).Ok);
    }

    [Fact]
    public async Task Hai_nguoi_xep_cung_khoang_cung_gio_chi_mot_nguoi_duoc()
    {
        var file = Path.Combine(Path.GetTempPath(), $"msv-{Guid.NewGuid():N}.db");
        AppDbContext Open() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={file}").Options, new TenantContext());
        try
        {
            var ids = new int[2]; int cav;
            await using (var db = Open())
            {
                await Seeder.SeedAsync(db);
                var car = await db.Cars.FirstAsync();
                cav = (await db.SerCavities.FirstAsync(c => c.DealerCode == "VNN054")).Id;
                for (var i = 0; i < 2; i++)
                {
                    var ro = new RepairOrder { Code = $"RACE-{i}", CarId = car.Id, CustomerId = car.CustomerId, DealerCode = "VNN054", Status = ROStatus.HasRO, ExpectedDelivery = DateTime.Today.AddDays(5), Lines = [new RepairLine { Type = LineType.Labor, Name = "x" }] };
                    db.ROs.Add(ro);
                    await db.SaveChangesAsync();
                    ids[i] = ro.Id;
                }
            }
            var start = DateTime.Today.AddDays(2).AddHours(9);
            var res = await Task.WhenAll(ids.Select(id => Task.Run(async () =>
            {
                await using var db = Open();
                return await new SerAssignmentWorkService(db).CreateDLAsync(new SerAssignmentWorkDto { ROID = id, SCCPlanStartDTime = start, SCCPlanFinishDTime = start.AddHours(2), SCCCavityID = cav }, "VNN054", "qd");
            })));
            Assert.True(res.Count(r => r.Ok) == 1, string.Join(" | ", res.Select(r => r.Message)));
            var win = res[0].Ok ? 0 : 1;
            Assert.Contains($"đã có lệnh RACE-{win}", res[1 - win].Message);
            // Sửa xong (chưa giao xe) thì trả khoang cho lệnh sau.
            await using var again = Open();
            (await again.ROs.SingleAsync(r => r.Id == ids[win])).Status = ROStatus.Repaired;
            await again.SaveChangesAsync();
            var retry = await new SerAssignmentWorkService(again).CreateDLAsync(new SerAssignmentWorkDto { ROID = ids[1 - win], SCCPlanStartDTime = start, SCCPlanFinishDTime = start.AddHours(2), SCCCavityID = cav }, "VNN054", "qd");
            Assert.True(retry.Ok, retry.Message);
        }
        finally { SqliteConnection.ClearAllPools(); File.Delete(file); }
    }

    [Fact]
    public async Task Dashboard_chi_dem_xe_da_giao()
    {
        using var env = new Env();
        var svc = new DashboardCanonicalService(env.Db);
        async Task<int> Qty() => J((await svc.GetDLAsync("VNN054")).Data).GetProperty("list_Dashboard")[3].GetProperty("qtyROFinished").GetInt32();
        var before = await Qty();
        var ro = await env.CreateAsync();
        Assert.Equal(before, await Qty());
        ro.Status = ROStatus.Finished; ro.FinishedAt = DateTime.Now;
        await env.Db.SaveChangesAsync();
        Assert.Equal(before + 1, await Qty());
    }

    // ---- Bảng khoang và hồ sơ bảo hành ----
    private static async Task<(WebApplication App, SqliteConnection Cn, Func<string?, HttpClient> Client)> ServerAsync()
    {
        var cn = new SqliteConnection("DataSource=:memory:");
        await cn.OpenAsync();
        var b = WebApplication.CreateBuilder();
        b.WebHost.UseUrls("http://127.0.0.1:0");
        b.Services.AddHttpContextAccessor();
        b.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(cn));
        b.Services.AddScoped<ITenantContext, TenantContext>();
        b.Services.AddAuthorization();
        var app = b.Build();
        app.Use((ctx, next) =>
        {
            var d = ctx.Request.Headers["X-Test-Dealer"].ToString();
            var claims = new List<Claim> { new(ClaimTypes.Name, "t"), new("role", "Manager") };
            if (d != "") claims.Add(new("dealerCode", d));
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
            return next();
        });
        app.UseAuthorization();
        app.MapBayGanttWarrantyEndpoints();
        using (var s = app.Services.CreateScope()) await Seeder.SeedAsync(s.ServiceProvider.GetRequiredService<AppDbContext>());
        await app.StartAsync();
        return (app, cn, dealer =>
        {
            var c = new HttpClient { BaseAddress = new Uri(app.Urls.First() + "/api/v1/bay-warranty/") };
            if (dealer != null) c.DefaultRequestHeaders.Add("X-Test-Dealer", dealer);
            return c;
        });
    }

    [Fact]
    public async Task Bang_khoang_doc_phan_cong_that_theo_dai_ly_va_bam_gio_ghi_vao_phan_cong()
    {
        var (app, cn, client) = await ServerAsync();
        await using var _ = app; await using var __ = cn;
        int workId;
        using (var s = app.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            var ro = await db.ROs.FirstAsync(r => r.DealerCode == "VNN054");
            db.SerAssignmentWorks.RemoveRange(db.SerAssignmentWorks);
            var w = new SerAssignmentWork { ROID = ro.Id, DealerCode = "VNN054", RONo = ro.Code, SCCCavityID = (await db.SerCavities.FirstAsync(c => c.DealerCode == "VNN054")).Id, SCCPlanStartDTime = DateTime.Today.AddHours(9), SCCPlanFinishDTime = DateTime.Today.AddHours(11) };
            db.SerAssignmentWorks.Add(w);
            await db.SaveChangesAsync();
            workId = w.Id;
        }
        var mine = await client("VNN054").GetFromJsonAsync<JsonElement>("bays");
        var job = Assert.Single(mine.GetProperty("items").EnumerateArray());
        Assert.Equal((9, 2), (job.GetProperty("startSlotHour").GetInt32(), job.GetProperty("durationSlots").GetInt32()));
        Assert.Equal(0, (await client("VNN001").GetFromJsonAsync<JsonElement>("bays")).GetProperty("total").GetInt32());

        var url = $"bays/{job.GetProperty("id").GetInt32()}/clock-action";
        Assert.Equal(HttpStatusCode.NotFound, (await client("VNN001").PostAsJsonAsync(url, new { action = "clock_in" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client("VNN054").PostAsJsonAsync(url, new { action = "clock_in" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client("VNN054").PostAsJsonAsync(url, new { action = "complete" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client("VNN054").PostAsJsonAsync(url, new { action = "clock_in" })).StatusCode);
        using var s2 = app.Services.CreateScope();
        var saved = await s2.ServiceProvider.GetRequiredService<AppDbContext>().SerAssignmentWorks.FirstAsync(x => x.Id == workId);
        Assert.True(saved.SCCActualStartDTime != null && saved.SCCActualFinishDTime != null);
    }

    [Fact]
    public async Task Bao_hanh_hang_dung_buoc_dung_vai_khong_vuot_so_tien_va_tach_dai_ly()
    {
        var (app, cn, client) = await ServerAsync();
        await using var _ = app; await using var __ = cn;
        string roCode, vin;
        using (var s = app.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            var ro = await db.ROs.Include(r => r.Car).Include(r => r.Lines).FirstAsync(r => r.DealerCode == "VNN054" && r.Status != ROStatus.Rejected && r.Status != ROStatus.NotResponding);
            (ro.FrameNo, ro.Lines) = ("RLUAB81C8RN900001", [new RepairLine { Type = LineType.Labor, Name = "Công bảo hành", Quantity = 1, Factor = 1, UnitPrice = 1000, ExpenseType = "ROWARRANTY" }]);
            await db.SaveChangesAsync();
            (roCode, vin) = (ro.Code, ro.FrameNo);
        }
        var (dealer, other, hq) = (client("VNN054"), client("VNN001"), client(null));
        object Claim(string ro) => new { roCode = ro, vin, defectCode = "P1", laborFrtClaimedVnd = 1000, partsClaimedVnd = 0, failedPartReturned = true };
        Assert.Equal(HttpStatusCode.BadRequest, (await dealer.PostAsJsonAsync("warranty-claims", Claim("KHONG-CO"))).StatusCode);
        var made = await dealer.PostAsJsonAsync("warranty-claims", Claim(roCode));
        Assert.Equal(HttpStatusCode.Created, made.StatusCode);
        var id = (await made.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("item").GetProperty("id").GetInt32();
        async Task<HttpStatusCode> Go(HttpClient c, string to, decimal? amount = null) => (await c.PostAsJsonAsync($"warranty-claims/{id}/transition", new { targetStatus = to, approvedAmountVnd = amount })).StatusCode;

        Assert.Equal(0, (await other.GetFromJsonAsync<JsonElement>("warranty-claims")).GetProperty("total").GetInt32());
        Assert.Equal(0, (await other.GetFromJsonAsync<JsonElement>("audit")).GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, await Go(other, "SubmittedToOem"));
        Assert.Equal(HttpStatusCode.Conflict, await Go(hq, "ApprovedReimbursed", 1000));   // nhảy cóc từ Nháp
        Assert.Equal(HttpStatusCode.OK, await Go(dealer, "SubmittedToOem"));
        Assert.Equal(HttpStatusCode.Forbidden, await Go(dealer, "ApprovedReimbursed", 1000));
        Assert.Equal(HttpStatusCode.BadRequest, await Go(hq, "ApprovedReimbursed", 1001));
        Assert.Equal(HttpStatusCode.OK, await Go(hq, "ApprovedReimbursed", 900));
        Assert.Equal(HttpStatusCode.Conflict, await Go(hq, "Draft"));
    }

    [Fact]
    public void Danh_muc_giao_dien_khong_xoa_nham_ban_ghi()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "MiniService.csproj"))) dir = dir.Parent;
        var src = Path.Combine(dir!.FullName, "clientapp", "src");
        var txt = File.ReadAllText(Path.Combine(src, "data", "catalogRegistry.js"));
        using var doc = JsonDocument.Parse(txt[txt.IndexOf('[')..txt.LastIndexOf(';')]);
        var mods = doc.RootElement.EnumerateArray().ToDictionary(m => m.GetProperty("id").GetString()!);
        Assert.Equal(("/ser-ro/{roId:int}", "roId"), (mods["ser-ro"].GetProperty("deletePath").GetString(), mods["ser-ro"].GetProperty("keyParam").GetString()));
        Assert.Equal(3, mods["ser-customer-care-24h"].GetProperty("actions").GetArrayLength());
        Assert.Equal(3, mods["ser-customer-care-72h"].GetProperty("actions").GetArrayLength());
        Assert.Contains("frameNo", mods["ser-customer-car"].GetProperty("fields").EnumerateArray().Select(f => f.GetProperty("name").GetString()));
        Assert.DoesNotContain("X-Dealer-Code", File.ReadAllText(Path.Combine(src, "api.js")));
    }
}
