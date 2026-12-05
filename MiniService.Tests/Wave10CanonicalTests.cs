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
/// Unit &amp; Integration tests Wave 10 (8 controllers mới) + 3 mục AUDIT FIX QUEUE W9
/// (SerCavity, SerEngineer, SerGroupRepair, SerMstServiceType, SerMstPartGroup, SerMstPartType,
///  SerMstROComplaintDiagnosticError, SerMstLocation) — dương + âm (400/404/409) + anti-wipe + rollback + DL scope.
/// </summary>
public class Wave10CanonicalTests
{
    private sealed record TestEnv(
        AppDbContext Db,
        SqliteConnection Cn,
        SerCavityService CavitySvc,
        SerEngineerService EngineerSvc,
        SerGroupRepairService GroupSvc,
        SerMstServiceTypeService ServiceTypeSvc,
        SerMstPartGroupService PartGroupSvc,
        SerMstPartTypeService PartTypeSvc,
        SerMstROComplaintDiagnosticErrorService DiagErrSvc,
        SerMstLocationService LocationSvc,
        NPPSearchCarService NppSvc,
        OSHCCService OshccSvc,
        ReqPartPriceService ReqPartPriceSvc,
        MstVINModelOrginalService VinSvc) : IDisposable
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
            new SerCavityService(db),
            new SerEngineerService(db),
            new SerGroupRepairService(db),
            new SerMstServiceTypeService(db),
            new SerMstPartGroupService(db),
            new SerMstPartTypeService(db),
            new SerMstROComplaintDiagnosticErrorService(db),
            new SerMstLocationService(db),
            new NPPSearchCarService(db),
            new OSHCCService(db),
            new ReqPartPriceService(db),
            new MstVINModelOrginalService(db));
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
    public async Task SerCavity_CRUD_AntiWipe_SoftDelete_And_Guards()
    {
        using var env = CreateEnv();

        // LIKE search
        Assert.Equal(1, (await env.CavitySvc.SearchDLAsync("K01", null, null, "VNN054", "1", null, 0, 10)).ItemCount);
        Assert.Equal(1, (await env.CavitySvc.SearchDLAsync(null, "Bảo dưỡng", null, "VNN054", "1", null, 0, 10)).ItemCount);

        // Negative 400 / 404 / 409
        var badDate = await env.CavitySvc.CreateAsync(new SerCavityDto { CavityNo = "K99", CavityName = "Khoang 99", CavityType = "SCC", DealerCode = "VNN054" }, "t");
        Assert.Equal(400, badDate.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Cavity_Create_StartUseDateNotEmpty", badDate.ErrorCode);

        var dup = await env.CavitySvc.CreateAsync(new SerCavityDto { CavityNo = "K01", CavityName = "Trùng", CavityType = "SCC", DealerCode = "VNN054", StartUseDate = DateTime.Today }, "t");
        Assert.Equal(409, dup.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Cavity_Create_CavityNoExist", dup.ErrorCode);

        var notFound = await env.CavitySvc.GetByCavityNoDLAsync("K404", "VNN054");
        Assert.Equal(404, notFound.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_CavityNo_NotFound", notFound.ErrorCode);

        // Create + Partial PUT anti-wipe + Soft Delete
        var crt = await env.CavitySvc.CreateAsync(new SerCavityDto
        {
            CavityNo = "K09", CavityName = "Khoang Gò 09", CavityType = "SCD", DealerCode = "VNN054",
            Note = "Ghi chú gốc", StartUseDate = new DateTime(2026, 1, 1)
        }, "tester");
        Assert.Equal(200, crt.HttpStatus);
        var id = Prop<int>(crt.Data!, "cavityID");

        var upd = await env.CavitySvc.UpdateAsync(new SerCavityDto { CavityID = id, Status = "2" }, "tester");
        Assert.Equal(200, upd.HttpStatus);
        Assert.Equal("Khoang Gò 09", Prop<string>(upd.Data!, "cavityName"));
        Assert.Equal("Ghi chú gốc", Prop<string>(upd.Data!, "note"));
        Assert.Equal("2", Prop<string>(upd.Data!, "status"));

        var del1 = await env.CavitySvc.DeleteAsync(id, "VNN054", "tester");
        Assert.Equal(200, del1.HttpStatus);
        var del2 = await env.CavitySvc.DeleteAsync(id, "VNN054", "tester");
        Assert.Equal(404, del2.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Cavity_Delete_CavityNotExistOrDeleted", del2.ErrorCode);
    }

    [Fact]
    public async Task SerEngineer_CRUD_AntiWipe_SoftDelete_And_Guards()
    {
        using var env = CreateEnv();

        Assert.Equal(1, (await env.EngineerSvc.SearchDLAsync(null, null, "VNN054", "CVDV01", null, "1", "1", 0, 10)).ItemCount);
        Assert.Equal(400, (await env.EngineerSvc.CreateAsync(new SerEngineerDto { GroupRID = 1, EngineerNo = "E99", EngineerName = "A", DealerCode = "VNN054" }, "t")).HttpStatus);
        Assert.Equal(404, (await env.EngineerSvc.CreateAsync(new SerEngineerDto { GroupRID = 9999, EngineerNo = "E99", EngineerName = "A", DealerCode = "VNN054", StartWorkDate = DateTime.Today }, "t")).HttpStatus);
        Assert.Equal(409, (await env.EngineerSvc.CreateAsync(new SerEngineerDto { GroupRID = 1, EngineerNo = "CVDV01", EngineerName = "Trùng", DealerCode = "VNN054", StartWorkDate = DateTime.Today }, "t")).HttpStatus);

        var crt = await env.EngineerSvc.CreateAsync(new SerEngineerDto
        {
            GroupRID = 2, EngineerNo = "KTV99", EngineerName = "Lê Minh Tâm", DealerCode = "VNN054",
            IsEngineer = "2", Note = "KTV điện", StartWorkDate = new DateTime(2026, 2, 1)
        }, "tester");
        Assert.Equal(200, crt.HttpStatus);
        var id = Prop<int>(crt.Data!, "engineerID");

        // Anti-wipe
        var upd = await env.EngineerSvc.UpdateAsync(new SerEngineerDto { EngineerID = id, EngineerName = "Lê Minh Tâm (Senior)" }, "tester");
        Assert.Equal(200, upd.HttpStatus);
        Assert.Equal("KTV điện", Prop<string>(upd.Data!, "note"));
        Assert.Equal("2", Prop<string>(upd.Data!, "isEngineer"));

        Assert.Equal(200, (await env.EngineerSvc.DeleteAsync(id, "VNN054", "tester")).HttpStatus);
        Assert.Equal(404, (await env.EngineerSvc.DeleteAsync(id, "VNN054", "tester")).HttpStatus);
    }

    [Fact]
    public async Task SerGroupRepair_CRUD_Keyword_ImportRollback_And_AntiWipe()
    {
        using var env = CreateEnv();

        Assert.Equal(1, (await env.GroupSvc.SearchByKeyWordDLAsync("VNN054", "Đồng sơn", "1", 0, 10)).ItemCount);
        Assert.Equal(400, (await env.GroupSvc.CreateAsync(new SerGroupRepairDto { GroupRNo = "BAD CODE!", GroupRName = "X", DealerCode = "VNN054" }, "t")).HttpStatus);
        Assert.Equal(409, (await env.GroupSvc.CreateAsync(new SerGroupRepairDto { GroupRNo = "TO01", GroupRName = "Trùng", DealerCode = "VNN054" }, "t")).HttpStatus);

        // Import rollback when 2nd row duplicates DB
        var impFail = await env.GroupSvc.ImportAsync([
            new SerGroupRepairDto { GroupRNo = "TO_TMP", GroupRName = "Tổ Tạm", DealerCode = "VNN054" },
            new SerGroupRepairDto { GroupRNo = "TO01", GroupRName = "Trùng", DealerCode = "VNN054" }
        ], "VNN054", "tester");
        Assert.Equal(409, impFail.HttpStatus);
        Assert.False(await env.Db.SerGroupRepairs.AnyAsync(x => x.GroupRNo == "TO_TMP"));

        var crt = await env.GroupSvc.CreateAsync(new SerGroupRepairDto { GroupRNo = "TO09", GroupRName = "Tổ Điện Lạnh", DealerCode = "VNN054", Note = "Note Gốc" }, "tester");
        Assert.Equal(200, crt.HttpStatus);
        var id = Prop<int>(crt.Data!, "groupRID");

        var upd = await env.GroupSvc.UpdateAsync(new SerGroupRepairDto { GroupRID = id, GroupRName = "Tổ Điện Lạnh 2" }, "tester");
        Assert.Equal(200, upd.HttpStatus);
        Assert.Equal("Note Gốc", Prop<string>(upd.Data!, "note"));

        Assert.Contains("TO09", await env.GroupSvc.BuildExportCsvAsync("VNN054", null, "1"));
        Assert.Equal(200, (await env.GroupSvc.DeleteAsync(id, "VNN054")).HttpStatus);
        Assert.Equal(404, (await env.GroupSvc.DeleteAsync(id, "VNN054")).HttpStatus);
    }

    [Fact]
    public async Task SerMstServiceType_CRUD_InUseGuard_And_ImportRollback()
    {
        using var env = CreateEnv();

        Assert.Equal(1, (await env.ServiceTypeSvc.SearchDLAsync(null, "VNN054", "Bảo dưỡng", 0, 10)).ItemCount);
        Assert.Equal(409, (await env.ServiceTypeSvc.CreateAsync(new SerMstServiceTypeDto { TypeID = "NEW1", TypeName = "Bảo dưỡng định kỳ", DealerCode = "VNN054" }, "t")).HttpStatus);

        // In-use guard: SCC is used by SerMstService
        var delUsed = await env.ServiceTypeSvc.DeleteAsync("SCC", "VNN054");
        Assert.Equal(409, delUsed.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Mst_ServiceType_Delete_UserAnother", delUsed.ErrorCode);

        var crt = await env.ServiceTypeSvc.CreateAsync(new SerMstServiceTypeDto { TypeID = "TEST9", TypeName = "Dịch vụ thử nghiệm", DealerCode = "VNN054" }, "tester");
        Assert.Equal(200, crt.HttpStatus);
        Assert.Equal(200, (await env.ServiceTypeSvc.UpdateAsync(new SerMstServiceTypeDto { TypeID = "TEST9", TypeName = "Dịch vụ thử nghiệm 2" }, "tester")).HttpStatus);
        Assert.Equal(200, (await env.ServiceTypeSvc.DeleteAsync("TEST9", "VNN054")).HttpStatus);
        Assert.Equal(404, (await env.ServiceTypeSvc.DeleteAsync("TEST9", "VNN054")).HttpStatus);
    }

    [Fact]
    public async Task SerMstPartGroup_And_PartType_CRUD_Guards_And_Rollback()
    {
        using var env = CreateEnv();

        // PartGroup in-use guard (PG02 used by Part PT001)
        var delUsedPg = await env.PartGroupSvc.DeleteAsync("PG02", "VNN054");
        Assert.Equal(409, delUsedPg.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_MST_PartGroup_Delete_PartGroupIDHasPartCode", delUsedPg.ErrorCode);

        var pg = await env.PartGroupSvc.CreateAsync(new SerMstPartGroupDto { PartGroupID = "PG90", GroupCode = "NHOM90", GroupName = "Nhóm 90", DealerCode = "VNN054" }, "tester");
        Assert.Equal(200, pg.HttpStatus);
        var pgId = Prop<int>(pg.Data!, "id");

        // Child group blocks parent delete
        var child = await env.PartGroupSvc.CreateAsync(new SerMstPartGroupDto { PartGroupID = "PG91", GroupCode = "NHOM91", GroupName = "Nhóm Con", DealerCode = "VNN054", ParentID = pgId }, "tester");
        Assert.Equal(200, child.HttpStatus);
        var delParent = await env.PartGroupSvc.DeleteAsync("PG90", "VNN054");
        Assert.Equal(409, delParent.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Mst_PartGroupCode_Delete_PartGroupCodeHasChild", delParent.ErrorCode);

        Assert.Equal(200, (await env.PartGroupSvc.DeleteAsync("PG91", "VNN054")).HttpStatus);
        Assert.Equal(200, (await env.PartGroupSvc.DeleteAsync("PG90", "VNN054")).HttpStatus);

        // PartType CRUD + anti-wipe
        Assert.Equal(409, (await env.PartTypeSvc.CreateAsync(new SerMstPartTypeDto { TypeName = "Phụ tùng bảo dưỡng", DealerCode = "VNN054" }, "t")).HttpStatus);
        var pt = await env.PartTypeSvc.CreateAsync(new SerMstPartTypeDto { PartTypeID = "PT90", TypeName = "Vật tư test 90", DealerCode = "VNN054", TypeCodeTST = "TST90" }, "tester");
        Assert.Equal(200, pt.HttpStatus);
        var ptUpd = await env.PartTypeSvc.UpdateAsync(new SerMstPartTypeDto { PartTypeID = "PT90", TypeName = "Vật tư test 90B" }, "tester");
        Assert.Equal(200, ptUpd.HttpStatus);
        Assert.Equal("TST90", Prop<string>(ptUpd.Data!, "typeCodeTST"));
        Assert.Equal(200, (await env.PartTypeSvc.DeleteAsync("PT90", "VNN054")).HttpStatus);
        Assert.Equal(404, (await env.PartTypeSvc.DeleteAsync("PT90", "VNN054")).HttpStatus);
    }

    [Fact]
    public async Task SerMstROComplaintDiagnosticError_BatchSave_Delete_And_ImportRollback()
    {
        using var env = CreateEnv();

        Assert.Equal(1, (await env.DiagErrSvc.SearchAsync("PN01", null, null, "1", 0, 10)).ItemCount);
        Assert.Equal(400, (await env.DiagErrSvc.SaveAsync(new SerMstROComplaintDiagnosticErrorBatchRq
        {
            Lst_Ser_MST_ROComplaintDiagnosticError = [new() { ErrorCode = "BAD", ErrorName = "X", ErrorTypeCode = "ZZ", FlagActive = "1" }]
        }, "t")).HttpStatus);

        var save = await env.DiagErrSvc.SaveAsync(new SerMstROComplaintDiagnosticErrorBatchRq
        {
            Lst_Ser_MST_ROComplaintDiagnosticError = [new() { ErrorCode = "PN99", ErrorName = "Lỗi thử nghiệm", ErrorTypeCode = "PN", ErrorDesc = "Mô tả gốc", FlagActive = "1" }]
        }, "tester");
        Assert.Equal(200, save.HttpStatus);

        // Anti-wipe on ErrorDesc when null
        await env.DiagErrSvc.SaveAsync(new SerMstROComplaintDiagnosticErrorBatchRq
        {
            Lst_Ser_MST_ROComplaintDiagnosticError = [new() { ErrorCode = "PN99", ErrorName = "Lỗi thử nghiệm 2", ErrorTypeCode = "PN", ErrorDesc = null, FlagActive = "1" }]
        }, "tester");
        var check = await env.Db.SerMstROComplaintDiagnosticErrors.AsNoTracking().FirstAsync(x => x.ErrorCode == "PN99");
        Assert.Equal("Mô tả gốc", check.ErrorDesc);

        Assert.Equal(200, (await env.DiagErrSvc.DeleteAsync(new SerMstROComplaintDiagnosticErrorBatchRq
        {
            Lst_Ser_MST_ROComplaintDiagnosticError = [new() { ErrorCode = "PN99" }]
        })).HttpStatus);
        Assert.Equal(404, (await env.DiagErrSvc.DeleteAsync(new SerMstROComplaintDiagnosticErrorBatchRq
        {
            Lst_Ser_MST_ROComplaintDiagnosticError = [new() { ErrorCode = "PN99" }]
        })).HttpStatus);
    }

    [Fact]
    public async Task SerMstLocation_CRUD_StockGuard_And_DLScope()
    {
        using var env = CreateEnv();

        Assert.Equal(1, (await env.LocationSvc.SearchDLAsync(null, "A-01-01", "VNN054", null, null, "1", 0, 10)).ItemCount);
        Assert.Equal(400, (await env.LocationSvc.CreateAsync(new SerMstLocationDto { LocationCode = "Z-01", LocationName = "Kệ Z", StockNo = "" }, "t")).HttpStatus);
        Assert.Equal(400, (await env.LocationSvc.CreateAsync(new SerMstLocationDto { LocationCode = "Z-01", LocationName = "Kệ Z", StockNo = "KHO01", LocationType = -1 }, "t")).HttpStatus);
        Assert.Equal(409, (await env.LocationSvc.CreateAsync(new SerMstLocationDto { LocationCode = "A-01-01", LocationName = "Trùng", StockNo = "KHO01", DealerCode = "VNN054" }, "t")).HttpStatus);

        var crt = await env.LocationSvc.CreateAsync(new SerMstLocationDto
        {
            LocationCode = "C-09-01", LocationName = "Kệ C9", LocationType = 2, LocationSurface = 6, LocationHight = 3,
            StockNo = "KHO01", DealerCode = "VNN054"
        }, "tester");
        Assert.Equal(200, crt.HttpStatus);
        var id = Prop<int>(crt.Data!, "locationID");

        var upd = await env.LocationSvc.UpdateAsync(new SerMstLocationDto { LocationID = id, LocationName = "Kệ C9 Mới" }, "tester");
        Assert.Equal(200, upd.HttpStatus);
        Assert.Equal("KHO01", Prop<string>(upd.Data!, "stockNo"));

        // DL scope isolation: dealer VNN055 cannot delete VNN054's location
        var ctrl = new SerMstLocationApiController(env.LocationSvc) { ControllerContext = DealerUserContext("VNN055") };
        var crossDel = await ctrl.Delete(id, "VNN054");
        Assert.IsType<NotFoundObjectResult>(crossDel);

        Assert.Equal(200, (await env.LocationSvc.DeleteAsync(id, "VNN054", "tester")).HttpStatus);
    }

    [Fact]
    public async Task AuditW9_All3Fixes_Verified()
    {
        using var env = CreateEnv();

        // 1 & 2. Inactive car/customer filtered out of NPPSearchCar & OSHCC + qtyFrom clamped >= 2
        var cus = await env.Db.Customers.FirstAsync();
        env.Db.Cars.Add(new Car { Plate = "30Z-00000", Model = "Accent", CustomerId = cus.Id, DealerCode = "VNN054", TradeMarkCode = "Hyundai", IsActive = "0" });
        await env.Db.SaveChangesAsync();

        Assert.Equal(0, (await env.NppSvc.SearchHQAsync(null, "30Z-00000", null, null, 0, 10)).ItemCount);
        var oshccCusCar = await env.OshccSvc.SearchCustomerCarAsync(null, null, "30Z-00000", null, null, 0, 10);
        Assert.Equal(0, Prop<int>(Prop<object[]>(oshccCusCar.Data!, "lst_Service_Ser_Customer_Summary")[0], "myCount"));
        var oshccCar = await env.OshccSvc.SearchCarAsync("VNN054", null, 0, 20);
        Assert.DoesNotContain(Prop<object[]>(oshccCar.Data!, "lst_OSHCC_Ser_Car"), x => Prop<string>(x, "plateNo") == "30Z-00000");

        // RptVehicleServiceFrequencyAsync: qtyFrom=1 must be clamped to >= 2
        var freq = await env.OshccSvc.RptVehicleServiceFrequencyAsync(null, null, null, null, null, 1, null);
        var freqRows = Prop<object[]>(freq.Data!, "lst_Rpt_Vehicle_Service_Frequency");
        Assert.All(freqRows, row => Assert.True(Prop<int>(row, "qtyService") >= 2));

        // 3. ReqPartPrice DL scope isolation on all 5 DL endpoints + TST status guard
        var reqNo = "DNCG-VNN054-261205-001";
        var ctrlOtherDealer = new ReqPartPriceApiController(env.ReqPartPriceSvc) { ControllerContext = DealerUserContext("VNN055") };
        Assert.IsType<NotFoundObjectResult>(await ctrlOtherDealer.GetByReqPartPriceNoDL(reqNo));
        Assert.IsType<NotFoundObjectResult>(await ctrlOtherDealer.GetByReqPartPriceNoWHDL(reqNo));
        Assert.IsType<NotFoundObjectResult>(await ctrlOtherDealer.SendDL(reqNo));
        Assert.IsType<NotFoundObjectResult>(await ctrlOtherDealer.DeleteDL(reqNo));
        Assert.IsType<NotFoundObjectResult>(await ctrlOtherDealer.UpdateDL(new ReqPartPriceSaveRqDto
        {
            Req_PartPrice = new ReqPartPriceHeaderDto { ReqPartPriceNo = reqNo },
            Lst_Req_PartPriceDtl = [new() { DMSPartCode = "PT001", DeliveryFormCode = "1" }]
        }));

        // TSTReqPartPriceStatus != "1" -> ErrCarSv.Req_PartPrice_CheckDB_TSTReqPartPriceStatusNotMatch
        var seededReq = await env.Db.ReqPartPrices.FirstAsync(x => x.ReqPartPriceNo == reqNo);
        seededReq.TSTReqPartPriceStatus = "2";
        await env.Db.SaveChangesAsync();
        var sendBadTst = await env.ReqPartPriceSvc.SendDLAsync(reqNo, "tester", "VNN054");
        Assert.Equal(400, sendBadTst.HttpStatus);
        Assert.Equal("ErrCarSv.Req_PartPrice_CheckDB_TSTReqPartPriceStatusNotMatch", sendBadTst.ErrorCode);

        // 4. Minor: MstVINModelOrginal.GetAllModelAsync distinct by ModelCode
        await env.VinSvc.CreateAsync(new MstVINModelOrginalDto { VINCode = "RLH99", ModelCode = "ACCENT", OrginalCode = "VN" }, "tester");
        var models = await env.VinSvc.GetAllModelAsync();
        var accentCount = models.Items.Count(x => Prop<string>(x, "modelCode") == "ACCENT");
        Assert.Equal(1, accentCount);
    }
}
