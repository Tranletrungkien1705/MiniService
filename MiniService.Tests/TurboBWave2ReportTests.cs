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
/// Unit &amp; Integration tests Turbo-B Wave 2 — 15 Report Controllers (42 actions):
/// RptDMSSerWarrantyMainPart, RptDMSSerXeConHanBaoHanh, RptDMSSerXeLuuKho,
/// RptInventoryBalanceGroupByPart, RptInventoryBalanceStationInvQtyMin,
/// RptSerCamMarketingHTCSummary, RptSerRODetail, RptSlowRotationParts,
/// RptVehicleServiceFrequency, Ser_InvReportCusDebitRpt, SerCampaignDealerRpt,
/// SerCountCustomer, SerCountCustomerOnlyHTC, SerCountCustomerToHTC, SerCustomerCareRpt.
/// </summary>
public class TurboBWave2ReportTests
{
    private sealed record TestEnv(AppDbContext Db, SqliteConnection Cn) : IDisposable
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

        var cus54 = db.Customers.First(c => c.DealerCode == "VNN054");
        var car54 = db.Cars.First(c => c.DealerCode == "VNN054");
        car54.WarrantyRegistrationDate ??= DateTime.Today.AddMonths(-6);
        car54.WarrantyExpiresDate ??= DateTime.Today.AddYears(2);

        var cus01 = new Customer
        {
            Code = "KH-TB2-001", Name = "Trần Minh VNN001", Phone = "0988111001",
            DealerCode = "VNN001", IsActive = "1", CreatedBy = "test"
        };
        db.Customers.Add(cus01);
        db.SaveChanges();

        var car01 = new Car
        {
            Plate = "29A-888.01", Model = "Hyundai Tucson 2025", ModelCode = "TUCSON",
            TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai", Year = 2025, Vin = "KMHXX250001",
            DealerCode = "VNN001", CustomerId = cus01.Id,
            WarrantyRegistrationDate = DateTime.Today.AddMonths(-3),
            WarrantyExpiresDate = DateTime.Today.AddYears(3),
            DateBuyCar = DateTime.Today.AddDays(-10), CreatedDate = DateTime.Today.AddDays(-20),
            IsActive = "1", CreatedBy = "test"
        };
        var carKho54 = new Car
        {
            Plate = "CHUA-DK-54", Model = "Hyundai Accent", ModelCode = "ACCENT",
            TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai", Year = 2026, Vin = "RLHXXKHO0054",
            DealerCode = "VNN054", CustomerId = cus54.Id,
            WarrantyRegistrationDate = null,
            DateBuyCar = DateTime.Today.AddDays(-5), CreatedDate = DateTime.Today.AddDays(-15),
            IsActive = "1", CreatedBy = "test"
        };
        db.Cars.AddRange(car01, carKho54);
        db.SaveChanges();

        var part1 = db.Parts.OrderBy(p => p.Id).First();
        var part2 = db.Parts.First(p => p.Code == "PT002" && p.DealerCode == "VNN054");
        var partLow54 = db.Parts.First(p => p.Code == "PT003" && p.DealerCode == "VNN054");
        var part01 = new Part
        {
            Code = "PT-TB2-01", TSTPartCode = part2.TSTPartCode ?? "26300-35505",
            Name = part2.Name, EngName = part2.EngName, Unit = part2.Unit,
            Price = part2.Price, Cost = part2.Cost, VAT = 10, OnHand = 25, Quantity = 25,
            InStockQuantity = 25, InventoryQuantity = 25, CouldUseQuantity = 25, MinStock = 5, MinQuantity = 5,
            DealerCode = "VNN001", IsActive = "1", CreatedBy = "test"
        };
        db.Parts.Add(part01);
        db.SaveChanges();

        // Đảm bảo có dòng BOM tồn kho dưới mức tối thiểu cho VNN054 (OnHand PT003 = 8 < QtyMin = 15)
        var bom = db.MstBOMs.Include(b => b.Details).First(b => b.BOMCode == "BOM-BD40K");
        foreach (var d in bom.Details.Where(x => x.PartCode == "PT003"))
            d.QtyMin = 15;

