using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>Tiền: thu một lần, công thức phải trả, công nợ. Dùng file SQLite để nhiều kết nối ghi cùng lúc như máy chủ.</summary>
public sealed class MoneyTests : IDisposable
{
    private sealed class NoIntegration : IIntegrationService
    {
        public decimal? Claimed;
        public Task<EInvoiceResult> PushEInvoiceAsync(RepairOrder ro) => Task.FromResult(new EInvoiceResult(false, "Error", null, "tắt trong test"));
        public Task NotifyCustomerAsync(RepairOrder ro) => Task.CompletedTask;
        public Task<VehicleStatus> LookupVehicleAsync(string? plate, string? vin) => Task.FromResult(new VehicleStatus(false, false, null, null, null, false, false, null, null, null));
        public Task<ClaimResult> FileInsuranceClaimAsync(string? plate, decimal amount, string? description) { Claimed = amount; return Task.FromResult(new ClaimResult(true, "BT1", "Mới", null)); }
        public Task<string?> EarnLoyaltyAsync(string? phone, string? name, decimal amount, string? refNo) => Task.FromResult<string?>(null);
    }

    private readonly string _file = Path.Combine(Path.GetTempPath(), $"ms-money-{Guid.NewGuid():N}.db");
    public MoneyTests() { using var db = Open(); db.Database.EnsureCreated(); }
    public void Dispose() { SqliteConnection.ClearAllPools(); File.Delete(_file); }

