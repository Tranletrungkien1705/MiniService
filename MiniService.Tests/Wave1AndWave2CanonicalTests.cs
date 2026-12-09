using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>
/// Bộ Unit Tests cho toàn bộ bản vá Wave 1 (SerRO + SerCustomer) và Wave 2 (SerMSTPart + SerInvQuote + SerInvStockOut).
/// </summary>
public class Wave1AndWave2CanonicalTests
{
    private sealed class FakeIntegration : IIntegrationService
    {
        public Task<EInvoiceResult> PushEInvoiceAsync(RepairOrder ro) =>
            Task.FromResult(new EInvoiceResult(true, "Accepted", "TCT-TEST-001", null));
        public Task NotifyCustomerAsync(RepairOrder ro) => Task.CompletedTask;
        public Task<VehicleStatus> LookupVehicleAsync(string? plate, string? vin) =>
            Task.FromResult(new VehicleStatus(false, false, null, null, null, false, false, null, null, null));
        public Task<ClaimResult> FileInsuranceClaimAsync(string? plate, decimal amount, string? description) =>
            Task.FromResult(new ClaimResult(true, "BT2608-001", "Đã khai báo", null));
        public Task<string?> EarnLoyaltyAsync(string? phone, string? name, decimal amount, string? refNo) =>
            Task.FromResult<string?>("HV260001 +100đ");
    }

    private static (AppDbContext db, SerRoCanonicalService roSvc, SerCustomerCarService cusSvc,
        SerMstPartService partSvc, SerInvQuoteService quoteSvc, SerInvStockOutService soSvc, SqliteConnection cn) CreateEnv()
    {
        var cn = new SqliteConnection("DataSource=:memory:");
        cn.Open();
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(cn).Options;
        var db = new AppDbContext(opts, new TenantContext());
        Seeder.SeedAsync(db).GetAwaiter().GetResult();

        var legacyRo = new RoService(db, new FakeIntegration());
        return (
            db,
            new SerRoCanonicalService(db, legacyRo),
            new SerCustomerCarService(db),
            new SerMstPartService(db),
            new SerInvQuoteService(db),
            new SerInvStockOutService(db),
            cn);
    }

    // ==================== WAVE 1 AUDIT FIXES: SerCustomer & SerCar ====================

    [Fact]
    public async Task SerCustomer_CreateGuards_PrefixVaPartialUpdateKhongWipeCot()
    {
        var (db, _, cusSvc, _, _, _, cn) = CreateEnv();
        using var _ = cn;

        // Guard ký tự đặc biệt & prefix Ser_Customer_*
        var badChar = await cusSvc.CreateCustomerAsync(new SerCustomerDto
        {
            CusName = "Nguyen <script>", Sex = "1", Address = "12 Lang Ha", Mobile = "0909000111", ProvinceCode = "01", DistrictCode = "006"
        }, "tester");
        Assert.False(badChar.Ok);
        Assert.Equal("Ser_Customer_Create_InvalidSpecialCharacter", badChar.ErrorCode);

        // Guard DOB ngoài khoảng
        var badDob = await cusSvc.CreateCustomerAsync(new SerCustomerDto
        {
            CusName = "Le Van A", Sex = "1", Address = "12 Lang Ha", Mobile = "0909000111",
            ProvinceCode = "01", DistrictCode = "006", DOB = DateTime.Today.AddDays(5)
        }, "tester");
        Assert.False(badDob.Ok);
        Assert.Equal("Ser_Customer_Create_DOB_IsOutOfRange", badDob.ErrorCode);

        // Tạo KH đầy đủ Bank/Cont/TaxCode/IDCardNo
        var created = await cusSvc.CreateCustomerAsync(new SerCustomerDto
        {
            CusName = "Pham Van Minh", Sex = "1", Address = "99 Cau Giay", Mobile = "0912345678",
            ProvinceCode = "01", DistrictCode = "006", Bank = "Vietcombank", BankAccountNo = "001100999",
            ContName = "Chi Hoa", TaxCode = "0109998888", IDCardNo = "001090099999"
        }, "tester");
        Assert.True(created.Ok);
        var cusId = (await db.Customers.OrderByDescending(x => x.Id).FirstAsync()).Id;

        // Partial Update: KHÔNG gửi Bank/ContName/TaxCode -> phải giữ nguyên (không wipe null!)
        var updated = await cusSvc.UpdateCustomerAsync(new SerCustomerDto
        {
            CusID = cusId, CusName = "Pham Van Minh Updated", Sex = "1", Address = "100 Cau Giay",
            Mobile = "0912345678", ProvinceCode = "01", DistrictCode = "006"
        }, "tester");
        Assert.True(updated.Ok);

        var reloaded = await db.Customers.FirstAsync(x => x.Id == cusId);
        Assert.Equal("Vietcombank", reloaded.Bank);
        Assert.Equal("001100999", reloaded.BankAccountNo);
        Assert.Equal("Chi Hoa", reloaded.ContName);
        Assert.Equal("0109998888", reloaded.TaxCode);

        // Exact match TaxCode / IDCardNo: substring không được khớp
        var exactMiss = await cusSvc.SearchCustomerCarAsync(null, null, null, null, null, null, null, null, null, null, "001090", null, null, false, 0, 10);
        Assert.Equal(0, exactMiss.ItemCount);
        var exactHit = await cusSvc.SearchCustomerCarAsync(null, null, null, null, null, null, null, null, null, null, "001090099999", null, null, false, 0, 10);
        Assert.Equal(1, exactHit.ItemCount);
    }

