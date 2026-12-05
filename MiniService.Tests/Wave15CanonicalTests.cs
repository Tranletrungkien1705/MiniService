using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniService.Controllers;
using MiniService.Data;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>
/// Unit &amp; Integration tests Wave 15 (12 controllers):
/// Dashboard, SearchRO, SearchRONPP, ServiceStatus, StatusServiceAdmin, SerROHistory,
/// SerInvStockOutOrderService, SerInvStockOutOrderStockOut, SupportDealer, SupportNPP, TSTPart, SerCustomerCar.
/// </summary>
public class Wave15CanonicalTests
{
    private sealed record TestEnv(
        AppDbContext Db,
        SqliteConnection Cn,
        DashboardCanonicalService DashSvc,
        SearchROService SearchRoSvc,
        SearchRONPPService SearchRoNppSvc,
        ServiceStatusService SvcStatusSvc,
        StatusServiceAdminService StatusAdminSvc,
        SerROHistoryService RoHistSvc,
        SerInvStockOutOrderServiceService StockOutOrderSvc,
        SerInvStockOutOrderStockOutService StockOutLinkSvc,
        SupportDealerService SupportDealerSvc,
        SupportNPPService SupportNppSvc,
        TSTPartService TstPartSvc,
        SerCustomerCarCanonicalService CusCarSvc) : IDisposable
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
        var supportDealer = new SupportDealerService(db);
        return new TestEnv(
            db, cn,
            new DashboardCanonicalService(db),
            new SearchROService(db),
            new SearchRONPPService(db),
            new ServiceStatusService(db),
            new StatusServiceAdminService(db),
            new SerROHistoryService(db),
            new SerInvStockOutOrderServiceService(db),
            new SerInvStockOutOrderStockOutService(db),
            supportDealer,
            new SupportNPPService(db, supportDealer),
            new TSTPartService(db),
            new SerCustomerCarCanonicalService(db));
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

    [Fact]
    public async Task Dashboard_SearchRO_ServiceStatus_And_StatusServiceAdmin_Work()
    {
        using var env = CreateEnv();

        var dash = await env.DashSvc.GetDLAsync("VNN054");
        Assert.Equal(200, dash.HttpStatus);
        Assert.Equal(4, Prop<List<JsonElement>>(dash.Data!, "list_Dashboard").Count);
        Assert.Equal(12, Prop<List<JsonElement>>(dash.Data!, "list_Dashboard_Month").Count);

        var roPage = await env.SearchRoSvc.SearchDLAsync("VNN054", null, null, null, null, null, null,
            null, null, null, null, null, null, null, null, isWh: false, isV2: false, 0, 20);
        Assert.True(roPage.ItemCount >= 1);

        var stPage = await env.SvcStatusSvc.SearchDLAsync("VNN054", null, null, null, null, null, null, null, null, isWh: false, 0, 20);
        Assert.True(stPage.ItemCount >= 1);

        var adminPage = await env.StatusAdminSvc.SearchDLAsync("VNN054", 0, 20);
        Assert.NotNull(adminPage);
    }