    private AppDbContext Open() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"DataSource={_file}").Options, new TenantContext());
    private static SerRoCanonicalService Ro(AppDbContext db) => new(db, new RoService(db, new NoIntegration()));
    private static InventoryService Inv(AppDbContext db) => new(db, NullLogger<InventoryService>.Instance, new RoService(db, new NoIntegration()));

    /// <summary>Lệnh CEND: khách 1.100.000 + bảo hiểm 2.200.000 + nội bộ 330.000.</summary>
    private async Task<RepairOrder> SeedAsync(Action<RepairOrder>? edit = null)
    {
        await using var db = Open();
        var n = await db.ROs.CountAsync() + 1;
        var cus = new Customer { Code = $"K{n}", Name = "Khách thử", DealerCode = "VNN054" };
        var ro = new RepairOrder
        {
            Code = $"RO{n}", DealerCode = "VNN054", Status = ROStatus.CheckEnd, Customer = cus, InsNo = "PVI",
            Car = new Car { Plate = $"30A-{n:000}.00", Customer = cus, DealerCode = "VNN054" },
            ReminderMaintanceDate = DateTime.Today.AddMonths(3), ReminderMaintanceKm = 9000, WorkDoneSoon = "Thay dầu",
            Lines =
            {
                new RepairLine { Type = LineType.Labor, Name = "Công khách", UnitPrice = 1_000_000, VAT = 10, Status = "1" },
                new RepairLine { Type = LineType.Labor, Name = "Công bảo hiểm", UnitPrice = 2_000_000, VAT = 10, ExpenseType = "ROINSURANCE", Status = "1" },
                new RepairLine { Type = LineType.Labor, Name = "Nội bộ", UnitPrice = 300_000, VAT = 10, ExpenseType = "LOCAL", Status = "1" }
            }
        };
        edit?.Invoke(ro);
        db.ROs.Add(ro);
        await db.SaveChangesAsync();
        return ro;
    }

    private async Task<decimal[]> PaymentsAsync(int roId) { await using var db = Open(); return await db.Payments.Where(p => p.ROId == roId).Select(p => p.Amount).ToArrayAsync(); }

    [Fact]
    public async Task Bam_quyet_toan_tam_lan_cung_luc_chi_ghi_mot_phieu_thu()
    {
        var a = await SeedAsync(); var b = await SeedAsync();
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => Task.Run(async () =>
        {
            await using var db = Open();
            // Hai màn khác nhau cùng thu một lệnh: đi chung một cửa.
            return i % 2 == 0 ? (await Inv(db).SettleAsync(a.Id, PayMethod.Cash, null)).ok : (await Ro(db).UpdateStatusToPaidAsync(new SerRoHeaderDto { ROID = a.Id }, "t")).Ok;
        })));
        Assert.Single(results, x => x);
        Assert.Equal([1_100_000m], await PaymentsAsync(a.Id));

        await using var db2 = Open();
        Assert.True((await Ro(db2).UpdateStatusToPaidAsync(new SerRoHeaderDto { ROID = b.Id, PayMethod = PayMethod.Transfer }, "t")).Ok);
        Assert.False((await Inv(db2).SettleAsync(b.Id, PayMethod.Cash, null)).ok);
        Assert.Equal(PayMethod.Transfer, (await db2.Payments.SingleAsync(p => p.ROId == b.Id)).Method);
    }

    [Fact]
    public async Task Phai_tra_gom_mien_thuong_tru_giam_gia_va_khop_man_hinh()
    {
        var ro = await SeedAsync(r => { r.InsuranceMienThuong = 200_000; r.AmountDiscountOther = 100_000; });
        await using var db = Open();
        Assert.True((await Ro(db).UpdateStatusToPaidAsync(new SerRoHeaderDto { ROID = ro.Id }, "t")).Ok);
        Assert.Equal([1_200_000m], await PaymentsAsync(ro.Id));
        var shown = System.Text.Json.JsonSerializer.SerializeToElement((await Ro(db).GetByRoIdAsync(ro.Id)).Data).GetProperty("summary");
        Assert.Equal(1_200_000m, shown.GetProperty("amountFinal").GetDecimal());
        Assert.Equal(2_000_000m, shown.GetProperty("insurancePayment").GetDecimal());   // 2,2 triệu - 200 nghìn khách trả thay

        var saved = await db.ROs.Include(r => r.Lines).FirstAsync(r => r.Id == ro.Id);
        Assert.Equal(3_200_000m, RoService.Revenue(saved));   // khách + bảo hiểm - giảm giá, không tính nội bộ
        Assert.Equal(1_200_000m, RoService.InvoiceTotals(saved).after);
    }

    [Fact]
    public async Task Tu_choi_mien_thuong_khi_khong_co_bao_hiem_va_tien_the_khong_kiem_duoc_so_du()
    {
        var plain = await SeedAsync(r => r.Lines.RemoveAll(l => l.ExpenseType != "ROREPAIR"));
        await using var db = Open();
        Assert.Equal("SerRO_UpdateStatusToPaidDL_InvalidInsuranceMienThuong",
            (await Ro(db).UpdateStatusToPaidAsync(new SerRoHeaderDto { ROID = plain.Id, InsuranceMienThuong = 5_000_000 }, "t")).ErrorCode);
        Assert.Equal("SerRO_UpdateStatusToPaidDL_InvalidAmountFromMC",
            (await Ro(db).UpdateStatusToPaidAsync(new SerRoHeaderDto { ROID = plain.Id, AmountFromMC = 1_100_000 }, "t")).ErrorCode);
        Assert.Equal(ROStatus.CheckEnd, (await db.ROs.AsNoTracking().FirstAsync(r => r.Id == plain.Id)).Status);
        Assert.Empty(await PaymentsAsync(plain.Id));
    }

    [Fact]
    public async Task Quyet_toan_thieu_ton_khong_thu_tien_va_khong_xuat_lai_phan_da_xuat()
    {
        int partId;
        await using (var db = Open())
        {
            var p = new Part { Code = "LOC", Name = "Lọc dầu", OnHand = 3, Quantity = 3, Price = 100_000 };
            db.Parts.Add(p); await db.SaveChangesAsync(); partId = p.Id;
        }
        var ro = await SeedAsync(r => r.Lines.Add(new RepairLine { Type = LineType.Part, Name = "Lọc dầu", PartId = partId, Quantity = 5, UnitPrice = 100_000 }));
        await using var d = Open();
        var (ok, msg, _, _) = await Inv(d).SettleAsync(ro.Id, PayMethod.Cash, null);
        Assert.False(ok); Assert.Contains("LOC", msg); Assert.Empty(await PaymentsAsync(ro.Id));

        d.StockOuts.Add(new StockOut { Code = "XK1", PartId = partId, PartName = "Lọc dầu", Quantity = 4, ROId = ro.Id }); await d.SaveChangesAsync();
        Assert.True((await Inv(d).SettleAsync(ro.Id, PayMethod.Cash, null)).ok);
        Assert.Equal(2, (await d.Parts.AsNoTracking().FirstAsync(p => p.Id == partId)).OnHand);   // chỉ xuất thêm 1
        Assert.False((await Inv(d).SettleAsync((await SeedAsync()).Id, (PayMethod)9, null)).ok);
    }

    [Fact]
    public async Task Cong_no_khach_va_bao_hiem_dung_han_muc_va_khong_thu_hai_lan()
    {
        var ro = await SeedAsync();
        await using var db = Open();
        var svc = Ro(db);
        SerInvoiceDebitDto D(decimal amt, string type) => new() { ROID = ro.Id, CusID = ro.CustomerId, DebitAmount = amt, DebitDate = DateTime.Today, DebitType = type, Note = "ghi chú" };
        Assert.Equal("SerRO_CreateInvoiceDebitDL_DebitAmountOver", (await svc.CreateInvoiceDebitAsync(D(1_100_001, "1"), "t")).ErrorCode);
        Assert.True((await svc.CreateInvoiceDebitAsync(D(400_000, "1"), "t")).Ok);
        Assert.True((await svc.CreateInvoiceDebitAsync(D(2_200_000, "2"), "t")).Ok);
        Assert.Equal("SerRO_CreateInvoiceDebitDL_ROExistCusDebit", (await svc.CreateInvoiceDebitAsync(D(1, "1"), "t")).ErrorCode);

        Assert.True((await svc.UpdateStatusToPaidAsync(new SerRoHeaderDto { ROID = ro.Id }, "t")).Ok);
        Assert.Equal([700_000m], await PaymentsAsync(ro.Id));   // phần còn lại đã ghi nợ

        var debt = await db.SerCusDebits.AsNoTracking().SingleAsync(x => x.DebitType == "1");
        Assert.Equal(400, (await svc.DeleteInvoiceDebitAsync(debt.Id)).HttpStatus);   // lệnh đã quyết toán theo khoản nợ
        var upd = D(400_000, "1"); upd.CusDebitID = debt.Id; upd.Note = null;
        Assert.True((await svc.UpdateInvoiceDebitAsync(upd, "t")).Ok);
        Assert.Equal("ghi chú", (await db.SerCusDebits.AsNoTracking().SingleAsync(x => x.Id == debt.Id)).Note);
        upd.DebitAmount = 100_000;
        Assert.False((await svc.UpdateInvoiceDebitAsync(upd, "t")).Ok);
    }

    [Fact]
    public async Task Thu_no_nhieu_lan_cung_luc_chi_nhan_mot_va_hai_man_cong_no_khop_nhau()
    {
        var ro = await SeedAsync();
        await using var db = Open();
        db.SerCusDebits.Add(new SerCusDebit { DealerCode = "VNN054", CusId = ro.CustomerId, DebitAmount = 2_000_000, DebitDate = DateTime.Today.AddDays(-3) });
        await db.SaveChangesAsync();
        SerDebitPaymentCreateDto P(decimal amt, int? cus = null) => new() { CusID = cus ?? ro.CustomerId, PaymentAmount = amt, PayDate = DateTime.Today };

        var hits = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Task.Run(async () => { await using var d = Open(); return (await new SerCusDebitPaymentService(d).CreateDLAsync(P(2_000_000), "VNN054", "t")).HttpStatus; })));
        Assert.Single(hits, x => x == 200);
        var pay = new SerCusDebitPaymentService(db);
        Assert.Equal(400, (await pay.CreateDLAsync(P(100_000, 999_999), "VNN054", "t")).HttpStatus);
        Assert.Equal(400, (await pay.CreateDLAsync(P(0.5m), "VNN054", "t")).HttpStatus);

        var first = await db.SerPayments.AsNoTracking().SingleAsync();
        Assert.Equal(400, (await pay.DeleteDebitDLAsync((await db.SerCusDebits.AsNoTracking().SingleAsync()).Id, "VNN054")).HttpStatus);
        Assert.Equal(200, (await pay.DeleteDLAsync(first.Id, "VNN054", "ketoan")).HttpStatus);
        Assert.Empty(await db.SerPayments.AsNoTracking().ToListAsync());
        Assert.Equal("ketoan", (await db.SerPayments.IgnoreQueryFilters().AsNoTracking().SingleAsync()).CancelledBy);   // còn dấu vết

        Assert.Equal(200, (await pay.CreateDLAsync(P(500_000), "VNN054", "t")).HttpStatus);
        Assert.EndsWith("-002", (await db.SerPayments.AsNoTracking().SingleAsync()).PaymentNo);
        var listed = System.Text.Json.JsonSerializer.SerializeToElement((await pay.SearchDLAsync("VNN054", null, null, "1", 0, 10)).Items[0]);
        var detail = System.Text.Json.JsonSerializer.SerializeToElement((await new SerCustomerCarService(db).GetCusDebitDetailAsync("VNN054", ro.CustomerId, 0, 10)).Data);
        Assert.Equal(1_500_000m, listed.GetProperty("deb").GetDecimal());
        Assert.Equal(1_500_000m, detail.GetProperty("summary").GetProperty("balance").GetDecimal());
    }

    [Fact]
    public async Task Boi_thuong_chi_gui_phan_bao_hiem_va_hoa_don_can_lenh_da_thanh_toan()
    {
        var ro = await SeedAsync(r => r.InsuranceMienThuong = 200_000);
        await using var db = Open();
        var integ = new NoIntegration();
        var svc = new RoService(db, integ);
        Assert.Contains("chưa thanh toán", (await svc.IssueEInvoiceAsync(ro.Id)).msg);
        Assert.True((await svc.FileInsuranceClaimAsync(ro.Id)).ok);
        Assert.Equal(2_000_000m, integ.Claimed);
        Assert.Equal(400, (await Ro(db).BuildPrintDataAsync(ro.Id, "Ser_ROInvoiceReceipt")).HttpStatus);
    }
}
