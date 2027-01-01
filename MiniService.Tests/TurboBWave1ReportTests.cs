using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniService.Controllers;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>
/// Unit &amp; Integration tests Turbo-B Wave 1 — 14 Report Controllers (35 actions):
/// Dashboard, ReportKPI, ReportROByDate, RptAbilitySupplyParts, RptCorrectRepairRate,
/// RptDMSSerChartThongKeBaoHanh (ByArea, ByDealer, ByModelB, ByMonth),
/// RptDMSSerChiTieuDaiLy, RptDMSSerDealerNetPricePart, RptDMSSerPartsOrderDetail,
/// RptDMSSerRptDMSClaim, RptDMSSerThongKeBaoHanhTheoModel.
/// </summary>
public class TurboBWave1ReportTests
{
    private sealed record TestEnv(AppDbContext Db, SqliteConnection Cn) : IDisposable
    {
        public void Dispose()
        {
            Db.Dispose();
            Cn.Dispose();
        }
    }

    private static TestEnv CreateEnv(DateTime? capturedNow = null)
    {
        var now = capturedNow ?? DateTime.Now;
        var cn = new SqliteConnection("DataSource=:memory:");
        cn.Open();
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(cn).Options;
        var db = new AppDbContext(opts, new TenantContext());
        Seeder.SeedAsync(db).GetAwaiter().GetResult();

        // Bổ sung dữ liệu liên đại lý (VNN054 vs VNN001) để test cross-dealer & bảo hành/khiếu nại/đơn hàng
        var cus54 = db.Customers.First(c => c.DealerCode == "VNN054");
        var car54 = db.Cars.First(c => c.DealerCode == "VNN054");

        var cus01 = new Customer
        {
            Code = "KH-TB1-001", Name = "Lê Minh Cầu Diễn", Phone = "0988000001",
            DealerCode = "VNN001", IsActive = "1", CreatedBy = "test"
        };
        db.Customers.Add(cus01);
        db.SaveChanges();

        var car01 = new Car
        {
            Plate = "29A-999.01", Model = "Hyundai SantaFe 2024", ModelCode = "SANTAFE24",
            TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai", Year = 2024, Vin = "KMHSF240001",
            DealerCode = "VNN001", CustomerId = cus01.Id,
            WarrantyRegistrationDate = now.Date.AddMonths(-6),
            WarrantyExpiresDate = now.Date.AddYears(2),
            IsActive = "1", CreatedBy = "test"
        };
        db.Cars.Add(car01);
        db.SaveChanges();

        var ro54 = new RepairOrder
        {
            Code = "RO-TB1-REPAIR-54", DealerCode = "VNN054", CarId = car54.Id, CustomerId = cus54.Id,
            Status = ROStatus.Finished, Odometer = 32000, IsReRepair = "1", ROType = "SCC",
            ServiceAdvisor = "CVDV Nam", CreatedBy = "test", IntakeAt = now.AddDays(-2),
            FinishedAt = now.AddDays(-1), CusName = cus54.Name, PlateNo = car54.Plate,
            FrameNo = car54.Vin, ModelName = car54.Model, TradeMarkName = car54.TradeMarkName,
            CustomerRequest = "Kiểm tra lại điều hòa",
            Lines =
            [
                new RepairLine { Type = LineType.Labor, ItemCode = "SC01", Name = "Công kiểm tra lại", Quantity = 1, UnitPrice = 400000, VAT = 10, ROType = "SCC", ExpenseType = "ROREPAIR" }
            ]
        };
        var part1 = db.Parts.OrderBy(p => p.Id).First();
        var ro01 = new RepairOrder
        {
            Code = "RO-TB1-001", DealerCode = "VNN001", CarId = car01.Id, CustomerId = cus01.Id,
            Status = ROStatus.Finished, Odometer = 10000, IsReRepair = "0", ROType = "BDD",
            ServiceAdvisor = "CVDV Tuấn", CreatedBy = "test", IntakeAt = now.AddDays(-1),
            FinishedAt = now, CusName = cus01.Name, PlateNo = car01.Plate,
            FrameNo = car01.Vin, ModelName = car01.Model, TradeMarkName = car01.TradeMarkName,
            CustomerRequest = "Bảo dưỡng 10.000km",
            Lines =
            [
                new RepairLine { Type = LineType.Labor, ItemCode = "BD10K", Name = "Công BD 10k", Quantity = 1, UnitPrice = 500000, VAT = 10, ROType = "BDD", ExpenseType = "ROREPAIR" },
                new RepairLine { Type = LineType.Part, ItemCode = part1.Code, Name = part1.Name, Unit = part1.Unit, Quantity = 3, Need = 3, UnitPrice = part1.Price, VAT = 10, ROType = "BDD", ExpenseType = "ROREPAIR" }
            ]
        };
        db.ROs.AddRange(ro54, ro01);
        db.SaveChanges();

        // Lệnh xuất kho + phiếu xuất kho hoàn tất cho VNN001
        var soo01 = new SerInvStockOutOrder
        {
            DealerCode = "VNN001", StockOutOrderNo = "LXK-VNN001-TB1", StockOutOrderTime = now,
            ROID = ro01.Id, RONo = ro01.Code, PlateNo = car01.Plate, Status = "3", CreatedBy = "test",
            Details =
            [
                new SerInvStockOutOrderDetail
                {
                    StockOutOrderNo = "LXK-VNN001-TB1", PartID = part1.Id, PartCode = part1.Code,
                    VieName = part1.Name, Unit = part1.Unit, OrderQuantity = 3, Quantity = 3, SOQuantity = 3
                }
            ]
        };
        db.SerInvStockOutOrders.Add(soo01);
        db.SaveChanges();
        db.SerInvStockOuts.Add(new SerInvStockOut
        {
            DealerCode = "VNN001", StockOutNo = "XK-VNN001-TB1", StockOutOrderID = soo01.Id,
            StockOutOrderNo = soo01.StockOutOrderNo, ROId = ro01.Id, RONo = ro01.Code,
            PlateNo = car01.Plate, StockOutType = "1", Status = "3", StockOutTime = now,
            TotalAmount = part1.Price * 3 * 1.1m, CreatedDate = now,
            Details =
            [
                new SerInvStockOutDetail
                {
                    PartId = part1.Id, PartCode = part1.Code,
                    VieName = part1.Name, Unit = part1.Unit, Quantity = 3, Price = part1.Price, VAT = 10m
                }
            ]
        });

        // Tham số đơn giá KPI cho VNN054
        db.MstParams.AddRange(
            new MstParam { ParamCode = "UnitPriceBDN", DealerCode = "VNN054", ParamValue = "250000", ParamType = "KPI", LogLUBy = "test", LogLUDateTime = now },
            new MstParam { ParamCode = "SerProfitRate", DealerCode = "VNN054", ParamValue = "60", ParamType = "KPI", LogLUBy = "test", LogLUDateTime = now });

        // Báo cáo bảo hành (WarrantyStatus = ACCE) cho cả VNN054 và VNN001
        if (!db.SerROWarrantyReports.Any(w => w.ROWNo == "BCBH-54-001"))
        {
            db.SerROWarrantyReports.AddRange(
                new SerROWarrantyReport
                {
                    ROWNo = "BCBH-54-001", DealerCode = "VNN054", ROId = ro54.Id, RONo = ro54.Code,
                    CarId = car54.Id, CusId = cus54.Id, FrameNo = car54.Vin, PlateNo = car54.Plate,
                    ModelName = car54.Model, WarrantyStatus = SerWarrantyStatusCode.Accepted,
                    CreatedDate = now.AddDays(-5), TotalAmount = 1500000m,
                    ServiceItems = [new SerROWarrantyReportServiceItem { SerId = "SV01", SerCode = "SCBH01", SerName = "Công BH", Price = 500000m, VAT = 10m, Amount = 550000m }],
                    PartItems = [new SerROWarrantyReportPartItem { PartId = part1.Id, PartCode = part1.Code, VieName = part1.Name, Quantity = 1, Need = 1, Price = 863636m, VAT = 10m, Amount = 950000m }]
                },
                new SerROWarrantyReport
                {
                    ROWNo = "BCBH-01-001", DealerCode = "VNN001", ROId = ro01.Id, RONo = ro01.Code,
                    CarId = car01.Id, CusId = cus01.Id, FrameNo = car01.Vin, PlateNo = car01.Plate,
                    ModelName = car01.Model, WarrantyStatus = SerWarrantyStatusCode.Accepted,
                    CreatedDate = now.AddDays(-3), TotalAmount = 2200000m,
                    ServiceItems = [new SerROWarrantyReportServiceItem { SerId = "SV01", SerCode = "SCBH01", SerName = "Công BH", Price = 700000m, VAT = 10m, Amount = 770000m }],
                    PartItems = [new SerROWarrantyReportPartItem { PartId = part1.Id, PartCode = part1.Code, VieName = part1.Name, Quantity = 1, Need = 1, Price = 1300000m, VAT = 10m, Amount = 1430000m }]
                });
        }

        // Đơn đặt hàng phụ tùng SerOrderPart (TST + DeliveryFormCode=2 + SupplierStatus=2)
        if (!db.SerOrderParts.Any())
        {
            db.SerOrderParts.Add(new SerOrderPart
            {
                OrderPartNo = "DH-VNN054-TB1-001", OrderSuppierNo = "DH-VNN054-TB1-001",
                OrderPartType = "TST", FlagTST = "1", SupplierStatus = "2",
                DealerCode = "VNN054", SupplierID = "SUP02", PartGroupID = "PG01",
                DeliveryFormCode = "2", DeliveryLocationCode = "DL_VNN054_01",
                CreateDTime = now.AddDays(-2), ApprDTime = now.AddDays(-1),
                OrderPartStatus = "A",
                Details =
                [
                    new SerOrderPartDtl
                    {
                        OrderPartNo = "DH-VNN054-TB1-001", PartId = part1.Id, QtyOrd = 4, QtyAppr = 4,
                        Price = 180000m, UPBeforeDc = 180000m, TPBeforeDc = 720000m,
                        UPAfterDc = 180000m, TPAfterDc = 720000m, VAT = 10m, ValVAT = 72000m, TPAfterVAT = 792000m
                    }
                ]
            });
        }

        db.SaveChanges();
        return new TestEnv(db, cn);
    }

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private static JsonDocument AsDoc(IActionResult res)
    {
        var ok = Assert.IsAssignableFrom<ObjectResult>(res);
        var json = JsonSerializer.Serialize(ok.Value, WebJson);
        return JsonDocument.Parse(json);
    }