    [Fact]
    public async Task SerCar_FlagPlateNo0KhongDauGach_GuardsVaPartialUpdateKhongWipeBaoHiem()
    {
        var (db, _, cusSvc, _, _, _, cn) = CreateEnv();
        using var _ = cn;
        var cusId = (await db.Customers.FirstAsync()).Id;

        // Guard ký tự biển số không hợp lệ khi FlagPlateNo=1
        var badPlate = await cusSvc.CreateCarAsync(new SerCarDto
        {
            CusID = cusId, FlagPlateNo = "1", PlateNo = "30A@###!", FrameNo = "VIN12345",
            ModelID = "ACC24", TradeMarkCode = "HYUNDAI"
        }, "tester");
        Assert.False(badPlate.Ok);
        Assert.Equal("Ser_Car_Create_PlateNoInvalidCharacters", badPlate.ErrorCode);

        // Guard ngày hết hạn BH < ngày bắt đầu BH
        var badInsDate = await cusSvc.CreateCarAsync(new SerCarDto
        {
            CusID = cusId, FlagPlateNo = "0", FrameNo = "VIN8888", ModelID = "ACC24", TradeMarkCode = "HYUNDAI",
            InsStartDate = new DateTime(2026, 5, 1), InsFinishedDate = new DateTime(2026, 4, 1)
        }, "tester");
        Assert.False(badInsDate.Ok);
        Assert.Equal("Ser_Car_Create_InvalidInsFinishedDate", badInsDate.ErrorCode);

        // Guard InsContractNo phải là số
        var badContract = await cusSvc.CreateCarAsync(new SerCarDto
        {
            CusID = cusId, FlagPlateNo = "0", FrameNo = "VIN8888", ModelID = "ACC24", TradeMarkCode = "HYUNDAI",
            InsContractNo = "HD-ABC"
        }, "tester");
        Assert.False(badContract.Ok);
        Assert.Equal("Ser_Car_Create_InvalidInsContractNo", badContract.ErrorCode);

        // FlagPlateNo = '0' => DealerCode + FrameNo (BỎ dấu '-')
        var created = await cusSvc.CreateCarAsync(new SerCarDto
        {
            CusID = cusId, DealerCode = "VNN054", FlagPlateNo = "0", FrameNo = "RLH000999",
            ModelID = "ACC24", TradeMarkCode = "HYUNDAI", InsNo = "PVI", InsName = "Bảo hiểm PVI",
            InsContractNo = "123456789", InsStartDate = new DateTime(2026, 1, 1), InsFinishedDate = new DateTime(2027, 1, 1)
        }, "tester");
        Assert.True(created.Ok);
        var car = await db.Cars.OrderByDescending(c => c.Id).FirstAsync();
        Assert.Equal("VNN054RLH000999", car.Plate);

        // Partial Update không gửi cụm BH -> giữ nguyên InsNo / InsContractNo
        var upd = await cusSvc.UpdateCarAsync(new SerCarDto
        {
            CarID = car.Id, CusID = cusId, DealerCode = "VNN054", FlagPlateNo = "0",
            FrameNo = "RLH000999", ModelID = "ACC24", TradeMarkCode = "HYUNDAI", CurrentKm = 12000
        }, "tester");
        Assert.True(upd.Ok);
        var reloaded = await db.Cars.FirstAsync(c => c.Id == car.Id);
        Assert.Equal("PVI", reloaded.InsNo);
        Assert.Equal("123456789", reloaded.InsContractNo);
        Assert.Equal(12000, reloaded.CurrentKm);
    }

    // ==================== WAVE 1 AUDIT FIXES: SerRO ====================

