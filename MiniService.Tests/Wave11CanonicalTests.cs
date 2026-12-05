using System.Security.Claims;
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
/// Unit &amp; Integration tests Wave 11 (8 controllers mới):
/// SerMstTradeMark, SerMstModel, SerMSTCustomerType, SerMstCusServiceFactor,
/// SerMSTROMaintanceSetting, SerMSTROWarrantyType, SerMSTROWarrantyPhotoType, SerMSTROWarrantyWork.
/// </summary>
public class Wave11CanonicalTests
{
    private sealed record TestEnv(
        AppDbContext Db,
        SqliteConnection Cn,
        SerMstTradeMarkService TradeMarkSvc,
        SerMstModelService ModelSvc,
        SerMstCustomerTypeService CustomerTypeSvc,
        SerMstCusServiceFactorService FactorSvc,
        SerMstROMaintanceSettingService MaintSvc,
        SerMstROWarrantyTypeService WarTypeSvc,
        SerMstROWarrantyPhotoTypeService WarPhotoSvc,
        SerMstROWarrantyWorkService WarWorkSvc) : IDisposable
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
            new SerMstTradeMarkService(db),
            new SerMstModelService(db),
            new SerMstCustomerTypeService(db),
            new SerMstCusServiceFactorService(db),
            new SerMstROMaintanceSettingService(db),
            new SerMstROWarrantyTypeService(db),
            new SerMstROWarrantyPhotoTypeService(db),
            new SerMstROWarrantyWorkService(db));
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

    private static ControllerContext DealerUserContext(string dealerCode) => new()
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
    public async Task SerMstTradeMark_CRUD_ImportRollback_And_DealerScope()
    {
        using var env = CreateEnv();

        // LIKE KeyWork + GetByTradeMarkCodeDL
        Assert.Equal(1, (await env.TradeMarkSvc.SearchDLAsync("Hyun", "VNN054", "1", 0, 10)).ItemCount);
        var byCode = await env.TradeMarkSvc.GetByTradeMarkCodeDLAsync("HYUNDAI", "VNN054");
        Assert.Equal(200, byCode.HttpStatus);

        // Negative 409 & 400 (TradeMark in use by SerMstModel)
        var dup = await env.TradeMarkSvc.CreateAsync(new SerMstTradeMarkDto { TradeMarkCode = "HYUNDAI", TradeMarkName = "Trùng", DealerCode = "VNN054" }, "t");
        Assert.Equal(409, dup.HttpStatus);
        Assert.Equal("ErrCarSv.Mst_MstTradeMark_CreateDL_TradeMarkCode_Exist", dup.ErrorCode);

        var delInUse = await env.TradeMarkSvc.DeleteAsync("HYUNDAI", "VNN054", "t");
        Assert.Equal(400, delInUse.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Mst_TradeMark_Delete_UserAnother", delInUse.ErrorCode);

        // Create + Partial PUT anti-wipe on Logo & IsActive
        var crt = await env.TradeMarkSvc.CreateAsync(new SerMstTradeMarkDto { TradeMarkCode = "MAZDA", TradeMarkName = "Mazda VN", DealerCode = "VNN054", Logo = "/logo/mazda.png" }, "t");
        Assert.Equal(200, crt.HttpStatus);

        var upd = await env.TradeMarkSvc.UpdateAsync(new SerMstTradeMarkDto { TradeMarkCode = "MAZDA", TradeMarkName = "Mazda Motors", DealerCode = "VNN054" }, "t2");
        Assert.Equal(200, upd.HttpStatus);
        Assert.Equal("/logo/mazda.png", Prop<string>(upd.Data!, "logo"));
        Assert.Equal("1", Prop<string>(upd.Data!, "isActive"));

        // Import transaction rollback: row 1 valid, row 2 empty name -> rollback row 1
        var badImp = await env.TradeMarkSvc.ImportAsync(
        [
            new SerMstTradeMarkDto { TradeMarkCode = "ROLL1", TradeMarkName = "Sẽ rollback" },
            new SerMstTradeMarkDto { TradeMarkCode = "ROLL2", TradeMarkName = "" }
        ], "VNN054", "t");
        Assert.Equal(400, badImp.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Mst_TradeMark_Import_TradeMarkNameEmpty", badImp.ErrorCode);
        Assert.False(await env.Db.SerMstTradeMarks.AnyAsync(x => x.TradeMarkCode == "ROLL1"));

        // DL user scope cannot spoof another dealerCode
        var ctrl = new SerMstTradeMarkApiController(env.TradeMarkSvc) { ControllerContext = DealerUserContext("VNN054") };
        var dlRes = await ctrl.Create(new SerMstTradeMarkDto { TradeMarkCode = "FORD", TradeMarkName = "Ford", DealerCode = "OTHER_DL" });
        Assert.IsType<OkObjectResult>(dlRes);
        var ford = await env.Db.SerMstTradeMarks.FirstAsync(x => x.TradeMarkCode == "FORD");
        Assert.Equal("VNN054", ford.DealerCode);
    }

    [Fact]
    public async Task SerMstModel_CreateDL_MstCarModelStdRule_And_AntiWipe()
    {
        using var env = CreateEnv();

        // HYUNDAI requires ModelCode in Mst_CarModelStd
        var badStd = await env.ModelSvc.CreateDLAsync(new SerMstModelDto
        {
            TradeMarkCode = "HYUNDAI", ModelCode = "NOT_STD_CODE", ModelName = "Fake Model", DealerCode = "VNN054"
        }, "t");
        Assert.Equal(400, badStd.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Mst_Model_CreateDL_ModelCodeNotStd", badStd.ErrorCode);

        // Non-HYUNDAI automatically normalizes ModelCode = "OTHER"
        var nonHy = await env.ModelSvc.CreateDLAsync(new SerMstModelDto
        {
            TradeMarkCode = "TOYOTA", ModelCode = "ANYTHING", ModelName = "Camry 2.5Q", ProductionCode = "XV70", DealerCode = "VNN054"
        }, "t");
        Assert.Equal(200, nonHy.HttpStatus);
        Assert.Equal("OTHER", Prop<string>(nonHy.Data!, "modelCode"));
        var id = Prop<int>(nonHy.Data!, "modelID");

        // Partial PUT anti-wipe preserves ProductionCode & IsActive
        var upd = await env.ModelSvc.UpdateDLAsync(new SerMstModelDto
        {
            ModelID = id, TradeMarkCode = "TOYOTA", ModelCode = "ANY", ModelName = "Camry 2.5Q Hybrid", DealerCode = "VNN054"
        }, "t2");
        Assert.Equal(200, upd.HttpStatus);
        Assert.Equal("XV70", Prop<string>(upd.Data!, "productionCode"));
        Assert.Equal("1", Prop<string>(upd.Data!, "isActive"));

        // Delete works when not attached to any Car
        var del = await env.ModelSvc.DeleteDLAsync(id, "VNN054", "t2");
        Assert.Equal(200, del.HttpStatus);
    }

    [Fact]
    public async Task SerMSTCustomerType_And_SerMstCusServiceFactor_RoundTrip()
    {
        using var env = CreateEnv();

        // Duplicate name 409
        var dup = await env.CustomerTypeSvc.CreateAsync(new SerMstCustomerTypeDto
        {
            DealerCode = "VNN054", CusTypeName = "Khách hàng VIP", CusFactor = 0.85m, CusPersonType = "1"
        }, "t");
        Assert.Equal(409, dup.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_CustomerType_Exist", dup.ErrorCode);

        // Create + Update anti-wipe
        var crt = await env.CustomerTypeSvc.CreateAsync(new SerMstCustomerTypeDto
        {
            DealerCode = "VNN054", CusTypeName = "Khách hàng Bảo hiểm", CusFactor = 1.15m, CusPersonType = "2"
        }, "t");
        Assert.Equal(200, crt.HttpStatus);
        var ctId = Prop<int>(crt.Data!, "cusTypeID");

        var upd = await env.CustomerTypeSvc.UpdateAsync(new SerMstCustomerTypeDto
        {
            CusTypeID = ctId, DealerCode = "VNN054", CusTypeName = "Khách hàng Bảo hiểm LK"
        }, "t2");
        Assert.Equal(200, upd.HttpStatus);
        Assert.Equal(1.15m, Prop<decimal>(upd.Data!, "cusFactor"));
        Assert.Equal("2", Prop<string>(upd.Data!, "cusPersonType"));

        // SerMstCusServiceFactor: SearchDL requires DealerCode & computes Price = BasePrice * Factor
        var noDealer = await env.FactorSvc.SearchHQAsync(null, null, null, null, 0, 10);
        Assert.Equal(400, noDealer.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Mst_CusServiceFactor_Get_WithoutDealerCode", noDealer.ErrorCode);

        var firstSvc = await env.Db.SerMstServices.OrderBy(s => s.Id).FirstAsync();
        var fUpd = await env.FactorSvc.UpdateAsync(new SerMstCusServiceFactorUpdateRequest
        {
            SerID = firstSvc.Id,
            DealerCode = "VNN054",
            Lst_Ser_Mst_CusServiceFactor = [new SerMstCusServiceFactorItemDto { CusTypeID = ctId, Factor = 1.25m }]
        }, "t2");
        Assert.Equal(200, fUpd.HttpStatus);

        var fSearch = await env.FactorSvc.SearchDLAsync(firstSvc.Id, "VNN054", ctId, "1", 0, 10);
        Assert.Equal(200, fSearch.HttpStatus);
        Assert.Equal(1, fSearch.Data!.ItemCount);
        Assert.Equal(1.25m, Prop<decimal>(fSearch.Data.Items[0], "factor"));
        Assert.Equal(Math.Round(firstSvc.Price * 1.25m, 2), Prop<decimal>(fSearch.Data.Items[0], "price"));
    }

    [Fact]
    public async Task SerMSTROMaintanceSetting_SearchGte_Save_And_Rollback()
    {
        using var env = CreateEnv();

        // >= filter
        var gte = await env.MaintSvc.SearchAsync(5000, 0, 10);
        Assert.Equal(2, gte.ItemCount);

        // Negative 409 Km existed + 400 invalid integer
        var badInt = await env.MaintSvc.SaveAsync(new SerMstROMaintanceSettingSaveRequest
        {
            Lst_Ser_MST_ROMaintanceSetting = [new SerMstROMaintanceSettingItemDto { Km = "abc", Maintances = "2" }]
        }, "t");
        Assert.Equal(400, badInt.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_MST_ROMaintanceSetting_Save_KMNotInteger", badInt.ErrorCode);

        var dupKm = await env.MaintSvc.SaveAsync(new SerMstROMaintanceSettingSaveRequest
        {
            Lst_Ser_MST_ROMaintanceSetting = [new SerMstROMaintanceSettingItemDto { Km = "5000", Maintances = "4" }]
        }, "t");
        Assert.Equal(409, dupKm.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_MST_ROMaintanceSetting_Save_KmExisted", dupKm.ErrorCode);

        // Save new + GetByROMSID
        var saveOk = await env.MaintSvc.SaveAsync(new SerMstROMaintanceSettingSaveRequest
        {
            Lst_Ser_MST_ROMaintanceSetting = [new SerMstROMaintanceSettingItemDto { Km = "20000", Maintances = "4" }]
        }, "t");
        Assert.Equal(200, saveOk.HttpStatus);
        var added = await env.Db.SerMstROMaintanceSettings.FirstAsync(x => x.Km == 20000);
        var byId = await env.MaintSvc.GetByROMSIDAsync(added.Id);
        Assert.Equal(200, byId.HttpStatus);
    }

    [Fact]
    public async Task SerMSTROWarrantyType_And_PhotoType_Canonical()
    {
        using var env = CreateEnv();

        var srch = await env.WarTypeSvc.SearchAsync(null, "XM", "W", "1", 0, 10);
        Assert.Equal(1, srch.ItemCount);
        Assert.Equal("TTHH, SKSM", Prop<string>(srch.Items[0], "rowPhotoType"));

        var active = await env.WarTypeSvc.GetAllActiveAsync();
        Assert.Equal(200, active.HttpStatus);

        var dtl = await env.WarTypeSvc.GetDtlByROWTypeCodeAsync("SB");
        Assert.Equal(200, dtl.HttpStatus);

        var ptSrch = await env.WarPhotoSvc.SearchAsync("TTHH", 0, 10);
        Assert.Equal(1, ptSrch.ItemCount);
        var csv = await env.WarPhotoSvc.ExportExcelCsvAsync(null);
        Assert.Contains("TTHH", System.Text.Encoding.UTF8.GetString(csv));
    }

    [Fact]
    public async Task SerMSTROWarrantyWork_Save_SaveDealer_ImportRollback_And_Delete()
    {
        using var env = CreateEnv();

        // Save new + Partial anti-wipe update
        var save = await env.WarWorkSvc.SaveAsync(new SerMstROWarrantyWorkBatchRequest
        {
            Lst_Ser_MST_ROWarrantyWork =
            [
                new SerMstROWarrantyWorkDto
                {
                    ROWWorkCode = "BH900", ROWWorkName = "Thay cảm biến ABS", Model = "ACCENT",
                    AppTypeCode = "ABS-01", Price = 1500000m, RatePrice = 1200000m, RateHour = 1.0m, VAT = 10m
                }
            ]
        }, "t");
        Assert.Equal(200, save.HttpStatus);

        var upd = await env.WarWorkSvc.SaveAsync(new SerMstROWarrantyWorkBatchRequest
        {
            Lst_Ser_MST_ROWarrantyWork =
            [
                new SerMstROWarrantyWorkDto { ROWWorkCode = "BH900", ROWWorkName = "Thay cảm biến ABS sau" }
            ]
        }, "t2");
        Assert.Equal(200, upd.HttpStatus);
        var got = await env.WarWorkSvc.GetByROWWorkCodeAsync("BH900");
        Assert.Equal(200, got.HttpStatus);
        Assert.Equal(1500000m, Prop<decimal>(got.Data!, "price"));
        Assert.Equal("ACCENT", Prop<string>(got.Data!, "model"));

        // SaveDealer syncs into SerMstServices (FlagWarranty = "1"), DeleteDealer sets "0"
        var syncDl = await env.WarWorkSvc.SaveDealerAsync("VNN054", new SerMstROWarrantyWorkBatchRequest
        {
            Lst_Ser_MST_ROWarrantyWork = [new SerMstROWarrantyWorkDto { ROWWorkCode = "BH900" }]
        }, "t2");
        Assert.Equal(200, syncDl.HttpStatus);
        var dlSvc = await env.Db.SerMstServices.FirstAsync(s => s.DealerCode == "VNN054" && s.SerCode == "BH900");
        Assert.Equal("1", dlSvc.FlagWarranty);

        var delDl = await env.WarWorkSvc.DeleteDealerAsync("VNN054", new SerMstROWarrantyWorkBatchRequest
        {
            Lst_Ser_MST_ROWarrantyWork = [new SerMstROWarrantyWorkDto { ROWWorkCode = "BH900" }]
        }, "t2");
        Assert.Equal(200, delDl.HttpStatus);
        await env.Db.Entry(dlSvc).ReloadAsync();
        Assert.Equal("0", dlSvc.FlagWarranty);

        // Import transaction rollback on invalid VAT > 100
        var badImp = await env.WarWorkSvc.ImportAsync(
        [
            new SerMstROWarrantyWorkDto { ROWWorkCode = "BH_OK", ROWWorkName = "Hợp lệ", Price = 100m, RatePrice = 80m, RateHour = 1m, VAT = 10m },
            new SerMstROWarrantyWorkDto { ROWWorkCode = "BH_BAD", ROWWorkName = "VAT sai", Price = 100m, RatePrice = 80m, RateHour = 1m, VAT = 150m }
        ], "t");
        Assert.Equal(400, badImp.HttpStatus);
        Assert.Equal("ErrCarSv.SerMSTROWarrantyWork_Import_VATRateMustBeRange0To100", badImp.ErrorCode);
        Assert.False(await env.Db.SerMstROWarrantyWorks.AnyAsync(x => x.ROWWorkCode == "BH_OK"));
    }

    [Fact]
    public async Task AuditW10_All5Fixes_Verified()
    {
        using var env = CreateEnv();
        var otherCtx = DealerUserContext("OTHER_DL");

        // 1. Cross-dealer Update/Delete P1 guard on 6 W10 services + Wave 11
        var cav1 = await env.Db.SerCavities.FirstAsync(x => x.DealerCode == "VNN054");
        var cavCtrl = new SerCavityApiController(new SerCavityService(env.Db)) { ControllerContext = otherCtx };
        Assert.IsType<NotFoundObjectResult>(await cavCtrl.Update(new SerCavityDto { CavityID = cav1.Id, CavityName = "Hack" }));

        var eng1 = await env.Db.SerEngineers.FirstAsync(x => x.DealerCode == "VNN054");
        var engCtrl = new SerEngineerApiController(new SerEngineerService(env.Db)) { ControllerContext = otherCtx };
        Assert.IsType<NotFoundObjectResult>(await engCtrl.Update(new SerEngineerDto { EngineerID = eng1.Id, EngineerName = "Hack" }));

        var gr1 = await env.Db.SerGroupRepairs.FirstAsync(x => x.DealerCode == "VNN054");
        var grCtrl = new SerGroupRepairApiController(new SerGroupRepairService(env.Db)) { ControllerContext = otherCtx };
        Assert.IsType<NotFoundObjectResult>(await grCtrl.Update(new SerGroupRepairDto { GroupRID = gr1.Id, GroupRName = "Hack" }));

        var st1 = await env.Db.SerMstServiceTypes.FirstAsync(x => x.DealerCode == "VNN054");
        var stCtrl = new SerMstServiceTypeApiController(new SerMstServiceTypeService(env.Db)) { ControllerContext = otherCtx };
        Assert.IsType<NotFoundObjectResult>(await stCtrl.Update(new SerMstServiceTypeDto { TypeID = st1.TypeID, TypeName = "Hack" }));
        Assert.IsType<NotFoundObjectResult>(await stCtrl.Delete(st1.TypeID, null));

        var pg1 = await env.Db.SerMstPartGroups.FirstAsync(x => x.DealerCode == "VNN054");
        var pgCtrl = new SerMSTPartGroupApiController(new SerMstPartGroupService(env.Db)) { ControllerContext = otherCtx };
        Assert.IsType<NotFoundObjectResult>(await pgCtrl.Update(new SerMstPartGroupDto { PartGroupID = pg1.PartGroupID, GroupName = "Hack" }));

        var pt1 = await env.Db.SerMstPartTypes.FirstAsync(x => x.DealerCode == "VNN054");
        var ptCtrl = new SerMSTPartTypeApiController(new SerMstPartTypeService(env.Db)) { ControllerContext = otherCtx };
        Assert.IsType<NotFoundObjectResult>(await ptCtrl.Update(new SerMstPartTypeDto { PartTypeID = pt1.PartTypeID, TypeName = "Hack" }));

        // 2. SerCavity statusUse = "2" & dynamic isActive
        var cavSvc = new SerCavityService(env.Db);
        await cavSvc.CreateAsync(new SerCavityDto
        {
            CavityNo = "K_FUT", CavityName = "Khoang tương lai", CavityType = "SCC", DealerCode = "VNN054",
            StartUseDate = DateTime.Now.AddDays(30)
        }, "t");
        var cavStat2 = await cavSvc.GetCavityStatusDLAsync(null, null, null, "VNN054", "2", 0, 10, "1");
        Assert.Contains(cavStat2.Items, x => Prop<string>(x, "cavityNo") == "K_FUT");

        // 3. SerEngineer status = "2" & working-date filter on GetForSerAppDL
        var engSvc = new SerEngineerService(env.Db);
        await engSvc.CreateAsync(new SerEngineerDto
        {
            GroupRID = gr1.Id, DealerCode = "VNN054", EngineerNo = "ENG_OLD", EngineerName = "Đã nghỉ",
            IsEngineer = "1", StartWorkDate = DateTime.Now.AddYears(-2), FinishWorkDate = DateTime.Now.AddDays(-5)
        }, "t");
        var engStat2 = await engSvc.GetByStatusDLAsync("VNN054", null, null, null, "1", 0, 10, "2");
        Assert.Contains(engStat2.Items, x => Prop<string>(x, "engineerNo") == "ENG_OLD");
        var forApp = await engSvc.GetForSerAppDLAsync("VNN054");
        var appJson = JsonSerializer.Serialize(forApp.Data, WebJson);
        Assert.DoesNotContain("ENG_OLD", appJson);

        // 4. SerMSTPartGroup: GetForSerOrderPartDL(flagTST="1") & multi-level FamilyID
        var pgSvc = new SerMstPartGroupService(env.Db);
        pt1.TypeCodeTST = "2";
        await env.Db.SaveChangesAsync();
        var opRes = await pgSvc.GetForSerOrderPartDLAsync("VNN054", "1");
        Assert.Contains(pt1.PartTypeID, JsonSerializer.Serialize(opRes.Data, WebJson));

        var pRoot = await pgSvc.CreateAsync(new SerMstPartGroupDto { PartGroupID = "PG_ROOT", GroupCode = "G_ROOT", GroupName = "Root", DealerCode = "VNN054" }, "t");
        Assert.Equal(200, pRoot.HttpStatus);
        var rootId = Prop<int>(pRoot.Data!, "id");
        var pMid = await pgSvc.CreateAsync(new SerMstPartGroupDto { PartGroupID = "PG_MID", GroupCode = "G_MID", GroupName = "Mid", DealerCode = "VNN054", ParentID = rootId }, "t");
        Assert.Equal(200, pMid.HttpStatus);
        var midId = Prop<int>(pMid.Data!, "id");
        var pLeaf = await pgSvc.CreateAsync(new SerMstPartGroupDto { PartGroupID = "PG_LEAF", GroupCode = "G_LEAF", GroupName = "Leaf", DealerCode = "VNN054", ParentID = midId }, "t");
        Assert.Equal(200, pLeaf.HttpStatus);
        Assert.Equal($"{rootId}/{midId}/{Prop<int>(pLeaf.Data!, "id")}", Prop<string>(pLeaf.Data!, "familyID"));

        // 5. SerMstLocation: StockInDetail / StockOutDetail delete guards
        var locSvc = new SerMstLocationService(env.Db);
        var locCrt = await locSvc.CreateAsync(new SerMstLocationDto { LocationCode = "L_GUARD", LocationName = "Guard", StockNo = "KHO01", DealerCode = "VNN054" }, "t");
        var locId = Prop<int>(locCrt.Data!, "locationID");
        var si = new SerInvStockIn { StockInNo = "PN-GRD-1", SupplierID = "NCC1", DealerCode = "VNN054", Status = "1" };
        env.Db.SerInvStockIns.Add(si);
        await env.Db.SaveChangesAsync();
        env.Db.SerInvStockInDetails.Add(new SerInvStockInDetail { StockInID = si.Id, StockInNO = si.StockInNo, PartID = 1, DealerCode = "VNN054", ActualLocationID = locId.ToString(), Quantity = 2 });
        await env.Db.SaveChangesAsync();
        var delLocIn = await locSvc.DeleteAsync(locId, "VNN054", "t");
        Assert.Equal(409, delLocIn.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Location_AvaiableStockInDetail", delLocIn.ErrorCode);

        si.Status = "4";
        var so = new SerInvStockOut { StockOutNo = "XK-GRD-1", DealerCode = "VNN054", Status = "1" };
        env.Db.SerInvStockOuts.Add(so);
        await env.Db.SaveChangesAsync();
        env.Db.SerInvStockOutDetails.Add(new SerInvStockOutDetail { StockOutId = so.Id, PartId = 1, DealerCode = "VNN054", ActualLocationID = locId.ToString(), Quantity = 1 });
        await env.Db.SaveChangesAsync();
        var delLocOut = await locSvc.DeleteAsync(locId, "VNN054", "t");
        Assert.Equal(409, delLocOut.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Location_AvaiableStockOutDetail", delLocOut.ErrorCode);
    }
}
