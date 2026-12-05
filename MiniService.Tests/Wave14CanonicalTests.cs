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
/// Unit &amp; Integration tests Wave 14 (12 controllers mới):
/// SerCustomerCare24h, SerCustomerCare72h, SerCustomerCareBth, SerCustomerCareMace,
/// SerMstFilePathVideo, SerMstModelAudImage, SerReceptionF, SerCarUpdateWarrantyDate,
/// SerPartOO, SerMstPartSP, SPSharePart, SerMSTROWarrantyTypePhotoType.
/// </summary>
public class Wave14CanonicalTests
{
    private sealed record TestEnv(
        AppDbContext Db,
        SqliteConnection Cn,
        SerCustomerCare24hService Care24h,
        SerCustomerCare72hService Care72h,
        SerCustomerCareBthService CareBth,
        SerCustomerCareMaceService CareMace,
        SerMstFilePathVideoService VideoSvc,
        SerMstModelAudImageService AudImgSvc,
        SerReceptionFService ReceptionSvc,
        SerCarUpdateWarrantyDateService CarWarrantySvc,
        SerPartOOService PartOoSvc,
        SerMstPartSPService PartSpSvc,
        SPSharePartService SharePartSvc,
        SerMSTROWarrantyTypePhotoTypeService WarrantyPhotoSvc) : IDisposable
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
            new SerCustomerCare24hService(db),
            new SerCustomerCare72hService(db),
            new SerCustomerCareBthService(db),
            new SerCustomerCareMaceService(db),
            new SerMstFilePathVideoService(db),
            new SerMstModelAudImageService(db),
            new SerReceptionFService(db),
            new SerCarUpdateWarrantyDateService(db),
            new SerPartOOService(db),
            new SerMstPartSPService(db),
            new SPSharePartService(db),
            new SerMSTROWarrantyTypePhotoTypeService(db));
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
    public async Task CustomerCare_24h_72h_Bth_Mace_Update_And_CrossDealer()
    {
        using var env = CreateEnv();

        // 24h: UpdateContactedINeedFBDL -> CINFB, cross-dealer -> 404
        var c24 = await env.Db.SerCustomerCare24hs.FirstAsync(x => x.DealerCode == "VNN054");
        var upd24 = await env.Care24h.UpdateStatusAsync(new SerCustomerCareSurveyDto
        {
            CusCareID = c24.Id, YourCarProblem24 = "No", YourSatisfyQSv24 = "Yes", Note24 = "Hài lòng"
        }, "VNN054", "CINFB", "dl");
        Assert.Equal(200, upd24.HttpStatus);
        Assert.Equal("CINFB", Prop<string>(upd24.Data!, "status"));
        Assert.Equal(404, (await env.Care24h.GetByIdAsync(c24.Id, "VNN001", false)).HttpStatus);
        Assert.Equal(404, (await env.Care24h.UpdateStatusAsync(new SerCustomerCareSurveyDto { CusCareID = c24.Id }, "VNN001", "REJ", "dl")).HttpStatus);

        // 72h: UpdateContactedIFNoBDL -> CIFB + survey fields, cross-dealer -> 404
        var c72 = await env.Db.SerCustomerCare72hs.FirstAsync(x => x.DealerCode == "VNN054");
        var upd72 = await env.Care72h.UpdateStatusAsync(new SerCustomerCareSurveyDto
        {
            CusCareID = c72.Id, DanhGiaCuaKH = "Tốt", YKienCuaKH = "Nhanh gọn",
            YourCarProblem24 = "Không", YourSatisfyQSv24 = "Rất hài lòng", YourHopeOfOur24 = "Giữ chất lượng"
        }, "VNN054", "CIFB", "dl");
        Assert.Equal(200, upd72.HttpStatus);
        Assert.Equal("CIFB", Prop<string>(upd72.Data!, "status"));
        Assert.Equal("Không", Prop<string>(upd72.Data!, "yourCarProblem"));
        Assert.Equal(404, (await env.Care72h.GetByIdAsync(c72.Id, "VNN001", false)).HttpStatus);

        // Bth: missing ContactDate when Status="1" -> 400; Status="2" without ContactDate -> 200; valid -> 200; cross-dealer -> 404
        var bth = await env.Db.SerCustomerCareBths.FirstAsync(x => x.DealerCode == "VNN054");
        var badBth = await env.CareBth.UpdateDLAsync(new SerCustomerCareBthUpdateDto { CareBthId = bth.Id, Status = "1" }, "VNN054", "dl");
        Assert.Equal(400, badBth.HttpStatus);
        Assert.Equal("ErridNCarService.SerCustomerCareBth_UpdateDL_InvalidContactDateNullOrEmpty", badBth.ErrorCode);

        var okBthSkip = await env.CareBth.UpdateDLAsync(new SerCustomerCareBthUpdateDto { CareBthId = bth.Id, Status = "2", Remark = "Không nghe máy" }, "VNN054", "dl");
        Assert.Equal(200, okBthSkip.HttpStatus);
        var okBth = await env.CareBth.UpdateDLAsync(new SerCustomerCareBthUpdateDto { CareBthId = bth.Id, Status = "1", ContactDate = DateTime.Today, Remark = "Đã chúc mừng" }, "VNN054", "dl");
        Assert.Equal(200, okBth.HttpStatus);
        Assert.Equal(404, (await env.CareBth.UpdateDLAsync(new SerCustomerCareBthUpdateDto { CareBthId = bth.Id, Status = "1", ContactDate = DateTime.Today }, "VNN001", "dl")).HttpStatus);

        // Mace: UpdateDL ("1") + cross-dealer 404
        var mace = await env.Db.SerCustomerCareMaces.FirstAsync(x => x.DealerCode == "VNN054");
        var okMace = await env.CareMace.UpdateDLAsync(new SerCustomerCareMaceUpdateDto { MaceId = mace.Id, Status = "1", ApointDate = DateTime.Today.AddDays(2), ContactDate = DateTime.Today, Remark = "Đã hẹn" }, "VNN054", "dl");
        Assert.Equal(200, okMace.HttpStatus);
        Assert.Equal("1", Prop<string>(okMace.Data!, "status"));
        Assert.Equal(404, (await env.CareMace.GetByIdAsync(mace.Id, "VNN001")).HttpStatus);
    }

    [Fact]
    public async Task Video_And_ModelAudImage_HQGuard_AntiWipe_And_Validation()
    {
        using var env = CreateEnv();
        var vidCtrl = new SerMstFilePathVideoApiController(env.VideoSvc) { ControllerContext = DealerContext("VNN054") };
        var audCtrl = new SerMstModelAudImageApiController(env.AudImgSvc) { ControllerContext = DealerContext("VNN054") };

        // DL blocked 403 on Create/Update/Delete
        Assert.Equal(403, Assert.IsType<ObjectResult>(await vidCtrl.Create(new SerMstFilePathVideoDto())).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await vidCtrl.Update(new SerMstFilePathVideoDto())).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await vidCtrl.Delete("VID_RECEPTION_01")).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await audCtrl.Create(new SerMstModelAudImageDto())).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await audCtrl.Update(new SerMstModelAudImageDto())).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await audCtrl.Delete("ACCENT", "EXTERIOR")).StatusCode);

        // Video: Create, duplicate code 409, duplicate IdxView 409, anti-wipe Update, Delete
        var badVid = await env.VideoSvc.CreateAsync(new SerMstFilePathVideoDto { FilePathVideoCode = "VID_NEW", FilePathVideoName = "Test" }, "hq");
        Assert.Equal(400, badVid.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Mst_FilePathVideo_Create_IdxViewIsEmpty", badVid.ErrorCode);

        var okVid = await env.VideoSvc.CreateAsync(new SerMstFilePathVideoDto { FilePathVideoCode = "VID_NEW", FilePathVideoName = "Video mới", FilePathVideo = "/v.mp4", IdxView = 99 }, "hq");
        Assert.Equal(200, okVid.HttpStatus);
        Assert.Equal(409, (await env.VideoSvc.CreateAsync(new SerMstFilePathVideoDto { FilePathVideoCode = "VID_NEW", FilePathVideoName = "Dup", IdxView = 100 }, "hq")).HttpStatus);

        var updVid = await env.VideoSvc.UpdateAsync(new SerMstFilePathVideoDto { FilePathVideoCode = "VID_NEW", Remark = "Updated" }, "hq");
        Assert.Equal(200, updVid.HttpStatus);
        Assert.Equal("/v.mp4", Prop<string>(updVid.Data!, "filePathVideo"));
        var badIdxVid = await env.VideoSvc.UpdateAsync(new SerMstFilePathVideoDto { FilePathVideoCode = "VID_NEW", IdxView = 0 }, "hq");
        Assert.Equal(400, badIdxVid.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Mst_FilePathVideo_Update_IdxViewIsEmpty", badIdxVid.ErrorCode);
        Assert.Equal(200, (await env.VideoSvc.DeleteAsync("VID_NEW")).HttpStatus);

        // ModelAudImage: Create, duplicate 409, anti-wipe Update, Delete
        var okAud = await env.AudImgSvc.CreateAsync(new SerMstModelAudImageDto { ModelCode = "CRETA", ReceptionFAudType = "EXTERIOR", FilePath = "/creta.png" }, "hq");
        Assert.Equal(200, okAud.HttpStatus);
        Assert.Equal(409, (await env.AudImgSvc.CreateAsync(new SerMstModelAudImageDto { ModelCode = "CRETA", ReceptionFAudType = "EXTERIOR" }, "hq")).HttpStatus);
        var updAud = await env.AudImgSvc.UpdateAsync(new SerMstModelAudImageDto { ModelCode = "CRETA", ReceptionFAudType = "EXTERIOR", Remark = "Keep path" }, "hq");
        Assert.Equal(200, updAud.HttpStatus);
        Assert.Equal("/creta.png", Prop<string>(updAud.Data!, "filePath"));
        Assert.Equal(200, (await env.AudImgSvc.DeleteAsync("EXTERIOR", "CRETA")).HttpStatus);
    }

    [Fact]
    public async Task ReceptionF_And_CarUpdateWarrantyDate_Scoping_And_Validations()
    {
        using var env = CreateEnv();
        var recCtrl = new SerReceptionFApiController(env.ReceptionSvc) { ControllerContext = DealerContext("VNN054") };
        var warCtrl = new SerCarUpdateWarrantyDateApiController(env.CarWarrantySvc) { ControllerContext = DealerContext("VNN054") };

        // 403 on HQ endpoints
        Assert.Equal(403, Assert.IsType<ObjectResult>(await recCtrl.SearchHQ(null, null, null, null, null)).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await recCtrl.PrintHQ("PTN-VNN054-261205-001", null)).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await recCtrl.ExportHQ(null, null, null, null, null)).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await warCtrl.UpdateHQ(new SerCarWarrantyDateBatchDto())).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await warCtrl.ImportExcelHQ(new SerCarWarrantyDateBatchDto())).StatusCode);

        // ReceptionF GetROForCreateDL: empty 400 (ErrCarSv), valid P -> 200, status A (cross-dealer or A) -> 400/404, Delete with RONo -> 409 ExistRONotDelete
        var emptyRec = await env.ReceptionSvc.GetROForCreateDLAsync("", "VNN054");
        Assert.Equal(400, emptyRec.HttpStatus);
        Assert.Equal("ErrCarSv.SerReceptionF_GetROForCreateDL_ReceptionFNoEmpty", emptyRec.ErrorCode);
        var roReady = await env.ReceptionSvc.GetROForCreateDLAsync("PTN-VNN054-261205-001", "VNN054");
        Assert.Equal(200, roReady.HttpStatus);
        Assert.Equal(404, (await env.ReceptionSvc.GetROForCreateDLAsync("PTN-VNN054-261205-001", "VNN001")).HttpStatus);
        Assert.Equal(400, (await env.ReceptionSvc.GetROForCreateDLAsync("PTN-VNN001-261205-001", "VNN001")).HttpStatus);

        var recCreate = await env.ReceptionSvc.CreateDLAsync(new SerReceptionFCreateDto { ReceptionFNo = "PTN-VNN054-DEL-01", RONo = "RO-LOCK-1" }, "VNN054", "dl");
        Assert.Equal(200, recCreate.HttpStatus);
        var recLockDel = await env.ReceptionSvc.DeleteDLAsync("PTN-VNN054-DEL-01", "VNN054");
        Assert.Equal(409, recLockDel.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_ReceptionF_DeleteX_ExistRONotDelete", recLockDel.ErrorCode);
        Assert.Equal(200, (await env.ReceptionSvc.PrintAsync("PTN-VNN054-DEL-01", "VNN054", true)).HttpStatus);
        Assert.True((await env.ReceptionSvc.SearchAsync("DEL-01", "VNN054", null, null, null, true, 0, 10)).ItemCount >= 1);

        // CarUpdateWarrantyDate: future date -> 400, DateBuyCar > WarrantyRegistrationDate -> 400, missing VIN -> 404, HQ & DL update -> 200, DL cross-dealer -> 404
        var car = await env.Db.Cars.FirstAsync(c => c.DealerCode == "VNN054");
        car.DateBuyCar = new DateTime(2025, 6, 1);
        await env.Db.SaveChangesAsync();
        var earlyReg = await env.CarWarrantySvc.UpdateHQAsync(new SerCarWarrantyDateBatchDto
        {
            Lst_Ser_Car = [new SerCarWarrantyDateItemDto { FrameNo = car.Vin, WarrantyRegistrationDate = "2025-05-01" }]
        }, "hq");
        Assert.Equal(400, earlyReg.HttpStatus);
        Assert.Equal("ErridNCarService.Ser_Car_HTCUpdateWarrantyDate_InvalidWarrantyRegistrationDate", earlyReg.ErrorCode);

        var futureRes = await env.CarWarrantySvc.UpdateHQAsync(new SerCarWarrantyDateBatchDto
        {
            Lst_Ser_Car = [new SerCarWarrantyDateItemDto { FrameNo = car.Vin, WarrantyRegistrationDate = DateTime.Today.AddDays(5).ToString("yyyy-MM-dd") }]
        }, "hq");
        Assert.Equal(400, futureRes.HttpStatus);

        var okHq = await env.CarWarrantySvc.UpdateHQAsync(new SerCarWarrantyDateBatchDto
        {
            Lst_Ser_Car = [new SerCarWarrantyDateItemDto { FrameNo = car.Vin, WarrantyRegistrationDate = "2026-01-10" }]
        }, "hq");
        Assert.Equal(200, okHq.HttpStatus);

        var okDl = await env.CarWarrantySvc.UpdateDLAsync(new SerCarWarrantyDateBatchDto
        {
            Lst_Ser_Car = [new SerCarWarrantyDateItemDto { FrameNo = car.Vin, WarrantyRegistrationDate = "2026-01-11" }]
        }, "VNN054", "dl");
        Assert.Equal(200, okDl.HttpStatus);

        var crossDl = await env.CarWarrantySvc.UpdateDLAsync(new SerCarWarrantyDateBatchDto
        {
            Lst_Ser_Car = [new SerCarWarrantyDateItemDto { FrameNo = car.Vin, WarrantyRegistrationDate = "2026-01-11" }]
        }, "VNN001", "dl");
        Assert.Equal(404, crossDl.HttpStatus);
    }

    [Fact]
    public async Task PartOO_PartSP_SharePart_And_WarrantyTypePhotoType_Work()
    {
        using var env = CreateEnv();

        // PartOO: SoLuongNo <= 0 -> 400; SoLuongTra > SoLuongNo -> 400; CreateDL -> 200; UpdateDL anti-wipe -> 200; cross-dealer -> 404
        var zeroOo = await env.PartOoSvc.CreateDLAsync(new SerPartOODto { OOPlateNo = "30A-55555", PartCode = "PT001", SoLuongNo = 0 }, "VNN054", "dl");
        Assert.Equal(400, zeroOo.HttpStatus);
        Assert.Equal("ErridNCarService.Ser_Part_OO_Create_Invalid_SoLuongNo01", zeroOo.ErrorCode);
        var badOo = await env.PartOoSvc.CreateDLAsync(new SerPartOODto
        {
            OOPlateNo = "30A-55555", PartCode = "PT001", SoLuongNo = 2, SoLuongTra = 3
        }, "VNN054", "dl");
        Assert.Equal(400, badOo.HttpStatus);
        Assert.Equal("ErridNCarService.SerPartOO_CreateDL_SoLuongTraSmallerThanSoLuongNo", badOo.ErrorCode);

        var okOo = await env.PartOoSvc.CreateDLAsync(new SerPartOODto
        {
            OOPlateNo = "30A-55555", PartCode = "PT001", SoLuongNo = 5, SoLuongTra = 1, CVDV = "Nam"
        }, "VNN054", "dl");
        Assert.Equal(200, okOo.HttpStatus);
        var updOo = await env.PartOoSvc.UpdateDLAsync(new SerPartOODto
        {
            OOPlateNo = "30A-55555", PartCode = "PT001", SoLuongTra = 3
        }, "VNN054", "dl");
        Assert.Equal(200, updOo.HttpStatus);
        Assert.Equal("Nam", Prop<string>(updOo.Data!, "cvdv"));
        Assert.Equal(404, (await env.PartOoSvc.GetByKeyAsync("VNN001", "30A-55555", "PT001")).HttpStatus);

        // PartSP CreateDL: duplicate PartID -> 400; Qty > (InStock - Min) -> 400; valid -> 200 updates SPSharePartDetail
        var sp = await env.Db.SerMstPartSPs.FirstAsync(x => x.DealerCode == "VNN054");
        var dupShare = await env.PartSpSvc.CreateDLAsync(new SerMstPartSPCreateDto
        {
            Lst_SP_SharePart_Detail = [new SerMstPartSPShareItemDto { PartID = sp.PartID, QuantityShare = 1 }, new SerMstPartSPShareItemDto { PartID = sp.PartID, QuantityShare = 1 }]
        }, "VNN054", "dl");
        Assert.Equal(400, dupShare.HttpStatus);
        Assert.Equal("ErridNCarService.SP_SharePart_Create_DuplicateKeyDetail", dupShare.ErrorCode);
        var badShare = await env.PartSpSvc.CreateDLAsync(new SerMstPartSPCreateDto
        {
            Lst_SP_SharePart_Detail = [new SerMstPartSPShareItemDto { PartID = sp.PartID, QuantityShare = sp.InStockQuantity + 10 }]
        }, "VNN054", "dl");
        Assert.Equal(400, badShare.HttpStatus);
        Assert.Equal("ErridNCarService.SerMstPartSP_CreateDL_InvalidQuantityShare", badShare.ErrorCode);

        var okShare = await env.PartSpSvc.CreateDLAsync(new SerMstPartSPCreateDto
        {
            Lst_SP_SharePart_Detail = [new SerMstPartSPShareItemDto { PartID = sp.PartID, QuantityShare = 3, Remark = "Chia sẻ mới" }]
        }, "VNN054", "dl");
        Assert.Equal(200, okShare.HttpStatus);
        var sharedPage = await env.SharePartSvc.SearchAsync(sp.PartCode, null, "VNN054", false, 0, 10);
        Assert.True(sharedPage.ItemCount >= 1);
        Assert.NotEmpty(await env.SharePartSvc.GetDealerAsync());

        // SerMSTROWarrantyTypePhotoType: empty -> 400 (ErrCarSv); XM+W -> ROWTID=4 with photo types
        var badWt = await env.WarrantyPhotoSvc.GetByROWTIDAsync("", null, null);
        Assert.Equal(400, badWt.HttpStatus);
        Assert.Equal("ErrCarSv.SerMSTROWarrantyTypePhotoTypeGetByROWTID_ROWTIDInvalid", badWt.ErrorCode);

        var okWt = await env.WarrantyPhotoSvc.GetByROWTIDAsync(null, "XM", "W");
        Assert.Equal(200, okWt.HttpStatus);
        var list = Prop<List<JsonElement>>(okWt.Data!, "dataList");
        Assert.NotEmpty(list);
    }
}
