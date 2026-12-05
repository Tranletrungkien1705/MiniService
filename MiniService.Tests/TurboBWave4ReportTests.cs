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
/// Unit &amp; Integration tests Turbo-B Wave 4 FINAL-B — 14 Report Controllers cuối cùng (44 actions):
/// SerReportCustomerNotBack, SerReportHistoryCost, SerReportReceivableDebitRpt,
/// SerReportRoVarianceCost, SerROReportResultRevenue, SerROStatisticServiceByGroup,
/// SerROStatisticService, SerROWarrantyReportHTCRLU, SerROWarrantyReportHTCRLUU,
/// SerROWarrantyReportHTMV, ServiceStatus, SerWarrantyAcceptRpt,
/// StatusServiceAdmin, TotalStockRepairOrder.
/// </summary>
public class TurboBWave4ReportTests
{
    private sealed record TestEnv(AppDbContext Db, SqliteConnection Cn, int Roid54, int Roid01) : IDisposable
    {
        public void Dispose()
        {
            Db.Dispose();
            Cn.Dispose();
        }
    }

    private static TestEnv CreateEnv()
    {
        var cn = new SqliteConnection("DataSource=:memory:");
        cn.Open();
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(cn).Options;
        var db = new AppDbContext(opts, new TenantContext());
        Seeder.SeedAsync(db).GetAwaiter().GetResult();

        var today = DateTime.Today;
        var part54 = db.Parts.First(p => p.DealerCode == "VNN054" && p.Code == "PT001");
        part54.Price = 250000m;
        part54.Cost = 150000m;
        part54.VAT = 10m;

        var cus54 = db.Customers.First(c => c.DealerCode == "VNN054");
        var car54 = db.Cars.First(c => c.DealerCode == "VNN054");
        car54.CurrentServiceDate = today.AddDays(-400); // > 12 tháng chưa quay lại

        var cus01 = new Customer
        {
            Code = "KH-W4-001", Name = "Phạm Văn VNN001", Phone = "0977111001", Mobile = "0977111001",
            Address = "10 Cầu Giấy", DealerCode = "VNN001", IsActive = "1", CreatedBy = "test"
        };
        db.Customers.Add(cus01);
        db.SaveChanges();

        var car01 = new Car
        {
            Plate = "30K-888.01", Model = "Hyundai Solati", ModelID = "SOLATI", ModelCode = "SOLATI",
            TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai", Year = 2025, Vin = "RLUUXX0001",
            DealerCode = "VNN001", CustomerId = cus01.Id, CurrentKm = 18000,
            CurrentServiceDate = today.AddDays(-450), IsActive = "1", CreatedBy = "test"
        };
        db.Cars.Add(car01);
        db.SaveChanges();

        var part01 = new Part
        {
            Code = "PT-W4-01", Name = "Lọc dầu Solati", Unit = "cái", Price = 400000m, Cost = 250000m, VAT = 10m,
            OnHand = 10, Quantity = 10, InStockQuantity = 10, DealerCode = "VNN001", IsActive = "1", CreatedBy = "test"
        };
        db.Parts.Add(part01);

        var mstSvc = new SerMstService
        {
            SerId = "SVC-W4-01", DealerCode = "VNN054", SerCode = "BD-W4", SerName = "Bảo dưỡng W4",
            Price = 500000m, VAT = 10m, StdManHour = 1m, IsActive = "1", FlagActive = "1"
        };
        db.SerMstServices.Add(mstSvc);

        var grp54 = new SerGroupRepair { GroupRNo = "GRP-W4", DealerCode = "VNN054", GroupRName = "Tổ Bảo Dưỡng W4", IsActive = "1" };
        db.SerGroupRepairs.Add(grp54);
        db.SaveChanges();

        var eng54 = new SerEngineer { GroupRID = grp54.Id, DealerCode = "VNN054", EngineerNo = "KTV-W4", EngineerName = "Nguyễn KTV", GroupRName = grp54.GroupRName, IsActive = "1" };
        db.SerEngineers.Add(eng54);

        // Nhập kho cho HistoryCost
        db.SerInvStockIns.Add(new SerInvStockIn
        {
            DealerCode = "VNN054", StockInNo = "PN-W4-54", StockInDate = today.AddDays(-3),
            StockInType = "1", Status = SerInvStockInStatusCode.Finished, SupplierID = "NCC01", SupplierName = "HTC TST",
            Details = [new SerInvStockInDetail { PartID = part54.Id, PartCode = part54.Code, VieName = part54.Name, Unit = part54.Unit, Quantity = 10m, Price = 150000m, VAT = 10m, BeforeTax = 1500000m, AfterTax = 1650000m, ActualLocationID = "K1-A01" }]
        });

        // Xuất kho thường (FlagStockOut=1)
        db.SerInvStockOuts.Add(new SerInvStockOut
        {
            DealerCode = "VNN054", StockOutNo = "XK-W4-NORM-54", StockOutTime = today.AddDays(-1),
            StockOutType = "2", Status = SerInvStockOutStatusCode.Finished, TotalAmount = 616000m, LogLUBy = "nv.kho",
            Details = [new SerInvStockOutDetail { PartId = part54.Id, PartCode = part54.Code, VieName = part54.Name, Unit = part54.Unit, Quantity = 2m, Price = 280000m, PartPrice = 250000m, VAT = 10m, PartVAT = 10m, Amount = 616000m }]
        });

        // RO VNN054 (FNS) có chênh lệch giá + có phụ tùng + hẹn giao hôm nay cho StatusServiceAdmin
        var ro54 = new RepairOrder
        {
            Code = "RO-W4-54", DealerCode = "VNN054", CarId = car54.Id, CustomerId = cus54.Id,
            Status = ROStatus.Finished, Odometer = 25000, ROType = "SCC", FlagPause = "1",
            ServiceAdvisor = "CVDV W4", CreatedBy = "cvdv.w4",
            IntakeAt = today.AddDays(-2), PaidCreatedDate = today.AddDays(-1), FinishedAt = today.AddDays(-1),
            ExpectedDelivery = today.AddHours(15),
            CusName = cus54.Name, PlateNo = car54.Plate, FrameNo = car54.Vin,
            ModelName = car54.Model, TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai", ColorCode = "WHT",
            CustomerRequest = "Bảo dưỡng W4",
            Lines =
            [
                new RepairLine { Type = LineType.Labor, SerId = mstSvc.SerId, ItemCode = mstSvc.SerCode, Name = mstSvc.SerName, Quantity = 1m, UnitPrice = 600000m, Factor = 1m, VAT = 10m, GroupRName = "Tổ Bảo Dưỡng W4" },
                new RepairLine { Type = LineType.Part, PartId = part54.Id, ItemCode = part54.Code, Name = part54.Name, Unit = part54.Unit, Quantity = 2m, UnitPrice = 280000m, Factor = 1m, VAT = 10m }
            ]
        };
        var roToday54 = new RepairOrder
        {
            Code = "RO-W4-TODAY-54", DealerCode = "VNN054", CarId = car54.Id, CustomerId = cus54.Id,
            Status = ROStatus.InGarage, FlagPause = "1", Odometer = 25100, ROType = "SCC",
            ServiceAdvisor = "CVDV W4", CreatedBy = "cvdv.w4",
            IntakeAt = today.AddHours(8), ExpectedDelivery = today.AddHours(17),
            CusName = cus54.Name, PlateNo = car54.Plate, FrameNo = car54.Vin,
            ModelName = car54.Model, TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai",
            Lines = [new RepairLine { Type = LineType.Labor, ItemCode = "CV-TODAY", Name = "Kiểm tra nhanh", Quantity = 1m, UnitPrice = 200000m, Factor = 1m, VAT = 10m }]
        };
        var ro01 = new RepairOrder
        {
            Code = "RO-W4-01", DealerCode = "VNN001", CarId = car01.Id, CustomerId = cus01.Id,
            Status = ROStatus.Finished, Odometer = 18000, ROType = "SCC", FlagPause = "1",
            ServiceAdvisor = "CVDV 01", CreatedBy = "cvdv.01",
            IntakeAt = today.AddDays(-2), PaidCreatedDate = today.AddDays(-1), FinishedAt = today.AddDays(-1),
            ExpectedDelivery = today.AddHours(16),
            CusName = cus01.Name, PlateNo = car01.Plate, FrameNo = car01.Vin,
            ModelName = car01.Model, TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai",
            Lines = [new RepairLine { Type = LineType.Part, PartId = part01.Id, ItemCode = part01.Code, Name = part01.Name, Quantity = 1m, UnitPrice = 420000m, Factor = 1m, VAT = 10m }]
        };
        db.ROs.AddRange(ro54, roToday54, ro01);
        db.SaveChanges();

        // Xuất kho dịch vụ gắn với ro54
        db.SerInvStockOuts.Add(new SerInvStockOut
        {
            DealerCode = "VNN054", StockOutNo = "XK-W4-RO54", StockOutTime = today.AddDays(-1),
            StockOutType = "1", Status = SerInvStockOutStatusCode.Finished, ROId = ro54.Id, RONo = ro54.Code,
            TotalAmount = 616000m,
            Details = [new SerInvStockOutDetail { PartId = part54.Id, PartCode = part54.Code, VieName = part54.Name, Unit = part54.Unit, Quantity = 2m, Price = 280000m, VAT = 10m, Amount = 616000m }]
        });

        // Công nợ phải thu VNN054 & VNN001
        db.SerInsurances.Add(new SerInsurance { DealerCode = "VNN054", InsNo = "BH-W4", InsVieName = "Bảo hiểm W4", Address = "Hà Nội", TelePhone = "0243111222", IsActive = "1" });
        db.SerCusDebits.AddRange(
            new SerCusDebit { DealerCode = "VNN054", CusId = cus54.Id, ROId = ro54.Id, DebitType = "1", DebitAmount = 500000m, DebitDate = today.AddDays(-1) },
            new SerCusDebit { DealerCode = "VNN054", CusId = cus54.Id, InsNo = "BH-W4", DebitType = "2", DebitAmount = 800000m, DebitDate = today.AddDays(-1) },
            new SerCusDebit { DealerCode = "VNN001", CusId = cus01.Id, ROId = ro01.Id, DebitType = "1", DebitAmount = 900000m, DebitDate = today.AddDays(-1) }
        );
        db.SerPayments.Add(new SerPayment { DealerCode = "VNN054", CusID = cus54.Id, PaymentNo = "PT-W4-54", PaymentType = "1", PaymentAmount = 150000m, PayDate = today });

        // Báo cáo bảo hành Accepted: 1 RLUU (VNN001) + 1 RLU (HTMV, không phải RLUU, VNN054)
        db.SerROWarrantyReports.AddRange(
            new SerROWarrantyReport
            {
                ROWNo = "WR-HTMV-54", DealerCode = "VNN054", ROId = ro54.Id, RONo = ro54.Code,
                CusId = cus54.Id, CusName = cus54.Name, CarId = car54.Id,
                FrameNo = "RLUZB000054", PlateNo = car54.Plate, ModelName = car54.Model,
                WarrantyStatus = SerWarrantyStatusCode.Accepted, ApprovedDate = today.AddDays(-1),
                CreatedDate = today.AddDays(-3), HTCROWNo = "HTC-WR-54", Km = 25000,
                ServiceItems = [new SerROWarrantyReportServiceItem { ROWNo = "WR-HTMV-54", ROId = ro54.Id, SerId = "S1", SerCode = "CV-BH", SerName = "Thay thế BH", Factor = 1m, Price = 300000m, VAT = 10m, ROWSerType = "CVC", WarrantyStatus = "ACCE" }],
                PartItems = [new SerROWarrantyReportPartItem { ROWNo = "WR-HTMV-54", ROId = ro54.Id, PartId = part54.Id, PartCode = part54.Code, VieName = part54.Name, Quantity = 1m, Factor = 1m, Price = 250000m, VAT = 10m, ROWPartType = "PTC", WarrantyStatus = "ACCE" }],
                Transactions = [new SerROWarrantyReportTransaction { ROWNo = "WR-HTMV-54", Creator = "htc", CurrentStatus = "ACCE", Note = "Duyệt BH" }]
            },
            new SerROWarrantyReport
            {
                ROWNo = "WR-SOLATI-01", DealerCode = "VNN001", ROId = ro01.Id, RONo = ro01.Code,
                CusId = cus01.Id, CusName = cus01.Name, CarId = car01.Id,
                FrameNo = "RLUUXX0001", PlateNo = car01.Plate, ModelName = car01.Model,
                WarrantyStatus = SerWarrantyStatusCode.Accepted, ApprovedDate = today.AddDays(-1),
                CreatedDate = today.AddDays(-2), HTCROWNo = "HTC-WR-01", Km = 18000,
                ServiceItems = [new SerROWarrantyReportServiceItem { ROWNo = "WR-SOLATI-01", ROId = ro01.Id, SerId = "S2", SerCode = "CV-SOL", SerName = "BH Solati", Factor = 1m, Price = 500000m, VAT = 10m, ROWSerType = "CVC", WarrantyStatus = "ACCE" }],
                PartItems = [new SerROWarrantyReportPartItem { ROWNo = "WR-SOLATI-01", ROId = ro01.Id, PartId = part01.Id, PartCode = part01.Code, VieName = part01.Name, Quantity = 1m, Factor = 1m, Price = 400000m, VAT = 10m, ROWPartType = "PTC", WarrantyStatus = "ACCE" }],
                Transactions = [new SerROWarrantyReportTransaction { ROWNo = "WR-SOLATI-01", Creator = "htc", CurrentStatus = "ACCE", Note = "Duyệt Solati" }]
            });

        db.SaveChanges();
        return new TestEnv(db, cn, ro54.Id, ro01.Id);
    }

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private static JsonDocument AsDoc(IActionResult res)
    {
        var ok = Assert.IsAssignableFrom<ObjectResult>(res);
        Assert.True(ok.StatusCode is null or 200);
        return JsonDocument.Parse(JsonSerializer.Serialize(ok.Value, WebJson));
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
    public async Task W4_01_CustomerNotBack_DL_HQ_And_Guards()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave4SerReportCustomerNotBackApiController(new TurboBWave4SerReportCustomerNotBackService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        AssertError(await ctrl.SearchHQ("VNN054", "12", null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await ctrl.ExportHQ("VNN054", "12", null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await ctrl.SearchDL(null, "", null), 400, "ErrCarSv.Ser_ReportCustomerNotBack_SearchDL_InvalidDateCount");
        AssertError(await ctrl.SearchDL(null, "18", null), 400, "ErrCarSv.Ser_ReportCustomerNotBack_InputInvalid_DateCount");

        using var dlDoc = AsDoc(await ctrl.SearchDL("VNN001", "12", null));
        var rows = dlDoc.RootElement.GetProperty("data").GetProperty("lst_Ser_ReportCustomerNotBack");
        Assert.True(rows.GetArrayLength() >= 1);
        Assert.All(rows.EnumerateArray(), x => Assert.Equal("VNN054", x.GetProperty("dealerCode").GetString()));
        Assert.Contains("30A-123.45", ReadCsv(await ctrl.ExportDL(null, "12", null)));

        ctrl.ControllerContext = HqContext();
        AssertError(await ctrl.SearchHQ("", "12", null), 400, "ErrCarSv.Ser_ReportCustomerNotBack_SearchHQ_InvalidDealerCode");
        using var hqDoc = AsDoc(await ctrl.SearchHQ("VNN001", "12", null));
        Assert.Contains("30K-888.01", hqDoc.RootElement.ToString());
        Assert.Contains("30K-888.01", ReadCsv(await ctrl.ExportHQ("VNN001", "12", null)));
    }

    [Fact]
    public async Task W4_02_HistoryCost_Search_Export_Print_And_Guards()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave4SerReportHistoryCostApiController(new TurboBWave4SerReportHistoryCostService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        var f = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        AssertError(await ctrl.PrintDL(null, f, t, null, ""), 400, "ErrCarSv.Ser_InvReportCardStockRpt_PrintDL_InvalidPartCode");
        AssertError(await ctrl.SearchDL(null, f, t, null, "PT-W4-01"), 400, "ErrCarSv.Ser_ReportHistoryCost_PrintDL_SearchDL_NotExistPartCode");

        using var doc = AsDoc(await ctrl.SearchDL("VNN001", f, t, null, "PT001"));
        var rows = doc.RootElement.GetProperty("data").GetProperty("lst_Ser_ReportHistoryCost");
        Assert.True(rows.GetArrayLength() >= 1);
        var w4Row = rows.EnumerateArray().First(x => x.GetProperty("refNo").GetString() == "PN-W4-54");
        Assert.Equal(1650000m, w4Row.GetProperty("tgn").GetDecimal());
        Assert.Contains("PN-W4-54", ReadCsv(await ctrl.ExportSearchDL(null, f, t, null, "PT001")));
        Assert.Equal(200, ((ObjectResult)await ctrl.PrintDL(null, f, t, null, "PT001")).StatusCode);
    }

    [Fact]
    public async Task W4_03_ReceivableDebitRpt_Calc_Export_Print()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave4SerReportReceivableDebitRptApiController(new TurboBWave4SerReportReceivableDebitRptService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        var t = DateTime.Today.ToString("yyyy-MM-dd");
        AssertError(await ctrl.SearchDL(null, "", null), 400, "ErrCarSv.Ser_ReportReceivableDebitRpt_SearchDL_InvalidToDate");

        using var doc = AsDoc(await ctrl.SearchDL("VNN001", t, null));
        var rows = doc.RootElement.GetProperty("data").GetProperty("lst_Ser_ReportReceivableDebitRpt");
        Assert.True(rows.GetArrayLength() >= 2);
        var cusRow = rows.EnumerateArray().First(x => x.GetProperty("remark").GetString() == "Khách hàng nợ");
        Assert.Equal(2350000m, cusRow.GetProperty("debitAmount").GetDecimal());
        var insRow = rows.EnumerateArray().First(x => x.GetProperty("itemName").GetString() == "Bảo hiểm W4" && x.GetProperty("remark").GetString() == "Bảo hiểm nợ");
        Assert.Equal(800000m, insRow.GetProperty("debitAmount").GetDecimal());

        Assert.Contains("Bảo hiểm W4", ReadCsv(await ctrl.ExportExcelDL(null, null, t, null)));
        Assert.Equal(200, ((ObjectResult)await ctrl.Print(null, t, null)).StatusCode);
    }

    [Fact]
    public async Task W4_04_RoVarianceCost_RO_And_StockOut_DL_HQ()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave4SerReportRoVarianceCostApiController(new TurboBWave4SerReportRoVarianceCostService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        var f = DateTime.Today.AddDays(-5).ToString("yyyy-MM-dd");
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        AssertError(await ctrl.SearchHQ("ALL", f, t, null, null, null, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await ctrl.SearchDL(null, "", t, null, null, null, null), 400, "ErrCarSv.Ser_ReportRoVarianceCost_SearchDL_InvalidFromDate");

        using var doc = AsDoc(await ctrl.SearchDL("VNN001", f, t, null, null, "BG-RO-W4-54", "0"));
        var rows = doc.RootElement.GetProperty("data").GetProperty("lst_Ser_ReportRoVarianceCost");
        Assert.Equal(2, rows.GetArrayLength());
        Assert.Contains(rows.EnumerateArray(), x => x.GetProperty("paSeCode").GetString() == "BD-W4" && x.GetProperty("chenhLech").GetDecimal() == 110000m);
        Assert.Contains("BG-RO-W4-54", ReadCsv(await ctrl.ExportSearchDL(null, f, t, null, null, null, "0")));

        using var soDoc = AsDoc(await ctrl.SearchDL(null, f, t, null, null, null, "1"));
        Assert.Equal(1, soDoc.RootElement.GetProperty("data").GetProperty("lst_Ser_Inv_StockOutOrderStockOut").GetArrayLength());

        ctrl.ControllerContext = HqContext();
        using var hqDoc = AsDoc(await ctrl.SearchHQ("VNN001", f, t, null, null, null, "0"));
        Assert.Single(hqDoc.RootElement.GetProperty("data").GetProperty("lst_Ser_ReportRoVarianceCost").EnumerateArray());
        Assert.Contains("PT-W4-01", ReadCsv(await ctrl.ExportSearchHQ("VNN001", f, t, null, null, null, "0")));
    }

    [Fact]
    public async Task W4_05_ROReportResultRevenue_Search_Export_Print()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave4SerROReportResultRevenueApiController(new TurboBWave4SerROReportResultRevenueService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        var f = DateTime.Today.AddDays(-5).ToString("yyyy-MM-dd");
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        using var doc = AsDoc(await ctrl.SearchDL("VNN001", f, t, f, t, null));
        var rows = doc.RootElement.GetProperty("data").GetProperty("lst_Ser_RO_ReportResult_Revenue");
        Assert.Contains(rows.EnumerateArray(), x => x.GetProperty("roNo").GetString() == "LS-RO-W4-54");
        var row = rows.EnumerateArray().First(x => x.GetProperty("roNo").GetString() == "LS-RO-W4-54");
        Assert.Equal(660000m, row.GetProperty("serPrice").GetDecimal());
        Assert.Equal(616000m, row.GetProperty("partOut").GetDecimal());
        Assert.Equal(330000m, row.GetProperty("partIn").GetDecimal());
        Assert.Equal(946000m, row.GetProperty("profit").GetDecimal());

        AssertError(await ctrl.ExportSearchDL(null, null, null, "", t, null), 400, "ErrCarSv.Ser_RO_ReportResult_Revenue_ExportSearchDL_InvalidFromDate");
        Assert.Contains("LS-RO-W4-54", ReadCsv(await ctrl.ExportSearchDL(null, null, null, f, t, null)));
        Assert.Equal(200, ((ObjectResult)await ctrl.PrintDL(null, null, null, f, t, null)).StatusCode);
    }

    [Fact]
    public async Task W4_06_07_ROStatisticService_And_ByGroup()
    {
        using var env = CreateEnv();
        var ctx54 = DealerContext("VNN054");
        var f = DateTime.Today.AddDays(-5).ToString("yyyy-MM-dd");
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        var cGrp = new TurboBWave4SerROStatisticServiceByGroupApiController(new TurboBWave4SerROStatisticServiceByGroupService(env.Db)) { ControllerContext = ctx54 };
        using var dGrp = AsDoc(await cGrp.SearchDL("VNN001", f, t, null, null, null, null, null, "1", null, null, null));
        var rGrp = dGrp.RootElement.GetProperty("data").GetProperty("lst_Ser_RO_Statistic_Service_ByGroup");
        Assert.Contains(rGrp.EnumerateArray(), x => x.GetProperty("rono").GetString() == "LS-RO-W4-54" && x.GetProperty("groupRName").GetString() == "Tổ Bảo Dưỡng W4");
        Assert.Contains("LS-RO-W4-54", ReadCsv(await cGrp.ExportSearchDL(null, f, t, null, null, null, null, null, "1", null, null, null)));
        AssertError(await cGrp.PrintDL(null, "", t, null, null, null, null, null, null, null, null, null), 400, "ErrCarSv.Ser_RO_Statistic_Service_ByGroup_PrintDL_InvalidFromDate");
        Assert.Equal(200, ((ObjectResult)await cGrp.PrintDL(null, f, t, null, null, null, null, null, "1", null, null, null)).StatusCode);

        var cSvc = new TurboBWave4SerROStatisticServiceApiController(new TurboBWave4SerROStatisticServiceService(env.Db)) { ControllerContext = ctx54 };
        AssertError(await cSvc.SearchDL(null, "", t, null, null, null, null, null, null, null, null, null), 400, "ErrCarSv.Ser_RO_Statistic_Service_SearchDL_InvalidFromDate");
        using var dSvc = AsDoc(await cSvc.SearchDL("VNN001", f, t, null, null, null, null, null, "1", null, null, null));
        Assert.Contains(dSvc.RootElement.GetProperty("data").GetProperty("lst_Ser_RO_Statistic_Service").EnumerateArray(),
            x => x.GetProperty("rono").GetString() == "LS-RO-W4-54" && x.GetProperty("amount").GetDecimal() == 660000m);
        Assert.Contains("LS-RO-W4-54", ReadCsv(await cSvc.ExportSearchDL(null, f, t, null, null, null, null, null, "1", null, null, null)));
        Assert.Equal(200, ((ObjectResult)await cSvc.PrintDL(null, f, t, null, null, null, null, null, "1", null, null, null)).StatusCode);
    }

    [Fact]
    public async Task W4_08_09_10_WarrantyReports_HTCRLU_HTCRLUU_HTMV()
    {
        using var env = CreateEnv();
        var ctx54 = DealerContext("VNN054");
        var ctxHq = HqContext();
        var f = DateTime.Today.AddDays(-10);
        var t = DateTime.Today;

        var cRlu = new SerROWarrantyReportHTCRLUApiController(new SerROWarrantyReportHTCRLUService(env.Db)) { ControllerContext = ctx54 };
        AssertError(await cRlu.SearchHQ(null, null, f, t, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        cRlu.ControllerContext = ctxHq;
        AssertError(await cRlu.SearchHQ(null, null, null, t, null), 400, "ErrCarSv.Ser_ROWarrantyReportHTCRLU_SearchHQ_InvalidFromDate");
        using var dRlu = AsDoc(await cRlu.SearchHQ(null, null, f, t, null));
        Assert.Contains(dRlu.RootElement.GetProperty("items").EnumerateArray(), x => x.GetProperty("rowNo").GetString() == "WR-HTMV-54");
        Assert.Contains("HTC-WR-54", ReadCsv(await cRlu.ExportHQ(null, null, f, t, null)));

        var cRluu = new SerROWarrantyReportHTCRLUUApiController(new SerROWarrantyReportHTCRLUUService(env.Db)) { ControllerContext = ctx54 };
        AssertError(await cRluu.SearchHQ(null, null, null, null, f, t, null, null, null, "1"), 403, "ErrCarSv.Sys_Access_CheckDeny");
        cRluu.ControllerContext = ctxHq;
        using var dRluu = AsDoc(await cRluu.SearchHQ(null, null, null, null, f, t, null, "RLUUXX", null, "1"));
        var rluuList = dRluu.RootElement.GetProperty("data").GetProperty("lst_Ser_ROWarrantyReport");
        Assert.Single(rluuList.EnumerateArray());
        Assert.Equal("WR-SOLATI-01", rluuList[0].GetProperty("rowNo").GetString());
        Assert.Single(dRluu.RootElement.GetProperty("data").GetProperty("lst_Ser_ROWarrantyReportPartItems").EnumerateArray());
        Assert.Contains("RLUUXX0001", ReadCsv(await cRluu.ExportSearchHQ(null, null, null, null, f, t, null, "RLUUXX", null, "1")));

        var cHtmv = new SerROWarrantyReportHTMVApiController(new SerROWarrantyReportHTMVService(env.Db)) { ControllerContext = ctx54 };
        AssertError(await cHtmv.SearchHQ(null, null, f, t, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        cHtmv.ControllerContext = ctxHq;
        AssertError(await cHtmv.SearchHQ(null, null, t, f, null), 400, "ErrCarSv.Ser_ROWarrantyReportHTMV_SearchHQ_Fromdatecannotbelessthanarrivaldate");
        using var dHtmv = AsDoc(await cHtmv.SearchHQ("VNN001", "HTMV", f, t, null));
        var htmvList = dHtmv.RootElement.GetProperty("items");
        Assert.Single(htmvList.EnumerateArray());
        Assert.Equal("WR-VNN001-HTMV-003", htmvList[0].GetProperty("rowNo").GetString());
        Assert.Contains("RLHHTMV0000009003", ReadCsv(await cHtmv.ExportHQ("VNN001", null, f, t, null)));
    }

    [Fact]
    public async Task W4_11_13_14_ServiceStatus_StatusServiceAdmin_TotalStockRepairOrder()
    {
        using var env = CreateEnv();
        var ctx54 = DealerContext("VNN054");
        var f = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        var cSs = new ServiceStatusApiController(new ServiceStatusService(env.Db)) { ControllerContext = ctx54 };
        using var dSs = AsDoc(await cSs.SearchDL("VNN001", null, "1", null, null, null, "1", null, null, 0, 50));
        var listSs = dSs.RootElement.GetProperty("items");
        Assert.True(listSs.GetArrayLength() >= 2);
        Assert.DoesNotContain(listSs.EnumerateArray(), x => x.GetProperty("roNo").GetString() == "RO-W4-01");
        Assert.Equal(200, ((ObjectResult)await cSs.SearchWHDL(null, null, null, null, null, null, null, null, null, 0, 10)).StatusCode);

        var cAdmin = new StatusServiceAdminApiController(new StatusServiceAdminService(env.Db)) { ControllerContext = ctx54 };
        using var dAdmin = AsDoc(await cAdmin.SearchDL("VNN001", 0, 50));
        var listAdmin = dAdmin.RootElement.GetProperty("items");
        Assert.Contains(listAdmin.EnumerateArray(), x => x.GetProperty("roNo").GetString() == "RO-W4-TODAY-54" && x.GetProperty("statusNew").GetString() == "Đang sửa chữa");

        var cTsro = new TurboBWave4TotalStockRepairOrderApiController(new TurboBWave4TotalStockRepairOrderService(env.Db)) { ControllerContext = ctx54 };
        using var dTsro = AsDoc(await cTsro.SearchDL("VNN001", f, t, null, null, null, null, "1", null, 0, 50));
        var listTsro = dTsro.RootElement.GetProperty("data").GetProperty("dataList");
        Assert.Contains(listTsro.EnumerateArray(), x => x.GetProperty("roNo").GetString() == "RO-W4-54");
        Assert.DoesNotContain(listTsro.EnumerateArray(), x => x.GetProperty("roNo").GetString() == "RO-W4-TODAY-54");
        Assert.Equal(200, ((ObjectResult)await cTsro.SearchWHDL(null, f, t, null, null, null, null, null, null, 0, 10)).StatusCode);

        AssertError(await cTsro.PrintDL(null, ""), 400, "ErridNCarService.TotalStockRepairOrder_PrintDL_ROIDEmpty");
        AssertError(await cTsro.PrintWHDL(null, env.Roid01.ToString()), 404, "ErridNCarService.TotalStockRepairOrder_PrintWHDL_ROIDNotFound");
        using var pTsro = AsDoc(await cTsro.PrintDL(null, env.Roid54.ToString()));
        var pData = pTsro.RootElement.GetProperty("data");
        Assert.Equal("LS-RO-W4-54", pData.GetProperty("roNo").GetString());
        Assert.Equal(560000m, pData.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(560000m, pData.GetProperty("ser_Part")[0].GetProperty("amount").GetDecimal());
    }

    [Fact]
    public async Task W4_12_SerWarrantyAcceptRpt_8Actions_DL_HQ_And_Detail()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave4SerWarrantyAcceptRptApiController(new TurboBWave4SerWarrantyAcceptRptService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        var f = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        AssertError(await ctrl.SearchHQ("ALL", f, t, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await ctrl.ExportHQ("ALL", f, t, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await ctrl.ExportAllDetailHQ("ALL", f, t, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await ctrl.PrintHQ("ALL", f, t, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await ctrl.PrintDtlHQ("ALL", f, t, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await ctrl.SearchDL(null, "", t, null), 400, "ErrCarSv.SerWarrantyAcceptRpt_SearchDL_InvalidFromDate");

        using var dDl = AsDoc(await ctrl.SearchDL("VNN001", f, t, null));
        var rDl = dDl.RootElement.GetProperty("data");
        Assert.True(rDl.GetArrayLength() >= 1);
        Assert.All(rDl.EnumerateArray(), x => Assert.Equal("VNN054", x.GetProperty("dealerCode").GetString()));
        Assert.Contains(rDl.EnumerateArray(), x => x.GetProperty("rowNo").GetString() == "WR-HTMV-54" && x.GetProperty("totalAmount").GetDecimal() == 605000m);
        Assert.Contains("WR-HTMV-54", ReadCsv(await ctrl.ExportDL(null, f, t, null)));
        Assert.Contains("Phụ tùng", ReadCsv(await ctrl.ExportAllDetailDL(null, f, t, null)));

        ctrl.ControllerContext = HqContext();
        using var dHq = AsDoc(await ctrl.SearchHQ("", f, t, null));
        Assert.True(dHq.RootElement.GetProperty("data").GetArrayLength() >= 2);
        Assert.Contains("WR-SOLATI-01", ReadCsv(await ctrl.ExportHQ("", f, t, null)));
        Assert.Contains("BH Solati", ReadCsv(await ctrl.ExportAllDetailHQ("", f, t, null)));
        Assert.Equal(200, ((ObjectResult)await ctrl.PrintHQ("", f, t, null)).StatusCode);
        Assert.Equal(200, ((ObjectResult)await ctrl.PrintDtlHQ("", f, t, null)).StatusCode);
    }
}
