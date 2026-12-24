using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>Sổ kho: mỗi lỗi mất tồn hoặc sai tiền đã tìm thấy có một kiểm tra ở đây.</summary>
public sealed class StockLedgerTests : IDisposable
{
    private readonly SqliteConnection _cn = new("DataSource=:memory:");
    private readonly AppDbContext db;
    private readonly InventoryService inv;
    private readonly SerInvStockOutService outs;
    private readonly SerInvStockInService ins;
    private readonly SerMstPartService partSvc;
    private readonly SerInvQuoteService quotes;

    public StockLedgerTests()
    {
        _cn.Open();
        db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_cn).Options, new TenantContext());
        Seeder.SeedAsync(db).GetAwaiter().GetResult();
        inv = new InventoryService(db, NullLogger<InventoryService>.Instance, new PonytailReviewFixTests.StubRoService());
        outs = new SerInvStockOutService(db);
        ins = new SerInvStockInService(db);
        partSvc = new SerMstPartService(db);
        quotes = new SerInvQuoteService(db);
    }

    public void Dispose() { db.Dispose(); _cn.Dispose(); }

    private static JsonElement J(object? o) => JsonSerializer.SerializeToElement(o, new JsonSerializerOptions(JsonSerializerDefaults.Web) { ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles });

    private async Task<Part> NewPart(string code, decimal qty, decimal price = 100_000m, decimal cost = 60_000m)
    {
        var (ok, msg, id) = await inv.CreatePartAsync(new Part { Code = code, Name = "PT " + code, Price = price, Cost = cost, Quantity = qty, DealerCode = "VNN054", LocationCode = "K1-A01" });
        Assert.True(ok, msg);
        return await db.Parts.SingleAsync(p => p.Id == id);
    }

    private async Task<RepairOrder> NewRo(Part p, decimal qty)
    {
        var car = await db.Cars.FirstAsync(c => c.DealerCode == "VNN054");
        var ro = new RepairOrder
        {
            Code = "RO-" + Guid.NewGuid().ToString("N")[..8], DealerCode = "VNN054", CarId = car.Id, CustomerId = car.CustomerId, PlateNo = car.Plate, Status = ROStatus.CheckEnd,
            Lines = [new RepairLine { Type = LineType.Part, PartId = p.Id, ItemCode = p.Code, Name = p.Name, Quantity = qty, UnitPrice = p.Price, VAT = 10 }]
        };
        db.ROs.Add(ro); await db.SaveChangesAsync();
        return ro;
    }

    private async Task<int> NewOrder(RepairOrder ro)
    {
        var o = new SerStockOutOrder { OrderNo = "PX-" + ro.Code, DealerCode = "VNN054", ROId = ro.Id, RONo = ro.Code, StockOutType = SerInvStockOutTypeCode.Service, Status = "CRE" };
        db.SerStockOutOrders.Add(o); await db.SaveChangesAsync();
        return o.Id;
    }

    private static SerInvStockOutRequestDto OutReq(int orderId, int partId, decimal qty, int? id = null, decimal? price = null) => new()
    {
        Ser_Inv_StockOut = new() { StockOutID = id, DealerCode = "VNN054", StockOutOrderID = orderId, StockOutType = SerInvStockOutTypeCode.Service },
        Lst_Ser_Inv_StockOutOrderStockOut = [new() { StockOutOrderID = orderId }],
        Lst_Ser_Inv_StockOutDetail = [new() { PartID = partId, Quantity = qty, Price = price, VAT = 10, PlanLocationID = "K1-A01", ActualLocationID = "K1-A01", BalanceLocationID = "K1-A01" }]
    };

    private async Task<SerApiResult<object>> Issue(int orderId, int partId, decimal qty, decimal? price = null)
    {
        var c = await outs.CreateAsync(OutReq(orderId, partId, qty, null, price), "kho");
        if (!c.Ok) return c;
        var id = await db.SerInvStockOuts.MaxAsync(x => x.Id);
        var e = await outs.ExecutingServiceAsync(OutReq(orderId, partId, qty, id, price), "kho");
        return e.Ok ? await outs.FinishAsync(OutReq(orderId, partId, qty, id, price), true, "kho") : e;
    }

    private async Task<decimal> Stock(int id) => PartStock.Qty(await db.Parts.AsNoTracking().SingleAsync(p => p.Id == id));

    private async Task<SerApiResult<object>> Receive(Part p, decimal qty, decimal price, string supplier = "SUP01", int? orderPartId = null, decimal vat = 10)
    {
        var c = await ins.CreateAsync(new SerInvStockInRqDto
        {
            Ser_Inv_StockIn = new() { DealerCode = "VNN054", SupplierID = supplier, OrderPartId = orderPartId },
            Lst_Ser_Inv_StockInDetail = [new() { PartID = p.Id, Quantity = qty, Price = price, VAT = vat, PlanLocationCode = "K1-A01", ActualLocationID = "K1-A01" }]
        }, "kho");
        return c.Ok ? await ins.StatusUpdateToFinishedAsync(null, await db.SerInvStockIns.MaxAsync(x => x.Id), "kho") : c;
    }

    [Fact]
    public async Task Quyet_toan_khong_tru_lai_phan_da_xuat_phieu()
    {
        var p = await NewPart("SL-1", 10);
        var ro = await NewRo(p, 3);
        var r = await Issue(await NewOrder(ro), p.Id, 2);
        Assert.True(r.Ok, r.Message);
        Assert.Equal(8m, await Stock(p.Id));

        var s = await inv.SettleAsync(ro.Id, PayMethod.Cash, null);
        Assert.True(s.ok, s.msg);
        Assert.Equal(7m, await Stock(p.Id));   // chỉ xuất nốt 1 cái còn thiếu
        Assert.False((await inv.SettleAsync(ro.Id, PayMethod.Cash, null)).ok);
        Assert.Equal(1, await db.Payments.CountAsync(x => x.ROId == ro.Id));
        Assert.Equal(-3m, (await db.StockMoves.Where(m => m.ROId == ro.Id).Select(m => m.Delta).ToListAsync()).Sum());
    }

    [Fact]
    public async Task Quyet_toan_thieu_ton_phai_noi_ro_thieu_gi()
    {
        var p = await NewPart("SL-2", 1);
        var ro = await NewRo(p, 4);
        var s = await inv.SettleAsync(ro.Id, PayMethod.Cash, null);
        Assert.False(s.ok);   // đã chốt: thiếu tồn thì không cho quyết toán
        Assert.Contains("SL-2 cần 4, còn 1", s.msg);
        Assert.Equal(1m, await Stock(p.Id));
        Assert.Equal(0, await db.Payments.CountAsync(x => x.ROId == ro.Id));
    }

    [Fact]
    public async Task Hai_nguoi_nhap_xuat_va_thu_tien_cung_luc_khong_mat_so()
    {
        var file = Path.Combine(Path.GetTempPath(), $"mslock-{Guid.NewGuid():N}.db");
        try
        {
            AppDbContext Open() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={file}").Options, new TenantContext());
            int partId, roId;
            await using (var a = Open())
            {
                await a.Database.EnsureCreatedAsync();
                var cus = new Customer { Code = "KH", Name = "Khách" }; a.Customers.Add(cus); await a.SaveChangesAsync();
                var car = new Car { Plate = "30A-1", CustomerId = cus.Id }; a.Cars.Add(car);
                var p = new Part { Code = "LOCK", Name = "Khóa", Quantity = 100, OnHand = 100 }; a.Parts.Add(p); await a.SaveChangesAsync();
                var ro = new RepairOrder { Code = "RO-L", Status = ROStatus.CheckEnd, CarId = car.Id, CustomerId = cus.Id, Lines = [new RepairLine { Type = LineType.Part, PartId = p.Id, Name = "x", Quantity = 5, UnitPrice = 1000 }] };
                a.ROs.Add(ro); await a.SaveChangesAsync();
                partId = p.Id; roId = ro.Id;
            }
            InventoryService Svc(AppDbContext c) => new(c, NullLogger<InventoryService>.Instance, new PonytailReviewFixTests.StubRoService());
            var work = Enumerable.Range(0, 8).Select(i => Task.Run(async () =>
            {
                await using var c = Open();
                Assert.True((await Svc(c).ReceiveAsync(partId, 10)).ok);
            })).Concat(Enumerable.Range(0, 4).Select(i => Task.Run(async () =>
            {
                await using var c = Open();
                await Svc(c).SettleAsync(roId, PayMethod.Cash, null);
            })));
            await Task.WhenAll(work);
            await using var b = Open();
            Assert.Equal(175m, PartStock.Qty(await b.Parts.SingleAsync(p => p.Id == partId)));   // 100 + 80 - 5
            Assert.Equal(1, await b.Payments.CountAsync(p => p.ROId == roId));
        }
        finally { SqliteConnection.ClearAllPools(); File.Delete(file); }
    }

    [Fact]
    public async Task Nhap_xuat_nhanh_doi_du_cac_cot_ton_va_chan_so_qua_lon()
    {
        var p = await NewPart("SL-3", 5);
        Assert.True((await inv.ReceiveAsync(p.Id, 7)).ok);
        Assert.False((await inv.ReceiveAsync(p.Id, int.MaxValue)).ok);
        var x = await db.Parts.AsNoTracking().SingleAsync(q => q.Id == p.Id);
        Assert.Equal((12m, 12m, 12m, 12), (x.Quantity, x.InStockQuantity, x.CouldUseQuantity, x.OnHand));

        // Tính lại cân đối không được xóa phần vừa nhập
        await new SerInvStockBalanceService(db).RecalculateAsync("VNN054", null, "kho");
        Assert.Equal(12m, await Stock(p.Id));
    }

    [Fact]
    public async Task Mot_lenh_chi_xuat_du_so_luong_va_gia_lay_theo_RO()
    {
        var p = await NewPart("SL-4", 50);
        var ro = await NewRo(p, 5);
        var order = await NewOrder(ro);
        var r = await Issue(order, p.Id, 3, price: 1m);
        Assert.True(r.Ok, r.Message);
        Assert.Equal(100_000m, await db.SerInvStockOutDetails.Where(d => d.PartId == p.Id).Select(d => d.Price).SingleAsync());
        Assert.False((await Issue(order, p.Id, 3)).Ok);
        Assert.True((await Issue(order, p.Id, 2)).Ok);
        Assert.False((await Issue(order, p.Id, 1)).Ok);
        Assert.Equal(45m, await Stock(p.Id));
    }

    [Fact]
    public async Task Lenh_giu_hang_chan_RO_khac_va_nha_ra_khi_da_xuat()
    {
        var p = await NewPart("SL-5", 5);
        var first = await NewRo(p, 4);
        var second = await NewRo(p, 4);
        db.SerInvStockOutOrders.Add(new SerInvStockOutOrder { DealerCode = "VNN054", StockOutOrderNo = "LXK-T1", ROID = first.Id, RONo = first.Code, Details = [new() { PartID = p.Id, PartCode = p.Code, OrderQuantity = 4 }] });
        await db.SaveChangesAsync();
        var reqId = await db.SerInvStockOutOrders.MaxAsync(x => x.Id);

        var blocked = await Issue(await NewOrder(second), p.Id, 4);
        Assert.False(blocked.Ok);
        Assert.Contains("đang giữ", blocked.Message);

        // Mở phiếu xuất từ chính lệnh của tablet, không phải lệnh cùng số ID ở bảng khác
        var open = await outs.GetByRequestIdForCreateAsync(reqId, "kho");
        Assert.True(open.Ok, open.Message);
        var orderId = await db.SerStockOutOrders.Where(o => o.ROId == first.Id).Select(o => o.Id).SingleAsync();
        var done = await Issue(orderId, p.Id, 4);
        Assert.True(done.Ok, done.Message);
        var req = await db.SerInvStockOutOrders.AsNoTracking().Include(o => o.Details).SingleAsync(o => o.Id == reqId);
        Assert.Equal(("7", 4m), (req.Status, req.Details[0].SOQuantity));

        // Hoàn tác: tồn trở lại, lệnh mở lại, sổ kho còn đủ hai chiều
        var id = await db.SerInvStockOuts.MaxAsync(x => x.Id);
        var rej = await outs.RejectAsync(id, "nhầm", "kho");
        Assert.True(rej.Ok, rej.Message);
        Assert.Equal(5m, await Stock(p.Id));
        Assert.Equal("1", (await db.SerInvStockOutOrders.AsNoTracking().SingleAsync(o => o.Id == reqId)).Status);
        var moves = await db.StockMoves.Where(m => m.PartId == p.Id && m.ROId == first.Id).OrderBy(m => m.Id).ToListAsync();
        Assert.Equal((-4m, 0m, 5m), (moves[0].Delta, moves.Sum(m => m.Delta), moves[^1].Balance));
    }

    [Fact]
    public async Task Import_danh_muc_thieu_cot_giu_nguyen_ton_va_gia_von()
    {
        var p = await NewPart("SL-6", 30);
        var r = await partSvc.ImportAsync([new() { PartCode = "SL-6", VieName = "Tên mới", Price = 120_000m }], "MASTER", null, "kho");
        Assert.True(r.Ok, r.Message);
        var x = await db.Parts.AsNoTracking().SingleAsync(q => q.Id == p.Id);
        Assert.Equal(("Tên mới", 120_000m, 60_000m, 30m, 30), (x.Name, x.Price, x.Cost, x.Quantity, x.OnHand));
    }

    [Fact]
    public async Task Phu_tung_con_ton_khong_xoa_duoc()
    {
        var p = await NewPart("SL-7", 2);
        Assert.False((await partSvc.DeleteAsync(p.Id)).Ok);
        Assert.False((await new SerInvStockBalanceService(db).DeleteAsync(p.Id, "VNN054", "kho")).Ok);
        Assert.Equal(2m, await Stock(p.Id));
        Assert.True((await inv.IssueStockAsync(p.Id, 2, null, "hủy hàng hỏng")).ok);
        Assert.False((await partSvc.DeleteAsync(p.Id)).Ok);   // đã có phiếu xuất
    }

    [Fact]
    public async Task Bao_gia_sang_RO_giu_giam_gia_dung_khach_va_khong_xuat_hai_lan()
    {
        var p = await NewPart("SL-8", 20, price: 200_000m);
        var car = await db.Cars.FirstAsync(c => c.DealerCode == "VNN054");
        async Task<int> Quote(decimal disc)
        {
            var q = await quotes.CreateAsync(new() { Ser_Inv_Quote = new() { DealerCode = "VNN054", CusID = car.CustomerId }, Lst_Ser_Inv_QuotePartItems = [new() { PartID = p.Id, Quantity = 2, DiscountRate = disc }] }, "cv");
            Assert.True(q.Ok, q.Message);
            return await db.SerInvQuotes.MaxAsync(x => x.Id);
        }

        var q1 = await Quote(50);
        var other = new Customer { Code = "KH-SL8", Name = "Khách khác", DealerCode = "VNN054" };
        db.Customers.Add(other); await db.SaveChangesAsync();
        var otherCar = new Car { Plate = "30A-888.08", CustomerId = other.Id, DealerCode = "VNN054" };
        db.Cars.Add(otherCar); await db.SaveChangesAsync();
        Assert.False((await quotes.ConvertToRoAsync(q1, otherCar.Id, "cv")).Ok);
        var conv = await quotes.ConvertToRoAsync(q1, car.Id, "cv");
        Assert.True(conv.Ok, conv.Message);
        Assert.Equal(100_000m, await db.Lines.Where(l => l.PartId == p.Id).Select(l => l.UnitPrice).SingleAsync());
        Assert.False((await quotes.CreateStockOutOrderAsync(q1, "cv")).Ok);

        var q2 = await Quote(0);
        db.SerInvStockOuts.Add(new SerInvStockOut { StockOutNo = "XK-SL8", DealerCode = "VNN054", QuoteId = q2, Status = SerInvStockOutStatusCode.Finished });
        await db.SaveChangesAsync();
        Assert.Contains("đã có phiếu xuất", (await quotes.ConvertToRoAsync(q2, car.Id, "cv")).Message);
    }

    [Fact]
    public async Task Gia_von_binh_quan_va_huy_phieu_nhap_tra_lai_gia_von_cong_no()
    {
        var p = await NewPart("SL-9", 10, cost: 100_000m);
        var r = await Receive(p, 10, 200_000m);
        Assert.True(r.Ok, r.Message);
        Assert.Equal(150_000m, await db.Parts.AsNoTracking().Where(x => x.Id == p.Id).Select(x => x.Cost).SingleAsync());
        var si = await db.SerInvStockIns.AsNoTracking().OrderByDescending(x => x.Id).FirstAsync();
        var debt = await ins.CreateCusDebitAsync(new() { StockInID = si.Id, SupplierID = "SUP01", DebitAmount = 1_000_000m, DebitDate = DateTime.Today }, "kt");
        Assert.True(debt.Ok, debt.Message);
        var supId = await db.SerMstSuppliers.Where(s => s.SupplierID == "SUP01").Select(s => s.Id).SingleAsync();
        Assert.Equal(supId, await db.SerCusDebits.Where(d => d.StockInID == si.Id).Select(d => d.SupplierID).SingleAsync());

        Assert.True((await ins.RejectAsync(si.Id, "nhập nhầm", "kho")).Ok);
        var x = await db.Parts.AsNoTracking().SingleAsync(q => q.Id == p.Id);
        Assert.Equal((10m, 100_000m), (x.Quantity, x.Cost));
        Assert.Equal(0m, await db.SerCusDebits.Where(d => d.StockInID == si.Id).Select(d => d.DebitAmount).SingleAsync());
    }

    [Fact]
    public async Task Phieu_nhap_chan_gia_am_nha_cung_cap_ngung_va_ma_ngoai_don()
    {
        var p = await NewPart("SL-10", 1);
        var q = await NewPart("SL-11", 1);
        Assert.False((await Receive(p, 1, -5m)).Ok);
        Assert.False((await Receive(p, 1, 5m, vat: -10)).Ok);
        Assert.False((await Receive(p, 1, 5m, supplier: "KHONG-CO")).Ok);
        var order = new SerOrderPart { OrderPartNo = "DH-SL", DealerCode = "VNN054", SupplierID = "SUP01", OrderPartStatus = "P", Details = [new() { OrderPartNo = "DH-SL", PartId = p.Id, QtyOrd = 5, QtyAppr = 5 }] };
        db.SerOrderParts.Add(order); await db.SaveChangesAsync();
        Assert.Contains("chưa được duyệt", (await Receive(p, 1, 5m, orderPartId: order.Id)).Message);
        order.OrderPartStatus = "F"; await db.SaveChangesAsync();
        Assert.Contains("không có trong đơn", (await Receive(q, 1, 5m, orderPartId: order.Id)).Message);
        Assert.Contains("nhà cung cấp", (await Receive(p, 1, 5m, supplier: "SUP02", orderPartId: order.Id)).Message);
        Assert.True((await Receive(p, 2, 5m, orderPartId: order.Id)).Ok);
    }

    [Fact]
    public async Task Tra_nha_cung_cap_phai_co_phieu_nhap_that_va_chi_tien_khong_vuot_no()
    {
        var p = await NewPart("SL-12", 5);
        var svc = new SerSupplierPaymentService(db);
        SerSupplierPaymentRqDto Rq(int stockIn, decimal? price = null) => new()
        {
            Ser_SupplierPayment = new() { SupplierID = "SUP01", DealerCode = "VNN054" },
            Lst_Ser_SupplierPaymentDtl = [new() { PartID = p.Id, StockInID = stockIn, QtyPay = 1, Price = price }]
        };
        Assert.False((await svc.CreateDLAsync(Rq(999_999), "kho")).Ok);
        Assert.True((await Receive(p, 5, 50_000m)).Ok);
        var si = await db.SerInvStockIns.MaxAsync(x => x.Id);
        Assert.False((await svc.CreateDLAsync(Rq(si, -1), "kho")).Ok);
        Assert.True((await ins.CreateCusDebitAsync(new() { StockInID = si, SupplierID = "SUP01", DebitAmount = 275_000m, DebitDate = DateTime.Today }, "kt")).Ok);
        var c = await svc.CreateDLAsync(Rq(si), "kho");
        Assert.True(c.Ok, c.Message);
        var no = await db.SerSupplierPayments.OrderByDescending(x => x.Id).Select(x => x.SupplierPaymentNo).FirstAsync();
        Assert.True((await svc.ApproveDLAsync(no, "ql")).Ok);
        Assert.Equal(9m, await Stock(p.Id));
        Assert.Equal(220_000m, await db.SerCusDebits.Where(d => d.StockInID == si).Select(d => d.DebitAmount).SingleAsync());

        var supId = await db.SerMstSuppliers.Where(s => s.SupplierID == "SUP01").Select(s => s.Id).SingleAsync();
        var over = await new SerSupplierDebitPaymentService(db).CreateDLAsync(new() { SupplierID = supId, PaymentAmount = 9_000_000_000m, PayDate = DateTime.Today }, "VNN054", "kt");
        Assert.Contains("lớn hơn số còn nợ", over.Message);
    }

    [Fact]
    public async Task Tra_hang_chi_giam_no_mot_lan_phan_du_nha_cung_cap_no_lai()
    {
        var p = await NewPart("SL-12B", 5);
        Assert.True((await Receive(p, 5, 50_000m)).Ok);
        var si = await db.SerInvStockIns.MaxAsync(x => x.Id);
        Assert.True((await ins.CreateCusDebitAsync(new() { StockInID = si, SupplierID = "SUP01", DebitAmount = 30_000m, DebitDate = DateTime.Today }, "kt")).Ok);
        var svc = new SerSupplierPaymentService(db);
        var before = (await db.SerCusDebits.Where(d => d.DebitType == "3").Select(d => d.DebitAmount).ToListAsync()).Sum();
        Assert.True((await svc.CreateDLAsync(new() { Ser_SupplierPayment = new() { SupplierID = "SUP01", DealerCode = "VNN054" }, Lst_Ser_SupplierPaymentDtl = [new() { PartID = p.Id, StockInID = si, QtyPay = 1 }] }, "kho")).Ok);
        Assert.True((await svc.ApproveDLAsync(await db.SerSupplierPayments.OrderByDescending(x => x.Id).Select(x => x.SupplierPaymentNo).FirstAsync(), "ql")).Ok);
        Assert.Equal(0m, await db.SerCusDebits.Where(d => d.StockInID == si).Select(d => d.DebitAmount).SingleAsync());
        Assert.Equal(before - 55_000m, (await db.SerCusDebits.Where(d => d.DebitType == "3").Select(d => d.DebitAmount).ToListAsync()).Sum());
    }

    [Fact]
    public async Task Bang_gia_den_ngay_moi_doi_gia_ban()
    {
        var p = await NewPart("SL-13", 1);
        var svc = new SerInvPartPriceService(db);
        Assert.True((await svc.CreateAsync(new() { PartID = p.Id, DealerCode = "VNN054", Price = 777_000m, DateEffect = DateTime.Today.AddDays(5) }, null, "ql")).Ok);
        Assert.Equal(100_000m, await db.Parts.Where(x => x.Id == p.Id).Select(x => x.Price).SingleAsync());
        Assert.True((await svc.CreateAsync(new() { PartID = p.Id, DealerCode = "VNN054", Price = 555_000m, DateEffect = DateTime.Today }, null, "ql")).Ok);
        Assert.Equal(555_000m, await db.Parts.AsNoTracking().Where(x => x.Id == p.Id).Select(x => x.Price).SingleAsync());
    }

    [Fact]
    public async Task Bao_cao_nhap_xuat_ton_khop_ton_that_va_khong_VAT()
    {
        var p = await NewPart("SL-14", 10, cost: 100_000m);
        Assert.True((await Receive(p, 10, 100_000m)).Ok);
        var today = DateTime.Today.ToString("yyyy-MM-dd");
        var r = await new TurboBWave3SerInventoryReportInOutBalanceService(db).SearchDLAsync("VNN054", today, today);
        var row = J(r.Data).GetProperty("lst_Ser_InventoryReport_InOutBalance").EnumerateArray().Single(x => x.GetProperty("partCode").GetString() == "SL-14");
        Assert.Equal((10m, 10m, 20m, 2_000_000m), (row.GetProperty("sld").GetDecimal(), row.GetProperty("sln").GetDecimal(), row.GetProperty("slc").GetDecimal(), row.GetProperty("tgc").GetDecimal()));
    }

    [Fact]
    public async Task Loai_phu_tung_dang_dung_khong_xoa_duoc()
    {
        var type = await db.Parts.Where(p => p.PartTypeID != null && p.PartTypeID != "").Select(p => p.PartTypeID).FirstAsync();
        Assert.Equal(409, (await new SerMstPartTypeService(db).DeleteAsync(type, null)).HttpStatus);
    }

    [Fact]
    public async Task Don_dat_hang_chan_gia_am_va_noi_dung_tinh_trang_nhap()
    {
        var p = await NewPart("SL-15", 1);
        var svc = new SerOrderPartService(db);
        SerOrderPartRqDto Rq(decimal price) => new()
        {
            Ser_Order_Part = new() { DealerCode = "VNN054", SupplierID = "SUP01", PartGroupID = "PT01", DeliveryFormCode = "1", DeliveryLocationCode = "KHO01", OrderSuppierNo = "NCC-1", RequestSuppierDate = DateTime.Today, ResponseSuppierDate = DateTime.Today },
            Lst_Ser_Order_PartDtl = [new() { PartID = p.Id, QtyOrd = 3, QtyAppr = 3, Price = price }]
        };
        Assert.False((await svc.CreateAsync(Rq(-1), "kho")).Ok);
        Assert.True((await svc.CreateAsync(Rq(1000), "kho")).Ok);
        var o = await db.SerOrderParts.OrderByDescending(x => x.Id).FirstAsync();
        Assert.Equal(DateTime.Today, o.RequestSuppierDate);
        Assert.False((await svc.ApproveTstAsync(o.OrderPartNo, null, "ql")).Ok);
        var rq = Rq(1000); rq.Ser_Order_Part!.OrderPartNo = o.OrderPartNo;
        var a = await svc.ApproveAsync(rq, "ql");
        Assert.True(a.Ok, a.Message);
        Assert.Contains("chờ nhập kho", J(a.Data).GetProperty("header").GetProperty("orderPartStatusName").GetString());
    }
}
