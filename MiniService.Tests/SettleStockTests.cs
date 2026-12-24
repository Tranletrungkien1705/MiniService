using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>Quyết toán là một giao dịch: kiểm tồn, trừ kho và phiếu thu cùng thành công hoặc cùng không có gì, ở cả ba cửa thu tiền.</summary>
public sealed class SettleStockTests : IDisposable
{
    private sealed class NoIntegration : IIntegrationService
    {
        public Task<EInvoiceResult> PushEInvoiceAsync(RepairOrder ro) => Task.FromResult(new EInvoiceResult(false, "Error", null, "tắt trong test"));
        public Task NotifyCustomerAsync(RepairOrder ro) => Task.CompletedTask;
        public Task<VehicleStatus> LookupVehicleAsync(string? plate, string? vin) => Task.FromResult(new VehicleStatus(false, false, null, null, null, false, false, null, null, null));
        public Task<ClaimResult> FileInsuranceClaimAsync(string? plate, decimal amount, string? description) => Task.FromResult(new ClaimResult(false, null, null, null));
        public Task<string?> EarnLoyaltyAsync(string? phone, string? name, decimal amount, string? refNo) => Task.FromResult<string?>(null);
    }

    private readonly string _file = Path.Combine(Path.GetTempPath(), $"ms-settle-{Guid.NewGuid():N}.db");
    public SettleStockTests() { using var db = Open(); db.Database.EnsureCreated(); }
    public void Dispose() { SqliteConnection.ClearAllPools(); File.Delete(_file); }