        // Nhập/xuất kho quá 90 ngày cho báo cáo phụ tùng chậm luân chuyển
        db.SerInvStockIns.Add(new SerInvStockIn
        {
            DealerCode = "VNN054", StockInNo = "PN-TB2-OLD-54", StockInDate = DateTime.Today.AddDays(-120),
            StockInType = "1", Status = SerInvStockInStatusCode.Finished, CreatedDate = DateTime.Today.AddDays(-120),
            Details = [new SerInvStockInDetail { PartID = partLow54.Id, PartCode = partLow54.Code, VieName = partLow54.Name, Unit = partLow54.Unit, Quantity = 5, Price = partLow54.Cost }]
        });
        db.SerInvStockOuts.Add(new SerInvStockOut
        {
            DealerCode = "VNN001", StockOutNo = "XK-TB2-OLD-01", StockOutTime = DateTime.Today.AddDays(-100),
            StockOutType = "2", Status = SerInvStockOutStatusCode.Finished, CreatedDate = DateTime.Today.AddDays(-100),
            Details = [new SerInvStockOutDetail { PartId = part01.Id, PartCode = part01.Code, VieName = part01.Name, Unit = part01.Unit, Quantity = 2, Price = part01.Price, VAT = 10 }]
        });

        var ro54 = new RepairOrder
        {
            Code = "RO-TB2-54", DealerCode = "VNN054", CarId = car54.Id, CustomerId = cus54.Id,
            Status = ROStatus.Finished, Odometer = 25000, ROType = "SCC",
            ServiceAdvisor = "CVDV Nam", CreatedBy = "test",
            IntakeAt = DateTime.Today.AddDays(-3), FinishedAt = DateTime.Today.AddDays(-2),
            CusName = cus54.Name, PlateNo = car54.Plate, FrameNo = car54.Vin,
            ModelName = car54.Model, TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai",
            CustomerRequest = "Chiến dịch triệu hồi MKT-2026",
            Lines =
            [
                new RepairLine { Type = LineType.Labor, ItemCode = "CD-CAM", Name = "Công kiểm tra chiến dịch", Quantity = 1, UnitPrice = 300000, Factor = 1, VAT = 10, ROType = "SCC", ExpenseType = "ROWARRANTY", CamId = "CAM-2026", CamMarketingNo = "MKT-2026" },
                new RepairLine { Type = LineType.Part, PartId = part1.Id, ItemCode = part1.Code, Name = part1.Name, Unit = part1.Unit, Quantity = 2, Need = 2, UnitPrice = 200000, Factor = 1, VAT = 10, ROType = "SCC", ExpenseType = "ROREPAIR", CamId = "CAM-2026", CamMarketingNo = "MKT-2026" }
            ]
        };
        var ro01 = new RepairOrder
        {
            Code = "RO-TB2-01", DealerCode = "VNN001", CarId = car01.Id, CustomerId = cus01.Id,
            Status = ROStatus.Finished, Odometer = 12000, ROType = "BDD",
            ServiceAdvisor = "CVDV Tuấn", CreatedBy = "test",
            IntakeAt = DateTime.Today.AddDays(-2), FinishedAt = DateTime.Today.AddDays(-1),
            CusName = cus01.Name, PlateNo = car01.Plate, FrameNo = car01.Vin,
            ModelName = car01.Model, TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai",
            CustomerRequest = "Bảo dưỡng định kỳ + MKT-2026",
            Lines =
            [
                new RepairLine { Type = LineType.Labor, ItemCode = "BD12K", Name = "Công BD 12k", Quantity = 1, UnitPrice = 400000, Factor = 1, VAT = 10, ROType = "BDD", ExpenseType = "ROREPAIR", CamId = "CAM-2026", CamMarketingNo = "MKT-2026" },
                new RepairLine { Type = LineType.Part, PartId = part01.Id, ItemCode = part01.Code, Name = part01.Name, Unit = part01.Unit, Quantity = 1, Need = 1, UnitPrice = 200000, Factor = 1, VAT = 10, ROType = "BDD", ExpenseType = "ROREPAIR", CamId = "CAM-2026", CamMarketingNo = "MKT-2026" }
            ]
        };
        var ro54b = new RepairOrder
        {
            Code = "RO-TB2-54B", DealerCode = "VNN054", CarId = car54.Id, CustomerId = cus54.Id,
            Status = ROStatus.Finished, Odometer = 26000, ROType = "BDD",
            ServiceAdvisor = "CVDV Nam", CreatedBy = "test",
            IntakeAt = DateTime.Today.AddDays(-1), FinishedAt = DateTime.Today,
            CusName = cus54.Name, PlateNo = car54.Plate, FrameNo = car54.Vin,
            ModelName = car54.Model, TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai",
            CustomerRequest = "Bảo dưỡng lần 2"
        };
        var ro01b = new RepairOrder
        {
            Code = "RO-TB2-01B", DealerCode = "VNN001", CarId = car01.Id, CustomerId = cus01.Id,
            Status = ROStatus.Finished, Odometer = 13000, ROType = "BDD",
            ServiceAdvisor = "CVDV Tuấn", CreatedBy = "test",
            IntakeAt = DateTime.Today.AddDays(-1), FinishedAt = DateTime.Today,
            CusName = cus01.Name, PlateNo = car01.Plate, FrameNo = car01.Vin,
            ModelName = car01.Model, TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai",
            CustomerRequest = "Bảo dưỡng lần 2 VNN001"
        };
        db.ROs.AddRange(ro54, ro01, ro54b, ro01b);
        db.SaveChanges();

