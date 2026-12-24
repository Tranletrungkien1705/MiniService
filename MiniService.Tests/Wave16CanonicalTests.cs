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
/// Unit &amp; Integration tests Wave 16 FINAL-A:
/// 4 controllers cuối nhánh master (RepairOrder 16 actions, SerROWarrantyReportHTCRLU, SerROWarrantyReportHTCRLUU, SerROWarrantyReportHTMV)
/// + regression 7 mục AUDIT_FIX_QUEUE_MiniService_W15.
/// </summary>
public class Wave16CanonicalTests
{
    private sealed record TestEnv(
        AppDbContext Db,
        SqliteConnection Cn,
        RepairOrderPrintService RoPrintSvc,
        SerROWarrantyReportHTCRLUService RluSvc,
        SerROWarrantyReportHTCRLUUService RluuSvc,
        SerROWarrantyReportHTMVService HtmvSvc) : IDisposable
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
        return new TestEnv(
            db, cn,
            new RepairOrderPrintService(db),
            new SerROWarrantyReportHTCRLUService(db),
            new SerROWarrantyReportHTCRLUUService(db),
            new SerROWarrantyReportHTMVService(db));
    }

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private static T Prop<T>(object obj, string propName)
    {
        var json = JsonSerializer.Serialize(obj, WebJson);
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.TryGetProperty(propName, out var el))
            return JsonSerializer.Deserialize<T>(el.GetRawText(), WebJson)!;
        throw new InvalidOperationException($"Missing JSON property '{propName}' in {json}");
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
                new Claim("role", "admin")
            ], "test"))
        }
    };

    [Fact]
    public async Task RepairOrder_All16Actions_Positive_Negative_CrossDealer_Conflict_And_AntiWipe()
    {
        using var env = CreateEnv();
        var ro = await env.Db.ROs.Include(r => r.Lines).FirstAsync(r => r.DealerCode == "VNN054");
        var svcLine = ro.Lines.First(l => l.Type == LineType.Labor);

        // Preserve DB values for anti-wipe verification
        svcLine.NguyenNhan = "DB nguyên nhân gốc";
        svcLine.Result = "DB kết quả gốc";
        await env.Db.SaveChangesAsync();

        var validRq = new RepairOrderPrintRqDto
        {
            Ser_RO = new RepairOrderPrintHeaderDto { ROID = ro.Id, DealerCode = "VNN054" },
            Lst_Ser_ROServiceItems = [new RepairOrderPrintServiceItemDto { ItemID = svcLine.Id, NguyenNhan = "Mòn dầu", Result = "Đã thay" }],
            FlagDataWH = "0"
        };

        var ctrlDl = new RepairOrderApiController(env.RoPrintSvc) { ControllerContext = DealerContext("VNN054") };
        var actions = new Func<Task<IActionResult>>[]
        {
            () => ctrlDl.PrintSerRODL(validRq),
            () => ctrlDl.PrintSerROPDIFontDL(validRq),
            () => ctrlDl.PrintSerROPhieuTieuChuanDoanDL(validRq),
            () => ctrlDl.PrintSerROPhieuCheckSheetBaoDuongDL(validRq),
            () => ctrlDl.PrintSerROPhieuCheckSheetBaoDuongEVDL(validRq),
            () => ctrlDl.PrintSerROKTCLDTDongCoDL(validRq),
            () => ctrlDl.PrintSerROKTCLDTHopSoDL(validRq),
            () => ctrlDl.PrintSerROKTCBDSCCDL(validRq),
            () => ctrlDl.PrintSerROKTCBDSCCEVDL(validRq),
            () => ctrlDl.PrintSerROKTCLBODYDL(validRq),
            () => ctrlDl.PrintSerROBangKTCLXXBM01DL(validRq),
            () => ctrlDl.PrintSerROBangKTCLXXBM02DL(validRq),
            () => ctrlDl.PrintSerROBangKTCLXXBM03DL(validRq),
            () => ctrlDl.PrintSerROBangKTCLXXEVDL(validRq),
            () => ctrlDl.ExportExcelSerRODL(validRq, download: false),
            () => ctrlDl.ExportWordSerRODL(validRq, download: false)
        };

        foreach (var act in actions)
        {
            var res = Assert.IsType<OkObjectResult>(await act());
            Assert.Equal(200, res.StatusCode);
        }

        // Export Excel & Word file download
        var xlsFile = Assert.IsType<FileContentResult>(await ctrlDl.ExportExcelSerRODL(validRq, download: true));
        Assert.Contains("Mòn dầu", Encoding.UTF8.GetString(xlsFile.FileContents));
        var docFile = Assert.IsType<FileContentResult>(await ctrlDl.ExportWordSerRODL(validRq, download: true));
        Assert.Contains("LS-" + ro.Code, Encoding.UTF8.GetString(docFile.FileContents));

        // 400 validations (PrintSerRODL & ExportExcelSerRODL)
        Assert.Equal("ErrCarSv.RepairOrder_PrintSerRODL_InvalidInput",
            (await env.RoPrintSvc.BuildPrintAsync("PrintSerRODL", null, "VNN054")).ErrorCode);
        Assert.Equal("ErrCarSv.RepairOrder_PrintSerRODL_InvalidROID",
            (await env.RoPrintSvc.BuildPrintAsync("PrintSerRODL", new RepairOrderPrintRqDto { Ser_RO = new() }, "VNN054")).ErrorCode);
        Assert.Equal("ErrCarSv.RepairOrder_PrintSerRODL_InvalidSer_ROServiceItems",
            (await env.RoPrintSvc.BuildPrintAsync("PrintSerRODL", new RepairOrderPrintRqDto { Ser_RO = new() { ROID = ro.Id } }, "VNN054")).ErrorCode);
        Assert.Equal("ErrCarSv.RepairOrder_PrintSerRODL_Dtl_InvalidItemID",
            (await env.RoPrintSvc.BuildPrintAsync("PrintSerRODL", new RepairOrderPrintRqDto
            {
                Ser_RO = new() { ROID = ro.Id },
                Lst_Ser_ROServiceItems = [new() { ItemID = 0 }]
            }, "VNN054")).ErrorCode);
        Assert.Equal("ErrCarSv.RepairOrder_ExportExcelSerRODLL_InvalidROID",
            (await env.RoPrintSvc.BuildPrintAsync("ExportExcelSerRODL", new RepairOrderPrintRqDto { Ser_RO = new() { ROID = 0 } }, "VNN054")).ErrorCode);

        // 404 Not Found + Cross-dealer 404
        Assert.Equal(404, (await env.RoPrintSvc.BuildPrintAsync("PrintSerRODL", new RepairOrderPrintRqDto
        {
            Ser_RO = new() { ROID = 999999 },
            Lst_Ser_ROServiceItems = [new() { ItemID = svcLine.Id }]
        }, "VNN054")).HttpStatus);

        var ctrlOther = new RepairOrderApiController(env.RoPrintSvc) { ControllerContext = DealerContext("VNN001") };
        var crossRes = Assert.IsType<NotFoundObjectResult>(await ctrlOther.PrintSerRODL(validRq));
        Assert.Equal(404, crossRes.StatusCode);

        // 409 when template is inactive only
        var tpl = await env.Db.DlrMstDealerContractFormPrints.FirstAsync(t => t.TempPrintType == "SERROPDIFONT");
        tpl.FlagActive = "0";
        await env.Db.SaveChangesAsync();
        var conflictRes = await env.RoPrintSvc.BuildPrintAsync("PrintSerROPDIFontDL", validRq, "VNN054");
        Assert.Equal(409, conflictRes.HttpStatus);
        tpl.FlagActive = "1";
        await env.Db.SaveChangesAsync();

        // Anti-wipe: print request with null NguyenNhan/Result must not wipe DB RepairOrder/RepairLine fields
        await env.RoPrintSvc.BuildPrintAsync("PrintSerRODL", new RepairOrderPrintRqDto
        {
            Ser_RO = new() { ROID = ro.Id },
            Lst_Ser_ROServiceItems = [new() { ItemID = svcLine.Id }]
        }, "VNN054");
        var dbLine = await env.Db.Lines.AsNoTracking().FirstAsync(l => l.Id == svcLine.Id);
        Assert.Equal("DB nguyên nhân gốc", dbLine.NguyenNhan);
        Assert.Equal("DB kết quả gốc", dbLine.Result);
    }

    [Fact]
    public async Task WarrantyReports_HTCRLU_HTCRLUU_HTMV_HQGuards_400_And_Positive()
    {
        using var env = CreateEnv();
        var from = DateTime.Today.AddDays(-10);
        var to = DateTime.Today.AddDays(1);

        var rluDl = new SerROWarrantyReportHTCRLUApiController(env.RluSvc) { ControllerContext = DealerContext("VNN054") };
        var rluuDl = new SerROWarrantyReportHTCRLUUApiController(env.RluuSvc) { ControllerContext = DealerContext("VNN054") };
        var htmvDl = new SerROWarrantyReportHTMVApiController(env.HtmvSvc) { ControllerContext = DealerContext("VNN054") };

        // 403 HQ/HTC guard on all 6 endpoints when caller is Dealer
        Assert.Equal(403, Assert.IsType<ObjectResult>(await rluDl.SearchHQ(null, null, from, to, null)).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await rluDl.ExportHQ(null, null, from, to, null)).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await rluuDl.SearchHQ(null, null, null, null, from, to, null, null, null)).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await rluuDl.ExportSearchHQ(null, null, null, null, from, to, null, null, null)).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await htmvDl.SearchHQ(null, null, from, to, null)).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await htmvDl.ExportHQ(null, null, from, to, null)).StatusCode);

        // 400 validations (missing FromDate & ToDate < FromDate)
        Assert.Equal("ErrCarSv.Ser_ROWarrantyReportHTCRLU_SearchHQ_InvalidFromDate",
            (await env.RluSvc.SearchHQAsync(null, null, null, null, false, 0, 10)).ErrorCode);
        Assert.Equal("ErrCarSv.Ser_ROWarrantyReportHTCRLU_ExportHQ_InvalidFromDate",
            (await env.RluSvc.ExportHQAsync(null, null, null, null, false)).ErrorCode);
        Assert.Equal("ErrCarSv.Ser_InvReportPartTopVariationPrice_ExportSearchDL_InvalidFromDate",
            (await env.RluuSvc.SearchHQAsync(null, null, null, null, null, null, null, null, "1", false, 0, 10)).ErrorCode);
        Assert.Equal("ErrCarSv.Ser_ROWarrantyReportHTMV_SearchHQ_InvalidFromDate",
            (await env.HtmvSvc.SearchHQAsync(null, null, null, null, false, 0, 10)).ErrorCode);
        Assert.Equal("ErrCarSv.Ser_ROWarrantyReportHTMV_SearchHQ_Fromdatecannotbelessthanarrivaldate",
            (await env.HtmvSvc.SearchHQAsync(null, null, to, from, false, 0, 10)).ErrorCode);
        Assert.Equal("ErrCarSv.Ser_ROWarrantyReportHTMV_ExportHQ_Fromdatecannotbelessthanarrivaldate",
            (await env.HtmvSvc.ExportHQAsync(null, null, to, from, false)).ErrorCode);

        // Positive HQ flow + segment isolation + LIKE escape
        var rluHq = new SerROWarrantyReportHTCRLUApiController(env.RluSvc) { ControllerContext = HqContext() };
        var rluSearch = Assert.IsType<OkObjectResult>(await rluHq.SearchHQ("VNN054", "RLHXXAC", from, to, null));
        var rluItems = Prop<List<JsonElement>>(rluSearch.Value!, "items");
        Assert.Single(rluItems);
        Assert.Equal("WR-VNN054-CKD-001", rluItems[0].GetProperty("rowNo").GetString());
        Assert.Equal("Hyundai Giải Phóng", rluItems[0].GetProperty("dealerName").GetString());
        Assert.IsType<FileContentResult>(await rluHq.ExportHQ("VNN054", null, from, to, null));

        // EscapeLike '%' literal must not match everything
        var rluEsc = await env.RluSvc.SearchHQAsync(null, "%", from, to, false, 0, 10);
        Assert.Equal(0, rluEsc.Data!.ItemCount);

        var rluuHq = new SerROWarrantyReportHTCRLUUApiController(env.RluuSvc) { ControllerContext = HqContext() };
        var rluuSearch = Assert.IsType<OkObjectResult>(await rluuHq.SearchHQ("VNN054", null, null, null, from, to, null, "SOLATI", "29D-888.99"));
        var rluuData = Prop<JsonElement>(rluuSearch.Value!, "data");
        Assert.Single(rluuData.GetProperty("lst_Ser_ROWarrantyReport").EnumerateArray());
        Assert.NotEmpty(rluuData.GetProperty("lst_Ser_ROWarrantyReportServiceItems").EnumerateArray());
        Assert.NotEmpty(rluuData.GetProperty("lst_Ser_ROWarrantyReportPartItems").EnumerateArray());
        Assert.IsType<FileContentResult>(await rluuHq.ExportSearchHQ("VNN054", null, null, null, from, to, null, null, null));

        var htmvHq = new SerROWarrantyReportHTMVApiController(env.HtmvSvc) { ControllerContext = HqContext() };
        var htmvSearch = Assert.IsType<OkObjectResult>(await htmvHq.SearchHQ("VNN001", "HTMV", from, to, null));
        var htmvItems = Prop<List<JsonElement>>(htmvSearch.Value!, "items");
        Assert.Single(htmvItems);
        Assert.Equal("WR-VNN001-HTMV-003", htmvItems[0].GetProperty("rowNo").GetString());
        Assert.IsType<FileContentResult>(await htmvHq.ExportHQ("VNN001", "29C-555.66", from, to, null));
    }

    [Fact]
    public async Task W15_AuditFixes_Regression_Checks()
    {
        using var env = CreateEnv();

        // 1. SerMstFilePathVideo Create error code
        var vidSvc = new SerMstFilePathVideoService(env.Db);
        var vidErr = await vidSvc.CreateAsync(new SerMstFilePathVideoDto { FilePathVideoCode = "" }, "hq");
        Assert.Equal("ErrCarSv.Ser_Mst_FilePathVideo_Create_InvalidFilePathVideoCode", vidErr.ErrorCode);

        // 2. SerPartOO plate regex & InvalidOOPlateNoValue
        var ooSvc = new SerPartOOService(env.Db);
        var badPlate = await ooSvc.CreateDLAsync(new SerPartOODto { OOPlateNo = "BADPLATE", PartCode = "PT001", SoLuongNo = 1 }, "VNN054", "dl");
        Assert.Equal("ErridNCarService.SerPartOO_CreateDL_InvalidOOPlateNoValue", badPlate.ErrorCode);

        // 3. SupportDealer error prefix & warranty copy Car -> RO
        var supDl = new SupportDealerService(env.Db);
        Assert.Equal("ErrCarSv.SerROWarrantyReportDealerApprAutoDL_InvalidInput",
            (await supDl.UpdateModelDLAsync(null, "VNN054", "dl")).ErrorCode);
        var ro = await env.Db.ROs.Include(r => r.Car).FirstAsync(r => r.DealerCode == "VNN054");
        ro.Car.WarrantyRegistrationDate = new DateTime(2024, 5, 1);
        ro.Car.WarrantyExpiresDate = new DateTime(2029, 5, 1);
        ro.Car.WarrantyKM = 100000;
        await env.Db.SaveChangesAsync();
        var wrSync = await supDl.UpdateWarrantyForRoDLAsync(new SupportUpdateWarrantyForRoDto { RONo = ro.Code }, "VNN054", "dl");
        Assert.Equal(200, wrSync.HttpStatus);
        var roReload = await env.Db.ROs.AsNoTracking().FirstAsync(r => r.Id == ro.Id);
        Assert.Equal(new DateTime(2024, 5, 1), roReload.WarrantyRegistrationDate);
        Assert.Equal(100000, roReload.WarrantyKM);

        // 4. StatusServiceAdmin: FlagPause "1" = tạm dừng (cùng nghĩa với tablet), "0" = đang làm
        var statusAdmin = new StatusServiceAdminService(env.Db);
        Assert.NotEqual("Tạm dừng", Prop<string>((await statusAdmin.SearchDLAsync("VNN054", 0, 10)).Items[0], "statusNew"));
        await env.Db.ROs.ExecuteUpdateAsync(s => s.SetProperty(r => r.FlagPause, "1"));
        var pausedPage = await statusAdmin.SearchDLAsync("VNN054", 0, 10);
        Assert.Equal("Tạm dừng", Prop<string>(pausedPage.Items[0], "statusNew"));

        // 5. SerCustomerCar FrameNo 17-char + PlateNo regex + DateBuyCar > RegDate
        var cusCar = new SerCustomerCarCanonicalService(env.Db);
        Assert.Equal("ErrCarSv.SerCustomerCar_SaveDL_InvalidFrameNoLength",
            (await cusCar.SaveDLAsync(new SerCustomerCarSaveDto { CusName = "A", FrameNo = "SHORTVIN" }, "VNN054", "dl")).ErrorCode);
        Assert.Equal("ErridNCarService.SerCustomerCarSaveDL_InvalidPlateNo",
            (await cusCar.SaveDLAsync(new SerCustomerCarSaveDto { CusName = "A", FrameNo = "RLHXXW16TEST00001", PlateNo = "INVALID" }, "VNN054", "dl")).ErrorCode);
        Assert.Equal("ErrCarSv.SerCustomerCar_SaveDL_InvalidWarrantyRegistrationDateOrDateBuyCar",
            (await cusCar.SaveDLAsync(new SerCustomerCarSaveDto
            {
                CusName = "A", FrameNo = "RLHXXW16TEST00001", PlateNo = "30A-99999",
                DateBuyCar = new DateTime(2026, 5, 1), WarrantyRegistrationDate = new DateTime(2026, 4, 1)
            }, "VNN054", "dl")).ErrorCode);
    }
}