    private static void AssertError(IActionResult res, int expectedStatus, string expectedErrorCode)
    {
        var obj = Assert.IsAssignableFrom<ObjectResult>(res);
        Assert.Equal(expectedStatus, obj.StatusCode);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(obj.Value, WebJson));
        Assert.Equal(expectedErrorCode, doc.RootElement.GetProperty("errorCode").GetString());
    }

    private static string ReadCsv(IActionResult res)
    {
        var f = Assert.IsType<FileContentResult>(res);
        Assert.Equal("text/csv; charset=utf-8", f.ContentType);
        return Encoding.UTF8.GetString(f.FileContents).TrimStart('\uFEFF');
    }

    private static ControllerContext DealerContext(string dealerCode) => new()
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([
                new Claim("sub", "dl-tester"),
                new Claim("dealerCode", dealerCode)
            ], "test"))
        }
    };

    private static ControllerContext HqContext() => new()
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([
                new Claim("sub", "htc-admin"),
                new Claim("dealerCode", "HTC")
            ], "test"))
        }
    };

    [Fact]
    public async Task C01_Dashboard_GetDL_And_CrossDealerScope()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave1DashboardApiController(new TurboBWave1DashboardService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };

        // DL user passes VNN001 -> must still be forced to VNN054
        using var doc = AsDoc(await ctrl.GetDL("VNN001"));
        var periods = doc.RootElement.GetProperty("data").GetProperty("list_Dashboard");
        Assert.Equal(4, periods.GetArrayLength());
        Assert.All(periods.EnumerateArray(), p => Assert.Equal("VNN054", p.GetProperty("dealerCode").GetString()));
        Assert.Equal(12, doc.RootElement.GetProperty("data").GetProperty("list_Dashboard_Month").GetArrayLength());
    }

    [Fact]
    public async Task C02_ReportKPI_Search_Export_Guards_And_Hq403()
    {
        using var env = CreateEnv();
        var svc = new TurboBWave1ReportKPIService(env.Db);
        var dlCtrl = new TurboBWave1ReportKPIApiController(svc) { ControllerContext = DealerContext("VNN054") };
        var hqCtrl = new TurboBWave1ReportKPIApiController(svc) { ControllerContext = HqContext() };

        var curMonth = DateTime.Now.ToString("yyyy-MM");
        var futureMonth = DateTime.Now.AddMonths(2).ToString("yyyy-MM");

        // DL blocked 403 on HQ endpoints
        AssertError(await dlCtrl.SearchHQ(curMonth, "VNN054", null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.ExportYearHQ(curMonth, "VNN054"), 403, "ErrCarSv.Sys_Access_CheckDeny");

        // Future month & empty checks
        AssertError(await dlCtrl.SearchDL("", null, null), 400, "ErrCarSv.ReportKPI_SearchDL_DateReportEmpty");
        AssertError(await dlCtrl.SearchDL(futureMonth, null, null), 400, "ErrCarSv.ReportKPI_SearchDL_InvalidDateReport");
        AssertError(await hqCtrl.SearchHQ(curMonth, "", null), 400, "ErrCarSv.ReportKPI_SearchHQ_DealerCodeEmpty");

        // Cross-dealer DL scoping: VNN054 user asking VNN001 only gets VNN054 & reads MstParams
        using var docDl = AsDoc(await dlCtrl.SearchDL(curMonth, "VNN001", null));
        var kpisDl = docDl.RootElement.GetProperty("data").GetProperty("lst_Report_KPI");
        Assert.Single(kpisDl.EnumerateArray());
        Assert.Equal("VNN054", kpisDl[0].GetProperty("dealerCode").GetString());
        Assert.Equal(250000m, kpisDl[0].GetProperty("unitPriceBDN").GetDecimal());
        Assert.Equal(60m, kpisDl[0].GetProperty("serProfitRate").GetDecimal());

        // Export CSV DL & HQ
        var csvDl = ReadCsv(await dlCtrl.ExportYearDL(curMonth, "VNN001"));
        Assert.Contains("VNN054", csvDl);
        Assert.DoesNotContain("VNN001", csvDl);

        var csvHq = ReadCsv(await hqCtrl.ExportYearHQ(curMonth, "ALL"));
        Assert.Contains("VNN054", csvHq);
        Assert.Contains("VNN001", csvHq);
    }

    [Fact]
    public async Task C03_ReportROByDate_Search_Export_Print_And_DateGuard()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave1ReportROByDateApiController(new TurboBWave1ReportROByDateService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };

        var from = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var to = DateTime.Today.ToString("yyyy-MM-dd");

        // fromDate > toDate on Search, Export, Print
        AssertError(await ctrl.SearchDL("VNN054", to, from, null, null, null, null, null, null, null, null, null),
            400, "ErrCarSv.ReportROByDate_SearchDL_InvalidToDate");
        AssertError(await ctrl.ExportSearchDL("VNN054", to, from, null, null, null, null, null, null, null, null, null),
            400, "ErrCarSv.ReportROByDate_ExportSearchDL_InvalidToDate");
        AssertError(await ctrl.PrintDL("VNN054", to, from, null, null, null, null, null, null, null, null, null),
            400, "ErrCarSv.ReportROByDate_PrintDL_InvalidToDate");

        // Cross-dealer DL isolation: requesting VNN001 returns only VNN054 ROs
        using var doc = AsDoc(await ctrl.SearchDL("VNN001", from, to, null, null, null, null, null, null, null, null, null));
        var rows = doc.RootElement.GetProperty("data").GetProperty("lst_ReportROByDate");
        Assert.All(rows.EnumerateArray(), r => Assert.Equal("VNN054", r.GetProperty("dealerCode").GetString()));
        Assert.Contains(rows.EnumerateArray(), r => r.GetProperty("rono").GetString() == "RO-TB1-REPAIR-54");

        var csv = ReadCsv(await ctrl.ExportSearchDL("VNN054", from, to, null, null, null, null, null, null, null, null, null));
        Assert.Contains("RO-TB1-REPAIR-54", csv);
        Assert.DoesNotContain("RO-TB1-001", csv);

        using var printDoc = AsDoc(await ctrl.PrintDL("VNN054", from, to, null, null, null, null, null, null, null, null, null));
        Assert.True(printDoc.RootElement.GetProperty("ok").GetBoolean());
    }

    [Fact]
    public async Task C04_RptAbilitySupplyParts_DL_HQ_Export_Scoping()
    {
        using var env = CreateEnv();
        var svc = new TurboBWave1RptAbilitySupplyPartsService(env.Db);
        var dlCtrl = new TurboBWave1RptAbilitySupplyPartsApiController(svc) { ControllerContext = DealerContext("VNN054") };
        var hqCtrl = new TurboBWave1RptAbilitySupplyPartsApiController(svc) { ControllerContext = HqContext() };
        var m = DateTime.Now.ToString("yyyy-MM");

        AssertError(await dlCtrl.SearchHQ("VNN054", m, null, null, "ALL", null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.ExportHQ("VNN054", m, null, null, "ALL", null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.SearchDL("VNN054", "", null, null, "ALL", null), 400, "ErrCarSv.Rpt_AbilitySupplyParts_SearchDL_InvalidPeriodMonth");
        AssertError(await dlCtrl.SearchDL("VNN054", m, null, null, "", null), 400, "ErrCarSv.Rpt_AbilitySupplyParts_SearchDL_InvalidRespondType");

        // DL sees only VNN054 even if passing VNN001
        using var docDl = AsDoc(await dlCtrl.SearchDL("VNN001", m, null, null, "ALL", null));
        var rowsDl = docDl.RootElement.GetProperty("data").GetProperty("lst_Rpt_AbilitySupplyParts");
        Assert.NotEmpty(rowsDl.EnumerateArray());
        Assert.All(rowsDl.EnumerateArray(), x => Assert.Equal("VNN054", x.GetProperty("dealerCode").GetString()));

        var csvDl = ReadCsv(await dlCtrl.ExportDL("VNN001", m, null, null, "ALL", null));
        Assert.Contains("VNN054", csvDl);
        Assert.DoesNotContain("VNN001", csvDl);

        var csvHq = ReadCsv(await hqCtrl.ExportHQ("ALL", m, null, null, "ALL", null));
        Assert.Contains("VNN054", csvHq);
        Assert.Contains("VNN001", csvHq);
    }

    [Fact]
    public async Task C05_RptCorrectRepairRate_DL_HQ_Export_DateGuard()
    {
        using var env = CreateEnv();
        var svc = new TurboBWave1RptCorrectRepairRateService(env.Db);
        var dlCtrl = new TurboBWave1RptCorrectRepairRateApiController(svc) { ControllerContext = DealerContext("VNN054") };
        var hqCtrl = new TurboBWave1RptCorrectRepairRateApiController(svc) { ControllerContext = HqContext() };

        var from = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var to = DateTime.Today.ToString("yyyy-MM-dd");

        AssertError(await dlCtrl.SearchHQ("VNN054", from, to, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.ExportHQ("VNN054", from, to, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.SearchDL("VNN054", to, from, null), 400, "ErrCarSv.Rpt_Correct_Repair_Rate_SearchDL_InvalidDateTimeSearch");
        AssertError(await hqCtrl.ExportHQ("VNN054", to, from, null), 400, "ErrCarSv.Rpt_Correct_Repair_Rate_ExportHQ_InvalidDateTimeSearch");

        using var doc = AsDoc(await dlCtrl.SearchDL("VNN001", from, to, null));
        var sum = doc.RootElement.GetProperty("data").GetProperty("lst_Rpt_Correct_Repair_Rate")[0];
        var ratio = sum.GetProperty("percentageOfTrueRepairs").GetDecimal();
        Assert.InRange(ratio, 0m, 1m);
        var dtl = doc.RootElement.GetProperty("data").GetProperty("lst_Rpt_Correct_Repair_RateDtl");
        Assert.Contains(dtl.EnumerateArray(), x => x.GetProperty("roNo").GetString() == "RO-TB1-REPAIR-54");

        var csv = ReadCsv(await dlCtrl.ExportDL("VNN054", from, to, null));
        Assert.Contains("RO-TB1-REPAIR-54", csv);
    }

    [Fact]
    public async Task C06_To_C09_Charts_ByArea_ByDealer_ByModelB_ByMonth_HQ_And_Guards()
    {
        var now = DateTime.Now;
        using var env = CreateEnv(now);
        var from = now.Date.AddDays(-30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var to = now.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        // C06 ByArea
        var areaSvc = new TurboBWave1RptChartBaoHanhByAreaService(env.Db);
        var areaDl = new TurboBWave1RptChartBaoHanhByAreaApiController(areaSvc) { ControllerContext = DealerContext("VNN054") };
        var areaHq = new TurboBWave1RptChartBaoHanhByAreaApiController(areaSvc) { ControllerContext = HqContext() };
        AssertError(await areaDl.SearchHQ(from, to, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await areaHq.SearchHQ(to, from, null), 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByArea_SearchHQ_InvalidPaymentDate");
        AssertError(await areaHq.ExportHQ(to, from, null), 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByArea_SearchHQ_InvalidPaymentDate");
        using (var d = AsDoc(await areaHq.SearchHQ(from, to, null)))
            Assert.NotEmpty(d.RootElement.GetProperty("data").GetProperty("lst_Rpt_DMSSer_Chart_ThongKeBaoHanh_ByArea").EnumerateArray());
        Assert.Contains("Tổng tiền BCBH", ReadCsv(await areaHq.ExportHQ(from, to, null)));

        // C07 ByDealer
        var dlrSvc = new TurboBWave1RptChartBaoHanhByDealerService(env.Db);
        var dlrDl = new TurboBWave1RptChartBaoHanhByDealerApiController(dlrSvc) { ControllerContext = DealerContext("VNN054") };
        var dlrHq = new TurboBWave1RptChartBaoHanhByDealerApiController(dlrSvc) { ControllerContext = HqContext() };
        AssertError(await dlrDl.SearchHQ(from, to, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlrHq.SearchHQ(to, from, null), 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByDealer_SearchHQ_InvalidToDate");
        var csvDlr = ReadCsv(await dlrHq.ExportHQ(from, to, null));
        Assert.Contains("VNN054", csvDlr);
        Assert.Contains("VNN001", csvDlr);

        // C08 ByModelB (grouped by MstVINModelOrginal.ModelCode)
        var mdlSvc = new TurboBWave1RptChartBaoHanhByModelBService(env.Db);
        var mdlDl = new TurboBWave1RptChartBaoHanhByModelBApiController(mdlSvc) { ControllerContext = DealerContext("VNN054") };
        var mdlHq = new TurboBWave1RptChartBaoHanhByModelBApiController(mdlSvc) { ControllerContext = HqContext() };
        AssertError(await mdlDl.SearchHQ(from, to, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await mdlHq.SearchHQ(to, from, null), 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByModelB_SearchHQ_InvalidToDate");
        Assert.Contains("ACCENT", ReadCsv(await mdlHq.ExportHQ(from, to, null)));

        // C09 ByMonth (>367 days guard)
        var monSvc = new TurboBWave1RptChartBaoHanhByMonthService(env.Db);
        var monDl = new TurboBWave1RptChartBaoHanhByMonthApiController(monSvc) { ControllerContext = DealerContext("VNN054") };
        var monHq = new TurboBWave1RptChartBaoHanhByMonthApiController(monSvc) { ControllerContext = HqContext() };
        AssertError(await monDl.SearchHQ(from, to, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await monHq.SearchHQ(to, from, null), 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByMonth_SearchHQ_InvalidPaymentDate");
        AssertError(await monHq.SearchHQ("2024-01-01", "2026-06-01", null), 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByMonth_SearchHQ_InvalidTotalDays");
        AssertError(await monHq.ExportHQ("2024-01-01", "2026-06-01", null), 400, "ErrCarSv.Rpt_DMSSer_Chart_ThongKeBaoHanh_ByMonth_ExportSearchHQ_InvalidTotalDays");
        // Actual accepted warranty months, not a synthetic current-year placeholder.
        // Independently sum the existing seeded records; require exact JSON and CSV values.
        async Task AssertMonthRows(string lo, string hi, (string Month, decimal Part, decimal Service, decimal Total)[] expected)
        {
            using var doc = AsDoc(await monHq.SearchHQ(lo, hi, null));
            var actual = doc.RootElement.GetProperty("data").GetProperty("lst_Rpt_DMSSer_Chart_ThongKeBaoHanh_ByMonth")
                .EnumerateArray().Select(row => (Month: row.GetProperty("createdMonth").GetString()!,
                    Part: row.GetProperty("totalAmount_Part").GetDecimal(), Service: row.GetProperty("totalAmount_Service").GetDecimal(),
                    Total: row.GetProperty("totalAmount").GetDecimal())).ToArray();
            Assert.Equal(expected, actual);

            var lines = ReadCsv(await monHq.ExportHQ(lo, hi, null)).Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.TrimEnd('\r')).ToArray();
            Assert.Equal("Tháng,Tổng tiền phụ tùng,Tổng tiền nhân công,Tổng tiền BCBH", lines[0]);
            Assert.Equal(expected.Length + 1, lines.Length);
            var csv = lines.Skip(1).Select(line =>
            {
                var cells = line.Split(',');
                Assert.Equal(4, cells.Length);
                return (Month: cells[0], Part: decimal.Parse(cells[1], CultureInfo.InvariantCulture),
                    Service: decimal.Parse(cells[2], CultureInfo.InvariantCulture), Total: decimal.Parse(cells[3], CultureInfo.InvariantCulture));
            }).ToArray();
            Assert.Equal(expected, csv);
        }

        var dealers = (await env.Db.MstDealers.AsNoTracking().ToListAsync()).Where(d => d.FlagDealerHTC == "1")
            .Select(d => d.DealerCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var accepted = await env.Db.SerROWarrantyReports.AsNoTracking().Include(r => r.ServiceItems).Include(r => r.PartItems).ToListAsync();
        var observed = accepted.Where(r => r.WarrantyStatus == SerWarrantyStatusCode.Accepted
                && r.CreatedDate >= now.Date.AddDays(-30) && r.CreatedDate < now.Date.AddDays(1)
                && !string.IsNullOrEmpty(r.DealerCode) && dealers.Contains(r.DealerCode))
            .GroupBy(r => r.CreatedDate.ToString("yyyy-MM", CultureInfo.InvariantCulture))
            .OrderBy(g => g.Key).Select(g =>
            {
                var part = Math.Round(g.Sum(r => r.PartItems.Sum(i => i.Amount)), 2);
                var service = Math.Round(g.Sum(r => r.ServiceItems.Sum(i => i.Amount)), 2);
                var total = Math.Round(g.Sum(r => r.TotalAmount > 0m ? r.TotalAmount :
                    r.PartItems.Sum(i => i.Amount) + r.ServiceItems.Sum(i => i.Amount)), 2);
                return (Month: g.Key, Part: part, Service: service, Total: total > 0m ? total : part + service);
            }).ToArray();
        Assert.NotEmpty(observed);
        await AssertMonthRows(from, to, observed);

        // Fixed Dec31/Jan1 boundary; only the two known fixture reports occupy these dates.
        var dec31 = new DateTime(2001, 12, 31);
        var jan1 = dec31.AddDays(1);
        Assert.False(await env.Db.SerROWarrantyReports.AnyAsync(r => r.CreatedDate >= dec31 && r.CreatedDate < jan1.AddDays(2)));
        var decReport = await env.Db.SerROWarrantyReports.SingleAsync(r => r.ROWNo == "BCBH-54-001");
        var janReport = await env.Db.SerROWarrantyReports.SingleAsync(r => r.ROWNo == "BCBH-01-001");
        decReport.CreatedDate = jan1.AddTicks(-1);
        janReport.CreatedDate = jan1;
        await env.Db.SaveChangesAsync();
        var december = ("2001-12", 950000m, 550000m, 1500000m);
        var january = ("2002-01", 1430000m, 770000m, 2200000m);
        await AssertMonthRows("2001-12-31", "2002-01-01", [december, january]);
        await AssertMonthRows("2001-12-31", "2001-12-31", [december]);
        await AssertMonthRows("2002-01-01", "2002-01-01", [january]);
        await AssertMonthRows("2002-01-02", "2002-01-02", []);
    }

    [Fact]
    public async Task C10_To_C14_ChiTieu_NetPrice_PartsOrder_DMSClaim_TheoModel()
    {
        using var env = CreateEnv();
        var from = DateTime.Today.AddDays(-30).ToString("yyyy-MM-dd");
        var to = DateTime.Today.ToString("yyyy-MM-dd");

        // C10 ChiTieuDaiLy
        var ctSvc = new TurboBWave1RptChiTieuDaiLyService(env.Db);
        var ctDl = new TurboBWave1RptChiTieuDaiLyApiController(ctSvc) { ControllerContext = DealerContext("VNN054") };
        var ctHq = new TurboBWave1RptChiTieuDaiLyApiController(ctSvc) { ControllerContext = HqContext() };
        AssertError(await ctDl.SearchByMonthHQ("ALL", "MONTH", null, "2026-01", "2026-12"), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await ctHq.SearchByMonthHQ("ALL", "YEAR", null, "2026-01", "2026-12"), 400, "ErrCarSv.Rpt_DMSSer_ChiTieuDaiLy_SearchByMonthHQ_InvalidReportType");
        AssertError(await ctHq.SearchByMonthHQ("ALL", "MONTH", null, "2026-12", "2026-01"), 400, "ErrCarSv.Rpt_DMSSer_ChiTieuDaiLyByMonth_InvalidRptMonthPeriod");
        AssertError(await ctHq.SearchByQuarterHQ("ALL", "QUARTER", null, "2026-12", "2026-01"), 400, "ErrCarSv.Rpt_DMSSer_ChiTieuDaiLyByQuarter_InvalidRptMonthPeriod");
        AssertError(await ctHq.SearchByYearHQ("ALL", "YEAR", "2027", "2026"), 400, "ErrCarSv.Rpt_DMSSer_ChiTieuDaiLyByYear_InvalidRptMonthPeriod");
        using (var d = AsDoc(await ctHq.SearchByMonthHQ("ALL", "MONTH", null, "2026-01", "2026-12")))
            Assert.NotEmpty(d.RootElement.GetProperty("data").GetProperty("lst_Rpt_DMSSer_ChiTieuDaiLyByMonth").EnumerateArray());
        using (var d = AsDoc(await ctHq.SearchByQuarterHQ("ALL", "QUARTER", null, "2026-01", "2026-12")))
            Assert.NotEmpty(d.RootElement.GetProperty("data").GetProperty("lst_Rpt_DMSSer_ChiTieuDaiLyByQuarter").EnumerateArray());
        using (var d = AsDoc(await ctHq.SearchByYearHQ("ALL", "YEAR", "2026", "2026")))
            Assert.NotEmpty(d.RootElement.GetProperty("data").GetProperty("lst_Rpt_DMSSer_ChiTieuDaiLyByYear").EnumerateArray());

        // C11 DealerNetPricePart (TSTUrgentPrice == TSTWarrantyPrice)
        var npSvc = new TurboBWave1RptDealerNetPricePartService(env.Db);
        var npDl = new TurboBWave1RptDealerNetPricePartApiController(npSvc) { ControllerContext = DealerContext("VNN054") };
        var npHq = new TurboBWave1RptDealerNetPricePartApiController(npSvc) { ControllerContext = HqContext() };
        AssertError(await npDl.SearchHQ(null, null, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await npHq.SearchHQ(to, from, null), 400, "ErrCarSv.Rpt_DMSSer_DealerNetPrice_Part_HQ");
        using (var d = AsDoc(await npHq.SearchHQ(null, null, null)))
        {
            var arr = d.RootElement.GetProperty("data").GetProperty("lst_Rpt_DMSSer_DealerNetPrice_Part");
            Assert.NotEmpty(arr.EnumerateArray());
            Assert.Equal(arr[0].GetProperty("tstWarrantyPrice").GetDecimal(), arr[0].GetProperty("tstUrgentPrice").GetDecimal());
        }

        // C12 PartsOrderDetail
        var podSvc = new TurboBWave1RptPartsOrderDetailService(env.Db);
        var podDl = new TurboBWave1RptPartsOrderDetailApiController(podSvc) { ControllerContext = DealerContext("VNN054") };
        var podHq = new TurboBWave1RptPartsOrderDetailApiController(podSvc) { ControllerContext = HqContext() };
        AssertError(await podDl.SearchHQ(from, to), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await podHq.SearchHQ(to, from), 400, "ErrCarSv.Rpt_DMSSer_PartsOrderDetail_Part_SearchHQ_InvalidToDate");
        AssertError(await podHq.ExportSearchHQ(to, from), 400, "ErrCarSv.Rpt_DMSSer_PartsOrderDetail_Part_ExportSearchHQ_InvalidToDate");
        Assert.Contains("DH-VNN054-TB1-001", ReadCsv(await podHq.ExportSearchHQ(from, to)));

        // C13 DMSClaim (+ positive SearchHQ)
        var clSvc = new TurboBWave1RptDMSClaimService(env.Db);
        var clDl = new TurboBWave1RptDMSClaimApiController(clSvc) { ControllerContext = DealerContext("VNN054") };
        var clHq = new TurboBWave1RptDMSClaimApiController(clSvc) { ControllerContext = HqContext() };
        var mFrom = DateTime.Now.AddMonths(-2).ToString("yyyy-MM");
        var mTo = DateTime.Now.ToString("yyyy-MM");
        AssertError(await clDl.SearchHQ(mFrom, mTo, "ALL", null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await clHq.SearchHQ(mFrom, mTo, "", null), 400, "ErrCarSv.Rpt_DMSSer_Rpt_DMSClaim_SearchHQ_DealerCodeEmpty");
        AssertError(await clHq.SearchHQ(mTo, mFrom, "ALL", null), 400, "ErrCarSv.Rpt_DMSSer_Rpt_DMSClaim_SearchHQ_Invalid_TDate_FromHaveLargeTDate_To");
        AssertError(await clHq.ExportSearchHQ("2024-01", "2026-06", "ALL", null), 400, "ErrCarSv.Rpt_DMSSer_Rpt_DMSClaim_ExportSearchHQ_OnlyBeenSearchAboutFor1Year");
        using (var d = AsDoc(await clHq.SearchHQ(mFrom, mTo, "ALL", null)))
        {
            Assert.NotEmpty(d.RootElement.GetProperty("data").GetProperty("lst_Rpt_DMSSer_Rpt_DMSClaim").EnumerateArray());
            Assert.Contains(d.RootElement.GetProperty("data").GetProperty("lst_DMSClaimByClaimTypeDetail").EnumerateArray(),
                x => x.GetProperty("claimNo").GetString() == "KN-2026-0001");
        }
        Assert.Contains("KN-2026-0001", ReadCsv(await clHq.ExportSearchHQ(mFrom, mTo, "ALL", null)));

        // C14 ThongKeBaoHanhTheoModel (grouped by MstVINModelOrginal.ModelCode)
        var tmSvc = new TurboBWave1RptThongKeBaoHanhTheoModelService(env.Db);
        var tmDl = new TurboBWave1RptThongKeBaoHanhTheoModelApiController(tmSvc) { ControllerContext = DealerContext("VNN054") };
        var tmHq = new TurboBWave1RptThongKeBaoHanhTheoModelApiController(tmSvc) { ControllerContext = HqContext() };
        AssertError(await tmDl.SearchHQ("ALL", null, "2020-01-01", to, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await tmHq.SearchHQ("ALL", null, to, "2020-01-01", null), 400, "ErrCarSv.Rpt_DMSSer_ThongKeBaoHanhTheoModel_SearchHQ_InvalidDeliveryDateFrom");
        AssertError(await tmHq.ExportDetailSearchHQ("ALL", null, to, "2020-01-01", null), 400, "ErrCarSv.Rpt_DMSSer_ThongKeBaoHanhTheoModel_ExportDetailSearchHQ_InvalidDeliveryDateFrom");
        Assert.Contains("ACCENT", ReadCsv(await tmHq.ExportSearchHQ("ALL", null, "2020-01-01", to, null)));
        Assert.Contains("BCBH-54-001", ReadCsv(await tmHq.ExportDetailSearchHQ("ALL", null, "2020-01-01", to, null)));
    }
}
