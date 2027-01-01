using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>Số tính bằng SQL phải y như cách cũ (nạp hết rồi cộng trong bộ nhớ), kể cả khi lọc theo đại lý.</summary>
public class BigDataQueryTests
{
    private static AppDbContext Open(SqliteConnection cn, string? tenant = null)
    {
        var http = new DefaultHttpContext();
        if (tenant != null)
        {
            http.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("tenant", tenant), new Claim("role", "Dealer")], "Test"));
            DealerClaim.AddFromTenant(http.User);
        }
        return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(cn).Options, new TenantContext(new HttpContextAccessor { HttpContext = http }));
    }

    private static async Task<SqliteConnection> SeedAsync(DateTime? capturedNow = null)
    {
        var cn = new SqliteConnection("DataSource=:memory:");
        await cn.OpenAsync();
        await using var db = Open(cn);
        await db.Database.EnsureCreatedAsync();
        var now = capturedNow ?? DateTime.Now;
        var rnd = new Random(7);
        string Dealer() => rnd.Next(3) == 0 ? "VNN001" : "VNN054";
        for (var i = 0; i < 30; i++)
            db.Parts.Add(new Part { Code = $"P{i:00}", Name = $"Phụ tùng {i % 7}", Price = 1000 + i, OnHand = rnd.Next(12), MinStock = 5, InStockQuantity = rnd.Next(12), IsActive = "1", DealerCode = Dealer(), CreatedDate = now.Date.AddDays(-i) });
        await db.SaveChangesAsync();
        for (var i = 0; i < 160; i++)
        {
            var created = now.AddDays(-rnd.Next(420)).AddMinutes(-rnd.Next(900));
            var status = (ROStatus)(i % 12);
            var dealer = Dealer();
            // Preserve the RNG draws and original 160 IDs/statuses. Give both dealers
            // an explicit paid and delivered record in the current local calendar period.
            var finished = status == ROStatus.Finished ? created.AddHours(rnd.Next(48)) : (DateTime?)null;
            var paid = status is ROStatus.Paid or ROStatus.Finished ? created.AddHours(50) : (DateTime?)null;
            if (finished > now) finished = now;
            if (paid > now) paid = now;
            var periodAnchor = i is 8 or 9 or 20 or 21;
            if (periodAnchor)
            {
                dealer = i < 12 ? "VNN001" : "VNN054";
                created = now.Date;
                paid = created;
                finished = status == ROStatus.Finished ? created : null;
            }
            var owner = new Customer { Code = $"C{i}", Name = $"Chủ xe {i}", DealerCode = dealer };
            db.ROs.Add(new RepairOrder
            {
                Code = $"R{i:000}", Status = status, DealerCode = dealer, CreatedAt = created, IntakeAt = i % 5 == 0 ? null : periodAnchor ? created : created.AddHours(1), PlateNo = i % 4 == 0 ? null : $"30A-{i % 20:000}.11",
                FinishedAt = finished, PaidCreatedDate = paid,
                ExpectedDelivery = created.AddHours(24), AmountDiscountOther = i % 7 == 0 ? 50_000m : 0m,
                Customer = new Customer { Code = $"K{i}", Name = $"Khách {i}", DealerCode = dealer }, Car = new Car { Plate = $"29B-{i:000}.22", DealerCode = dealer, Customer = owner },
                Lines = Enumerable.Range(0, 3).Select(k => new RepairLine
                {
                    Type = k == 0 ? LineType.Labor : LineType.Part, Name = "x", PartId = k == 0 ? null : rnd.Next(1, 31), Quantity = 1 + rnd.Next(4) / 2m, UnitPrice = rnd.Next(5, 900) * 1000 + 0.5m,
                    ExpenseType = i % 6 == 0 && k == 1 ? "LOCAL" : "ROREPAIR", Factor = k == 0 ? 1.15m : 1.2m, VAT = new[] { 0m, 8m, 10m }[rnd.Next(3)]
                }).ToList()
            });
        }
        for (var i = 0; i < 40; i++)
        {
            db.SerInvStockIns.Add(new SerInvStockIn { StockInNo = $"N{i}", StockInDate = now.Date.AddDays(-rnd.Next(300)), Status = (1 + i % 3).ToString(), DealerCode = Dealer(), Details = [new SerInvStockInDetail { PartID = rnd.Next(1, 31), Quantity = i + 0.5m }] });
            db.SerInvStockOuts.Add(new SerInvStockOut { StockOutNo = $"X{i}", StockOutTime = now.Date.AddDays(-rnd.Next(300)), Status = (1 + i % 3).ToString(), DealerCode = Dealer(), Details = [new SerInvStockOutDetail { PartId = rnd.Next(1, 31), Quantity = i + 0.5m }] });
        }
        await db.SaveChangesAsync();
        return cn;
    }

    private static JsonElement Json(object? o) => JsonSerializer.SerializeToElement(o);

    [Theory]
    [InlineData(null)]
    [InlineData("Demo")]
    public async Task Bang_tong_quan_cung_so_voi_cach_cu(string? tenant)
    {
        await using var cn = await SeedAsync();
        await using var db = Open(cn, tenant);
        var ros = await db.ROs.AsNoTracking().Include(r => r.Lines).ToListAsync();
        var month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var d = await new RoService(db, null!).DashboardAsync();

        Assert.NotEmpty(ros);
        Assert.Equal(ros.Count(r => r.Status is not (ROStatus.Paid or ROStatus.Finished or ROStatus.Rejected or ROStatus.NotResponding)), d.OpenRO);
        Assert.Equal(ros.Count(r => r.FinishedAt?.Date == DateTime.Today), d.DoneToday);
        Assert.Equal(Math.Round(ros.Where(r => RoService.RevenueDate(r) >= month && RoService.RevenueDate(r) < month.AddMonths(1)).Sum(r => RoService.Revenue(r)), 4), Math.Round(d.RevenueMonth, 4));
        Assert.Equal(ros.GroupBy(r => r.Status).OrderBy(g => (int)g.Key).Select(g => new StatusCount(g.Key, g.Count())), d.ByStatus);
        // Cache Redis lưu bằng JSON: đọc lại không được mất số.
        Assert.Equal(d.ByStatus, JsonSerializer.Deserialize<SvcDash>(JsonSerializer.Serialize(d))!.ByStatus);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "VNN001")]
    [InlineData("Demo", null)]
    public async Task Bang_theo_ky_cung_so_voi_cach_cu(string? tenant, string? dealer)
    {
        var now = DateTime.Now;
        await using var cn = await SeedAsync(now);
        await using var db = Open(cn, tenant);
        var all = (await db.ROs.AsNoTracking().Include(r => r.Lines).ToListAsync()).Where(r => dealer == null || r.DealerCode == dealer)
            .Where(r => r.Status is not (ROStatus.Wait4Part or ROStatus.HasPart or ROStatus.NotResponding or ROStatus.Rejected)).ToList();
        var year = now.Year;
        decimal After(IEnumerable<RepairOrder> x, LineType t) => x.Sum(r => RoService.Revenue(r, l => l.Type == t));

        var res = Json((await new DashboardCanonicalService(db).GetDLAsync(dealer)).Data);
        var y = res.GetProperty("List_Dashboard").EnumerateArray().Single(x => x.GetProperty("Type").GetString() == "YEAR");
        var done = all.Where(r => RoService.IsPaid(r.Status) && RoService.RevenueDate(r).Year == year).ToList();
        Assert.NotEmpty(done);
        var anchorCodes = tenant != null || dealer == "VNN001" ? new[] { "R008", "R009" } : dealer == "VNN054" ? new[] { "R020", "R021" } : new[] { "R008", "R009", "R020", "R021" };
        Assert.All(anchorCodes, code => Assert.Contains(done, r => r.Code == code));
        Assert.Equal(all.Count(r => r.CreatedAt.Year == year), y.GetProperty("QtyROCreated").GetInt32());
        // Lượt hoàn thành là xe đã giao, tính theo ngày giao; lệnh mới thu tiền chưa tính.
        var given = all.Where(r => r.Status == ROStatus.Finished && r.FinishedAt!.Value.Year == year).ToList();
        Assert.NotEmpty(given);
        Assert.All(anchorCodes.Where(code => code is "R009" or "R021"), code => Assert.Contains(given, r => r.Code == code));
        Assert.Equal(given.Count, y.GetProperty("QtyROFinished").GetInt32());
        Assert.Equal(Math.Round(After(done, LineType.Labor), 2), Math.Round(y.GetProperty("TotalAmountServiceVAT").GetDecimal(), 2));
        Assert.Equal(Math.Round(After(done, LineType.Part), 2), Math.Round(y.GetProperty("TotalAmountPartVAT").GetDecimal(), 2));
        var months = res.GetProperty("List_Dashboard_Month").EnumerateArray().Select(x => x.GetProperty("QtyROFinished").GetInt32());
        Assert.Equal(Enumerable.Range(1, 12).Select(m => given.Count(r => r.FinishedAt!.Value.Month == m)), months);
    }

    [Fact]
    public void Doanh_thu_bo_noi_bo_tru_giam_gia_va_chi_tinh_lenh_da_thu()
    {
        var ro = new RepairOrder { Status = ROStatus.Paid, AmountDiscountOther = 100, Lines = [
            new RepairLine { Type = LineType.Labor, UnitPrice = 600, Factor = 1 }, new RepairLine { Type = LineType.Part, Quantity = 2, UnitPrice = 200, Factor = 1 },
            new RepairLine { Type = LineType.Part, Quantity = 1, UnitPrice = 999, Factor = 1, ExpenseType = "LOCAL" }] };
        Assert.Equal(900, RoService.Revenue(ro));
        Assert.Equal(540, RoService.Revenue(ro, l => l.Type == LineType.Labor));
        ro.Status = ROStatus.CheckEnd;
        Assert.Equal(0, RoService.Revenue(ro));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Demo")]
    public async Task Tinh_trang_xuong_dem_dung_va_chi_trong_dai_ly(string? tenant)
    {
        await using var cn = await SeedAsync();
        await using var db = Open(cn, tenant);
        var ros = await db.ROs.AsNoTracking().ToListAsync();
        var parts = await db.Parts.AsNoTracking().ToListAsync();
        var w = Json((await new DashboardCanonicalService(db).GetWorkshopAsync(null)).Data);
        var open = ros.Where(r => r.Status is not (ROStatus.Finished or ROStatus.Rejected or ROStatus.NotResponding)).ToList();

        Assert.Equal(open.Count, w.GetProperty("Stages").EnumerateArray().Sum(s => s.GetProperty("Count").GetInt32()));
        Assert.Equal(open.Count(r => r.Status == ROStatus.InGarage), w.GetProperty("Stages").EnumerateArray().Single(s => s.GetProperty("Key").GetString() == "repair").GetProperty("Count").GetInt32());
        Assert.Equal(open.Count(r => r.ExpectedDelivery < DateTime.Now), w.GetProperty("Late").GetProperty("Count").GetInt32());
        Assert.Equal(parts.Count(p => p.OnHand <= p.MinStock), w.GetProperty("LowStock").GetProperty("Count").GetInt32());
        if (tenant != null) Assert.True(ros.All(r => r.DealerCode == "VNN001") && ros.Count is > 0 and < 160);
    }

    [Fact]
    public async Task Danh_sach_lenh_phan_trang_du_va_khong_trung()
    {
        await using var cn = await SeedAsync();
        await using var db = Open(cn);
        var svc = new SerRoCanonicalService(db, null!);
        var expected = (await db.ROs.AsNoTracking().ToListAsync()).OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).ThenByDescending(r => r.Id).Select(r => r.Code).ToList();
        var got = new List<string>();
        for (var p = 0; p < 6; p++) got.AddRange(Codes(await svc.SearchForStockOutOrderAsync(null, null, null, null, null, null, p, 30)));
        Assert.Equal(expected, got);

        // Biển số gõ không dấu gạch, dấu chấm; xe không ghi biển trên lệnh thì lấy biển của xe.
        Assert.Equal(["R000"], Codes(await svc.SearchForStockOutOrderAsync(null, null, null, "29b00022", null, null, 0, 30)));
        Assert.Equal(expected.Count(c => (int.Parse(c[1..]) % 20) == 1 && int.Parse(c[1..]) % 4 != 0), Codes(await svc.SearchForStockOutOrderAsync(null, null, null, "30a 001.11", null, null, 0, 30)).Count);
        Assert.Equal(expected.Where(c => int.Parse(c[1..]) % 12 is 5 or 6), Codes(await svc.SearchForStockOutOrderAsync(null, null, null, null, null, null, 0, 100, "INGA,RPRD")));
    }

    /// <summary>Cùng kỳ (theo ngày thu tiền), cùng đại lý thì mọi nơi hiện doanh thu phải ra một con số.</summary>
    [Theory]
    [InlineData(null, "VNN001")]
    [InlineData(null, "VNN054")]
    [InlineData("Demo", "VNN001")]
    public async Task Doanh_thu_bang_dieu_hanh_bao_cao_va_BI_la_mot_con_so(string? tenant, string dealer)
    {
        var now = DateTime.Now;
        await using var cn = await SeedAsync(now);
        await using var db = Open(cn, tenant);
        static void Same(decimal a, decimal b) => Assert.InRange(a - b, -0.05m, 0.05m); // chỉ lệch do làm tròn 2 số lẻ
        var mine = (await db.ROs.AsNoTracking().Include(r => r.Lines).ToListAsync()).Where(r => r.DealerCode == dealer).ToList();
        async Task<decimal> Report(DateTime? from, DateTime? to)
        {
            var d = Json((await new TurboBWave4SerROReportResultRevenueService(db).SearchDLAsync(dealer, from?.ToString("yyyy-MM-dd"), to?.ToString("yyyy-MM-dd"), null, null)).Data);
            Assert.Equal(JsonValueKind.Null, d.GetProperty("warning").ValueKind);
            var sum = d.GetProperty("lst_Ser_RO_ReportResult_Revenue").EnumerateArray().Sum(x => x.GetProperty("SerPrice").GetDecimal() + x.GetProperty("PartOut").GetDecimal());
            var total = d.GetProperty("serPriceSum").GetDecimal() + d.GetProperty("partOutSum").GetDecimal();
            Assert.InRange(sum - total, -1m, 1m); // từng dòng làm tròn 2 số lẻ
            return total;
        }
        static decimal Money(JsonElement row) => row.GetProperty("TotalAmountServiceVAT").GetDecimal() + row.GetProperty("TotalAmountPartVAT").GetDecimal();

        var year = new DateTime(now.Year, 1, 1);
        var expected = mine.Where(r => RoService.IsPaid(r.Status) && RoService.RevenueDate(r).Year == year.Year).Sum(r => RoService.Revenue(r));
        Assert.True(expected > 0);
        var currentPaid = mine.Where(r => RoService.IsPaid(r.Status) && RoService.RevenueDate(r).Year == year.Year).ToList();
        var anchor = dealer == "VNN001" ? "R008" : "R020";
        Assert.Contains(currentPaid, r => r.Code == anchor && RoService.Revenue(r) > 0);
        Same(expected, await Report(year, year.AddYears(1).AddDays(-1)));
        foreach (var res in new[] { Json((await new DashboardCanonicalService(db).GetDLAsync(dealer)).Data), Json((await new TurboBWave1DashboardService(db).GetDLAsync(dealer)).Data) })
            Same(expected, Money(res.GetProperty("List_Dashboard").EnumerateArray().Single(x => x.GetProperty("Type").GetString() == "YEAR")));

        // BI cộng mọi kỳ: so với báo cáo không lọc ngày và với con số trên tệp PDF tổng hợp xưởng.
        var all = await Report(null, null);
        Same(all, ((await new WorkshopBiService(db).GetBiReportAsync(dealer)).TotalRevenueVnd));
        Same(all, ((await db.ROs.AsNoTracking().Where(r => r.DealerCode == dealer).RevenueByDayAsync(DateTime.MinValue, DateTime.MaxValue)).Sum(d => d.After)));
        if (tenant != null)
        {
            var month = new DateTime(now.Year, now.Month, 1);
            Same(await Report(month, month.AddMonths(1).AddDays(-1)), ((await new RoService(db, null!).DashboardAsync()).RevenueMonth));
        }
    }

    /// <summary>Vượt trần: xem và in báo rõ, tổng vẫn đủ mọi lệnh; xuất tệp thì từ chối chứ không cắt bớt.</summary>
    [Fact]
    public async Task Bao_cao_ket_qua_kinh_doanh_vuot_tran_thi_bao_ro()
    {
        await using var cn = await SeedAsync();
        await using var db = Open(cn);
        var full = Json((await new TurboBWave4SerROReportResultRevenueService(db).SearchDLAsync(null, null, null, null, null)).Data);
        var small = new TurboBWave4SerROReportResultRevenueService(db) { MaxRows = 5, MaxExportRows = 5 };
        var res = await small.SearchDLAsync(null, null, null, null, null);
        var cut = Json(res.Data);
        var total = full.GetProperty("totalRows").GetInt32();

        Assert.True(total > 5);
        Assert.Equal(total, full.GetProperty("lst_Ser_RO_ReportResult_Revenue").GetArrayLength());
        Assert.Equal(5, cut.GetProperty("lst_Ser_RO_ReportResult_Revenue").GetArrayLength());
        Assert.Contains("chỉ hiện 5 lệnh mới nhất", cut.GetProperty("warning").GetString());
        Assert.Equal(res.Message, cut.GetProperty("warning").GetString());
        foreach (var k in new[] { "totalRows", "serPriceSum", "partOutSum", "partInSum" }) Assert.Equal(full.GetProperty(k).GetDecimal(), cut.GetProperty(k).GetDecimal());

        var (from, to) = (DateTime.Today.AddYears(-2).ToString("yyyy-MM-dd"), DateTime.Today.AddDays(2).ToString("yyyy-MM-dd"));
        Assert.Equal(400, (await small.ExportSearchDLAsync(null, null, null, from, to)).HttpStatus);
        var csv = (await new TurboBWave4SerROReportResultRevenueService(db).ExportSearchDLAsync(null, null, null, from, to)).Data!;
        Assert.Equal(total + 1, csv.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
    }

    private static List<string> Codes(SerPagedData<object> res)
        => res.Items.Select(x => Json(x)).Select(x => x.GetProperty("roNo").GetString()!).ToList();

    [Fact]
    public async Task Ton_kho_va_luan_chuyen_cung_so_voi_cach_cu()
    {
        await using var cn = await SeedAsync();
        await using var db = Open(cn);
        var ins = await db.SerInvStockInDetails.Include(d => d.StockIn).AsNoTracking().ToListAsync();
        var outs = await db.SerInvStockOutDetails.Include(d => d.StockOut).AsNoTracking().ToListAsync();

        var stock = Json((await new SerInvStockBalanceService(db).SearchDLAsync(null, null, null, null, 0, 100)).Data).GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(30, stock.Count);
        Assert.All(stock, s =>
        {
            var id = s.GetProperty("PartID").GetInt32();
            Assert.Equal(ins.Where(d => d.PartID == id && d.StockIn.Status is "2" or "3").Where(d => d.PartID == id).Sum(d => d.Quantity), s.GetProperty("StockInQuantity").GetDecimal());
            Assert.Equal(outs.Where(d => d.PartId == id && d.StockOut.Status is "2" or "3").Where(d => d.PartId == id).Sum(d => d.Quantity), s.GetProperty("StockOutPeriodQuantity").GetDecimal());
        });

        var slow = Json((await new TurboBWave2RptSlowRotationPartsService(db).SearchAsync(null, null, null, null, null, null, null, isHq: false)).Data).GetProperty("lst_Rpt_SlowRotationParts").EnumerateArray().ToList();
        Assert.Equal(30, slow.Count);
        Assert.All(slow, s =>
        {
            var id = s.GetProperty("PartID").GetInt32();
            var last = ins.Where(d => d.PartID == id && d.StockIn.Status == "3").Select(d => (DateTime?)d.StockIn.StockInDate).Max();
            Assert.Equal(last, s.GetProperty("StockInDate").ValueKind == JsonValueKind.Null ? null : s.GetProperty("StockInDate").GetDateTime());
        });
    }
}
