using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniService.Controllers;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace MiniService.Tests;

/// <summary>
/// Unit tests Wave 5: 6 controllers mới (SerROWarrantyReportNPP, SerCampaign, SerMSTService, SerMstSupplier, BtlBulletin, SerSupplierPayment)
/// + verify các mục vá Audit Wave 4 (SerInvStockIn, SerTechnicalLibrary, SerCampaignMarketing).
/// </summary>
public class Wave5CanonicalTests
{
    private sealed record TestEnv(
        AppDbContext Db,
        SqliteConnection Cn,
        SerInvStockInService StockInSvc,
        SerTechnicalLibraryService TechLibSvc,
        SerCampaignMarketingService CamMktSvc,
        SerROWarrantyReportNPPService NppSvc,
        SerCampaignService CamSvc,
        SerMstServiceService MstSrvSvc,
        SerMstSupplierService MstSupSvc,
        BtlBulletinService BtlSvc,
        SerSupplierPaymentService SupPaySvc) : IDisposable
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
            new SerInvStockInService(db),
            new SerTechnicalLibraryService(db),
            new SerCampaignMarketingService(db),
            new SerROWarrantyReportNPPService(db),
            new SerCampaignService(db),
            new SerMstServiceService(db),
            new SerMstSupplierService(db),
            new BtlBulletinService(db),
            new SerSupplierPaymentService(db));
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
    public async Task AuditW4_SerInvStockIn_ActualLocationGuard_ExportDefault_And_RejectErrorCode()
    {
        using var env = CreateEnv();
        var part = await env.Db.Parts.AsNoTracking().FirstAsync(p => p.Code == "PT001");

        // 1. Tạo phiếu nhập KHÔNG truyền ActualLocationID -> không tự gán planLocId -> Finish phải báo lỗi
        var crt = await env.StockInSvc.CreateAsync(new SerInvStockInRqDto
        {
            Ser_Inv_StockIn = new SerInvStockInHeaderDto { SupplierID = "SUP02", StockInType = "1", DealerCode = "VNN054", StaffID = "NV01" },
            Lst_Ser_Inv_StockInDetail = [new SerInvStockInDetailDto { PartID = part.Id, Quantity = 2, Price = 400000, PlanLocationCode = "K1-A01" }]
        }, "tester");
        Assert.True(crt.Ok);
        var siId = Prop<int>(crt.Data!, "stockInID");

        var finMissingLoc = await env.StockInSvc.StatusUpdateToFinishedAsync(null, siId, "tester");
        Assert.False(finMissingLoc.Ok);
        Assert.Equal("ErrCarSv.Ser_Inv_StockInDetail_ActualLocationCodeEmpty", finMissingLoc.ErrorCode);

        // 2. BuildExportCsvAsync không bị ép isReject="1" -> chứa phiếu Pending vừa tạo
        var csv = await env.StockInSvc.BuildExportCsvAsync(null, Prop<string>(crt.Data!, "stockInNo"), null, null, null);
        Assert.Contains(Prop<string>(crt.Data!, "stockInNo"), csv);

        // 3. Finish với ActualLocationID rồi trừ tồn kho dưới ngưỡng để test Reject error code
        var finOk = await env.StockInSvc.StatusUpdateToFinishedAsync(new SerInvStockInRqDto
        {
            Ser_Inv_StockIn = new SerInvStockInHeaderDto { StockInID = siId },
            Lst_Ser_Inv_StockInDetail = [new SerInvStockInDetailDto { PartID = part.Id, Quantity = 2, Price = 400000, PlanLocationCode = "K1-A01", ActualLocationID = "LOC01" }]
        }, siId, "tester");
        Assert.True(finOk.Ok);

        var trackedPart = await env.Db.Parts.FirstAsync(p => p.Id == part.Id);
        trackedPart.Quantity = 1;
        await env.Db.SaveChangesAsync();

        var rejFail = await env.StockInSvc.RejectAsync(siId, "Hủy khi không đủ tồn", "tester");
        Assert.False(rejFail.Ok);
        Assert.Equal("ErrCarSv.Ser_Inv_PartInstancePartOutNotReject", rejFail.ErrorCode);
    }

    [Fact]
    public async Task AuditW4_SerTechnicalLibrary_ExactMatch_BatchRollback_ApproveGuard_And_ExportScope()
    {
        using var env = CreateEnv();

        // Batch rollback: dòng 1 hợp lệ, dòng 2 thiếu Solution -> cả batch không ghi xuống DB
        var rollbackRes = await env.TechLibSvc.ImportExNormalAsync(
        [
            new SerTechnicalLibraryDto
            {
                TechnicalLibraryCode = "TL-ROLLBACK-01", Model = "Accent", Engine = "1.4", Gear = "AT", Version = "2024",
                ReRepairType = "Máy", ExclusionTest = "OK", ReRepairFeedback = "Rung", ReRepairReason = "Bugi", ReRepairSolution = "Thay bugi"
            },
            new SerTechnicalLibraryDto
            {
                TechnicalLibraryCode = "TL-ROLLBACK-02", Model = "Accent", Engine = "1.4", Gear = "AT", Version = "2024",
                ReRepairType = "Máy", ExclusionTest = "OK", ReRepairFeedback = "Rung", ReRepairReason = "Bugi", ReRepairSolution = ""
            }
        ], "VNN054", "tester");
        Assert.False(rollbackRes.Ok);
        Assert.False(await env.Db.SerTechnicalLibraries.AnyAsync(x => x.TechnicalLibraryCode == "TL-ROLLBACK-01"));

        // Import thành công
        var okImp = await env.TechLibSvc.ImportExNormalAsync(
        [
            new SerTechnicalLibraryDto
            {
                TechnicalLibraryCode = "TL-EXACT-01", Model = "SantaFe", Engine = "2.2D", Gear = "DCT", Version = "2024",
                ReRepairType = "Hộp số", ExclusionTest = "OK", ReRepairFeedback = "Giật", ReRepairReason = "TCU", ReRepairSolution = "Update TCU"
            }
        ], "VNN054", "tester");
        Assert.True(okImp.Ok);

        // Exact == match: partial substring "Santa" không khớp "SantaFe"
        var partial = await env.TechLibSvc.SearchAsync(null, "HTC", false, "Santa", null, null, null, null, null, null, null, 0, 10);
        Assert.Empty(partial.Items);
        var exact = await env.TechLibSvc.SearchAsync(null, "HTC", false, "SantaFe", "2.2D", null, null, "2024", null, null, null, 0, 10);
        Assert.Single(exact.Items);

        // Export DL khi khác đại lý chỉ thấy IsActive="1" (chưa duyệt bị ẩn)
        var csvBefore = await env.TechLibSvc.BuildExportCsvAsync("VNN054", "VNN999", true, "SantaFe", null, null, null);
        Assert.DoesNotContain("TL-EXACT-01", csvBefore);

        // ApproveHQ lần 1 OK, lần 2 trả InvalidIsActive
        Assert.True((await env.TechLibSvc.ApproveHQAsync("TL-EXACT-01", "Duyệt", "HTC", "htc")).Ok);
        var appr2 = await env.TechLibSvc.ApproveHQAsync("TL-EXACT-01", "Duyệt lại", "HTC", "htc");
        Assert.False(appr2.Ok);
        Assert.Equal("ErrCarSv.Ser_Technical_Library_Approve_InvalidIsActive", appr2.ErrorCode);

        // Controller search-dl SerCampaignMarketing ép status="A"
        var camCtrl = new SerCampaignMarketingApiController(env.CamMktSvc);
        var dlRes = await camCtrl.SearchDL(null, null, null, null, null, 0, 20) as OkObjectResult;
        Assert.NotNull(dlRes);
        var dlData = Assert.IsType<SerPagedData<object>>(dlRes!.Value);
        Assert.All(dlData.Items, it => Assert.Equal("A", Prop<string>(it, "camMarketingStatus")));
    }

    [Fact]
    public async Task Wave5_SerROWarrantyReportNPP_Workflow_And_BulletinVinAutoMark()
    {
        using var env = CreateEnv();
        var ro = await env.Db.ROs.AsNoTracking().FirstAsync();

        // Tạo BCBH với VIN trùng với bản tin BTL-2026-001 (RLHXXAC0000000001) -> SENT -> CONF -> ACCE
        var wr = new SerROWarrantyReport
        {
            ROWNo = "WR-W5-TEST-01", DealerCode = "VNN054", ROId = ro.Id, RONo = ro.Code,
            FrameNo = "RLHXXAC0000000001", PlateNo = "30A-99999", ModelName = "Tucson",
            WarrantyStatus = SerWarrantyStatusCode.Sent, CreatedDate = DateTime.Now.Date, CreatedBy = "dlr",
            BulletinIDCVC = (await env.Db.BtlBulletins.FirstAsync()).Id.ToString(),
            TotalAmount = 1500000
        };
        env.Db.SerROWarrantyReports.Add(wr);
        await env.Db.SaveChangesAsync();

        var conf = await env.NppSvc.ConfirmHQAsync(new SerROWarrantyNppActionDto { ROWID = wr.Id, Note = "Xác nhận hồ sơ" }, "htc");
        Assert.True(conf.Ok);
        Assert.Equal("CONF", Prop<string>(conf.Data!, "warrantyStatus"));

        var acce = await env.NppSvc.AcceptHQAsync(new SerROWarrantyNppActionDto
        {
            ROWID = wr.Id, ApprovedDate = DateTime.Now.Date, Note = "Chấp thuận bảo hành"
        }, "htc");
        Assert.True(acce.Ok);
        Assert.Equal("ACCE", Prop<string>(acce.Data!, "warrantyStatus"));

        // Kiểm tra BtlBulletinVIN đã tự động chuyển Status = "F"
        var btlVin = await env.Db.BtlBulletinVINs.AsNoTracking().FirstAsync(v => v.VinNo == "RLHXXAC0000000001");
        Assert.Equal("F", btlVin.Status);

        var sendHmc = await env.NppSvc.SendHMCHQAsync(new SerROWarrantyNppActionDto { ROWID = wr.Id, ClmRcptNo = "CLM-W5-01" }, "htc");
        Assert.True(sendHmc.Ok);
        Assert.Equal("PENDING_HMC", Prop<string>(sendHmc.Data!, "hmcApiStatus"));

        var print = await env.NppSvc.BuildPrintHQAsync(wr.Id, "Ser_ROWarrantyReport_HQ");
        Assert.True(print.Ok);
    }

    [Fact]
    public async Task Wave5_SerCampaign_Create_PartialUpdate_And_DeleteContactedGuard()
    {
        using var env = CreateEnv();
        var car = await env.Db.Cars.AsNoTracking().FirstAsync();

        // Guard ngày kết thúc < ngày bắt đầu
        var badDate = await env.CamSvc.CreateAsync(new SerCampaignRqDto
        {
            Ser_Campaign = new SerCampaignHeaderDto
            {
                CamNo = "CAM-BAD-1", CamName = "Lỗi ngày",
                StartDate = DateTime.Today.AddDays(5), FinishedDate = DateTime.Today
            }
        }, "tester");
        Assert.False(badDate.Ok);
        Assert.Equal("ErrCarSv.Ser_Campaign_Create_FinishDateSmallthanStartDate", badDate.ErrorCode);

        // Tạo hợp lệ
        var crt = await env.CamSvc.CreateAsync(new SerCampaignRqDto
        {
            Ser_Campaign = new SerCampaignHeaderDto
            {
                CamNo = "CAM-W5-01", CamName = "Chiến dịch W5",
                StartDate = DateTime.Today, FinishedDate = DateTime.Today.AddDays(30),
                Note = "Ghi chú gốc"
            },
            Lst_Ser_CamContact =
            [
                new SerCamContactDto { CarID = car.Id, CusName = "Anh A", Status = "1", ContactDate = DateTime.Today }
            ]
        }, "tester");
        Assert.True(crt.Ok);
        var hdr = Prop<JsonElement>(crt.Data!, "ser_Campaign");
        var camId = hdr.GetProperty("camID").GetInt32();

        // Partial update chỉ sửa CamName -> giữ nguyên Note và Contacts
        var upd = await env.CamSvc.UpdateAsync(new SerCampaignRqDto
        {
            Ser_Campaign = new SerCampaignHeaderDto { CamID = camId, CamName = "Chiến dịch W5 Sửa" }
        }, "tester");
        Assert.True(upd.Ok);
        var updHdr = Prop<JsonElement>(upd.Data!, "ser_Campaign");
        Assert.Equal("Chiến dịch W5 Sửa", updHdr.GetProperty("camName").GetString());
        Assert.Equal("Ghi chú gốc", updHdr.GetProperty("note").GetString());

        // Guard xóa khi đã có KH liên hệ (Status="1")
        var delErr = await env.CamSvc.DeleteAsync(camId);
        Assert.False(delErr.Ok);
        Assert.Equal("ErrCarSv.Ser_Campaign_Delete_CamIDHasListOfCampaignContact", delErr.ErrorCode);
    }

    [Fact]
    public async Task Wave5_SerMstService_And_SerMstSupplier_PartialUpdate_And_Guards()
    {
        using var env = CreateEnv();

        // SerMstService Create -> Partial Update -> Delete guard
        var crtSrv = await env.MstSrvSvc.CreateAsync(new SerMstServiceDto
        {
            SerCode = "CV-W5-01", SerName = "Vệ sinh kim phun", ROType = "SCC",
            StdManHour = 1.5m, Cost = 200000, Price = 450000, VAT = 10, Note = "Note gốc"
        }, "tester");
        Assert.True(crtSrv.Ok);
        var serId = Prop<string>(crtSrv.Data!, "serID");

        var updSrv = await env.MstSrvSvc.UpdateAsync(new SerMstServiceDto
        {
            SerID = serId, Price = 500000
        }, "tester");
        Assert.True(updSrv.Ok);
        Assert.Equal("Vệ sinh kim phun", Prop<string>(updSrv.Data!, "serName"));
        Assert.Equal("Note gốc", Prop<string>(updSrv.Data!, "note"));

        // Không cho xóa công việc bảo hành chuẩn HTC (SV01)
        var delWarr = await env.MstSrvSvc.DeleteAsync("SV01");
        Assert.False(delWarr.Ok);
        Assert.Equal("ErrCarSv.Ser_MST_Service_Delete_SerIsFlagWarranty", delWarr.ErrorCode);

        // SerMstSupplier Create -> Partial Update -> Delete guard SUP02 (đang có giao dịch)
        var crtSup = await env.MstSupSvc.CreateAsync(new SerMstSupplierDto
        {
            SupplierCode = "NCC-W5-01", SupplierName = "NCC Demo W5", Address = "Hà Nội", Phone = "02439998888"
        }, "tester");
        Assert.True(crtSup.Ok);
        var supId = Prop<string>(crtSup.Data!, "supplierID");

        var updSup = await env.MstSupSvc.UpdateAsync(new SerMstSupplierDto
        {
            SupplierID = supId, ContactName = "Chị Lan"
        }, "tester");
        Assert.True(updSup.Ok);
        Assert.Equal("NCC Demo W5", Prop<string>(updSup.Data!, "supplierName"));
        Assert.Equal("Chị Lan", Prop<string>(updSup.Data!, "contactName"));

        var delSupInUse = await env.MstSupSvc.DeleteAsync("SUP02", null);
        Assert.False(delSupInUse.Ok);
        Assert.Equal("ErrCarSv.Ser_Inv_StockIn_Exist_NotDelete_Supplier", delSupInUse.ErrorCode);
    }

    [Fact]
    public async Task Wave5_BtlBulletin_VinValidation_PartialUpdate_And_DeleteFGuard()
    {
        using var env = CreateEnv();

        // Guard VIN != 17 ký tự
        var badVin = await env.BtlSvc.CreateHQAsync(new BtlBulletinRqDto
        {
            Btl_Bulletin = new BtlBulletinHeaderDto
            {
                BulletinNo = "BTL-BAD", BulletinNoHMC = "HMC-BAD", DateExpired = DateTime.Today.AddMonths(6), FileNameAttachment = "a.pdf"
            },
            Lst_Btl_Bulletin_VIN = [new BtlBulletinVinDto { VinNo = "SHORTVIN" }],
            Lst_Btl_BulletinDtl = [new BtlBulletinDtlDto { SerCode = "SCBH01" }]
        }, "htc");
        Assert.False(badVin.Ok);
        Assert.Equal("ErrCarSv.BtlBulletin_CreateHQ_InvalidLengthVinNo", badVin.ErrorCode);

        // Create hợp lệ
        var crt = await env.BtlSvc.CreateHQAsync(new BtlBulletinRqDto
        {
            Btl_Bulletin = new BtlBulletinHeaderDto
            {
                BulletinNo = "BTL-W5-01", BulletinNoHMC = "HMC-W5-01",
                DateExpired = DateTime.Today.AddMonths(6), FileNameAttachment = "w5.pdf", Remark = "Ghi chú BTL"
            },
            Lst_Btl_Bulletin_VIN = [new BtlBulletinVinDto { VinNo = "RLHXXAC0000000099", Status = "F" }],
            Lst_Btl_BulletinDtl = [new BtlBulletinDtlDto { SerCode = "SCBH01", PartCode = "PT002" }]
        }, "htc");
        Assert.True(crt.Ok);
        var bid = Prop<JsonElement>(crt.Data!, "btl_Bulletin").GetProperty("bulletinID").GetInt32();

        // Partial update chỉ sửa Remark -> giữ file, Details, VINs
        var upd = await env.BtlSvc.UpdateHQAsync(new BtlBulletinRqDto
        {
            Btl_Bulletin = new BtlBulletinHeaderDto { BulletinID = bid, Remark = "Ghi chú mới" }
        }, "htc");
        Assert.True(upd.Ok);
        Assert.Equal("HMC-W5-01", Prop<JsonElement>(upd.Data!, "btl_Bulletin").GetProperty("bulletinNoHMC").GetString());

        // Guard xóa khi đã có VIN Status="F"
        var delErr = await env.BtlSvc.DeleteHQAsync(bid);
        Assert.False(delErr.Ok);
        Assert.Equal("ErrCarSv.Blt_Bulletin_NotDelete", delErr.ErrorCode);
    }

    [Fact]
    public async Task Wave5_SerSupplierPayment_Create_Guards_ApproveStockSync_And_Lock()
    {
        using var env = CreateEnv();
        var part = await env.Db.Parts.AsNoTracking().FirstAsync(p => p.Code == "PT001");
        var stockIn = await env.Db.SerInvStockIns.AsNoTracking().Include(s => s.Details).FirstAsync();
        var siDtl = stockIn.Details.First(d => d.PartID == part.Id);
        // Chỉ trả hàng được từ phiếu nhập đã kết thúc
        await env.Db.SerInvStockIns.Where(s => s.Id == stockIn.Id).ExecuteUpdateAsync(u => u.SetProperty(s => s.Status, SerInvStockInStatusCode.Finished));

        // Guard vượt tồn kho
        var overInv = await env.SupPaySvc.CreateDLAsync(new SerSupplierPaymentRqDto
        {
            Ser_SupplierPayment = new SerSupplierPaymentHeaderDto { SupplierID = "SUP02" },
            Lst_Ser_SupplierPaymentDtl = [new SerSupplierPaymentDtlDto { PartID = part.Id, StockInID = stockIn.Id, QtyPay = part.InStockQuantity + 999 }]
        }, "tester");
        Assert.False(overInv.Ok);
        Assert.Equal("ErrCarSv.Ser_SupplierPayment_Save_Input_QtyInventoryNotEnough", overInv.ErrorCode);

        // Tạo phiếu hợp lệ QtyPay = 1 (nếu tồn kho > 1 và <= siDtl.Quantity)
        var crt = await env.SupPaySvc.CreateDLAsync(new SerSupplierPaymentRqDto
        {
            Ser_SupplierPayment = new SerSupplierPaymentHeaderDto
            {
                SupplierID = "SUP02", Description = "Xuất trả W5", TSTRequestNo = "TST-W5-01"
            },
            Lst_Ser_SupplierPaymentDtl = [new SerSupplierPaymentDtlDto { PartID = part.Id, StockInID = stockIn.Id, QtyPay = 1 }]
        }, "tester");
        Assert.True(crt.Ok);
        var no = Prop<JsonElement>(crt.Data!, "ser_SupplierPayment").GetProperty("supplierPaymentNo").GetString()!;

        // Partial Update
        var upd = await env.SupPaySvc.UpdateDLAsync(new SerSupplierPaymentRqDto
        {
            Ser_SupplierPayment = new SerSupplierPaymentHeaderDto { SupplierPaymentNo = no, Description = "Mô tả sửa" }
        }, "tester");
        Assert.True(upd.Ok);
        Assert.Equal("TST-W5-01", Prop<JsonElement>(upd.Data!, "ser_SupplierPayment").GetProperty("tstRequestNo").GetString());

        // ApproveDL -> trừ tồn kho -1 trên tất cả các cột tồn kho
        var stockBefore = part.InStockQuantity;
        var invBefore = part.InventoryQuantity;
        var appr = await env.SupPaySvc.ApproveDLAsync(no, "boss");
        Assert.True(appr.Ok);
        Assert.Equal("A", Prop<JsonElement>(appr.Data!, "ser_SupplierPayment").GetProperty("supplierPaymentStatus").GetString());

        var partAfter = await env.Db.Parts.AsNoTracking().FirstAsync(p => p.Id == part.Id);
        Assert.Equal(stockBefore - 1, partAfter.InStockQuantity);
        Assert.Equal(invBefore - 1, partAfter.InventoryQuantity);

        // Sau duyệt không được sửa hoặc xóa
        var updAfter = await env.SupPaySvc.UpdateDLAsync(new SerSupplierPaymentRqDto
        {
            Ser_SupplierPayment = new SerSupplierPaymentHeaderDto { SupplierPaymentNo = no, Description = "Sửa lén" }
        }, "tester");
        Assert.False(updAfter.Ok);
        Assert.Equal("ErrCarSv.Ser_SupplierPayment_Save_InvalidSupplierPaymentStatus", updAfter.ErrorCode);
    }
}