        // Báo cáo bảo hành phụ tùng chính (WarrantyStatus = ACCE + FlagMainPart = 1)
        db.SerROWarrantyReports.Add(new SerROWarrantyReport
        {
            ROWNo = "BCBH-TB2-54", DealerCode = "VNN054", ROId = ro54.Id, RONo = ro54.Code,
            CarId = car54.Id, CusId = cus54.Id, FrameNo = car54.Vin, PlateNo = car54.Plate,
            ModelName = car54.Model, WarrantyStatus = SerWarrantyStatusCode.Accepted,
            CreatedDate = DateTime.Today.AddDays(-4), TotalAmount = 950000m,
            PartItems =
            [
                new SerROWarrantyReportPartItem
                {
                    PartId = part1.Id, PartCode = part1.Code, VieName = part1.Name, Unit = part1.Unit,
                    Quantity = 1, Need = 1, Price = 863636m, VAT = 10m, Amount = 950000m,
                    FlagMainPart = "1", ROWPartType = "PTC", WarrantyStatus = SerWarrantyStatusCode.Accepted
                }
            ]
        });

        // Công nợ VNN001 + CSKH VNN001/VNN054 để test cross-dealer DL & status thật
        db.SerCusDebits.Add(new SerCusDebit
        {
            DealerCode = "VNN001", CusId = cus01.Id, ROId = ro01.Id, RONo = ro01.Code, PlateNo = car01.Plate,
            DebitAmount = 3100000m, DebitDate = DateTime.Today, DebitType = "1", Note = "Công nợ VNN001",
            CreatedDate = DateTime.Now, CreatedBy = "test", LogLUDateTime = DateTime.Now, LogLUBy = "test"
        });
        db.SerCustomerCare24hs.AddRange(
            new SerCustomerCare24h
            {
                DealerCode = "VNN001", CusID = cus01.Id, ROID = ro01.Id, CusName = cus01.Name,
                Mobile = cus01.Phone, RONO = ro01.Code, PlateNo = car01.Plate, FrameNo = car01.Vin,
                ModelName = car01.Model, TradeMarkCode = "HYUNDAI", LoaiDichVu = "Bảo dưỡng",
                Status = "CIFB", StatusText = "Đã liên hệ", DanhGiaCuaKH = "Good",
                CreatedDate = DateTime.Today, CreatedBy = "test", LogLUDateTime = DateTime.Now, LogLUBy = "test"
            },
            new SerCustomerCare24h
            {
                DealerCode = "VNN054", CusID = cus54.Id, ROID = ro54.Id, CusName = cus54.Name,
                Mobile = cus54.Phone, RONO = ro54.Code, PlateNo = car54.Plate, FrameNo = car54.Vin,
                ModelName = car54.Model, TradeMarkCode = "HYUNDAI", LoaiDichVu = "Sửa chữa",
                Status = "CIFB", StatusText = "Đã liên hệ", DanhGiaCuaKH = "Rất tốt",
                CreatedDate = DateTime.Today, CreatedBy = "test", LogLUDateTime = DateTime.Now, LogLUBy = "test"
            });

