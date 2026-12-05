using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>
/// Unit tests Wave 6: 8 controllers mới
/// (BtlBulletinDealer, CarWarrantyInformation, DealerHistoryShareMng, DlrPDIRequest,
///  MstBOM, MstCalendar, MstCompartment, ROSearchInfo).
/// </summary>
public class Wave6CanonicalTests
{
    private sealed record TestEnv(
        AppDbContext Db,
        SqliteConnection Cn,
        BtlBulletinDealerService BtlDealerSvc,
        CarWarrantyInformationService WarrantyInfoSvc,
        DealerHistoryShareMngService HistoryShareSvc,
        DlrPDIRequestService PdiSvc,
        MstBOMService BomSvc,
        MstCalendarService CalendarSvc,
        MstCompartmentService CompartmentSvc,
        ROSearchInfoService RoSearchSvc) : IDisposable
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
            new BtlBulletinDealerService(db),
            new CarWarrantyInformationService(db),
            new DealerHistoryShareMngService(db),
            new DlrPDIRequestService(db),
            new MstBOMService(db),
            new MstCalendarService(db),
            new MstCompartmentService(db),
            new ROSearchInfoService(db));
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
    public async Task BtlBulletinDealer_PositiveAndNegative_And_ExcludeClaimedRO()
    {
        using var env = CreateEnv();

        // Negative: VIN trống
        var badDl = await env.BtlDealerSvc.SearchDLAsync("VNN054", "", 0, 10);
        Assert.False(badDl.Ok);
        Assert.Equal("ErrCarSv.Btl_Bulletin_Dealer_SearchDL_InvalidBulletinNoNullOrEmpty", badDl.ErrorCode);

        var badWh = await env.BtlDealerSvc.SearchWHDLAsync("VNN054", null, 0, 10);
        Assert.False(badWh.Ok);
        Assert.Equal("ErrCarSv.Btl_Bulletin_Dealer_SearchWHDL_InvalidBulletinNoNullOrEmpty", badWh.ErrorCode);

        var badAtt0 = await env.BtlDealerSvc.GetFileAttachmentDLAsync(0);
        Assert.False(badAtt0.Ok);
        Assert.Equal("ErrCarSv.BtlBulletin_GetFileAttachmentDL_BulletinIDEmpty", badAtt0.ErrorCode);

        var badAtt404 = await env.BtlDealerSvc.GetFileAttachmentDLAsync(999999);
        Assert.False(badAtt404.Ok);
        Assert.Equal("ErrCarSv.BtlBulletin_GetFileAttachmentDL_BulletinIDNotFound", badAtt404.ErrorCode);

        var badForRoVin = await env.BtlDealerSvc.GetForROAsync("", null, null, "VNN054");
        Assert.False(badForRoVin.Ok);
        Assert.Equal("ErrCarSv.BtlBulletinDealerGetForRO_VINEmpty", badForRoVin.ErrorCode);

        var badForRoId = await env.BtlDealerSvc.GetForROAsync("RLHXXAC0000000001", "999999", null, "VNN054");
        Assert.False(badForRoId.Ok);
        Assert.Equal("ErrCarSv.BtlBulletinDealerGetForRO_ROIDNotFound", badForRoId.ErrorCode);

        // Positive: SearchDL, ActiveByVIN, GetForRO, Attachment
        var okDl = await env.BtlDealerSvc.SearchDLAsync("VNN054", "RLHXXAC0000000001", 0, 10);
        Assert.True(okDl.Ok);
        Assert.True(okDl.Data!.ItemCount >= 1);

        var actDtls = await env.BtlDealerSvc.GetAllActiveByVINMapStatusPAsync("RLHXXAC0000000001");
        Assert.True(actDtls.ItemCount >= 1);

        var ro = await env.Db.ROs.AsNoTracking().FirstAsync();
        var forRo = await env.BtlDealerSvc.GetForROAsync("RLHXXAC0000000001", ro.Id.ToString(), "0", "VNN054");
        Assert.True(forRo.Ok);
        var listBefore = Prop<List<JsonElement>>(forRo.Data!, "lst_Btl_Bulletin");
        Assert.NotEmpty(listBefore);

        var btlId = Prop<int>(okDl.Data!.Items[0], "bulletinID");
        var att = await env.BtlDealerSvc.GetFileAttachmentDLAsync(btlId);
        Assert.True(att.Ok);

        // Nếu VIN đã có BCBH ở trạng thái SENT gắn BulletinID này thì GetForRO phải loại ra
        var rpt = new SerROWarrantyReport
        {
            ROWNo = "BCBH-TEST-BTL", DealerCode = "VNN054", ROId = ro.Id + 500, RONo = "RO-BTL-500",
            FrameNo = "RLHXXAC0000000001", WarrantyStatus = "SENT", CusRequest = "Test", CarStatus = "Test",
            ServiceItems = [new SerROWarrantyReportServiceItem { ROId = ro.Id + 500, SerId = "SCBH01", SerCode = "SCBH01", BulletinID = btlId.ToString() }]
        };
        env.Db.SerROWarrantyReports.Add(rpt);
        await env.Db.SaveChangesAsync();

        var forRoAfter = await env.BtlDealerSvc.GetForROAsync("RLHXXAC0000000001", null, "0", "VNN054");
        Assert.True(forRoAfter.Ok);
        var listAfter = Prop<List<JsonElement>>(forRoAfter.Data!, "lst_Btl_Bulletin");
        Assert.DoesNotContain(listAfter, x => x.GetProperty("bulletinID").GetInt32() == btlId);
    }

    [Fact]
    public async Task CarWarrantyInformation_ReturnsCarInfoAndRenewalDetails()
    {
        using var env = CreateEnv();

        var res = await env.WarrantyInfoSvc.GetByPlateNoVINAsync(null, "30A-123.45", null, isWh: false);
        Assert.True(res.Ok);
        var infos = Prop<List<JsonElement>>(res.Data!, "lst_Car_Warranty_Information");
        var dtls = Prop<List<JsonElement>>(res.Data!, "lst_Car_Warranty_InformationDtl");
        Assert.Single(infos);
        Assert.Equal("RLHXXAC001", infos[0].GetProperty("vin").GetString());
        Assert.NotEmpty(dtls);
        Assert.Equal("EXT2Y", dtls[0].GetProperty("wrtReneCateCode").GetString());

        var resWh = await env.WarrantyInfoSvc.GetByPlateNoVINAsync(null, null, "RLHXXTC002", isWh: true);
        Assert.True(resWh.Ok);
        var infosWh = Prop<List<JsonElement>>(resWh.Data!, "lst_Car_Warranty_Information");
        Assert.Single(infosWh);
        Assert.True(infosWh[0].GetProperty("isWh").GetBoolean());
    }

    [Fact]
    public async Task DealerHistoryShareMng_GuardsAndCrossDealerHistoryAndClaims()
    {
        using var env = CreateEnv();

        // Negative: < 4 ký tự
        var bad = await env.HistoryShareSvc.SearchAsync("30A", null, 0, 10, "DL");
        Assert.False(bad.Ok);
        Assert.Equal("ErrCarSv.DealerHistoryShareMng_SearchDL_InvalidInput", bad.ErrorCode);

        var badExp = await env.HistoryShareSvc.BuildExportCsvAsync("12", "", null, "HQ");
        Assert.False(badExp.Ok);
        Assert.Equal("ErrCarSv.DealerHistoryShareMng_ExporExcelHQ_InvalidInput", badExp.ErrorCode);

        // Chuyển ROSEED-001 sang Finished để xuất hiện trong lịch sử chia sẻ
        var ro = await env.Db.ROs.FirstAsync();
        ro.Status = ROStatus.Finished;
        ro.FinishedAt = DateTime.Now;
        await env.Db.SaveChangesAsync();

        var ok = await env.HistoryShareSvc.SearchAsync("30A-123", null, 0, 10, "DL");
        Assert.True(ok.Ok);
        Assert.Single(ok.Data!.Items);
        Assert.Equal("1", Prop<string>(ok.Data.Items[0], "flagClaim"));

        var claims = await env.HistoryShareSvc.GetListClaimByPlateNoHQAsync("30A-123.45");
        Assert.True(claims.Ok);
        var claimList = Prop<List<JsonElement>>(claims.Data!, "lst_Claim_ByPlateNo");
        Assert.Single(claimList);
        Assert.Equal("KN-2026-0001", claimList[0].GetProperty("claimNo").GetString());

        var csv = await env.HistoryShareSvc.BuildExportCsvAsync("30A-123", null, "0", "DL");
        Assert.True(csv.Ok);
        Assert.Contains("ROSEED-001", csv.Data!);
    }

    [Fact]
    public async Task DlrPDIRequest_Search_Detail_SyncRO_And_Guards()
    {
        using var env = CreateEnv();

        // Search DL/HQ
        var sDl = await env.PdiSvc.SearchAsync("VNN054", null, null, null, null, null, "A", isHq: false, isWh: false, 0, 10);
        Assert.True(sDl.ItemCount >= 1);

        // Negative: dealer khác không thấy yêu cầu PDI của VNN054
        var wrongDealer = await env.PdiSvc.GetROForCreateDLAsync("PDI-VNN054-261201", "RLHXXPDI202600001", "VNN999");
        Assert.False(wrongDealer.Ok);
        Assert.Equal("ErrCarSv.DlrPDIRequest_GetROForCreateDL_DlrPDIReqNoNotFound", wrongDealer.ErrorCode);

        // Negative: thiếu input / sai VIN
        Assert.Equal("ErrCarSv.DlrPDIRequest_GetROForCreateDL_DlrPDIReqNoEmpty", (await env.PdiSvc.GetROForCreateDLAsync("", "VIN", "VNN054")).ErrorCode);
        Assert.Equal("ErrCarSv.DlrPDIRequest_GetROForCreateDL_VINEmpty", (await env.PdiSvc.GetROForCreateDLAsync("PDI-VNN054-261201", "", "VNN054")).ErrorCode);
        Assert.Equal("ErrCarSv.DlrPDIRequest_GetROForCreateDL_DlrPDIReqNoAndVINNotFound", (await env.PdiSvc.GetROForCreateDLAsync("PDI-VNN054-261201", "VIN-KHONG-CO", "VNN054")).ErrorCode);

        // Positive: Sync Customer/Car và trả Ser_RO prefill
        var sync = await env.PdiSvc.GetROForCreateDLAsync("PDI-VNN054-261201", "RLHXXPDI202600001", "VNN054");
        Assert.True(sync.Ok);
        var serRo = Prop<JsonElement>(sync.Data!, "ser_RO");
        Assert.Equal("PDI giao xe + Có lắp phụ kiện", serRo.GetProperty("cusRequest").GetString());
        Assert.True(serRo.GetProperty("cusID").GetInt32() > 0);
        Assert.True(serRo.GetProperty("carID").GetInt32() > 0);
        Assert.True(await env.Db.Cars.AnyAsync(c => c.Vin == "RLHXXPDI202600001"));

        // Negative: Nếu dòng PDI đã có RONo -> chặn tạo trùng
        var dtl = await env.Db.DlrPDIRequestDtls.FirstAsync(d => d.VIN == "RLHXXPDI202600001");
        dtl.RONo = "RO-PDI-001";
        await env.Db.SaveChangesAsync();
        var existRo = await env.PdiSvc.GetROForCreateDLAsync("PDI-VNN054-261201", "RLHXXPDI202600001", "VNN054");
        Assert.False(existRo.Ok);
        Assert.Equal("ErrCarSv.DlrPDIRequest_GetROForCreateDL_DlrPDIReqNoAndVINExistRONO", existRo.ErrorCode);
    }

    [Fact]
    public async Task MstBOM_CRUD_PartialPutAntiWipe_Import_And_Guards()
    {
        using var env = CreateEnv();

        // Negative Create guards
        Assert.Equal("ErrCarSv.Mst_BOM_Create_InvalidInput", (await env.BomSvc.CreateAsync(null, "tester")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_BOM_Create_BOMCodeExist", (await env.BomSvc.CreateAsync(new MstBomRqDto
        {
            Mst_BOM = new MstBomHeaderDto { BOMCode = "BOM-BD20K", BOMDesc = "Dup" },
            Lst_Mst_BOMDtl = [new MstBomDtlDto { PartCode = "PT001", PartName = "Dau", Unit = "binh", QtyMin = 1 }]
        }, "tester")).ErrorCode);

        // Positive Create
        var crt = await env.BomSvc.CreateAsync(new MstBomRqDto
        {
            Mst_BOM = new MstBomHeaderDto { BOMCode = "BOM-W6-01", BOMDesc = "BOM Wave 6 test", Remark = "Ghi chú ban đầu" },
            Lst_Mst_BOMDtl = [new MstBomDtlDto { PartCode = "PT001", PartName = "Dầu 5W-30", Unit = "bình", QtyMin = 2 }]
        }, "tester");
        Assert.True(crt.Ok);

        // Partial PUT anti-wipe: Lst_Mst_BOMDtl == null không xóa chi tiết
        var updPartial = await env.BomSvc.UpdateAsync(new MstBomRqDto
        {
            Mst_BOM = new MstBomHeaderDto { BOMCode = "BOM-W6-01", BOMDesc = "BOM Wave 6 đã sửa" },
            Lst_Mst_BOMDtl = null
        }, "tester");
        Assert.True(updPartial.Ok);
        var dtlsAfterPartial = Prop<List<JsonElement>>(updPartial.Data!, "lst_Mst_BOMDtl");
        Assert.Single(dtlsAfterPartial);

        // Import validation negative
        Assert.Equal("ErrCarSv.Mst_BOM_Import_InvalidExcelFileEmpty", env.BomSvc.ValidateImport([]).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_BOM_Import_InvalidQtyMin", env.BomSvc.ValidateImport([new MstBomDtlDto { PartCode = "P1", PartName = "N1", Unit = "cái", QtyMin = 0 }]).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_BOM_Import_InvalidDuplicate", env.BomSvc.ValidateImport([
            new MstBomDtlDto { PartCode = "P1", PartName = "N1", Unit = "cái", QtyMin = 1 },
            new MstBomDtlDto { PartCode = "P1", PartName = "N1", Unit = "cái", QtyMin = 2 }
        ]).ErrorCode);

        // Delete
        var del = await env.BomSvc.DeleteAsync("BOM-W6-01");
        Assert.True(del.Ok);
        Assert.False((await env.BomSvc.GetByBOMCodeAsync("BOM-W6-01")).Ok);
    }

    [Fact]
    public async Task MstCalendar_ResetYear_UpdateStatus_And_Guards()
    {
        using var env = CreateEnv();

        // Negative guards
        Assert.Equal("ErrCarSv.MstCalendar_ResetYear_InvalidInput", (await env.CalendarSvc.ResetYearAsync(null, "tester")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_Calendar_ResetYear_InvalidYear", (await env.CalendarSvc.ResetYearAsync(new MstCalendarResetYearRqDto { CalendarType = "WARRANTY", Year = "1800" }, "tester")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_Calendar_UpdateStatusValue_InvalidDate", (await env.CalendarSvc.UpdateStatusValueAsync("WARRANTY", "not-a-date", "0", "tester")).ErrorCode);

        // Positive ResetYear 2026 (365 ngày)
        var rst = await env.CalendarSvc.ResetYearAsync(new MstCalendarResetYearRqDto
        {
            CalendarType = "WARRANTY",
            Year = "2026",
            StatusValue_Monday = "1", StatusValue_Tuesday = "1", StatusValue_Wednesday = "1",
            StatusValue_Thursday = "1", StatusValue_Friday = "1", StatusValue_Saturday = "1",
            StatusValue_Sunday = "0"
        }, "tester");
        Assert.True(rst.Ok);
        Assert.Equal(365, Prop<int>(rst.Data!, "daysCreated"));

        // UpdateStatusValue ngày 2026-01-01 -> "0"
        var upd = await env.CalendarSvc.UpdateStatusValueAsync("WARRANTY", "2026-01-01", "0", "tester");
        Assert.True(upd.Ok);
        Assert.Equal("0", Prop<string>(upd.Data!, "statusValue"));
    }

    [Fact]
    public async Task MstCompartment_And_ROSearchInfo_PositiveAndNegative()
    {
        using var env = CreateEnv();

        // MstCompartment
        var compSearch = await env.CompartmentSvc.SearchAsync("đồng sơn", "1", 0, 10);
        Assert.Equal(1, compSearch.ItemCount);

        var compGet = await env.CompartmentSvc.GetByCompartmentCodeAsync("KH-BD");
        Assert.True(compGet.Ok);
        Assert.Equal("KH-BD", Prop<string>(compGet.Data!, "compartmentCode"));

        var compMissing = await env.CompartmentSvc.GetByCompartmentCodeAsync("NOT-EXIST");
        Assert.False(compMissing.Ok);
        Assert.Equal("ErrCarSv.Mst_Compartment_Get", compMissing.ErrorCode);

        // ROSearchInfo
        var roInga = await env.RoSearchSvc.SearchAsync("VNN054", null, null, null, null, null,
            "0", "1", "0", "0", "0", "0", "0", "0", isWh: false, 0, 10);
        Assert.True(roInga.ItemCount >= 1);
        Assert.Equal("ROSEED-001", Prop<string>(roInga.Items[0], "roNo"));

        var roFns = await env.RoSearchSvc.SearchAsync("VNN054", null, null, null, null, null,
            "0", "0", "0", "0", "0", "1", "0", "0", isWh: true, 0, 10);
        Assert.Equal(0, roFns.ItemCount);
    }

    [Fact]
    public async Task AuditW5_All6Fixes_Verified()
    {
        using var env = CreateEnv();

        // 1. SerROWarrantyReportNPP: LIKE trên FrameNo / PlateNo
        var nppSvc = new SerROWarrantyReportNPPService(env.Db);
        var ro = await env.Db.ROs.AsNoTracking().FirstAsync();
        env.Db.SerROWarrantyReports.Add(new SerROWarrantyReport
        {
            ROWNo = "WR-AUDIT-W5", DealerCode = "VNN054", ROId = ro.Id + 900, RONo = "RO-A5",
            FrameNo = "RLHAUDITW50000123", PlateNo = "30K-888.99", WarrantyStatus = "SENT",
            CusRequest = "Audit W5", CarStatus = "OK", CreatedDate = DateTime.Now
        });
        await env.Db.SaveChangesAsync();
        var nppLike = await nppSvc.SearchHQAsync(null, null, null, "AUDITW5", "888.99", null, null, null, null, null, null, null, null, 0, 10);
        Assert.Equal(1, nppLike.ItemCount);

        // 2. SerCampaign: LIKE CamNo, mã lỗi Get/Update/Delete, ExportDL lọc IsActive="1"
        var camSvc = new SerCampaignService(env.Db);
        Assert.Equal("ErrCarSv.Ser_Campaign_Get_HQ", (await camSvc.GetByCamIDAsync(999999)).ErrorCode);
        Assert.Equal("ErrCarSv.Ser_Campaign_Update", (await camSvc.UpdateAsync(new SerCampaignRqDto { Ser_Campaign = new SerCampaignHeaderDto { CamID = 999999 } }, "t")).ErrorCode);
        Assert.Equal("ErrCarSv.SerCampaign_Delete_CamIDEmpty", (await camSvc.DeleteAsync(0)).ErrorCode);
        Assert.Equal("ErrCarSv.Ser_Campaign_Delete", (await camSvc.DeleteAsync(999999)).ErrorCode);

        var camInactive = await camSvc.CreateAsync(new SerCampaignRqDto
        {
            Ser_Campaign = new SerCampaignHeaderDto
            {
                CamNo = "CAM-W5-OFF", CamName = "Chiến dịch ngừng", IsActive = "0",
                StartDate = DateTime.Today, FinishedDate = DateTime.Today.AddDays(5)
            }
        }, "t");
        Assert.True(camInactive.Ok);
        var camLike = await camSvc.SearchAsync("W5-OFF", null, null, null, 0, 10);
        Assert.Equal(1, camLike.ItemCount);
        var camCtrl = new MiniService.Controllers.SerCampaignApiController(camSvc);
        var expDl = await camCtrl.ExportDL(null, null, null) as Microsoft.AspNetCore.Mvc.FileContentResult;
        Assert.NotNull(expDl);
        var dlCsvText = System.Text.Encoding.UTF8.GetString(expDl!.FileContents);
        Assert.DoesNotContain("CAM-W5-OFF", dlCsvText);

        // 3. SerMstService: LIKE SerCode + CommonDL không bắt buộc Cost (mặc định 0)
        var srvSvc = new SerMstServiceService(env.Db);
        var crtCommon = await srvSvc.CreateAsync(new SerMstServiceDto
        {
            SerCode = "CV-COMMON-W5", SerName = "Công việc chung W5", ROType = "SCC",
            StdManHour = 1m, Cost = null, Price = 300000m, VAT = 10m
        }, "t", isCommonDl: true);
        Assert.True(crtCommon.Ok);
        Assert.Equal(0m, Prop<decimal>(crtCommon.Data!, "cost"));
        var srvLike = await srvSvc.SearchAsync("COMMON-W5", null, null, null, null, null, 0, 10);
        Assert.Equal(1, srvLike.ItemCount);

        // 4. SerMstSupplier: LIKE SupplierCode & lọc Address
        var supSvc = new SerMstSupplierService(env.Db);
        var supLike = await supSvc.SearchAsync("TS", null, null, null, 0, 10, address: "Hưng Yên");
        Assert.Equal(1, supLike.ItemCount);

        // 5. BtlBulletin: Blt_BulletinNo_Exist, HQ attachment NotFound, ImportExVINHQ codes, LIKE
        var btlSvc = new BtlBulletinService(env.Db);
        var dupBtl = await btlSvc.CreateHQAsync(new BtlBulletinRqDto
        {
            Btl_Bulletin = new BtlBulletinHeaderDto { BulletinNo = "BTL-2026-001", BulletinNoHMC = "HMC-X", DateExpired = DateTime.Today.AddDays(10), FileNameAttachment = "x.pdf" },
            Lst_Btl_Bulletin_VIN = [new BtlBulletinVinDto { VinNo = "RLHXXAC0000000088" }],
            Lst_Btl_BulletinDtl = [new BtlBulletinDtlDto { SerCode = "SC1" }]
        }, "htc");
        Assert.Equal("ErrCarSv.Blt_BulletinNo_Exist", dupBtl.ErrorCode);
        Assert.Equal("ErrCarSv.BtlBulletin_GetFileAttachmentHQ_BulletinIDNotFound", (await btlSvc.GetFileAttachmentAsync(0, true)).ErrorCode);
        Assert.Equal("ErrCarSv.BtlBulletin_ImportExVINHQ_InvalidVinNoNullOrEmpty", btlSvc.ValidateImportVin([new BtlBulletinVinDto { VinNo = "" }]).ErrorCode);
        Assert.Equal("ErrCarSv.BtlBulletin_ImportExVINHQ_InvalidVinNoDuplicate", btlSvc.ValidateImportVin([
            new BtlBulletinVinDto { VinNo = "RLHXXAC0000000077" },
            new BtlBulletinVinDto { VinNo = "RLHXXAC0000000077" }
        ]).ErrorCode);
        var btlLike = await btlSvc.SearchHQAsync("2026-001", null, "AC0000000001", null, null, null, 0, 10);
        Assert.True(btlLike.ItemCount >= 1);

        // 6. SerSupplierPayment: LIKE + paymentFrom/To + partCode + NotFound/Exist codes
        var spSvc = new SerSupplierPaymentService(env.Db);
        Assert.Equal("ErrCarSv.Ser_SupplierPayment_CheckDB_SupplierPaymentNotFound", (await spSvc.GetByNoAsync("NOT-EXIST-SP")).ErrorCode);
        var existingSp = await env.Db.SerSupplierPayments.AsNoTracking().FirstAsync();
        var dupSp = await spSvc.CreateDLAsync(new SerSupplierPaymentRqDto
        {
            Ser_SupplierPayment = new SerSupplierPaymentHeaderDto { SupplierID = "SUP02", SupplierPaymentNo = existingSp.SupplierPaymentNo },
            Lst_Ser_SupplierPaymentDtl = [new SerSupplierPaymentDtlDto { PartID = 1, QtyPay = 1 }]
        }, "t");
        Assert.Equal("ErrCarSv.Ser_SupplierPayment_CheckDB_SupplierPaymentExist", dupSp.ErrorCode);
        var spLike = await spSvc.SearchAsync("261205", null, null, null, null, 0, 10, partCode: "PT001");
        Assert.True(spLike.ItemCount >= 1);
    }
}