    [Fact]
    public async Task SearchRONPP_And_SupportNPP_HQGuards_And_PositiveFlow()
    {
        using var env = CreateEnv();
        var nppCtrl = new SearchRONPPApiController(env.SearchRoNppSvc) { ControllerContext = DealerContext("VNN054") };
        var supNppCtrl = new SupportNPPApiController(env.SupportNppSvc) { ControllerContext = DealerContext("VNN054") };

        // DL blocked 403 on ALL SearchRONPP HQ endpoints
        Assert.Equal(403, Assert.IsType<ObjectResult>(await nppCtrl.SearchHQ(null, null, null, null, null, null, null, null, null, null, null, null, null, null, null)).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await nppCtrl.SearchWHHQ(null, null, null, null, null, null, null, null, null, null, null, null, null, null, null)).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await nppCtrl.ExportHQ(null, null, null, null, null, null, null, null, null, null, null, null, null, null, null)).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await nppCtrl.ExportWHHQ(null, null, null, null, null, null, null, null, null, null, null, null, null, null, null)).StatusCode);

        // DL blocked 403 on ALL SupportNPP HQ endpoints
        Assert.Equal(403, Assert.IsType<ObjectResult>(await supNppCtrl.GetByQUATATIONNOHQ("RO-001", null)).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await supNppCtrl.UpdateModel(1, "ACCENT")).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await supNppCtrl.UpdateWarrantyForRO("RO-001")).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await supNppCtrl.GetWarrantyForCar("VIN")).StatusCode);

        // HQ positive flow
        var hqSearch = await env.SearchRoNppSvc.SearchHQAsync(null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, false, 0, 20);
        Assert.True(hqSearch.ItemCount >= 1);
        var csv = await env.SearchRoNppSvc.ExportHQAsync(null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, false);
        Assert.NotEmpty(csv);

        var ro = await env.Db.ROs.Include(r => r.Car).FirstAsync(r => r.DealerCode == "VNN054");
        Assert.Equal(200, (await env.SupportNppSvc.GetByQuotationNoHQAsync(ro.Code)).HttpStatus);
        Assert.Equal(400, (await env.SupportNppSvc.UpdateModelHQAsync(0, "ACCENT", "hq")).HttpStatus);
        Assert.Equal(400, (await env.SupportNppSvc.UpdateModelHQAsync(ro.Id, "", "hq")).HttpStatus);
        Assert.Equal(200, (await env.SupportNppSvc.UpdateModelHQAsync(ro.Id, "ACCENT", "hq")).HttpStatus);
        Assert.Equal(200, (await env.SupportNppSvc.UpdateWarrantyForRoHQAsync(ro.Code, "hq")).HttpStatus);
        Assert.Equal(200, (await env.SupportNppSvc.GetWarrantyForCarHQAsync(ro.Car.Vin ?? ro.Car.Plate)).HttpStatus);
        Assert.Equal(404, (await env.SupportNppSvc.GetWarrantyForCarHQAsync("UNKNOWN_VIN_999")).HttpStatus);
    }

    [Fact]
    public async Task ROHistory_StockOutService_StockOutLink_And_SupportDealer_Scoping()
    {
        using var env = CreateEnv();
        var ro = await env.Db.ROs.FirstAsync(r => r.DealerCode == "VNN054");

        // SerROHistory: CreateDL -> 200, GetForROReject -> 200, cross-dealer -> 404
        var hCreate = await env.RoHistSvc.CreateDLAsync(new SerROHistoryCreateDto { ROID = ro.Id, Status = "REJ", Note = "Test hủy" }, "VNN054", "dl");
        Assert.Equal(200, hCreate.HttpStatus);
        var hGet = await env.RoHistSvc.GetForRORejectAsync(ro.Id, "REJ", "VNN054");
        Assert.Equal(200, hGet.HttpStatus);
        Assert.NotEmpty(Prop<List<JsonElement>>(hGet.Data!, "lst_Ser_ROHistory"));
        Assert.Equal(404, (await env.RoHistSvc.GetForRORejectAsync(ro.Id, null, "VNN001")).HttpStatus);
        Assert.Equal(404, (await env.RoHistSvc.CreateDLAsync(new SerROHistoryCreateDto { ROID = ro.Id }, "VNN001", "dl")).HttpStatus);

        // SerInvStockOutOrderService: SearchDL StockOutType="1"
        var sooPage = await env.StockOutOrderSvc.SearchAsync("VNN054", null, null, null, null, "1", "1", "0", "0", false, 0, 20);
        Assert.True(sooPage.ItemCount >= 1);

        // SerInvStockOutOrderStockOut: empty 400, valid -> 200, cross-dealer -> 404
        var emptyLink = await env.StockOutLinkSvc.GetByROIDDLAsync(null, "VNN054");
        Assert.Equal(400, emptyLink.HttpStatus);
        Assert.Equal("ErrCarSv.SerInvStockOutOrderStockOutOut_GetByROIDDL_ROIDEmpty", emptyLink.ErrorCode);
        Assert.Equal(200, (await env.StockOutLinkSvc.GetByROIDDLAsync(ro.Id, "VNN054")).HttpStatus);
        Assert.Equal(404, (await env.StockOutLinkSvc.GetByROIDDLAsync(ro.Id, "VNN001")).HttpStatus);

        // SupportDealer: DL update Model & Warranty -> 200, cross-dealer -> 404
        Assert.Equal(200, (await env.SupportDealerSvc.UpdateModelDLAsync(new SupportUpdateModelDto { ROID = ro.Id, ModelID = "ELANTRA" }, "VNN054", "dl")).HttpStatus);
        Assert.Equal(404, (await env.SupportDealerSvc.UpdateModelDLAsync(new SupportUpdateModelDto { ROID = ro.Id, ModelID = "ELANTRA" }, "VNN001", "dl")).HttpStatus);
        Assert.Equal(200, (await env.SupportDealerSvc.UpdateWarrantyForRoDLAsync(new SupportUpdateWarrantyForRoDto { RONo = ro.Code }, "VNN054", "dl")).HttpStatus);
        Assert.Equal(404, (await env.SupportDealerSvc.UpdateWarrantyForRoDLAsync(new SupportUpdateWarrantyForRoDto { RONo = ro.Code }, "VNN001", "dl")).HttpStatus);
    }

    [Fact]
    public async Task TSTPart_And_SerCustomerCar_Validations_Scoping_And_AntiWipe()
    {
        using var env = CreateEnv();
        var tstCtrl = new TSTPartApiController(env.TstPartSvc) { ControllerContext = DealerContext("VNN054") };

        // TSTPart: DL blocked 403 on SearchHQ
        Assert.Equal(403, Assert.IsType<ObjectResult>(await tstCtrl.SearchHQ("26300-35505")).StatusCode);

        // Empty & >10 validation
        var emptyPart = await env.TstPartSvc.SearchAsync("", isHq: false);
        Assert.Equal(400, emptyPart.HttpStatus);
        Assert.Equal("ErridNCarService.TSTPart_Search_InvalidPartCodeNullOrEmpty", emptyPart.ErrorCode);

        var tooMany = await env.TstPartSvc.SearchAsync("P1,P2,P3,P4,P5,P6,P7,P8,P9,P10,P11", isHq: false);
        Assert.Equal(400, tooMany.HttpStatus);
        Assert.Equal("ErridNCarService.TSTPart_Search_TSTPartCodeIsMax", tooMany.ErrorCode);

        var okLookup = await env.TstPartSvc.SearchAsync("26300-35505,58101-F2A10", isHq: false);
        Assert.Equal(200, okLookup.HttpStatus);
        Assert.Equal(2, Prop<List<JsonElement>>(okLookup.Data!, "list_Mst_Product_Lookup").Count);

        // SearchForProductDL: missing from -> 400; >30 days -> 400; valid scoped VNN054 -> >=1
        Assert.Equal(400, (await env.TstPartSvc.SearchForProductDLAsync("", null, null, null, null, null, "VNN054", 0, 10)).HttpStatus);
        var badPeriod = await env.TstPartSvc.SearchForProductDLAsync("2026-01-01", "2026-02-15", null, null, null, null, "VNN054", 0, 10);
        Assert.Equal(400, badPeriod.HttpStatus);
        Assert.Equal("ErridNCarService.TSTPart_SearchForProductDL_InvalidPeriod", badPeriod.ErrorCode);

        var okShip = await env.TstPartSvc.SearchForProductDLAsync(DateTime.Today.AddDays(-10).ToString("yyyy-MM-dd"), DateTime.Today.ToString("yyyy-MM-dd"), null, null, null, "26300", "VNN054", 0, 10);
        Assert.Equal(200, okShip.HttpStatus);
        Assert.Equal(1, Prop<int>(okShip.Data!, "itemCount"));

        // SerCustomerCar: SaveDL create -> GetDL -> GetByCusIDDL -> Cross-dealer 404 -> CheckTruyVanDL -> RepairHistory -> DeleteDL
        Assert.Equal(400, (await env.CusCarSvc.SaveDLAsync(new SerCustomerCarSaveDto { CusName = "Test" }, "VNN054", "dl")).HttpStatus);
        var saved = await env.CusCarSvc.SaveDLAsync(new SerCustomerCarSaveDto
        {
            CusName = "Phạm Văn Hùng", Mobile = "0988777666", Address = "Hai Bà Trưng, Hà Nội",
            PlateNo = "30K-88888", FrameNo = "RLHXXW15TEST00001", ModelName = "SantaFe"
        }, "VNN054", "dl");
        Assert.Equal(200, saved.HttpStatus);
        var cusId = Prop<int>(saved.Data!, "cusID");
        var carId = Prop<int>(saved.Data!, "carID");

        // Anti-wipe partial update (omit Address, Phone -> preserved!)
        var upd = await env.CusCarSvc.SaveDLAsync(new SerCustomerCarSaveDto
        {
            CusID = cusId, CarID = carId, CusName = "Phạm Văn Hùng (Updated)",
            PlateNo = "30K-88888", FrameNo = "RLHXXW15TEST00001"
        }, "VNN054", "dl");
        Assert.Equal(200, upd.HttpStatus);

        var getDl = await env.CusCarSvc.GetDLAsync(cusId, "VNN054");
        Assert.Equal(200, getDl.HttpStatus);
        Assert.Equal(404, (await env.CusCarSvc.GetDLAsync(cusId, "VNN001")).HttpStatus);
        Assert.Equal(404, (await env.CusCarSvc.GetByCusIdDLAsync(cusId, "VNN001")).HttpStatus);
        Assert.Equal(404, (await env.CusCarSvc.DeleteDLAsync(cusId, "VNN001")).HttpStatus);

        var dbCus = await env.Db.Customers.AsNoTracking().FirstAsync(c => c.Id == cusId);
        Assert.Equal("Hai Bà Trưng, Hà Nội", dbCus.Address);
        Assert.Equal("0988777666", dbCus.Mobile);

        Assert.Equal(400, (await env.CusCarSvc.SearchPublicAsync("", "", false, 0, 10)).HttpStatus);
        Assert.Equal(200, (await env.CusCarSvc.SearchPublicAsync("30K-88888", null, false, 0, 10)).HttpStatus);
        Assert.Equal(400, (await env.CusCarSvc.GetRepairHistoryDLAsync("", "", "VNN054", false, 0, 10)).HttpStatus);
        Assert.Equal(200, (await env.CusCarSvc.GetRepairHistoryDLAsync("30A-12345", null, "VNN054", false, 0, 10)).HttpStatus);
        Assert.Equal(400, (await env.CusCarSvc.CheckTruyVanDLAsync("", "", "VNN054")).HttpStatus);
        Assert.Equal(200, (await env.CusCarSvc.CheckTruyVanDLAsync("30K-88888", null, "VNN054")).HttpStatus);
        Assert.Equal(200, (await env.CusCarSvc.ExportRepairHistoryDLAsync("30A-12345", null, "VNN054")).HttpStatus);

        var del = await env.CusCarSvc.DeleteDLAsync(cusId, "VNN054");
        Assert.Equal(200, del.HttpStatus);
        var dbCusAfter = await env.Db.Customers.AsNoTracking().FirstAsync(c => c.Id == cusId);
        Assert.Equal("0", dbCusAfter.IsActive);
    }
}
