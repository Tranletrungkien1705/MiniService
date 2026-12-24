using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;
using Xunit.Abstractions;

namespace MiniService.Tests;

/// <summary>Chỉ chạy khi có MINISERVICE_TEST_PG (chuỗi kết nối tới một database thử, xem harness/pg-check.sh).</summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public static readonly string? Conn = Environment.GetEnvironmentVariable("MINISERVICE_TEST_PG");
    public PostgresFactAttribute() { if (string.IsNullOrEmpty(Conn)) Skip = "Chưa đặt MINISERVICE_TEST_PG."; }

    [ModuleInitializer]
    internal static void Init() => AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);   // như Program.cs, phải đặt trước khi Npgsql nạp
}

/// <summary>Nhiều người thao tác cùng lúc trên PostgreSQL thật: SQLite khóa cả tệp nên không bắt được khóa chéo.</summary>
public class PostgresConcurrencyTests(ITestOutputHelper output)
{
    private static readonly int Rounds = int.TryParse(Environment.GetEnvironmentVariable("MINISERVICE_TEST_PG_ROUNDS"), out var n) ? n : 20;

    private sealed class Outside : IIntegrationService
    {
        public readonly ConcurrentDictionary<string, int> Invoices = new(), Points = new();
        public async Task<EInvoiceResult> PushEInvoiceAsync(RepairOrder ro)
        {
            Invoices.AddOrUpdate(ro.Code, 1, (_, k) => k + 1);
            await Task.Delay(20);
            return new(true, "Accepted", "TCT-" + ro.Code, null);
        }
        public Task<string?> EarnLoyaltyAsync(string? phone, string? name, decimal amount, string? refNo)
        {
            Points.AddOrUpdate(refNo!, 1, (_, k) => k + 1);
            return Task.FromResult<string?>("HV +1");
        }
        public Task NotifyCustomerAsync(RepairOrder ro) => Task.CompletedTask;
        public Task<VehicleStatus> LookupVehicleAsync(string? plate, string? vin) => throw new NotSupportedException();
        public Task<ClaimResult> FileInsuranceClaimAsync(string? plate, decimal amount, string? description) => throw new NotSupportedException();
    }

    private readonly Outside _out = new();
    private readonly ConcurrentBag<string> _faults = [];
    private int _calls, _conflicts;