    [Fact]
    public async Task SerRO_UpsertLinesGiuItemID_KhongWipeHeader_VaCongThucPaidChinhXac()
    {
        var (db, roSvc, _, _, _, _, cn) = CreateEnv();
        using var _ = cn;
        var car = await db.Cars.Include(c => c.Customer).FirstAsync();
        car.InsNo = "BV01";
        car.InsName = "Bảo Việt";
        car.InsFinishedDate = DateTime.Today.AddMonths(6);
        await db.SaveChangesAsync();

        var created = await roSvc.CreateAsync(new SerRoCreateUpdateDto
        {
            Ser_RO = new SerRoHeaderDto
            {
                CarID = car.Id, CusID = car.CustomerId, CusName = car.Customer.Name,
                PlateNo = car.Plate, FrameNo = car.Vin, ModelID = car.ModelID, Km = 30000,
                CheckInDate = DateTime.Now, PlanedDeliveryDate = DateTime.Now.AddHours(5),
                Remark = "Ghi chú ban đầu", ReceptionFNo = "PTN-001",
                InsuranceMienThuong = 500000, InsuranceCheTai = 0
            },
            Lst_Ser_ROServiceItems =
            [
                new SerRoServiceItemDto { SerCode = "S1", SerName = "Sửa thân vỏ", Price = 2000000, Factor = 1, VAT = 10, ExpenseType = "ROINSURANCE", EngineerID = "KTV01", EngineerName = "Hùng" },
                new SerRoServiceItemDto { SerCode = "S2", SerName = "Bảo dưỡng", Price = 1000000, Factor = 1, VAT = 10, ExpenseType = "ROREPAIR" }
            ],
            Lst_Ser_ROPartItems = []
        }, "cvdv");
        Assert.True(created.Ok, created.Message);

        var ro = await db.ROs.Include(r => r.Lines).OrderByDescending(r => r.Id).FirstAsync();
        Assert.Equal(1, await db.SerROServiceItemEngineers.CountAsync(e => e.ROId == ro.Id));
        var svc1 = ro.Lines.First(l => l.ItemCode == "S1");
        var svc2 = ro.Lines.First(l => l.ItemCode == "S2");
        svc1.Status = "1"; // Giả sử công việc 1 đã hoàn thành
        await db.SaveChangesAsync();

        // UpdateDL KHÔNG truyền Remark/ReceptionFNo -> phải giữ nguyên + giữ ItemID & Status='1' của svc1
        var upd = await roSvc.UpdateAsync(new SerRoCreateUpdateDto
        {
            Ser_RO = new SerRoHeaderDto
            {
                ROID = ro.Id, CarID = car.Id, CusID = car.CustomerId, CusName = car.Customer.Name,
                PlateNo = car.Plate, FrameNo = car.Vin, ModelID = car.ModelID, Km = 30500,
                CheckInDate = ro.IntakeAt, PlanedDeliveryDate = ro.ExpectedDelivery
            },
            Lst_Ser_ROServiceItems =
            [
                new SerRoServiceItemDto { ItemID = svc1.Id, SerCode = "S1", SerName = "Sửa thân vỏ (cập nhật)", Price = 2000000, Factor = 1, VAT = 10, ExpenseType = "ROINSURANCE", EngineerID = "KTV01" },
                new SerRoServiceItemDto { ItemID = svc2.Id, SerCode = "S2", SerName = "Bảo dưỡng", Price = 1000000, Factor = 1, VAT = 10, ExpenseType = "ROREPAIR" }
            ],
            Lst_Ser_ROPartItems = []
        }, "cvdv");
        Assert.True(upd.Ok, upd.Message);

        var roAfter = await db.ROs.Include(r => r.Lines).FirstAsync(r => r.Id == ro.Id);
        Assert.Equal("Ghi chú ban đầu", roAfter.Remark);
        Assert.Equal("PTN-001", roAfter.ReceptionFNo);
        Assert.Equal(500000, roAfter.InsuranceMienThuong);
        Assert.Equal("1", roAfter.Lines.First(l => l.Id == svc1.Id).Status);

        // Chuyển HRO -> thử UpdateRODL với LevelOfInspection='L2' khi có ReceptionFNo => phải CHẶN
        Assert.True((await roSvc.CreateROAsync(ro.Id, "cvdv")).Ok);
        var badLevel = await roSvc.UpdateROAsync(new SerRoHeaderDto { ROID = ro.Id, LevelOfInspection = "L2", StartDate = DateTime.Now }, "cvdv");
        Assert.False(badLevel.Ok);
        Assert.Equal("SerRO_UpdateRODL_InvalidLevelOfInspection", badLevel.ErrorCode);

        // Thử nhảy cóc TargetStatus="PAID" từ HRO => phải CHẶN
        var badJump = await roSvc.UpdateROAsync(new SerRoHeaderDto { ROID = ro.Id, LevelOfInspection = "2", TargetStatus = "PAID", TotalActHours = 2 }, "cvdv");
        Assert.False(badJump.Ok);
        Assert.Equal("SerRO_UpdateRODL_ROStatusNotMatched", badJump.ErrorCode);

        // Đi đúng quy trình HRO -> INGA -> AllSvcOK (RPRD) -> CEND -> Maintance -> PAID
        Assert.True((await roSvc.UpdateROAsync(new SerRoHeaderDto { ROID = ro.Id, LevelOfInspection = "2", StartDate = DateTime.Now }, "cvdv")).Ok);
        Assert.True((await roSvc.UpdateServiceItemsStatusAsync(ro.Id, [new SerRoServiceItemDto { ItemID = svc2.Id, Status = "1" }], "ktv")).Ok);

        // Gọi lại UpdateServiceItemsStatus khi đã RPRD & all OK => phải CHẶN
        var dupSvc = await roSvc.UpdateServiceItemsStatusAsync(ro.Id, [new SerRoServiceItemDto { ItemID = svc2.Id, Status = "1" }], "ktv");
        Assert.False(dupSvc.Ok);
        Assert.Equal("SerRO_Update_ServiceItemsStatusRODL_ServiceStatusNotMatched", dupSvc.ErrorCode);

        Assert.True((await roSvc.UpdateStatusToCheckEndAsync(ro.Id, "qa")).Ok);
        Assert.True((await roSvc.UpdateMaintanceAsync(new SerRoHeaderDto
        {
            ROID = ro.Id, ReminderMaintanceDate = DateTime.Today.AddMonths(3), ReminderMaintanceKm = 35000, WorkDoneSoon = "Thay dầu"
        }, "cvdv")).Ok);

        // PAID: customerPayment = 1.100.000, InsuranceDeductible = 500.000 (giữ nguyên khi không truyền!) => tổng KH trả = 1.600.000
        // Truyền AmountDiscountOther = 1.500.000 <= 1.600.000 phải HỢP LỆ (trước vá bị chặn sai vì chỉ so với 1.100.000)
        var paid = await roSvc.UpdateStatusToPaidAsync(new SerRoHeaderDto
        {
            ROID = ro.Id, AmountDiscountOther = 1500000, AmountFromMC = 0
        }, "cashier");
        Assert.True(paid.Ok, paid.Message);

        var roPaid = await db.ROs.FirstAsync(r => r.Id == ro.Id);
        Assert.Equal(500000, roPaid.InsuranceMienThuong);
        Assert.Equal(500000, roPaid.InsuranceDeductible);
    }

