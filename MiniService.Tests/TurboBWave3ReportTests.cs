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
/// Unit &amp; Integration tests Turbo-B Wave 3 — 15 Report Controllers (49 actions):
/// SerInventoryReportInOutBalance, SerInvReportBalanceRpt, SerInvReportCardStockRpt,
/// SerInvReportInsuranceDebitRpt, SerInvReportPart, SerInvReportPartMinQuantity,
/// SerInvReportPartTopProfit, SerInvReportPartTopRevenue, SerInvReportPartTopRotate,
/// SerInvReportPartTopVariationPrice, SerInvReportRevenueRpt, SerInvReportTotalStockInDetailRpt,
/// SerInvReportTotalStockInRpt, SerInvReportTotalStockOutDetailRpt, SerInvReportTotalStockOutRpt.
/// </summary>
public class TurboBWave3ReportTests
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
        var part54a = db.Parts.First(p => p.DealerCode == "VNN054" && p.Code == "PT001");
        var part54b = db.Parts.First(p => p.DealerCode == "VNN054" && p.Code == "PT002");
        var partLow54 = db.Parts.First(p => p.DealerCode == "VNN054" && p.Code == "PT003");
        part54a.Cost = 150000m;
        part54b.Cost = 220000m;
        partLow54.MinQuantity = 50m;
        partLow54.MinStock = 50;

        var cus01 = new Customer
        {
            Code = "KH-TB3-001", Name = "Lê Văn VNN001", Phone = "0988222001",
            DealerCode = "VNN001", IsActive = "1", CreatedBy = "test"
        };
        db.Customers.Add(cus01);
        db.SaveChanges();

        var car01 = new Car
        {
            Plate = "30A-999.01", Model = "Hyundai SantaFe", ModelCode = "SANTAFE",
            TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai", Year = 2025, Vin = "KMHSF250001",
            DealerCode = "VNN001", CustomerId = cus01.Id, IsActive = "1", CreatedBy = "test"
        };
        db.Cars.Add(car01);

        var part01 = new Part
        {
            Code = "PT-TB3-01", Name = "Lọc gió VNN001", Unit = "cái",
            Price = 500000m, Cost = 300000m, VAT = 10, OnHand = 20, Quantity = 20,
            InStockQuantity = 20, InventoryQuantity = 20, CouldUseQuantity = 20, MinStock = 5, MinQuantity = 5,
            DealerCode = "VNN001", IsActive = "1", CreatedBy = "test"
        };
        db.Parts.Add(part01);
        db.SaveChanges();

        var today = DateTime.Today;
        var prevMonth = today.AddMonths(-1);

        // Nhập kho VNN054 (đầu kỳ & trong kỳ) + VNN001
        db.SerInvStockIns.AddRange(
            new SerInvStockIn
            {
                DealerCode = "VNN054", StockInNo = "PN-TB3-OPEN-54", StockInDate = today.AddDays(-20),
                StockInType = "1", Status = SerInvStockInStatusCode.Finished, SupplierID = "NCC01", SupplierName = "HTC TST",
                Description = "Nhập đầu kỳ", CreatedDate = today.AddDays(-20),
                Details =
                [
                    new SerInvStockInDetail { PartID = part54a.Id, PartCode = part54a.Code, VieName = part54a.Name, Unit = part54a.Unit, Quantity = 10, Price = 140000m, VAT = 10, BeforeTax = 1400000m, AfterTax = 1540000m },
                    new SerInvStockInDetail { PartID = partLow54.Id, PartCode = partLow54.Code, VieName = partLow54.Name, Unit = partLow54.Unit, Quantity = 5, Price = 100000m, VAT = 10, BeforeTax = 500000m, AfterTax = 550000m }
                ]
            },
            new SerInvStockIn
            {
                DealerCode = "VNN054", StockInNo = "PN-TB3-CUR-54", StockInDate = today.AddDays(-2),
                StockInType = "1", Status = SerInvStockInStatusCode.Finished, SupplierID = "NCC01", SupplierName = "HTC TST",
                Description = "Nhập trong kỳ", CreatedDate = today.AddDays(-2),
                Details =
                [
                    new SerInvStockInDetail { PartID = part54a.Id, PartCode = part54a.Code, VieName = part54a.Name, Unit = part54a.Unit, Quantity = 8, Price = 160000m, VAT = 10, BeforeTax = 1280000m, AfterTax = 1408000m },
                    new SerInvStockInDetail { PartID = part54b.Id, PartCode = part54b.Code, VieName = part54b.Name, Unit = part54b.Unit, Quantity = 6, Price = 220000m, VAT = 10, BeforeTax = 1320000m, AfterTax = 1452000m }
                ]
            },
            new SerInvStockIn
            {
                DealerCode = "VNN001", StockInNo = "PN-TB3-CUR-01", StockInDate = today.AddDays(-1),
                StockInType = "1", Status = SerInvStockInStatusCode.Finished, SupplierID = "NCC02", SupplierName = "NCC Khác",
                Description = "Nhập VNN001", CreatedDate = today.AddDays(-1),
                Details =
                [
                    new SerInvStockInDetail { PartID = part01.Id, PartCode = part01.Code, VieName = part01.Name, Unit = part01.Unit, Quantity = 12, Price = 300000m, VAT = 10, BeforeTax = 3600000m, AfterTax = 3960000m }
                ]
            });

        // Xuất kho VNN054 (tháng trước cho SerInvReportPart + trong kỳ) + VNN001
        db.SerInvStockOuts.AddRange(
            new SerInvStockOut
            {
                DealerCode = "VNN054", StockOutNo = "XK-TB3-PREV-54", StockOutTime = prevMonth,
                StockOutType = "1", Status = SerInvStockOutStatusCode.Finished, RONo = "RO-PREV-54", PlateNo = car54.Plate,
                Description = "Xuất tháng trước", TotalAmount = 1100000m, CreatedDate = prevMonth,
                Details =
                [
                    new SerInvStockOutDetail { PartId = part54a.Id, PartCode = part54a.Code, VieName = part54a.Name, Unit = part54a.Unit, Quantity = 4, Price = 250000m, VAT = 10, Amount = 1100000m }
                ]
            },
            new SerInvStockOut
            {
                DealerCode = "VNN054", StockOutNo = "XK-TB3-CUR-54", StockOutTime = today.AddDays(-1),
                StockOutType = "2", Status = SerInvStockOutStatusCode.Finished, RONo = "RO-CUR-54", PlateNo = car54.Plate,
                Description = "Xuất bán ngoài", TotalAmount = 2200000m, CreatedDate = today.AddDays(-1),
                Details =
                [
                    new SerInvStockOutDetail { PartId = part54a.Id, PartCode = part54a.Code, VieName = part54a.Name, Unit = part54a.Unit, Quantity = 5, Price = 260000m, VAT = 10, Amount = 1430000m },
                    new SerInvStockOutDetail { PartId = part54b.Id, PartCode = part54b.Code, VieName = part54b.Name, Unit = part54b.Unit, Quantity = 2, Price = 350000m, VAT = 10, Amount = 770000m }
                ]
            },
            new SerInvStockOut
            {
                DealerCode = "VNN001", StockOutNo = "XK-TB3-CUR-01", StockOutTime = today.AddDays(-1),
                StockOutType = "1", Status = SerInvStockOutStatusCode.Finished, RONo = "RO-CUR-01", PlateNo = car01.Plate,
                Description = "Xuất VNN001", TotalAmount = 1650000m, CreatedDate = today.AddDays(-1),
                Details =
                [
                    new SerInvStockOutDetail { PartId = part01.Id, PartCode = part01.Code, VieName = part01.Name, Unit = part01.Unit, Quantity = 3, Price = 500000m, VAT = 10, Amount = 1650000m }
                ]
            });

        // Bảng giá biến động cho part54a
        db.SerInvPartPrices.AddRange(
            new SerInvPartPrice { DealerCode = "VNN054", PartID = part54a.Id, PartCode = part54a.Code, VieName = part54a.Name, Price = 240000m, DateEffect = today.AddDays(-5), IsActive = "1" },
            new SerInvPartPrice { DealerCode = "VNN054", PartID = part54a.Id, PartCode = part54a.Code, VieName = part54a.Name, Price = 280000m, DateEffect = today.AddDays(-1), IsActive = "1" },
            new SerInvPartPrice { DealerCode = "VNN001", PartID = part01.Id, PartCode = part01.Code, VieName = part01.Name, Price = 500000m, DateEffect = today.AddDays(-2), IsActive = "1" },
            new SerInvPartPrice { DealerCode = "VNN001", PartID = part01.Id, PartCode = part01.Code, VieName = part01.Name, Price = 550000m, DateEffect = today.AddDays(-1), IsActive = "1" }
        );

        // Bảo hiểm + Công nợ bảo hiểm
        db.SerInsurances.AddRange(
            new SerInsurance { DealerCode = "VNN054", InsNo = "BH-PVI", InsVieName = "Bảo hiểm PVI", Address = "Hà Nội", TelePhone = "0243888999", IsActive = "1" },
            new SerInsurance { DealerCode = "VNN001", InsNo = "BH-BV", InsVieName = "Bảo Việt VNN001", Address = "HCM", TelePhone = "0283999000", IsActive = "1" }
        );

        var ro54 = new RepairOrder
        {
            Code = "RO-TB3-54", DealerCode = "VNN054", CarId = car54.Id, CustomerId = cus54.Id,
            Status = ROStatus.Finished, Odometer = 30000, ROType = "SCC",
            ServiceAdvisor = "CVDV Bình", CreatedBy = "cvdv.binh",
            IntakeAt = today.AddDays(-3), PaidCreatedDate = today.AddDays(-2), FinishedAt = today.AddDays(-2),
            CusName = cus54.Name, PlateNo = car54.Plate, FrameNo = car54.Vin,
            ModelName = car54.Model, TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai",
            Lines =
            [
                new RepairLine { Type = LineType.Labor, ItemCode = "CV-01", Name = "Bảo dưỡng", Quantity = 1, UnitPrice = 500000m, Factor = 1, VAT = 10 },
                new RepairLine { Type = LineType.Part, PartId = part54a.Id, ItemCode = part54a.Code, Name = part54a.Name, Quantity = 2, UnitPrice = 250000m, Factor = 1, VAT = 10, ExpenseType = "ROINSURANCE" }
            ]
        };
        var ro01 = new RepairOrder
        {
            Code = "RO-TB3-01", DealerCode = "VNN001", CarId = car01.Id, CustomerId = cus01.Id,
            Status = ROStatus.Paid, Odometer = 15000, ROType = "BDD",
            ServiceAdvisor = "CVDV An", CreatedBy = "cvdv.an",
            IntakeAt = today.AddDays(-2), PaidCreatedDate = today.AddDays(-1), FinishedAt = today.AddDays(-1),
            CusName = cus01.Name, PlateNo = car01.Plate, FrameNo = car01.Vin,
            ModelName = car01.Model, TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai",
            Lines = [new RepairLine { Type = LineType.Labor, ItemCode = "CV-02", Name = "Sửa chữa", Quantity = 1, UnitPrice = 800000m, Factor = 1, VAT = 10 }]
        };
        db.ROs.AddRange(ro54, ro01);
        db.SaveChanges();

        var deb1 = new SerCusDebit { DealerCode = "VNN054", CusId = cus54.Id, ROId = ro54.Id, DebitType = "1", DebitAmount = 200000m, DebitDate = today.AddDays(-2) };
        db.SerCusDebits.AddRange(
            new SerCusDebit { DealerCode = "VNN054", CusId = cus54.Id, ROId = null, InsNo = "BH-PVI", DebitType = "2", DebitAmount = 1000000m, DebitDate = today.AddDays(-20) },
            new SerCusDebit { DealerCode = "VNN054", CusId = cus54.Id, ROId = ro54.Id, InsNo = "BH-PVI", DebitType = "2", DebitAmount = 500000m, DebitDate = today.AddDays(-2) },
            deb1,
            new SerCusDebit { DealerCode = "VNN001", CusId = cus01.Id, ROId = ro01.Id, InsNo = "BH-BV", DebitType = "2", DebitAmount = 900000m, DebitDate = today.AddDays(-1) }
        );
        db.SaveChanges();
        var payCus54 = new SerPayment { DealerCode = "VNN054", CusID = cus54.Id, PaymentNo = "PT-KH-54", PaymentType = "1", PaymentAmount = 50000m, PayDate = today.AddDays(-1) };
        db.SerPayments.AddRange(
            payCus54,
            new SerPayment { DealerCode = "VNN054", InsNo = "BH-PVI", PaymentNo = "PT-BH-54", PaymentType = "2", PaymentAmount = 400000m, PayDate = today.AddDays(-1) },
            new SerPayment { DealerCode = "VNN001", InsNo = "BH-BV", PaymentNo = "PT-BH-01", PaymentType = "2", PaymentAmount = 300000m, PayDate = today.AddDays(-1) }
        );
        db.SaveChanges();
        db.SerPaymentDetails.Add(new SerPaymentDetail { DealerCode = "VNN054", CusDebitID = deb1.Id, PaymentID = payCus54.Id, PaymentDetailAmount = 50000m });

        db.SerPartOOs.Add(new SerPartOO { DealerCode = "VNN054", PartID = part54a.Id, PartCode = part54a.Code, VieName = part54a.Name, SoLuongNo = 3m, SoLuongTra = 1m, OOPlateNo = car54.Plate });
        db.SerSupplierPayments.Add(new SerSupplierPayment
        {
            DealerCode = "VNN054", SupplierPaymentNo = "PTN-TB3-54", SupplierID = "NCC01", SupplierName = "HTC TST",
            SupplierPaymentStatus = "A", ApprDTime = today.AddDays(-1), Description = "Xuất trả NCC",
            Details =
            [
                new SerSupplierPaymentDtl { PartID = part54b.Id, PartCode = part54b.Code, VieName = part54b.Name, Unit = part54b.Unit, StockInID = 1, StockInNo = "PN-TB3-CUR-54", QtyPay = 1m, Price = 220000m, VAT = 10m }
            ]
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
    public async Task W3_01_InOutBalance_HQ_DL_Export_Print_And_Guards()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave3SerInventoryReportInOutBalanceApiController(new TurboBWave3SerInventoryReportInOutBalanceService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        var f = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        // DL -> HQ 403
        AssertError(await ctrl.SearchHQ("ALL", f, t, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await ctrl.ExportSearchHQ("VNN054", f, t, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        AssertError(await ctrl.PrintHQ("VNN054", f, t, null), 403, "ErrCarSv.Sys_Access_CheckDeny");

        // DL scope ép VNN054 dù truyền dealerCode=VNN001
        using var dlDoc = AsDoc(await ctrl.SearchDL("VNN001", f, t, null));
        var rows = dlDoc.RootElement.GetProperty("data").GetProperty("lst_Ser_InventoryReport_InOutBalance");
        Assert.True(rows.GetArrayLength() >= 2);
        foreach (var r in rows.EnumerateArray())
            Assert.Equal("VNN054", r.GetProperty("dealerCode").GetString());

        var csv = ReadCsv(await ctrl.ExportSearchDL(null, f, t, null));
        Assert.Contains("PT001", csv);
        using var printDl = AsDoc(await ctrl.PrintDL(null, f, t, null));
        Assert.True(printDl.RootElement.GetProperty("data").GetProperty("tgnSum").GetDecimal() > 0);

        // HQ sees both dealers & validates date guard
        ctrl.ControllerContext = HqContext();
        using var hqDoc = AsDoc(await ctrl.SearchHQ("ALL", f, t, null));
        Assert.Contains(hqDoc.RootElement.GetProperty("data").GetProperty("lst_Ser_InventoryReport_InOutBalance").EnumerateArray(),
            x => x.GetProperty("dealerCode").GetString() == "VNN001");
        AssertError(await ctrl.SearchHQ("ALL", t, f, null), 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch");
        AssertError(await ctrl.ExportSearchHQ("", f, t, null), 400, "ErrCarSv.Ser_InventoryReport_InOutBalance_ExportSearchHQ_InvalidDealerCode");
        Assert.Contains("PT-TB3-01", ReadCsv(await ctrl.ExportSearchHQ("VNN001", f, t, null)));
        Assert.Equal(200, ((ObjectResult)await ctrl.PrintHQ("VNN054", f, t, null)).StatusCode);
    }

    [Fact]
    public async Task W3_02_BalanceRpt_TypeReport1_2_LikeEscape_And_HQ403()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave3SerInvReportBalanceRptApiController(new TurboBWave3SerInvReportBalanceRptService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        AssertError(await ctrl.SearchHQ("VNN054", t, null, "1", null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        using var dl1 = AsDoc(await ctrl.SearchDL("VNN001", t, null, "1", "PT001"));
        var arr1 = dl1.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportBalanceRpt");
        Assert.Equal(1, arr1.GetArrayLength());
        Assert.Equal("PT001", arr1[0].GetProperty("partCode").GetString());
        Assert.Equal("VNN054", arr1[0].GetProperty("dealerCode").GetString());

        AssertError(await ctrl.SearchDL(null, t, null, "9", null), 400, "ErrCarSv.Ser_InvReportBalanceRpt_InvalidTypeReport");
        AssertError(await ctrl.PrintDL(null, "", null, "1", null), 400, "ErrCarSv.Ser_InvReportBalanceRpt_PrintDL_InvalidToDate");
        Assert.Contains("PT001", ReadCsv(await ctrl.ExportSearchDL(null, t, null, "2", null)));
        Assert.Equal(200, ((ObjectResult)await ctrl.PrintDL(null, t, null, "1", null)).StatusCode);

        ctrl.ControllerContext = HqContext();
        AssertError(await ctrl.SearchHQ("", t, null, "1", null), 400, "ErrCarSv.Ser_InvReportBalanceRpt_SearchHQ_InvalidDealerCode");
        AssertError(await ctrl.PrintHQ("VNN054", "", null, "1", null), 400, "ErrCarSv.Ser_InvReportBalanceRpt_SearchHQ_InvalidToDate");
        using var hq2 = AsDoc(await ctrl.SearchHQ("ALL", t, null, "2", null));
        Assert.True(hq2.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportBalanceRpt").GetArrayLength() >= 2);
        Assert.Contains("PT-TB3-01", ReadCsv(await ctrl.ExportSearchHQ("", t, null, "1", null)));
        Assert.Contains("PT-TB3-01", ReadCsv(await ctrl.ExportSearchHQ("VNN001", t, null, "1", null)));
        Assert.Equal(200, ((ObjectResult)await ctrl.PrintHQ("VNN054", t, null, "1", null)).StatusCode);
    }

    [Fact]
    public async Task W3_03_CardStockRpt_DL_Isolation_And_Errors()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave3SerInvReportCardStockRptApiController(new TurboBWave3SerInvReportCardStockRptService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        var f = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        AssertError(await ctrl.SearchDL(null, "", f, t, null), 400, "ErrCarSv.Ser_InvReportCardStockRpt_SearchDL_InvalidPartCode");
        AssertError(await ctrl.SearchDL(null, "PT-TB3-01", f, t, null), 404, "ErrCarSv.Ser_ReportHistoryCost_PrintDL_SearchDL_NotExistPartCode");

        using var doc = AsDoc(await ctrl.SearchDL("VNN001", "PT001", f, t, null));
        Assert.True(doc.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportCardStockRpt").GetArrayLength() >= 2);
        Assert.Contains("PN-TB3-CUR-54", ReadCsv(await ctrl.ExportSearchDL(null, "PT001", f, t, null)));
        Assert.Equal(200, ((ObjectResult)await ctrl.PrintDL(null, "PT001", f, t, null)).StatusCode);
    }

    [Fact]
    public async Task W3_04_InsuranceDebitRpt_Calc_And_DL_Isolation()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave3SerInvReportInsuranceDebitRptApiController(new TurboBWave3SerInvReportInsuranceDebitRptService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        var f = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        using var doc = AsDoc(await ctrl.SearchDL("VNN001", f, t, null));
        var rows = doc.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportInsuranceDebitRpt");
        Assert.DoesNotContain(rows.EnumerateArray(), x => x.GetProperty("insNo").GetString() == "BH-BV");
        var pvi = rows.EnumerateArray().First(x => x.GetProperty("insNo").GetString() == "BH-PVI");
        Assert.Equal(1000000m, pvi.GetProperty("tgd").GetDecimal());
        Assert.Equal(500000m, pvi.GetProperty("pst").GetDecimal());
        Assert.Equal(400000m, pvi.GetProperty("psg").GetDecimal());
        Assert.Equal(1100000m, pvi.GetProperty("tgc").GetDecimal());

        Assert.Contains("Bảo hiểm PVI", ReadCsv(await ctrl.ExportExcelDL(null, f, t, null)));
        Assert.Equal(200, ((ObjectResult)await ctrl.Print(null, f, t, null)).StatusCode);
        AssertError(await ctrl.SearchDL(null, t, f, null), 400, "ErrCarSv.CommonQueryData_DateQueryNotMatch");
    }

    [Fact]
    public async Task W3_05_InvReportPart_MIP_SOQ_Paging_And_Export()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave3SerInvReportPartApiController(new TurboBWave3SerInvReportPartService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };

        using var doc = AsDoc(await ctrl.SearchDL("VNN001", 26, 13, 5, 7, 10, 14, 0, 10));
        var data = doc.RootElement.GetProperty("data");
        Assert.True(data.GetProperty("itemCount").GetInt32() >= 2);
        var list = data.GetProperty("dataList");
        Assert.DoesNotContain(list.EnumerateArray(), x => x.GetProperty("partCode").GetString() == "PT-TB3-01");
        var pt001 = list.EnumerateArray().First(x => x.GetProperty("partCode").GetString() == "PT001");
        Assert.Equal(4.0, pt001.GetProperty("bo").GetDouble());
        Assert.StartsWith("D", pt001.GetProperty("icC1").GetString());

        var csv = ReadCsv(await ctrl.ExportDL(null, 26, 13, 5, 7, 10, 14));
        Assert.Contains("MIP", csv);
        Assert.Contains("SOQ", csv);
    }

    [Fact]
    public async Task W3_06_PartMinQuantity_FiltersBelowMin_And_Export()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave3SerInvReportPartMinQuantityApiController(new TurboBWave3SerInvReportPartMinQuantityService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        using var doc = AsDoc(await ctrl.SearchDL("VNN001", t, null));
        var rows = doc.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportPartMinQuantity");
        Assert.Contains(rows.EnumerateArray(), x => x.GetProperty("partCode").GetString() == "PT003");
        Assert.Contains("PT003", ReadCsv(await ctrl.ExportSearchDL(null, t, null)));
        AssertError(await ctrl.SearchDL(null, "invalid-date", null), 400, "ErrCarSv.Ser_InvReportPartMinQuantity_SearchDL_InvalidToDate");
    }

    [Fact]
    public async Task W3_07_08_09_10_PartTop_Profit_Revenue_Rotate_VariationPrice()
    {
        using var env = CreateEnv();
        var ctx54 = DealerContext("VNN054");
        var f = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        var cProfit = new TurboBWave3SerInvReportPartTopProfitApiController(new TurboBWave3SerInvReportPartTopProfitService(env.Db)) { ControllerContext = ctx54 };
        using var dProfit = AsDoc(await cProfit.SearchDL("VNN001", f, t, null, "1"));
        var rProfit = dProfit.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportPartTopProfit");
        Assert.Equal(1, rProfit.GetArrayLength());
        Assert.Equal("PT001", rProfit[0].GetProperty("partCode").GetString());
        Assert.Equal(660000m, rProfit[0].GetProperty("profit").GetDecimal());
        Assert.Contains("PT001", ReadCsv(await cProfit.ExportSearchDL(null, f, t, null, "5")));

        var cRev = new TurboBWave3SerInvReportPartTopRevenueApiController(new TurboBWave3SerInvReportPartTopRevenueService(env.Db)) { ControllerContext = ctx54 };
        AssertError(await cRev.SearchDL(null, f, t, null, "abc"), 400, "ErrCarSv.Ser_InvReportPartTopRevenue_SearchDL_InvalidTop");
        using var dRev = AsDoc(await cRev.SearchDL(null, f, t, null, "2"));
        Assert.Equal(2, dRev.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportPartTopRevenue").GetArrayLength());
        Assert.Contains("Doanh thu", ReadCsv(await cRev.ExportSearchDL(null, f, t, null, "2")));

        var cRot = new TurboBWave3SerInvReportPartTopRotateApiController(new TurboBWave3SerInvReportPartTopRotateService(env.Db)) { ControllerContext = ctx54 };
        using var dRot = AsDoc(await cRot.SearchDL(null, f, t, null, "5"));
        Assert.True(dRot.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportPartTopRotate").GetArrayLength() >= 2);
        Assert.Contains("Số lần xuất", ReadCsv(await cRot.ExportSearchDL(null, f, t, null, "5")));

        var cVar = new TurboBWave3SerInvReportPartTopVariationPriceApiController(new TurboBWave3SerInvReportPartTopVariationPriceService(env.Db)) { ControllerContext = ctx54 };
        using var dVar = AsDoc(await cVar.SearchDL("VNN001", f, t, "5", null));
        var rVar = dVar.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportPartTopVariationPrice");
        Assert.Equal(1, rVar.GetArrayLength());
        Assert.Equal("PT001", rVar[0].GetProperty("partCode").GetString());
        Assert.Equal(160000m, rVar[0].GetProperty("minPrice").GetDecimal());
        Assert.True(rVar[0].GetProperty("maxPrice").GetDecimal() >= 280000m);
        Assert.Contains("Số lần biến động giá", ReadCsv(await cVar.ExportSearchDL(null, f, t, "5", null)));
    }

    [Fact]
    public async Task W3_11_RevenueRpt_LikeFilter_And_Print_Export()
    {
        using var env = CreateEnv();
        var ctrl = new TurboBWave3SerInvReportRevenueRptApiController(new TurboBWave3SerInvReportRevenueRptService(env.Db))
        {
            ControllerContext = DealerContext("VNN054")
        };
        var f = DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd");
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        using var doc = AsDoc(await ctrl.SearchDL("VNN001", f, t, "binh", null));
        var rows = doc.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportRevenueRpt");
        Assert.Equal(1, rows.GetArrayLength());
        Assert.Equal("RO-TB3-54", rows[0].GetProperty("roNo").GetString());
        Assert.Equal(1100000m, rows[0].GetProperty("sumAmount").GetDecimal());
        Assert.Equal(150000m, rows[0].GetProperty("debitAmount").GetDecimal());
        Assert.Equal(550000m, rows[0].GetProperty("insAmount").GetDecimal());
        Assert.Equal(50000m, rows[0].GetProperty("revenueCash").GetDecimal()); // chỉ tiền có phiếu thu

        Assert.Contains("RO-TB3-54", ReadCsv(await ctrl.ExportSearchDL(null, f, t, null, null)));
        Assert.Equal(200, ((ObjectResult)await ctrl.PrintDL(null, f, t, null, null)).StatusCode);
        AssertError(await ctrl.SearchDL(null, f, "", null, null), 400, "ErrCarSv.Ser_InvReportRevenueRpt_SearchDL_InvalidToDate");
    }

    [Fact]
    public async Task W3_12_13_TotalStockIn_Detail_And_Summary()
    {
        using var env = CreateEnv();
        var ctx54 = DealerContext("VNN054");
        var f = DateTime.Today.AddDays(-5).ToString("yyyy-MM-dd");
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        var cDtl = new TurboBWave3SerInvReportTotalStockInDetailRptApiController(new TurboBWave3SerInvReportTotalStockInDetailRptService(env.Db)) { ControllerContext = ctx54 };
        AssertError(await cDtl.SearchHQ("ALL", f, t, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        using var dDtl = AsDoc(await cDtl.SearchDL("VNN001", f, t, null));
        Assert.Equal(2, dDtl.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportTotalStockInDetailRpt").GetArrayLength());
        Assert.Contains("PT001", ReadCsv(await cDtl.ExportSearchDL(null, f, t, null)));
        Assert.Equal(200, ((ObjectResult)await cDtl.PrintDL(null, f, t, null)).StatusCode);

        cDtl.ControllerContext = HqContext();
        AssertError(await cDtl.SearchHQ("", f, t, null), 400, "ErrCarSv.Ser_InvReportTotalStockInDetailRpt_SearchHQ_InvalidDealerCode");
        Assert.Contains("PT-TB3-01", ReadCsv(await cDtl.ExportSearchHQ("", f, t, null)));
        Assert.Contains("PT-TB3-01", ReadCsv(await cDtl.ExportSearchHQ("VNN001", f, t, null)));
        Assert.Equal(200, ((ObjectResult)await cDtl.PrintHQ("ALL", f, t, null)).StatusCode);

        var cSum = new TurboBWave3SerInvReportTotalStockInRptApiController(new TurboBWave3SerInvReportTotalStockInRptService(env.Db)) { ControllerContext = ctx54 };
        using var dSum = AsDoc(await cSum.SearchDL("VNN001", f, t, null));
        var rSum = dSum.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportTotalStockInRpt");
        Assert.Equal(1, rSum.GetArrayLength());
        Assert.Equal("PN-TB3-CUR-54", rSum[0].GetProperty("stockInNo").GetString());
        Assert.Contains("PN-TB3-CUR-54", ReadCsv(await cSum.ExportExcelDL(null, f, t, null)));
        Assert.Equal(200, ((ObjectResult)await cSum.Print(null, f, t, null)).StatusCode);
    }

    [Fact]
    public async Task W3_14_15_TotalStockOut_Detail_And_Summary()
    {
        using var env = CreateEnv();
        var ctx54 = DealerContext("VNN054");
        var f = DateTime.Today.AddDays(-5).ToString("yyyy-MM-dd");
        var t = DateTime.Today.ToString("yyyy-MM-dd");

        var cDtl = new TurboBWave3SerInvReportTotalStockOutDetailRptApiController(new TurboBWave3SerInvReportTotalStockOutDetailRptService(env.Db)) { ControllerContext = ctx54 };
        AssertError(await cDtl.SearchHQ("ALL", f, t, null), 403, "ErrCarSv.Sys_Access_CheckDeny");
        using var dDtl = AsDoc(await cDtl.SearchDL("VNN001", f, t, null));
        var outRows = dDtl.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportTotalStockOutDetailRpt");
        Assert.Equal(3, outRows.GetArrayLength());
        Assert.Contains(outRows.EnumerateArray(), x => x.GetProperty("partCode").GetString() == "PT002" && x.GetProperty("price").GetDecimal() == 220000m);
        Assert.Contains("PT001", ReadCsv(await cDtl.ExportSearchDL(null, f, t, null)));
        Assert.Equal(200, ((ObjectResult)await cDtl.PrintDL(null, f, t, null)).StatusCode);

        cDtl.ControllerContext = HqContext();
        AssertError(await cDtl.SearchHQ("", f, t, null), 400, "ErrCarSv.Ser_InvReportTotalStockOutDetailRpt_SearchHQ_InvalidDealerCode");
        AssertError(await cDtl.ExportSearchHQ("", f, t, null), 400, "ErrCarSv.Ser_InvReportTotalStockOutDetailRpt_ExportSearchHQ_InvalidDealerCode");
        Assert.Contains("PT-TB3-01", ReadCsv(await cDtl.ExportSearchHQ("ALL", f, t, null)));
        Assert.Contains("PT-TB3-01", ReadCsv(await cDtl.ExportSearchHQ("VNN001", f, t, null)));
        Assert.Equal(200, ((ObjectResult)await cDtl.PrintHQ("ALL", f, t, null)).StatusCode);

        var cSum = new TurboBWave3SerInvReportTotalStockOutRptApiController(new TurboBWave3SerInvReportTotalStockOutRptService(env.Db)) { ControllerContext = ctx54 };
        using var dSum = AsDoc(await cSum.SearchDL("VNN001", f, t, null));
        var rSum = dSum.RootElement.GetProperty("data").GetProperty("lst_Ser_InvReportTotalStockOutRpt");
        Assert.Equal(2, rSum.GetArrayLength());
        Assert.Contains(rSum.EnumerateArray(), x => x.GetProperty("stockOutNo").GetString() == "XK-TB3-CUR-54");
        Assert.Contains(rSum.EnumerateArray(), x => x.GetProperty("stockOutNo").GetString() == "PTN-TB3-54" && x.GetProperty("stockOutType").GetString() == "Xuất trả nhà cung cấp");
        Assert.Contains("XK-TB3-CUR-54", ReadCsv(await cSum.ExportExcelDL(null, f, t, null)));
        Assert.Equal(200, ((ObjectResult)await cSum.Print(null, f, t, null)).StatusCode);
    }
}
