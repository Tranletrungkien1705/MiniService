using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>
/// Unit tests Wave 7: 8 controllers mới
/// (DlrMstDealerContractFormPrint, FileSvFile, JDPMstJDPowerTerm, MapSGSO, MapSGSU,
///  MstCarModelStd, MstDealerBankAccount, MstDealer) + xác nhận 3 mục vá Audit Wave 6.
/// </summary>
public class Wave7CanonicalTests
{
    private sealed record TestEnv(
        AppDbContext Db,
        SqliteConnection Cn,
        DlrMstDealerContractFormPrintService FormPrintSvc,
        FileSvFileService FileSvc,
        JDPMstJDPowerTermService JdpSvc,
        MapSGSOService MapSoSvc,
        MapSGSUService MapSuSvc,
        MstCarModelStdService ModelStdSvc,
        MstDealerBankAccountService BankSvc,
        MstDealerService DealerSvc) : IDisposable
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
            new DlrMstDealerContractFormPrintService(db),
            new FileSvFileService(db),
            new JDPMstJDPowerTermService(db),
            new MapSGSOService(db),
            new MapSGSUService(db),
            new MstCarModelStdService(db),
            new MstDealerBankAccountService(db),
            new MstDealerService(db));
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
    public async Task DlrMstDealerContractFormPrint_Guards_And_PartialSave()
    {
        using var env = CreateEnv();

        var types = await env.FormPrintSvc.GetAllPrintTypeAsync();
        Assert.True(types.ItemCount >= 3);

        // Negative guards
        Assert.Equal("ErridNDMSSales.Mst_TempPrintGroup_Import_InvalidFile",
            (await env.FormPrintSvc.SaveAsync(new DlrMstDealerContractFormPrintSaveDto { TempPrint = "TP1", TempPrintType = "RO_PRINT", FileName = "bad.pdf" }, "tester")).ErrorCode);
        Assert.Equal("ErridNDMSSales.Dlr_Mst_DealerContractFormPrint_Save_InvalidTempPrint",
            (await env.FormPrintSvc.SaveAsync(new DlrMstDealerContractFormPrintSaveDto { TempPrint = "", TempPrintType = "RO_PRINT" }, "tester")).ErrorCode);
        Assert.Equal("ErridNDMSSales.Mst_TempPrintType_CheckDB_TempPrintTypeNotFound",
            (await env.FormPrintSvc.SaveAsync(new DlrMstDealerContractFormPrintSaveDto { TempPrint = "TP-X", TempPrintType = "NOT_EXIST" }, "tester")).ErrorCode);

        // Positive Save + Partial PUT anti-wipe
        var crt = await env.FormPrintSvc.SaveAsync(new DlrMstDealerContractFormPrintSaveDto
        {
            TempPrint = "TP-W7-01",
            DealerCode = "VNN054",
            TempPrintType = "RO_PRINT",
            TempPrintName = "Mẫu W7",
            Remark = "Ghi chú gốc",
            TempPrintBody = "{\"outputFormat\":\"pdf\"}"
        }, "tester");
        Assert.True(crt.Ok);

        var partial = await env.FormPrintSvc.SaveAsync(new DlrMstDealerContractFormPrintSaveDto
        {
            TempPrint = "TP-W7-01",
            DealerCode = "VNN054",
            TempPrintType = "RO_PRINT",
            TempPrintName = "Mẫu W7 Đã Sửa",
            Remark = null,
            TempPrintBody = null
        }, "tester");
        Assert.True(partial.Ok);
        Assert.Equal("Ghi chú gốc", Prop<string>(partial.Data!, "remark"));

        var grp = await env.FormPrintSvc.CreateTempPrintGroupAsync(new MstTempPrintGroupSaveDto
        {
            TempPrintType = "QUOTATION",
            DealerCode = "VNN054",
            TempGrpPrintBody = "{\"ok\":true}",
            FileName = "group.rtmpl"
        }, "tester");
        Assert.True(grp.Ok);
    }

    [Fact]
    public async Task FileSvFile_CreateLocal_Search_AntiWipe_And_SoftDelete()
    {
        using var env = CreateEnv();

        Assert.Equal("ErrCarSv.FileSvFile_CreateLocal_InvalidInput",
            (await env.FileSvc.CreateLocalAsync(null, "tester")).ErrorCode);
        Assert.Equal("ErrCarSv.FileSvFile_CreateLocal_InvalidInput",
            (await env.FileSvc.CreateLocalAsync(new FileSvFileRqDto { FileSv_File = new FileSvFileDto { FileFullName = "" } }, "tester")).ErrorCode);

        var crt = await env.FileSvc.CreateLocalAsync(new FileSvFileRqDto
        {
            FileSv_File = new FileSvFileDto
            {
                FileId = "FS-W7-01",
                FileFullName = "hop-dong-w7.pdf",
                RefNo = "RO-W7-99",
                RefType = "SER_RO",
                FileContent = "BASE64DATA"
            }
        }, "tester");
        Assert.True(crt.Ok);

        // Partial update keeps RefNo & FileContent
        var upd = await env.FileSvc.UpdateAsync(new FileSvFileDto
        {
            FileId = "FS-W7-01",
            FileFullName = "hop-dong-w7-v2.pdf"
        }, "tester");
        Assert.True(upd.Ok);
        Assert.Equal("RO-W7-99", Prop<string>(upd.Data!, "refNo"));
        Assert.Equal("BASE64DATA", Prop<string>(upd.Data!, "fileContent"));

        // Search LIKE
        var srch = await env.FileSvc.SearchAsync(null, "W7-99", null, "w7-v2", "0", 0, 10);
        Assert.Equal(1, srch.ItemCount);

        // Soft delete
        var del = await env.FileSvc.DeleteAsync("FS-W7-01", "tester");
        Assert.True(del.Ok);
        var srchAfter = await env.FileSvc.SearchAsync(null, "W7-99", null, null, "0", 0, 10);
        Assert.Equal(0, srchAfter.ItemCount);
    }

    [Fact]
    public async Task JDPMstJDPowerTerm_Create_AutoDeactivateOld_Update_Import_And_Guards()
    {
        using var env = CreateEnv();

        // Negative guards
        Assert.Equal("ErrCarSv.JDP_Mst_JDPowerTerm_Create_InvalidJDPTermCodeLength",
            (await env.JdpSvc.CreateHQAsync(new JdpTermRqDto { JDP_Mst_JDPowerTerm = new JdpTermHeaderDto { JDPTermCode = "AB", JDPTermName = "ValidName" } }, "htc")).ErrorCode);
        Assert.Equal("ErrCarSv.JDP_Mst_JDPowerTerm_Create_InvalidJDPTermNameLength",
            (await env.JdpSvc.CreateHQAsync(new JdpTermRqDto { JDP_Mst_JDPowerTerm = new JdpTermHeaderDto { JDPTermCode = "JDP-W7", JDPTermName = "AB" } }, "htc")).ErrorCode);
        Assert.Equal("ErrCarSv.JDP_Mst_JDPowerTerm_Create_InvalidDate",
            (await env.JdpSvc.CreateHQAsync(new JdpTermRqDto
            {
                JDP_Mst_JDPowerTerm = new JdpTermHeaderDto { JDPTermCode = "JDP-W7", JDPTermName = "Khao sat W7", JDPStartDate = new DateTime(2026, 5, 1), JPDEndDate = new DateTime(2026, 4, 1) },
                Lst_JDP_Mst_JDPowerTermDtl = []
            }, "htc")).ErrorCode);
        Assert.Equal("ErrCarSv.JDP_Mst_JDPowerTerm_Create_Input_VIN_InvalidVINLength",
            (await env.JdpSvc.CreateHQAsync(new JdpTermRqDto
            {
                JDP_Mst_JDPowerTerm = new JdpTermHeaderDto { JDPTermCode = "JDP-W7", JDPTermName = "Khao sat W7", JDPStartDate = new DateTime(2026, 1, 1), JPDEndDate = new DateTime(2026, 12, 31) },
                Lst_JDP_Mst_JDPowerTermDtl = [new JdpTermDtlDto { VIN = "SHORTVIN" }]
            }, "htc")).ErrorCode);

        // Positive CreateHQ turns old JDP-2026-Q1 inactive ("0")
        var crt = await env.JdpSvc.CreateHQAsync(new JdpTermRqDto
        {
            JDP_Mst_JDPowerTerm = new JdpTermHeaderDto
            {
                JDPTermCode = "JDP-2026-Q2",
                JDPTermName = "Khao sat Q2 2026",
                JDPStartDate = new DateTime(2026, 4, 1),
                JPDEndDate = new DateTime(2026, 6, 30)
            },
            Lst_JDP_Mst_JDPowerTermDtl = [new JdpTermDtlDto { VIN = "RLHXXAC0000000777" }]
        }, "htc");
        Assert.True(crt.Ok);
        var oldTerm = await env.Db.JdpMstJDPowerTerms.AsNoTracking().FirstAsync(x => x.JDPTermCode == "JDP-2026-Q1");
        Assert.Equal("0", oldTerm.FlagActive);

        // UpdateHQ trying to re-activate JDP-2026-Q1 while JDP-2026-Q2 is active -> ExistJDPActive
        var reactivateOld = await env.JdpSvc.UpdateHQAsync(new JdpTermRqDto
        {
            JDP_Mst_JDPowerTerm = new JdpTermHeaderDto { JDPTermCode = "JDP-2026-Q1", FlagActive = "1" }
        }, "htc");
        Assert.False(reactivateOld.Ok);
        Assert.Equal("ErrCarSv.JDP_Mst_JDPowerTerm_Update_ExistJDPActive", reactivateOld.ErrorCode);

        // Partial UpdateHQ (Lst_JDP_Mst_JDPowerTermDtl == null) keeps VINs
        var updPartial = await env.JdpSvc.UpdateHQAsync(new JdpTermRqDto
        {
            JDP_Mst_JDPowerTerm = new JdpTermHeaderDto { JDPTermCode = "JDP-2026-Q2", JDPTermName = "Khao sat Q2 New" },
            Lst_JDP_Mst_JDPowerTermDtl = null
        }, "htc");
        Assert.True(updPartial.Ok);
        Assert.Single(Prop<List<JsonElement>>(updPartial.Data!, "lst_JDP_Mst_JDPowerTermDtl"));

        // Import negative
        Assert.Equal("ErrCarSv.JDP_Mst_JDPowerTerm_Import_InvalidExcelFileEmpty", env.JdpSvc.ValidateImport([]).ErrorCode);
        Assert.Equal("ErrCarSv.JDP_Mst_JDPowerTerm_Import_InvalidVIN", env.JdpSvc.ValidateImport([new JdpTermDtlDto { VIN = "BAD" }]).ErrorCode);

        // DeleteHQ
        var del = await env.JdpSvc.DeleteHQAsync("JDP-2026-Q2");
        Assert.True(del.Ok);
    }

    [Fact]
    public async Task MapSGSO_And_MapSGSU_ScopeDL_And_Save()
    {
        using var env = CreateEnv();

        // Negative guards
        Assert.Equal("ErrCarSv.Ser_SysGetMapSysGroupSysObject_DL",
            (await env.MapSoSvc.GetByGroupCodeAsync("", "VNN054", isHq: false)).ErrorCode);
        Assert.Equal("ErrCarSv.Ser_SysGetMapSysGroupSysUser_DL",
            (await env.MapSuSvc.GetByGroupCodeAsync("", "VNN054", isHq: false)).ErrorCode);

        // MapSGSO Get + Save
        var soBefore = await env.MapSoSvc.GetByGroupCodeAsync("GRP_SA_VNN054", "VNN054", isHq: false);
        Assert.True(soBefore.Ok);
        Assert.NotEmpty(Prop<List<JsonElement>>(soBefore.Data!, "lst_Sys_ObjectNotMap"));

        var soSave = await env.MapSoSvc.SaveAsync(new MapSGSOSaveRqDto
        {
            GroupCode = "GRP_SA_VNN054",
            DealerCode = "VNN054",
            Lst_Map_SG_SO = [new MapSGSOItemDto { ObjectCode = "MNU_RO_LIST" }, new MapSGSOItemDto { ObjectCode = "MNU_INV_STOCKOUT" }]
        }, "admin", isHq: false);
        Assert.True(soSave.Ok);
        Assert.Equal(2, Prop<List<JsonElement>>(soSave.Data!, "lst_Map_SG_SO").Count);

        // MapSGSU Get + Save
        var suSave = await env.MapSuSvc.SaveAsync(new MapSGSUSaveRqDto
        {
            GroupCode = "GRP_SA_VNN054",
            DealerCode = "VNN054",
            Lst_Map_SG_SU = [new MapSGSUItemDto { UserCode = "cvdv01@vnn054.vn" }, new MapSGSUItemDto { UserCode = "thukho@vnn054.vn" }]
        }, "admin", isHq: false);
        Assert.True(suSave.Ok);
        Assert.Equal(2, Prop<List<JsonElement>>(suSave.Data!, "lst_Map_SG_SU").Count);
    }

    [Fact]
    public async Task MstCarModelStd_CRUD_ColsUpd_Import_And_Guards()
    {
        using var env = CreateEnv();

        Assert.Equal("ErrCarSv.Mst_CarModelStd_Create_InvalidModelCode",
            (await env.ModelStdSvc.CreateAsync(new MstCarModelStdDto { ModelCode = "", ModelName = "X" }, "t")).ErrorCode);
        Assert.Equal("ErrCarSv.Mst_CarModelStd_CheckDB_ModelCodeExist",
            (await env.ModelStdSvc.CreateAsync(new MstCarModelStdDto { ModelCode = "ACCENT", ModelName = "Dup" }, "t")).ErrorCode);

        var crt = await env.ModelStdSvc.CreateAsync(new MstCarModelStdDto
        {
            ModelCode = "PALISADE",
            ModelName = "Hyundai Palisade",
            Remark = "SUV 7 chỗ"
        }, "t");
        Assert.True(crt.Ok);

        // Update với ColsUpd="ModelName" giữ nguyên Remark
        var upd = await env.ModelStdSvc.UpdateAsync(new MstCarModelStdDto
        {
            ModelCode = "PALISADE",
            ModelName = "Hyundai Palisade V2",
            Remark = "Không được ghi đè"
        }, "ModelName", "t");
        Assert.True(upd.Ok);
        Assert.Equal("SUV 7 chỗ", Prop<string>(upd.Data!, "remark"));

        // Search LIKE
        var srch = await env.ModelStdSvc.SearchAsync("PALI", "Palisade V2", "1", 0, 10);
        Assert.Equal(1, srch.ItemCount);

        // Import negative duplicate
        Assert.Equal("ErrCarSv.Mst_CarModelStd_Import_InvalidDuplicate",
            (await env.ModelStdSvc.ImportExcelAsync([
                new MstCarModelStdDto { ModelCode = "IONIQ5", ModelName = "Ioniq 5" },
                new MstCarModelStdDto { ModelCode = "IONIQ5", ModelName = "Ioniq 5 Dup" }
            ], "t")).ErrorCode);

        var del = await env.ModelStdSvc.DeleteAsync("PALISADE");
        Assert.True(del.Ok);
    }

    [Fact]
    public async Task MstDealerBankAccount_And_MstDealer_CanonicalFilters()
    {
        using var env = CreateEnv();

        // BankAccount
        var activeAccs = await env.BankSvc.GetAllActiveAsync("VNN054");
        Assert.True(activeAccs.ItemCount >= 2);
        Assert.Equal(1, Prop<int>(activeAccs.Items[0], "idx"));
        Assert.Equal("ErrHTC.Mst_DealerBankAccount_IsNotFound",
            (await env.BankSvc.GetByAccountAsync("VNN054", "000000")).ErrorCode);

        // MstDealer
        var ofHtc = await env.DealerSvc.GetAllDealerOfHTCAsync();
        Assert.DoesNotContain(ofHtc.Items, x => Prop<string>(x, "dealerCode") == "HTC");
        Assert.Contains(ofHtc.Items, x => Prop<string>(x, "dealerCode") == "VNN054");

        var staff = await env.DealerSvc.GetAllWarrantyStaffInChargeHQAsync();
        Assert.True(staff.ItemCount >= 2);

        var saved = await env.DealerSvc.SaveAsync(new MstDealerDto
        {
            DealerCode = "VNN054",
            Remark = "Đã cập nhật ghi chú W7"
        }, "htc");
        Assert.True(saved.Ok);
        Assert.Equal("Hyundai Giải Phóng", Prop<string>(saved.Data!, "dealerName"));
    }

    [Fact]
    public async Task AuditW6_All3Fixes_Verified()
    {
        using var env = CreateEnv();

        // 1. DlrPDIRequest: VIN < 6 ký tự không crash ArgumentOutOfRangeException + Export xuất cả trạng thái khác "A"
        var pdiSvc = new DlrPDIRequestService(env.Db);
        env.Db.DlrPDIRequests.Add(new DlrPDIRequest
        {
            DealerCode = "VNN054", DlrPDIReqNo = "PDI-SHORT-VIN", DlrPDIReqStatus = "A",
            Details = [new DlrPDIRequestDtl { DlrPDIReqNo = "PDI-SHORT-VIN", VIN = "V123", DlrPDIReqDtlStatus = "A" }]
        });
        env.Db.DlrPDIRequests.Add(new DlrPDIRequest
        {
            DealerCode = "VNN054", DlrPDIReqNo = "PDI-PEND-EXP", DlrPDIReqStatus = "P"
        });
        await env.Db.SaveChangesAsync();

        var shortVinRes = await pdiSvc.GetROForCreateDLAsync("PDI-SHORT-VIN", "V123", "VNN054");
        Assert.True(shortVinRes.Ok);
        var expAll = await pdiSvc.BuildExportCsvAsync("VNN054", null, null, null, null, null, null, isHq: false, isWh: false);
        Assert.Contains("PDI-PEND-EXP", expAll);

        // 2. MstBOM: SearchAsync dùng exact == cho BOMCode (partial "BD20K" -> 0; exact "BOM-BD20K" -> 1)
        var bomSvc = new MstBOMService(env.Db);
        Assert.Equal(0, (await bomSvc.SearchAsync("BD20K", null, null, 0, 10)).ItemCount);
        Assert.Equal(1, (await bomSvc.SearchAsync("BOM-BD20K", null, null, 0, 10)).ItemCount);

        // 3. ROSearchInfo: flagChoSua == "1" chỉ trả Printed/HasRO, KHÔNG trả ROStatus.Created ("CRT")
        var roSvc = new ROSearchInfoService(env.Db);
        var car = await env.Db.Cars.AsNoTracking().FirstAsync();
        env.Db.ROs.Add(new RepairOrder
        {
            Code = "RO-CRT-ONLY", DealerCode = "VNN054", CarId = car.Id, CustomerId = car.CustomerId,
            Status = ROStatus.Created, PlateNo = car.Plate, CreatedAt = DateTime.Now
        });
        await env.Db.SaveChangesAsync();

        var choSua = await roSvc.SearchAsync("VNN054", null, null, null, null, null,
            "1", "0", "0", "0", "0", "0", "0", "0", isWh: false, 0, 50);
        Assert.DoesNotContain(choSua.Items, x => Prop<string>(x, "roNo") == "RO-CRT-ONLY");
    }
}