    // ==================== WAVE 2: SerMSTPart ====================

    [Fact]
    public async Task SerMstPart_Guards_PartialUpdate_TstLock_InUseLock()
    {
        var (db, _, _, partSvc, quoteSvc, _, cn) = CreateEnv();
        using var _ = cn;

        // Guard VAT > 100
        var badVat = await partSvc.CreateAsync(new SerMstPartDto
        {
            PartCode = "PT-BAD", VieName = "Test", Unit = "cái", PartGroupID = "PG01", PartTypeID = "PT01",
            Cost = 10000, Price = 20000, VAT = 120, MinQuantity = 5
        }, "admin");
        Assert.False(badVat.Ok);
        Assert.Equal("ErrCarSv.Ser_MST_Part_Create_VATHasRangeFrom0To100", badVat.ErrorCode);

        // Guard PartGroupID không tồn tại
        var badGrp = await partSvc.CreateAsync(new SerMstPartDto
        {
            PartCode = "PT-BAD", VieName = "Test", Unit = "cái", PartGroupID = "NO_SUCH", PartTypeID = "PT01",
            Cost = 10000, Price = 20000, VAT = 10, MinQuantity = 5
        }, "admin");
        Assert.False(badGrp.Ok);
        Assert.Equal("ErrCarSv.Ser_MST_Part_Create_PartGroupIDNotExist", badGrp.ErrorCode);

        // Tạo mới chuẩn
        var created = await partSvc.CreateAsync(new SerMstPartDto
        {
            PartCode = "PT-NEW-01", VieName = "Dây curoa tổng", EngName = "V-Belt", Unit = "cái",
            PartGroupID = "PG01", PartTypeID = "PT02", Cost = 200000, Price = 350000, VAT = 10,
            Quantity = 20, MinQuantity = 5, Location = "K3-B02", FlagInTST = "0"
        }, "admin");
        Assert.True(created.Ok, created.Message);
        var part = await db.Parts.FirstAsync(p => p.Code == "PT-NEW-01");

        // Partial Update chỉ đổi Price -> KHÔNG wipe Cost, EngName, Location, MinQuantity!
        var upd = await partSvc.UpdateAsync(new SerMstPartDto { PartID = part.Id, Price = 390000 }, "admin");
        Assert.True(upd.Ok);
        var reloaded = await db.Parts.FirstAsync(p => p.Id == part.Id);
        Assert.Equal(390000, reloaded.Price);
        Assert.Equal(200000, reloaded.Cost);
        Assert.Equal("V-Belt", reloaded.EngName);
        Assert.Equal("K3-B02", reloaded.Location);
        Assert.Equal(5, reloaded.MinQuantity);

        // Guard không cho xóa phụ tùng TST (PT002 seeded có FlagInTST='1')
        var tstPart = await db.Parts.FirstAsync(p => p.Code == "PT002");
        var delTst = await partSvc.DeleteAsync(tstPart.Id);
        Assert.False(delTst.Ok);
        Assert.Equal("Ser_Mst_Part_PartCode_Is_FlagInTST", delTst.ErrorCode);

        // Đưa PT-NEW-01 vào 1 báo giá -> guard không cho xóa phụ tùng đang sử dụng
        var cusId = (await db.Customers.FirstAsync()).Id;
        var q = await quoteSvc.CreateAsync(new SerInvQuoteCreateUpdateDto
        {
            Ser_Inv_Quote = new SerInvQuoteHeaderDto { CusID = cusId },
            Lst_Ser_Inv_QuotePartItems = [new SerInvQuoteItemDto { PartID = part.Id, Quantity = 2, Price = 390000, VAT = 10 }]
        }, "sales");
        Assert.True(q.Ok, q.Message);

        var delInUse = await partSvc.DeleteAsync(part.Id);
        Assert.False(delInUse.Ok);
        Assert.Equal("ErrCarSv.Ser_Part_NotDelete", delInUse.ErrorCode);
    }