    private static AppDbContext Open() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(PostgresFactAttribute.Conn + ";Maximum Pool Size=24;Timeout=60").Options, new TenantContext());

    /// <summary>Mỗi lượt một kết nối như một yêu cầu HTTP. Xung đột đồng thời là 409 (Program.cs), mọi lỗi khác là 500.</summary>
    private Task<bool> Call(Func<AppDbContext, Task<bool>> work) => Task.Run(async () =>
    {
        Interlocked.Increment(ref _calls);
        await using var db = Open();
        try { return await work(db); }
        catch (DbUpdateConcurrencyException) { Interlocked.Increment(ref _conflicts); return false; }
        catch (Exception ex) { _faults.Add(ex.GetBaseException().Message); return false; }
    });

    private Task<bool> Pay(int roId, int door) => Call(async db =>
    {
        var svc = new RoService(db, _out);
        if (door == 0) return (await new InventoryService(db, NullLogger<InventoryService>.Instance, svc).SettleAsync(roId, PayMethod.Cash, null)).ok;
        if (door == 1) return (await new SerRoCanonicalService(db, svc).UpdateStatusToPaidAsync(new SerRoHeaderDto { ROID = roId }, "tn")).Ok;
        return (await svc.TransitionAsync(roId, ROStatus.Paid)).ok;
    });

    private static async Task<(int a, int b)> PartsAsync(string tag, decimal qty)
    {
        await using var db = Open();
        Part New(string c) => new() { Code = $"{tag}-{c}", Name = c, Unit = "Cái", Quantity = qty, OnHand = (int)qty, Price = 100_000, Cost = 60_000, DealerCode = "VNN054" };
        var (a, b) = (New("A"), New("B"));
        db.Parts.AddRange(a, b); await db.SaveChangesAsync();
        return (a.Id, b.Id);
    }

    private static async Task<RepairOrder> RoAsync(string code, ROStatus status, params (int part, decimal qty)[] lines)
    {
        await using var db = Open();
        var cus = new Customer { Code = "K" + code, Name = "Khách thử", Phone = "0900000000", DealerCode = "VNN054" };
        var ro = new RepairOrder
        {
            Code = code, DealerCode = "VNN054", Status = status, Customer = cus, Car = new Car { Plate = code, Model = "Tucson", Customer = cus, DealerCode = "VNN054" },
            ReminderMaintanceDate = DateTime.Today.AddMonths(3), ReminderMaintanceKm = 9000, WorkDoneSoon = "Thay dầu", ExpectedDelivery = DateTime.Today.AddDays(9),
            Lines = lines.Select(l => new RepairLine { Type = LineType.Part, Name = "Phụ tùng", PartId = l.part, Quantity = l.qty, UnitPrice = 100_000, VAT = 0 })
                .Append(new RepairLine { Type = LineType.Labor, Name = "Công", Quantity = 1, UnitPrice = 50_000, VAT = 0, SerId = "S1", ItemCode = "S1" }).ToList()
        };
        db.ROs.Add(ro); await db.SaveChangesAsync();
        return ro;
    }

    private void Done(string what)
    {
        output.WriteLine($"{what}: {Rounds} vòng, {_calls} lượt gọi, {_conflicts} lượt 409, {_faults.Count} lỗi 500");
        Assert.True(_faults.IsEmpty, string.Join(" | ", _faults.Distinct().Take(5)));
    }

    private static string Tag(string p, int r) => $"{p}{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}{r}";

    [PostgresFact]
    public async Task Hai_muoi_luot_quyet_toan_mot_lenh()
    {
        int payments = 0, moves = 0, invoices = 0;
        for (var r = 0; r < Rounds; r++)
        {
            var tag = Tag("QT", r); var (a, b) = await PartsAsync(tag, 10);
            var ro = await RoAsync(tag, ROStatus.CheckEnd, (a, 2), (b, 3));
            var ok = await Task.WhenAll(Enumerable.Range(0, 20).Select(i => Pay(ro.Id, i % 3)));
            Assert.Single(ok, x => x);
            await using var db = Open();
            Assert.Equal(550_000m, (await db.Payments.SingleAsync(p => p.ROId == ro.Id)).Amount);
            Assert.Equal(2, await db.StockMoves.CountAsync(m => m.ROId == ro.Id));
            Assert.Equal((8m, 7m), (PartStock.Qty(await db.Parts.SingleAsync(p => p.Id == a)), PartStock.Qty(await db.Parts.SingleAsync(p => p.Id == b))));
            Assert.Equal("TCT-" + tag, (await db.ROs.SingleAsync(x => x.Id == ro.Id)).EInvoiceCode);
            Assert.Equal((1, 1), (_out.Invoices[tag], _out.Points[tag]));
            payments++; moves += 2; invoices += _out.Invoices[tag];
        }
        Done($"20 lượt quyết toán cùng lệnh ({payments} phiếu thu, {moves} dòng kho, {invoices} hóa đơn)");
    }

    /// <summary>Quyết toán, xuất kho theo phiếu, xuất/nhập tay và ghi nợ cùng lúc trên hai phụ tùng, một nửa lệnh khai ngược thứ tự. Kho cố ý không đủ cho tất cả.</summary>
    [PostgresFact]
    public async Task Quyet_toan_lan_xuat_kho_cung_phu_tung_dao_thu_tu()
    {
        int paid = 0, short_ = 0, moves = 0; decimal left = 0;
        for (var r = 0; r < Rounds; r++)
        {
            var tag = Tag("XK", r); var (a, b) = await PartsAsync(tag, 12);
            var ros = new List<RepairOrder>(); var slips = new List<(int id, string type)>();
            for (var i = 0; i < 8; i++)
            {
                var lines = i % 2 == 0 ? new[] { (a, 2m), (b, 2m) } : [(b, 2m), (a, 2m)];
                var ro = await RoAsync($"{tag}-{i}", ROStatus.HasRO, lines);
                await using var db = Open();
                if (i < 4)   // bốn lệnh có phiếu xuất chờ hoàn tất, sẽ hoàn tất đúng lúc đang quyết toán
                {
                    Assert.True((await new SerRoCanonicalService(db, new RoService(db, _out)).GetOrCreateStockOutOrderAsync(ro.Id, "kho")).Ok);
                    var order = await db.SerStockOutOrders.SingleAsync(x => x.ROId == ro.Id);
                    var made = await new SerInvStockOutService(db).CreateAsync(new() { Ser_Inv_StockOut = new() { StockOutOrderID = order.Id }, Lst_Ser_Inv_StockOutDetail = lines.Select(l => new SerInvStockOutDetailDto { PartID = l.Item1, Quantity = l.Item2, VAT = 0, PlanLocationID = "A1", ActualLocationID = "A1" }).ToList() }, "kho");
                    Assert.True(made.Ok, made.Message);
                    var slip = await db.SerInvStockOuts.OrderByDescending(x => x.Id).FirstAsync();
                    slips.Add((slip.Id, slip.StockOutType!));
                }
                await db.ROs.Where(x => x.Id == ro.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, ROStatus.CheckEnd));
                ros.Add(ro);
            }
            var work = new List<Task<bool>>();
            foreach (var (ro, i) in ros.Select((x, i) => (x, i))) { work.Add(Pay(ro.Id, i % 3)); work.Add(Pay(ro.Id, (i + 1) % 3)); }
            foreach (var (id, type) in slips) work.Add(Call(async db => (await new SerInvStockOutService(db).FinishAsync(new() { Ser_Inv_StockOut = new() { StockOutID = id } }, type == SerInvStockOutTypeCode.Service, "kho")).Ok));
            foreach (var p in new[] { b, a })
            {
                work.Add(Call(async db => (await new InventoryService(db, NullLogger<InventoryService>.Instance, new RoService(db, _out)).IssueStockAsync(p, 1, null, "xuất tay")).ok));
                work.Add(Call(async db => (await new InventoryService(db, NullLogger<InventoryService>.Instance, new RoService(db, _out)).ReceiveAsync(p, 1)).ok));
            }
            foreach (var ro in ros.Take(3)) work.Add(Call(async db => (await new SerRoCanonicalService(db, new RoService(db, _out)).CreateInvoiceDebitAsync(new() { ROID = ro.Id, CusID = ro.CustomerId, DebitAmount = 100_000, DebitDate = DateTime.Today, DebitType = "1" }, "tn")).Ok));
            await Task.WhenAll(work);

            await using var d = Open();
            foreach (var id in new[] { a, b })
            {
                var stock = PartStock.Qty(await d.Parts.SingleAsync(p => p.Id == id)); var ledger = await d.StockMoves.Where(m => m.PartId == id).SumAsync(m => m.Delta);
                Assert.True(stock >= 0m); Assert.Equal(12m + ledger, stock);
                left += stock;
            }
            foreach (var ro in ros)
            {
                var now = await d.ROs.SingleAsync(x => x.Id == ro.Id);
                var got = await d.Payments.Where(p => p.ROId == ro.Id).Select(p => p.Amount).ToListAsync();
                var issued = await PartStock.IssuedForRoAsync(d, ro.Id);
                moves += await d.StockMoves.CountAsync(m => m.ROId == ro.Id);
                if (now.Status == ROStatus.Paid)
                {
                    paid++;
                    Assert.Single(got);
                    Assert.Equal(450_000m, got.Sum() + await d.SerCusDebits.Where(x => x.ROId == ro.Id).SumAsync(x => x.DebitAmount));
                    Assert.Equal((2m, 2m), (issued[a], issued[b]));
                    Assert.Equal(1, _out.Invoices[ro.Code]);
                }
                else { short_++; Assert.Empty(got); Assert.False(_out.Invoices.ContainsKey(ro.Code)); Assert.True(issued.GetValueOrDefault(a) is 0m or 2m); }
            }
        }
        Done($"quyết toán lẫn xuất kho ({paid} lệnh thu tiền, {short_} lệnh bị chặn, {moves} dòng kho theo lệnh, tồn cuối cộng dồn {left:0})");
    }

    [PostgresFact]
    public async Task Hai_nguoi_duyet_mot_ho_so_bao_hanh()
    {
        var approved = 0;
        for (var r = 0; r < Rounds; r++)
        {
            var tag = Tag("BH", r); var ro = await RoAsync(tag, ROStatus.CheckEnd); int id;
            await using (var db = Open())
            {
                var rep = new SerROWarrantyReport { ROWNo = "W" + tag, DealerCode = "VNN054", ROId = ro.Id, RONo = tag, CusId = ro.CustomerId, CarId = ro.CarId, CreatedBy = "cv", Creator = "cv", WarrantyStatus = SerWarrantyStatusCode.Sent, CreatedDate = DateTime.Now.AddDays(-1) };
                db.SerROWarrantyReports.Add(rep); await db.SaveChangesAsync(); id = rep.Id;
            }
            var ok = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => Call(async db => i % 3 == 2
                ? (await new SerROWarrantyReportNPPService(db).RejectHQAsync(new() { ROWID = id, DealerCode = "VNN054", Note = "không đạt" }, "npp" + i)).Ok
                : (await new SerROWarrantyReportNPPService(db).AcceptHQAsync(new() { ROWID = id, ApprovedDate = DateTime.Today }, "npp" + i)).Ok)));
            Assert.Single(ok, x => x);
            await using var d = Open();
            Assert.Equal(1, await d.SerROWarrantyReportTransactions.CountAsync(t => t.ROWId == id));
            approved++;
        }
        Done($"duyệt bảo hành 6 người ({approved} hồ sơ, mỗi hồ sơ một kết quả)");
    }

    [PostgresFact]
    public async Task Phat_hanh_hoa_don_trung()
    {
        for (var r = 0; r < Rounds; r++)
        {
            var tag = Tag("HD", r); var ro = await RoAsync(tag, ROStatus.Paid);
            var ok = await Task.WhenAll(Enumerable.Range(0, 10).Select(i => Call(async db =>
                i % 2 == 0 ? (await new RoService(db, _out).IssueEInvoiceAsync(ro.Id)).ok : (await new RoService(db, _out).ReissueEInvoiceAsync(ro.Id)).ok)));
            Assert.Single(ok, x => x);
            Assert.Equal(1, _out.Invoices[tag]);
        }
        Done($"phát hành hóa đơn 10 lượt ({_out.Invoices.Values.Sum()} hóa đơn)");
    }

    [PostgresFact]
    public async Task Dat_trung_khoang()
    {
        int cav; await using (var db = Open())
        {
            var c = new SerCavity { CavityNo = Tag("KH", 0), CavityName = "Khoang thử", DealerCode = "VNN054", IsActive = "1" };
            db.SerCavities.Add(c); await db.SaveChangesAsync(); cav = c.Id;
        }
        var start = DateTime.Today.AddDays(2).AddHours(8);
        for (var r = 0; r < Rounds; r++)
        {
            var ids = new List<int>(); var from = start.AddMinutes(r * 5);
            for (var i = 0; i < 6; i++) ids.Add((await RoAsync(Tag("KG", i), ROStatus.HasRO)).Id);
            var ok = await Task.WhenAll(ids.Select(id => Call(async db =>
                (await new SerAssignmentWorkService(db).CreateDLAsync(new SerAssignmentWorkDto { ROID = id, SCCPlanStartDTime = from, SCCPlanFinishDTime = from.AddMinutes(5), SCCCavityID = cav }, "VNN054", "qd")).Ok)));
            Assert.Single(ok, x => x);
        }
        await using var d = Open();
        Assert.Equal(Rounds, await d.SerAssignmentWorks.CountAsync(x => x.SCCCavityID == cav));
        Done($"đặt trùng khoang 6 lệnh ({Rounds} lịch)");
    }
}
