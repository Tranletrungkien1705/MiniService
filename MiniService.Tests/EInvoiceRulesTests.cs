using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>Hóa đơn điện tử: chỉ sau quyết toán, đúng một lần, đúng số khách trả.</summary>
public class EInvoiceRulesTests
{
    private sealed class Tvan(Func<int, HttpResponseMessage> reply) : HttpMessageHandler, IHttpClientFactory
    {
        public readonly List<JsonElement> Sent = [];
        public int Earned;
        public Func<Task>? WhileSending;
        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/auto-earn")) { Interlocked.Increment(ref Earned); return Json("""{"memberCode":"HV1","earned":4,"balance":9,"rank":"Bạc"}"""); }
            if (!request.RequestUri!.AbsolutePath.EndsWith("/api/invoices")) return new(HttpStatusCode.NotFound);
            var body = await request.Content!.ReadAsStringAsync(ct);
            int n; lock (Sent) { Sent.Add(JsonSerializer.Deserialize<JsonElement>(body)); n = Sent.Count; }
            await Task.Delay(50, ct);
            if (WhileSending != null) await WhileSending();
            return reply(n);
        }
    }

    private static HttpResponseMessage Json(string s, HttpStatusCode code = HttpStatusCode.OK) => new(code) { Content = new StringContent(s, Encoding.UTF8, "application/json") };
    private static HttpResponseMessage Accepted(int n) => Json($$"""{"tctCode":"TCT-{{n}}","status":"Accepted"}""");

    private static async Task<(string cs, Func<AppDbContext> open, int roId)> SeedAsync(ROStatus status, SqliteConnection keep)
    {
        AppDbContext Open() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(keep.ConnectionString).Options, new TenantContext());
        await keep.OpenAsync();
        await using var db = Open();
        await db.Database.EnsureCreatedAsync();
        var cus = new Customer { Code = "K1", Name = "Khách" };
        var ro = new RepairOrder
        {
            Code = "RO-1", Status = status, Customer = cus, Car = new Car { Plate = "30A-1", Model = "Tucson", Customer = cus },
            Lines =
            [
                new RepairLine { Type = LineType.Labor, Name = "Công", Quantity = 1, UnitPrice = 200_000, VAT = 8 },
                new RepairLine { Type = LineType.Part, Name = "Lọc dầu", Quantity = 2, UnitPrice = 250_000, VAT = 10 },
                new RepairLine { Type = LineType.Part, Name = "Đồ bảo hành", Quantity = 1, UnitPrice = 9_000_000, VAT = 10, ExpenseType = "ROWARRANTY" },
                new RepairLine { Type = LineType.Labor, Name = "Việc nội bộ", Quantity = 1, UnitPrice = 500_000, VAT = 8, ExpenseType = "LOCAL" }
            ],
            AmountDiscountOther = 300_000
        };
        db.ROs.Add(ro);
        await db.SaveChangesAsync();
        return (keep.ConnectionString, Open, ro.Id);
    }

    private static SqliteConnection Shared() => new($"DataSource=file:{Guid.NewGuid():N}?mode=memory&cache=shared");
    private static RoService Svc(AppDbContext db, Tvan tvan) => new(db, new IntegrationService(tvan, new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["TVAN_URL"] = "http://tvan.test", ["TVAN_APIKEY"] = "k", ["SELLER_MST"] = "0100000000", ["LOYALTY_URL"] = "http://loyalty.test" }).Build()));

    [Fact]
    public async Task Hoa_don_dung_so_khach_tra_dung_thue_tung_dong()
    {
        await using var keep = Shared();
        var (_, open, id) = await SeedAsync(ROStatus.Paid, keep);
        var tvan = new Tvan(Accepted);
        await using var db = open();
        Assert.True((await Svc(db, tvan).IssueEInvoiceAsync(id)).ok);

        // 200.000 + 8% + 500.000 + 10% = 766.000, trừ giảm giá 300.000 = 466.000
        var p = Assert.Single(tvan.Sent);
        Assert.Equal(466_000, p.GetProperty("totalAmount").GetDecimal());
        var lines = p.GetProperty("lines").EnumerateArray().ToList();
        Assert.Equal(["Công", "Lọc dầu"], lines.Select(x => x.GetProperty("name").GetString()));
        Assert.Equal(466_000, lines.Sum(x => x.GetProperty("totalAmount").GetDecimal()));
        Assert.Equal([8m, 10m], p.GetProperty("vatBreakdown").EnumerateArray().Select(x => x.GetProperty("vatRate").GetDecimal()));
        Assert.Equal(p.GetProperty("vatAmount").GetDecimal(), lines.Sum(x => x.GetProperty("vatAmount").GetDecimal()));
    }

    [Fact]
    public async Task Bao_gia_chua_quyet_toan_khong_xuat_duoc()
    {
        await using var keep = Shared();
        var (_, open, id) = await SeedAsync(ROStatus.Created, keep);
        var tvan = new Tvan(Accepted);
        await using var db = open();
        var (ok, msg) = await Svc(db, tvan).IssueEInvoiceAsync(id);
        Assert.False(ok); Assert.Contains("chưa quyết toán", msg);
        Assert.Empty(tvan.Sent);
    }

    [Fact]
    public async Task Bam_nhieu_lan_cung_luc_chi_mot_hoa_don()
    {
        await using var keep = Shared();
        var (_, open, id) = await SeedAsync(ROStatus.Paid, keep);
        var tvan = new Tvan(Accepted);
        var results = await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ =>
        {
            await using var db = open();
            try { return (await Svc(db, tvan).IssueEInvoiceAsync(id)).ok; }
            catch (SqliteException) { return false; }   // khóa bảng của SQLite dùng chung bộ nhớ
        }));
        Assert.Single(results, x => x);
        Assert.Single(tvan.Sent);
    }

    [Fact]
    public async Task Quyet_toan_hai_noi_cung_luc_chi_mot_noi_thang()
    {
        await using var keep = Shared();
        var (_, open, id) = await SeedAsync(ROStatus.CheckEnd, keep);
        var tvan = new Tvan(Accepted);
        await using var a = open(); await using var b = open();
        await b.ROs.FirstAsync(r => r.Id == id);              // b đọc trạng thái cũ trước
        Assert.True((await Svc(a, tvan).TransitionAsync(id, ROStatus.Paid)).ok);
        Assert.False((await Svc(b, tvan).TransitionAsync(id, ROStatus.Paid)).ok);
        Assert.Single(tvan.Sent);
        Assert.Equal("PAID", Assert.Single(await b.SerROHistories.Where(h => h.ROID == id).ToListAsync()).Status);   // người thua không để lại nhật ký
    }

    [Fact]
    public async Task Quyet_toan_o_man_Kho_cung_phat_hanh_hoa_don_va_tich_diem_mot_lan()
    {
        await using var keep = Shared();
        var (_, open, id) = await SeedAsync(ROStatus.CheckEnd, keep);
        var tvan = new Tvan(Accepted);
        await using var db = open();
        (await db.Customers.SingleAsync()).Phone = "0900000000"; await db.SaveChangesAsync();
        var inv = new InventoryService(db, Microsoft.Extensions.Logging.Abstractions.NullLogger<InventoryService>.Instance, Svc(db, tvan));

        var first = await inv.SettleAsync(id, PayMethod.Transfer, null);
        Assert.True(first.ok, first.msg);
        Assert.Contains("TCT-1", first.msg);
        Assert.Contains("CHƯA trừ kho", first.msg);   // hai dòng phụ tùng gõ tay, không gắn mã
        Assert.Contains("Lọc dầu x2", first.msg);
        var ro = await db.ROs.AsNoTracking().SingleAsync();
        Assert.Equal((ROStatus.Paid, "TCT-1", 466_000m), (ro.Status, ro.EInvoiceCode, ro.AmountEndInv));
        Assert.StartsWith("HV1", ro.LoyaltyInfo);

        Assert.False((await inv.SettleAsync(id, PayMethod.Transfer, null)).ok);
        Assert.True((await Svc(db, tvan).AfterPaidAsync(id)).ok);   // gọi thẳng lần nữa cũng không gửi thêm
        Assert.Single(tvan.Sent);
        Assert.Equal(1, tvan.Earned);
        Assert.Single(await db.Payments.ToListAsync());
    }

    [Fact]
    public async Task Giao_xe_trong_luc_cho_TVAN_khong_mat_ma_hoa_don()
    {
        await using var keep = Shared();
        var (_, open, id) = await SeedAsync(ROStatus.Paid, keep);
        var tvan = new Tvan(Accepted)
        {
            WhileSending = async () => { await using var o = open(); await o.ROs.ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, ROStatus.Finished)); }
        };
        await using var db = open();
        Assert.True((await Svc(db, tvan).IssueEInvoiceAsync(id)).ok);
        var ro = await db.ROs.AsNoTracking().SingleAsync();
        Assert.Equal((ROStatus.Finished, "TCT-1", "Accepted"), (ro.Status, ro.EInvoiceCode, ro.EInvoiceStatus));
    }

    [Fact]
    public async Task Quyet_toan_lai_ma_so_phai_tra_giam_thi_chan_va_noi_cach_xu_ly()
    {
        await using var keep = Shared();
        var (_, open, id) = await SeedAsync(ROStatus.CheckEnd, keep);
        await using var db = open();
        var svc = Svc(db, new Tvan(Accepted));
        Assert.True((await svc.TransitionAsync(id, ROStatus.Paid)).ok);
        var ro = await db.ROs.Include(r => r.Lines).SingleAsync();
        RoStatusFlow.Move(db, ro, ROStatus.Finished, "cv"); RoStatusFlow.Move(db, ro, ROStatus.CheckEnd, "npp", reopen: true); ro.AmountDiscountOther += 66_000; await db.SaveChangesAsync();
        var (ok, msg) = await svc.TransitionAsync(id, ROStatus.Paid);
        Assert.False(ok);
        Assert.Contains($"thừa {66_000:N0}đ", msg); Assert.Contains("Cách xử lý: sửa giảm giá", msg); Assert.Contains("báo kế toán", msg);
        Assert.Equal(ROStatus.CheckEnd, (await db.ROs.AsNoTracking().SingleAsync()).Status);
        Assert.Single(await db.Payments.ToListAsync());
    }

    [Fact]
    public async Task DB_chan_hai_phieu_thu_cung_lan_va_phieu_cu_trung_khong_lam_app_chet()
    {
        await using var keep = Shared();
        var (_, open, id) = await SeedAsync(ROStatus.CheckEnd, keep);
        await using var db = open();
        await db.Database.ExecuteSqlRawAsync("DROP INDEX \"IX_Payments_OrgId_ROId_SettleNo\"");
        Payment P(int? no) => new() { ROId = id, ROCode = "RO-1", Amount = 1, SettleNo = no };
        db.Payments.AddRange(P(null), P(null)); await db.SaveChangesAsync();   // dữ liệu cũ đã có hai phiếu cho một lệnh
        await Seeder.EnsurePaymentUniqueAsync(db);
        db.Payments.Add(P(3)); await db.SaveChangesAsync();
        db.Payments.Add(P(3)); await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        await db.Database.ExecuteSqlRawAsync("DROP INDEX \"IX_Payments_OrgId_ROId_SettleNo\"");
        db.Payments.Add(P(3)); await db.SaveChangesAsync();
        await Seeder.EnsurePaymentUniqueAsync(db);                             // trùng thật: chỉ cảnh báo, không ném lỗi
        Assert.Equal(4, await db.Payments.CountAsync());
    }

    [Fact]
    public async Task TVAN_loi_502_khong_tu_gui_lai_phai_xac_nhan()
    {
        await using var keep = Shared();
        var (_, open, id) = await SeedAsync(ROStatus.Paid, keep);
        var tvan = new Tvan(n => n == 1 ? new(HttpStatusCode.BadGateway) { Content = new StringContent("<html>Bad gateway</html>") } : Accepted(n));
        await using var db = open();
        var svc = Svc(db, tvan);
        var (ok, msg) = await svc.IssueEInvoiceAsync(id);
        Assert.False(ok); Assert.DoesNotContain("invalid start", msg);
        Assert.False((await svc.IssueEInvoiceAsync(id)).ok);
        Assert.Single(tvan.Sent);                              // chưa rõ kết quả thì không tự gửi
        Assert.True((await svc.ReissueEInvoiceAsync(id)).ok);
        Assert.False((await svc.ReissueEInvoiceAsync(id)).ok); // đã có mã thì xác nhận cũng không gửi nữa
        Assert.Equal(2, tvan.Sent.Count);
    }

    [Fact]
    public async Task Khong_xoa_duoc_lenh_da_co_hoa_don()
    {
        await using var keep = Shared();
        var (_, open, id) = await SeedAsync(ROStatus.Rejected, keep);
        await using var db = open();
        (await db.ROs.FirstAsync()).EInvoiceCode = "TCT-1";
        await db.SaveChangesAsync();
        Assert.False((await Svc(db, new Tvan(Accepted)).DeleteROAsync(id)).ok);
        Assert.Equal(1, await db.ROs.CountAsync());
    }

    [Fact]
    public async Task Bao_gia_giam_gia_den_giao_xe_tien_khop_tung_buoc()
    {
        await using var keep = Shared();
        AppDbContext Open() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(keep.ConnectionString).Options, new TenantContext());
        await keep.OpenAsync();
        await using var db = Open();
        await db.Database.EnsureCreatedAsync();
        var tvan = new Tvan(Accepted);
        var legacy = Svc(db, tvan); var ros = new SerRoCanonicalService(db, legacy); var outs = new SerInvStockOutService(db);
        void Good(SerApiResult<object> r) => Assert.True(r.Ok, r.Message);

        var part = new Part { Code = "PT-A", Name = "Lọc dầu", Unit = "Cái", Quantity = 10, OnHand = 10, Price = 100_000, Cost = 60_000, DealerCode = "VNN054" };
        var cus = new Customer { Code = "KBG", Name = "Khách báo giá", DealerCode = "VNN054" };
        var car = new Car { Plate = "30A-777.77", Vin = "VINTHU001", Customer = cus, DealerCode = "VNN054" };
        db.AddRange(part, car); await db.SaveChangesAsync();

        // Báo giá: 3 x 100.000, giảm 20%, VAT 10% = 264.000
        var quotes = new SerInvQuoteService(db);
        Good(await quotes.CreateAsync(new() { Ser_Inv_Quote = new() { DealerCode = "VNN054", CusID = cus.Id }, Lst_Ser_Inv_QuotePartItems = [new() { PartID = part.Id, Quantity = 3, Price = 100_000, VAT = 10, DiscountRate = 20 }] }, "cv"));
        Good(await quotes.ConvertToRoAsync(await db.SerInvQuotes.MaxAsync(x => x.Id), car.Id, "cv"));

        // Lệnh: thêm công 200.000 + 8%, giảm thêm 30.000 = 450.000
        var ro = await db.ROs.Include(r => r.Lines).SingleAsync();
        ro.Lines.Add(new RepairLine { Type = LineType.Labor, Name = "Công thay", Quantity = 1, UnitPrice = 200_000, VAT = 8 });
        ro.AmountDiscountOther = 30_000; await db.SaveChangesAsync();
        const decimal due = 264_000m + 216_000m - 30_000m;
        Assert.Equal(due, RoService.AmountDue(ro));
        Assert.Equal(0m, RoService.Revenue(ro));
        if (ro.Status != ROStatus.HasRO) Good(await ros.CreateROAsync(ro.Id, "cv"));

        // Kho xuất đủ 3 theo phiếu
        Good(await ros.GetOrCreateStockOutOrderAsync(ro.Id, "kho"));
        var order = await db.SerStockOutOrders.SingleAsync(x => x.ROId == ro.Id);
        Good(await outs.CreateAsync(new() { Ser_Inv_StockOut = new() { StockOutOrderID = order.Id }, Lst_Ser_Inv_StockOutDetail = [new() { PartID = part.Id, Quantity = 3, VAT = 10, PlanLocationID = "A1", ActualLocationID = "A1" }] }, "kho"));
        var slip = await db.SerInvStockOuts.SingleAsync();
        Good(await outs.FinishAsync(new() { Ser_Inv_StockOut = new() { StockOutID = slip.Id } }, slip.StockOutType == SerInvStockOutTypeCode.Service, "kho"));
        Assert.Equal(7m, PartStock.Qty(await db.Parts.SingleAsync()));

        // Sửa xong, QC, kiểm tra cuối; chưa qua kiểm tra cuối thì chưa thu được
        Good(await ros.MoveStatusAsync(ro.Id, ROStatus.InGarage, null, "cv"));
        var labor = ro.Lines.Where(l => l.Type == LineType.Labor).Select(l => l.Id).ToList();   // công thay và dòng công 0đ báo giá tự sinh
        Good(await ros.UpdateServiceItemsStatusAsync(ro.Id, labor.Select(x => new SerRoServiceItemDto { ItemID = x, Status = "1" }).ToList(), "ktv"));
        ro.ReminderMaintanceDate = DateTime.Today.AddMonths(3); ro.ReminderMaintanceKm = 9000; ro.WorkDoneSoon = "Thay dầu"; await db.SaveChangesAsync();
        Assert.False((await ros.UpdateStatusToPaidAsync(new() { ROID = ro.Id }, "tn")).Ok);
        Assert.False((await legacy.IssueEInvoiceAsync(ro.Id)).ok);
        Good(await ros.SaveQcAsync(ro.Id, labor.Select(x => new SerRoQcDto(x, true)).ToList(), "qc"));
        Good(await ros.CheckEndAsync(ro.Id, "qc"));

        // Quyết toán: một phiếu thu, kho không trừ thêm, hóa đơn và doanh thu cùng số
        Good(await ros.UpdateStatusToPaidAsync(new() { ROID = ro.Id }, "tn"));
        Assert.Equal(due, (await db.Payments.SingleAsync()).Amount);
        Assert.Equal(7m, PartStock.Qty(await db.Parts.AsNoTracking().SingleAsync()));
        Assert.Equal(-3m, (await db.StockMoves.Where(m => m.PartId == part.Id).Select(m => m.Delta).ToListAsync()).Sum());
        Assert.Equal(due, Assert.Single(tvan.Sent).GetProperty("totalAmount").GetDecimal());
        ro = await db.ROs.Include(r => r.Lines).SingleAsync();
        Assert.Equal((due, due), (ro.AmountEndInv, RoService.Revenue(ro)));

        Good(await ros.UpdateStatusToFinishedAsync(ro.Id, "cv"));
        Assert.Equal(["HRO", "INGA", "RPRD", "CEND", "PAID", "FNS"], (await db.SerROHistories.Where(h => h.ROID == ro.Id).OrderBy(h => h.Id).Select(h => h.Status).ToListAsync()).SkipWhile(s => s != "HRO"));

        // Hãng hoàn trả bảo hành, quyết toán lại: không thu lần hai, không trừ kho, không thêm hóa đơn
        RoStatusFlow.Move(db, ro, ROStatus.CheckEnd, "npp", reopen: true); await db.SaveChangesAsync();
        Good(await ros.UpdateStatusToPaidAsync(new() { ROID = ro.Id }, "tn"));
        Assert.Equal(due, (await db.Payments.SingleAsync()).Amount);
        Assert.Equal(7m, PartStock.Qty(await db.Parts.AsNoTracking().SingleAsync()));
        Assert.Single(tvan.Sent);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(333_333, 0, 0)]
    [InlineData(1, 777, 500_000)]
    public void Tong_dong_hoa_don_luon_bang_so_phai_tra(decimal discount, decimal card, decimal deductible)
    {
        var ro = new RepairOrder
        {
            AmountDiscountOther = discount, AmountFromMC = card, InsuranceDeductible = deductible,
            Lines =
            [
                new RepairLine { Type = LineType.Part, Name = "A", Quantity = 3, UnitPrice = 111_111, VAT = 10 },
                new RepairLine { Type = LineType.Labor, Name = "B", Quantity = 1, UnitPrice = 77_777, VAT = 8 },
                new RepairLine { Type = LineType.Part, Name = "C", Quantity = 1, UnitPrice = 5_000_000, VAT = 10, ExpenseType = "ROINSURANCE" }
            ]
        };
        Assert.Equal(RoService.AmountDue(ro), RoService.InvoiceLines(ro).Sum(x => x.TotalAmount));
        Assert.Equal(deductible > 0, RoService.InvoiceLines(ro).Any(x => x.Name == "C"));
    }
}