    // ==================== WAVE 2: SerInvQuote ====================

    [Fact]
    public async Task SerInvQuote_CongThucTienVat_TstVatLock_DuplicatePart_SooDeleteGuard()
    {
        var (db, _, _, _, quoteSvc, _, cn) = CreateEnv();
        using var _ = cn;
        var cusId = (await db.Customers.FirstAsync()).Id;
        var ptNormal = await db.Parts.FirstAsync(p => p.Code == "PT001"); // VAT=10, FlagInTST=0
        var ptTst = await db.Parts.FirstAsync(p => p.Code == "PT002");    // VAT=10, FlagInTST=1

        // Guard trùng PartID
        var dup = await quoteSvc.CreateAsync(new SerInvQuoteCreateUpdateDto
        {
            Ser_Inv_Quote = new SerInvQuoteHeaderDto { CusID = cusId },
            Lst_Ser_Inv_QuotePartItems =
            [
                new SerInvQuoteItemDto { PartID = ptNormal.Id, Quantity = 1, Price = 650000, VAT = 10 },
                new SerInvQuoteItemDto { PartID = ptNormal.Id, Quantity = 2, Price = 650000, VAT = 10 }
            ]
        }, "sales");
        Assert.False(dup.Ok);
        Assert.Equal("ErridNCarService.SerInvQuote_CreateDL_DuplicatePartID", dup.ErrorCode);

        // Guard khóa VAT của phụ tùng TST (chuẩn 10%, gửi 8% -> phải chặn!)
        var badTstVat = await quoteSvc.CreateAsync(new SerInvQuoteCreateUpdateDto
        {
            Ser_Inv_Quote = new SerInvQuoteHeaderDto { CusID = cusId },
            Lst_Ser_Inv_QuotePartItems = [new SerInvQuoteItemDto { PartID = ptTst.Id, Quantity = 1, Price = 180000, VAT = 8 }]
        }, "sales");
        Assert.False(badTstVat.Ok);
        Assert.Equal("ErridNCarService.SerInvQuote_CreateDL_VATNotMatchValue", badTstVat.ErrorCode);

        // Tạo báo giá hợp lệ: 2 * 650000 = 1.300.000, chiết khấu 10% => 1.170.000, VAT 10% => 117.000, tổng = 1.287.000
        var created = await quoteSvc.CreateAsync(new SerInvQuoteCreateUpdateDto
        {
            Ser_Inv_Quote = new SerInvQuoteHeaderDto { CusID = cusId, Remark = "Báo giá test" },
            Lst_Ser_Inv_QuotePartItems =
            [
                new SerInvQuoteItemDto { PartID = ptNormal.Id, Quantity = 2, Price = 650000, DiscountRate = 10, VAT = 10 }
            ]
        }, "sales");
        Assert.True(created.Ok, created.Message);

        var quote = await db.SerInvQuotes.Include(x => x.Items).OrderByDescending(x => x.Id).FirstAsync();
        Assert.Equal(1170000m, quote.TotalBeforeVat);
        Assert.Equal(117000m, quote.TotalVat);
        Assert.Equal(1287000m, quote.SumAmount);

        // Tạo SOO -> Status chuyển sang "3" -> Update & Delete đều phải bị chặn!
        var soo = await quoteSvc.CreateStockOutOrderAsync(quote.Id, "sales");
        Assert.True(soo.Ok);
        var delBlocked = await quoteSvc.DeleteAsync(quote.Id);
        Assert.False(delBlocked.Ok);
        Assert.Equal("ErridNCarService.Ser_Inv_Quote_SOONotDelete", delBlocked.ErrorCode);

        var updBlocked = await quoteSvc.UpdateAsync(new SerInvQuoteCreateUpdateDto
        {
            Ser_Inv_Quote = new SerInvQuoteHeaderDto { QuoteID = quote.Id, CusID = cusId },
            Lst_Ser_Inv_QuotePartItems = [new SerInvQuoteItemDto { PartID = ptNormal.Id, Quantity = 1, Price = 650000, VAT = 10 }]
        }, "sales");
        Assert.False(updBlocked.Ok);
        Assert.Equal("ErridNCarService.SerInvQuote_UpdateDL_StatusValueNotMatch", updBlocked.ErrorCode);
    }

