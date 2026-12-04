using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>
/// Unit tests Wave 4: 5 controllers mới (SerInvStockIn, SerOrderComplain, SerApp, SerTechnicalLibrary, SerCampaignMarketing)
/// và 2 điểm Biz LIVE Audit Wave 3 cho SerInsurance.
/// </summary>
public class Wave4CanonicalTests
{
    private sealed record TestEnv(
        AppDbContext Db,
        SqliteConnection Cn,
        SerInsuranceService InsSvc,
        SerInvStockInService StockInSvc,
        SerOrderComplainService ComplainSvc,
        SerAppService AppSvc,
        SerTechnicalLibraryService TechLibSvc,
        SerCampaignMarketingService CamMktSvc) : IDisposable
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
            new SerInsuranceService(db),
            new SerInvStockInService(db),
            new SerOrderComplainService(db),
            new SerAppService(db),
            new SerTechnicalLibraryService(db),
            new SerCampaignMarketingService(db));
    }

    private static T Prop<T>(object obj, string propName)
    {
        var json = JsonSerializer.Serialize(obj);
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.TryGetProperty(propName, out var el))
            return JsonSerializer.Deserialize<T>(el.GetRawText())!;
        throw new InvalidOperationException($"Missing JSON property '{propName}' in {json}");
    }

    [Fact]
    public async Task AuditW3_SerInsurance_NotExist_ErrorCode_And_IsActiveGuard()
    {
        using var env = CreateEnv();

        var nf = await env.InsSvc.GetByInsNoAsync("NOT_EXIST_INS");
        Assert.Equal(404, nf.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Insurance_NotExist", nf.ErrorCode);

        var created = await env.InsSvc.CreateAsync(new SerInsuranceDto
        {
            InsNo = "INS_W4_LOCK",
            InsVieName = "Bảo hiểm khóa W4",
            Address = "Hà Nội",
            IsActive = "0"
        }, "tester");
        Assert.True(created.Ok);

        var updInactive = await env.InsSvc.UpdateAsync(new SerInsuranceDto
        {
            InsNo = "INS_W4_LOCK",
            InsVieName = "Sửa khi IsActive=0",
            Address = "HCM"
        }, "tester");
        Assert.Equal(404, updInactive.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Insurance_NotExist", updInactive.ErrorCode);

        var delNf = await env.InsSvc.DeleteAsync("NOT_EXIST_INS");
        Assert.Equal(404, delNf.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Insurance_NotExist", delNf.ErrorCode);
    }

    [Fact]
    public async Task Wave4_SerInvStockIn_Lifecycle_StockSync_RejectRevert_And_SupplierDebit()
    {
        using var env = CreateEnv();
        var partBefore = await env.Db.Parts.AsNoTracking().FirstAsync(p => p.Code == "PT001");

        // Guard thiếu detail
        var emptyDtl = await env.StockInSvc.CreateAsync(new SerInvStockInRqDto
        {
            Ser_Inv_StockIn = new SerInvStockInHeaderDto { SupplierID = "SUP02", StockInType = "1", DealerCode = "VNN054", StaffID = "NV01" },
            Lst_Ser_Inv_StockInDetail = []
        }, "tester");
        Assert.False(emptyDtl.Ok);
        Assert.Equal("ErrCarSv.Ser_Inv_StockIn_StockInDetailEmpty", emptyDtl.ErrorCode);

        // Guard trùng Part trên lưới
        var dupPart = await env.StockInSvc.CreateAsync(new SerInvStockInRqDto
        {
            Ser_Inv_StockIn = new SerInvStockInHeaderDto { SupplierID = "SUP02", StockInType = "1", DealerCode = "VNN054", StaffID = "NV01" },
            Lst_Ser_Inv_StockInDetail =
            [
                new SerInvStockInDetailDto { PartID = partBefore.Id, Quantity = 2, Price = 100000, PlanLocationCode = "K1-A01" },
                new SerInvStockInDetailDto { PartID = partBefore.Id, Quantity = 3, Price = 100000, PlanLocationCode = "K1-A01" }
            ]
        }, "tester");
        Assert.False(dupPart.Ok);
        Assert.Equal("ErrCarSv.Ser_StockIn_PartDuplicate", dupPart.ErrorCode);

        // Create -> Executing -> Pending -> Executing -> Finished
        var crt = await env.StockInSvc.CreateAsync(new SerInvStockInRqDto
        {
            Ser_Inv_StockIn = new SerInvStockInHeaderDto { SupplierID = "SUP02", StockInType = "1", DealerCode = "VNN054", BillNo = "HD-W4-01", StaffID = "NV01" },
            Lst_Ser_Inv_StockInDetail =
            [
                new SerInvStockInDetailDto { PartID = partBefore.Id, Quantity = 5, Price = 400000, VAT = 10, PlanLocationCode = "K1-A01", ActualLocationID = "LOC01" }
            ]
        }, "tester");
        Assert.True(crt.Ok);
        var siId = Prop<int>(crt.Data!, "stockInID");

        Assert.True((await env.StockInSvc.StatusUpdateToExecutingAsync(null, siId, "tester")).Ok);
        Assert.True((await env.StockInSvc.StatusUpdateToPendingAsync(null, siId, "tester")).Ok);

        // Ghi nợ khi chưa Finished -> lỗi
        var debitFailStatus = await env.StockInSvc.CreateCusDebitAsync(new SerStockInCusDebitDto
        {
            StockInID = siId, SupplierID = "SUP02", DebitAmount = 100000, DebitDate = DateTime.Now
        }, "tester");
        Assert.False(debitFailStatus.Ok);
        Assert.Equal("ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_StockInStatusNotMatched", debitFailStatus.ErrorCode);

        // Finished -> cộng tồn kho +5
        var fin = await env.StockInSvc.StatusUpdateToFinishedAsync(null, siId, "tester");
        Assert.True(fin.Ok);
        var partAfterFinish = await env.Db.Parts.AsNoTracking().FirstAsync(p => p.Id == partBefore.Id);
        Assert.Equal(partBefore.Quantity + 5m, partAfterFinish.Quantity);
        Assert.Equal(partBefore.OnHand + 5, partAfterFinish.OnHand);

        // Ghi nợ vượt tổng tiền -> lỗi DebitAmountOver
        var debitOver = await env.StockInSvc.CreateCusDebitAsync(new SerStockInCusDebitDto
        {
            StockInID = siId, SupplierID = "SUP02", DebitAmount = 99999999m, DebitDate = DateTime.Now
        }, "tester");
        Assert.False(debitOver.Ok);
        Assert.Equal("ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_DebitAmountOver", debitOver.ErrorCode);

        // Ghi nợ hợp lệ
        var debitOk = await env.StockInSvc.CreateCusDebitAsync(new SerStockInCusDebitDto
        {
            StockInID = siId, SupplierID = "SUP02", DebitAmount = 1000000m, DebitDate = DateTime.Now, Note = "Nợ 1 triệu"
        }, "tester");
        Assert.True(debitOk.Ok);

        // Reject -> hoàn trả tồn kho -5
        var rej = await env.StockInSvc.RejectAsync(siId, "Hủy kiểm thử", "tester");
        Assert.True(rej.Ok);
        var partAfterReject = await env.Db.Parts.AsNoTracking().FirstAsync(p => p.Id == partBefore.Id);
        Assert.Equal(partBefore.Quantity, partAfterReject.Quantity);
    }

    [Fact]
    public async Task Wave4_SerOrderComplain_Lifecycle_Guards_And_SendTST()
    {
        using var env = CreateEnv();

        // Guard độ dài TransportUnit > 50
        var tooLong = await env.ComplainSvc.CreateDLAsync(new SerOrderComplainRqDto
        {
            Ser_OrderComplain = new SerOrderComplainDto
            {
                OrderComplainType = "THIEU", PartCode = "PT001", Quantity = 1,
                TransportUnit = new string('X', 51)
            }
        }, "tester");
        Assert.False(tooLong.Ok);
        Assert.Equal("ErridNCarService.Ser_OrderComplain_CreateDL_InvalidTransportUnit", tooLong.ErrorCode);

        var crt = await env.ComplainSvc.CreateDLAsync(new SerOrderComplainRqDto
        {
            Ser_OrderComplain = new SerOrderComplainDto
            {
                OrderComplainType = "HONG", PartCode = "PT002", Quantity = 2,
                TransportUnit = "GHN", DeliveryLocation = "12 Láng Hạ"
            },
            Lst_Ser_OrderComplainAttachFile =
            [
                new SerOrderComplainAttachDto { OrderComplainImageType = "IMG_PART", ImageName = "hong.jpg" }
            ]
        }, "tester");
        Assert.True(crt.Ok);
        var no = Prop<string>(crt.Data!, "orderComplainNo");

        // SendTST thiếu RequestOrderNo -> lỗi
        var sendMissingReq = await env.ComplainSvc.SendTstDLAsync(no, "tester");
        Assert.False(sendMissingReq.Ok);
        Assert.Equal("ErrCarSv.Ser_OrderComplain_SentTST_InvalidRequestOrderNo", sendMissingReq.ErrorCode);

        // Partial update bổ sung RequestOrderNo (giữ nguyên TransportUnit="GHN")
        var upd = await env.ComplainSvc.UpdateDLAsync(new SerOrderComplainRqDto
        {
            Ser_OrderComplain = new SerOrderComplainDto { OrderComplainNo = no, RequestOrderNo = "YCGH-W4-99" }
        }, "tester");
        Assert.True(upd.Ok);
        Assert.Equal("GHN", Prop<string>(upd.Data!, "transportUnit"));

        // SendTST thành công -> DMS="A", TST="1"
        var sent = await env.ComplainSvc.SendTstDLAsync(no, "tester");
        Assert.True(sent.Ok);
        Assert.Equal("A", Prop<string>(sent.Data!, "dmsOrderComplainStatus"));
        Assert.Equal("1", Prop<string>(sent.Data!, "tstOrderComplainStatus"));

        // Đã gửi TST không được sửa hoặc xóa
        var updAfter = await env.ComplainSvc.UpdateDLAsync(new SerOrderComplainRqDto
        {
            Ser_OrderComplain = new SerOrderComplainDto { OrderComplainNo = no, Description = "Sửa lén" }
        }, "tester");
        Assert.False(updAfter.Ok);
        Assert.Equal("ErrCarSv.Ser_OrderComplain_Save_InvalidDMSOrderComplainStatus", updAfter.ErrorCode);
    }

    [Fact]
    public async Task Wave4_SerApp_Create_DateGuards_Update_Confirm_Cancel()
    {
        using var env = CreateEnv();
        var cus = await env.Db.Customers.FirstAsync();
        var car = await env.Db.Cars.FirstAsync();
        var cav = await env.Db.SerCavities.FirstAsync();

        // Guard ngày quá khứ
        var pastErr = await env.AppSvc.CreateDLAsync(new SerAppRqDto
        {
            Ser_App = new SerAppHeaderDto
            {
                CusID = cus.Id, CarID = car.Id, CavityID = cav.Id.ToString(), AppTypeCode = "BDD",
                AppDateTimeFrom = DateTime.Now.Date.AddDays(-2), AppTimeFrom = "08:00:00",
                AppDateTime = DateTime.Now.Date.AddDays(-2), AppTime = "10:00:00"
            }
        }, "tester");
        Assert.False(pastErr.Ok);
        Assert.Equal("ErridNCarService.SerAppCreateDL_InvaliddtDateTimeFrom", pastErr.ErrorCode);

        // Guard dtFrom > dtTo
        var tomorrow = DateTime.Now.Date.AddDays(2);
        var rangeErr = await env.AppSvc.CreateDLAsync(new SerAppRqDto
        {
            Ser_App = new SerAppHeaderDto
            {
                CusID = cus.Id, CarID = car.Id, CavityID = cav.Id.ToString(), AppTypeCode = "BDD",
                AppDateTimeFrom = tomorrow, AppTimeFrom = "15:00:00",
                AppDateTime = tomorrow, AppTime = "10:00:00"
            }
        }, "tester");
        Assert.False(rangeErr.Ok);
        Assert.Equal("ErridNCarService.SerAppCreateDL_InvaliddtDateTimeTo", rangeErr.ErrorCode);

        // Tạo lịch hẹn hợp lệ
        var crt = await env.AppSvc.CreateDLAsync(new SerAppRqDto
        {
            Ser_App = new SerAppHeaderDto
            {
                CusID = cus.Id, CarID = car.Id, CavityID = cav.Id.ToString(), AppTypeCode = "SCC",
                AppDateTimeFrom = tomorrow, AppTimeFrom = "09:00:00",
                AppDateTime = tomorrow, AppTime = "11:30:00", CusRequest = "Kiểm tra gầm"
            },
            Lst_Ser_AppServiceItems = [new SerAppServiceItemDto { SerID = "SV03" }]
        }, "tester");
        Assert.True(crt.Ok);
        var appId = Prop<int>(crt.Data!, "appId");

        // ConfirmDL -> "2"
        var conf = await env.AppSvc.ConfirmDLAsync(appId, "tester");
        Assert.True(conf.Ok);
        Assert.Equal("2", Prop<string>(conf.Data!, "appStatus"));

        // CancelDL -> "4"
        var canc = await env.AppSvc.CancelDLAsync(appId, "tester");
        Assert.True(canc.Ok);
        Assert.Equal("4", Prop<string>(canc.Data!, "appStatus"));
    }

    [Fact]
    public async Task Wave4_SerTechnicalLibrary_Import_ApproveHQ_And_DeleteOwnership()
    {
        using var env = CreateEnv();

        // Guard thiếu PlateNo khi import ReRepair
        var badRr = await env.TechLibSvc.ImportExReRepairAsync(
        [
            new SerTechnicalLibraryDto { Model = "Accent", Engine = "1.4", Version = "2022", ReRepairType = "Máy", ReRepairRemark = "A", ReRepairFeedback = "B", ReRepairReason = "C", ReRepairSolution = "D" }
        ], "VNN054", "tester");
        Assert.False(badRr.Ok);
        Assert.Equal("ErrCarSv.SerTechnicalLibraryImportExReRepair_InvalidPlateNo", badRr.ErrorCode);

        // Import Normal hợp lệ (IsActive = "0")
        var impNorm = await env.TechLibSvc.ImportExNormalAsync(
        [
            new SerTechnicalLibraryDto
            {
                TechnicalLibraryCode = "TL-W4-TEST-01",
                DealerCode = "VNN054", Model = "SantaFe", Engine = "2.2D", Gear = "DCT 8", Version = "2023",
                ReRepairType = "Hộp số", ExclusionTest = "Đã kiểm tra dầu hộp số",
                ReRepairFeedback = "Giật nhẹ số 2", ReRepairReason = "Phần mềm TCU cũ", ReRepairSolution = "Cập nhật phần mềm TCU"
            }
        ], "VNN054", "tester");
        Assert.True(impNorm.Ok);

        // ApproveHQ bởi đại lý không phải HTC -> lỗi UnAuthorize
        var unauth = await env.TechLibSvc.ApproveHQAsync("TL-W4-TEST-01", "Duyệt lén", "VNN054", "dlr");
        Assert.False(unauth.Ok);
        Assert.Equal("ErrCarSv.SerTechnicalLibraryApproveHQ_DealerCodeUnAuthorize", unauth.ErrorCode);

        // ApproveHQ bởi HTC -> IsActive = "1"
        var appr = await env.TechLibSvc.ApproveHQAsync("TL-W4-TEST-01", "Đã kiểm duyệt chuẩn", "HTC", "htc-admin");
        Assert.True(appr.Ok);
        Assert.Equal("1", Prop<string>(appr.Data!, "isActive"));

        // DL khác xóa -> CanNotSaveForAnotherDealer
        var delOther = await env.TechLibSvc.DeleteAsync(new SerTechnicalLibraryDeleteRqDto
        {
            Lst_Ser_Technical_Library = [new SerTechnicalLibraryDto { TechnicalLibraryCode = "TL-W4-TEST-01" }]
        }, "VNN999", true);
        Assert.False(delOther.Ok);
        Assert.Equal("ErrCarSv.Ser_Technical_Library_Save_CanNotSaveForAnotherDealer", delOther.ErrorCode);
    }

    [Fact]
    public async Task Wave4_SerCampaignMarketing_Create_Guards_Update_Approve_Delete()
    {
        using var env = CreateEnv();

        // Guard EffDateEnd < EffDateStart
        var badDate = await env.CamMktSvc.CreateHQAsync(new SerCampaignMarketingRqDto
        {
            Ser_CampaignMarketing = new SerCampaignMarketingDto
            {
                CamMarketingNo = "MK-BAD-01", CamMarketingName = "CD Lỗi ngày",
                EffDateStart = DateTime.Today.AddDays(10), EffDateEnd = DateTime.Today
            }
        }, "htc");
        Assert.False(badDate.Ok);
        Assert.Equal("ErrCarSv.Ser_CampaignMarketing_Create_EffDateEndAftereEffDateStart", badDate.ErrorCode);

        // Guard trùng PartCode
        var dupPart = await env.CamMktSvc.CreateHQAsync(new SerCampaignMarketingRqDto
        {
            Ser_CampaignMarketing = new SerCampaignMarketingDto
            {
                CamMarketingNo = "MK-BAD-02", CamMarketingName = "CD Trùng PT",
                EffDateStart = DateTime.Today, EffDateEnd = DateTime.Today.AddDays(5)
            },
            Lst_Ser_CampaignMarketingPart =
            [
                new SerCampaignMarketingPartDto { PartCode = "PT001", PercentDiscount = 10 },
                new SerCampaignMarketingPartDto { PartCode = "PT001", PercentDiscount = 15 }
            ]
        }, "htc");
        Assert.False(dupPart.Ok);
        Assert.Equal("ErridNCarService.Ser_CampaignMarketing_CreateHQ_DuplicatePartCode", dupPart.ErrorCode);

        // CreateHQ hợp lệ với đầy đủ bảng con
        var crt = await env.CamMktSvc.CreateHQAsync(new SerCampaignMarketingRqDto
        {
            Ser_CampaignMarketing = new SerCampaignMarketingDto
            {
                CamMarketingNo = "MK-W4-001", CamMarketingName = "Chiến dịch W4",
                CamMarketingDesc = "Giảm giá bảo dưỡng",
                EffDateStart = DateTime.Today, EffDateEnd = DateTime.Today.AddDays(30),
                ConditionDealer = "VNN054,VNN055", ConditionPlateNo = "30A", ConditionVIN = "RLH"
            },
            Lst_Ser_CampaignMarketingPart = [new SerCampaignMarketingPartDto { PartCode = "PT001", PercentDiscount = 20 }],
            Lst_Ser_CampaignMarketingFullVIN = [new SerCampaignMarketingFullVinDto { FullVIN = "RLHXXAC001" }]
        }, "htc");
        Assert.True(crt.Ok);

        // Partial Update giữ nguyên EffDateStart/End
        var upd = await env.CamMktSvc.UpdateHQAsync(new SerCampaignMarketingRqDto
        {
            Ser_CampaignMarketing = new SerCampaignMarketingDto { CamMarketingNo = "MK-W4-001", CamMarketingDesc = "Mô tả mới W4" }
        }, "htc");
        Assert.True(upd.Ok);
        Assert.Equal("Chiến dịch W4", Prop<string>(upd.Data!, "camMarketingName"));

        // ApproveHQ -> "A" trên cả master và 5 bảng con
        var appr = await env.CamMktSvc.ApproveHQAsync("MK-W4-001", "htc-boss");
        Assert.True(appr.Ok);
        Assert.Equal("A", Prop<string>(appr.Data!, "camMarketingStatus"));

        var dbCam = await env.Db.SerCampaignMarketings
            .Include(x => x.Parts).Include(x => x.FullVINs).Include(x => x.Dealers)
            .FirstAsync(x => x.CamMarketingNo == "MK-W4-001");
        Assert.All(dbCam.Parts, p => Assert.Equal("A", p.CamMarketingPartStatus));
        Assert.All(dbCam.FullVINs, v => Assert.Equal("A", v.CamMarketingFullVINStatus));
        Assert.All(dbCam.Dealers, d => Assert.Equal("A", d.CamMarketingDealerStatus));

        // Đã duyệt không được xóa
        var delAfter = await env.CamMktSvc.DeleteHQAsync("MK-W4-001");
        Assert.False(delAfter.Ok);
        Assert.Equal("ErrCarSv.Ser_CampaignMarketing_Check_CamMarketingSatusNotMatched", delAfter.ErrorCode);
    }
}