        db.SaveChanges();
        return new TestEnv(db, cn);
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
    public async Task W2_01_WarrantyMainPart_HQ_403DL_And_DateGuard_And_Export()
    {
        using var env = CreateEnv();
        var svc = new TurboBWave2RptDMSSerWarrantyMainPartService(env.Db);
        var dlCtrl = new TurboBWave2RptDMSSerWarrantyMainPartApiController(svc) { ControllerContext = DealerContext("VNN054") };
        var hqCtrl = new TurboBWave2RptDMSSerWarrantyMainPartApiController(svc) { ControllerContext = HqContext() };

        var from = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var to = DateTime.Today.ToString("yyyy-MM-dd");

        AssertError(await dlCtrl.SearchHQ(null, from, to, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.ExportSearchHQ(null, from, to, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await hqCtrl.SearchHQ(null, to, from, null), 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch");
        AssertError(await hqCtrl.ExportSearchHQ(null, "", to, null), 400, "ErrCarSv.Rpt_DMSSer_Warranty_MainPart_ExportSearchHQ_InvalidReportDateFrom");

        using var doc = AsDoc(await hqCtrl.SearchHQ(null, from, to, null));
        var rows = doc.RootElement.GetProperty("data").GetProperty("lst_Rpt_DMSSer_Warranty_MainPart");
        Assert.NotEmpty(rows.EnumerateArray());
        Assert.Contains("VNN054", ReadCsv(await hqCtrl.ExportSearchHQ(null, from, to, null)));
    }

    [Fact]
    public async Task W2_02_XeConHanBaoHanh_HQ_403DL_And_DateGuard_And_Export()
    {
        using var env = CreateEnv();
        var svc = new TurboBWave2RptDMSSerXeConHanBaoHanhService(env.Db);
        var dlCtrl = new TurboBWave2RptDMSSerXeConHanBaoHanhApiController(svc) { ControllerContext = DealerContext("VNN054") };
        var hqCtrl = new TurboBWave2RptDMSSerXeConHanBaoHanhApiController(svc) { ControllerContext = HqContext() };

        var from = DateTime.Today.AddYears(-1).ToString("yyyy-MM-dd");
        var to = DateTime.Today.ToString("yyyy-MM-dd");

        AssertError(await dlCtrl.SearchHQ(null, null, null, null, from, to, null, null, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.ExportSearchHQ(null, null, null, null, from, to, null, null, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await hqCtrl.SearchHQ(null, null, null, null, to, from, null, null, null), 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch");
        AssertError(await hqCtrl.ExportSearchHQ(null, null, null, null, "", to, null, null, null), 400, "ErrCarSv.Rpt_DMSSer_XeConHanBaoHanh_ExportSearchHQ_InvalidWarrantyDateStartFrom");

        using var doc = AsDoc(await hqCtrl.SearchHQ(null, null, null, null, from, to, null, null, null));
        var rows = doc.RootElement.GetProperty("data").GetProperty("lst_Rpt_DMSSer_XeConHanBaoHanh");
        Assert.NotEmpty(rows.EnumerateArray());
        Assert.Contains("KMHXX250001", ReadCsv(await hqCtrl.ExportSearchHQ(null, null, null, null, from, to, null, null, null)));
    }

    [Fact]
    public async Task W2_03_XeLuuKho_HQ_403DL_And_DateGuard_And_Export()
    {
        using var env = CreateEnv();
        var svc = new TurboBWave2RptDMSSerXeLuuKhoService(env.Db);
        var dlCtrl = new TurboBWave2RptDMSSerXeLuuKhoApiController(svc) { ControllerContext = DealerContext("VNN054") };
        var hqCtrl = new TurboBWave2RptDMSSerXeLuuKhoApiController(svc) { ControllerContext = HqContext() };

        var from = DateTime.Today.AddDays(-30).ToString("yyyy-MM-dd");
        var to = DateTime.Today.ToString("yyyy-MM-dd");

        AssertError(await dlCtrl.SearchHQ(null, null, null, null, from, to, null, null, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.ExportSearchHQ(null, null, null, null, from, to, null, null, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await hqCtrl.SearchHQ(null, null, null, null, to, from, null, null, null), 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch");
        AssertError(await hqCtrl.ExportSearchHQ(null, null, null, null, "", to, null, null, null), 400, "ErrCarSv.Rpt_DMSSer_XeLuuKho_ExportSearchHQ_InvalidStoreDateFrom");

        using var doc = AsDoc(await hqCtrl.SearchHQ(null, null, null, null, from, to, null, null, null));
        var rows = doc.RootElement.GetProperty("data").GetProperty("lst_Rpt_DMSSer_XeLuuKho");
        Assert.Contains(rows.EnumerateArray(), x => x.GetProperty("vin").GetString() == "RLHXXKHO0054");
        Assert.Contains("RLHXXKHO0054", ReadCsv(await hqCtrl.ExportSearchHQ(null, null, null, null, from, to, null, null, null)));
    }

    [Fact]
    public async Task W2_04_InventoryBalanceGroupByPart_DL_HQ_Export_Isolation()
    {
        using var env = CreateEnv();
        var svc = new TurboBWave2RptInventoryBalanceGroupByPartService(env.Db);
        var dlCtrl = new TurboBWave2RptInventoryBalanceGroupByPartApiController(svc) { ControllerContext = DealerContext("VNN054") };
        var hqCtrl = new TurboBWave2RptInventoryBalanceGroupByPartApiController(svc) { ControllerContext = HqContext() };

        var code = "26300-35505";

        AssertError(await dlCtrl.SearchHQ(code), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.ExportExcelHQ(code), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.SearchDL("", "VNN054"), 400, "ErridNCarService.RptInventoryBalanceGroupByPartSearchDL_PartCodeEmpty");
        AssertError(await hqCtrl.SearchHQ(""), 400, "ErridNCarService.RptInventoryBalanceGroupByPartSearchHQ_PartCodeEmpty");

        // DL user passes VNN001 -> must still return only VNN054
        using var docDl = AsDoc(await dlCtrl.SearchDL(code, "VNN001"));
        var rowsDl = docDl.RootElement.GetProperty("data").GetProperty("dataList");
        Assert.NotEmpty(rowsDl.EnumerateArray());
        Assert.All(rowsDl.EnumerateArray(), r => Assert.Equal("VNN054", r.GetProperty("dealerCode").GetString()));

        using var docHq = AsDoc(await hqCtrl.SearchHQ(code));
        Assert.True(docHq.RootElement.GetProperty("data").GetProperty("itemCount").GetInt32() >= 2);
        var csv = ReadCsv(await hqCtrl.ExportExcelHQ(code));
        Assert.Contains("VNN054", csv);
        Assert.Contains("VNN001", csv);
    }

    [Fact]
    public async Task W2_05_StationInvQtyMin_HQ_403DL_And_Export()
    {
        using var env = CreateEnv();
        var svc = new TurboBWave2RptInventoryBalanceStationInvQtyMinService(env.Db);
        var dlCtrl = new TurboBWave2RptInventoryBalanceStationInvQtyMinApiController(svc) { ControllerContext = DealerContext("VNN054") };
        var hqCtrl = new TurboBWave2RptInventoryBalanceStationInvQtyMinApiController(svc) { ControllerContext = HqContext() };

        AssertError(await dlCtrl.SearchHQ("ALL", "BOM-BD40K", null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.ExportHQ("ALL", "BOM-BD40K", null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await hqCtrl.ExportHQ("ALL", "", null), 400, "ErrCarSv.Rpt_InventoryBalance_StationInvQtyMin_ExportSearchHQ_InvalidPaymentBomCode");

        using var doc = AsDoc(await hqCtrl.SearchHQ("VNN054", "BOM-BD40K", null));
        var rows = doc.RootElement.GetProperty("data").GetProperty("lst_Rpt_InventoryBalance_StationInvQtyMin");
        Assert.Contains(rows.EnumerateArray(), x => x.GetProperty("partCode").GetString() == "PT003");
        Assert.Contains("PT003", ReadCsv(await hqCtrl.ExportHQ("VNN054", "BOM-BD40K", null)));
    }

    [Fact]
    public async Task W2_06_CamMarketingHTCSummary_HQ_403DL_And_Export()
    {
        using var env = CreateEnv();
        var svc = new TurboBWave2RptSerCamMarketingHTCSummaryService(env.Db);
        var dlCtrl = new TurboBWave2RptSerCamMarketingHTCSummaryApiController(svc) { ControllerContext = DealerContext("VNN054") };
        var hqCtrl = new TurboBWave2RptSerCamMarketingHTCSummaryApiController(svc) { ControllerContext = HqContext() };

        var from = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var to = DateTime.Today.ToString("yyyy-MM-dd");

        AssertError(await dlCtrl.SearchHQ("ALL", from, to, "MKT-2026", null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.ExportSearchHQ("ALL", from, to, "MKT-2026", null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await hqCtrl.SearchHQ("ALL", from, to, "", null), 400, "ErrCarSv.Rpt_SerCamMarketingHTC_Summary_SearchHQ_InvalidCamMarketingNo");
        AssertError(await hqCtrl.ExportSearchHQ("ALL", to, from, "MKT-2026", null), 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch");

        using var doc = AsDoc(await hqCtrl.SearchHQ("ALL", from, to, "MKT-2026", null));
        var rows = doc.RootElement.GetProperty("data").GetProperty("lst_Rpt_SerCamMarketingHTC_Summary");
        Assert.NotEmpty(rows.EnumerateArray());
        var csv = ReadCsv(await hqCtrl.ExportSearchHQ("ALL", from, to, "MKT-2026", null));
        Assert.Contains("VNN054", csv);
        Assert.Contains("VNN001", csv);
    }

    [Fact]
    public async Task W2_07_RptSerRODetail_DL_HQ_Export_Isolation_And_DateGuard()
    {
        using var env = CreateEnv();
        var svc = new TurboBWave2RptSerRODetailService(env.Db);
        var dlCtrl = new TurboBWave2RptSerRODetailApiController(svc) { ControllerContext = DealerContext("VNN054") };
        var hqCtrl = new TurboBWave2RptSerRODetailApiController(svc) { ControllerContext = HqContext() };

        var from = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var to = DateTime.Today.ToString("yyyy-MM-dd");

        AssertError(await dlCtrl.SearchHQ("ALL", from, to, null, null, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.ExportExcelHQ("ALL", from, to, null, null, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.SearchDL("VNN054", to, from, null, null, null), 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch");

        using var docDl = AsDoc(await dlCtrl.SearchDL("VNN001", from, to, null, null, null));
        var rowsDl = docDl.RootElement.GetProperty("data").GetProperty("list_Rpt_SerRO_Detail");
        Assert.NotEmpty(rowsDl.EnumerateArray());
        Assert.All(rowsDl.EnumerateArray(), x => Assert.Equal("VNN054", x.GetProperty("dealerCode").GetString()));

        var csvDl = ReadCsv(await dlCtrl.ExportExcelDL("VNN001", from, to, null, null, null));
        Assert.Contains("RO-TB2-54", csvDl);
        Assert.DoesNotContain("RO-TB2-01", csvDl);

        var csvHq = ReadCsv(await hqCtrl.ExportExcelHQ("ALL", from, to, null, null, null));
        Assert.Contains("RO-TB2-54", csvHq);
        Assert.Contains("RO-TB2-01", csvHq);
    }

    [Fact]
    public async Task W2_08_SlowRotationParts_DL_HQ_Export_Isolation()
    {
        using var env = CreateEnv();
        var svc = new TurboBWave2RptSlowRotationPartsService(env.Db);
        var dlCtrl = new TurboBWave2RptSlowRotationPartsApiController(svc) { ControllerContext = DealerContext("VNN054") };
        var hqCtrl = new TurboBWave2RptSlowRotationPartsApiController(svc) { ControllerContext = HqContext() };

        var from = DateTime.Today.AddDays(-365).ToString("yyyy-MM-dd");
        var to = DateTime.Today.ToString("yyyy-MM-dd");

        AssertError(await dlCtrl.SearchHQ("VNN054", null, null, null, null, null, null, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.ExportSearchHQ("VNN054", null, null, null, null, null, null, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await hqCtrl.SearchHQ("", null, null, null, null, null, null, null), 400, "ErrCarSv.Rpt_SlowRotationParts_SearchHQ_InvalidDealerCode");
        AssertError(await dlCtrl.SearchDL("VNN054", null, null, null, null, to, from, null), 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch");

        using var docDl = AsDoc(await dlCtrl.SearchDL("VNN001", null, null, "10", null, from, to, null));
        var rowsDl = docDl.RootElement.GetProperty("data").GetProperty("lst_Rpt_SlowRotationParts");
        Assert.NotEmpty(rowsDl.EnumerateArray());
        Assert.All(rowsDl.EnumerateArray(), x => Assert.Equal("VNN054", x.GetProperty("dealerCode").GetString()));

        var csvDl = ReadCsv(await dlCtrl.ExportSearchDL("VNN001", null, null, null, null, from, to, null));
        Assert.Contains("VNN054", csvDl);
        Assert.DoesNotContain("VNN001", csvDl);

        var csvHq = ReadCsv(await hqCtrl.ExportSearchHQ("ALL", null, null, null, null, from, to, null));
        Assert.Contains("VNN054", csvHq);
        Assert.Contains("VNN001", csvHq);
    }

    [Fact]
    public async Task W2_09_VehicleServiceFrequency_DL_HQ_Export_And_1YearGuard()
    {
        using var env = CreateEnv();
        var svc = new TurboBWave2RptVehicleServiceFrequencyService(env.Db);
        var dlCtrl = new TurboBWave2RptVehicleServiceFrequencyApiController(svc) { ControllerContext = DealerContext("VNN054") };
        var hqCtrl = new TurboBWave2RptVehicleServiceFrequencyApiController(svc) { ControllerContext = HqContext() };

        var from = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var to = DateTime.Today.ToString("yyyy-MM-dd");

        AssertError(await dlCtrl.SearchHQ("ALL", from, to, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.ExportHQ("ALL", from, to, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.SearchDL("VNN054", to, from, null), 400, "ErrCarSv.Rpt_Vehicle_Service_Frequency_SearchDL_InvalidDateTimeSearch");
        AssertError(await hqCtrl.ExportHQ("ALL", "2024-01-01", "2026-06-01", null), 400, "ErrCarSv.RptVehicleServiceFrequency_ExportHQ_OnlyBeenSearchAboutFor1Year");

        using var docDl = AsDoc(await dlCtrl.SearchDL("VNN001", from, to, null));
        var dtlDl = docDl.RootElement.GetProperty("data").GetProperty("lst_Rpt_Vehicle_Service_FrequencyDtl");
        Assert.NotEmpty(dtlDl.EnumerateArray());
        Assert.All(dtlDl.EnumerateArray(), x => Assert.Equal("VNN054", x.GetProperty("dealerCode").GetString()));

        Assert.Contains("VNN054", ReadCsv(await dlCtrl.ExportDL("VNN001", from, to, null)));
        var csvHq = ReadCsv(await hqCtrl.ExportHQ("ALL", from, to, null));
        Assert.Contains("VNN054", csvHq);
        Assert.Contains("VNN001", csvHq);
    }

    [Fact]
    public async Task W2_10_CusDebitRpt_DL_Search_Export_Print_And_DateGuard()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave2SerInvReportCusDebitRptApiController(new TurboBWave2SerInvReportCusDebitRptService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };

        var from = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var to = DateTime.Today.ToString("yyyy-MM-dd");

        AssertError(await ctrl.SearchDL("VNN054", to, from, null), 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch");
        AssertError(await ctrl.ExportSearchDL("VNN054", "", to, null), 400, "ErrCarSv.Ser_InvReportCusDebitRpt_ExportSearchDL_InvalidFromDate");
        AssertError(await ctrl.PrintDL("VNN054", from, "", null), 400, "ErrCarSv.Ser_InvReportCusDebitRpt_PrintDL_InvalidToDate");

        using var doc = AsDoc(await ctrl.SearchDL("VNN001", from, to, null));
        var rows = doc.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportCusDebitRpt");
        Assert.NotEmpty(rows.EnumerateArray());
        Assert.All(rows.EnumerateArray(), r => Assert.Equal("VNN054", r.GetProperty("dealerCode").GetString()));

        var csv = ReadCsv(await ctrl.ExportSearchDL("VNN001", from, to, null));
        Assert.DoesNotContain("Trần Minh VNN001", csv);

        using var pDoc = AsDoc(await ctrl.PrintDL("VNN054", from, to, null));
        Assert.True(pDoc.RootElement.GetProperty("ok").GetBoolean());
    }

    [Fact]
    public async Task W2_11_SerCampaignDealerRpt_DL_HQ_Export_And_403()
    {
        using var env = CreateEnv();
        var svc = new TurboBWave2SerCampaignDealerRptService(env.Db);
        var dlCtrl = new TurboBWave2SerCampaignDealerRptApiController(svc) { ControllerContext = DealerContext("VNN054") };
        var hqCtrl = new TurboBWave2SerCampaignDealerRptApiController(svc) { ControllerContext = HqContext() };

        AssertError(await dlCtrl.SearchHQ("VNN054", "CAM-2026", null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await dlCtrl.ExportHQ("VNN054", "CAM-2026", null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await hqCtrl.SearchHQ("VNN054", "", null), 400, "ErrCarSv.Ser_CampaignDealerRpt_SearchHQ_InvalidCamID");

        // DL user passes VNN001 -> scoped strictly to VNN054
        using var docDl = AsDoc(await dlCtrl.SearchDL("VNN001", "CAM-2026", null));
        Assert.Equal("VNN054", docDl.RootElement.GetProperty("data").GetProperty("lst_Ser_CampaignDealerRpt").GetProperty("dealerCode").GetString());
        Assert.NotEmpty(docDl.RootElement.GetProperty("data").GetProperty("lst_Rpt_Campaign_Part").EnumerateArray());

        var csvDl = ReadCsv(await dlCtrl.ExportDL("VNN001", "CAM-2026", null));
        Assert.Contains("RO-TB2-54", csvDl);
        Assert.DoesNotContain("RO-TB2-01", csvDl);
        Assert.Contains("RO-TB2-01", ReadCsv(await hqCtrl.ExportHQ("VNN001", "CAM-2026", null)));
    }

    [Fact]
    public async Task W2_12_To_15_CountCustomer_DL_OnlyHTC_ToHTC_And_CustomerCareRpt()
    {
        using var env = CreateEnv();
        var from = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var to = DateTime.Today.ToString("yyyy-MM-dd");

        // 12. SerCountCustomer (DL)
        var ccCtrl = new TurboBWave2SerCountCustomerApiController(new TurboBWave2SerCountCustomerService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        AssertError(await ccCtrl.SearchDL("VNN054", to, from, null, null), 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch");
        AssertError(await ccCtrl.PrintDL("VNN054", "", to, null, null), 400, "ErrCarSv.Ser_Count_Customer_PrintDL_InvalidFromDate");
        using (var d = AsDoc(await ccCtrl.SearchDL("VNN001", from, to, null, "HYUNDAI")))
            Assert.NotEmpty(d.RootElement.GetProperty("data").GetProperty("lst_Ser_Count_Customer").EnumerateArray());
        var csvCc = ReadCsv(await ccCtrl.ExportSearchDL("VNN001", from, to, null, "HYUNDAI"));
        Assert.Contains("Hyundai", csvCc);
        Assert.DoesNotContain("29A-888.01", csvCc);
        using (var p = AsDoc(await ccCtrl.PrintDL("VNN054", from, to, null, null)))
            Assert.True(p.RootElement.GetProperty("ok").GetBoolean());

        // 13. SerCountCustomerOnlyHTC (HQ)
        var htcSvc = new TurboBWave2SerCountCustomerOnlyHTCService(env.Db);
        var htcDl = new TurboBWave2SerCountCustomerOnlyHTCApiController(htcSvc) { ControllerContext = DealerContext("VNN054") };
        var htcHq = new TurboBWave2SerCountCustomerOnlyHTCApiController(htcSvc) { ControllerContext = HqContext() };
        AssertError(await htcDl.SearchHQ("ALL", from, to, null, null, null, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await htcDl.ExportSearchHQ("ALL", from, to, null, null, null, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await htcDl.PrintHQ("ALL", from, to, null, null, null, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await htcHq.SearchHQ("", from, to, null, null, null, null), 400, "ErrCarSv.Ser_Count_Customer_OnlyHTC_SearchHQ_InvalidDealerCode");
        AssertError(await htcHq.SearchHQ("ALL", to, from, null, null, null, null), 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch");
        using (var d = AsDoc(await htcHq.SearchHQ("ALL", from, to, null, null, null, null)))
            Assert.NotEmpty(d.RootElement.GetProperty("data").GetProperty("lst_Ser_Count_Customer_OnlyHTC").EnumerateArray());
        var csvHtc = ReadCsv(await htcHq.ExportSearchHQ("ALL", from, to, null, null, null, null));
        Assert.Contains("RO-TB2-54", csvHtc);
        Assert.Contains("RO-TB2-01", csvHtc);
        using (var p = AsDoc(await htcHq.PrintHQ("ALL", from, to, null, null, null, null)))
            Assert.True(p.RootElement.GetProperty("ok").GetBoolean());

        // 14. SerCountCustomerToHTC (DL)
        var toCtrl = new TurboBWave2SerCountCustomerToHTCApiController(new TurboBWave2SerCountCustomerToHTCService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        AssertError(await toCtrl.SearchDL("VNN054", to, from, null, null), 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch");
        using (var d = AsDoc(await toCtrl.SearchDL("VNN001", from, to, null, null)))
            Assert.NotEmpty(d.RootElement.GetProperty("data").GetProperty("lst_Ser_Count_Customer_ToHTC").EnumerateArray());
        var csvTo = ReadCsv(await toCtrl.ExportSearchDL("VNN001", from, to, null, null));
        Assert.Contains("RO-TB2-54", csvTo);
        Assert.DoesNotContain("RO-TB2-01", csvTo);
        using (var p = AsDoc(await toCtrl.PrintDL("VNN054", from, to, null, null)))
            Assert.True(p.RootElement.GetProperty("ok").GetBoolean());

        // 15. SerCustomerCareRpt (DL)
        var careCtrl = new TurboBWave2SerCustomerCareRptApiController(new TurboBWave2SerCustomerCareRptService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        AssertError(await careCtrl.SearchDL("VNN054", to, from, null), 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch");
        AssertError(await careCtrl.SearchDL("VNN054", "bad-date", to, null), 400, "ErrCarSv.Ser_CustomerCareRpt_SearchDL_InvalidFromDate");
        using (var d = AsDoc(await careCtrl.SearchDL("VNN001", from, to, null)))
        {
            var arr = d.RootElement.GetProperty("data").GetProperty("lst_Ser_CustomerCareRpt");
            var types = arr.EnumerateArray().Select(x => x.GetProperty("careType").GetString()).ToList();
            Assert.Equal(5, types.Count);
            Assert.Contains("Thông báo khuyến mãi", types);
            var r24 = arr.EnumerateArray().First(x => x.GetProperty("careType").GetString() == "24h");
            Assert.True(r24.GetProperty("total").GetInt32() >= 1);
            Assert.True(r24.GetProperty("isContact").GetInt32() >= 1);
        }
    }
}