    // ==================== WAVE 2: SerInvStockOut (Anti-Negative GroupBy + Side-Effects + RO Link) ====================

    [Fact]
    public async Task SerInvStockOut_TrungPhuTungGroupBySum_ChongXuatAmVaVuotDonDat()
    {
        var (db, _, _, _, quoteSvc, soSvc, cn) = CreateEnv();
        using var _ = cn;
        var cusId = (await db.Customers.FirstAsync()).Id;
        var ptBugi = await db.Parts.FirstAsync(p => p.Code == "PT005"); // OnHand = 3

        // Báo giá đặt 5 cái Bugi (tồn hiện có chỉ = 3)
        var qRes = await quoteSvc.CreateAsync(new SerInvQuoteCreateUpdateDto
        {
            Ser_Inv_Quote = new SerInvQuoteHeaderDto { CusID = cusId },
            Lst_Ser_Inv_QuotePartItems = [new SerInvQuoteItemDto { PartID = ptBugi.Id, Quantity = 5, Price = 120000, VAT = 10 }]
        }, "sales");
        Assert.True(qRes.Ok);
        var quote = await db.SerInvQuotes.OrderByDescending(q => q.Id).FirstAsync();
        await quoteSvc.CreateStockOutOrderAsync(quote.Id, "sales");
        var sooId = (await db.SerInvQuotes.FirstAsync(x => x.Id == quote.Id)).StockOutOrderID!.Value;

        // Tấn công tách 2 dòng trùng PartID: 2 + 2 = 4 (> OnHand=3, dù mỗi dòng riêng lẻ 2 <= 3!) -> PHẢI CHẶN!
        var splitOverStock = await soSvc.CreateAsync(new SerInvStockOutRequestDto
        {
            Ser_Inv_StockOut = new SerInvStockOutHeaderDto { StockOutType = "2", StockOutOrderID = sooId },
            Lst_Ser_Inv_StockOutOrderStockOut = [new SerInvStockOutOrderLinkDto { StockOutOrderID = sooId }],
            Lst_Ser_Inv_StockOutDetail =
            [
                new SerInvStockOutDetailDto { PartID = ptBugi.Id, Quantity = 2, Price = 120000, VAT = 10, PlanLocationID = "K1-C01" },
                new SerInvStockOutDetailDto { PartID = ptBugi.Id, Quantity = 2, Price = 120000, VAT = 10, PlanLocationID = "K1-C02" }
            ]
        }, "wh");
        Assert.False(splitOverStock.Ok);
        Assert.Equal("ErridNCarService.SerInvStockOut_InStockNotEnough", splitOverStock.ErrorCode);

        // Tấn công tách 2 dòng vượt OrderQuantity (3 + 3 = 6 > OrderQty=5) -> PHẢI CHẶN với OutQuantityOverOrderQuantity!
        ptBugi.OnHand = 10;
        await db.SaveChangesAsync();
        var splitOverOrder = await soSvc.CreateAsync(new SerInvStockOutRequestDto
        {
            Ser_Inv_StockOut = new SerInvStockOutHeaderDto { StockOutType = "2", StockOutOrderID = sooId },
            Lst_Ser_Inv_StockOutOrderStockOut = [new SerInvStockOutOrderLinkDto { StockOutOrderID = sooId }],
            Lst_Ser_Inv_StockOutDetail =
            [
                new SerInvStockOutDetailDto { PartID = ptBugi.Id, Quantity = 3, Price = 120000, VAT = 10, PlanLocationID = "K1-C01" },
                new SerInvStockOutDetailDto { PartID = ptBugi.Id, Quantity = 3, Price = 120000, VAT = 10, PlanLocationID = "K1-C02" }
            ]
        }, "wh");
        Assert.False(splitOverOrder.Ok);
        Assert.Equal("ErridNCarService.SerInvStockOut_CreateDL_OutQuantityOverOrderQuantity", splitOverOrder.ErrorCode);
    }

