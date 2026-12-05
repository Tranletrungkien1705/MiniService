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
/// Unit tests Wave 9: 8 controllers mới + 3 mục AUDIT FIX QUEUE W8
/// (MstDeliveryForm, MstOrderComplainImageType, MstOrderComplainType, MstVINModelOrginal,
///  MstSerAppType, NPPSearchCar, OSHCC, ReqPartPrice) — dương + âm + anti-wipe + transaction + scope.
/// </summary>
public class Wave9CanonicalTests
{
    private sealed record TestEnv(
        AppDbContext Db,
        SqliteConnection Cn,
        MstDeliveryFormService DeliveryFormSvc,
        MstOrderComplainImageTypeService ImgTypeSvc,
        MstOrderComplainTypeService ComplainTypeSvc,
        MstVINModelOrginalService VinModelSvc,
        MstSerAppTypeService AppTypeSvc,
        NPPSearchCarService NppSearchCarSvc,
        OSHCCService OshccSvc,
        ReqPartPriceService ReqPartPriceSvc) : IDisposable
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
            new MstDeliveryFormService(db),
            new MstOrderComplainImageTypeService(db),
            new MstOrderComplainTypeService(db),
            new MstVINModelOrginalService(db),
            new MstSerAppTypeService(db),
            new NPPSearchCarService(db),
            new OSHCCService(db),
            new ReqPartPriceService(db));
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

    [Fact]
    public async Task MstDeliveryForm_LikeSearch_Active_And_AntiWipe()
    {
        using var env = CreateEnv();

        // LIKE search
        var srch = await env.DeliveryFormSvc.SearchAsync(null, "bảo hành", "1", 0, 10);
        Assert.Equal(1, srch.ItemCount);

        // Negative guards
        Assert.Equal("ErrCarSv.Mst_DeliveryForm_Get", (await env.DeliveryFormSvc.GetByCodeAsync("")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_DeliveryForm_CheckDB_DeliveryFormNotFound", (await env.DeliveryFormSvc.GetByCodeAsync("NO_EXIST")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_DeliveryForm_Get", (await env.DeliveryFormSvc.SaveAsync(new MstDeliveryFormDto { DeliveryFormCode = "4" }, "tester")).ErrorCode);

        // Positive + anti-wipe
        var crt = await env.DeliveryFormSvc.SaveAsync(new MstDeliveryFormDto { DeliveryFormCode = "4", DeliveryFormName = "Đặt hàng thử nghiệm", FlagActive = "1" }, "tester");
        Assert.True(crt.Ok);

        var upd = await env.DeliveryFormSvc.SaveAsync(new MstDeliveryFormDto { DeliveryFormCode = "4", DeliveryFormName = null, FlagActive = "0" }, "tester");
        Assert.True(upd.Ok);
        Assert.Equal("Đặt hàng thử nghiệm", Prop<string>(upd.Data!, "deliveryFormName"));
        Assert.Equal("0", Prop<string>(upd.Data!, "flagActive"));
    }

    [Fact]
    public async Task OrderComplainTypes_ExactSearch_Export_And_Guards()
    {
        using var env = CreateEnv();

        // Exact == search: partial "IMG" returns 0, full "IMG_BOX" returns 1
        Assert.Equal(0, (await env.ImgTypeSvc.SearchAsync("IMG", null, null, 0, 10)).ItemCount);
        Assert.Equal(1, (await env.ImgTypeSvc.SearchAsync("IMG_BOX", null, "1", 0, 10)).ItemCount);
        Assert.Equal("ErrCarSv.Mst_OrderComplainImageType_CheckDB_OrderComplainImageTypeNotFound",
            (await env.ImgTypeSvc.GetByCodeAsync("MISSING")).ErrorCode);

        var imgCsv = await env.ImgTypeSvc.BuildExportCsvAsync(null, null, "1");
        Assert.Contains("IMG_BOX", imgCsv);

        // Mst_OrderComplainType exact == search
        Assert.Equal(0, (await env.ComplainTypeSvc.SearchAsync("THIE", null, null, 0, 10)).ItemCount);
        Assert.Equal(1, (await env.ComplainTypeSvc.SearchAsync("THIEU", null, "1", 0, 10)).ItemCount);
        Assert.Equal("ErrCarSv.Mst_OrderComplainType_CheckDB_OrderComplainTypeNotFound",
            (await env.ComplainTypeSvc.GetByCodeAsync("MISSING")).ErrorCode);

        var ctCsv = await env.ComplainTypeSvc.BuildExportCsvAsync(null, null, "1");
        Assert.Contains("THIEU", ctCsv);
    }

    [Fact]
    public async Task MstVINModelOrginal_CRUD_Import_DeleteMultiple_Rollback_And_AntiWipe()
    {
        using var env = CreateEnv();

        // Negative guards
        Assert.Equal("ErrCarSv.Mst_VINModelOrginal_Create_VINCodeNotEmpty",
            (await env.VinModelSvc.CreateAsync(new MstVINModelOrginalDto { ModelCode = "ACC", OrginalCode = "VN" }, "htc")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_VINModelOrginal_Create_InvalidVINCode_Length",
            (await env.VinModelSvc.CreateAsync(new MstVINModelOrginalDto { VINCode = "AB", ModelCode = "ACC", OrginalCode = "VN" }, "htc")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_VINModelOrginal_Create_InvalidVINCode",
            (await env.VinModelSvc.CreateAsync(new MstVINModelOrginalDto { VINCode = "AB-1", ModelCode = "ACC", OrginalCode = "VN" }, "htc")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_VINModelOrginal_Update_TableNotFound",
            (await env.VinModelSvc.UpdateAsync(new MstVINModelOrginalDto { VINCode = "ZZZZ", ModelCode = "ACC", OrginalCode = "VN" }, "htc")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_VINModelOrginal_Delete_VINNotFound",
            (await env.VinModelSvc.DeleteAsync("ZZZZ")).ErrorCode);

        // Positive create + anti-wipe Remark
        var crt = await env.VinModelSvc.CreateAsync(new MstVINModelOrginalDto { VINCode = "MAL1", ModelCode = "I10", OrginalCode = "IN", Remark = "Ghi chú gốc" }, "htc");
        Assert.True(crt.Ok);

        var upd = await env.VinModelSvc.UpdateAsync(new MstVINModelOrginalDto { VINCode = "MAL1", ModelCode = "GRAND I10", OrginalCode = "IN", Remark = null }, "htc");
        Assert.True(upd.Ok);
        Assert.Equal("Ghi chú gốc", Prop<string>(upd.Data!, "remark"));

        // Import duplicate & rollback test
        Assert.Equal("ErrCarSv.Mst_VINModelOrginal_Import_VinCodeNotDuplicate",
            (await env.VinModelSvc.ImportAsync(
            [
                new MstVINModelOrginalDto { VINCode = "TEST1", ModelCode = "ELANTRA", OrginalCode = "VN" },
                new MstVINModelOrginalDto { VINCode = "TEST1", ModelCode = "ELANTRA", OrginalCode = "VN" }
            ], "htc")).ErrorCode);
        Assert.Equal(0, (await env.VinModelSvc.SearchAsync(null, "TEST1", null, null, 0, 10)).ItemCount);

        // DeleteMultiple rollback if one missing
        Assert.Equal("ErrCarSv.Mst_VINModelOrginal_Delete_VINNotFound",
            (await env.VinModelSvc.DeleteMultipleAsync([new MstVINModelOrginalDto { VINCode = "MAL1" }, new MstVINModelOrginalDto { VINCode = "NONE" }])).ErrorCode);
        Assert.Equal(1, (await env.VinModelSvc.SearchAsync(null, "MAL1", null, null, 0, 10)).ItemCount);

        Assert.True((await env.VinModelSvc.DeleteAsync("MAL1")).Ok);
    }

    [Fact]
    public async Task MstSerAppType_And_NPPSearchCar_Work()
    {
        using var env = CreateEnv();

        var active = await env.AppTypeSvc.GetAllActiveAsync();
        Assert.True(active.ItemCount >= 4);
        Assert.Equal("ErrCarSv.Mst_Ser_AppType_Get", (await env.AppTypeSvc.SaveAsync(new MstSerAppTypeDto { AppTypeCode = "VIP" })).ErrorCode);
        Assert.True((await env.AppTypeSvc.SaveAsync(new MstSerAppTypeDto { AppTypeCode = "VIP", AppTypeName = "Khách VIP" })).Ok);

        // NPPSearchCar: Hyundai filter + LIKE on PlateNo + Export CSV
        var hq = await env.NppSearchCarSvc.SearchHQAsync("VNN054", "30A", null, "1", 0, 10);
        Assert.True(hq.ItemCount >= 1);
        var csv = await env.NppSearchCarSvc.BuildExportCsvAsync("VNN054", null, null, "1");
        Assert.Contains("DealerCode,DealerName,PlateNo", csv);
    }

    [Fact]
    public async Task OSHCC_AllActions_Guards_And_ServiceFrequency()
    {
        using var env = CreateEnv();

        // Negative guards
        Assert.Equal("ErrCarSv.OSHCCSerAppCreate_InvalidInput", (await env.OshccSvc.SerAppCreateAsync(null, "oshcc")).ErrorCode);
        Assert.Equal("ErrCarSv.OSHCCSerAppCreate_InvalidInputSerApp", (await env.OshccSvc.SerAppCreateAsync(new OSHCCSerAppRqDto(), "oshcc")).ErrorCode);
        Assert.Equal("ErrCarSv.OSHCC_Ser_App_UpdAppStatusX_AppNoNotFound",
            (await env.OshccSvc.SerAppUpdAppStatusAsync(new OSHCCSerAppRqDto { Ser_App = new OSHCCSerAppDto { AppNo = "NO_APP" } }, "oshcc")).ErrorCode);
        Assert.Equal("ErrCarSv.OSHCC_Ser_RO_GetDetailStatusHistory", (await env.OshccSvc.SearchRODetailHistoryAsync(0)).ErrorCode);

        // CVDV search
        var cvdv = await env.OshccSvc.SearhCVDVAsync("VNN054", "1", "1");
        Assert.True(cvdv.Ok);
        var engs = Prop<JsonElement[]>(cvdv.Data!, "lst_Ser_Engineer");
        Assert.Single(engs);
        Assert.Equal("CVDV01", engs[0].GetProperty("engineerNo").GetString());

        // Create & Update AppStatus from OSHCC
        var appCrt = await env.OshccSvc.SerAppCreateAsync(new OSHCCSerAppRqDto
        {
            Ser_App = new OSHCCSerAppDto
            {
                DealerCode = "VNN054", PlateNo = "30K-123.45", FrameNo = "RLHXXOSHCC000001",
                CusName = "Nguyễn OSHCC", Mobile = "0988777666", AppTypeCode = "BDD", CusRequest = "Đặt lịch tổng đài"
            }
        }, "oshcc");
        Assert.True(appCrt.Ok);
        var appNo = Prop<string>(appCrt.Data!, "appNo");

        var appUpd = await env.OshccSvc.SerAppUpdAppStatusAsync(new OSHCCSerAppRqDto
        {
            Ser_App = new OSHCCSerAppDto { AppNo = appNo, AppStatus = "2", CusRequest = null }
        }, "oshcc");
        Assert.True(appUpd.Ok);
        Assert.Equal("2", Prop<string>(appUpd.Data!, "appStatus"));
        Assert.Equal("Đặt lịch tổng đài", Prop<string>(appUpd.Data!, "cusRequest"));

        // Seed 2 finished ROs on same car to verify RptVehicleServiceFrequency >= 2
        var car = await env.Db.Cars.OrderBy(c => c.Id).FirstAsync();
        env.Db.ROs.AddRange(
            new RepairOrder { Code = "RO-OSHCC-1", DealerCode = "VNN054", CarId = car.Id, CustomerId = car.CustomerId, Status = ROStatus.Finished, PlateNo = car.Plate, FrameNo = car.Vin, IntakeAt = DateTime.Now.AddDays(-10), FinishedAt = DateTime.Now.AddDays(-9), CreatedBy = "test" },
            new RepairOrder { Code = "RO-OSHCC-2", DealerCode = "VNN054", CarId = car.Id, CustomerId = car.CustomerId, Status = ROStatus.Finished, PlateNo = car.Plate, FrameNo = car.Vin, IntakeAt = DateTime.Now.AddDays(-5), FinishedAt = DateTime.Now.AddDays(-4), CreatedBy = "test" });
        await env.Db.SaveChangesAsync();

        var roHist = await env.OshccSvc.SearchROHistoryListAsync("VNN054", null, car.Plate);
        Assert.True(Prop<JsonElement[]>(roHist.Data!, "lst_Ser_RO_History").Length >= 2);

        var freq = await env.OshccSvc.RptVehicleServiceFrequencyAsync("VNN054", null, null, car.Plate, null, null, null);
        var freqRows = Prop<JsonElement[]>(freq.Data!, "lst_Rpt_Vehicle_Service_Frequency");
        Assert.Single(freqRows);
        Assert.True(freqRows[0].GetProperty("qtyService").GetInt32() >= 2);
    }

    [Fact]
    public async Task ReqPartPrice_Workflow_Validations_And_AntiWipe()
    {
        using var env = CreateEnv();

        // Negative guards (CreateDL)
        Assert.Equal("ErrCarSv.ReqPartPrice_CreateDL_Input_Req_PartPriceDtl_NullOrEmpty",
            (await env.ReqPartPriceSvc.CreateDLAsync(new ReqPartPriceSaveRqDto { Req_PartPrice = new ReqPartPriceHeaderDto { DealerCode = "VNN054" }, Lst_Req_PartPriceDtl = [] }, "dl")).ErrorCode);
        Assert.Equal("ErrCarSv.ReqPartPrice_CreateDL_Input_PartCodeContainSpecialCharacter",
            (await env.ReqPartPriceSvc.CreateDLAsync(new ReqPartPriceSaveRqDto
            {
                Req_PartPrice = new ReqPartPriceHeaderDto { DealerCode = "VNN054" },
                Lst_Req_PartPriceDtl = [new ReqPartPriceDtlDto { DMSPartCode = "PT@123", DeliveryFormCode = "1" }]
            }, "dl")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_DeliveryForm_CheckDB_DeliveryFormNotFound",
            (await env.ReqPartPriceSvc.CreateDLAsync(new ReqPartPriceSaveRqDto
            {
                Req_PartPrice = new ReqPartPriceHeaderDto { DealerCode = "VNN054" },
                Lst_Req_PartPriceDtl = [new ReqPartPriceDtlDto { DMSPartCode = "PT-OK-1", DeliveryFormCode = "999" }]
            }, "dl")).ErrorCode);

        // Positive CreateDL -> UpdateDL (anti-wipe Description) -> SendDL -> block DeleteDL after Sent
        var crt = await env.ReqPartPriceSvc.CreateDLAsync(new ReqPartPriceSaveRqDto
        {
            Req_PartPrice = new ReqPartPriceHeaderDto { DealerCode = "VNN054", Description = "Đề nghị giá gốc" },
            Lst_Req_PartPriceDtl = [new ReqPartPriceDtlDto { DMSPartCode = "PT-W9-01", VieName = "Lọc gió", DeliveryFormCode = "1", VINCode = "RLHXX01" }]
        }, "dl");
        Assert.True(crt.Ok);
        var no = Prop<JsonElement>(crt.Data!, "req_PartPrice").GetProperty("reqPartPriceNo").GetString()!;

        var upd = await env.ReqPartPriceSvc.UpdateDLAsync(new ReqPartPriceSaveRqDto
        {
            Req_PartPrice = new ReqPartPriceHeaderDto { ReqPartPriceNo = no, Description = null },
            Lst_Req_PartPriceDtl = [new ReqPartPriceDtlDto { DMSPartCode = "PT-W9-02", VieName = "Má phanh", DeliveryFormCode = "2" }]
        }, "dl");
        Assert.True(upd.Ok);
        Assert.Equal("Đề nghị giá gốc", Prop<JsonElement>(upd.Data!, "req_PartPrice").GetProperty("description").GetString());

        var snd = await env.ReqPartPriceSvc.SendDLAsync(no, "dl");
        Assert.True(snd.Ok);
        Assert.Equal("A", Prop<string>(snd.Data!, "dmsReqPartPriceStatus"));

        // Cannot delete after sending to TST
        Assert.Equal("ErrCarSv.Req_PartPrice_Save_InvalidDMSReqPartPriceStatus",
            (await env.ReqPartPriceSvc.DeleteDLAsync(no)).ErrorCode);
    }

    [Fact]
    public async Task AuditW8_All3Fixes_Verified()
    {
        using var env = CreateEnv();

        // 1. MstDeliveryLocation: fixed ErrorCode + Mst_Dealer_CheckDB active guard
        var locSvc = new MstDeliveryLocationService(env.Db);
        Assert.Equal("ErrCarSv.MstDeliveryLocation_Create", (await locSvc.CreateAsync(null, "tester")).ErrorCode);
        Assert.Equal("ErrCarSv.CommonAppData_MstDealerNotFound",
            (await locSvc.CreateAsync(new MstDeliveryLocationDto { DeliveryLocationCode = "L1", DealerCode = "NO_DLR", DeliveryLocationName = "Kho test" }, "tester")).ErrorCode);

        env.Db.MstDealers.Add(new MstDealer { DealerCode = "DL_OFF", DealerName = "ĐL Ngừng", FlagActive = "0" });
        await env.Db.SaveChangesAsync();
        Assert.Equal("ErrHTC.CommonAppData_InvalidFlagActiveMstDealerNotMatch",
            (await locSvc.CreateAsync(new MstDeliveryLocationDto { DeliveryLocationCode = "L1", DealerCode = "DL_OFF", DeliveryLocationName = "Kho test" }, "tester")).ErrorCode);

        // 2. MstDealerTarget.ImportAsync: mismatched TargetYear vs TargetMonth returns error instead of swallowing
        var tgtSvc = new MstDealerTargetService(env.Db);
        var impRes = await tgtSvc.ImportAsync(
        [
            new MstDealerTargetDetailDto { TargetYear = "2026", DealerCode = "VNN054", TargetMonth = "2025-05-01", TargetTypeCode = "RO_COUNT", TargetValue = 100 }
        ], "htc");
        Assert.False(impRes.Ok);
        Assert.Equal("ErrCarSv.Mst_DealerTarget_Save_Detail_TargetMonthNotMatch", impRes.ErrorCode);

        // 3. MstParamApiController: DL scope forces DealerCode on Save and Import
        var paramSvc = new MstParamService(env.Db);
        var ctrl = new MstParamApiController(paramSvc)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "dl1"), new Claim("dealerCode", "VNN054")], "test"))
                }
            }
        };

        var saveRes = await ctrl.Save(new MstParamSaveRqDto
        {
            Lst_Mst_Param = [new MstParamDto { ParamCode = "SCOPE_SAVE", ParamType = "CFG", DealerCode = "HTC", ParamValue = "123" }]
        });
        Assert.IsType<OkObjectResult>(saveRes);
        var saved = await env.Db.MstParams.AsNoTracking().FirstOrDefaultAsync(x => x.ParamCode == "SCOPE_SAVE");
        Assert.NotNull(saved);
        Assert.Equal("VNN054", saved!.DealerCode);

        var impCtrlRes = await ctrl.Import([new MstParamDto { ParamCode = "SCOPE_IMP", ParamType = "CFG", DealerCode = "HTC", ParamValue = "456" }]);
        Assert.IsType<OkObjectResult>(impCtrlRes);
        var imported = await env.Db.MstParams.AsNoTracking().FirstOrDefaultAsync(x => x.ParamCode == "SCOPE_IMP");
        Assert.NotNull(imported);
        Assert.Equal("VNN054", imported!.DealerCode);
    }
}
