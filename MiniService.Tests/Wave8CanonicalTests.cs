using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>
/// Unit tests Wave 8: 8 controllers mới
/// (MstDealerTarget, MstDealerTargetType, MstDeliveryLocation, MstDistrict,
///  MstParam, MstPlateColor, MstProvince, MstStaff) — dương + âm + anti-wipe + LIKE/==.
/// </summary>
public class Wave8CanonicalTests
{
    private sealed record TestEnv(
        AppDbContext Db,
        SqliteConnection Cn,
        MstDealerTargetTypeService TargetTypeSvc,
        MstDealerTargetService TargetSvc,
        MstDeliveryLocationService LocSvc,
        MstDistrictService DistrictSvc,
        MstParamService ParamSvc,
        MstPlateColorService PlateSvc,
        MstProvinceService ProvinceSvc,
        MstStaffService StaffSvc) : IDisposable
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
            new MstDealerTargetTypeService(db),
            new MstDealerTargetService(db),
            new MstDeliveryLocationService(db),
            new MstDistrictService(db),
            new MstParamService(db),
            new MstPlateColorService(db),
            new MstProvinceService(db),
            new MstStaffService(db));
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
    public async Task MstDealerTargetType_Active_Search_And_AntiWipe()
    {
        using var env = CreateEnv();

        var active = await env.TargetTypeSvc.GetAllActiveAsync();
        Assert.True(active.ItemCount >= 3);

        // Negative
        Assert.Equal("ErrHTC.Mst_DealerTargetType_Get",
            (await env.TargetTypeSvc.GetByCodeAsync("")).ErrorCode);
        Assert.Equal("ErrHTC.Mst_DealerTargetType_CheckDB_TargetTypeCodeNotFound",
            (await env.TargetTypeSvc.GetByCodeAsync("NO_EXIST")).ErrorCode);
        Assert.Equal("ErrHTC.Mst_DealerTargetType_Get",
            (await env.TargetTypeSvc.SaveAsync(new MstDealerTargetTypeDto { TargetTypeCode = "NEW_TYPE", TargetTypeName = "" }, "tester")).ErrorCode);

        // Positive + anti-wipe Remark
        var crt = await env.TargetTypeSvc.SaveAsync(new MstDealerTargetTypeDto
        {
            TargetTypeCode = "WARR_CNT",
            Idx = 4,
            TargetTypeName = "Số phiếu bảo hành",
            Remark = "Ghi chú W8"
        }, "tester");
        Assert.True(crt.Ok);

        var upd = await env.TargetTypeSvc.SaveAsync(new MstDealerTargetTypeDto
        {
            TargetTypeCode = "WARR_CNT",
            TargetTypeName = "Số phiếu bảo hành v2",
            Remark = null
        }, "tester");
        Assert.True(upd.Ok);
        Assert.Equal("Ghi chú W8", Prop<string>(upd.Data!, "remark"));
    }

    [Fact]
    public async Task MstDealerTarget_Guards_SaveHQ_GetByYear_Delete_And_Import()
    {
        using var env = CreateEnv();

        // Negative guards
        Assert.Equal("ErrCarSv.MstDealerTarget_GetByTargetYearHQ_TargetYearEmpty",
            (await env.TargetSvc.GetByTargetYearHQAsync("")).ErrorCode);
        Assert.Equal("ErrCarSv.MstDealerTarget_SaveHQ_InvalidInput",
            (await env.TargetSvc.SaveHQAsync(null, "htc")).ErrorCode);
        Assert.Equal("ErrCarSv.MstDealerTarget_SaveHQ_TargetYearIsEmpty",
            (await env.TargetSvc.SaveHQAsync(new MstDealerTargetSaveRqDto { Mst_DealerTarget = new MstDealerTargetHeaderDto { TargetYear = "" } }, "htc")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_DealerTarget_Save_InvalidTargetYear",
            (await env.TargetSvc.SaveHQAsync(new MstDealerTargetSaveRqDto { Mst_DealerTarget = new MstDealerTargetHeaderDto { TargetYear = "1800" } }, "htc")).ErrorCode);
        Assert.Equal("ErrCarSv.MstDealerTarget_SaveHQ_LstMstDealerTargetDetailIsEmpty",
            (await env.TargetSvc.SaveHQAsync(new MstDealerTargetSaveRqDto { Mst_DealerTarget = new MstDealerTargetHeaderDto { TargetYear = "2026" }, Lst_Mst_DealerTargetDetail = [] }, "htc")).ErrorCode);
        Assert.Equal("ErrCarSv.MstDealerTarget_Import_DealerCodeNotFound",
            (await env.TargetSvc.SaveHQAsync(new MstDealerTargetSaveRqDto
            {
                Mst_DealerTarget = new MstDealerTargetHeaderDto { TargetYear = "2026" },
                Lst_Mst_DealerTargetDetail = [new MstDealerTargetDetailDto { DealerCode = "UNKNOWN", TargetMonth = "2026-03-01", TargetTypeCode = "RO_COUNT", TargetValue = 10 }]
            }, "htc")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_DealerTarget_Save_Detail_TargetMonthNotMatch",
            (await env.TargetSvc.SaveHQAsync(new MstDealerTargetSaveRqDto
            {
                Mst_DealerTarget = new MstDealerTargetHeaderDto { TargetYear = "2026" },
                Lst_Mst_DealerTargetDetail = [new MstDealerTargetDetailDto { DealerCode = "VNN054", TargetMonth = "2025-03-01", TargetTypeCode = "RO_COUNT", TargetValue = 10 }]
            }, "htc")).ErrorCode);
        Assert.Equal("ErrCarSv.MstDealerTarget_SaveHQ_InvalidTargetValue",
            (await env.TargetSvc.SaveHQAsync(new MstDealerTargetSaveRqDto
            {
                Mst_DealerTarget = new MstDealerTargetHeaderDto { TargetYear = "2026" },
                Lst_Mst_DealerTargetDetail = [new MstDealerTargetDetailDto { DealerCode = "VNN054", TargetMonth = "2026-03-01", TargetTypeCode = "RO_COUNT", TargetValue = -5 }]
            }, "htc")).ErrorCode);

        // Positive SaveHQ + GetByTargetYearHQ
        var save = await env.TargetSvc.SaveHQAsync(new MstDealerTargetSaveRqDto
        {
            Mst_DealerTarget = new MstDealerTargetHeaderDto { TargetYear = "2027" },
            Lst_Mst_DealerTargetDetail =
            [
                new MstDealerTargetDetailDto { DealerCode = "VNN054", TargetMonth = "2027-04-01", TargetTypeCode = "RO_COUNT", TargetValue = 1500 }
            ]
        }, "htc");
        Assert.True(save.Ok);

        var srch = await env.TargetSvc.SearchHQAsync("2027", 0, 10);
        Assert.Equal(1, srch.ItemCount);

        var byYr = await env.TargetSvc.GetByTargetYearHQAsync("2027");
        Assert.True(byYr.Ok);
        var details = Prop<JsonElement[]>(byYr.Data!, "lst_Mst_DealerTargetDetail");
        Assert.Single(details);
        Assert.Equal(1500L, details[0].GetProperty("targetValue").GetInt64());

        // Import duplicate guard
        Assert.Equal("ErrCarSv.MstDealerTarget_Import_DuplicateData",
            (await env.TargetSvc.ImportAsync(
            [
                new MstDealerTargetDetailDto { DealerCode = "VNN054", TargetMonth = "2027-05-01", TargetTypeCode = "RO_COUNT", TargetValue = 100 },
                new MstDealerTargetDetailDto { DealerCode = "VNN054", TargetMonth = "2027-05-01", TargetTypeCode = "RO_COUNT", TargetValue = 200 }
            ], "htc")).ErrorCode);

        // DeleteDetail negative + positive
        Assert.Equal("ErrCarSv.MstDealerTarget_DeleteDetail_TargetYearIsEmpty",
            (await env.TargetSvc.DeleteDetailAsync("", "VNN054", "2027-04-01")).ErrorCode);
        var del = await env.TargetSvc.DeleteDetailAsync("2027", "VNN054", "2027-04-01");
        Assert.True(del.Ok);

        var tpl = await env.TargetSvc.ExportTemplateCsvAsync();
        Assert.Contains("RO_COUNT", tpl);
    }

    [Fact]
    public async Task MstDeliveryLocation_CRUD_AntiWipe_Import_And_Operators()
    {
        using var env = CreateEnv();

        // Negative
        Assert.Equal("ErrCarSv.Mst_DeliveryLocation_Check_InvalidDeliveryLocationCode",
            (await env.LocSvc.CreateAsync(new MstDeliveryLocationDto { DeliveryLocationCode = "BAD CODE!", DealerCode = "VNN054", DeliveryLocationName = "X" }, "tester")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_DeliveryLocation_Create_DeliveryLocationCodeExist",
            (await env.LocSvc.CreateAsync(new MstDeliveryLocationDto { DeliveryLocationCode = "DL_VNN054_01", DealerCode = "VNN054", DeliveryLocationName = "Trùng" }, "tester")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_DeliveryLocation_CheckDB_DeliveryLocationNotFound",
            (await env.LocSvc.DeleteAsync("NO_LOC", "VNN054")).ErrorCode);

        // Positive Create + Partial Update anti-wipe (FlagActive preserved when null)
        var crt = await env.LocSvc.CreateAsync(new MstDeliveryLocationDto
        {
            DeliveryLocationCode = "DL_W8_01",
            DealerCode = "VNN054",
            DeliveryLocationName = "Kho Wave 8"
        }, "tester");
        Assert.True(crt.Ok);
        Assert.Equal("Hyundai Giải Phóng", Prop<string>(crt.Data!, "dealerName"));

        var upd = await env.LocSvc.UpdateAsync(new MstDeliveryLocationDto
        {
            DeliveryLocationCode = "DL_W8_01",
            DealerCode = "VNN054",
            DeliveryLocationName = "Kho Wave 8 Cập nhật",
            FlagActive = null
        }, "DeliveryLocationName", "tester");
        Assert.True(upd.Ok);
        Assert.Equal("1", Prop<string>(upd.Data!, "flagActive"));

        // SearchHQ: exact on Code, LIKE on Name; SearchDL: LIKE on Code
        Assert.Equal(0, (await env.LocSvc.SearchHQAsync("W8_01", null, null, null, 0, 10)).ItemCount);
        Assert.Equal(1, (await env.LocSvc.SearchHQAsync("DL_W8_01", null, "Cập nhật", null, 0, 10)).ItemCount);
        Assert.Equal(1, (await env.LocSvc.SearchDLAsync("W8_01", "VNN054", null, null, 0, 10)).ItemCount);

        // Import duplicate & unknown dealer
        Assert.Equal("ErrCarSv.Mst_DeliveryLocation_Import_DealerCodeNotExist",
            (await env.LocSvc.ImportExcelAsync([new MstDeliveryLocationDto { DeliveryLocationCode = "LOC99", DealerCode = "NOPE", DeliveryLocationName = "Test" }], "tester")).ErrorCode);

        var del = await env.LocSvc.DeleteAsync("DL_W8_01", "VNN054");
        Assert.True(del.Ok);
    }

    [Fact]
    public async Task MstProvince_And_MstDistrict_CanonicalOperators_And_Save()
    {
        using var env = CreateEnv();

        // MstProvince: ProvinceCode ==, ProvinceName LIKE, AreaCode ==
        Assert.Equal(1, (await env.ProvinceSvc.SearchAsync("01", "Hà Nội", "1", null, null, "MB", 0, 10)).ItemCount);
        Assert.Equal(0, (await env.ProvinceSvc.SearchAsync("0", null, null, null, null, null, 0, 10)).ItemCount);

        var saveProv = await env.ProvinceSvc.SaveAsync(new MstProvinceDto { ProvinceCode = "31", AreaCode = "MB", ProvinceName = "Thành phố Hải Phòng" }, "tester");
        Assert.True(saveProv.Ok);
        // Anti-wipe AreaCode
        var updProv = await env.ProvinceSvc.SaveAsync(new MstProvinceDto { ProvinceCode = "31", AreaCode = null, ProvinceName = "TP Hải Phòng" }, "tester");
        Assert.True(updProv.Ok);
        Assert.Equal("MB", Prop<string>(updProv.Data!, "areaCode"));

        // MstDistrict: ProvinceCode ==, DistrictCode LIKE, DistrictName ==
        Assert.Equal(1, (await env.DistrictSvc.SearchAsync("01", "02", "Huyện Thanh Trì", "1", null, null, 0, 10)).ItemCount);
        Assert.Equal(0, (await env.DistrictSvc.SearchAsync("01", null, "Thanh Trì", "1", null, null, 0, 10)).ItemCount);
        Assert.True((await env.DistrictSvc.GetByProvinceCodeAsync("01")).ItemCount >= 2);
    }

    [Fact]
    public async Task MstParam_SearchHQ_SearchDL_Save_AntiWipe_And_Import()
    {
        using var env = CreateEnv();

        Assert.Equal("ErrCarSv.Mst_Param_InvalidInput",
            (await env.ParamSvc.SaveAsync(null, "tester")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_Param_InvalidListInput",
            (await env.ParamSvc.SaveAsync(new MstParamSaveRqDto { Lst_Mst_Param = [] }, "tester")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_Param_Import_InvalidDuplicateParamCode",
            (await env.ParamSvc.ImportAsync(
            [
                new MstParamDto { ParamCode = "DUP", ParamType = "SYS", ParamValue = "1" },
                new MstParamDto { ParamCode = "DUP", ParamType = "SYS", ParamValue = "2" }
            ], "tester")).ErrorCode);

        var save = await env.ParamSvc.SaveAsync(new MstParamSaveRqDto
        {
            Lst_Mst_Param = [new MstParamDto { DealerCode = "VNN054", ParamType = "PRINT", ParamCode = "PAPER_SIZE", ParamValue = "A4" }]
        }, "tester");
        Assert.True(save.Ok);

        // Anti-wipe ParamValue when null
        var antiWipe = await env.ParamSvc.SaveAsync(new MstParamSaveRqDto
        {
            Lst_Mst_Param = [new MstParamDto { DealerCode = "VNN054", ParamType = "PRINT", ParamCode = "PAPER_SIZE", ParamValue = null }]
        }, "tester");
        Assert.True(antiWipe.Ok);

        var srch = await env.ParamSvc.SearchDLAsync("PAPER_SIZE", "PRINT", "VNN054", null, 0, 10);
        Assert.Equal(1, srch.ItemCount);
        Assert.Equal("A4", Prop<string>(srch.Items[0], "paramValue"));
    }

    [Fact]
    public async Task MstPlateColor_And_MstStaff_And_IdempotentSeed()
    {
        using var env = CreateEnv();

        Assert.True((await env.PlateSvc.GetAllActiveAsync()).ItemCount >= 3);
        Assert.Equal("ErrCarSv.Mst_PlateColor_Get",
            (await env.PlateSvc.SaveAsync(new MstPlateColorDto { PlateColorCode = "" })).ErrorCode);

        var saveColor = await env.PlateSvc.SaveAsync(new MstPlateColorDto { PlateColorCode = "RED", PlateColorName = "Biển đỏ", ColorHexCode = "#DC2626" });
        Assert.True(saveColor.Ok);

        Assert.True((await env.StaffSvc.GetAllActiveAsync()).ItemCount >= 3);
        Assert.Equal("ErrCarSv.Mst_Staff_StaffCode_NotFound",
            (await env.StaffSvc.GetByCodeAsync("NO_STAFF")).ErrorCode);
        var staffSrch = await env.StaffSvc.SearchAsync("NV00", null, "1", 0, 10);
        Assert.True(staffSrch.ItemCount >= 3);

        // Idempotent re-seed (Bẫy #28)
        await Seeder.SeedAsync(env.Db);
        Assert.True(await env.Db.MstProvinces.CountAsync() >= 3);
    }
}