    [Fact]
    public async Task SerInvStockOut_ServiceFlowLienKetRO_TruTonKhongDouble_HoanTonKhiRevertVaReject()
    {
        var (db, roSvc, _, _, _, soSvc, cn) = CreateEnv();
        using var _ = cn;

        var car = await db.Cars.Include(c => c.Customer).FirstAsync();
        var oil = await db.Parts.FirstAsync(p => p.Code == "PT001"); // OnHand = 40
        int initialOnHand = oil.OnHand;

        // 1. Tạo RO Wave 1 có 1 dòng phụ tùng gắn PartId = oil.Id (Quantity = 3)
        var roRes = await roSvc.CreateAsync(new SerRoCreateUpdateDto
        {
            Ser_RO = new SerRoHeaderDto
            {
                CarID = car.Id, CusID = car.CustomerId, CusName = car.Customer.Name,
                PlateNo = car.Plate, FrameNo = car.Vin, ModelID = car.ModelID, Km = 26000,
                CheckInDate = DateTime.Now, PlanedDeliveryDate = DateTime.Now.AddHours(3)
            },
            Lst_Ser_ROServiceItems = [new SerRoServiceItemDto { SerCode = "S1", SerName = "Thay dầu", Price = 200000, Factor = 1, VAT = 10 }],
            Lst_Ser_ROPartItems = [new SerRoPartItemDto { PartID = oil.Id, PartCode = oil.Code, VieName = oil.Name, Quantity = 3, Price = oil.Price, Factor = 1, VAT = 10 }]
        }, "cvdv");
        Assert.True(roRes.Ok, roRes.Message);
        var ro = await db.ROs.OrderByDescending(r => r.Id).FirstAsync();

        // 2. Tạo phiếu yêu cầu xuất kho từ RO (Wave 1) -> xóa RO phải bị CHẶN (Ser_RO_Delete_ExistStockOut)!
        var sooRes = await roSvc.GetOrCreateStockOutOrderAsync(ro.Id, "cvdv");
        Assert.True(sooRes.Ok, sooRes.Message);
        var order = await db.SerStockOutOrders.FirstAsync(x => x.ROId == ro.Id);

        var delRoBlocked = await roSvc.DeleteAsync(ro.Id);
        Assert.False(delRoBlocked.Ok);
        Assert.Equal("Ser_RO_Delete_ExistStockOut", delRoBlocked.ErrorCode);

        // 3. Lập phiếu xuất kho dịch vụ (Status=1 Pending -> CHƯA trừ tồn)
        var createSo = await soSvc.CreateAsync(new SerInvStockOutRequestDto
        {
            Ser_Inv_StockOut = new SerInvStockOutHeaderDto { StockOutType = "1", StockOutOrderID = order.Id, Description = "Xuất thay dầu RO" },
            Lst_Ser_Inv_StockOutOrderStockOut = [new SerInvStockOutOrderLinkDto { StockOutOrderID = order.Id }],
            Lst_Ser_Inv_StockOutDetail = [new SerInvStockOutDetailDto { PartID = oil.Id, Quantity = 3, Price = oil.Price, VAT = 10, PlanLocationID = "K1-A01" }]
        }, "wh");
        Assert.True(createSo.Ok, createSo.Message);
        var so = await db.SerInvStockOuts.OrderByDescending(x => x.Id).FirstAsync();
        Assert.Equal(initialOnHand, (await db.Parts.FirstAsync(p => p.Id == oil.Id)).OnHand);

        // P0-7: chỉ RO đã lập lệnh (HRO) và đã phân công KTV mới được đẩy sang InGarage khi xuất kho.
        var roTracked = await db.ROs.FirstAsync(r => r.Id == ro.Id);
        roTracked.Status = ROStatus.HasRO;
        roTracked.Technician = "ktv-01";
        await db.SaveChangesAsync();

        // 4. Tiến hành DV (ExecutingServiceDL): trừ tồn 40 -> 37 & RO chuyển sang InGarage!
        var execRes = await soSvc.ExecutingServiceAsync(new SerInvStockOutRequestDto
        {
            Ser_Inv_StockOut = new SerInvStockOutHeaderDto { StockOutID = so.Id }
        }, "wh");
        Assert.True(execRes.Ok, execRes.Message);
        Assert.Equal(initialOnHand - 3, (await db.Parts.FirstAsync(p => p.Id == oil.Id)).OnHand);
        Assert.Equal(ROStatus.InGarage, (await db.ROs.FirstAsync(r => r.Id == ro.Id)).Status);

        // 5. Kết thúc DV (FinishServiceDL): KHÔNG trừ tồn lần 2 (idempotent!) -> vẫn còn 37!
        var finRes = await soSvc.FinishAsync(new SerInvStockOutRequestDto
        {
            Ser_Inv_StockOut = new SerInvStockOutHeaderDto { StockOutID = so.Id }
        }, serviceMode: true, "wh");
        Assert.True(finRes.Ok, finRes.Message);
        Assert.Equal(initialOnHand - 3, (await db.Parts.FirstAsync(p => p.Id == oil.Id)).OnHand);
        Assert.Equal("FNS", (await db.SerStockOutOrders.FirstAsync(x => x.Id == order.Id)).Status);

        // 6. Hoàn tác DV (RevertServiceDL): hoàn tồn kho 37 -> 40!
        var revRes = await soSvc.RevertServiceAsync(new SerInvStockOutRequestDto
        {
            Ser_Inv_StockOut = new SerInvStockOutHeaderDto { StockOutID = so.Id }
        }, "wh");
        Assert.True(revRes.Ok, revRes.Message);
        Assert.Equal(initialOnHand, (await db.Parts.FirstAsync(p => p.Id == oil.Id)).OnHand);
        Assert.Equal("1", (await db.SerInvStockOuts.FirstAsync(x => x.Id == so.Id)).Status);

        // 7. Kết thúc lại -> trừ 40 -> 37, sau đó Hủy phiếu (RejectDL) bắt buộc Note -> hoàn tồn 37 -> 40!
        Assert.True((await soSvc.FinishAsync(new SerInvStockOutRequestDto { Ser_Inv_StockOut = new SerInvStockOutHeaderDto { StockOutID = so.Id } }, serviceMode: true, "wh")).Ok);
        Assert.Equal(initialOnHand - 3, (await db.Parts.FirstAsync(p => p.Id == oil.Id)).OnHand);

        var rejNoNote = await soSvc.RejectAsync(so.Id, "", "wh");
        Assert.False(rejNoNote.Ok);
        Assert.Equal("ErridNCarService.SerInvStockOut_RejectDL_InvalideNoteNullOrEmpty", rejNoNote.ErrorCode);

        var rejOk = await soSvc.RejectAsync(so.Id, "Xuất nhầm mã dầu", "wh");
        Assert.True(rejOk.Ok, rejOk.Message);
        Assert.Equal(initialOnHand, (await db.Parts.FirstAsync(p => p.Id == oil.Id)).OnHand);
        Assert.Equal("5", (await db.SerInvStockOuts.FirstAsync(x => x.Id == so.Id)).Status);
    }

    [Fact]
    public async Task Seeder_MigrateSqliteAsync_IdempotentTrenDbCu()
    {
        var cn = new SqliteConnection("DataSource=:memory:");
        cn.Open();
        using var _ = cn;
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(cn).Options;
        var db = new AppDbContext(opts, new TenantContext());

        // Chạy SeedAsync 2 lần liên tiếp trên cùng 1 DB để xác minh MigrateSqliteAsync idempotent (bẫy #28)
        await Seeder.SeedAsync(db);
        await Seeder.SeedAsync(db);

        Assert.True(await db.SerMstPartGroups.CountAsync() >= 4);
        Assert.True(await db.SerMstPartTypes.CountAsync() >= 3);
        Assert.True(await db.Parts.CountAsync() >= 5);
    }
}
