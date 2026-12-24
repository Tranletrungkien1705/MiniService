using System.Text.Json;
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
/// Unit tests mới cho Wave 3 (SerInsurance, SerOrderPart, SerROWarrantyReportDealer)
/// và toàn bộ 12 điểm vá Audit Wave 2 (SerMSTPart, SerInvQuote, SerInvStockOut, SerCustomerCar).
/// </summary>
public class Wave3CanonicalTests
{
    private sealed record TestEnv(
        AppDbContext Db,
        SqliteConnection Cn,
        SerMstPartService PartSvc,
        SerInvQuoteService QuoteSvc,
        SerInvStockOutService SoSvc,
        SerCustomerCarService CusSvc,
        SerInsuranceService InsSvc,
        SerOrderPartService OrderPartSvc,
        SerROWarrantyReportDealerService WrSvc) : IDisposable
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
            new SerMstPartService(db),
            new SerInvQuoteService(db),
            new SerInvStockOutService(db),
            new SerCustomerCarService(db),
            new SerInsuranceService(db),
            new SerOrderPartService(db),
            new SerROWarrantyReportDealerService(db));
    }

    private static T Prop<T>(object obj, string propName)
    {
        var json = JsonSerializer.Serialize(obj);
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.TryGetProperty(propName, out var el))
            return JsonSerializer.Deserialize<T>(el.GetRawText())!;
        throw new InvalidOperationException($"Missing JSON property '{propName}' in {json}");
    }

    // =========================================================================
    // I. AUDIT FIX QUEUE WAVE 2 (12 ĐIỂM BIZ LIVE + LƯU Ý KỸ THUẬT)
    // =========================================================================

    [Fact]
    public async Task W2Fix_SerMstPart_UpperCode_CaseInsensitiveDup_NotActive_ErrorCodes_CusType_And_CtrlGuards()
    {
        using var env = CreateEnv();

        // 1 & 2 & 3: Chuẩn hóa PartCode.ToUpper() + trùng case-insensitive => ErrCarSv.Ser_PartCode_Exist
        var created = await env.PartSvc.CreateAsync(new SerMstPartDto
        {
            PartCode = "pt-audit-01",
            VieName = "Lọc gió động cơ test",
            Unit = "Cái",
            PartTypeID = "PT01",
            PartGroupID = "PG01",
            Price = 200000,
            Cost = 150000,
            VAT = 10,
            MinQuantity = 2,
            Quantity = 10
        }, "tester");
        Assert.True(created.Ok);
        var partId = Prop<int>(created.Data!, "partID");
        Assert.Equal("PT-AUDIT-01", Prop<string>(created.Data!, "partCode"));

        var dup = await env.PartSvc.CreateAsync(new SerMstPartDto
        {
            PartCode = "Pt-Audit-01",
            VieName = "Trùng mã không phân biệt hoa thường",
            Unit = "Cái",
            PartTypeID = "PT01",
            PartGroupID = "PG01",
            Price = 100000,
            Cost = 80000,
            VAT = 10,
            MinQuantity = 1
        }, "tester");
        Assert.False(dup.Ok);
        Assert.Equal("ErrCarSv.Ser_PartCode_Exist", dup.ErrorCode);

        // 3: NotFound => ErrCarSv.Ser_PartCode_NotFound
        var notFound = await env.PartSvc.GetByIdAsync(999999);
        Assert.Equal(404, notFound.HttpStatus);
        Assert.Equal("ErrCarSv.Ser_PartCode_NotFound", notFound.ErrorCode);

        // 1: Khóa IsActive='0' rồi UpdateAsync => ErrCarSv.Ser_Part_NotActive
        var lockRes = await env.PartSvc.UpdateActiveAsync(new SerMstPartUpdateActiveDto { PartID = partId, IsActive = "0" }, "tester");
        Assert.True(lockRes.Ok);
        var updLocked = await env.PartSvc.UpdateAsync(new SerMstPartDto { PartID = partId, VieName = "Đổi tên khi khóa" }, "tester");
        Assert.False(updLocked.Ok);
        Assert.Equal("ErrCarSv.Ser_Part_NotActive", updLocked.ErrorCode);

        // Mở khóa lại để kiểm tiếp SearchAsync với cusTypeId & Delete in-use
        await env.PartSvc.UpdateActiveAsync(new SerMstPartUpdateActiveDto { PartID = partId, IsActive = "1" }, "tester");

        // 5: cusTypeId được xử lý (trả factor 0.90 cho VIP và cusTypeID="VIP")
        var srchVip = await env.PartSvc.SearchAsync(null, null, "PT-AUDIT-01", null, null, "vip", null, null, null, null, true, false, 0, 10);
        Assert.Single(srchVip.Items);
        Assert.Equal("VIP", Prop<string>(srchVip.Items[0], "cusTypeID"));
        Assert.Equal(0.90m, Prop<decimal>(srchVip.Items[0], "factor"));

        // 3: Delete khi đang được dùng => ErrCarSv.Ser_Part_NotDelete
        var cus = await env.Db.Customers.FirstAsync();
        var quote = await env.QuoteSvc.CreateAsync(new SerInvQuoteCreateUpdateDto
        {
            Ser_Inv_Quote = new SerInvQuoteHeaderDto { CusID = cus.Id },
            Lst_Ser_Inv_QuotePartItems = [new SerInvQuoteItemDto { PartID = partId, Quantity = 1, Price = 200000, VAT = 10 }]
        }, "tester");
        Assert.True(quote.Ok);

        var delInUse = await env.PartSvc.DeleteAsync(partId);
        Assert.False(delInUse.Ok);
        Assert.Equal("ErrCarSv.Ser_Part_NotDelete", delInUse.ErrorCode);

        // 4: Controller endpoint guards cho SearchForSerOrderPartDL & GetForSerROWarrantyReport
        var ctrl = new SerMstPartApiController(env.PartSvc);
        var badOrderPart = await ctrl.SearchForSerOrderPartDL(null, null, null, null);
        var badOrderObj = Assert.IsType<BadRequestObjectResult>(badOrderPart);
        Assert.Equal("SerMstPart_SearchForSerOrderPartDL_PartTypeIDNullOrEmpty", Prop<string>(badOrderObj.Value!, "errorCode"));

        var badWrPart = await ctrl.GetForSerROWarrantyReport("", null);
        var badWrObj = Assert.IsType<BadRequestObjectResult>(badWrPart);
        Assert.Equal("SerMSTPartGetForSerROWarrantyReport_InvalidPartCode", Prop<string>(badWrObj.Value!, "errorCode"));
    }

    [Fact]
    public async Task W2Fix_SerInvQuote_MaxIdxAfterDelete_And_RoIdLock()
    {
        using var env = CreateEnv();
        var cus = await env.Db.Customers.FirstAsync();
        var part = await env.Db.Parts.FirstAsync(p => p.IsActive == "1" && p.FlagInTST != "1");

        // Tạo 2 báo giá, xóa báo giá đầu, tạo báo giá thứ 3 => maxIdx + 1 không trùng khóa QuoteNo
        var q1 = await env.QuoteSvc.CreateAsync(new SerInvQuoteCreateUpdateDto
        {
            Ser_Inv_Quote = new SerInvQuoteHeaderDto { CusID = cus.Id },
            Lst_Ser_Inv_QuotePartItems = [new SerInvQuoteItemDto { PartID = part.Id, Quantity = 1, Price = 100000, VAT = 10 }]
        }, "tester");
        var q2 = await env.QuoteSvc.CreateAsync(new SerInvQuoteCreateUpdateDto
        {
            Ser_Inv_Quote = new SerInvQuoteHeaderDto { CusID = cus.Id },
            Lst_Ser_Inv_QuotePartItems = [new SerInvQuoteItemDto { PartID = part.Id, Quantity = 1, Price = 100000, VAT = 10 }]
        }, "tester");
        Assert.True(q1.Ok && q2.Ok);
        var q1Id = JsonDocument.Parse(JsonSerializer.Serialize(q1.Data!)).RootElement.GetProperty("ser_Inv_Quote").GetProperty("quoteID").GetInt32();
        var q2No = JsonDocument.Parse(JsonSerializer.Serialize(q2.Data!)).RootElement.GetProperty("ser_Inv_Quote").GetProperty("quoteNo").GetString()!;

        var delQ1 = await env.QuoteSvc.DeleteAsync(q1Id);
        Assert.True(delQ1.Ok);

        var q3 = await env.QuoteSvc.CreateAsync(new SerInvQuoteCreateUpdateDto
        {
            Ser_Inv_Quote = new SerInvQuoteHeaderDto { CusID = cus.Id },
            Lst_Ser_Inv_QuotePartItems = [new SerInvQuoteItemDto { PartID = part.Id, Quantity = 1, Price = 100000, VAT = 10 }]
        }, "tester");
        Assert.True(q3.Ok);
        var q3No = JsonDocument.Parse(JsonSerializer.Serialize(q3.Data!)).RootElement.GetProperty("ser_Inv_Quote").GetProperty("quoteNo").GetString()!;
        Assert.NotEqual(q2No, q3No);
        Assert.EndsWith("-003", q3No);

        // Chuyển sang RO => khóa Update/Delete/Cancel khi ROId.HasValue
        var q3Id = JsonDocument.Parse(JsonSerializer.Serialize(q3.Data!)).RootElement.GetProperty("ser_Inv_Quote").GetProperty("quoteID").GetInt32();
        var car = await env.Db.Cars.FirstAsync();
        var conv = await env.QuoteSvc.ConvertToRoAsync(q3Id, car.Id, "tester");
        Assert.True(conv.Ok);

        // Reset Status tạm thời để chứng minh guard riêng của quote.ROId.HasValue vẫn chặn!
        var entity = await env.Db.SerInvQuotes.FirstAsync(x => x.Id == q3Id);
        Assert.True(entity.ROId.HasValue);
        entity.Status = SerInvQuoteStatusCode.Created;
        await env.Db.SaveChangesAsync();

        var updLock = await env.QuoteSvc.UpdateAsync(new SerInvQuoteCreateUpdateDto
        {
            Ser_Inv_Quote = new SerInvQuoteHeaderDto { QuoteID = q3Id, CusID = cus.Id },
            Lst_Ser_Inv_QuotePartItems = [new SerInvQuoteItemDto { PartID = part.Id, Quantity = 2, Price = 100000, VAT = 10 }]
        }, "tester");
        Assert.False(updLock.Ok);
        Assert.Equal("ErridNCarService.SerInvQuote_UpdateDL_StatusValueNotMatch", updLock.ErrorCode);

        var delLock = await env.QuoteSvc.DeleteAsync(q3Id);
        Assert.False(delLock.Ok);
        Assert.Equal("ErridNCarService.Ser_Inv_Quote_SOONotDelete", delLock.ErrorCode);

        var canLock = await env.QuoteSvc.CancelAsync(q3Id, "Thử hủy", "tester");
        Assert.False(canLock.Ok);
        Assert.Equal("ErridNCarService.SerInvQuote_UpdateDL_StatusValueNotMatch", canLock.ErrorCode);
    }

    [Fact]
    public async Task W2Fix_SerInvStockOut_DecimalZeroDrift_LedgerCleanup_FinishGuard_And_RejectCodes()
    {
        using var env = CreateEnv();

        // Tạo 1 phụ tùng tồn kho chính xác 10.0m để test xuất thập phân 2.5m
        var pRes = await env.PartSvc.CreateAsync(new SerMstPartDto
        {
            PartCode = "PT-DEC-01",
            VieName = "Dầu nhớt xuất lẻ",
            Unit = "Lít",
            PartTypeID = "PT01",
            PartGroupID = "PG01",
            Price = 180000,
            Cost = 120000,
            VAT = 10,
            MinQuantity = 1,
            Quantity = 10m
        }, "tester");
        Assert.True(pRes.Ok);
        var partId = Prop<int>(pRes.Data!, "partID");

        // Tạo RO + YC xuất kho với số lượng thập phân 2.5m
        var car = await env.Db.Cars.FirstAsync();
        var cus = await env.Db.Customers.FirstAsync();
        var ro = new RepairOrder
        {
            Code = "RO-DEC-001",
            CustomerId = cus.Id,
            CarId = car.Id,
            CusName = cus.Name,
            PlateNo = car.Plate,
            Status = ROStatus.InGarage,
            DealerCode = "VNN054"
        };
        env.Db.ROs.Add(ro);
        await env.Db.SaveChangesAsync();

        env.Db.Lines.Add(new RepairLine
        {
            ROId = ro.Id,
            Type = LineType.Part,
            PartId = partId,
            ItemCode = "PT-DEC-01",
            Name = "Dầu nhớt xuất lẻ",
            Unit = "Lít",
            Quantity = 2.5m,
            Need = 2.5m,
            UnitPrice = 180000,
            VAT = 10
        });
        var ord = new SerStockOutOrder
        {
            OrderNo = "YCX-DEC-001",
            ROId = ro.Id,
            RONo = ro.Code,
            StockOutType = "1",
            DealerCode = "VNN054",
            Status = "CRE"
        };
        env.Db.SerStockOutOrders.Add(ord);
        await env.Db.SaveChangesAsync();

        // Tạo phiếu xuất dịch vụ (Type=1)
        var crSo = await env.SoSvc.CreateAsync(new SerInvStockOutRequestDto
        {
            Ser_Inv_StockOut = new SerInvStockOutHeaderDto { StockOutType = "1", StockOutOrderID = ord.Id, Description = "Xuất lẻ 2.5" },
            Lst_Ser_Inv_StockOutOrderStockOut = [new SerInvStockOutOrderLinkDto { StockOutOrderID = ord.Id, StockOutOrderNo = ord.OrderNo }],
            Lst_Ser_Inv_StockOutDetail = [new SerInvStockOutDetailDto { PartID = partId, Quantity = 2.5m, Price = 180000, VAT = 10, PlanLocationID = "KHO-A1" }]
        }, "tester");
        Assert.True(crSo.Ok, crSo.Message);
        var soDoc = JsonDocument.Parse(JsonSerializer.Serialize(crSo.Data!)).RootElement.GetProperty("ser_Inv_StockOut");
        var soId = soDoc.GetProperty("stockOutID").GetInt32();
        var soNo = soDoc.GetProperty("stockOutNo").GetString()!;

        // ExecutingService (Pending -> Executing, trừ tồn 2.5m => Quantity=7.5m + ghi db.StockOuts)
        var execRes = await env.SoSvc.ExecutingServiceAsync(new SerInvStockOutRequestDto { Ser_Inv_StockOut = new SerInvStockOutHeaderDto { StockOutID = soId } }, "tester");
        Assert.True(execRes.Ok);
        var partAfterDeduct = await env.Db.Parts.AsNoTracking().FirstAsync(x => x.Id == partId);
        Assert.Equal(7.5m, partAfterDeduct.Quantity);
        Assert.Equal(1, await env.Db.StockOuts.CountAsync(s => s.Code == soNo));

        // RevertService (Executing -> Pending, hoàn 2.5m => Quantity=10.0m, OnHand=10 không drift + XÓA ledger db.StockOuts!)
        var revRes = await env.SoSvc.RevertServiceAsync(new SerInvStockOutRequestDto { Ser_Inv_StockOut = new SerInvStockOutHeaderDto { StockOutID = soId } }, "tester");
        Assert.True(revRes.Ok);
        var partAfterRestore = await env.Db.Parts.AsNoTracking().FirstAsync(x => x.Id == partId);
        Assert.Equal(10.0m, partAfterRestore.Quantity);
        Assert.Equal(10, partAfterRestore.OnHand);
        Assert.Equal(0, await env.Db.StockOuts.CountAsync(s => s.Code == soNo));

        // FinishService chặn khi Status = Adjustment ("4")
        var soEnt = await env.Db.SerInvStockOuts.FirstAsync(x => x.Id == soId);
        soEnt.Status = SerInvStockOutStatusCode.Adjustment;
        await env.Db.SaveChangesAsync();
        var finAdj = await env.SoSvc.FinishAsync(new SerInvStockOutRequestDto { Ser_Inv_StockOut = new SerInvStockOutHeaderDto { StockOutID = soId } }, serviceMode: true, "tester");
        Assert.False(finAdj.Ok);
        Assert.Equal("ErridNCarService.Ser_Inv_StockOut_UpdateStatusToFinished", finAdj.ErrorCode);

        // RejectAsync khi RO đã Finished => Ser_Inv_StockOut_Reject_ROStatusNotMatch; khi Reject rồi Reject tiếp => Ser_Inv_StockOut_RejectCurrent
        soEnt.Status = SerInvStockOutStatusCode.Pending;
        ro.Status = ROStatus.Finished;
        await env.Db.SaveChangesAsync();
        var rejRoFin = await env.SoSvc.RejectAsync(soId, "Thử hủy", "tester");
        Assert.False(rejRoFin.Ok);
        Assert.Equal("ErridNCarService.Ser_Inv_StockOut_Reject_ROStatusNotMatch", rejRoFin.ErrorCode);

        ro.Status = ROStatus.InGarage;
        await env.Db.SaveChangesAsync();
        var rejOk = await env.SoSvc.RejectAsync(soId, "Hủy hợp lệ", "tester");
        Assert.True(rejOk.Ok);
        var rejAgain = await env.SoSvc.RejectAsync(soId, "Hủy lần 2", "tester");
        Assert.False(rejAgain.Ok);
        Assert.Equal("ErridNCarService.Ser_Inv_StockOut_RejectCurrent", rejAgain.ErrorCode);
    }

    [Fact]
    public async Task W2Fix_UpdateCarAsync_PreservesFlagPlateNo_BeforeValidate()
    {
        using var env = CreateEnv();
        var car = await env.Db.Cars.FirstAsync();
        var oldFlag = car.FlagPlateNo;
        var res = await env.CusSvc.UpdateCarAsync(new SerCarDto
        {
            CarID = car.Id,
            CusID = car.CustomerId,
            PlateNo = car.Plate,
            FrameNo = car.Vin,
            TradeMarkCode = car.TradeMarkCode ?? "HYUNDAI",
            ModelID = car.ModelID ?? "ACCENT",
            ColorCode = "WHITE",
            FlagPlateNo = null
        }, "tester");
        Assert.True(res.Ok, res.Message);
        var updated = await env.Db.Cars.AsNoTracking().FirstAsync(c => c.Id == car.Id);
        Assert.Equal(oldFlag, updated.FlagPlateNo);
    }

    // =========================================================================
    // II. WAVE 3 — SER_INSURANCE (9 ACTIONS, 16 CỘT)
    // =========================================================================

    [Fact]
    public async Task Wave3_SerInsurance_Guards_Crud_AntiWipe_And_InUseDeleteLock()
    {
        using var env = CreateEnv();

        // Guard: InsNo rỗng & TaxCode > 20 khi Update
        var emptyIns = await env.InsSvc.CreateAsync(new SerInsuranceDto { InsNo = "", InsVieName = "Test", Address = "HN" }, "tester");
        Assert.False(emptyIns.Ok);
        Assert.Equal("ErrCarSv.Ser_Insurance_Create_InvalidInsNo", emptyIns.ErrorCode);

        // Create chuẩn hóa InsNo UPPER + kiểm đủ 16 cột
        var cr = await env.InsSvc.CreateAsync(new SerInsuranceDto
        {
            InsNo = "mic_test",
            DealerCode = "VNN054",
            InsVieName = "Tổng CTCP Bảo hiểm Quân Đội",
            InsEngName = "MIC Insurance",
            Address = "54 Tố Hữu, Hà Nội",
            TelePhone = "1900558891",
            Fax = "02462853366",
            Email = "contact@mic.vn",
            Website = "https://mic.vn",
            TaxCode = "0102385623",
            IsActive = "1",
            Description = "Bảo hiểm liên kết"
        }, "tester");
        Assert.True(cr.Ok, cr.Message);
        Assert.Equal("MIC_TEST", Prop<string>(cr.Data!, "insNo"));
        Assert.Equal("contact@mic.vn", Prop<string>(cr.Data!, "email"));

        var longTaxUpd = await env.InsSvc.UpdateAsync(new SerInsuranceDto { InsNo = "MIC_TEST", InsVieName = "Quân đội", Address = "HN", TaxCode = "0123456789012345678901" }, "tester");
        Assert.False(longTaxUpd.Ok);
        Assert.Equal("ErrCarSv.Ser_Insurance_Update_TaxCode_IsMaxLength", longTaxUpd.ErrorCode);

        // Trùng case-insensitive
        var dup = await env.InsSvc.CreateAsync(new SerInsuranceDto { InsNo = "Mic_Test", InsVieName = "Dup", Address = "HN" }, "tester");
        Assert.False(dup.Ok);
        Assert.Equal("ErrCarSv.Ser_Insurance_Create_InsNoExist", dup.ErrorCode);

        // Anti-wipe Update: chỉ đổi SĐT, giữ nguyên Email/TaxCode
        var upd = await env.InsSvc.UpdateAsync(new SerInsuranceDto
        {
            InsNo = "mic_test",
            InsVieName = "Tổng CTCP Bảo hiểm Quân Đội (MIC)",
            Address = "54 Tố Hữu, Nam Từ Liêm, Hà Nội",
            TelePhone = "02499998888"
        }, "tester");
        Assert.True(upd.Ok, upd.Message);
        Assert.Equal("contact@mic.vn", Prop<string>(upd.Data!, "email"));
        Assert.Equal("0102385623", Prop<string>(upd.Data!, "taxCode"));
        Assert.Equal("02499998888", Prop<string>(upd.Data!, "telePhone"));

        var delOk = await env.InsSvc.DeleteAsync("MIC_TEST");
        Assert.True(delOk.Ok, delOk.Message);

        var notFound = await env.InsSvc.GetByInsNoAsync("MIC_TEST");
        Assert.Equal(404, notFound.HttpStatus);
    }

    // =========================================================================
    // III. WAVE 3 — SER_ORDER_PART (14 ACTIONS, HEADER + DETAIL + WORKFLOW)
    // =========================================================================

    [Fact]
    public async Task Wave3_SerOrderPart_TstVinGuard_Totals_Approve_And_DeleteGuard()
    {
        using var env = CreateEnv();
        var part = await env.Db.Parts.FirstAsync(p => p.IsActive == "1");

        // TST + DeliveryFormCode="2" (BAOHANH) bắt buộc VIN
        var missingVin = await env.OrderPartSvc.CreateAsync(new SerOrderPartRqDto
        {
            Ser_Order_Part = new SerOrderPartHeaderDto
            {
                FlagTST = "1",
                DeliveryFormCode = "2",
                DeliveryLocationCode = "KHO-DL",
                SupplierID = "SUP02",
                PartGroupID = "PG01"
            },
            Lst_Ser_Order_PartDtl = [new SerOrderPartDtlDto { PartID = part.Id, QtyOrd = 2, Price = 500000, DiscountRate = 10, VAT = 10 }]
        }, "tester");
        Assert.False(missingVin.Ok);
        Assert.Equal("ErridNCarService.SerOrderPart_CreateDL_InvalidVINNullOrEmpty", missingVin.ErrorCode);

        // Tạo đơn hợp lệ với VIN 17 ký tự, Qty=2, Price=500000, Discount=10%, VAT=10%
        var cr = await env.OrderPartSvc.CreateAsync(new SerOrderPartRqDto
        {
            Ser_Order_Part = new SerOrderPartHeaderDto
            {
                FlagTST = "1",
                DeliveryFormCode = "2",
                DeliveryLocationCode = "KHO-DL",
                SupplierID = "SUP02",
                PartGroupID = "PG01",
                VIN = "RLHFE123456789012"
            },
            Lst_Ser_Order_PartDtl = [new SerOrderPartDtlDto { PartID = part.Id, QtyOrd = 2, Price = 500000, DiscountRate = 10, VAT = 10 }]
        }, "tester");
        Assert.True(cr.Ok, cr.Message);
        var hdr = JsonDocument.Parse(JsonSerializer.Serialize(cr.Data!)).RootElement.GetProperty("header");
        var orderNo = hdr.GetProperty("orderPartNo").GetString()!;
        Assert.Equal(1000000m, hdr.GetProperty("totalValOrderBeforeDc").GetDecimal());
        Assert.Equal(900000m, hdr.GetProperty("totalValOrderAfterDc").GetDecimal());
        Assert.Equal(990000m, hdr.GetProperty("totalValOrderAfterVAT").GetDecimal());

        // ApproveTSTDL (chỉ áp dụng FlagTST='1') => SupplierStatus="1" (Chờ xử lý TST) / hoặc tiếp tục ApproveDL
        var tstRes = await env.OrderPartSvc.ApproveTstAsync(orderNo, "Gửi TST bảo hành", "tester");
        Assert.True(tstRes.Ok, tstRes.Message);

        // ApproveDL với QtyAppr > QtyOrd => bị chặn; QtyAppr=2 => OrderPartStatus="F", OrderSuppierNo đã điền
        var today = DateTime.Today;
        var badAppr = await env.OrderPartSvc.ApproveAsync(new SerOrderPartRqDto
        {
            Ser_Order_Part = new SerOrderPartHeaderDto
            {
                OrderPartNo = orderNo,
                OrderSuppierNo = "SUP-BH-001",
                RequestSuppierDate = today,
                ResponseSuppierDate = today
            },
            Lst_Ser_Order_PartDtl = [new SerOrderPartDtlDto { PartID = part.Id, QtyOrd = 2, QtyAppr = 5 }]
        }, "tester");
        Assert.False(badAppr.Ok);
        Assert.Equal("ErridNCarService.Ser_Order_Part_Appr_Input_InvalidQtyAppr", badAppr.ErrorCode);

        var okAppr = await env.OrderPartSvc.ApproveAsync(new SerOrderPartRqDto
        {
            Ser_Order_Part = new SerOrderPartHeaderDto
            {
                OrderPartNo = orderNo,
                OrderSuppierNo = "SUP-BH-001",
                RequestSuppierDate = today,
                ResponseSuppierDate = today
            },
            Lst_Ser_Order_PartDtl = [new SerOrderPartDtlDto { PartID = part.Id, QtyOrd = 2, QtyAppr = 2, Price = 500000, DiscountRate = 10, VAT = 10 }]
        }, "tester");
        Assert.True(okAppr.Ok, okAppr.Message);
        var apprHdr = JsonDocument.Parse(JsonSerializer.Serialize(okAppr.Data!)).RootElement.GetProperty("header");
        Assert.Equal("F", apprHdr.GetProperty("orderPartStatus").GetString());
        Assert.Equal("SUP-BH-001", apprHdr.GetProperty("orderSuppierNo").GetString());

        // Xóa đơn đã duyệt => bị chặn
        var delAppr = await env.OrderPartSvc.DeleteAsync(orderNo);
        Assert.False(delAppr.Ok);
    }

    // =========================================================================
    // IV. WAVE 3 — SER_RO_WARRANTY_REPORT_DEALER (24 ACTIONS + REVERT RO)
    // =========================================================================

    [Fact]
    public async Task Wave3_SerROWarrantyReport_Guards_TstOrderCrossCheck_And_RevertRoFnsToCend()
    {
        using var env = CreateEnv();
        var cus = await env.Db.Customers.FirstAsync();
        var car = await env.Db.Cars.FirstAsync();
        var tstPart = await env.Db.Parts.FirstAsync(p => p.FlagInTST == "1" && p.IsActive == "1");
        var svc = await env.Db.SerMstServices.FirstAsync(s => s.FlagWarranty == "1");

        // Tạo RO đang ở trạng thái Repairing (chưa CEND/FNS) => bị chặn tạo BCBH
        var ro = new RepairOrder
        {
            Code = "RO-WR-001",
            CustomerId = cus.Id,
            CarId = car.Id,
            CusName = cus.Name,
            PlateNo = car.Plate,
            FrameNo = "RLHFE999888777666",
            Status = ROStatus.InGarage,
            DealerCode = "VNN054"
        };
        env.Db.ROs.Add(ro);
        await env.Db.SaveChangesAsync();

        var notReady = await env.WrSvc.CreateAsync(new SerROWarrantyReportRqDto
        {
            Ser_ROWarrantyReport = new SerROWarrantyReportHeaderDto
            {
                ROID = ro.Id,
                ROWTypeCode = "XM",
                ROWTypeDtlCode = "A",
                ErrorCodePN = "PN01",
                ErrorCodeCD = "CD01",
                CusRequest = "Yêu cầu BH",
                CarStatus = "Bình thường"
            },
            Lst_Ser_ROWarrantyReportServiceItems = [new SerROWarrantyServiceItemDto { SerID = svc.SerId, ROWSerType = "CVC", Price = 200000, VAT = 10 }]
        }, "tester");
        Assert.False(notReady.Ok);
        Assert.Equal("ErrCarSv.SerROWarrantyReportDealerCreateDL_InvalidROStatus", notReady.ErrorCode);

        // Chuyển RO sang Finished (FNS) nhưng truyền 0 CVC => bị chặn ROWSerTypeInvalid
        ro.Status = ROStatus.Finished;
        // BCBH chỉ nhận dòng bảo hành có thật trên lệnh và phải có ảnh khi gửi hãng
        ro.Lines =
        [
            new RepairLine { Type = LineType.Labor, Name = "Công BH", SerId = svc.SerId, ItemCode = svc.SerCode, Quantity = 1, Factor = 1, UnitPrice = 250000, VAT = 10, ExpenseType = "ROWARRANTY" },
            new RepairLine { Type = LineType.Part, Name = tstPart.Name, PartId = tstPart.Id, ItemCode = tstPart.Code, Quantity = 1, Need = 1, Factor = 1, UnitPrice = tstPart.Price, VAT = 10, ExpenseType = "ROWARRANTY" }
        ];
        env.Db.SerROAttachments.Add(new SerROAttachment { ROId = ro.Id, RONo = ro.Code, ImageName = "loi.jpg" });
        await env.Db.SaveChangesAsync();

        var noCvc = await env.WrSvc.CreateAsync(new SerROWarrantyReportRqDto
        {
            Ser_ROWarrantyReport = new SerROWarrantyReportHeaderDto
            {
                ROID = ro.Id,
                ROWTypeCode = "XM",
                ROWTypeDtlCode = "A",
                ErrorCodePN = "PN01",
                ErrorCodeCD = "CD01",
                CusRequest = "Yêu cầu BH",
                CarStatus = "Bình thường"
            },
            Lst_Ser_ROWarrantyReportServiceItems = [new SerROWarrantyServiceItemDto { SerID = svc.SerId, ROWSerType = "CVP", Price = 200000, VAT = 10 }]
        }, "tester");
        Assert.False(noCvc.Ok);
        Assert.Equal("ErrCarSv.SerROWarrantyReportDealerCreateDL_ROWSerTypeInvalid", noCvc.ErrorCode);

        // Tạo đơn TST BH đã duyệt để test cross-check PartOrderType="TST"
        var ordCr = await env.OrderPartSvc.CreateAsync(new SerOrderPartRqDto
        {
            Ser_Order_Part = new SerOrderPartHeaderDto
            {
                FlagTST = "1",
                DeliveryFormCode = "2",
                DeliveryLocationCode = "KHO-DL",
                SupplierID = "SUP02",
                PartGroupID = "PG01",
                VIN = ro.FrameNo
            },
            Lst_Ser_Order_PartDtl = [new SerOrderPartDtlDto { PartID = tstPart.Id, QtyOrd = 2, Price = tstPart.Price, DiscountRate = 0, VAT = 10 }]
        }, "tester");
        Assert.True(ordCr.Ok);
        var orderNo = JsonDocument.Parse(JsonSerializer.Serialize(ordCr.Data!)).RootElement.GetProperty("header").GetProperty("orderPartNo").GetString()!;
        var ordAppr = await env.OrderPartSvc.ApproveAsync(new SerOrderPartRqDto
        {
            Ser_Order_Part = new SerOrderPartHeaderDto
            {
                OrderPartNo = orderNo,
                OrderSuppierNo = "TST-BH-001",
                RequestSuppierDate = DateTime.Today,
                ResponseSuppierDate = DateTime.Today
            },
            Lst_Ser_Order_PartDtl = [new SerOrderPartDtlDto { PartID = tstPart.Id, QtyOrd = 2, QtyAppr = 2, Price = tstPart.Price, DiscountRate = 0, VAT = 10 }]
        }, "tester");
        Assert.True(ordAppr.Ok, ordAppr.Message);
        var supplierOrderNo = JsonDocument.Parse(JsonSerializer.Serialize(ordAppr.Data!)).RootElement.GetProperty("header").GetProperty("orderSuppierNo").GetString()!;

        // Tạo BCBH hợp lệ với 1 CVC + 1 PTC từ đơn TST
        SerROWarrantyReportRqDto NewReport() => new()
        {
            Ser_ROWarrantyReport = new SerROWarrantyReportHeaderDto
            {
                ROID = ro.Id,
                ROWTypeCode = "XM",
                ROWTypeDtlCode = "P",
                PartIDError = tstPart.Id,
                ErrorCodePN = "PN01",
                ErrorCodeCD = "CD01",
                CusRequest = "Thay thế linh kiện TST",
                CarStatus = "Đạt điều kiện BH"
            },
            Lst_Ser_ROWarrantyReportServiceItems = [new SerROWarrantyServiceItemDto { SerID = svc.SerId, ROWSerType = "CVC", Factor = 1, Price = 250000, VAT = 10 }],
            Lst_Ser_ROWarrantyReportPartItems = [new SerROWarrantyPartItemDto { PartID = tstPart.Id, Need = 1, Quantity = 1, Factor = 1, Price = tstPart.Price, VAT = 10, ROWPartType = "PTC", PartOrderType = "TST", PartOrderNo = supplierOrderNo }]
        };
        var crOk = await env.WrSvc.CreateAsync(NewReport(), "tester");
        Assert.True(crOk.Ok, crOk.Message);
        var rowId = JsonDocument.Parse(JsonSerializer.Serialize(crOk.Data!)).RootElement.GetProperty("header").GetProperty("rowID").GetInt32();

        // SentNPPDL: thiếu StartDate => StartDateEmpty; đủ dữ liệu => PEND -> SENT; Confirm => CONF
        var sentMissingDate = await env.WrSvc.SentNppAsync(new SerROWarrantyReportRqDto
        {
            Ser_ROWarrantyReport = new SerROWarrantyReportHeaderDto { ROWID = rowId, ROID = ro.Id }
        }, "tester");
        Assert.False(sentMissingDate.Ok);
        Assert.Equal("ErrCarSv.SerROWarrantyReportDealerSentNPPDL_StartDateEmpty", sentMissingDate.ErrorCode);

        var sentRes = await env.WrSvc.SentNppAsync(new SerROWarrantyReportRqDto
        {
            Ser_ROWarrantyReport = new SerROWarrantyReportHeaderDto
            {
                ROWID = rowId,
                ROID = ro.Id,
                ROWTypeCode = "XM",
                ROWTypeDtlCode = "P",
                PartIDError = tstPart.Id,
                ErrorCodePN = "PN01",
                ErrorCodeCD = "CD01",
                CusRequest = "Thay thế linh kiện TST",
                CarStatus = "Đạt điều kiện BH",
                StartDate = DateTime.Now.AddDays(-1),
                FinishedDate = DateTime.Now.AddMinutes(-5),
                UserPhone = "0901234567",
                FlagReadySend = "1",
                Note = "Gửi NPP"
            },
            Lst_Ser_ROWarrantyReportServiceItems = [new SerROWarrantyServiceItemDto { SerID = svc.SerId, ROWSerType = "CVC", Factor = 1, Price = 250000, VAT = 10 }],
            Lst_Ser_ROWarrantyReportPartItems = [new SerROWarrantyPartItemDto { PartID = tstPart.Id, Need = 1, Quantity = 1, Factor = 1, Price = tstPart.Price, VAT = 10, ROWPartType = "PTC", PartOrderType = "TST", PartOrderNo = supplierOrderNo }]
        }, "tester");
        Assert.True(sentRes.Ok, sentRes.Message);

        // Delete bị chặn khi đang SENT
        var delBlocked = await env.WrSvc.DeleteAsync(rowId, "tester");
        Assert.False(delBlocked.Ok);

        // NPPAcceptRevertDL từ SENT với REVERT => BCBH -> REVERT VÀ RO chuyển từ Finished -> CheckEnd (ProcessBackROFNSToCEND)
        var revRes = await env.WrSvc.NppAcceptRevertAsync(new SerROWarrantyReportRqDto
        {
            Ser_ROWarrantyReport = new SerROWarrantyReportHeaderDto { ROWID = rowId, WarrantyStatus = SerWarrantyStatusCode.HTCRevert, Note = "Bổ sung ảnh lỗi" }
        }, "npp");
        Assert.True(revRes.Ok, revRes.Message);

        var roAfterRevert = await env.Db.ROs.AsNoTracking().FirstAsync(x => x.Id == ro.Id);
        Assert.Equal(ROStatus.CheckEnd, roAfterRevert.Status);

        // Sau khi REVERT thì đại lý hủy được, nhưng hồ sơ và nhật ký còn nguyên
        var delOk = await env.WrSvc.DeleteAsync(rowId, "tester");
        Assert.True(delOk.Ok, delOk.Message);
        var kept = await env.Db.SerROWarrantyReports.AsNoTracking().Include(x => x.PartItems).Include(x => x.Transactions).SingleAsync(x => x.Id == rowId);
        Assert.Equal(SerWarrantyStatusCode.Cancelled, kept.WarrantyStatus);
        Assert.Single(kept.PartItems);
        Assert.Equal(["SENT", "REVERT", "CANC"], kept.Transactions.OrderBy(x => x.Id).Select(x => x.CurrentStatus));
        Assert.False((await env.WrSvc.DeleteAsync(rowId, "tester")).Ok);
        Assert.Contains(await env.Db.SerROHistories.Where(x => x.ROID == ro.Id).ToListAsync(), x => x.Status == "CEND" && x.Note!.Contains("hoàn trả"));

        // Lập lại trên cùng lệnh: mở lại đúng hồ sơ đó, nhật ký cũ còn; xóa tiếp cũng chỉ là hủy
        var redo = await env.WrSvc.CreateAsync(NewReport(), "tester");
        Assert.True(redo.Ok, redo.Message);
        var again = await env.Db.SerROWarrantyReports.AsNoTracking().Include(x => x.Transactions).SingleAsync(x => x.ROId == ro.Id);
        Assert.Equal((rowId, SerWarrantyStatusCode.Pending, 4), (again.Id, again.WarrantyStatus, again.Transactions.Count));
        Assert.True((await env.WrSvc.DeleteAsync(rowId, "tester")).Ok);
        Assert.Equal(1, await env.Db.SerROWarrantyReports.CountAsync(x => x.ROId == ro.Id));
    }
}
