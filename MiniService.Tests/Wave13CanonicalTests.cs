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
/// Unit &amp; Integration tests Wave 13 (8 controllers mới):
/// SerCusDebitPayment, SerInsuranceDebitPayment, SerSupplierDebitPayment, SerPayment,
/// TSTMstPartType, TSTMstPartGroup, TSTMstPart, TSTMstExchangeUnit.
/// </summary>
public class Wave13CanonicalTests
{
    private sealed record TestEnv(
        AppDbContext Db,
        SqliteConnection Cn,
        SerCusDebitPaymentService CusPaySvc,
        SerInsuranceDebitPaymentService InsPaySvc,
        SerSupplierDebitPaymentService SupPaySvc,
        SerPaymentService PayReportSvc,
        TSTMstPartTypeService PartTypeSvc,
        TSTMstPartGroupService PartGroupSvc,
        TSTMstPartService TstPartSvc,
        TSTMstExchangeUnitService ExchangeSvc) : IDisposable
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
            new SerCusDebitPaymentService(db),
            new SerInsuranceDebitPaymentService(db),
            new SerSupplierDebitPaymentService(db),
            new SerPaymentService(db),
            new TSTMstPartTypeService(db),
            new TSTMstPartGroupService(db),
            new TSTMstPartService(db),
            new TSTMstExchangeUnitService(db));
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
    public async Task SerCusDebitPayment_FIFO_AntiWipe_Validation_And_CrossDealer()
    {
        using var env = CreateEnv();
        var cus = await env.Db.Customers.OrderBy(c => c.Id).FirstAsync();

        // Validation: PayPersonName > 100 -> 400
        var tooLongName = await env.CusPaySvc.CreateDLAsync(new SerDebitPaymentCreateDto
        {
            DealerCode = "VNN054", CusID = cus.Id, PaymentAmount = 100000m,
            PayDate = DateTime.Today, PayPersonName = new string('A', 101)
        }, "VNN054", "t");
        Assert.Equal(400, tooLongName.HttpStatus);
        Assert.Equal("ErrCarSv.SerCusDebitPayment_CreateDL_PayPersonName_IsMaxLength", tooLongName.ErrorCode);

        // Validation: PayPersonIDCardNo > 50 -> 400
        var tooLongCard = await env.CusPaySvc.CreateDLAsync(new SerDebitPaymentCreateDto
        {
            DealerCode = "VNN054", CusID = cus.Id, PaymentAmount = 100000m,
            PayDate = DateTime.Today, PayPersonIDCardNo = new string('9', 51)
        }, "VNN054", "t");
        Assert.Equal(400, tooLongCard.HttpStatus);
        Assert.Equal("ErrCarSv.SerCusDebitPayment_CreateDL_PayPersonIDCardNo_IsMaxLength", tooLongCard.ErrorCode);

        // CreateDL allocates SerPaymentDetail against seeded debit
        var crt = await env.CusPaySvc.CreateDLAsync(new SerDebitPaymentCreateDto
        {
            DealerCode = "vnn054", CusID = cus.Id, PaymentAmount = 250000m,
            PayDate = DateTime.Today, PayPersonName = "Nguyễn Thu", PayPersonIDCardNo = "012345678", Note = "Đợt 2"
        }, "VNN054", "t");
        Assert.Equal(200, crt.HttpStatus);
        var pid = Prop<int>(crt.Data!, "paymentID");
        var details = Prop<List<JsonElement>>(crt.Data!, "details");
        Assert.NotEmpty(details);

        // Partial PUT anti-wipe keeps PayPersonName and PayPersonIDCardNo when omitted
        var upd = await env.CusPaySvc.UpdateDLAsync(new SerDebitPaymentCreateDto
        {
            PaymentID = pid, DealerCode = "VNN054", Note = "Đợt 2 updated"
        }, "VNN054", "t2");
        Assert.Equal(200, upd.HttpStatus);
        Assert.Equal("Nguyễn Thu", Prop<string>(upd.Data!, "payPersonName"));
        Assert.Equal("Đợt 2 updated", Prop<string>(upd.Data!, "note"));

        // PrintDL & GetByCusIdDL
        Assert.Equal(200, (await env.CusPaySvc.PrintDLAsync(pid, "VNN054")).HttpStatus);
        Assert.Equal(200, (await env.CusPaySvc.GetByCusIdDLAsync(cus.Id, "VNN054")).HttpStatus);
        Assert.True((await env.CusPaySvc.SearchDLAsync("VNN054", null, null, "1", 0, 10)).ItemCount >= 1);

        // Cross-dealer HN001 blocked 404 on UpdateDL / DeleteDL / PrintDL / DeleteDebitDL
        var otherCtrl = new SerCusDebitPaymentApiController(env.CusPaySvc) { ControllerContext = DealerUserContext("HN001") };
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.UpdateDL(new SerDebitPaymentCreateDto { PaymentID = pid, DealerCode = "VNN054", Note = "Hack" }));
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.DeleteDL(pid, "VNN054"));
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.PrintDL(pid, "VNN054"));
        var seededDebit = await env.Db.SerCusDebits.FirstAsync(d => d.DebitType == "1" && d.DealerCode == "VNN054");
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.DeleteDebitDL(seededDebit.Id, "VNN054"));

        // Owner DeleteDL removes payment + SerPaymentDetail
        var del = await env.CusPaySvc.DeleteDLAsync(pid, "VNN054");
        Assert.Equal(200, del.HttpStatus);
        Assert.False(await env.Db.SerPaymentDetails.AnyAsync(pd => pd.PaymentID == pid));
    }

    [Fact]
    public async Task SerInsuranceDebitPayment_And_SerSupplierDebitPayment_CRUD_And_CrossDealer()
    {
        using var env = CreateEnv();
        var ins = await env.Db.SerInsurances.OrderBy(i => i.Id).FirstAsync();
        var sup = await env.Db.SerMstSuppliers.OrderBy(s => s.Id).FirstAsync();
        var insDealer = ins.DealerCode ?? "VNN054";
        var supDealer = sup.DealerCode ?? "VNN054";

        // Insurance debit payment lifecycle
        var insBad = await env.InsPaySvc.CreateDLAsync(new SerDebitPaymentCreateDto
        {
            DealerCode = insDealer, InsNo = ins.InsNo, PaymentAmount = 0m, PayDate = DateTime.Today
        }, insDealer, "t");
        Assert.Equal(400, insBad.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_CusDebit_ReceptAmountNotNumber", insBad.ErrorCode);

        var insCrt = await env.InsPaySvc.CreateDLAsync(new SerDebitPaymentCreateDto
        {
            DealerCode = insDealer, InsNo = ins.InsNo, PaymentAmount = 700000m, PayDate = DateTime.Today,
            PayPersonName = "Bảo hiểm A", Note = "Thu BH đợt 1"
        }, insDealer, "t");
        Assert.Equal(200, insCrt.HttpStatus);
        var insPid = Prop<int>(insCrt.Data!, "paymentID");
        Assert.Equal(200, (await env.InsPaySvc.GetByInsNoDLAsync(ins.InsNo, insDealer)).HttpStatus);
        Assert.True((await env.InsPaySvc.SearchDLAsync(insDealer, null, "1", 0, 10)).ItemCount >= 1);

        var insOtherCtrl = new SerInsuranceDebitPaymentApiController(env.InsPaySvc) { ControllerContext = DealerUserContext("OTHER_DL") };
        Assert.IsType<NotFoundObjectResult>(await insOtherCtrl.UpdateDL(new SerDebitPaymentCreateDto { PaymentID = insPid, Note = "Hack" }));
        Assert.IsType<NotFoundObjectResult>(await insOtherCtrl.DeleteDL(insPid, insDealer));

        // Supplier debit payment lifecycle
        var supCrt = await env.SupPaySvc.CreateDLAsync(new SerDebitPaymentCreateDto
        {
            DealerCode = supDealer, SupplierID = sup.Id, PaymentAmount = 900000m, PayDate = DateTime.Today,
            PayPersonName = "Kế toán NCC", Note = "Chi trả NCC đợt 1"
        }, supDealer, "t");
        Assert.Equal(200, supCrt.HttpStatus);
        var supPid = Prop<int>(supCrt.Data!, "paymentID");
        Assert.Equal(200, (await env.SupPaySvc.GetBySupplierIdDLAsync(sup.Id, supDealer)).HttpStatus);
        Assert.True((await env.SupPaySvc.SearchDLAsync(supDealer, null, "1", 0, 10)).ItemCount >= 1);

        var supOtherCtrl = new SerSupplierDebitPaymentApiController(env.SupPaySvc) { ControllerContext = DealerUserContext("OTHER_DL") };
        Assert.IsType<NotFoundObjectResult>(await supOtherCtrl.UpdateDL(new SerDebitPaymentCreateDto { PaymentID = supPid, Note = "Hack" }));
        Assert.IsType<NotFoundObjectResult>(await supOtherCtrl.DeleteDL(supPid, supDealer));

        // DeleteDebitDL on supplier debit
        var supDebit = await env.Db.SerCusDebits.FirstAsync(d => d.DebitType == "3" && d.DealerCode == supDealer);
        Assert.IsType<NotFoundObjectResult>(await supOtherCtrl.DeleteDebitDL(supDebit.Id, supDealer));
        // Nợ đã có phiếu chi thì chặn; hủy phiếu chi rồi mới xóa được
        Assert.Equal(400, (await env.SupPaySvc.DeleteDebitDLAsync(supDebit.Id, supDealer)).HttpStatus);
        Assert.Equal(200, (await env.SupPaySvc.DeleteDLAsync(supPid, supDealer)).HttpStatus);
        Assert.Equal(200, (await env.SupPaySvc.DeleteDebitDLAsync(supDebit.Id, supDealer)).HttpStatus);
    }

    [Fact]
    public async Task SerPayment_Search_Export_Print_And_DealerScope()
    {
        using var env = CreateEnv();

        // Missing PaymentDate -> 400 with exact ErrCarSv
        var bad = await env.PayReportSvc.SearchDLAsync("VNN054", null, null, null, 0, 10);
        Assert.Equal(400, bad.HttpStatus);
        Assert.Equal("ErrCarSv.SerPayment_SearchDL_InvalidPaymentDate", bad.ErrorCode);

        var ok = await env.PayReportSvc.SearchDLAsync("VNN054", DateTime.Today.AddDays(-7), DateTime.Today.AddDays(1), "1|2", 0, 10);
        Assert.Equal(200, ok.HttpStatus);
        var paged = Assert.IsType<SerPagedData<object>>(ok.Data);
        Assert.True(paged.ItemCount >= 1);

        var csv = await env.PayReportSvc.ExportSearchDLAsync("VNN054", DateTime.Today.AddDays(-7), DateTime.Today.AddDays(1), null);
        Assert.Equal(200, csv.HttpStatus);
        Assert.Contains("PaymentNo", System.Text.Encoding.UTF8.GetString(csv.Data!));

        var prn = await env.PayReportSvc.PrintDLAsync("VNN054", DateTime.Today.AddDays(-7), DateTime.Today.AddDays(1), null);
        Assert.Equal(200, prn.HttpStatus);

        // Cross-dealer scope prevents HN001 from seeing VNN054 rows even if passing dealerCode=VNN054
        var hnCtrl = new SerPaymentApiController(env.PayReportSvc) { ControllerContext = DealerUserContext("HN001") };
        var res = Assert.IsType<OkObjectResult>(await hnCtrl.SearchDL("VNN054", DateTime.Today.AddDays(-7), DateTime.Today.AddDays(1), null));
        var dataPaged = Prop<JsonElement>(res.Value!, "data");
        Assert.Equal(0, dataPaged.GetProperty("itemCount").GetInt32());
    }

    [Fact]
    public async Task TSTMstPartType_And_TSTMstPartGroup_Search_Active_And_HQGuard()
    {
        using var env = CreateEnv();
        var dlCtx = DealerUserContext("VNN054");

        // Search
        Assert.True((await env.PartTypeSvc.SearchAsync(null, "Phụ tùng", "1", 0, 10)).ItemCount >= 1);
        Assert.True((await env.PartGroupSvc.SearchAsync(null, "Động cơ", "1", 0, 10)).ItemCount >= 1);
        Assert.Equal(200, (await env.PartGroupSvc.GetAllActiveAsync()).HttpStatus);

        // Dealer blocked 403 on HQ Save/Delete
        var ptCtrl = new TSTMstPartTypeApiController(env.PartTypeSvc) { ControllerContext = dlCtx };
        Assert.Equal(403, Assert.IsType<ObjectResult>(await ptCtrl.SaveHQ(new TSTMstPartTypeDto { TypeCode = "NEW_T", TypeName = "Test" })).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await ptCtrl.DeleteHQ("PT_CH")).StatusCode);

        var pgCtrl = new TSTMstPartGroupApiController(env.PartGroupSvc) { ControllerContext = dlCtx };
        Assert.Equal(403, Assert.IsType<ObjectResult>(await pgCtrl.SaveHQ(new TSTMstPartGroupDto { GroupCode = "NEW_G", GroupName = "Test" })).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await pgCtrl.DeleteHQ("DC")).StatusCode);

        // HQ Save & Delete succeed
        Assert.Equal(200, (await env.PartTypeSvc.SaveHQAsync(new TSTMstPartTypeDto { TypeCode = "TEST_T", TypeName = "Test Type" }, "hq")).HttpStatus);
        Assert.Equal(200, (await env.PartTypeSvc.DeleteHQAsync("TEST_T")).HttpStatus);
    }

    [Fact]
    public async Task TSTMstPart_UpdateSync_ImportRollback_And_HQGuard()
    {
        using var env = CreateEnv();
        var dlCtrl = new TSTMstPartApiController(env.TstPartSvc) { ControllerContext = DealerUserContext("VNN054") };

        // DL user blocked 403 on Update, HTVUpdate, Import
        Assert.Equal(403, Assert.IsType<ObjectResult>(await dlCtrl.Update(new TSTMstPartUpdateRequest())).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await dlCtrl.HTVUpdateForDealerOnlyPartName(new TSTMstPartHtvUpdateRequest())).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await dlCtrl.Import([])).StatusCode);

        // Search + Update syncs Ser_MST_Part name
        var firstTst = await env.Db.TSTMstParts.OrderBy(p => p.Id).FirstAsync();
        var upd = await env.TstPartSvc.UpdateAsync(new TSTMstPartUpdateRequest
        {
            Lst_TST_Mst_Part = [new TSTMstPartDto { TSTPartCode = firstTst.TSTPartCode, VieName = "Lọc dầu TST v2", TSTPrice = 195000m }]
        }, "htc");
        Assert.Equal(200, upd.HttpStatus);
        var syncedDealerPart = await env.Db.Parts.FirstOrDefaultAsync(p => p.Code == firstTst.TSTPartCode);
        if (syncedDealerPart != null)
            Assert.Equal("Lọc dầu TST v2", syncedDealerPart.Name);

        // Import transaction rollback on duplicate
        var badImp = await env.TstPartSvc.ImportAsync(
        [
            new TSTMstPartDto { TSTPartCode = "TST-ROLL-01", VieName = "Hợp lệ" },
            new TSTMstPartDto { TSTPartCode = "TST-ROLL-01", VieName = "Trùng mã" }
        ], "htc");
        Assert.Equal(400, badImp.HttpStatus);
        Assert.Equal("ErrCarSv.TSTMstPartImport_InvalidDuplicate", badImp.ErrorCode);
        Assert.False(await env.Db.TSTMstParts.AnyAsync(p => p.TSTPartCode == "TST-ROLL-01"));

        // Import resolves TypeName & GroupName + ExportHQ 403 DL
        var impOk = await env.TstPartSvc.ImportAsync([
            new TSTMstPartDto { TSTPartCode = "TST-SYNC-01", VieName = "Lọc gió", TypeCode = "PT_CH", GroupCode = "DC" }
        ], "htc");
        Assert.Equal(200, impOk.HttpStatus);
        var synced = await env.Db.TSTMstParts.AsNoTracking().FirstAsync(x => x.TSTPartCode == "TST-SYNC-01");
        Assert.Equal("Phụ tùng chính hãng", synced.TypeName);
        Assert.Equal("Động cơ & Lọc", synced.GroupName);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await dlCtrl.ExportHQ(null, null, null, null)).StatusCode);
    }

    [Fact]
    public async Task TSTMstExchangeUnit_CRUD_Validation_Rollback_And_HQGuard()
    {
        using var env = CreateEnv();
        var dlCtrl = new TSTMstExchangeUnitApiController(env.ExchangeSvc) { ControllerContext = DealerUserContext("VNN054") };

        // DL blocked 403 on all write endpoints
        Assert.Equal(403, Assert.IsType<ObjectResult>(await dlCtrl.Create(new TSTMstExchangeUnitDto())).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await dlCtrl.Update(new TSTMstExchangeUnitDto())).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await dlCtrl.Delete(new TSTMstExchangeUnitDto())).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await dlCtrl.DeleteMultiple([])).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await dlCtrl.Import([])).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await dlCtrl.UpdateByExcel([])).StatusCode);

        // Validation: ExchangeRate <= 0 or > 100
        var low = await env.ExchangeSvc.CreateAsync(new TSTMstExchangeUnitDto { TSTPartCode = "EX-01", VieName = "Test", TSTUnit = "Hộp", DMSUnit = "Cái", ExchangeRate = 0m }, "hq");
        Assert.Equal(400, low.HttpStatus);
        Assert.Equal("ErrCarSv.TST_Mst_Exchange_Unit_Create_ExchangeRateLessThan0", low.ErrorCode);

        var high = await env.ExchangeSvc.CreateAsync(new TSTMstExchangeUnitDto { TSTPartCode = "EX-01", VieName = "Test", TSTUnit = "Hộp", DMSUnit = "Cái", ExchangeRate = 101m }, "hq");
        Assert.Equal(400, high.HttpStatus);
        Assert.Equal("ErrCarSv.TST_Mst_Exchange_Unit_Create_InvalidExchangeRateMustBeRange0To100", high.ErrorCode);

        // Create + Duplicate 409 + Anti-wipe partial Update + Delete
        var crt = await env.ExchangeSvc.CreateAsync(new TSTMstExchangeUnitDto { TSTPartCode = "EX-01", VieName = "Bu gi", TSTUnit = "Hộp", DMSUnit = "Cái", ExchangeRate = 4m }, "hq");
        Assert.Equal(200, crt.HttpStatus);

        var dup = await env.ExchangeSvc.CreateAsync(new TSTMstExchangeUnitDto { TSTPartCode = "EX-01", VieName = "Bu gi", TSTUnit = "Hộp", DMSUnit = "Cái", ExchangeRate = 4m }, "hq");
        Assert.Equal(409, dup.HttpStatus);
        Assert.Equal("ErrCarSv.TST_Mst_Exchange_CheckDB_TSTPartCodeExist", dup.ErrorCode);

        var upd = await env.ExchangeSvc.UpdateAsync(new TSTMstExchangeUnitDto { TSTPartCode = "EX-01", ExchangeRate = 8m }, "hq");
        Assert.Equal(200, upd.HttpStatus);
        Assert.Equal("Hộp", Prop<string>(upd.Data!, "tstUnit"));
        Assert.Equal(8m, Prop<decimal>(upd.Data!, "exchangeRate"));

        var updHigh = await env.ExchangeSvc.UpdateAsync(new TSTMstExchangeUnitDto { TSTPartCode = "EX-01", ExchangeRate = 101m }, "hq");
        Assert.Equal(400, updHigh.HttpStatus);
        Assert.Equal("ErrCarSv.TST_Mst_Exchange_Unit_Check_InvalidExchangeRateMustBeRange0To100", updHigh.ErrorCode);

        // DeleteMultiple rollback if any code missing
        var badDelMulti = await env.ExchangeSvc.DeleteMultipleAsync([
            new TSTMstExchangeUnitDto { TSTPartCode = "EX-01" },
            new TSTMstExchangeUnitDto { TSTPartCode = "NOT-EXIST-999" }
        ]);
        Assert.Equal(404, badDelMulti.HttpStatus);
        Assert.True(await env.Db.TSTMstExchangeUnits.AnyAsync(x => x.TSTPartCode == "EX-01"));

        var delOk = await env.ExchangeSvc.DeleteAsync(new TSTMstExchangeUnitDto { TSTPartCode = "EX-01" });
        Assert.Equal(200, delOk.HttpStatus);
    }

    [Fact]
    public async Task P1_CrossDealer_GetByCusIdDL_And_GetBySupplierIdDL_Blocked()
    {
        using var env = CreateEnv();
        var cusVnn054 = await env.Db.Customers.FirstAsync(c => c.DealerCode == "VNN054");
        var supVnn054 = await env.Db.SerMstSuppliers.FirstAsync(s => s.DealerCode == "VNN054");

        // Cross-dealer DL002 cannot read VNN054 customer or supplier PII
        var cusLeak = await env.CusPaySvc.GetByCusIdDLAsync(cusVnn054.Id, "DL002");
        Assert.Equal(404, cusLeak.HttpStatus);

        var supLeak = await env.SupPaySvc.GetBySupplierIdDLAsync(supVnn054.Id, "DL002");
        Assert.Equal(404, supLeak.HttpStatus);
    }
}
