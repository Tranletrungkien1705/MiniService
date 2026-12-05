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
/// Unit &amp; Integration tests Wave 12 (8 controllers mới + Audit Fix Queue W11):
/// SerInvStock, SerInvPartPrice, SerInvStockOutOrder, SerInvStockAdj,
/// SerServicePackage, SerInsuranceContract, SerCustomerGroup, SerAssignmentWork.
/// </summary>
public class Wave12CanonicalTests
{
    private sealed record TestEnv(
        AppDbContext Db,
        SqliteConnection Cn,
        SerInvStockService StockSvc,
        SerInvPartPriceService PriceSvc,
        SerInvStockOutOrderService OutOrderSvc,
        SerInvStockAdjService AdjSvc,
        SerServicePackageService PkgSvc,
        SerInsuranceContractService ContractSvc,
        SerCustomerGroupService GroupSvc,
        SerAssignmentWorkService AssignSvc) : IDisposable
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
            new SerInvStockService(db),
            new SerInvPartPriceService(db),
            new SerInvStockOutOrderService(db),
            new SerInvStockAdjService(db),
            new SerServicePackageService(db),
            new SerInsuranceContractService(db),
            new SerCustomerGroupService(db),
            new SerAssignmentWorkService(db));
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
    public async Task SerInvStock_CRUD_DeleteGuards_ImportRollback_And_CrossDealer()
    {
        using var env = CreateEnv();
        var otherCtrl = new SerInvStockApiController(env.StockSvc) { ControllerContext = DealerUserContext("HN001") };

        // SearchDL + GetAllActive + GetByStockNoDL
        Assert.Equal(2, (await env.StockSvc.SearchDLAsync(null, "VNN054", "Kho", null, "1", 0, 10)).ItemCount);
        Assert.Equal(200, (await env.StockSvc.GetByStockNoDLAsync("KHO01", "VNN054")).HttpStatus);

        // Cannot delete stock that still has active SerMstLocation
        var delLoc = await env.StockSvc.DeleteAsync("KHO01", "VNN054", "t");
        Assert.Equal(400, delLoc.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Inv_StockNoInLocation_Exist", delLoc.ErrorCode);

        // Cannot delete the only active stock of HN001
        var delOnly = await env.StockSvc.DeleteAsync("KHO01", "HN001", "t");
        Assert.Equal(400, delOnly.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Inv_Stock_NotDeleteOnlyOneStock", delOnly.ErrorCode);

        // Create + Partial PUT anti-wipe
        var crt = await env.StockSvc.CreateAsync(new SerInvStockDto
        {
            StockNo = "KHO09", DealerCode = "VNN054", StockName = "Kho tạm", Address = "Hà Nội",
            Manager = "Nguyễn Kho", Telephone = "0243111222"
        }, "t");
        Assert.Equal(200, crt.HttpStatus);

        var upd = await env.StockSvc.UpdateAsync(new SerInvStockDto
        {
            StockNo = "KHO09", DealerCode = "VNN054", StockName = "Kho tạm v2", Address = "Cầu Giấy"
        }, "VNN054", "t2");
        Assert.Equal(200, upd.HttpStatus);
        Assert.Equal("Nguyễn Kho", Prop<string>(upd.Data!, "manager"));

        // Cross-dealer Update / Delete / CreateHQ blocked
        var xCreateHq = await otherCtrl.CreateHQ(new SerInvStockDto { StockNo = "KHO_HACK", DealerCode = "VNN054", StockName = "H", Address = "H" });
        Assert.Equal(403, Assert.IsType<ObjectResult>(xCreateHq).StatusCode);
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.Update(new SerInvStockDto { StockNo = "KHO09", DealerCode = "VNN054", StockName = "Hack", Address = "X" }));
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.Delete("KHO09", "VNN054"));

        // Import transaction rollback
        var badImp = await env.StockSvc.ImportAsync(
        [
            new SerInvStockDto { StockNo = "KHO_ROLL", StockName = "Ok", Address = "HN", DealerCode = "VNN054" },
            new SerInvStockDto { StockNo = "KHO_BAD", StockName = "", Address = "HN", DealerCode = "VNN054" }
        ], "VNN054", "t");
        Assert.Equal(400, badImp.HttpStatus);
        Assert.False(await env.Db.SerInvStocks.AnyAsync(x => x.StockNo == "KHO_ROLL"));
    }

    [Fact]
    public async Task SerInvPartPrice_CRUD_TSTOverride_And_CrossDealer()
    {
        using var env = CreateEnv();
        var part = await env.Db.Parts.FirstAsync();
        part.DealerCode = "VNN054";
        await env.Db.SaveChangesAsync();

        var crt = await env.PriceSvc.CreateAsync(new SerInvPartPriceDto
        {
            PartID = part.Id, DealerCode = "VNN054", Price = 320000m,
            DateEffect = DateTime.Today.AddDays(5), Remark = "Giá tháng tới"
        }, "VNN054", "t");
        Assert.Equal(200, crt.HttpStatus);
        var id = Prop<int>(crt.Data!, "partPriceID");

        // Duplicate same part + date -> 409
        var dup = await env.PriceSvc.CreateAsync(new SerInvPartPriceDto
        {
            PartID = part.Id, DealerCode = "VNN054", Price = 350000m,
            DateEffect = DateTime.Today.AddDays(5)
        }, "VNN054", "t");
        Assert.Equal(409, dup.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Inv_PartPrice_Create_PartPriceExist", dup.ErrorCode);

        // Partial PUT anti-wipe on Remark
        var upd = await env.PriceSvc.UpdateAsync(new SerInvPartPriceDto
        {
            PartPriceID = id, Price = 330000m
        }, "VNN054", "t2");
        Assert.Equal(200, upd.HttpStatus);
        Assert.Equal("Giá tháng tới", Prop<string>(upd.Data!, "remark"));

        // Cross-dealer Update / Delete blocked (404), soft-delete IsActive = "0"
        var otherCtrl = new SerInvPartPriceApiController(env.PriceSvc) { ControllerContext = DealerUserContext("HN001") };
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.Update(new SerInvPartPriceDto { PartPriceID = id, Price = 100m }));
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.Delete(id));
        Assert.Equal(403, Assert.IsType<ObjectResult>(await otherCtrl.SearchHQ(null, null, null, null, null, null, null, null, null, null)).StatusCode);

        var del = await env.PriceSvc.DeleteAsync(id, "VNN054", "t");
        Assert.Equal(200, del.HttpStatus);
        Assert.Equal("0", (await env.Db.SerInvPartPrices.FirstAsync(x => x.Id == id)).IsActive);
        // Deleting inactive row again -> 400 Ser_PartPrice_NotActive
        var delAgain = await env.PriceSvc.DeleteAsync(id, "VNN054", "t");
        Assert.Equal(400, delAgain.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_PartPrice_NotActive", delAgain.ErrorCode);
    }

    [Fact]
    public async Task SerInvStockOutOrder_Lifecycle_And_CrossDealer()
    {
        using var env = CreateEnv();
        var part = await env.Db.Parts.FirstAsync();

        var crt = await env.OutOrderSvc.CreateDLAsync(new SerInvStockOutOrderDto
        {
            DealerCode = "VNN054", StockNo = "KHO01", Description = "Xuất nhanh",
            Details = [new SerInvStockOutOrderDetailDto { PartID = part.Id, OrderQuantity = 3m }]
        }, "VNN054", "t");
        Assert.Equal(200, crt.HttpStatus);
        var id = Prop<int>(Prop<object>(crt.Data!, "header"), "stockOutOrderID");

        var forCreate = await env.OutOrderSvc.GetForStockOutCreateDLAsync(id, "VNN054");
        Assert.Equal(200, forCreate.HttpStatus);

        // Cross-dealer Get / Update / Reject / Delete blocked (404)
        var otherCtrl = new SerInvStockOutOrderApiController(env.OutOrderSvc) { ControllerContext = DealerUserContext("HN001") };
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.GetByIdDL(id, "VNN054"));
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.UpdateDL(new SerInvStockOutOrderDto
        {
            StockOutOrderID = id, Description = "Hack", Details = [new SerInvStockOutOrderDetailDto { PartID = part.Id, OrderQuantity = 1m }]
        }));
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.RejectDL(id, "VNN054", "Hack"));
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.DeleteDL(id, "VNN054"));

        // Reject by owning dealer -> Status = "3" (Const.Main.cs StockOutOrderStatus.Reject)
        var rej = await env.OutOrderSvc.RejectDLAsync(id, "VNN054", "Hết nhu cầu", "t");
        Assert.Equal(200, rej.HttpStatus);
        Assert.Equal("3", Prop<string>(rej.Data!, "status"));
    }

    [Fact]
    public async Task SerInvStockAdj_Create_Finish_Validation_And_CrossDealer()
    {
        using var env = CreateEnv();
        var part = await env.Db.Parts.FirstAsync();
        var locs = await env.Db.SerMstLocations.Where(l => l.DealerCode == "VNN054").OrderBy(l => l.Id).Take(2).ToListAsync();

        // Same location error
        var sameLoc = await env.AdjSvc.CreateDLAsync(new SerInvStockAdjDto
        {
            DealerCode = "VNN054",
            Details = [new SerInvStockAdjDetailDto { PartID = part.Id, Quantity = 1m, BalanceLocationID = locs[0].Id, InStockLocationId = locs[0].Id }]
        }, "VNN054", "t");
        Assert.Equal(400, sameLoc.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_StockAdj_LocationNotChange", sameLoc.ErrorCode);

        var crt = await env.AdjSvc.CreateDLAsync(new SerInvStockAdjDto
        {
            DealerCode = "VNN054", Remark = "Chuyển kệ",
            Details = [new SerInvStockAdjDetailDto { PartID = part.Id, Quantity = 1m, BalanceLocationID = locs[0].Id, InStockLocationId = locs[1].Id }]
        }, "VNN054", "t");
        Assert.Equal(200, crt.HttpStatus);
        var id = Prop<int>(Prop<object>(crt.Data!, "header"), "stockAdjId");

        // Cross-dealer Finish / Update / Delete blocked (404)
        var otherCtrl = new SerInvStockAdjApiController(env.AdjSvc) { ControllerContext = DealerUserContext("HN001") };
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.UpdateDL(new SerInvStockAdjDto
        {
            StockAdjId = id, Details = [new SerInvStockAdjDetailDto { PartID = part.Id, Quantity = 1m, BalanceLocationID = locs[0].Id, InStockLocationId = locs[1].Id }]
        }));
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.FinishDL(new SerInvStockAdjDto
        {
            StockAdjId = id, Details = [new SerInvStockAdjDetailDto { PartID = part.Id, Quantity = 1m, BalanceLocationID = locs[0].Id, InStockLocationId = locs[1].Id }]
        }));
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.DeleteDL(id, "VNN054"));

        // Finish by owning dealer updates Part.LocationCode
        var fin = await env.AdjSvc.FinishDLAsync(new SerInvStockAdjDto
        {
            StockAdjId = id, Details = [new SerInvStockAdjDetailDto { PartID = part.Id, Quantity = 1m, BalanceLocationID = locs[0].Id, InStockLocationId = locs[1].Id }]
        }, "VNN054", "t");
        Assert.Equal(200, fin.HttpStatus);
        await env.Db.Entry(part).ReloadAsync();
        Assert.Equal(locs[1].LocationCode, part.LocationCode);
    }

    [Fact]
    public async Task SerServicePackage_CRUD_SearchCreateRO_And_CrossDealer()
    {
        using var env = CreateEnv();
        var svcItem = await env.Db.SerMstServices.FirstAsync();
        var part = await env.Db.Parts.FirstAsync();

        var crt = await env.PkgSvc.CreateAsync(new SerServicePackageDto
        {
            DealerCode = "VNN054", ServicePackageNo = "PKG-20K", ServicePackageName = "Bảo dưỡng 20.000km",
            TakingTime = 2.0m, IsPublicFlag = "0", IsUserBasePrice = "1",
            ServiceItems = [new SerServicePackageServiceItemDto { SerID = svcItem.Id, Factor = 1.1m, Price = 100000m }],
            PartItems = [new SerServicePackagePartItemDto { PartID = part.Id, Quantity = 2m, Factor = 1.0m, Price = 50000m }]
        }, "VNN054", "t");
        Assert.Equal(200, crt.HttpStatus);
        var id = Prop<int>(Prop<object>(crt.Data!, "header"), "servicePackageID");

        // SearchCreateRODL uses master base price when IsUserBasePrice == "1"
        var forRo = await env.PkgSvc.GetByIdDLAsync(id, "VNN054", forCreateRo: true);
        Assert.Equal(200, forRo.HttpStatus);
        var svcs = Prop<List<JsonElement>>(forRo.Data!, "lst_Ser_ServicePackageServiceItems");
        Assert.Equal(svcItem.Price, svcs[0].GetProperty("price").GetDecimal());

        // Cross-dealer Update / Delete blocked (404) + HQ search blocked (403) + BDD ExpenseType validation
        var otherCtrl = new SerServicePackageApiController(env.PkgSvc) { ControllerContext = DealerUserContext("HN001") };
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.Update(new SerServicePackageDto { ServicePackageID = id, ServicePackageNo = "PKG-20K", ServicePackageName = "Hack" }));
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.Delete(id, "VNN054"));
        Assert.Equal(403, Assert.IsType<ObjectResult>(await otherCtrl.SearchHQ(null, null, null, null)).StatusCode);

        var noSvc = await env.PkgSvc.CreateAsync(new SerServicePackageDto { DealerCode = "VNN054", ServicePackageNo = "PKG-EMPTY", ServicePackageName = "Empty" }, "VNN054", "t");
        Assert.Equal(400, noSvc.HttpStatus);
        Assert.Equal("ErrCarSv.SerServicePackageCreate_ServiceTableNotBlank", noSvc.ErrorCode);
    }

    [Fact]
    public async Task SerInsuranceContract_CRUD_ForRO_And_CrossDealer()
    {
        using var env = CreateEnv();

        // Date range validation
        var badDate = await env.ContractSvc.CreateDLAsync(new SerInsuranceContractDto
        {
            InContractNo = "HD-BAD", InContractCode = "BAD", InsNo = "BAOVIET", DealerCode = "VNN054",
            StartDate = DateTime.Today.AddDays(10), FinishDate = DateTime.Today, TypePayment = "1", PaymentLimit = 1000000m
        }, "VNN054", "t");
        Assert.Equal(400, badDate.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_InsuranceContract_CreateDL_FinishDateSmallthanStartDate", badDate.ErrorCode);

        // Overlap check against seeded BAOVIET contract -> 400 Ser_InsContractCheckTime
        var overlap = await env.ContractSvc.CreateDLAsync(new SerInsuranceContractDto
        {
            InContractNo = "HD-OVERLAP", InContractCode = "OVL", InsNo = "BAOVIET", DealerCode = "VNN054",
            StartDate = DateTime.Today, FinishDate = DateTime.Today.AddDays(30), TypePayment = "1", PaymentLimit = 50000000m
        }, "VNN054", "t");
        Assert.Equal(400, overlap.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_InsContractCheckTime", overlap.ErrorCode);

        var crt = await env.ContractSvc.CreateDLAsync(new SerInsuranceContractDto
        {
            InContractNo = "HD-NEW-01", InContractCode = "NEW-01", InsNo = "PVI", DealerCode = "VNN054",
            StartDate = DateTime.Today.AddDays(-5), FinishDate = DateTime.Today.AddDays(90), TypePayment = "1", PaymentLimit = 100000000m
        }, "VNN054", "t");
        Assert.Equal(200, crt.HttpStatus);
        var id = Prop<int>(crt.Data!, "inContractID");

        // GetByInsNoForRODL
        var forRo = await env.ContractSvc.GetByInsNoForRODLAsync("BAOVIET", 1, 1, 5000000m, "VNN054");
        Assert.Equal(200, forRo.HttpStatus);
        Assert.True(Prop<List<JsonElement>>(forRo.Data!, "lst_Ser_InsuranceContract").Count >= 1);

        // Cross-dealer Update / Delete blocked (404) + soft delete IsActive = "0"
        var otherCtrl = new SerInsuranceContractApiController(env.ContractSvc) { ControllerContext = DealerUserContext("HN001") };
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.UpdateDL(new SerInsuranceContractDto
        {
            InContractID = id, InContractNo = "HD-NEW-01", InContractCode = "NEW-01", InsNo = "PVI"
        }));
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.DeleteDL(id, "VNN054"));
        Assert.Equal(403, Assert.IsType<ObjectResult>(await otherCtrl.SearchHQ(null, null, null, null, null)).StatusCode);

        Assert.Equal(200, (await env.ContractSvc.DeleteDLAsync(id, "VNN054", "t")).HttpStatus);
        Assert.Equal("0", (await env.Db.SerInsuranceContracts.FirstAsync(x => x.Id == id)).IsActive);
    }

    [Fact]
    public async Task SerCustomerGroup_CRUD_Members_And_CrossDealer()
    {
        using var env = CreateEnv();
        var cus = await env.Db.Customers.FirstAsync();

        var crt = await env.GroupSvc.CreateAsync(new SerCustomerGroupDto
        {
            DealerCode = "VNN054", GroupNo = "KD-TEST", GroupName = "Đoàn Test", Address = "Hà Nội",
            TaxCode = "0109998887", Customers = [new SerCustomerGroupCustomerDto { CusID = cus.Id, Description = "KH chính" }]
        }, "VNN054", "t");
        Assert.Equal(200, crt.HttpStatus);

        // Partial PUT anti-wipe on TaxCode
        var upd = await env.GroupSvc.UpdateAsync(new SerCustomerGroupDto
        {
            DealerCode = "VNN054", GroupNo = "KD-TEST", GroupName = "Đoàn Test v2", Address = "Thanh Xuân"
        }, "VNN054", "t2");
        Assert.Equal(200, upd.HttpStatus);
        Assert.Equal("0109998887", Prop<string>(Prop<object>(upd.Data!, "header"), "taxCode"));

        // Cross-dealer Get / Update / Delete blocked (404) + cross-dealer CusID blocked in BuildMembersAsync
        var otherCtrl = new SerCustomerGroupApiController(env.GroupSvc) { ControllerContext = DealerUserContext("HN001") };
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.GetByCustomerGroupNo("KD-TEST", "VNN054"));
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.Update(new SerCustomerGroupDto { GroupNo = "KD-TEST", GroupName = "Hack", Address = "X" }));
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.Delete("KD-TEST", "VNN054"));
        Assert.Equal(403, Assert.IsType<ObjectResult>(await otherCtrl.SearchHQ(null, null, null, null)).StatusCode);

        var crossCus = await env.GroupSvc.CreateAsync(new SerCustomerGroupDto
        {
            DealerCode = "HN001", GroupNo = "KD-HN-HACK", GroupName = "Hack", Address = "HN",
            Customers = [new SerCustomerGroupCustomerDto { CusID = cus.Id }]
        }, "HN001", "t");
        Assert.Equal(404, crossCus.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Customer_Get_DL", crossCus.ErrorCode);
    }

    [Fact]
    public async Task SerAssignmentWork_Create_Update_Validation_And_CrossDealer()
    {
        using var env = CreateEnv();
        var ro = await env.Db.ROs.FirstAsync();
        var eng = await env.Db.SerEngineers.FirstAsync(e => e.DealerCode == "VNN054");

        // Remove seeded assignment for clean create test & ensure RO is HasRO with ExpectedDelivery
        var seeded = await env.Db.SerAssignmentWorks.Where(a => a.ROID == ro.Id).ToListAsync();
        env.Db.SerAssignmentWorks.RemoveRange(seeded);
        ro.Status = ROStatus.HasRO;
        await env.Db.SaveChangesAsync();

        // Invalid plan time (start > finish) -> 400
        var badTime = await env.AssignSvc.CreateDLAsync(new SerAssignmentWorkDto
        {
            ROID = ro.Id, DealerCode = "VNN054",
            SCCPlanStartDTime = DateTime.Now.AddHours(3),
            SCCPlanFinishDTime = DateTime.Now.AddHours(1)
        }, "VNN054", "t");
        Assert.Equal(400, badTime.HttpStatus);
        Assert.Equal("ErrCarSv.SerAssignmentWork_CreateDL_SCCPlanStartDTimeAfterSCCPlanFinishDTime", badTime.ErrorCode);

        var crt = await env.AssignSvc.CreateDLAsync(new SerAssignmentWorkDto
        {
            ROID = ro.Id, DealerCode = "VNN054", SCCCavityID = 1,
            SCCPlanStartDTime = DateTime.Now, SCCPlanFinishDTime = DateTime.Now.AddHours(2),
            WorkTypeStart = "SCC",
            Engineers = [new SerAssignmentWorkEngineerDto { EngineerID = eng.Id, WorkType = "SCC" }]
        }, "VNN054", "t");
        Assert.Equal(200, crt.HttpStatus);

        // Cross-dealer GetByROIDDL & UpdateDL blocked (404)
        var otherCtrl = new SerAssignmentWorkApiController(env.AssignSvc) { ControllerContext = DealerUserContext("HN001") };
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.GetByROIDDL(ro.Id, "VNN054"));
        Assert.IsType<NotFoundObjectResult>(await otherCtrl.UpdateDL(new SerAssignmentWorkDto { ROID = ro.Id, WorkTypeFinish = "SCC" }));
    }

    [Fact]
    public async Task AuditW11_All5Fixes_Verified()
    {
        using var env = CreateEnv();
        var otherCtx = DealerUserContext("OTHER_DL");

        // 1. SerMstTradeMark: DL user blocked 403 on CreateHQ, cross-dealer Update/Delete 404, DealerCode uppercase normalized
        var tmSvc = new SerMstTradeMarkService(env.Db);
        var tmCtrl = new SerMstTradeMarkApiController(tmSvc) { ControllerContext = otherCtx };
        var tmHqDenied = await tmCtrl.CreateHQ(new SerMstTradeMarkDto { TradeMarkCode = "BMW", TradeMarkName = "BMW", DealerCode = "VNN054" });
        Assert.Equal(403, Assert.IsType<ObjectResult>(tmHqDenied).StatusCode);
        Assert.IsType<NotFoundObjectResult>(await tmCtrl.Update(new SerMstTradeMarkDto { TradeMarkCode = "HYUNDAI", TradeMarkName = "Hack", DealerCode = "VNN054" }));
        Assert.IsType<NotFoundObjectResult>(await tmCtrl.Delete("HYUNDAI", "VNN054"));
        var tmLower = await tmSvc.CreateAsync(new SerMstTradeMarkDto { TradeMarkCode = "FORD", TradeMarkName = "Ford", DealerCode = "vnn054" }, "t");
        Assert.Equal(200, tmLower.HttpStatus);
        Assert.Equal("VNN054", Prop<string>(tmLower.Data!, "dealerCode"));

        // 2. SerMSTCustomerType: GetForCustomerCar filters CusPersonType == "2", Create/Update validate CusPersonType in {"1","2"}, cross-dealer 404
        var ctSvc = new SerMstCustomerTypeService(env.Db);
        var carTypes = await ctSvc.GetForCustomerCarAsync("VNN054");
        var ctList = Prop<List<JsonElement>>(carTypes.Data!, "lst_Ser_MST_CustomerType");
        Assert.NotEmpty(ctList);
        Assert.All(ctList, x => Assert.Equal("2", x.GetProperty("cusPersonType").GetString()));

        var badPtCrt = await ctSvc.CreateAsync(new SerMstCustomerTypeDto { DealerCode = "VNN054", CusTypeName = "Sai", CusPersonType = "9", CusFactor = 1m }, "t");
        Assert.Equal(400, badPtCrt.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_MST_CustomerType_Create_InvalidCusPersonType", badPtCrt.ErrorCode);

        var ctFirst = await env.Db.SerMstCustomerTypes.FirstAsync(x => x.DealerCode == "VNN054");
        var badPtUpd = await ctSvc.UpdateAsync(new SerMstCustomerTypeDto { CusTypeID = ctFirst.Id, DealerCode = "VNN054", CusTypeName = ctFirst.CusTypeName, CusPersonType = "9" }, "t");
        Assert.Equal(400, badPtUpd.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_MST_CustomerType_Update_InvalidCusPersonType", badPtUpd.ErrorCode);

        var ctCtrl = new SerMSTCustomerTypeApiController(ctSvc) { ControllerContext = otherCtx };
        Assert.IsType<NotFoundObjectResult>(await ctCtrl.Update(new SerMstCustomerTypeDto { CusTypeID = ctFirst.Id, CusTypeName = "Hack" }));
        Assert.IsType<NotFoundObjectResult>(await ctCtrl.Delete(ctFirst.Id, "VNN054"));

        // 3. SerMstCusServiceFactor: reject foreign CusTypeID & duplicate CusTypeID cleanly (400, no 500)
        var facSvc = new SerMstCusServiceFactorService(env.Db);
        var svc1 = await env.Db.SerMstServices.FirstAsync();
        var foreignCt = new SerMstCustomerType { DealerCode = "HN001", CusTypeName = "Khách HN001", CusFactor = 1m, CusPersonType = "1", IsActive = "1" };
        env.Db.SerMstCustomerTypes.Add(foreignCt);
        await env.Db.SaveChangesAsync();

        var badForeignFac = await facSvc.UpdateAsync(new SerMstCusServiceFactorUpdateRequest
        {
            SerID = svc1.Id, DealerCode = "VNN054",
            Lst_Ser_Mst_CusServiceFactor = [new SerMstCusServiceFactorItemDto { CusTypeID = foreignCt.Id, Factor = 1.2m }]
        }, "t");
        Assert.Equal(400, badForeignFac.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_MST_CustomerTypeID_NotFound", badForeignFac.ErrorCode);

        var dupFac = await facSvc.UpdateAsync(new SerMstCusServiceFactorUpdateRequest
        {
            SerID = svc1.Id, DealerCode = "VNN054",
            Lst_Ser_Mst_CusServiceFactor =
            [
                new SerMstCusServiceFactorItemDto { CusTypeID = ctFirst.Id, Factor = 1.1m },
                new SerMstCusServiceFactorItemDto { CusTypeID = ctFirst.Id, Factor = 1.2m }
            ]
        }, "t");
        Assert.Equal(400, dupFac.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_Mst_CusServiceFactor_InvalidListInput", dupFac.ErrorCode);

        // 4. SerMSTROMaintanceSetting: Km <= 0 rejected, DL blocked 403 on Save
        var maintSvc = new SerMstROMaintanceSettingService(env.Db);
        var zeroKm = await maintSvc.SaveAsync(new SerMstROMaintanceSettingSaveRequest
        {
            Lst_Ser_MST_ROMaintanceSetting = [new SerMstROMaintanceSettingItemDto { Km = "0", Maintances = "1" }]
        }, "t");
        Assert.Equal(400, zeroKm.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_MST_ROMaintanceSetting_Save_KMNotInteger", zeroKm.ErrorCode);

        var maintCtrl = new SerMSTROMaintanceSettingApiController(maintSvc) { ControllerContext = otherCtx };
        var maintDenied = await maintCtrl.Save(new SerMstROMaintanceSettingSaveRequest { Lst_Ser_MST_ROMaintanceSetting = [new SerMstROMaintanceSettingItemDto { Km = "15000", Maintances = "4" }] });
        Assert.Equal(403, Assert.IsType<ObjectResult>(maintDenied).StatusCode);

        // 5. SerMSTROWarrantyWork: DL blocked 403 on Save/Delete/Import, SaveDealer/DeleteDealer scoped, SerMstModel cross-dealer UpdateDL/DeleteDL 404
        var wwSvc = new SerMstROWarrantyWorkService(env.Db);
        var wwCtrl = new SerMSTROWarrantyWorkApiController(wwSvc) { ControllerContext = otherCtx };
        Assert.Equal(403, Assert.IsType<ObjectResult>(await wwCtrl.Save(new SerMstROWarrantyWorkBatchRequest())).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await wwCtrl.Delete(new SerMstROWarrantyWorkBatchRequest())).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await wwCtrl.Import([])).StatusCode);

        // SaveDealer by OTHER_DL only affects OTHER_DL, never VNN054
        var dlSave = await wwCtrl.SaveDealer("VNN054", new SerMstROWarrantyWorkBatchRequest
        {
            Lst_Ser_MST_ROWarrantyWork = [new SerMstROWarrantyWorkDto { ROWWorkCode = "BH001" }]
        });
        Assert.IsType<OkObjectResult>(dlSave);
        Assert.False(await env.Db.SerMstServices.AnyAsync(s => s.DealerCode == "VNN054" && s.SerCode == "BH001" && s.FlagWarranty == "1"));

        var mdl = await env.Db.SerMstModels.FirstAsync(m => m.DealerCode == "VNN054");
        var mdlCtrl = new SerMstModelApiController(new SerMstModelService(env.Db)) { ControllerContext = otherCtx };
        Assert.IsType<NotFoundObjectResult>(await mdlCtrl.UpdateDL(new SerMstModelDto { ModelID = mdl.Id, ModelCode = "ACCENT", TradeMarkCode = "HYUNDAI", ModelName = "Hack" }));
        Assert.IsType<NotFoundObjectResult>(await mdlCtrl.DeleteDL(mdl.Id, "VNN054"));
    }
}