    private AppDbContext Open() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"DataSource={_file}").Options, new TenantContext());

    private static async Task<(bool ok, string? msg)> PayAsync(AppDbContext db, int door, int roId)
    {
        var svc = new RoService(db, new NoIntegration());
        if (door == 0) { var s = await new InventoryService(db, NullLogger<InventoryService>.Instance, svc).SettleAsync(roId, PayMethod.Cash, null); return (s.ok, s.msg); }
        if (door == 1) { var p = await new SerRoCanonicalService(db, svc).UpdateStatusToPaidAsync(new SerRoHeaderDto { ROID = roId }, "t"); return (p.Ok, p.Message); }
        return await svc.TransitionAsync(roId, ROStatus.Paid);
    }

    private async Task<(int a, int b)> PartsAsync(decimal a, decimal b)
    {
        await using var db = Open();
        var x = new Part { Code = "PT-A", Name = "Lọc dầu", Quantity = a, OnHand = (int)a, Price = 100_000, Cost = 60_000, DealerCode = "VNN054" };
        var y = new Part { Code = "PT-B", Name = "Má phanh", Quantity = b, OnHand = (int)b, Price = 200_000, Cost = 120_000, DealerCode = "VNN054" };
        db.Parts.AddRange(x, y); await db.SaveChangesAsync();
        return (x.Id, y.Id);
    }

    private async Task<int> RoAsync(params (int part, decimal qty)[] lines)
    {
        await using var db = Open();
        var n = await db.ROs.CountAsync() + 1;
        var cus = new Customer { Code = $"K{n}", Name = "Khách thử", DealerCode = "VNN054" };
        var ro = new RepairOrder
        {
            Code = $"RO{n}", DealerCode = "VNN054", Status = ROStatus.CheckEnd, Customer = cus,
            Car = new Car { Plate = $"30A-{n:000}.00", Customer = cus, DealerCode = "VNN054" },
            ReminderMaintanceDate = DateTime.Today.AddMonths(3), ReminderMaintanceKm = 9000, WorkDoneSoon = "Thay dầu",
            Lines = lines.Select(l => new RepairLine { Type = LineType.Part, Name = "Phụ tùng", PartId = l.part, Quantity = l.qty, UnitPrice = 100_000, VAT = 0 }).ToList()
        };
        db.ROs.Add(ro); await db.SaveChangesAsync();
        return ro.Id;
    }

    private async Task<decimal> StockAsync(int id) { await using var db = Open(); return PartStock.Qty(await db.Parts.SingleAsync(p => p.Id == id)); }

    [Fact]
    public async Task Muoi_luot_quyet_toan_cung_luc_mot_phieu_thu_va_tru_kho_mot_lan()
    {
        var (a, b) = await PartsAsync(10, 10);
        // Hai lệnh dùng chung hai phụ tùng nhưng khai ngược thứ tự.
        var ro1 = await RoAsync((a, 2), (b, 3)); var ro2 = await RoAsync((b, 1), (a, 4));
        var r = await Task.WhenAll(Enumerable.Range(0, 20).Select(i => Task.Run(async () =>
        {
            await using var db = Open();
            return (ro: i % 2, (await PayAsync(db, i / 2 % 3, i % 2 == 0 ? ro1 : ro2)).ok);
        })));
        Assert.Single(r, x => x.ro == 0 && x.ok);
        Assert.Single(r, x => x.ro == 1 && x.ok);

        await using var d = Open();
        Assert.Equal([500_000m, 500_000m], await d.Payments.OrderBy(p => p.ROId).Select(p => p.Amount).ToArrayAsync());
        Assert.Equal(4, await d.StockMoves.CountAsync());
        Assert.Equal(4, await d.StockOuts.CountAsync());
        Assert.Equal((4m, 6m), (await StockAsync(a), await StockAsync(b)));
    }

    [Theory]
    [InlineData(0), InlineData(1), InlineData(2)]
    public async Task Thieu_hang_khong_de_lai_phieu_thu_hay_dong_kho(int door)
    {
        var (a, b) = await PartsAsync(5, 1);
        var ro = await RoAsync((a, 2), (b, 4));
        await using (var db = Open())
        {
            var (ok, msg) = await PayAsync(db, door, ro);
            Assert.False(ok);
            Assert.Contains("PT-B cần 4, còn 1", msg);
            await db.SaveChangesAsync();   // không còn thay đổi nào treo lại để lần lưu sau ghi lén
        }
        await using var d = Open();
        Assert.False(await d.Payments.AnyAsync() || await d.StockMoves.AnyAsync() || await d.StockOuts.AnyAsync());
        Assert.Equal(ROStatus.CheckEnd, (await d.ROs.SingleAsync()).Status);
        Assert.Equal((5m, 1m), (await StockAsync(a), await StockAsync(b)));
    }

    /// <summary>Dòng chỉ gõ mã phụ tùng (không chọn từ danh mục) vẫn phải trừ kho khi thu tiền; thiếu hàng thì không thu.</summary>
    [Theory]
    [InlineData(0), InlineData(1), InlineData(2)]
    public async Task Dong_chi_go_ma_phu_tung_van_tru_kho(int door)
    {
        var (a, _) = await PartsAsync(5, 5);
        async Task<int> Typed(decimal qty)
        {
            var id = await RoAsync((a, qty));
            await using var db = Open();
            var l = await db.Lines.SingleAsync(x => x.ROId == id); l.PartId = null; l.ItemCode = " PT-A "; await db.SaveChangesAsync();
            return id;
        }
        var (first, second) = (await Typed(3), await Typed(3));
        await using (var db = Open()) { var (ok, msg) = await PayAsync(db, door, first); Assert.True(ok, msg); Assert.DoesNotContain("CHƯA trừ kho", msg); }
        Assert.Equal(2m, await StockAsync(a));
        await using (var db = Open()) { var (ok, msg) = await PayAsync(db, door, second); Assert.False(ok); Assert.Contains("PT-A cần 3, còn 2", msg); }
        Assert.Equal(2m, await StockAsync(a));
    }

    [Theory]
    [InlineData(0), InlineData(1), InlineData(2)]
    public async Task Lenh_da_xuat_mot_phan_chi_tru_phan_con_lai(int door)
    {
        var (a, b) = await PartsAsync(10, 10);
        var ro = await RoAsync((a, 3), (b, 2));
        await using (var db = Open())
        {
            // Phiếu mới xuất 1,5 (sổ StockOuts làm tròn thành 2) và dòng xuất cũ có trước sổ kho.
            var p = await db.Parts.SingleAsync(x => x.Id == a);
            PartStock.Move(db, p, -1.5m, StockMoveKind.Out, "XK-MOI", "kho", ro);
            db.StockOuts.Add(new StockOut { Code = "XK-MOI", PartId = a, PartName = p.Name, Quantity = 2, ROId = ro });
            db.StockOuts.Add(new StockOut { Code = "XK-CU", PartId = b, PartName = "Má phanh", Quantity = 2, ROId = ro });
            await db.SaveChangesAsync();
            var (ok, msg) = await PayAsync(db, door, ro);
            Assert.True(ok, msg);
        }
        Assert.Equal((7m, 10m), (await StockAsync(a), await StockAsync(b)));
    }

    [Fact]
    public async Task Bao_gia_co_giam_gia_sang_RO_thu_dung_tien()
    {
        var (a, _) = await PartsAsync(10, 10);
        await using var db = Open();
        var cus = new Customer { Code = "KBG", Name = "Khách báo giá", DealerCode = "VNN054" };
        var car = new Car { Plate = "30A-777.77", Customer = cus, DealerCode = "VNN054" };
        db.Cars.Add(car); await db.SaveChangesAsync();
        var quotes = new SerInvQuoteService(db);
        var q = await quotes.CreateAsync(new() { Ser_Inv_Quote = new() { DealerCode = "VNN054", CusID = cus.Id }, Lst_Ser_Inv_QuotePartItems = [new() { PartID = a, Quantity = 3, Price = 100_000, VAT = 10, DiscountRate = 20 }] }, "cv");
        Assert.True(q.Ok, q.Message);
        var conv = await quotes.ConvertToRoAsync(await db.SerInvQuotes.MaxAsync(x => x.Id), car.Id, "cv");
        Assert.True(conv.Ok, conv.Message);
        var ro = await db.ROs.SingleAsync();
        ro.Status = ROStatus.CheckEnd; await db.SaveChangesAsync();

        var (ok, msg) = await PayAsync(db, 0, ro.Id);
        Assert.True(ok, msg);
        Assert.Equal(264_000m, (await db.Payments.SingleAsync()).Amount);   // 3 x 100.000, giảm 20%, VAT 10%
        Assert.Equal(7m, await StockAsync(a));
    }
}
