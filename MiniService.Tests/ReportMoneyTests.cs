using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>Doanh thu và tồn kho: mọi báo cáo phải ra cùng một số cho cùng một lệnh.</summary>
public sealed class ReportMoneyTests : IDisposable
{
    private readonly SqliteConnection _cn = new("DataSource=:memory:");
    private readonly AppDbContext _db;
    private static readonly string From = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"), To = DateTime.Today.ToString("yyyy-MM-dd");

    public ReportMoneyTests()
    {
        _cn.Open();
        _db = new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_cn).Options, new TenantContext());
        _db.Database.EnsureCreated();
    }
    public void Dispose() { _db.Dispose(); _cn.Dispose(); }

    private static JsonElement Json(object? o) => JsonSerializer.SerializeToElement(o, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    private static decimal Num(JsonElement e, string name) => e.GetProperty(name).GetDecimal();

    /// <summary>Công 1,1tr + phụ tùng 2,2tr + nội bộ 330k, giảm 330k: doanh thu 2,97tr = công 990k + phụ tùng 1,98tr. Thêm một lệnh chưa thu tiền.</summary>
    private async Task<(RepairOrder Paid, Part Part)> SeedAsync()
    {
        _db.MstDealers.Add(new MstDealer { DealerCode = "VNN054", DealerName = "Đại lý thử" });
        var part = new Part { Code = "PT1", Name = "Má phanh", DealerCode = "VNN054", Price = 1_000_000, Cost = 600_000, VAT = 10, Quantity = 28, OnHand = 28, IsActive = "1", CreatedDate = DateTime.Today.AddMonths(-2) };
        _db.Parts.Add(part);
        await _db.SaveChangesAsync();
        var cus = new Customer { Code = "K1", Name = "Khách thử", DealerCode = "VNN054" };
        RepairOrder Make(string code, ROStatus st) => new()
        {
            Code = code, DealerCode = "VNN054", Status = st, Customer = cus, AmountDiscountOther = 330_000, ServiceAdvisor = "CV A",
            Car = new Car { Plate = code, Model = "ACCENT", Customer = cus, DealerCode = "VNN054" },
            CreatedAt = DateTime.Today.AddMonths(-1), PaidCreatedDate = st == ROStatus.Paid ? DateTime.Today : null,
            Lines =
            {
                new RepairLine { Type = LineType.Labor, Name = "Công", UnitPrice = 1_000_000, VAT = 10, StdManHour = 2 },
                new RepairLine { Type = LineType.Part, Name = "Má phanh", PartId = part.Id, Quantity = 2, UnitPrice = 1_000_000, VAT = 10 },
                new RepairLine { Type = LineType.Labor, Name = "Nội bộ", UnitPrice = 300_000, VAT = 10, ExpenseType = "LOCAL" }
            }
        };
        var paid = Make("RO1", ROStatus.Paid);
        _db.ROs.AddRange(paid, Make("RO2", ROStatus.CheckEnd));
        await _db.SaveChangesAsync();
        return (paid, part);
    }

    [Fact]
    public async Task Moi_bao_cao_cung_mot_so_doanh_thu()
    {
        const decimal total = 2_970_000m, labor = 990_000m, parts = 1_980_000m;
        var (paid, _) = await SeedAsync();
        paid.Status = ROStatus.Finished; paid.FinishedAt = DateTime.Now;   // qtyROFinished đếm xe đã giao
        _db.SerEngineers.AddRange(
            new SerEngineer { DealerCode = "VNN054", EngineerNo = "KTV1", EngineerName = "Thợ Một", IsEngineer = "2", IsActive = "1" },
            new SerEngineer { DealerCode = "VNN054", EngineerNo = "CV1", EngineerName = "Cố Vấn", IsEngineer = "1", IsActive = "1" });
        var plan0 = new MstDealerTarget { TargetYear = $"{DateTime.Today:yyyy}" };
        _db.Add(plan0);
        await _db.SaveChangesAsync();
        _db.MstDealerTargetDetails.AddRange(new[] { ("RO_COUNT", 10L), ("SVC_REV", 9_900_000L) }.Select(t => new MstDealerTargetDetail
        {
            DealerTargetId = plan0.Id, DealerCode = "VNN054", TargetTypeCode = t.Item1, TargetValue = (int)t.Item2, TargetYear = $"{DateTime.Today:yyyy}", TargetMonth = $"{DateTime.Today:yyyy-MM}-01"
        }));
        await _db.SaveChangesAsync();

        Assert.Equal(total, (await new RoService(_db, null!).DashboardAsync()).RevenueMonth);

        foreach (var data in new[] { (await new DashboardCanonicalService(_db).GetDLAsync("VNN054")).Data, (await new TurboBWave1DashboardService(_db).GetDLAsync("VNN054")).Data })
        {
            var month = Json(data).GetProperty("list_Dashboard").EnumerateArray().Single(x => x.GetProperty("type").GetString() == "MONTH");
            Assert.Equal((total, labor, parts, 1m), (Num(month, "totalAmount"), Num(month, "totalAmountServiceVAT"), Num(month, "totalAmountPartVAT"), Num(month, "qtyROFinished")));
            Assert.Equal(10m, Num(month, "targetLDV"));
        }

        var bi = await new WorkshopBiService(_db).GetBiReportAsync();
        Assert.Equal(total, bi.TotalRevenueVnd);
        Assert.Null(bi.OnTimeDeliveryPct);
        Assert.Null(Assert.Single(bi.Technicians).EfficiencyPct);

        var rev = Json((await new TurboBWave3SerInvReportRevenueRptService(_db).SearchDLAsync("VNN054", From, To, null)).Data).GetProperty("lst_Ser_InvReportRevenueRpt")[0];
        Assert.Equal((total, 0m), (Num(rev, "sumAmount"), Num(rev, "revenueCash")));

        var res = Json((await new TurboBWave4SerROReportResultRevenueService(_db).SearchDLAsync("VNN054", From, To, null, null)).Data).GetProperty("lst_Ser_RO_ReportResult_Revenue");
        Assert.Equal(1, res.GetArrayLength());
        Assert.Equal((labor, parts, 1_320_000m), (Num(res[0], "serPrice"), Num(res[0], "partOut"), Num(res[0], "partIn")));

        var month1 = $"{DateTime.Today:yyyy-MM}";
        var plan = Json((await new TurboBWave1RptChiTieuDaiLyService(_db).SearchByMonthHQAsync("VNN054", "MONTH", null, month1, month1)).Data).GetProperty("lst_Rpt_DMSSer_ChiTieuDaiLyTotal").EnumerateArray().ToList();
        Assert.Equal(2, plan.Count); // số xe và tiền không cộng chung
        Assert.Equal((labor, 10m), (Num(plan.Single(x => x.GetProperty("unit").GetString() == "VND"), "totalActualValue"), Num(plan.Single(x => x.GetProperty("unit").GetString() != "VND"), "totalTargetPercent")));
    }

    [Fact]
    public async Task Ton_kho_giu_ton_dau_va_tinh_theo_gia_von()
    {
        var (paid, part) = await SeedAsync();
        // Kho đang có 28 sau khi nhập 10 và xuất 2 hôm nay, nên tồn đầu là 20.
        _db.SerInvStockIns.Add(new SerInvStockIn { DealerCode = "VNN054", StockInNo = "PN1", StockInDate = DateTime.Today, Status = SerInvStockInStatusCode.Finished, Details = [new SerInvStockInDetail { PartID = part.Id, PartCode = "PT1", Quantity = 10, Price = 600_000, VAT = 10 }] });
        _db.StockOuts.Add(new StockOut { Code = "XK1", PartId = part.Id, PartName = "Má phanh", Quantity = 2, UnitPrice = 1_000_000, ROId = paid.Id, CreatedAt = DateTime.Today });
        await _db.SaveChangesAsync();

        var bal = new TurboBWave3SerInvReportBalanceRptService(_db);
        var now = Json((await bal.SearchDLAsync("VNN054", To, "1", null)).Data).EnumerateObject().First().Value[0];
        Assert.Equal((28m, 28 * 600_000m), (Num(now, "slc"), Num(now, "tgc")));
        Assert.Equal(20m, Num(Json((await bal.SearchDLAsync("VNN054", From, "1", null)).Data).EnumerateObject().First().Value[0], "slc"));
    }

    [Fact]
    public async Task Cong_no_hien_khach_tra_truoc_va_ngay_nguoc_bao_loi()
    {
        var (paid, _) = await SeedAsync();
        _db.SerPayments.Add(new SerPayment { DealerCode = "VNN054", CusID = paid.CustomerId, PaymentNo = "PT1", PaymentType = "1", PaymentAmount = 500_000, PayDate = DateTime.Today });
        await _db.SaveChangesAsync();
        var row = Json((await new TurboBWave4SerReportReceivableDebitRptService(_db).SearchDLAsync("VNN054", To)).Data).GetProperty("lst_Ser_ReportReceivableDebitRpt")[0];
        Assert.Equal(-500_000m, Num(row, "debitAmount"));

        var svc = new TurboBWave4SerROReportResultRevenueService(_db);
        Assert.Equal(400, (await svc.SearchDLAsync("VNN054", null, null, To, From)).HttpStatus);
        Assert.Equal(400, (await svc.SearchDLAsync("VNN054", "abc", null, null, null)).HttpStatus);
    }

    /// <summary>Mọi cột và bộ lọc của báo cáo có nhãn tiếng Việt, không hiện tên biến.</summary>
    [Fact]
    public void Cot_va_bo_loc_bao_cao_deu_co_nhan()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "MiniService.csproj"))) dir = dir.Parent;
        string Read(string name) => File.ReadAllText(Path.Combine(dir.FullName, "clientapp", "src", name));
        var labels = Regex.Matches(Read("utils/reportFields.js"), @"^([a-z0-9_]+)\|(.+?)\r?$", RegexOptions.Multiline).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        var names = typeof(AppDbContext).Assembly.GetTypes()
            .Where(t => t.Name.EndsWith("Row") && (t.Name.StartsWith("TurboBWave") || t.Name.StartsWith("Rpt") || t.Name.StartsWith("Ser") && t.Name.Contains("Rep") || t.Name.StartsWith("TotalStock")))
            .SelectMany(t => t.GetProperties()).Where(p => p.PropertyType == typeof(string) || !p.PropertyType.IsClass).Select(p => p.Name)
            .Concat(Regex.Matches(Read("data/reportsCatalog.js"), "\"name\": \"(\\w+)\"").Select(m => m.Groups[1].Value))
            .Select(n => n.ToLowerInvariant()).Distinct().ToList();
        Assert.True(names.Count > 200);
        Assert.Empty(names.Where(n => !labels.ContainsKey(n)));
        Assert.DoesNotContain(labels, l => string.Equals(l.Key, l.Value, StringComparison.OrdinalIgnoreCase) && l.Key != "email");
    }

    [Theory]
    [InlineData("a,=1+2\n", "a,'=1+2\n")]
    [InlineData("\uFEFF\"@x\",-5,\"-cmd|x\"", "\uFEFF\"'@x\",-5,\"'-cmd|x\"")]
    [InlineData("\"a,=b\",\"c \"\"=d\"\"\"", "\"a,=b\",\"c \"\"=d\"\"\"")]
    public void Csv_khong_chay_cong_thuc(string raw, string safe) => Assert.Equal(safe, CsvSafeFilter.Clean(raw));
}
