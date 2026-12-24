using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Models;

namespace MiniService.Data;

public static class Seeder
{
    private static readonly Regex SafeIdent = new(@"^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        await VinaCore.Data.VinaEfSchemaHealer.EnsureSchemaAsync(db);
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);
        await EnsurePaymentUniqueAsync(db);

        if (!await db.Orgs.AnyAsync(o => o.Id == TenantContext.DefaultOrgId))
        {
            db.Orgs.Add(new Org { Id = TenantContext.DefaultOrgId, Name = "Demo Service", ApiKey = TenantContext.DefaultApiKey });
            await db.SaveChangesAsync();
        }
        if (!await db.Customers.AnyAsync())
        {
            var c1 = new Customer
            {
                Code = "KH0001", Name = "Nguyễn Văn An", Phone = "0901111111", Mobile = "0901111111",
                Email = "an@gmail.com", Address = "12 Láng Hạ, Đống Đa, Hà Nội", DealerCode = "VNN054",
                Sex = "1", ProvinceCode = "01", ProvinceName = "Hà Nội", DistrictCode = "006", DistrictName = "Đống Đa",
                IDCardNo = "001090001234", CusPersonType = "1", IsContact = "1", IsActive = "1", CreatedBy = "seed",
                Cars =
                [
                    new Car
                    {
                        Plate = "30A-123.45", Model = "Hyundai Accent 2022", ModelID = "ACCENT22", ModelCode = "ACC22",
                        TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai", Year = 2022, Vin = "RLHXXAC001",
                        EngineNo = "G4LC123456", Color = "WHT", CurrentKm = 25400, DealerCode = "VNN054",
                        FlagPlateNo = "1", IsActive = "1", CreatedBy = "seed"
                    }
                ]
            };
            var c2 = new Customer
            {
                Code = "KH0002", Name = "Trần Thị Bình", Phone = "0902222222", Mobile = "0902222222",
                Address = "45 Nguyễn Huệ, Quận 1, TP.HCM", DealerCode = "VNN054",
                Sex = "0", ProvinceCode = "79", ProvinceName = "TP. Hồ Chí Minh", DistrictCode = "760", DistrictName = "Quận 1",
                IDCardNo = "079192005678", CusPersonType = "1", IsContact = "1", IsActive = "1", CreatedBy = "seed",
                Cars =
                [
                    new Car
                    {
                        Plate = "51G-678.90", Model = "Hyundai Tucson 2023", ModelID = "TUCSON23", ModelCode = "TUC23",
                        TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai", Year = 2023, Vin = "RLHXXTC002",
                        EngineNo = "G4NA789012", Color = "BLK", CurrentKm = 15200, DealerCode = "VNN054",
                        FlagPlateNo = "1", IsActive = "1", CreatedBy = "seed"
                    }
                ]
            };
            db.Customers.AddRange(c1, c2);
            await db.SaveChangesAsync();

            // 1 RO đang sửa để demo
            var car = await db.Cars.FirstAsync();
            var ro = new RepairOrder
            {
                Code = "ROSEED-001", DealerCode = "VNN054", CarId = car.Id, CustomerId = car.CustomerId,
                Status = ROStatus.InGarage, Odometer = 25400,
                IntakeNote = "Bảo dưỡng 20.000km + thay dầu", CustomerRequest = "Bảo dưỡng định kỳ 20.000km, kiểm tra phanh",
                ServiceAdvisor = "CVDV Nam", Technician = "Thợ Hùng", CreatedBy = "seed",
                IntakeAt = DateTime.Now.AddHours(-3), ExpectedDelivery = DateTime.Now.AddHours(4),
                CusName = c1.Name, CusAddress = c1.Address, CusMobile = c1.Mobile,
                PlateNo = car.Plate, FrameNo = car.Vin, EngineNo = car.EngineNo,
                ColorCode = car.Color, TradeMarkCode = car.TradeMarkCode, TradeMarkName = car.TradeMarkName,
                ModelID = car.ModelID, ModelCode = car.ModelCode, ModelName = car.Model,
                LevelOfInspection = "L2", StartDate = DateTime.Now.AddHours(-2), TotalActHours = 1.5m,
                Lines =
                [
                    new RepairLine
                    {
                        Type = LineType.Labor, ItemCode = "BD20K", Name = "Công bảo dưỡng cấp 20.000km",
                        Quantity = 1, UnitPrice = 500000, Factor = 1, VAT = 10, StdManHour = 1.5m, ActManHour = 1.5m,
                        ROType = "BDD", ExpenseType = "ROREPAIR", Status = "0"
                    },
                    new RepairLine
                    {
                        Type = LineType.Part, ItemCode = "PT001", Name = "Dầu động cơ Hyundai 5W-30 (4L)", Unit = "bình",
                        Quantity = 1, Need = 1, UnitPrice = 650000, Factor = 1, VAT = 10, ExpenseType = "ROREPAIR"
                    },
                    new RepairLine
                    {
                        Type = LineType.Part, ItemCode = "PT002", Name = "Lọc dầu", Unit = "cái",
                        Quantity = 1, Need = 1, UnitPrice = 180000, Factor = 1, VAT = 10, ExpenseType = "ROREPAIR"
                    },
                ]
            };
            db.ROs.Add(ro);
            await db.SaveChangesAsync();
        }
        // Danh mục Nhóm phụ tùng & Loại hàng (Ser_MST_PartGroup / Ser_MST_PartType)
        if (!await db.SerMstPartGroups.AnyAsync())
        {
            db.SerMstPartGroups.AddRange(
                new SerMstPartGroup { PartGroupID = "PG01", DealerCode = "VNN054", GroupCode = "PT_CHINHHANG", GroupName = "Phụ tùng chính hãng", IsActive = "1", CreatedBy = "seed" },
                new SerMstPartGroup { PartGroupID = "PG02", DealerCode = "VNN054", GroupCode = "DAU_NHOT", GroupName = "Dầu nhớt & Hóa chất", IsActive = "1", CreatedBy = "seed" },
                new SerMstPartGroup { PartGroupID = "PG03", DealerCode = "VNN054", GroupCode = "PHU_KIEN", GroupName = "Phụ kiện & Đồ chơi", IsActive = "1", CreatedBy = "seed" },
                new SerMstPartGroup { PartGroupID = "PG04", DealerCode = "VNN054", GroupCode = "VAT_TU_SON", GroupName = "Vật tư sơn & Đồng sơn", IsActive = "1", CreatedBy = "seed" });
            await db.SaveChangesAsync();
        }
        if (!await db.SerMstPartTypes.AnyAsync())
        {
            db.SerMstPartTypes.AddRange(
                new SerMstPartType { PartTypeID = "PT01", DealerCode = "VNN054", TypeName = "Phụ tùng bảo dưỡng", IsActive = "1", CreatedBy = "seed" },
                new SerMstPartType { PartTypeID = "PT02", DealerCode = "VNN054", TypeName = "Phụ tùng sửa chữa chung", IsActive = "1", CreatedBy = "seed" },
                new SerMstPartType { PartTypeID = "PT03", DealerCode = "VNN054", TypeName = "Phụ kiện chính hãng", IsActive = "1", CreatedBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Tồn kho phụ tùng (đủ cột chuẩn Ser_MST_Part)
        if (!await db.Parts.AnyAsync())
        {
            db.Parts.AddRange(
                new Part
                {
                    Code = "PT001", Name = "Dầu động cơ Hyundai 5W-30 (4L)", EngName = "Hyundai Engine Oil 5W-30 4L",
                    Unit = "bình", Price = 650000, Cost = 480000, VAT = 10, OnHand = 40, Quantity = 40, InStockQuantity = 40,
                    InventoryQuantity = 40, CouldUseQuantity = 40, MinStock = 10, MinQuantity = 10,
                    DealerCode = "VNN054", PartGroupID = "PG02", PartGroupName = "Dầu nhớt & Hóa chất", GroupName = "Dầu nhớt & Hóa chất",
                    PartTypeID = "PT01", PartTypeName = "Phụ tùng bảo dưỡng", TypeName = "Phụ tùng bảo dưỡng",
                    Location = "K1-A01", LocationId = "LOC01", LocationCode = "K1-A01", BalanceLocationId = "LOC01", BalanceLocationCode = "K1-A01",
                    Model = "Accent/Tucson/SantaFe", FreqUsed = "1", FlagInTST = "0", IsActive = "1", CreatedBy = "seed"
                },
                new Part
                {
                    Code = "PT002", Name = "Lọc dầu động cơ", EngName = "Oil Filter Genuine",
                    Unit = "cái", Price = 180000, Cost = 120000, VAT = 10, OnHand = 60, Quantity = 60, InStockQuantity = 60,
                    InventoryQuantity = 60, CouldUseQuantity = 60, MinStock = 15, MinQuantity = 15,
                    DealerCode = "VNN054", PartGroupID = "PG01", PartGroupName = "Phụ tùng chính hãng", GroupName = "Phụ tùng chính hãng",
                    PartTypeID = "PT01", PartTypeName = "Phụ tùng bảo dưỡng", TypeName = "Phụ tùng bảo dưỡng",
                    Location = "K1-A02", LocationId = "LOC02", LocationCode = "K1-A02", BalanceLocationId = "LOC02", BalanceLocationCode = "K1-A02",
                    Model = "Accent/Elantra", FreqUsed = "1", FlagInTST = "1", TSTPartCode = "26300-35505", TSTPrice = 180000, IsActive = "1", CreatedBy = "seed"
                },
                new Part
                {
                    Code = "PT003", Name = "Lọc gió động cơ", EngName = "Air Filter",
                    Unit = "cái", Price = 220000, Cost = 150000, VAT = 10, OnHand = 8, Quantity = 8, InStockQuantity = 8,
                    InventoryQuantity = 8, CouldUseQuantity = 8, MinStock = 10, MinQuantity = 10,
                    DealerCode = "VNN054", PartGroupID = "PG01", PartGroupName = "Phụ tùng chính hãng", GroupName = "Phụ tùng chính hãng",
                    PartTypeID = "PT01", PartTypeName = "Phụ tùng bảo dưỡng", TypeName = "Phụ tùng bảo dưỡng",
                    Location = "K1-B01", LocationId = "LOC03", LocationCode = "K1-B01", BalanceLocationId = "LOC03", BalanceLocationCode = "K1-B01",
                    Model = "Accent", FreqUsed = "1", FlagInTST = "0", IsActive = "1", CreatedBy = "seed"
                },
                new Part
                {
                    Code = "PT004", Name = "Má phanh trước", EngName = "Front Brake Pad Set",
                    Unit = "bộ", Price = 850000, Cost = 620000, VAT = 8, OnHand = 12, Quantity = 12, InStockQuantity = 12,
                    InventoryQuantity = 12, CouldUseQuantity = 12, MinStock = 6, MinQuantity = 6,
                    DealerCode = "VNN054", PartGroupID = "PG01", PartGroupName = "Phụ tùng chính hãng", GroupName = "Phụ tùng chính hãng",
                    PartTypeID = "PT02", PartTypeName = "Phụ tùng sửa chữa chung", TypeName = "Phụ tùng sửa chữa chung",
                    Location = "K2-A01", LocationId = "LOC04", LocationCode = "K2-A01", BalanceLocationId = "LOC04", BalanceLocationCode = "K2-A01",
                    Model = "Tucson/SantaFe", FreqUsed = "0", FlagInTST = "1", TSTPartCode = "58101-D3A11", TSTPrice = 850000, IsActive = "1", CreatedBy = "seed"
                },
                new Part
                {
                    Code = "PT005", Name = "Bugi Iridium", EngName = "Spark Plug Iridium",
                    Unit = "cái", Price = 120000, Cost = 80000, VAT = 10, OnHand = 3, Quantity = 3, InStockQuantity = 3,
                    InventoryQuantity = 3, CouldUseQuantity = 3, MinStock = 20, MinQuantity = 20,
                    DealerCode = "VNN054", PartGroupID = "PG01", PartGroupName = "Phụ tùng chính hãng", GroupName = "Phụ tùng chính hãng",
                    PartTypeID = "PT01", PartTypeName = "Phụ tùng bảo dưỡng", TypeName = "Phụ tùng bảo dưỡng",
                    Location = "K1-C01", LocationId = "LOC05", LocationCode = "K1-C01", BalanceLocationId = "LOC05", BalanceLocationCode = "K1-C01",
                    Model = "All", FreqUsed = "1", FlagInTST = "0", IsActive = "1", CreatedBy = "seed"
                });
            await db.SaveChangesAsync();
        }
        // Wave 3: Danh mục Hãng bảo hiểm (Ser_Insurance)
        if (!await db.SerInsurances.AnyAsync())
        {
            db.SerInsurances.AddRange(
                new SerInsurance
                {
                    InsNo = "BAOVIET", DealerCode = "VNN054", InsVieName = "Tổng Công ty Bảo hiểm Bảo Việt",
                    InsEngName = "Bao Viet Insurance", Address = "7 Lý Thường Kiệt, Hoàn Kiếm, Hà Nội",
                    TelePhone = "1900558899", Email = "contact@baoviet.com.vn", TaxCode = "0101500001",
                    IsActive = "1", Description = "Hãng bảo hiểm liên kết chính hãng", CreatedBy = "seed"
                },
                new SerInsurance
                {
                    InsNo = "PVI", DealerCode = "VNN054", InsVieName = "Tổng Công ty Bảo hiểm PVI",
                    InsEngName = "PVI Insurance", Address = "1 Phạm Văn Bạch, Cầu Giấy, Hà Nội",
                    TelePhone = "1900545458", Email = "cskh@pvi.com.vn", TaxCode = "0105390002",
                    IsActive = "1", Description = "Bảo hiểm vật chất xe cơ giới PVI", CreatedBy = "seed"
                },
                new SerInsurance
                {
                    InsNo = "PTI", DealerCode = "VNN054", InsVieName = "Tổng Công ty Cổ phần Bảo hiểm Bưu điện",
                    InsEngName = "PTI Insurance", Address = "95 Trần Thái Tông, Cầu Giấy, Hà Nội",
                    TelePhone = "1900545475", Email = "hotro@pti.com.vn", TaxCode = "0100774631",
                    IsActive = "1", Description = "Bảo hiểm PTI liên kết sửa chữa", CreatedBy = "seed"
                });
            await db.SaveChangesAsync();
        }
        // Wave 3: Danh mục Nhà cung cấp phụ tùng (Ser_Mst_Supplier)
        if (!await db.SerMstSuppliers.AnyAsync())
        {
            db.SerMstSuppliers.AddRange(
                new SerMstSupplier { SupplierID = "SUP01", SupplierCode = "HTV", SupplierName = "Hyundai Thành Công Việt Nam (HTV)", DealerCode = "VNN054", Address = "KCN Gián Khẩu, Ninh Bình", Phone = "1900561212", IsActive = "1", CreatedBy = "seed" },
                new SerMstSupplier { SupplierID = "SUP02", SupplierCode = "TST", SupplierName = "Kho Phụ tùng Chính hãng TST", DealerCode = "VNN054", Address = "KCN Phố Nối A, Hưng Yên", Phone = "02439998888", IsActive = "1", CreatedBy = "seed" },
                new SerMstSupplier { SupplierID = "SUP03", SupplierCode = "NCC_NGOAI", SupplierName = "Nhà cung cấp Vật tư Phụ ngoài", DealerCode = "VNN054", Address = "Hà Nội", Phone = "02437776666", IsActive = "1", CreatedBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 3: Danh mục Loại Báo cáo bảo hành (Ser_MST_ROWarrantyType)
        if (!await db.SerMstROWarrantyTypes.AnyAsync())
        {
            db.SerMstROWarrantyTypes.AddRange(
                new SerMstROWarrantyType { ROWTID = "1", ROWTypeCode = "XM", ROWTypeName = "Bảo hành xe mới chưa bán", ROWTypeDtlCode = "A", ROWTypeDtlName = "Báo cáo bảo hành AVN", FlagActive = "1" },
                new SerMstROWarrantyType { ROWTID = "2", ROWTypeCode = "XM", ROWTypeName = "Bảo hành xe mới chưa bán", ROWTypeDtlCode = "B", ROWTypeDtlName = "Báo cáo bảo hành bình ắc quy", FlagActive = "1" },
                new SerMstROWarrantyType { ROWTID = "3", ROWTypeCode = "XM", ROWTypeName = "Bảo hành xe mới chưa bán", ROWTypeDtlCode = "P", ROWTypeDtlName = "Báo cáo bảo hành sơn", FlagActive = "1" },
                new SerMstROWarrantyType { ROWTID = "4", ROWTypeCode = "XM", ROWTypeName = "Bảo hành xe mới chưa bán", ROWTypeDtlCode = "W", ROWTypeDtlName = "Báo cáo bảo hành thông thường", FlagActive = "1" },
                new SerMstROWarrantyType { ROWTID = "5", ROWTypeCode = "SB", ROWTypeName = "Bảo hành xe sau bán", ROWTypeDtlCode = "A", ROWTypeDtlName = "Báo cáo bảo hành AVN", FlagActive = "1" },
                new SerMstROWarrantyType { ROWTID = "6", ROWTypeCode = "SB", ROWTypeName = "Bảo hành xe sau bán", ROWTypeDtlCode = "B", ROWTypeDtlName = "Báo cáo bảo hành bình ắc quy", FlagActive = "1" },
                new SerMstROWarrantyType { ROWTID = "7", ROWTypeCode = "SB", ROWTypeName = "Bảo hành xe sau bán", ROWTypeDtlCode = "P", ROWTypeDtlName = "Báo cáo bảo hành sơn", FlagActive = "1" },
                new SerMstROWarrantyType { ROWTID = "8", ROWTypeCode = "SB", ROWTypeName = "Bảo hành xe sau bán", ROWTypeDtlCode = "W", ROWTypeDtlName = "Báo cáo bảo hành thông thường", FlagActive = "1" },
                new SerMstROWarrantyType { ROWTID = "9", ROWTypeCode = "PT", ROWTypeName = "Bảo hành phụ tùng", ROWTypeDtlCode = "S", ROWTypeDtlName = "Bảo hành phụ tùng", FlagActive = "1" },
                new SerMstROWarrantyType { ROWTID = "10", ROWTypeCode = "BT", ROWTypeName = "Báo cáo bản tin, chiến dịch", ROWTypeDtlCode = "C", ROWTypeDtlName = "Bản tin kỹ thuật / Chiến dịch", FlagActive = "1" },
                new SerMstROWarrantyType { ROWTID = "11", ROWTypeCode = "TC", ROWTypeName = "Bảo hành thiện chí", ROWTypeDtlCode = "R", ROWTypeDtlName = "Bảo hành thiện chí", FlagActive = "1" });
            await db.SaveChangesAsync();
        }
        // Wave 3: Danh mục Mã lỗi Phàn nàn / Chẩn đoán (Ser_MST_ROComplaintDiagnosticError)
        if (!await db.SerMstROComplaintDiagnosticErrors.AnyAsync())
        {
            db.SerMstROComplaintDiagnosticErrors.AddRange(
                new SerMstROComplaintDiagnosticError { ErrorCode = "PN01", ErrorName = "Động cơ rung giật / khó nổ", ErrorTypeCode = "PN", FlagActive = "1" },
                new SerMstROComplaintDiagnosticError { ErrorCode = "PN02", ErrorName = "Hệ thống điều hòa không mát", ErrorTypeCode = "PN", FlagActive = "1" },
                new SerMstROComplaintDiagnosticError { ErrorCode = "PN03", ErrorName = "Tiếng ồn bất thường gầm / phanh", ErrorTypeCode = "PN", FlagActive = "1" },
                new SerMstROComplaintDiagnosticError { ErrorCode = "CD01", ErrorName = "Lỗi cảm biến / lọc dầu tắc", ErrorTypeCode = "CD", FlagActive = "1" },
                new SerMstROComplaintDiagnosticError { ErrorCode = "CD02", ErrorName = "Rò rỉ van / hở gioăng làm kín", ErrorTypeCode = "CD", FlagActive = "1" },
                new SerMstROComplaintDiagnosticError { ErrorCode = "CD03", ErrorName = "Hỏng má phanh / mòn cơ khí bất thường", ErrorTypeCode = "CD", FlagActive = "1" });
            await db.SaveChangesAsync();
        }
        // Wave 3: Danh mục Công việc bảo hành (Ser_MST_Service)
        if (!await db.SerMstServiceTypes.AnyAsync())
        {
            db.SerMstServiceTypes.AddRange(
                new SerMstServiceType { TypeID = "BDD", DealerCode = "VNN054", TypeName = "Bảo dưỡng định kỳ", CreatedBy = "seed" },
                new SerMstServiceType { TypeID = "SCC", DealerCode = "VNN054", TypeName = "Sửa chữa chung", CreatedBy = "seed" },
                new SerMstServiceType { TypeID = "SCD", DealerCode = "VNN054", TypeName = "Sửa chữa đồng sơn", CreatedBy = "seed" },
                new SerMstServiceType { TypeID = "PDI", DealerCode = "VNN054", TypeName = "Kiểm tra trước giao xe (PDI)", CreatedBy = "seed" });
            await db.SaveChangesAsync();
        }
        if (!await db.SerMstServices.AnyAsync())
        {
            db.SerMstServices.AddRange(
                new SerMstService { SerId = "SV01", TypeID = "SCC", SerTypeID = "SCC", DealerCode = "HTC", SerCode = "SCBH01", SerName = "Kiểm tra & thay thế phụ tùng bảo hành", StdManHour = 1.5m, Cost = 350000, Price = 550000, VAT = 10, ROType = "SCC", Factor = 1, Model = "All", FlagWarranty = "1", FlagActive = "1", IsActive = "1", CreatedBy = "seed" },
                new SerMstService { SerId = "SV02", TypeID = "SCC", SerTypeID = "SCC", DealerCode = "VNN054", SerCode = "CVPSN01", SerName = "Công kiểm tra phát sinh ngoài bảo hành", StdManHour = 0.5m, Cost = 120000, Price = 200000, VAT = 10, ROType = "SCC", Factor = 1, Model = "All", FlagWarranty = "1", FlagActive = "1", IsActive = "1", CreatedBy = "seed" },
                new SerMstService { SerId = "SV03", TypeID = "BDD", SerTypeID = "BDD", DealerCode = "HTC", SerCode = "BD20K", SerName = "Công bảo dưỡng cấp 20.000km", StdManHour = 1.5m, Cost = 300000, Price = 500000, VAT = 10, ROType = "BDD", Factor = 1, Model = "Accent/Tucson", FlagWarranty = "0", FlagActive = "1", IsActive = "1", CreatedBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 4: Danh mục Phân loại Khiếu nại & Loại Ảnh Khiếu nại
        if (!await db.MstOrderComplainTypes.AnyAsync())
        {
            db.MstOrderComplainTypes.AddRange(
                new MstOrderComplainType { OrderComplainType = "THIEU", OrderComplainTypeName = "Giao thiếu số lượng", FlagActive = "1", LogLUBy = "seed" },
                new MstOrderComplainType { OrderComplainType = "HONG", OrderComplainTypeName = "Hư hỏng / móp méo khi vận chuyển", FlagActive = "1", LogLUBy = "seed" },
                new MstOrderComplainType { OrderComplainType = "SAIMA", OrderComplainTypeName = "Giao sai mã phụ tùng", FlagActive = "1", LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        if (!await db.MstOrderComplainImageTypes.AnyAsync())
        {
            db.MstOrderComplainImageTypes.AddRange(
                new MstOrderComplainImageType { OrderComplainImageType = "IMG_BOX", OrderComplainImageName = "Ảnh bao bì / kiện hàng", FlagActive = "1", LogLUBy = "seed" },
                new MstOrderComplainImageType { OrderComplainImageType = "IMG_PART", OrderComplainImageName = "Ảnh chi tiết phụ tùng lỗi", FlagActive = "1", LogLUBy = "seed" },
                new MstOrderComplainImageType { OrderComplainImageType = "IMG_BILL", OrderComplainImageName = "Ảnh phiếu giao hàng", FlagActive = "1", LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 4: Danh mục Loại Cuộc Hẹn & Khoang Sửa Chữa
        if (!await db.MstSerAppTypes.AnyAsync())
        {
            db.MstSerAppTypes.AddRange(
                new MstSerAppType { AppTypeCode = "BDD", AppTypeName = "Bảo dưỡng định kỳ" },
                new MstSerAppType { AppTypeCode = "SCC", AppTypeName = "Sửa chữa chung" },
                new MstSerAppType { AppTypeCode = "SCD", AppTypeName = "Sửa chữa đồng sơn" },
                new MstSerAppType { AppTypeCode = "BH", AppTypeName = "Kiểm tra bảo hành" });
            await db.SaveChangesAsync();
        }
        if (!await db.SerCavities.AnyAsync())
        {
            db.SerCavities.AddRange(
                new SerCavity { CavityNo = "K01", CavityName = "Khoang Bảo dưỡng nhanh 01", CavityType = "BDD", NewCavityType = "Bảo dưỡng định kỳ", DealerCode = "VNN054", Status = "1", IsActive = "1", StartUseDate = new DateTime(2025, 1, 1), CreatedDate = DateTime.Now, CreatedBy = "seed" },
                new SerCavity { CavityNo = "K02", CavityName = "Khoang Sửa chữa chung 02", CavityType = "SCC", NewCavityType = "Sửa chữa chung", DealerCode = "VNN054", Status = "1", IsActive = "1", StartUseDate = new DateTime(2025, 1, 1), CreatedDate = DateTime.Now, CreatedBy = "seed" },
                new SerCavity { CavityNo = "K03", CavityName = "Khoang Đồng sơn 03", CavityType = "SCD", NewCavityType = "Đồng sơn", DealerCode = "VNN054", Status = "1", IsActive = "1", StartUseDate = new DateTime(2025, 1, 1), CreatedDate = DateTime.Now, CreatedBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 4: Demo Phiếu nhập kho (Ser_Inv_StockIn)
        if (!await db.SerInvStockIns.AnyAsync())
        {
            var pt1 = await db.Parts.OrderBy(p => p.Id).FirstOrDefaultAsync();
            if (pt1 != null)
            {
                db.SerInvStockIns.Add(new SerInvStockIn
                {
                    StockInNo = "PN-VNN054-261205-001", StockInType = "1", StockInDate = DateTime.Now.Date,
                    DealerCode = "VNN054", SupplierID = "SUP02", SupplierName = "Kho Phụ tùng Chính hãng TST",
                    StaffID = "NVK01", UserCode = "nvk01", UserName = "Nguyễn Văn Kho", BillNo = "HD00123",
                    Status = SerInvStockInStatusCode.Pending, Description = "Nhập bổ sung dầu động cơ",
                    CreatedBy = "seed",
                    Details =
                    [
                        new SerInvStockInDetail
                        {
                            StockInNO = "PN-VNN054-261205-001", DealerCode = "VNN054",
                            PartID = pt1.Id, PartCode = pt1.Code, VieName = pt1.Name, Unit = pt1.Unit,
                            Quantity = 5, Price = pt1.Cost > 0 ? pt1.Cost : 480000, VAT = pt1.VAT,
                            InStock = pt1.Quantity, BeforeTax = 5 * (pt1.Cost > 0 ? pt1.Cost : 480000),
                            AfterTax = 5 * (pt1.Cost > 0 ? pt1.Cost : 480000) * (1 + pt1.VAT / 100m),
                            PlanLocationID = "LOC01", PlanLocationCode = "K1-A01", PlanLocationName = "Kệ 1 - A01",
                            ActualLocationID = "LOC01"
                        }
                    ]
                });
                await db.SaveChangesAsync();
            }
        }
        // Wave 4: Demo Khiếu nại đơn hàng (Ser_OrderComplain)
        if (!await db.SerOrderComplains.AnyAsync())
        {
            db.SerOrderComplains.Add(new SerOrderComplain
            {
                OrderComplainNo = "KN-VNN054-261205-001", DealerCode = "VNN054", DealerName = "Demo Service VNN054",
                OrderComplainType = "THIEU", OrderComplainTypeName = "Giao thiếu số lượng",
                PartCode = "PT002", VieName = "Lọc dầu động cơ", Quantity = 2, VINCode = "RLHXXAC001",
                Description = "Kiện hàng giao thiếu 2 lọc dầu so với phiếu xuất kho", RequestOrderNo = "YCGH-001",
                TransportUnit = "Vận tải Trường Hải", DeliveryBy = "Lê Văn Giao", DeliveryLocation = "12 Láng Hạ, Hà Nội",
                ReceiveBy = "Nguyễn Văn Kho", DMSOrderComplainStatus = SerOrderComplainDmsStatusCode.Pending, CreateBy = "seed",
                AttachFiles =
                [
                    new SerOrderComplainAttachFile
                    {
                        OrderComplainNo = "KN-VNN054-261205-001", OrderComplainImageType = "IMG_BOX",
                        OrderComplainImageName = "Ảnh bao bì / kiện hàng", ImageName = "kien_hang_01.jpg",
                        ImagePath = "/uploads/ordercomplain/kien_hang_01.jpg"
                    }
                ]
            });
            await db.SaveChangesAsync();
        }
        // Wave 4: Demo Cuộc hẹn dịch vụ (Ser_App)
        if (!await db.SerApps.AnyAsync())
        {
            var cus = await db.Customers.OrderBy(c => c.Id).FirstOrDefaultAsync();
            var car = await db.Cars.OrderBy(c => c.Id).FirstOrDefaultAsync();
            var cav = await db.SerCavities.OrderBy(c => c.Id).FirstOrDefaultAsync();
            if (cus != null && car != null && cav != null)
            {
                var dtFrom = DateTime.Now.Date.AddDays(1);
                db.SerApps.Add(new SerApp
                {
                    AppNo = "HEN-VNN054-261205-001", DealerCode = "VNN054",
                    CusID = cus.Id, CusName = cus.Name, CusTel = cus.Phone, CusMobile = cus.Mobile, CusAddress = cus.Address,
                    CarID = car.Id, PlateNo = car.Plate, FrameNo = car.Vin, EngineNo = car.EngineNo,
                    TradeMarkCode = car.TradeMarkCode, TradeMarkName = car.TradeMarkName, ModelID = car.ModelID, ModelName = car.Model,
                    TrademarkNameModel = $"{car.TradeMarkName} - {car.Model}",
                    CavityID = cav.Id.ToString(), CavityName = cav.CavityName, sc_CavityNo = cav.CavityNo, sc_CavityName = cav.CavityName,
                    AppTypeCode = "BDD", AppDateTimeFrom = dtFrom, AppTimeFrom = "09:00:00",
                    AppDateTime = dtFrom, AppTime = "11:00:00", AppStatus = SerAppStatusCode.Pending,
                    CusRequest = "Bảo dưỡng định kỳ 30.000km + kiểm tra phanh", CVDVCode = "CVDV01", EngineerName = "CVDV Nam",
                    Creator = "seed", UserName = "seed", Source = "DMS",
                    ServiceItems = [new SerAppServiceItem { SerID = "SV03", SerCode = "BD20K", SerName = "Công bảo dưỡng cấp 20.000km", StdManHour = 1.5m }]
                });
                await db.SaveChangesAsync();
            }
        }
        // Wave 4: Demo Thư viện kỹ thuật (Ser_Technical_Library)
        if (!await db.SerTechnicalLibraries.AnyAsync())
        {
            db.SerTechnicalLibraries.AddRange(
                new SerTechnicalLibrary
                {
                    TechnicalLibraryCode = "TL-VNN054-261205-001", DealerCode = "VNN054", DealerName = "Demo Service VNN054",
                    PlateNo = "30A-123.45", Model = "Accent 2022", Engine = "G4LC 1.4L", Gear = "AT 6 cấp", Version = "2022",
                    ReRepairType = "Động cơ", ReRepairRemark = "Đã vệ sinh kim phun lần trước",
                    ReRepairFeedback = "Xe rung nhẹ ở chế độ không tải khi bật điều hòa",
                    ReRepairReason = "Bẩn bướm ga và bugi đánh lửa kém",
                    ReRepairSolution = "Vệ sinh cổ hút bướm ga, thay bộ bugi Iridium mới",
                    ExclusionTest = "Đã loại trừ lỗi áp suất nhiên liệu", Type = SerTechnicalLibraryTypeCode.ReRepair,
                    IsActive = "1", ApprovedBy = "htc-admin", ApprovedDate = DateTime.Now, CreatedBy = "seed"
                });
            await db.SaveChangesAsync();
        }
        // Wave 4: Demo Chiến dịch Marketing (Ser_CampaignMarketing)
        if (!await db.SerCampaignMarketings.AnyAsync())
        {
            db.SerCampaignMarketings.Add(new SerCampaignMarketing
            {
                CamMarketingNo = "MK-261205-001", CamMarketingName = "Tri ân bảo dưỡng mùa đông 2026",
                CamMarketingDesc = "Giảm 15% dầu động cơ & lọc dầu cho xe Accent/Tucson",
                EffDateStart = DateTime.Now.Date, EffDateEnd = DateTime.Now.Date.AddMonths(2),
                WarrantyDateStart = DateTime.Now.Date.AddYears(-3), WarrantyDateEnd = DateTime.Now.Date,
                ConditionDealer = "VNN054", ConditionPlateNo = "30A,51G", ConditionVIN = "RLH",
                CamMarketingStatus = SerCamMarketingStatusCode.Pending, CreateBy = "seed",
                Parts = [new SerCampaignMarketingPart { CamMarketingNo = "MK-261205-001", PartCode = "PT001", PercentDiscount = 15, CamMarketingPartStatus = "P" }],
                Dealers = [new SerCampaignMarketingDealer { CamMarketingNo = "MK-261205-001", DealerCode = "VNN054", CamMarketingDealerStatus = "P" }],
                PlateNos = [new SerCampaignMarketingPlateNo { CamMarketingNo = "MK-261205-001", StartPlateNo = "30A", CamMarketingPlateNoStatus = "P" }],
                VINs = [new SerCampaignMarketingVIN { CamMarketingNo = "MK-261205-001", VIN = "RLH", CamMarketingVINStatus = "P" }]
            });
            await db.SaveChangesAsync();
        }
        // Wave 5: Demo Chiến dịch dịch vụ (Ser_Campaign)
        if (!await db.SerCampaigns.AnyAsync())
        {
            var car1 = await db.Cars.Include(c => c.Customer).OrderBy(c => c.Id).FirstOrDefaultAsync();
            var cam = new SerCampaign
            {
                CamNo = "CAM-2026-001", CamName = "Chiến dịch kiểm tra hệ thống phanh & dầu 2026",
                StartDate = DateTime.Now.Date, FinishedDate = DateTime.Now.Date.AddMonths(3),
                Note = "Mời khách hàng quay lại xưởng kiểm tra định kỳ", DealerCode = "VNN054",
                IsActive = "1", CreatedBy = "seed"
            };
            if (car1 != null)
            {
                cam.Contacts.Add(new SerCamContact
                {
                    CusID = car1.CustomerId, CarID = car1.Id,
                    CusName = car1.Customer?.Name, Tel = car1.Customer?.Phone, Mobile = car1.Customer?.Mobile,
                    Email = car1.Customer?.Email, Address = car1.Customer?.Address,
                    PlateNo = car1.Plate, TradeMarkCode = car1.TradeMarkCode, ModelName = car1.Model,
                    Status = "0", Remark = "Chờ liên hệ"
                });
            }
            db.SerCampaigns.Add(cam);
            await db.SaveChangesAsync();
        }
        // Wave 5: Demo Bản tin kỹ thuật (Btl_Bulletin)
        if (!await db.BtlBulletins.AnyAsync())
        {
            db.BtlBulletins.Add(new BtlBulletin
            {
                BulletinNo = "BTL-2026-001", BulletinNoHMC = "HMC-TSB-2601",
                DateExpired = DateTime.Now.Date.AddYears(1),
                FileNameAttachment = "TSB_2601_HuongDan.pdf",
                FileAttachmentBase64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("HTC Technical Service Bulletin TSB-2601")),
                IsActive = "1", Status = "P", Remark = "Bản tin kỹ thuật kiểm tra lọc dầu động cơ",
                UserCreate = "htc-admin", CreatedBy = "seed",
                SerCode = "SCBH01", SerName = "Kiểm tra & thay thế phụ tùng bảo hành",
                PartCode = "PT002", PartName = "Lọc dầu động cơ", VinNo = "RLHXXAC0000000001",
                Details =
                [
                    new BtlBulletinDtl
                    {
                        BulletinNo = "BTL-2026-001", BulletinNoHMC = "HMC-TSB-2601",
                        DateExpired = DateTime.Now.Date.AddYears(1),
                        SerCode = "SCBH01", SerName = "Kiểm tra & thay thế phụ tùng bảo hành",
                        PartCode = "PT002", PartName = "Lọc dầu động cơ"
                    }
                ],
                VINs =
                [
                    new BtlBulletinVIN { VinNo = "RLHXXAC0000000001", DealerCode = "VNN054", Status = "P" }
                ]
            });
            await db.SaveChangesAsync();
        }
        // Wave 5: Demo Xuất trả nhà cung cấp (Ser_SupplierPayment)
        if (!await db.SerSupplierPayments.AnyAsync())
        {
            var pt1 = await db.Parts.OrderBy(p => p.Id).FirstOrDefaultAsync();
            var stockIn = await db.SerInvStockIns.Include(s => s.Details).OrderBy(s => s.Id).FirstOrDefaultAsync();
            if (pt1 != null && stockIn != null)
            {
                db.SerSupplierPayments.Add(new SerSupplierPayment
                {
                    SupplierPaymentNo = "PTN-VNN054-261205-001", SupplierID = "SUP02",
                    SupplierName = "Kho Phụ tùng Chính hãng TST", Address = "KCN Phố Nối A, Hưng Yên",
                    DealerCode = "VNN054", CreateDTime = DateTime.Now.Date,
                    SupplierPaymentStatus = "P", Description = "Phiếu trả mẫu NCC TST",
                    PaymentType = "RETURN", OrderPartNo = stockIn.OrderPartNo, CreateBy = "seed",
                    Details =
                    [
                        new SerSupplierPaymentDtl
                        {
                            SupplierPaymentNo = "PTN-VNN054-261205-001", PartID = pt1.Id,
                            PartCode = pt1.Code, VieName = pt1.Name, Unit = pt1.Unit,
                            StockInID = stockIn.Id, StockInNo = stockIn.StockInNo,
                            QtyPay = 1, Price = pt1.Cost > 0 ? pt1.Cost : 480000, VAT = pt1.VAT,
                            PriceAfterVAT = (pt1.Cost > 0 ? pt1.Cost : 480000) * (1 + pt1.VAT / 100m),
                            QtyInventory = pt1.InStockQuantity, LocationID = "LOC01", LocationCode = "K1-A01",
                            LocationName = "Kệ 1 - A01", SupplierPaymentDtlStatus = "P"
                        }
                    ]
                });
                await db.SaveChangesAsync();
            }
        }
        // Wave 6: Demo Gia hạn bảo hành (Ser_MST_ROWarrantyRenewal) + cập nhật thông tin BH cho xe mẫu
        if (!await db.SerMstROWarrantyRenewals.AnyAsync())
        {
            var car1 = await db.Cars.OrderBy(c => c.Id).FirstOrDefaultAsync();
            if (car1 != null && !car1.WarrantyRegistrationDate.HasValue)
            {
                car1.WarrantyRegistrationDate = DateTime.Now.Date.AddYears(-1);
                car1.WarrantyExpiresDate = DateTime.Now.Date.AddYears(4);
                car1.CusConfirmedWarrantyDate = DateTime.Now.Date.AddYears(-1);
                car1.WarrantyKM = 100000;
                car1.BatteryNo = car1.BatteryNo ?? "BAT-AC-001";
                car1.SerialNo = car1.SerialNo ?? "AVN-AC-001";
            }
            db.SerMstROWarrantyRenewals.AddRange(
                new SerMstROWarrantyRenewal
                {
                    VIN = "RLHXXAC001", WrtReneCateCode = "EXT2Y",
                    WrtReneCateName = "Gia hạn bảo hành 2 năm / 40.000 km",
                    WrtReneDate = DateTime.Now.Date.AddMonths(-2),
                    Remark = "Gói gia hạn chính hãng Hyundai", DealerCode = "VNN054",
                    IsActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                },
                new SerMstROWarrantyRenewal
                {
                    VIN = "RLHXXTC002", WrtReneCateCode = "EXT1Y",
                    WrtReneCateName = "Gia hạn bảo hành 1 năm / 20.000 km",
                    WrtReneDate = DateTime.Now.Date.AddMonths(-1),
                    Remark = "Gia hạn khách hàng thân thiết", DealerCode = "VNN054",
                    IsActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }
        // Wave 6: Demo Khiếu nại iCIC (Claim_ByPlateNo)
        if (!await db.IcicClaimByPlateNos.AnyAsync())
        {
            db.IcicClaimByPlateNos.AddRange(
                new IcicClaimByPlateNo
                {
                    ClaimNo = "KN-2026-0001", PlateNo = "30A-123.45", FrameNo = "RLHXXAC001",
                    CreatDate = DateTime.Now.AddDays(-10), ReceiveDate = DateTime.Now.AddDays(-9),
                    DealerCode = "VNN054", CusRequest = "Kiểm tra tiếng ồn gầm trước bên phụ",
                    ProcessDetail = "Đã siết lại thanh cân bằng và bàn giao xe cho khách"
                });
            await db.SaveChangesAsync();
        }
        // Wave 6: Demo Yêu cầu PDI (Dlr_PDIRequest + Dlr_PDIRequestDtl)
        if (!await db.DlrPDIRequests.AnyAsync())
        {
            db.DlrPDIRequests.Add(new DlrPDIRequest
            {
                DealerCode = "VNN054", DlrPDIReqNo = "PDI-VNN054-261201",
                CreatedDate = DateTime.Now.AddDays(-2), ApprovedDate = DateTime.Now.AddDays(-1),
                Remark = "Yêu cầu PDI xe giao tháng 12", DlrPDIReqStatus = "A",
                CreatedBy = "seed", FlagAccessory = "1", VinTotal = 1, VinFTotal = 0,
                Details =
                [
                    new DlrPDIRequestDtl
                    {
                        DlrPDIReqNo = "PDI-VNN054-261201", VIN = "RLHXXPDI202600001",
                        CVModelCode = "ACCENT24", MCMModelName = "Hyundai Accent 1.5 AT",
                        CVSpecCode = "AC15AT", MCSSpecDescription = "Accent 1.5 AT Đặc biệt",
                        MCCColorNameVn = "Trắng", DCDDlvExpectedDate = DateTime.Now.AddDays(3),
                        DlrContractNo = "HD-2026-088", DDCFullName = "Lê Minh Hoàng",
                        DlrPDIReqDtlStatus = "A", CVSerialNo = "AVN-PDI-001", CVBatteryNo = "BAT-PDI-001"
                    }
                ]
            });
            await db.SaveChangesAsync();
        }
        // Wave 6: Demo Định mức vật tư BOM (Mst_BOM + Mst_BOMDtl)
        if (!await db.MstBOMs.AnyAsync())
        {
            db.MstBOMs.AddRange(
                new MstBOM
                {
                    BOMCode = "BOM-BD20K", BOMDesc = "Định mức bảo dưỡng cấp 20.000km",
                    Remark = "Áp dụng xe xăng 1.4-1.6L", FlagActive = "1",
                    LogLUDateTime = DateTime.Now, LogLUBy = "seed",
                    Details =
                    [
                        new MstBOMDtl { BOMCode = "BOM-BD20K", PartCode = "PT001", PartName = "Dầu động cơ Hyundai 5W-30 (4L)", Unit = "bình", QtyMin = 1, LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                        new MstBOMDtl { BOMCode = "BOM-BD20K", PartCode = "PT002", PartName = "Lọc dầu", Unit = "cái", QtyMin = 1, LogLUDateTime = DateTime.Now, LogLUBy = "seed" }
                    ]
                },
                new MstBOM
                {
                    BOMCode = "BOM-BD40K", BOMDesc = "Định mức bảo dưỡng cấp 40.000km",
                    Remark = "Bảo dưỡng cấp lớn", FlagActive = "1",
                    LogLUDateTime = DateTime.Now, LogLUBy = "seed",
                    Details =
                    [
                        new MstBOMDtl { BOMCode = "BOM-BD40K", PartCode = "PT001", PartName = "Dầu động cơ Hyundai 5W-30 (4L)", Unit = "bình", QtyMin = 1, LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                        new MstBOMDtl { BOMCode = "BOM-BD40K", PartCode = "PT003", PartName = "Lọc gió động cơ", Unit = "cái", QtyMin = 1, LogLUDateTime = DateTime.Now, LogLUBy = "seed" }
                    ]
                });
            await db.SaveChangesAsync();
        }
        // Wave 6: Demo Lịch làm việc (Mst_Calendar)
        if (!await db.MstCalendars.AnyAsync())
        {
            var yr = DateTime.Now.Year;
            var calRows = new List<MstCalendar>();
            for (var d = new DateTime(yr, 1, 1); d <= new DateTime(yr, 1, 14); d = d.AddDays(1))
            {
                calRows.Add(new MstCalendar
                {
                    CalendarType = "SERVICE", Date = d.ToString("yyyy-MM-dd"),
                    StatusValue = d.DayOfWeek == DayOfWeek.Sunday ? "0" : "1",
                    LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                });
            }
            db.MstCalendars.AddRange(calRows);
            await db.SaveChangesAsync();
        }
        // Wave 6: Demo Loại khoang sửa chữa (Mst_Compartment)
        if (!await db.MstCompartments.AnyAsync())
        {
            db.MstCompartments.AddRange(
                new MstCompartment { CompartmentCode = "KH-BD", CompartmentName = "Khoang bảo dưỡng nhanh", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstCompartment { CompartmentCode = "KH-SCC", CompartmentName = "Khoang sửa chữa chung", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstCompartment { CompartmentCode = "KH-DS", CompartmentName = "Khoang đồng sơn", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 7: Demo Mẫu in hợp đồng / phiếu dịch vụ (Mst_TempPrintType, Mst_TempPrintGroup, Dlr_Mst_DealerContractFormPrint)
        if (!await db.MstTempPrintTypes.AnyAsync())
        {
            db.MstTempPrintTypes.AddRange(
                new MstTempPrintType { TempPrintType = "RO_PRINT", DealerCode = "VNN054", TempPrintName = "Mẫu in Lệnh sửa chữa (RO)", Remark = "In phiếu tiếp nhận & lệnh sửa chữa", FlagActive = "1", LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new MstTempPrintType { TempPrintType = "QUOTATION", DealerCode = "VNN054", TempPrintName = "Mẫu in Báo giá phụ tùng", Remark = "In báo giá dịch vụ cho KH", FlagActive = "1", LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new MstTempPrintType { TempPrintType = "CONTRACT", DealerCode = "VNN054", TempPrintName = "Mẫu in Hợp đồng dịch vụ", Remark = "Mẫu hợp đồng sửa chữa", FlagActive = "1", LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        if (!await db.MstTempPrintGroups.AnyAsync())
        {
            db.MstTempPrintGroups.AddRange(
                new MstTempPrintGroup { TempPrintType = "RO_PRINT", DealerCode = "VNN054", TempPrint = "TMP-GRP-RO-01", TempGrpPrintBody = "{\"outputFormat\":\"pdf\",\"report\":{\"title\":\"Lệnh sửa chữa chuẩn\"}}", Remark = "Mẫu chuẩn HQ", FlagActive = "1", LinkPDF = "/files/templates/ro-print-std.pdf", LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new MstTempPrintGroup { TempPrintType = "QUOTATION", DealerCode = "VNN054", TempPrint = "TMP-GRP-QT-01", TempGrpPrintBody = "{\"outputFormat\":\"pdf\",\"report\":{\"title\":\"Báo giá dịch vụ chuẩn\"}}", Remark = "Mẫu chuẩn HQ", FlagActive = "1", LinkPDF = "/files/templates/quotation-std.pdf", LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        if (!await db.DlrMstDealerContractFormPrints.AnyAsync())
        {
            db.DlrMstDealerContractFormPrints.AddRange(
                new DlrMstDealerContractFormPrint { TempPrint = "TP-VNN054-001", DealerCode = "VNN054", TempPrintType = "RO_PRINT", TempPrintName = "Mẫu RO Hyundai Giải Phóng", TempPrintBody = "{\"outputFormat\":\"pdf\",\"report\":{\"title\":\"RO VNN054\"}}", CreateDTimeUTC = DateTime.UtcNow, CreateBy = "seed", Remark = "Mẫu mặc định đại lý", FlagActive = "1", LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new DlrMstDealerContractFormPrint { TempPrint = "TP-VNN054-002", DealerCode = "VNN054", TempPrintType = "CONTRACT", TempPrintName = "Mẫu HĐ Bảo dưỡng định kỳ", TempPrintBody = "{\"outputFormat\":\"pdf\",\"report\":{\"title\":\"Hợp đồng VNN054\"}}", CreateDTimeUTC = DateTime.UtcNow, CreateBy = "seed", Remark = "Mẫu hợp đồng 2026", FlagActive = "1", LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 7: Demo FileSv_File
        if (!await db.FileSvFiles.AnyAsync())
        {
            db.FileSvFiles.AddRange(
                new FileSvFile { FileId = "FS-2026-0001", NodeID = "NODE01", NetworkID = "NET-HTC", SolutionCode = "CARSV", FileUrlLocal = "/uploads/ro/roseed-001-check.pdf", FileUrlFS = "https://files.htc.local/CARSV/FS-2026-0001.pdf", FileFullName = "roseed-001-check.pdf", FileType = ".pdf", FileSize = 184320, FileContent = "", RefNo = "ROSEED-001", RefType = "SER_RO", CreateDTimeUTC = DateTime.UtcNow, CreateBy = "seed", FlagIsDeleted = "0", FlagIsRecycle = "0", LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new FileSvFile { FileId = "FS-2026-0002", NodeID = "NODE01", NetworkID = "NET-HTC", SolutionCode = "CARSV", FileUrlLocal = "/uploads/ro/roseed-001-photo.jpg", FileUrlFS = "https://files.htc.local/CARSV/FS-2026-0002.jpg", FileFullName = "roseed-001-photo.jpg", FileType = ".jpg", FileSize = 425600, FileContent = "", RefNo = "ROSEED-001", RefType = "SER_RO_PHOTO", CreateDTimeUTC = DateTime.UtcNow, CreateBy = "seed", FlagIsDeleted = "0", FlagIsRecycle = "0", LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 7: Demo JDP_Mst_JDPowerTerm + Dtl
        if (!await db.JdpMstJDPowerTerms.AnyAsync())
        {
            db.JdpMstJDPowerTerms.AddRange(
                new JdpMstJDPowerTerm
                {
                    JDPTermCode = "JDP-2025-Q4", JDPTermName = "Khảo sát JDP Q4 2025",
                    JDPStartDate = new DateTime(2025, 10, 1), JPDEndDate = new DateTime(2025, 12, 31),
                    FlagActive = "0", CreatedDate = DateTime.Now.AddMonths(-3), CreatedBy = "seed",
                    LogLUDateTime = DateTime.Now.AddMonths(-2), LogLUBy = "seed",
                    Details = [new JdpMstJDPowerTermDtl { JDPTermCode = "JDP-2025-Q4", VIN = "RLHXXAC0000000001", LogLUDateTime = DateTime.Now.AddMonths(-3), LogLUBy = "seed" }]
                },
                new JdpMstJDPowerTerm
                {
                    JDPTermCode = "JDP-2026-Q1", JDPTermName = "Khảo sát JDP Q1 2026",
                    JDPStartDate = new DateTime(2026, 1, 1), JPDEndDate = new DateTime(2026, 12, 31),
                    FlagActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed",
                    LogLUDateTime = DateTime.Now, LogLUBy = "seed",
                    Details =
                    [
                        new JdpMstJDPowerTermDtl { JDPTermCode = "JDP-2026-Q1", VIN = "RLHXXAC0000000001", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                        new JdpMstJDPowerTermDtl { JDPTermCode = "JDP-2026-Q1", VIN = "RLHXXTC0000000002", LogLUDateTime = DateTime.Now, LogLUBy = "seed" }
                    ]
                });
            await db.SaveChangesAsync();
        }
        // Wave 7: Demo Sys_Object, Sys_Group, Sys_User, Map_SG_SO, Map_SG_SU
        if (!await db.SysObjects.AnyAsync())
        {
            db.SysObjects.AddRange(
                new SysObject { ObjectCode = "MNU_RO_LIST", ObjectName = "Danh sách Lệnh sửa chữa", ServiceCode = "CARSV", ObjectType = "MENU", FlagExecModal = "0", FlagActive = "1", BizUserType = "DL", DealerCode = "VNN054", PartnerCode = "WEB" },
                new SysObject { ObjectCode = "BTN_RO_CREATE", ObjectName = "Tạo mới Lệnh sửa chữa", ServiceCode = "CARSV", ObjectType = "BTN", FlagExecModal = "1", FlagActive = "1", BizUserType = "DL", DealerCode = "VNN054", PartnerCode = "WEB" },
                new SysObject { ObjectCode = "MNU_INV_STOCKOUT", ObjectName = "Phiếu xuất kho phụ tùng", ServiceCode = "CARSV", ObjectType = "MENU", FlagExecModal = "0", FlagActive = "1", BizUserType = "DL", DealerCode = "VNN054", PartnerCode = "WEB" });
            await db.SaveChangesAsync();
        }
        if (!await db.SysGroups.AnyAsync())
        {
            db.SysGroups.AddRange(
                new SysGroup { GroupCode = "GRP_SA_VNN054", GroupName = "Cố vấn dịch vụ VNN054", DealerCode = "VNN054", PartnerCode = "WEB", FlagActive = "1" },
                new SysGroup { GroupCode = "GRP_KTV_VNN054", GroupName = "Kỹ thuật viên VNN054", DealerCode = "VNN054", PartnerCode = "WEB", FlagActive = "1" });
            await db.SaveChangesAsync();
        }
        if (!await db.SysUsers.AnyAsync())
        {
            db.SysUsers.AddRange(
                new SysUser { UserCode = "cvdv01@vnn054.vn", UserName = "Nguyễn Văn CVDV", SUDealerCode = "VNN054", FlagSysAdmin = "0", SUFlagActive = "1", UserPhone = "0901000111", UserEmail = "cvdv01@vnn054.vn", PartnerCode = "WEB" },
                new SysUser { UserCode = "ktv01@vnn054.vn", UserName = "Trần Minh KTV", SUDealerCode = "VNN054", FlagSysAdmin = "0", SUFlagActive = "1", UserPhone = "0901000222", UserEmail = "ktv01@vnn054.vn", PartnerCode = "WEB" },
                new SysUser { UserCode = "thukho@vnn054.vn", UserName = "Lê Thị Thủ Kho", SUDealerCode = "VNN054", FlagSysAdmin = "0", SUFlagActive = "1", UserPhone = "0901000333", UserEmail = "thukho@vnn054.vn", PartnerCode = "WEB" });
            await db.SaveChangesAsync();
        }
        if (!await db.MapSGSOs.AnyAsync())
        {
            db.MapSGSOs.AddRange(
                new MapSGSO { GroupCode = "GRP_SA_VNN054", ObjectCode = "MNU_RO_LIST", DealerCode = "VNN054", PartnerCode = "WEB", BizUserType = "DL", so_ObjectCode = "MNU_RO_LIST", so_ObjectName = "Danh sách Lệnh sửa chữa", so_ServiceCode = "CARSV", so_ObjectType = "MENU", so_FlagExecModal = "0", so_FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MapSGSO { GroupCode = "GRP_SA_VNN054", ObjectCode = "BTN_RO_CREATE", DealerCode = "VNN054", PartnerCode = "WEB", BizUserType = "DL", so_ObjectCode = "BTN_RO_CREATE", so_ObjectName = "Tạo mới Lệnh sửa chữa", so_ServiceCode = "CARSV", so_ObjectType = "BTN", so_FlagExecModal = "1", so_FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        if (!await db.MapSGSUs.AnyAsync())
        {
            db.MapSGSUs.AddRange(
                new MapSGSU { GroupCode = "GRP_SA_VNN054", GroupName = "Cố vấn dịch vụ VNN054", sg_GroupName = "Cố vấn dịch vụ VNN054", UserCode = "cvdv01@vnn054.vn", UserName = "Nguyễn Văn CVDV", su_UserName = "Nguyễn Văn CVDV", SUDealerCode = "VNN054", FlagSysAdmin = "0", SUFlagActive = "1", UserPhone = "0901000111", UserEmail = "cvdv01@vnn054.vn", PartnerCode = "WEB", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MapSGSU { GroupCode = "GRP_KTV_VNN054", GroupName = "Kỹ thuật viên VNN054", sg_GroupName = "Kỹ thuật viên VNN054", UserCode = "ktv01@vnn054.vn", UserName = "Trần Minh KTV", su_UserName = "Trần Minh KTV", SUDealerCode = "VNN054", FlagSysAdmin = "0", SUFlagActive = "1", UserPhone = "0901000222", UserEmail = "ktv01@vnn054.vn", PartnerCode = "WEB", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 7: Demo Mst_CarModelStd
        if (!await db.MstCarModelStds.AnyAsync())
        {
            db.MstCarModelStds.AddRange(
                new MstCarModelStd { ModelCode = "ACCENT", ModelName = "Hyundai Accent", FlagActive = "1", Remark = "Sedan B tiêu chuẩn", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstCarModelStd { ModelCode = "CRETA", ModelName = "Hyundai Creta", FlagActive = "1", Remark = "SUV B tiêu chuẩn", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstCarModelStd { ModelCode = "TUCSON", ModelName = "Hyundai Tucson", FlagActive = "1", Remark = "SUV C tiêu chuẩn", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 7: Demo Mst_DealerBankAccount
        if (!await db.MstDealerBankAccounts.AnyAsync())
        {
            db.MstDealerBankAccounts.AddRange(
                new MstDealerBankAccount { DealerCode = "VNN054", AccountNo = "102888999001", Idx = 1, AccountName = "CONG TY TNHH O TO GIAI PHONG", AccountBankName = "Vietcombank - CN Hà Nội", AccountBankBin = "970436", FlagActive = "1", Remark = "TK thanh toán dịch vụ chính", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstDealerBankAccount { DealerCode = "VNN054", AccountNo = "19033445566011", Idx = 2, AccountName = "CONG TY TNHH O TO GIAI PHONG", AccountBankName = "Techcombank - CN Giải Phóng", AccountBankBin = "970407", FlagActive = "1", Remark = "TK thu hộ bảo hiểm", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 7: Demo Mst_Dealer
        if (!await db.MstDealers.AnyAsync())
        {
            db.MstDealers.AddRange(
                new MstDealer
                {
                    DealerCode = "VNN054", AreaCode = "MB", BUCode = "HTC", BUPattern = "HTC/MB/VNN054",
                    DealerName = "Hyundai Giải Phóng", DealerStatus = "ACTIVE", DealerScale = "3S",
                    CompanyName = "Công ty TNHH Ô tô Giải Phóng", CompanyAddress = "Số 510 Ngọc Hồi, Thanh Trì, Hà Nội",
                    ShowroomAddress = "Số 510 Ngọc Hồi, Thanh Trì, Hà Nội", PhoneNo = "02436813968", FaxNo = "02436813969",
                    GarageAddress = "Số 510 Ngọc Hồi, Thanh Trì, Hà Nội", GaragePhoneNo = "02436813970", GarageFaxNo = "02436813971",
                    DirectorName = "Nguyễn Mạnh Hùng", DirectorPhoneNo = "0912345001", DirectorEmail = "giamdoc@hyundaigiaiphong.vn",
                    SalesManagerName = "Phạm Văn Nam", SalesManagerPhoneNo = "0912345002", SalesManagerEmail = "sales@hyundaigiaiphong.vn",
                    GarageManagerName = "Lê Hoàng Anh", GarageManagerPhoneNo = "0912345003", GarageManagerEmail = "service@hyundaigiaiphong.vn",
                    TaxCode = "0102345678", ContactName = "Lê Hoàng Anh", Remark = "Đại lý 3S trọng điểm miền Bắc",
                    FlagActive = "1", FlagDealerHTC = "1", ProvinceCode = "01", FlagHQ = "0", WarrantyStaffInCharge = "Bùi Đức Thắng",
                    LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                },
                new MstDealer
                {
                    DealerCode = "VNN001", AreaCode = "MB", BUCode = "HTC", BUPattern = "HTC/MB/VNN001",
                    DealerName = "Hyundai Cầu Diễn", DealerStatus = "ACTIVE", DealerScale = "3S",
                    CompanyName = "Công ty CP Ô tô Cầu Diễn", CompanyAddress = "Ô 2, Lô 1, Cụm CN Lai Xá, Hoài Đức, Hà Nội",
                    ShowroomAddress = "Km14 Quốc lộ 32, Hoài Đức, Hà Nội", PhoneNo = "02437633999",
                    GarageAddress = "Km14 Quốc lộ 32, Hoài Đức, Hà Nội", GaragePhoneNo = "02437633888",
                    DirectorName = "Trần Quốc Tuấn", GarageManagerName = "Đỗ Minh Quân",
                    TaxCode = "0105678901", ContactName = "Đỗ Minh Quân",
                    FlagActive = "1", FlagDealerHTC = "1", ProvinceCode = "01", FlagHQ = "0", WarrantyStaffInCharge = "Nguyễn Thị Lan",
                    LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                },
                new MstDealer
                {
                    DealerCode = "HTC", AreaCode = "HQ", BUCode = "HTC", BUPattern = "HTC",
                    DealerName = "Hyundai Thành Công Việt Nam (HQ)", DealerStatus = "ACTIVE", DealerScale = "HQ",
                    CompanyName = "Công ty CP Liên doanh Ô tô Hyundai Thành Công", CompanyAddress = "Tầng 12 Thành Công Tower, Duy Tân, Cầu Giấy, Hà Nội",
                    PhoneNo = "02437959595", TaxCode = "0104567890",
                    FlagActive = "1", FlagDealerHTC = "0", ProvinceCode = "01", FlagHQ = "1", WarrantyStaffInCharge = "Phòng Bảo hành HTC",
                    LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }
        // Wave 8: Demo Mst_DealerTargetType
        if (!await db.MstDealerTargetTypes.AnyAsync())
        {
            db.MstDealerTargetTypes.AddRange(
                new MstDealerTargetType { TargetTypeCode = "RO_COUNT", Idx = 1, TargetTypeName = "Số lượt xe vào xưởng (RO)", FlagActive = "1", Remark = "Chỉ tiêu lượt xe sửa chữa", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstDealerTargetType { TargetTypeCode = "PART_REV", Idx = 2, TargetTypeName = "Doanh thu phụ tùng (VNĐ)", FlagActive = "1", Remark = "Chỉ tiêu doanh thu phụ tùng chính hãng", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstDealerTargetType { TargetTypeCode = "LAB_REV", Idx = 3, TargetTypeName = "Doanh thu công lao động (VNĐ)", FlagActive = "1", Remark = "Chỉ tiêu doanh thu dịch vụ", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 8: Demo Mst_DealerTarget + Mst_DealerTargetDetail
        if (!await db.MstDealerTargets.AnyAsync())
        {
            var tgt = new MstDealerTarget
            {
                TargetYear = "2026", CreatedBy = "htc-admin", CreatedDateTime = DateTime.Now,
                UpdateBy = "htc-admin", UpdateDateTime = DateTime.Now, LogLUBy = "seed", LogLUDateTime = DateTime.Now
            };
            db.MstDealerTargets.Add(tgt);
            await db.SaveChangesAsync();

            db.MstDealerTargetDetails.AddRange(
                new MstDealerTargetDetail { DealerTargetId = tgt.Id, TargetYear = "2026", DealerCode = "VNN054", DealerName = "Hyundai Giải Phóng", TargetMonth = "2026-01-01", TargetTypeCode = "RO_COUNT", TargetValue = 1200, CreatedBy = "htc-admin", CreatedDateTime = DateTime.Now, LogLUBy = "seed", LogLUDateTime = DateTime.Now },
                new MstDealerTargetDetail { DealerTargetId = tgt.Id, TargetYear = "2026", DealerCode = "VNN054", DealerName = "Hyundai Giải Phóng", TargetMonth = "2026-01-01", TargetTypeCode = "PART_REV", TargetValue = 2500000000, CreatedBy = "htc-admin", CreatedDateTime = DateTime.Now, LogLUBy = "seed", LogLUDateTime = DateTime.Now },
                new MstDealerTargetDetail { DealerTargetId = tgt.Id, TargetYear = "2026", DealerCode = "VNN001", DealerName = "Hyundai Cầu Diễn", TargetMonth = "2026-01-01", TargetTypeCode = "RO_COUNT", TargetValue = 950, CreatedBy = "htc-admin", CreatedDateTime = DateTime.Now, LogLUBy = "seed", LogLUDateTime = DateTime.Now });
            await db.SaveChangesAsync();
        }
        // Wave 8: Demo Mst_DeliveryLocation
        if (!await db.MstDeliveryLocations.AnyAsync())
        {
            db.MstDeliveryLocations.AddRange(
                new MstDeliveryLocation { DeliveryLocationCode = "DL_VNN054_01", DeliveryLocationName = "Kho phụ tùng Giải Phóng - Thanh Trì", DealerCode = "VNN054", DealerName = "Hyundai Giải Phóng", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstDeliveryLocation { DeliveryLocationCode = "DL_VNN054_02", DeliveryLocationName = "Xưởng Đồng Sơn Ngọc Hồi", DealerCode = "VNN054", DealerName = "Hyundai Giải Phóng", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstDeliveryLocation { DeliveryLocationCode = "DL_VNN001_01", DeliveryLocationName = "Kho Cầu Diễn - Hoài Đức", DealerCode = "VNN001", DealerName = "Hyundai Cầu Diễn", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 8: Demo Mst_Province
        if (!await db.MstProvinces.AnyAsync())
        {
            db.MstProvinces.AddRange(
                new MstProvince { ProvinceCode = "01", AreaCode = "MB", ProvinceName = "Thành phố Hà Nội", FlagActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstProvince { ProvinceCode = "79", AreaCode = "MN", ProvinceName = "Thành phố Hồ Chí Minh", FlagActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstProvince { ProvinceCode = "48", AreaCode = "MT", ProvinceName = "Thành phố Đà Nẵng", FlagActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 8: Demo Mst_District
        if (!await db.MstDistricts.AnyAsync())
        {
            db.MstDistricts.AddRange(
                new MstDistrict { ProvinceCode = "01", DistrictCode = "001", DistrictName = "Quận Ba Đình", FlagActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstDistrict { ProvinceCode = "01", DistrictCode = "020", DistrictName = "Huyện Thanh Trì", FlagActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstDistrict { ProvinceCode = "79", DistrictCode = "760", DistrictName = "Quận 1", FlagActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 8: Demo Mst_Param
        if (!await db.MstParams.AnyAsync())
        {
            db.MstParams.AddRange(
                new MstParam { ParamCode = "VAT_DEFAULT", DealerCode = "VNN054", ParamValue = "10", ParamType = "TAX", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstParam { ParamCode = "RO_PRINT_TEMPLATE", DealerCode = "VNN054", ParamValue = "TEMP_RO_A4", ParamType = "PRINT", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstParam { ParamCode = "WARRANTY_MAX_DAY", DealerCode = "HTC", ParamValue = "30", ParamType = "WARRANTY", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 8: Demo Mst_PlateColor
        if (!await db.MstPlateColors.AnyAsync())
        {
            db.MstPlateColors.AddRange(
                new MstPlateColor { PlateColorCode = "WHITE", PlateColorName = "Biển trắng", ColorHexCode = "#FFFFFF" },
                new MstPlateColor { PlateColorCode = "YELLOW", PlateColorName = "Biển vàng", ColorHexCode = "#FACC15" },
                new MstPlateColor { PlateColorCode = "BLUE", PlateColorName = "Biển xanh", ColorHexCode = "#2563EB" });
            await db.SaveChangesAsync();
        }
        // Wave 8: Demo Mst_Staff
        if (!await db.MstStaffs.AnyAsync())
        {
            db.MstStaffs.AddRange(
                new MstStaff { StaffCode = "NV001", StaffName = "Nguyễn Văn An", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstStaff { StaffCode = "NV002", StaffName = "Trần Thị Bình", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstStaff { StaffCode = "NV003", StaffName = "Lê Hoàng Cường", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 9: Demo Mst_DeliveryForm
        if (!await db.MstDeliveryForms.AnyAsync())
        {
            db.MstDeliveryForms.AddRange(
                new MstDeliveryForm { DeliveryFormCode = "1", DeliveryFormName = "Đặt hàng thường", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstDeliveryForm { DeliveryFormCode = "2", DeliveryFormName = "Đặt hàng bảo hành", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstDeliveryForm { DeliveryFormCode = "3", DeliveryFormName = "Đặt hàng khẩn (VOR)", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 9: Demo Mst_VINModelOrginal
        if (!await db.MstVINModelOrginals.AnyAsync())
        {
            db.MstVINModelOrginals.AddRange(
                new MstVINModelOrginal { VINCode = "RLHXX", ModelCode = "ACCENT", OrginalCode = "VN", FlagActive = "1", Remark = "Lắp ráp trong nước", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstVINModelOrginal { VINCode = "KMHXX", ModelCode = "TUCSON", OrginalCode = "KR", FlagActive = "1", Remark = "Nhập khẩu Hàn Quốc", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new MstVINModelOrginal { VINCode = "5NMXX", ModelCode = "SANTAFE", OrginalCode = "US", FlagActive = "1", Remark = "Nhập khẩu Mỹ", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 9: Demo Ser_Engineer (CVDV & KTV)
        if (!await db.SerEngineers.AnyAsync())
        {
            db.SerEngineers.AddRange(
                new SerEngineer { GroupRID = 1, DealerCode = "VNN054", EngineerNo = "CVDV01", EngineerName = "Nguyễn Hoàng Nam", IsEngineer = "1", IsActive = "1", GroupRName = "Tổ Cố vấn dịch vụ", TypeEngineer = "Cố vấn dịch vụ", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerEngineer { GroupRID = 2, DealerCode = "VNN054", EngineerNo = "KTV01", EngineerName = "Trần Văn Hùng", IsEngineer = "2", IsActive = "1", GroupRName = "Tổ Sửa chữa chung", TypeEngineer = "Kỹ thuật viên sửa chữa chung", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerEngineer { GroupRID = 3, DealerCode = "VNN054", EngineerNo = "KTV02", EngineerName = "Phạm Đức Minh", IsEngineer = "3", IsActive = "1", GroupRName = "Tổ Đồng sơn", TypeEngineer = "Kỹ thuật viên đồng sơn", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 9: Demo Req_PartPrice + Req_PartPriceDtl
        if (!await db.ReqPartPrices.AnyAsync())
        {
            var req = new ReqPartPrice
            {
                ReqPartPriceNo = "DNCG-VNN054-261205-001", DealerCode = "VNN054",
                Description = "Đề nghị cấp giá phụ tùng bảo dưỡng định kỳ & bảo hành",
                DMSReqPartPriceStatus = "P", TSTReqPartPriceStatus = "1", IsUpdatePrice = "P",
                CreateDTime = DateTime.Now, CreateBy = "seed", LUDTime = DateTime.Now, LUBy = "seed",
                LogLUDTime = DateTime.Now, LogLUBy = "seed",
                Details =
                [
                    new ReqPartPriceDtl { ReqPartPriceNo = "DNCG-VNN054-261205-001", DMSPartCode = "PT001", VieName = "Dầu động cơ Hyundai 5W-30 (4L)", VINCode = "RLHXXAC0000000001", DeliveryFormCode = "1", DeliveryFormName = "Đặt hàng thường", ReqPartPriceDtlStatus = "P", TSTPrice = 650000m, Remark = "Báo giá bổ sung", LogLUDTime = DateTime.Now, LogLUBy = "seed" },
                    new ReqPartPriceDtl { ReqPartPriceNo = "DNCG-VNN054-261205-001", DMSPartCode = "PT002", VieName = "Lọc dầu động cơ", VINCode = "RLHXXTC002", DeliveryFormCode = "2", DeliveryFormName = "Đặt hàng bảo hành", ReqPartPriceDtlStatus = "P", TSTPrice = 180000m, Remark = "Phụ tùng bảo hành", LogLUDTime = DateTime.Now, LogLUBy = "seed" }
                ]
            };
            db.ReqPartPrices.Add(req);
            await db.SaveChangesAsync();
        }
        // Wave 10: Demo Ser_GroupRepair
        if (!await db.SerGroupRepairs.AnyAsync())
        {
            db.SerGroupRepairs.AddRange(
                new SerGroupRepair { GroupRNo = "TO01", DealerCode = "VNN054", GroupRName = "Tổ Cố vấn dịch vụ", Note = "Tiếp nhận & tư vấn sửa chữa", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerGroupRepair { GroupRNo = "TO02", DealerCode = "VNN054", GroupRName = "Tổ Sửa chữa chung", Note = "Bảo dưỡng định kỳ & máy gầm điện", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerGroupRepair { GroupRNo = "TO03", DealerCode = "VNN054", GroupRName = "Tổ Đồng sơn", Note = "Gò hàn & sơn thân vỏ", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 10: Demo Ser_Mst_Location
        if (!await db.SerMstLocations.AnyAsync())
        {
            db.SerMstLocations.AddRange(
                new SerMstLocation { LocationCode = "A-01-01", LocationName = "Kệ A1 tầng 1 (Lọc dầu / Bugi)", LocationType = 1, LocationSurface = 4, LocationHight = 2, StockNo = "KHO01", DealerCode = "VNN054", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstLocation { LocationCode = "A-01-02", LocationName = "Kệ A1 tầng 2 (Má phanh / Đĩa phanh)", LocationType = 1, LocationSurface = 4, LocationHight = 2, StockNo = "KHO01", DealerCode = "VNN054", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstLocation { LocationCode = "B-02-01", LocationName = "Khu B2 (Dầu nhớt & Hóa chất)", LocationType = 2, LocationSurface = 8, LocationHight = 3, StockNo = "KHO01", DealerCode = "VNN054", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 11: Demo Ser_Mst_TradeMark
        if (!await db.SerMstTradeMarks.AnyAsync())
        {
            db.SerMstTradeMarks.AddRange(
                new SerMstTradeMark { TradeMarkCode = "HYUNDAI", DealerCode = "VNN054", TradeMarkName = "Hyundai", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstTradeMark { TradeMarkCode = "KIA", DealerCode = "VNN054", TradeMarkName = "Kia Motors", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstTradeMark { TradeMarkCode = "TOYOTA", DealerCode = "VNN054", TradeMarkName = "Toyota", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 11: Demo Ser_Mst_Model
        if (!await db.SerMstModels.AnyAsync())
        {
            db.SerMstModels.AddRange(
                new SerMstModel { DealerCode = "VNN054", TradeMarkCode = "HYUNDAI", ProductionCode = "HC-ACC24", ModelName = "Accent 1.5 AT 2024", ModelCode = "ACCENT", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstModel { DealerCode = "VNN054", TradeMarkCode = "HYUNDAI", ProductionCode = "NX4-TUC24", ModelName = "Tucson 2.0 Đặc biệt 2024", ModelCode = "TUCSON", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstModel { DealerCode = "VNN054", TradeMarkCode = "KIA", ProductionCode = "MQ4-SOR", ModelName = "Kia Sorento Signature", ModelCode = "OTHER", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 11: Demo Ser_MST_CustomerType
        if (!await db.SerMstCustomerTypes.AnyAsync())
        {
            db.SerMstCustomerTypes.AddRange(
                new SerMstCustomerType { DealerCode = "VNN054", CusTypeName = "Khách hàng cá nhân", CusFactor = 1.00m, IsActive = "1", CusPersonType = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstCustomerType { DealerCode = "VNN054", CusTypeName = "Khách hàng doanh nghiệp / Hãng xe", CusFactor = 0.95m, IsActive = "1", CusPersonType = "2", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstCustomerType { DealerCode = "VNN054", CusTypeName = "Khách hàng VIP", CusFactor = 0.90m, IsActive = "1", CusPersonType = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 11: Demo Ser_Mst_CusServiceFactor
        if (!await db.SerMstCusServiceFactors.AnyAsync())
        {
            var firstSvc = await db.SerMstServices.OrderBy(x => x.Id).FirstOrDefaultAsync();
            var firstCt = await db.SerMstCustomerTypes.OrderBy(x => x.Id).FirstOrDefaultAsync();
            if (firstSvc != null && firstCt != null)
            {
                db.SerMstCusServiceFactors.Add(new SerMstCusServiceFactor
                {
                    DealerCode = "VNN054",
                    SerID = firstSvc.Id,
                    CusTypeID = firstCt.Id,
                    Factor = 1.05m,
                    CreatedDate = DateTime.Now,
                    CreatedBy = "seed",
                    LogLUDateTime = DateTime.Now,
                    LogLUBy = "seed"
                });
                await db.SaveChangesAsync();
            }
        }
        // Wave 11: Demo Ser_MST_ROMaintanceSetting
        if (!await db.SerMstROMaintanceSettings.AnyAsync())
        {
            db.SerMstROMaintanceSettings.AddRange(
                new SerMstROMaintanceSetting { STT = 1, Km = 1000, Maintances = 1, FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstROMaintanceSetting { STT = 2, Km = 5000, Maintances = 2, FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstROMaintanceSetting { STT = 3, Km = 10000, Maintances = 3, FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 11: Demo Ser_MST_ROWarrantyPhotoType & map
        if (!await db.SerMstROWarrantyPhotoTypes.AnyAsync())
        {
            db.SerMstROWarrantyPhotoTypes.AddRange(
                new SerMstROWarrantyPhotoType { ROWPTCode = "TTHH", ROWPTName = "Ảnh tổn thất / bộ phận hư hỏng", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstROWarrantyPhotoType { ROWPTCode = "SKSM", ROWPTName = "Ảnh số khung / số máy", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstROWarrantyPhotoType { ROWPTCode = "ODO", ROWPTName = "Ảnh đồng hồ công tơ mét (ODO)", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstROWarrantyPhotoType { ROWPTCode = "KHAC", ROWPTName = "Ảnh chứng từ khác", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        if (!await db.SerMstROWarrantyTypePhotoTypes.AnyAsync())
        {
            db.SerMstROWarrantyTypePhotoTypes.AddRange(
                new SerMstROWarrantyTypePhotoType { ROWTID = "4", ROWPTCode = "TTHH", ROWPTName = "Ảnh tổn thất / bộ phận hư hỏng" },
                new SerMstROWarrantyTypePhotoType { ROWTID = "4", ROWPTCode = "SKSM", ROWPTName = "Ảnh số khung / số máy" },
                new SerMstROWarrantyTypePhotoType { ROWTID = "8", ROWPTCode = "TTHH", ROWPTName = "Ảnh tổn thất / bộ phận hư hỏng" },
                new SerMstROWarrantyTypePhotoType { ROWTID = "8", ROWPTCode = "ODO", ROWPTName = "Ảnh đồng hồ công tơ mét (ODO)" });
            await db.SaveChangesAsync();
        }
        // Wave 11: Demo Ser_MST_ROWarrantyWork
        if (!await db.SerMstROWarrantyWorks.AnyAsync())
        {
            db.SerMstROWarrantyWorks.AddRange(
                new SerMstROWarrantyWork { STT = 1, ROWWorkCode = "BH001", ROWWorkName = "Thay thế cụm đèn pha LED bảo hành", Model = "ACCENT", AppTypeCode = "ELEC-01", Price = 4500000m, RatePrice = 3500000m, RateHour = 1.5m, VAT = 10m, Remark = "Động cơ Gamma 1.5", FlagActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstROWarrantyWork { STT = 2, ROWWorkCode = "BH002", ROWWorkName = "Kiểm tra và thay thế ắc quy 12V", Model = "TUCSON", AppTypeCode = "BATT-02", Price = 2200000m, RatePrice = 1800000m, RateHour = 0.8m, VAT = 10m, Remark = "Động cơ Smartstream 2.0", FlagActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 12: Demo Ser_Inv_Stock
        if (!await db.SerInvStocks.AnyAsync())
        {
            db.SerInvStocks.AddRange(
                new SerInvStock { StockNo = "KHO01", DealerCode = "VNN054", StockName = "Kho phụ tùng chính VNN054", Contact = "Nguyễn Văn Kho", Address = "Số 1 Phạm Hùng, Hà Nội", Telephone = "02438889999", Mobi = "0904111222", Manager = "Trần Quản Kho", Description = "Kho phụ tùng chính hãng", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerInvStock { StockNo = "KHO02", DealerCode = "VNN054", StockName = "Kho dầu nhớt & lốp VNN054", Contact = "Lê Minh", Address = "Khu B2 Xưởng Dịch vụ VNN054", Telephone = "02438889998", Mobi = "0904111333", Manager = "Lê Minh", Description = "Kho phụ trợ", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerInvStock { StockNo = "KHO01", DealerCode = "HN001", StockName = "Kho chính HN001", Contact = "Phạm An", Address = "Long Biên, Hà Nội", IsActive = "1", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }
        // Wave 12: Demo Ser_Inv_PartPrice
        if (!await db.SerInvPartPrices.AnyAsync())
        {
            var firstPart = await db.Parts.OrderBy(x => x.Id).FirstOrDefaultAsync();
            if (firstPart != null)
            {
                db.SerInvPartPrices.Add(new SerInvPartPrice
                {
                    DealerCode = firstPart.DealerCode ?? "VNN054",
                    PartID = firstPart.Id,
                    PartCode = firstPart.Code,
                    VieName = firstPart.Name,
                    EngName = firstPart.EngName ?? firstPart.Name,
                    Price = firstPart.Price > 0 ? firstPart.Price : 150000m,
                    DateEffect = DateTime.Today,
                    Remark = "Bảng giá mặc định Wave 12",
                    FlagInTST = firstPart.FlagInTST,
                    IsActive = "1",
                    CreatedDate = DateTime.Now,
                    CreatedBy = "seed",
                    LogLUDateTime = DateTime.Now,
                    LogLUBy = "seed"
                });
                await db.SaveChangesAsync();
            }
        }
        // Wave 12: Demo Ser_Inv_StockOutOrder
        if (!await db.SerInvStockOutOrders.AnyAsync())
        {
            var p = await db.Parts.OrderBy(x => x.Id).FirstOrDefaultAsync();
            var ro = await db.ROs.OrderBy(x => x.Id).FirstOrDefaultAsync();
            var soo = new SerInvStockOutOrder
            {
                DealerCode = "VNN054",
                StockOutOrderNo = "LXK-VNN054-SEED01",
                StockOutOrderTime = DateTime.Now,
                RequestDeliveryTime = DateTime.Now.AddHours(1),
                Priority = 1,
                Description = "Lệnh xuất kho mẫu Wave 12",
                Status = "1",
                UserCode = "seed",
                ROID = ro?.Id,
                RONo = ro?.Code,
                CusID = ro?.CustomerId,
                CusName = ro?.CusName ?? "Khách lẻ",
                PlateNo = ro?.PlateNo,
                StockOutType = ro != null ? "1" : "2",
                StockNo = "KHO01",
                StockName = "Kho phụ tùng chính VNN054",
                CreatedDate = DateTime.Now,
                CreatedBy = "seed",
                LogLUDateTime = DateTime.Now,
                LogLUBy = "seed"
            };
            if (p != null)
            {
                soo.Details.Add(new SerInvStockOutOrderDetail
                {
                    StockOutOrderNo = soo.StockOutOrderNo,
                    PartID = p.Id,
                    PartCode = p.Code,
                    VieName = p.Name,
                    Unit = p.Unit,
                    OrderQuantity = 2m,
                    Quantity = 2m,
                    SOOQuantity = 2m,
                    SOQuantity = 0m,
                    Price = p.Price,
                    VAT = p.VAT,
                    MSTPrice = p.Price,
                    MSTVAT = p.VAT,
                    FlagInTST = p.FlagInTST,
                    InstockQuantity = p.InStockQuantity
                });
            }
            db.SerInvStockOutOrders.Add(soo);
            await db.SaveChangesAsync();
        }
        // Wave 12: Demo Ser_Inv_StockAdj
        if (!await db.SerInvStockAdjs.AnyAsync())
        {
            var p = await db.Parts.OrderBy(x => x.Id).FirstOrDefaultAsync();
            var locs = await db.SerMstLocations.Where(x => x.DealerCode == "VNN054").OrderBy(x => x.Id).Take(2).ToListAsync();
            if (p != null && locs.Count >= 2)
            {
                var adj = new SerInvStockAdj
                {
                    DealerCode = "VNN054",
                    StockAdjNo = "DCK-VNN054-SEED01",
                    StockAdjDate = DateTime.Now,
                    Status = "0",
                    UserCreate = "seed",
                    UserName = "Admin Seed",
                    Remark = "Điều chuyển mẫu giữa 2 kệ kho",
                    CreatedDate = DateTime.Now,
                    CreatedBy = "seed",
                    LogLUDateTime = DateTime.Now,
                    LogLUBy = "seed",
                    Details =
                    [
                        new SerInvStockAdjDetail
                        {
                            PartID = p.Id,
                            PartCode = p.Code,
                            VieName = p.Name,
                            Unit = p.Unit,
                            Quantity = 1m,
                            BalanceQuantity = p.InStockQuantity > 0 ? p.InStockQuantity : 10m,
                            BalanceLocationID = locs[0].Id,
                            InStockLocationId = locs[1].Id,
                            LogLUDateTime = DateTime.Now,
                            LogLUBy = "seed"
                        }
                    ]
                };
                db.SerInvStockAdjs.Add(adj);
                await db.SaveChangesAsync();
            }
        }
        // Wave 12: Demo Ser_ServicePackage
        if (!await db.SerServicePackages.AnyAsync())
        {
            var svcItem = await db.SerMstServices.OrderBy(x => x.Id).FirstOrDefaultAsync();
            var partItem = await db.Parts.OrderBy(x => x.Id).FirstOrDefaultAsync();
            var pkg = new SerServicePackage
            {
                DealerCode = "VNN054",
                ServicePackageNo = "PKG-BD-5000",
                ServicePackageName = "Gói bảo dưỡng định kỳ 5.000 Km",
                TakingTime = 1.5m,
                Description = "Thay dầu nhớt, lọc dầu và kiểm tra tổng quát",
                Creator = "seed",
                IsPublicFlag = "1",
                IsUserBasePrice = "0",
                CreatedDate = DateTime.Now,
                CreatedBy = "seed",
                LogLUDateTime = DateTime.Now,
                LogLUBy = "seed"
            };
            if (svcItem != null)
            {
                pkg.ServiceItems.Add(new SerServicePackageServiceItem
                {
                    SerID = svcItem.Id,
                    SerCode = svcItem.SerCode,
                    SerName = svcItem.SerName,
                    Factor = 1m,
                    ActManHour = svcItem.StdManHour,
                    Price = svcItem.Price,
                    VAT = svcItem.VAT,
                    Amount = svcItem.Price,
                    ExpenseType = "ROREPAIR",
                    ROType = svcItem.ROType ?? "BDD",
                    FlagWarranty = "0",
                    LogLUDateTime = DateTime.Now,
                    LogLUBy = "seed"
                });
            }
            if (partItem != null)
            {
                pkg.PartItems.Add(new SerServicePackagePartItem
                {
                    PartID = partItem.Id,
                    PartCode = partItem.Code,
                    VieName = partItem.Name,
                    EngName = partItem.EngName,
                    Unit = partItem.Unit,
                    Factor = 1m,
                    Quantity = 1m,
                    Price = partItem.Price,
                    VAT = partItem.VAT,
                    Amount = partItem.Price,
                    ExpenseType = "ROREPAIR",
                    FlagInTST = partItem.FlagInTST,
                    LogLUDateTime = DateTime.Now,
                    LogLUBy = "seed"
                });
            }
            db.SerServicePackages.Add(pkg);
            await db.SaveChangesAsync();
        }
        // Wave 12: Demo Ser_InsuranceContract
        if (!await db.SerInsuranceContracts.AnyAsync())
        {
            var ins = await db.SerInsurances.OrderBy(x => x.Id).FirstOrDefaultAsync();
            db.SerInsuranceContracts.AddRange(
                new SerInsuranceContract
                {
                    DealerCode = "VNN054",
                    InContractNo = "HD-BV-2026-01",
                    InContractCode = "BV-2026-01",
                    StartDate = DateTime.Today.AddMonths(-1),
                    FinishDate = DateTime.Today.AddYears(1),
                    TypePayment = "1",
                    InsNo = ins?.InsNo ?? "BAOVIET",
                    InsVieName = ins?.InsVieName ?? "Bảo Việt",
                    PaymentLimit = 500000000m,
                    IsActive = "1",
                    CreatedDate = DateTime.Now,
                    CreatedBy = "seed",
                    LogLUDateTime = DateTime.Now,
                    LogLUBy = "seed"
                },
                new SerInsuranceContract
                {
                    DealerCode = "HN001",
                    InContractNo = "HD-PVI-2026-01",
                    InContractCode = "PVI-2026-01",
                    StartDate = DateTime.Today.AddMonths(-1),
                    FinishDate = DateTime.Today.AddYears(1),
                    TypePayment = "2",
                    InsNo = "PVI",
                    InsVieName = "Bảo hiểm PVI",
                    PaymentLimit = 300000000m,
                    IsActive = "1",
                    CreatedDate = DateTime.Now,
                    CreatedBy = "seed",
                    LogLUDateTime = DateTime.Now,
                    LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }
        // Wave 12: Demo Ser_CustomerGroup
        if (!await db.SerCustomerGroups.AnyAsync())
        {
            var cus = await db.Customers.OrderBy(x => x.Id).FirstOrDefaultAsync();
            var grp = new SerCustomerGroup
            {
                DealerCode = "VNN054",
                GroupNo = "KD-VIP01",
                GroupName = "Khách đoàn Vận tải Miền Bắc",
                Address = "Số 10 Giải Phóng, Hà Nội",
                TelePhone = "02436667777",
                TaxCode = "0101234567",
                Description = "Nhóm khách hàng doanh nghiệp ký hợp đồng bảo dưỡng đội xe",
                IsActive = "1",
                CreatedDate = DateTime.Now,
                CreatedBy = "seed",
                LogLUDateTime = DateTime.Now,
                LogLUBy = "seed"
            };
            if (cus != null)
            {
                grp.Customers.Add(new SerCustomerGroupCustomer
                {
                    GroupNo = grp.GroupNo,
                    CusID = cus.Id,
                    DealerCode = "VNN054",
                    CusName = cus.Name,
                    Address = cus.Address,
                    Mobile = cus.Mobile ?? cus.Phone,
                    Description = "Thành viên nòng cốt",
                    LogLUDateTime = DateTime.Now,
                    LogLUBy = "seed"
                });
            }
            db.SerCustomerGroups.Add(grp);
            await db.SaveChangesAsync();
        }
        // Wave 12: Demo Ser_AssignmentWork
        if (!await db.SerAssignmentWorks.AnyAsync())
        {
            var ro = await db.ROs.OrderBy(x => x.Id).FirstOrDefaultAsync();
            var eng = await db.SerEngineers.OrderBy(x => x.Id).FirstOrDefaultAsync();
            var cav = await db.SerCavities.OrderBy(x => x.Id).FirstOrDefaultAsync();
            if (ro != null)
            {
                var aw = new SerAssignmentWork
                {
                    ROID = ro.Id,
                    DealerCode = ro.DealerCode ?? "VNN054",
                    RONo = ro.Code,
                    PlateNo = ro.PlateNo,
                    FrameNo = ro.FrameNo,
                    ModelCode = ro.ModelCode,
                    ModelName = ro.ModelName,
                    SCCPlanStartDTime = DateTime.Now,
                    SCCPlanFinishDTime = DateTime.Now.AddHours(2),
                    SCCCavityID = cav?.Id ?? 1,
                    WorkTypeStart = "SCC",
                    CreateDTime = DateTime.Now,
                    CreateBy = "seed",
                    LogLUDateTime = DateTime.Now,
                    LogLUBy = "seed"
                };
                if (eng != null)
                {
                    aw.Engineers.Add(new SerAssignmentWorkEngineer
                    {
                        ROID = ro.Id,
                        DealerCode = aw.DealerCode,
                        EngineerID = eng.Id,
                        EngineerNo = eng.EngineerNo,
                        EngineerName = eng.EngineerName,
                        GroupRID = eng.GroupRID?.ToString(),
                        GroupRName = eng.GroupRName,
                        WorkType = "SCC",
                        LogLUDateTime = DateTime.Now,
                        LogLUBy = "seed"
                    });
                }
                db.SerAssignmentWorks.Add(aw);
                await db.SaveChangesAsync();
            }
        }
        // Wave 13: Demo TSTMstPartTypes
        if (!await db.TSTMstPartTypes.AnyAsync())
        {
            db.TSTMstPartTypes.AddRange(
                new TSTMstPartType { TypeCode = "PT_CH", TypeName = "Phụ tùng chính hãng", FlagActive = "1", LogLUDTime = DateTime.Now, LogLUBy = "seed" },
                new TSTMstPartType { TypeCode = "VT_TH", TypeName = "Vật tư tiêu hao", FlagActive = "1", LogLUDTime = DateTime.Now, LogLUBy = "seed" },
                new TSTMstPartType { TypeCode = "PK_OT", TypeName = "Phụ kiện ô tô", FlagActive = "1", LogLUDTime = DateTime.Now, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }
        // Wave 13: Demo TSTMstPartGroups
        if (!await db.TSTMstPartGroups.AnyAsync())
        {
            db.TSTMstPartGroups.AddRange(
                new TSTMstPartGroup { GroupCode = "DC", GroupName = "Động cơ & Lọc", FlagActive = "1", LogLUDTime = DateTime.Now, LogLUBy = "seed" },
                new TSTMstPartGroup { GroupCode = "GAM", GroupName = "Gầm & Phanh", FlagActive = "1", LogLUDTime = DateTime.Now, LogLUBy = "seed" },
                new TSTMstPartGroup { GroupCode = "DIEN", GroupName = "Điện & Điều hòa", FlagActive = "1", LogLUDTime = DateTime.Now, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }
        // Wave 13: Demo TSTMstParts
        if (!await db.TSTMstParts.AnyAsync())
        {
            var firstPart = await db.Parts.OrderBy(p => p.Id).FirstOrDefaultAsync();
            var sampleCode = firstPart?.Code ?? "26300-35505";
            db.TSTMstParts.AddRange(
                new TSTMstPart
                {
                    TSTPartCode = sampleCode, VieName = firstPart?.Name ?? "Lọc dầu động cơ", VieNameHTC = firstPart?.Name ?? "Lọc dầu động cơ",
                    EngName = "Engine Oil Filter", TypeCode = "PT_CH", TypeName = "Phụ tùng chính hãng", GroupCode = "DC", GroupName = "Động cơ & Lọc",
                    Unit = "Cái", TSTUnit = "Cái", TSTPrice = 180000m, TSTPriceBefore = 170000m, TSTCost = 135000m, TSTWarrantyPrice = 160000m,
                    VAT = 10m, MinOrderQuantity = 1m, DateEffect = DateTime.Today, LUDTime = DateTime.Now, LUBy = "seed", UpdateDateTime = DateTime.Now, UpdateBy = "seed", Remark = "Seed Wave 13"
                },
                new TSTMstPart
                {
                    TSTPartCode = "28113-H8100", VieName = "Lọc gió động cơ Accent", VieNameHTC = "Lọc gió động cơ Accent",
                    EngName = "Air Filter Element", TypeCode = "PT_CH", TypeName = "Phụ tùng chính hãng", GroupCode = "DC", GroupName = "Động cơ & Lọc",
                    Unit = "Cái", TSTUnit = "Cái", TSTPrice = 320000m, TSTPriceBefore = 300000m, TSTCost = 240000m, TSTWarrantyPrice = 290000m,
                    VAT = 10m, MinOrderQuantity = 2m, DateEffect = DateTime.Today, LUDTime = DateTime.Now, LUBy = "seed", UpdateDateTime = DateTime.Now, UpdateBy = "seed", Remark = "Seed Wave 13"
                },
                new TSTMstPart
                {
                    TSTPartCode = "58101-H6A00", VieName = "Má phanh trước", VieNameHTC = "Má phanh trước",
                    EngName = "Front Brake Pad Kit", TypeCode = "PT_CH", TypeName = "Phụ tùng chính hãng", GroupCode = "GAM", GroupName = "Gầm & Phanh",
                    Unit = "Bộ", TSTUnit = "Bộ", TSTPrice = 1250000m, TSTPriceBefore = 1200000m, TSTCost = 950000m, TSTWarrantyPrice = 1100000m,
                    VAT = 10m, MinOrderQuantity = 1m, DateEffect = DateTime.Today, LUDTime = DateTime.Now, LUBy = "seed", UpdateDateTime = DateTime.Now, UpdateBy = "seed", Remark = "Seed Wave 13"
                }
            );
            await db.SaveChangesAsync();
        }
        // Wave 13: Demo TSTMstExchangeUnits
        if (!await db.TSTMstExchangeUnits.AnyAsync())
        {
            db.TSTMstExchangeUnits.AddRange(
                new TSTMstExchangeUnit { TSTPartCode = "28113-H8100", VieName = "Lọc gió động cơ Accent", TSTUnit = "Hộp", DMSUnit = "Cái", ExchangeRate = 10m, LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new TSTMstExchangeUnit { TSTPartCode = "58101-H6A00", VieName = "Má phanh trước", TSTUnit = "Thùng", DMSUnit = "Bộ", ExchangeRate = 4m, LogLUDateTime = DateTime.Now, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }
        // Wave 13: Demo SerCusDebits (KH / BH / NCC) & SerPayments
        var cusSeed = await db.Customers.OrderBy(c => c.Id).FirstOrDefaultAsync();
        var roSeed = await db.ROs.OrderBy(r => r.Id).FirstOrDefaultAsync();
        var insSeed = await db.SerInsurances.OrderBy(i => i.Id).FirstOrDefaultAsync();
        var supSeed = await db.SerMstSuppliers.OrderBy(s => s.Id).FirstOrDefaultAsync();
        if (cusSeed != null && !await db.SerCusDebits.AnyAsync(d => d.DebitType == "1"))
        {
            db.SerCusDebits.Add(new SerCusDebit
            {
                DealerCode = "VNN054", CusId = cusSeed.Id, ROId = roSeed?.Id, RONo = roSeed?.Code, PlateNo = roSeed?.PlateNo,
                DebitAmount = 2500000m, DebitDate = DateTime.Today, DebitType = "1", Note = "Công nợ sửa chữa KH mẫu Wave 13",
                CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }
        if (insSeed != null && !await db.SerCusDebits.AnyAsync(d => d.DebitType == "2"))
        {
            db.SerCusDebits.Add(new SerCusDebit
            {
                DealerCode = insSeed.DealerCode ?? "VNN054", CusId = cusSeed?.Id ?? 0, ROId = roSeed?.Id, RONo = roSeed?.Code, PlateNo = roSeed?.PlateNo,
                InsNo = insSeed.InsNo, DebitAmount = 4200000m, DebitDate = DateTime.Today, DebitType = "2", Note = "Công nợ bảo hiểm mẫu Wave 13",
                CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }
        if (supSeed != null && !await db.SerCusDebits.AnyAsync(d => d.DebitType == "3"))
        {
            db.SerCusDebits.Add(new SerCusDebit
            {
                DealerCode = supSeed.DealerCode ?? "VNN054", CusId = 0, SupplierID = supSeed.Id, SupplierIDCode = supSeed.SupplierCode,
                StockInNo = "PN-VNN054-W13", DebitAmount = 3600000m, DebitDate = DateTime.Today, DebitType = "3", Note = "Công nợ NCC mẫu Wave 13",
                CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }
        if (!await db.SerPayments.AnyAsync())
        {
            var khDebit = await db.SerCusDebits.OrderBy(d => d.Id).FirstOrDefaultAsync(d => d.DebitType == "1" && d.DealerCode == "VNN054");
            var pm = new SerPayment
            {
                DealerCode = "VNN054", CusID = cusSeed?.Id ?? 1, PaymentNo = "PT-VNN054-261205-001", PaymentType = "1",
                PaymentAmount = 500000m, PayPersonName = cusSeed?.Name ?? "Nguyễn Văn A", PayPersonIDCardNo = "001090001234",
                PayDate = DateTime.Today, Note = "Thu một phần công nợ mẫu Wave 13", CreatedDate = DateTime.Now, CreatedBy = "seed",
                LogLUDateTime = DateTime.Now, LogLUBy = "seed"
            };
            if (khDebit != null)
            {
                pm.Details.Add(new SerPaymentDetail
                {
                    DealerCode = "VNN054", CusDebitID = khDebit.Id, PaymentDetailAmount = 500000m,
                    LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                });
            }
            db.SerPayments.Add(pm);
            await db.SaveChangesAsync();
        }

        // Wave 14: Demo SerCustomerCare24h / 72h / Bth / Mace
        if (!await db.SerCustomerCare24hs.AnyAsync())
        {
            db.SerCustomerCare24hs.AddRange(
                new SerCustomerCare24h
                {
                    DealerCode = "VNN054", CusID = 1, ROID = 1, CusName = "Nguyễn Văn An", CusSex = "Nam",
                    Address = "Thanh Trì, Hà Nội", Mobile = "0901234567", Email = "an.nv@demo.vn",
                    RONO = "RO-VNN054-001", CheckInDate = DateTime.Today.AddDays(-2), ActualDeliveryDate = DateTime.Today.AddDays(-1), FinishedDate = DateTime.Today.AddDays(-1),
                    PlateNo = "30A-12345", FrameNo = "RLHXXAC0000000001", TradeMarkCode = "HYUNDAI", ModelName = "Accent 1.4 AT",
                    LoaiDichVu = "Bảo dưỡng định kỳ", Status = "PEND", StatusText = "Chưa liên hệ",
                    CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                },
                new SerCustomerCare24h
                {
                    DealerCode = "VNN001", CusID = 2, ROID = 2, CusName = "Trần Thị Bình", CusSex = "Nữ",
                    Address = "Hoài Đức, Hà Nội", Mobile = "0902345678",
                    RONO = "RO-VNN001-001", CheckInDate = DateTime.Today.AddDays(-2), ActualDeliveryDate = DateTime.Today.AddDays(-1), FinishedDate = DateTime.Today.AddDays(-1),
                    PlateNo = "30F-99999", FrameNo = "KMHXXTC0000000002", TradeMarkCode = "HYUNDAI", ModelName = "Tucson",
                    LoaiDichVu = "Sửa chữa chung", Status = "PEND", StatusText = "Chưa liên hệ",
                    CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }
        if (!await db.SerCustomerCare72hs.AnyAsync())
        {
            db.SerCustomerCare72hs.AddRange(
                new SerCustomerCare72h
                {
                    DealerCode = "VNN054", CusID = 1, ROID = 1, CusName = "Nguyễn Văn An", CusSex = "Nam", Sex = "1",
                    Address = "Thanh Trì, Hà Nội", Mobile = "0901234567", RONo = "RO-VNN054-001",
                    CheckInDate = DateTime.Today.AddDays(-4), ActualDeliveryDate = DateTime.Today.AddDays(-3), FinishedDate = DateTime.Today.AddDays(-3),
                    PlateNo = "30A-12345", FrameNo = "RLHXXAC0000000001", TradeMarkCode = "HYUNDAI", ModelName = "Accent 1.4 AT",
                    LoaiDichVu = "Bảo dưỡng định kỳ", Status = "PEND", StatusText = "Chưa liên hệ",
                    CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                },
                new SerCustomerCare72h
                {
                    DealerCode = "VNN001", CusID = 2, ROID = 2, CusName = "Trần Thị Bình", CusSex = "Nữ", Sex = "0",
                    Address = "Hoài Đức, Hà Nội", Mobile = "0902345678", RONo = "RO-VNN001-001",
                    PlateNo = "30F-99999", FrameNo = "KMHXXTC0000000002", TradeMarkCode = "HYUNDAI", ModelName = "Tucson",
                    Status = "PEND", StatusText = "Chưa liên hệ", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }
        if (!await db.SerCustomerCareBths.AnyAsync())
        {
            db.SerCustomerCareBths.AddRange(
                new SerCustomerCareBth
                {
                    DealerCode = "VNN054", CusName = "Nguyễn Văn An", DateBth = DateTime.Today, Mobile = "0901234567",
                    Email = "an.nv@demo.vn", PlateNo = "30A-12345", FrameNo = "RLHXXAC0000000001", TradeMarkCode = "HYUNDAI", ModelName = "Accent 1.4 AT",
                    Status = "0", StatusText = "Chưa liên hệ", Remark = "Sinh nhật khách hàng thân thiết",
                    CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                },
                new SerCustomerCareBth
                {
                    DealerCode = "VNN001", CusName = "Trần Thị Bình", DateBth = DateTime.Today.AddDays(1), Mobile = "0902345678",
                    PlateNo = "30F-99999", FrameNo = "KMHXXTC0000000002", TradeMarkCode = "HYUNDAI", ModelName = "Tucson",
                    Status = "0", StatusText = "Chưa liên hệ", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }
        if (!await db.SerCustomerCareMaces.AnyAsync())
        {
            db.SerCustomerCareMaces.AddRange(
                new SerCustomerCareMace
                {
                    DealerCode = "VNN054", MaceType = "BD_10K", MaceTypeText = "Nhắc bảo dưỡng 10.000 Km", Km = 9800,
                    MaceRecomentDate = DateTime.Today.AddDays(5), CarID = 1, CusID = 1, ROID = 1,
                    CusName = "Nguyễn Văn An", Mobile = "0901234567", RONo = "RO-VNN054-001",
                    PlateNo = "30A-12345", FrameNo = "RLHXXAC0000000001", TradeMarkCode = "HYUNDAI", ModelName = "Accent 1.4 AT",
                    Status = "0", StatusText = "Chưa liên hệ", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                },
                new SerCustomerCareMace
                {
                    DealerCode = "VNN001", MaceType = "BD_20K", MaceTypeText = "Nhắc bảo dưỡng 20.000 Km", Km = 19500,
                    MaceRecomentDate = DateTime.Today.AddDays(7), CarID = 2, CusID = 2, ROID = 2,
                    CusName = "Trần Thị Bình", Mobile = "0902345678", RONo = "RO-VNN001-001",
                    PlateNo = "30F-99999", FrameNo = "KMHXXTC0000000002", TradeMarkCode = "HYUNDAI", ModelName = "Tucson",
                    Status = "0", StatusText = "Chưa liên hệ", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }

        // Wave 14: Demo Ser_Mst_FilePathVideo & Ser_Mst_ModelAudImage
        if (!await db.SerMstFilePathVideos.AnyAsync())
        {
            db.SerMstFilePathVideos.AddRange(
                new SerMstFilePathVideo
                {
                    FilePathVideoCode = "VID_RECEPTION_01", FilePathVideoName = "Hướng dẫn tiếp nhận xe 5 bước",
                    FilePathVideo = "/videos/reception-5step.mp4", FilePathAvatar = "/images/vid01.jpg",
                    FileFullPathAvatar = "/images/vid01.jpg", IdxView = 1, FlagActive = "1",
                    Remark = "Video chuẩn quy trình tiếp nhận", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                },
                new SerMstFilePathVideo
                {
                    FilePathVideoCode = "VID_MAINT_02", FilePathVideoName = "Quy trình bảo dưỡng nhanh 40 phút",
                    FilePathVideo = "/videos/express-maint.mp4", FilePathAvatar = "/images/vid02.jpg",
                    FileFullPathAvatar = "/images/vid02.jpg", IdxView = 2, FlagActive = "1",
                    Remark = "Video quy trình Express Maintenance", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }
        if (!await db.SerMstModelAudImages.AnyAsync())
        {
            db.SerMstModelAudImages.AddRange(
                new SerMstModelAudImage { ReceptionFAudType = "EXTERIOR", ModelCode = "ACCENT", FilePath = "/aud/accent-ext.png", Remark = "Góc nhìn ngoại thất Accent", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" },
                new SerMstModelAudImage { ReceptionFAudType = "INTERIOR", ModelCode = "TUCSON", FilePath = "/aud/tucson-int.png", Remark = "Khoang nội thất Tucson", FlagActive = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" });
            await db.SaveChangesAsync();
        }

        // Wave 14: Demo Ser_ReceptionF
        if (!await db.SerReceptionFs.AnyAsync())
        {
            db.SerReceptionFs.AddRange(
                new SerReceptionF
                {
                    ReceptionFNo = "PTN-VNN054-261205-001", DealerCode = "VNN054", mstd_DealerCode = "VNN054", mstd_DealerName = "Hyundai Giải Phóng",
                    ReceptionFStatus = "P", ReceptionFStatusName = "Tiếp nhận", CusID = 1, CarID = 1, Km = 15200, FuelLevel = "1/2",
                    CusRequest = "Kiểm tra phanh & bảo dưỡng 15.000 Km", BackRepairStatus = "0", LevelOfInspection = "C1",
                    PlateNo = "30A-12345", TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai", ModelID = "1", ModelName = "Accent 1.4 AT",
                    Frameno = "RLHXXAC0000000001", CusName = "Nguyễn Văn An", CusMobile = "0901234567",
                    CreatedDateTime = DateTime.Now, CreatedBy = "seed",
                    Details =
                    [
                        new SerReceptionFDtl { ReceptionFNo = "PTN-VNN054-261205-001", ReceptionFAudCode = "AUD01", ReceptionFAudType = "EXTERIOR", ReceptionFStatusDtl = "OK", ReceptionAudStatus = "1", LogLUDateTime = DateTime.Now, LogLUBy = "seed" }
                    ],
                    AttachFiles =
                    [
                        new SerReceptionFAttachFile { FileIndex = 1, ReceptionFNo = "PTN-VNN054-261205-001", ReceptionFileName = "truoc_xe.jpg", ReceptionFilePath = "/uploads/truoc_xe.jpg", ReceptionFileType = "IMAGE", LogLUDateTime = DateTime.Now, LogLUBy = "seed" }
                    ]
                },
                new SerReceptionF
                {
                    ReceptionFNo = "PTN-VNN001-261205-001", DealerCode = "VNN001", mstd_DealerCode = "VNN001", mstd_DealerName = "Hyundai Cầu Diễn",
                    ReceptionFStatus = "A", ReceptionFStatusName = "Giao xe", CusID = 2, CarID = 2, Km = 20100, FuelLevel = "3/4",
                    CusRequest = "Bảo dưỡng 20.000 Km", BackRepairStatus = "0", LevelOfInspection = "C2",
                    PlateNo = "30F-99999", TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai", ModelID = "2", ModelName = "Tucson",
                    Frameno = "KMHXXTC0000000002", CusName = "Trần Thị Bình", CusMobile = "0902345678", RONo = "RO-VNN001-001",
                    CreatedDateTime = DateTime.Now, CreatedBy = "seed", DeliveryDateTime = DateTime.Now, DeliveryBy = "seed"
                });
            await db.SaveChangesAsync();
        }

        // Wave 14: Demo Ser_Part_OO, Ser_Mst_Part_SP, SP_SharePart_Detail
        if (!await db.SerPartOOs.AnyAsync())
        {
            var firstPart = await db.Parts.OrderBy(p => p.Id).FirstOrDefaultAsync();
            db.SerPartOOs.AddRange(
                new SerPartOO
                {
                    DealerCode = "VNN054", PartID = firstPart?.Id ?? 1, PartCode = firstPart?.Code ?? "PT001",
                    VieName = firstPart?.Name ?? "Lọc dầu động cơ", SoLuongNo = 3m, SoLuongTra = 1m,
                    CVDV = "Nguyễn Hoàng Nam", OOPlateNo = "30A-12345", LoaiXe = "Accent 1.4 AT",
                    NgayDatHang = DateTime.Today.AddDays(-3), NgayVeDuKien = DateTime.Today.AddDays(2), NgayHenTra = DateTime.Today.AddDays(3),
                    GhiChu = "Khách đặt cọc trước", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                },
                new SerPartOO
                {
                    DealerCode = "VNN001", PartID = firstPart?.Id ?? 1, PartCode = firstPart?.Code ?? "PT001",
                    VieName = firstPart?.Name ?? "Lọc dầu động cơ", SoLuongNo = 2m, SoLuongTra = 0m,
                    CVDV = "Đỗ Minh Quân", OOPlateNo = "30F-99999", LoaiXe = "Tucson",
                    NgayDatHang = DateTime.Today.AddDays(-1), NgayVeDuKien = DateTime.Today.AddDays(4),
                    CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }
        if (!await db.SerMstPartSPs.AnyAsync())
        {
            var parts = await db.Parts.OrderBy(p => p.Id).Take(2).ToListAsync();
            var p1 = parts.FirstOrDefault();
            var p2 = parts.Skip(1).FirstOrDefault() ?? p1;
            db.SerMstPartSPs.AddRange(
                new SerMstPartSP
                {
                    DealerCode = "VNN054", PartID = p1?.Id ?? 1, PartCode = p1?.Code ?? "PT001", VieName = p1?.Name ?? "Lọc dầu động cơ",
                    InStockQuantity = 25m, MinQuantity = 5m, KLuanChuyen = 120, MaxStockInDate = DateTime.Today.AddDays(-130),
                    MaxStockOutDate = DateTime.Today.AddDays(-120), SSPDQuantityShare = 4m, QuantityShare = 4m, Unit = p1?.Unit ?? "Cái",
                    Remark = "Chậm luân chuyển > 90 ngày", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                },
                new SerMstPartSP
                {
                    DealerCode = "VNN001", PartID = (p2?.Id ?? 1) + 100, PartCode = "PT_SP_002", VieName = "Má phanh sau Tucson",
                    InStockQuantity = 12m, MinQuantity = 2m, KLuanChuyen = 150, MaxStockInDate = DateTime.Today.AddDays(-160),
                    MaxStockOutDate = DateTime.Today.AddDays(-150), SSPDQuantityShare = 2m, QuantityShare = 2m, Unit = "Bộ",
                    Remark = "Đề xuất chia sẻ", CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }
        if (!await db.SPSharePartDetails.AnyAsync())
        {
            var firstSp = await db.SerMstPartSPs.OrderBy(x => x.Id).FirstOrDefaultAsync();
            db.SPSharePartDetails.AddRange(
                new SPSharePartDetail
                {
                    SharePartID = 1, PartID = firstSp?.PartID ?? 1, PartCode = firstSp?.PartCode ?? "PT001",
                    VieName = firstSp?.VieName ?? "Lọc dầu động cơ", Unit = firstSp?.Unit ?? "Cái", QuantityShare = 4m,
                    DealerCode = "VNN054", DealerName = "Hyundai Giải Phóng", SOPrice = 180000m,
                    InStockQuantity = 25m, MinQuantity = 5m, Remark = "Chia sẻ giữa các đại lý miền Bắc",
                    CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                },
                new SPSharePartDetail
                {
                    SharePartID = 2, PartID = (firstSp?.PartID ?? 1) + 100, PartCode = "PT_SP_002",
                    VieName = "Má phanh sau Tucson", Unit = "Bộ", QuantityShare = 2m,
                    DealerCode = "VNN001", DealerName = "Hyundai Cầu Diễn", SOPrice = 950000m,
                    InStockQuantity = 12m, MinQuantity = 2m, Remark = "Chia sẻ khu vực Hà Nội",
                    CreatedDate = DateTime.Now, CreatedBy = "seed", LogLUDateTime = DateTime.Now, LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }
        // Wave 15: Demo SerROHistory, SerInvStockOutOrderStockOut, TSTPart (MstProductLookup*, ShpShippingNoteDtl)
        if (!await db.SerROHistories.AnyAsync())
        {
            var ros = await db.ROs.OrderBy(r => r.Id).Take(2).ToListAsync();
            var ro1 = ros.FirstOrDefault();
            var ro2 = ros.Skip(1).FirstOrDefault();
            db.SerROHistories.AddRange(
                new SerROHistory
                {
                    DealerCode = ro1?.DealerCode ?? "VNN054", ROID = ro1?.Id ?? 1, RONo = ro1?.Code ?? "RO-001",
                    Status = "REJ", HistoryDate = DateTime.Now.AddDays(-2), Note = "Khách đổi lịch hẹn bảo dưỡng",
                    CreatedBy = "seed", CreatedDate = DateTime.Now.AddDays(-2)
                },
                new SerROHistory
                {
                    DealerCode = "VNN001", ROID = (ro2?.Id ?? 2) + 50, RONo = "RO-VNN001-REJ",
                    Status = "REJ", HistoryDate = DateTime.Now.AddDays(-1), Note = "Đại lý VNN001 hủy báo giá",
                    CreatedBy = "seed", CreatedDate = DateTime.Now.AddDays(-1)
                });
            await db.SaveChangesAsync();
        }
        if (!await db.SerInvStockOutOrderStockOuts.AnyAsync())
        {
            var ro1 = await db.ROs.OrderBy(r => r.Id).FirstOrDefaultAsync();
            var soo1 = await db.SerInvStockOutOrders.OrderBy(s => s.Id).FirstOrDefaultAsync();
            db.SerInvStockOutOrderStockOuts.AddRange(
                new SerInvStockOutOrderStockOut
                {
                    DealerCode = ro1?.DealerCode ?? "VNN054", ROID = ro1?.Id ?? 1,
                    StockOutOrderID = soo1?.Id ?? 1, StockOutOrderNo = soo1?.StockOutOrderNo ?? "SOO-001",
                    StockOutID = 1, StockOutNo = "SO-VNN054-001", CreatedBy = "seed", CreatedDate = DateTime.Now
                },
                new SerInvStockOutOrderStockOut
                {
                    DealerCode = "VNN001", ROID = 999,
                    StockOutOrderID = 999, StockOutOrderNo = "SOO-VNN001-999",
                    StockOutID = 999, StockOutNo = "SO-VNN001-999", CreatedBy = "seed", CreatedDate = DateTime.Now
                });
            await db.SaveChangesAsync();
        }
        if (!await db.MstProductLookups.AnyAsync())
        {
            db.MstProductLookups.AddRange(
                new MstProductLookup
                {
                    ProductCodeUser = "26300-35505", ProductName = "Lọc dầu động cơ Hyundai",
                    UnitCode = "CAI", UnitName = "Cái", QtyOrderMin = 5m, VATRate = 10m,
                    Remark = "Phụ tùng bảo dưỡng định kỳ", ProductCodeUserOld = "26300-35504", ProductCodeUserNew = "26300-35505", CarType = "Accent/Elantra"
                },
                new MstProductLookup
                {
                    ProductCodeUser = "58101-F2A10", ProductName = "Má phanh trước Elantra",
                    UnitCode = "BO", UnitName = "Bộ", QtyOrderMin = 2m, VATRate = 10m,
                    Remark = "Hàng chính hãng Mobis", ProductCodeUserOld = "", ProductCodeUserNew = "", CarType = "Elantra"
                });
            await db.SaveChangesAsync();
        }
        if (!await db.MstProductLookupPrices.AnyAsync())
        {
            db.MstProductLookupPrices.AddRange(
                new MstProductLookupPrice { ProductCodeUser = "26300-35505", OrderType = "VOR", OrderTypeName = "Đơn khẩn", ChannelCode = "DMS", PriceBeforeVAT = 145000m },
                new MstProductLookupPrice { ProductCodeUser = "26300-35505", OrderType = "STK", OrderTypeName = "Đơn tồn kho", ChannelCode = "DMS", PriceBeforeVAT = 138000m },
                new MstProductLookupPrice { ProductCodeUser = "58101-F2A10", OrderType = "STK", OrderTypeName = "Đơn tồn kho", ChannelCode = "DMS", PriceBeforeVAT = 1120000m });
            await db.SaveChangesAsync();
        }
        if (!await db.MstProductLookupInvs.AnyAsync())
        {
            db.MstProductLookupInvs.AddRange(
                new MstProductLookupInv { ProductCodeUser = "26300-35505", QtyDA = 120m, QtyCM = 45m, QtyHM = 88m },
                new MstProductLookupInv { ProductCodeUser = "58101-F2A10", QtyDA = 30m, QtyCM = 12m, QtyHM = 25m });
            await db.SaveChangesAsync();
        }
        if (!await db.ShpShippingNoteDtls.AnyAsync())
        {
            db.ShpShippingNoteDtls.AddRange(
                new ShpShippingNoteDtl
                {
                    ProductCodeUser = "26300-35505", ProductName = "Lọc dầu động cơ Hyundai", UnitCode = "CAI", UnitName = "Cái",
                    VATRate = 10m, ShpNoteNo = "SHP-2026-001", PackageCode = "PKG-01", ProductCode = "26300-35505",
                    OrderDLNoSys = "ORD-SYS-001", OrderDLNo = "ORD-VNN054-001", Quantity = 10m, IF_InvOutNo = "XK-HTC-001",
                    VATRateCode = "VAT10", ActualReceiptDTimeUTC = DateTime.Today.AddDays(-2), UPAfterDC = 138000m,
                    TPAfterDC = 1380000m, ValVAT = 138000m, TPAfterVAT = 1518000m, ApprDTimeUTC = DateTime.Today.AddDays(-3),
                    DealerCode = "VNN054", DealerName = "Hyundai Giải Phóng", PartID = 1, BalanceLocationCode = "KHO-A1", BalanceLocationID = 1
                },
                new ShpShippingNoteDtl
                {
                    ProductCodeUser = "58101-F2A10", ProductName = "Má phanh trước Elantra", UnitCode = "BO", UnitName = "Bộ",
                    VATRate = 10m, ShpNoteNo = "SHP-2026-002", PackageCode = "PKG-02", ProductCode = "58101-F2A10",
                    OrderDLNoSys = "ORD-SYS-002", OrderDLNo = "ORD-VNN001-002", Quantity = 4m, IF_InvOutNo = "XK-HTC-002",
                    VATRateCode = "VAT10", ActualReceiptDTimeUTC = DateTime.Today.AddDays(-1), UPAfterDC = 1120000m,
                    TPAfterDC = 4480000m, ValVAT = 448000m, TPAfterVAT = 4928000m, ApprDTimeUTC = DateTime.Today.AddDays(-2),
                    DealerCode = "VNN001", DealerName = "Hyundai Cầu Diễn", PartID = 2, BalanceLocationCode = "KHO-B1", BalanceLocationID = 2
                });
            await db.SaveChangesAsync();
        }
        // Wave 16: 14 mẫu in RepairOrder (TempPrintType) + 3 BCBH ACCE mẫu (CKD / SOLATI / HTMV)
        var serRoPrintSpecs = new (string code, string name)[]
        {
            ("SERROPRINT", "In Lệnh sửa chữa (RO)"),
            ("SERROPDIFONT", "In Phiếu PDI"),
            ("SERROPHIEUTIEUCHANDOAN", "Phiếu điều tra tiền chẩn đoán"),
            ("SERROPHIEUCHECKSHEETBAODUONG", "CheckSheet Bảo dưỡng"),
            ("SERROPHIEUCHECKSHEETBAODUONGEV", "Phiếu checksheet bảo dưỡng định kỳ EV"),
            ("SERROKTCLDONGCO", "Phiếu KT chất lượng đại tu động cơ"),
            ("SERROKTCLDTHOPSO", "Phiếu KT chất lượng đại tu hộp số"),
            ("SERROKTCBDSCC", "Phiếu kiểm tra cuối bảo dưỡng / SCC"),
            ("SERROKTCBDSCCEV", "Phiếu kiểm tra cuối SCC EV"),
            ("SERROKTCLBODY", "Phiếu KT chất lượng sửa chữa đồng sơn"),
            ("SERROBANGKTCLXXBM01", "Bảng KTCLXX (BM.01)"),
            ("SERROBANGKTCLXXBM02", "Bảng KTCLXX (BM.02)"),
            ("SERROBANGKTCLXXBM03", "Bảng KTCLXX (BM.03)"),
            ("SERROBANGKTCLXXEV", "Bảng KTCLXX EV")
        };
        var existingPrintTypes = (await db.MstTempPrintTypes.AsNoTracking().Select(t => t.TempPrintType).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var addedPrintTypes = false;
        foreach (var (code, name) in serRoPrintSpecs)
        {
            if (existingPrintTypes.Add(code))
            {
                db.MstTempPrintTypes.Add(new MstTempPrintType
                {
                    TempPrintType = code, DealerCode = "VNN054", TempPrintName = name,
                    Remark = "Mẫu in 1:1 RepairOrderController", FlagActive = "1", LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed"
                });
                addedPrintTypes = true;
            }
        }
        if (addedPrintTypes) await db.SaveChangesAsync();

        var existingFormPrints = (await db.DlrMstDealerContractFormPrints.AsNoTracking().Select(t => t.TempPrint).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var addedFormPrints = false;
        foreach (var (code, name) in serRoPrintSpecs)
        {
            var tp = $"TP-VNN054-{code}";
            if (existingFormPrints.Add(tp))
            {
                db.DlrMstDealerContractFormPrints.Add(new DlrMstDealerContractFormPrint
                {
                    TempPrint = tp, DealerCode = "VNN054", TempPrintType = code, TempPrintName = name,
                    TempPrintBody = $"{{\"outputFormat\":\"pdf\",\"report\":{{\"title\":\"{name}\"}}}}",
                    CreateDTimeUTC = DateTime.UtcNow, CreateBy = "seed", Remark = "Seed Wave 16 RepairOrder",
                    FlagActive = "1", LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed"
                });
                addedFormPrints = true;
            }
        }
        if (addedFormPrints) await db.SaveChangesAsync();

        if (!await db.SerROWarrantyReports.AnyAsync())
        {
            var now = DateTime.Now;
            var wrCkd = new SerROWarrantyReport
            {
                ROWNo = "WR-VNN054-CKD-001", DealerCode = "VNN054", ROId = 9001, RONo = "RO-CKD-9001",
                Creator = "CVDV Nam", CreatorName = "Nguyễn Văn Nam", CreatedDate = now.AddDays(-5), CreatedBy = "seed",
                Assistant = "CVDV Nam", CusId = 1, CusName = "Nguyễn Văn An", CusAddress = "12 Láng Hạ, Hà Nội", CusTel = "0901111111",
                CarId = 1, FrameNo = "RLHXXAC0010009001", PlateNo = "30A-123.45", ModelName = "Hyundai Accent 2022",
                WarrantyRegistrationDate = now.AddYears(-1).Date, CheckInDate = now.AddDays(-6), StartDate = now.AddDays(-6), FinishedDate = now.AddDays(-5),
                CusRequest = "Tiếng kêu bất thường cầu trước", CarStatus = "Thay rotuyn bảo hành", Km = 25400,
                NaturalCode = "N01", CauseCode = "C01", WarrantyStatus = SerWarrantyStatusCode.Accepted,
                ROWTID = "8", ROWTypeCode = "SB", ROWTypeName = "Bảo hành xe sau bán", ROWTypeDtlCode = "W", ROWTypeDtlName = "Báo cáo bảo hành thông thường",
                ErrorCodePN = "PN03", ErrorNamePN = "Tiếng ồn bất thường gầm / phanh", ErrorCodeCD = "CD03", ErrorNameCD = "Mòn cơ khí bất thường",
                FlagReadySend = "1", ApprovedDate = now.AddDays(-4), ApprovedBy = "htc-admin", SyncHMCDateTime = now.AddDays(-3),
                HMCApiStatus = "1", ClmRcptNo = "CLM-CKD-9001", HTCROWNo = "HTC-BH-CKD-001", TotalAmount = 1397000m,
                ServiceItems = [new SerROWarrantyReportServiceItem { ROWNo = "WR-VNN054-CKD-001", ROId = 9001, SerId = "SV01", SerCode = "SCBH01", SerName = "Kiểm tra & thay thế rotuyn BH", Factor = 1m, Price = 550000m, VAT = 10m, Amount = 605000m, WarrantyStatus = SerWarrantyStatusCode.Accepted }],
                PartItems = [new SerROWarrantyReportPartItem { ROWNo = "WR-VNN054-CKD-001", ROId = 9001, PartId = 1, PartCode = "54830-H6000", VieName = "Thanh cân bằng trước", Unit = "cái", Quantity = 1m, Need = 1m, Factor = 1m, Price = 720000m, VAT = 10m, Amount = 792000m, WarrantyStatus = SerWarrantyStatusCode.Accepted, FlagMainPart = "1", ROWPartType = "PTC" }],
                Transactions = [new SerROWarrantyReportTransaction { ROWNo = "WR-VNN054-CKD-001", Creator = "htc-admin", CreatedDate = now.AddDays(-4), CurrentStatus = SerWarrantyStatusCode.Accepted, Note = "HTC chấp thuận BH CKD" }]
            };
            var wrSolati = new SerROWarrantyReport
            {
                ROWNo = "WR-VNN054-SOL-002", DealerCode = "VNN054", ROId = 9002, RONo = "RO-SOL-9002",
                Creator = "CVDV Nam", CreatorName = "Nguyễn Văn Nam", CreatedDate = now.AddDays(-3), CreatedBy = "seed",
                Assistant = "CVDV Nam", CusId = 1, CusName = "Công ty Vận tải An Bình", CusAddress = "10 Giải Phóng, Hà Nội", CusTel = "0903333333",
                CarId = 1, FrameNo = "RLHSOLATI00009002", PlateNo = "29D-888.99", ModelName = "Hyundai SOLATI H350",
                WarrantyRegistrationDate = now.AddMonths(-10).Date, CheckInDate = now.AddDays(-4), StartDate = now.AddDays(-4), FinishedDate = now.AddDays(-3),
                CusRequest = "Điều hòa khoang khách kém mát", CarStatus = "Hỏng lốc điều hòa SOLATI", Km = 42000,
                NaturalCode = "N02", CauseCode = "C02", WarrantyStatus = SerWarrantyStatusCode.Accepted,
                ROWTID = "8", ROWTypeCode = "SB", ROWTypeName = "Bảo hành xe sau bán", ROWTypeDtlCode = "W", ROWTypeDtlName = "Báo cáo bảo hành thông thường",
                ErrorCodePN = "PN02", ErrorNamePN = "Hệ thống điều hòa không mát", ErrorCodeCD = "CD02", ErrorNameCD = "Rò rỉ van / hở gioăng làm kín",
                FlagReadySend = "1", ApprovedDate = now.AddDays(-2), ApprovedBy = "htc-admin", SyncHMCDateTime = now.AddDays(-1),
                HMCApiStatus = "1", ClmRcptNo = "CLM-SOL-9002", HTCROWNo = "HTC-BH-SOL-002", TotalAmount = 2500000m,
                ServiceItems = [new SerROWarrantyReportServiceItem { ROWNo = "WR-VNN054-SOL-002", ROId = 9002, SerId = "SV01", SerCode = "SCBH02", SerName = "Thay lốc điều hòa SOLATI", Factor = 1m, Price = 1000000m, VAT = 10m, Amount = 1100000m, WarrantyStatus = SerWarrantyStatusCode.Accepted }],
                PartItems = [new SerROWarrantyReportPartItem { ROWNo = "WR-VNN054-SOL-002", ROId = 9002, PartId = 2, PartCode = "97701-59000", VieName = "Lốc điều hòa SOLATI", Unit = "cái", Quantity = 1m, Need = 1m, Factor = 1m, Price = 1272727m, VAT = 10m, Amount = 1400000m, WarrantyStatus = SerWarrantyStatusCode.Accepted, FlagMainPart = "1", ROWPartType = "PTC" }],
                Transactions = [new SerROWarrantyReportTransaction { ROWNo = "WR-VNN054-SOL-002", Creator = "htc-admin", CreatedDate = now.AddDays(-2), CurrentStatus = SerWarrantyStatusCode.Accepted, Note = "HTC chấp thuận BH SOLATI" }]
            };
            var wrHtmv = new SerROWarrantyReport
            {
                ROWNo = "WR-VNN001-HTMV-003", DealerCode = "VNN001", ROId = 9003, RONo = "RO-HTMV-9003",
                Creator = "CVDV Quân", CreatorName = "Đỗ Minh Quân", CreatedDate = now.AddDays(-2), CreatedBy = "seed",
                Assistant = "CVDV Quân", CusId = 2, CusName = "Trần Thị Bình", CusAddress = "Hoài Đức, Hà Nội", CusTel = "0902222222",
                CarId = 2, FrameNo = "RLHHTMV0000009003", PlateNo = "29C-555.66", ModelName = "Hyundai HTMV Porter H150",
                WarrantyRegistrationDate = now.AddMonths(-8).Date, CheckInDate = now.AddDays(-3), StartDate = now.AddDays(-3), FinishedDate = now.AddDays(-2),
                CusRequest = "Đèn báo động cơ sáng khi tăng tốc", CarStatus = "Lỗi cảm biến lưu lượng khí nạp HTMV", Km = 18500,
                NaturalCode = "N03", CauseCode = "C03", WarrantyStatus = SerWarrantyStatusCode.Accepted,
                ROWTID = "8", ROWTypeCode = "SB", ROWTypeName = "Bảo hành xe sau bán", ROWTypeDtlCode = "W", ROWTypeDtlName = "Báo cáo bảo hành thông thường",
                ErrorCodePN = "PN01", ErrorNamePN = "Động cơ rung giật / khó nổ", ErrorCodeCD = "CD01", ErrorNameCD = "Lỗi cảm biến",
                FlagReadySend = "1", ApprovedDate = now.AddDays(-1), ApprovedBy = "htc-admin", SyncHMCDateTime = now.AddDays(-1),
                HMCApiStatus = "2", ClmRcptNo = "CLM-HTMV-9003", HTCROWNo = "HTC-BH-HTMV-003", TotalAmount = 1850000m,
                ServiceItems = [new SerROWarrantyReportServiceItem { ROWNo = "WR-VNN001-HTMV-003", ROId = 9003, SerId = "SV01", SerCode = "SCBH03", SerName = "Kiểm tra & thay cảm biến khí nạp HTMV", Factor = 1m, Price = 500000m, VAT = 10m, Amount = 550000m, WarrantyStatus = SerWarrantyStatusCode.Accepted }],
                PartItems = [new SerROWarrantyReportPartItem { ROWNo = "WR-VNN001-HTMV-003", ROId = 9003, PartId = 3, PartCode = "28164-4A000", VieName = "Cảm biến lưu lượng khí nạp", Unit = "cái", Quantity = 1m, Need = 1m, Factor = 1m, Price = 1181818m, VAT = 10m, Amount = 1300000m, WarrantyStatus = SerWarrantyStatusCode.Accepted, FlagMainPart = "1", ROWPartType = "PTC" }],
                Transactions = [new SerROWarrantyReportTransaction { ROWNo = "WR-VNN001-HTMV-003", Creator = "htc-admin", CreatedDate = now.AddDays(-1), CurrentStatus = SerWarrantyStatusCode.Accepted, Note = "HTC chấp thuận BH HTMV" }]
            };
            db.SerROWarrantyReports.AddRange(wrCkd, wrSolati, wrHtmv);
            await db.SaveChangesAsync();
        }

        await SeedRichVietnameseEnterpriseDataAsync(db);
    }

    /// <summary>
    /// Bổ sung dữ liệu mẫu doanh nghiệp Việt Nam phong phú, idempotent (an toàn cho cả Neon Postgres &amp; SQLite):
    /// 14+ khách hàng &amp; xe biển số 30K/51K/29E/43A, 16 phụ tùng &amp; 16 công việc, 14+ lệnh sửa chữa đa trạng thái,
    /// 9 lịch hẹn, 6 phiếu nhập kho, 6 phiếu xuất kho và 6 hồ sơ bảo hành.
    /// </summary>
    private static async Task SeedRichVietnameseEnterpriseDataAsync(AppDbContext db)
    {
        var now = DateTime.Now;
        var today = DateTime.Today;

        // 1. Bổ sung 12 khách hàng & xe Hyundai biển số Việt Nam thực tế (tổng 14 khách & 14 xe)
        var existingCusCodes = (await db.Customers.AsNoTracking().Select(c => c.Code).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingPlates = (await db.Cars.AsNoTracking().Select(c => c.Plate).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var customerCarSpecs = new (string Code, string Name, string Phone, string Address, string DealerCode, string ProvinceCode, string ProvinceName, string Plate, string Model, string ModelId, string ModelCode, int Year, string Vin, string Color, int Km)[]
        {
            ("KH0003", "Phạm Minh Tuấn", "0912386688", "88 Giải Phóng, Hoàng Mai, Hà Nội", "VNN054", "01", "Hà Nội", "30K-386.68", "Hyundai SantaFe 2.2D Premium", "SANTAFE", "SF24", 2024, "KMHSF81ABRU000301", "BLK", 18500),
            ("KH0004", "Lê Thị Thu Hà", "0983512890", "215 Nguyễn Xiển, Thanh Xuân, Hà Nội", "VNN054", "01", "Hà Nội", "30K-512.89", "Hyundai Creta 1.5 Đặc biệt", "CRETA", "CR24", 2024, "MHHCR81BARU000402", "WHT", 12400),
            ("KH0005", "Nguyễn Quốc Khánh", "0903745210", "120 Điện Biên Phủ, Bình Thạnh, TP.HCM", "VNN054", "79", "TP. Hồ Chí Minh", "51K-745.21", "Hyundai Stargazer X 2024", "STARGAZER", "SG24", 2024, "MHHSG81BBRU000503", "SLV", 9800),
            ("KH0006", "Vũ Hoàng Long", "0918892340", "42 Lê Văn Lương, Cầu Giấy, Hà Nội", "VNN054", "01", "Hà Nội", "30K-668.19", "Hyundai Palisade Exclusive", "PALISADE", "PL24", 2024, "KMHPL81CDRU000604", "GRY", 14200),
            ("KH0007", "Đỗ Ngọc Ánh", "0934892345", "305 Cộng Hòa, Tân Bình, TP.HCM", "VNN054", "79", "TP. Hồ Chí Minh", "51K-892.34", "Hyundai Elantra 2.0 N-Line", "ELANTRA", "EL23", 2023, "RLHEL41CARU000705", "RED", 28900),
            ("KH0008", "Công ty CP Vận tải Đông Đô", "0904234560", "KCN Ngọc Hồi, Thanh Trì, Hà Nội", "VNN054", "01", "Hà Nội", "30K-234.56", "Hyundai Custin 2.0T Cao cấp", "CUSTIN", "CT24", 2024, "RLHCT81DDRU000806", "BLK", 36200),
            ("KH0009", "Hoàng Văn Dũng", "0979909451", "18 Kim Đồng, Giáp Bát, Hà Nội", "VNN054", "01", "Hà Nội", "30K-909.45", "Hyundai Ioniq 5 Prestige", "IONIQ5", "IQ24", 2024, "KMHIQ81EFRU000907", "SLV", 7600),
            ("KH0010", "Trịnh Bảo Ngọc", "0908418770", "64 Nguyễn Thị Minh Khai, Q.3, TP.HCM", "VNN054", "79", "TP. Hồ Chí Minh", "51K-418.77", "Hyundai Venue 1.0 T-GDi", "VENUE", "VN24", 2024, "MHHVN81GGRU001008", "BLU", 6300),
            ("KH0011", "Bùi Tiến Đạt", "0915175880", "155 Minh Khai, Hai Bà Trưng, Hà Nội", "VNN054", "01", "Hà Nội", "30K-175.88", "Hyundai Accent 1.5 AT Đặc biệt", "ACCENT", "AC24", 2024, "RLHAC41HHRU001109", "WHT", 11200),
            ("KH0012", "Nguyễn Thanh Hải", "0905562900", "92 Nguyễn Văn Linh, Hải Châu, Đà Nẵng", "VNN054", "48", "Đà Nẵng", "43A-562.90", "Hyundai Grand i10 Sedan", "I10", "I1023", 2023, "RLHI141JJRU001210", "SLV", 31500),
            ("KH0013", "Ngô Đức Trọng", "0916440120", "76 Hồ Tùng Mậu, Nam Từ Liêm, Hà Nội", "VNN001", "01", "Hà Nội", "30K-440.12", "Hyundai Tucson 1.6 Turbo", "TUCSON", "TC24", 2024, "RLHTC81KKRU001311", "WHT", 19800),
            ("KH0014", "Công ty TNHH Du lịch Phương Nam", "0909618990", "210 Pasteur, Quận 3, TP.HCM", "VNN001", "79", "TP. Hồ Chí Minh", "51K-618.99", "Hyundai Solati H350 Limousine", "SOLATI", "SL24", 2024, "RLHSL81LLRU001412", "BLK", 44500)
        };

        var newCustomers = new List<Customer>();
        foreach (var sp in customerCarSpecs)
        {
            if (existingCusCodes.Contains(sp.Code) || existingPlates.Contains(sp.Plate)) continue;
            newCustomers.Add(new Customer
            {
                Code = sp.Code, Name = sp.Name, Phone = sp.Phone, Mobile = sp.Phone,
                Email = $"{sp.Code.ToLowerInvariant()}@hyundai-khachhang.vn",
                Address = sp.Address, DealerCode = sp.DealerCode,
                Sex = "1", ProvinceCode = sp.ProvinceCode, ProvinceName = sp.ProvinceName,
                CusPersonType = sp.Name.StartsWith("Công ty") ? "2" : "1", IsContact = "1", IsActive = "1", CreatedBy = "seed",
                Cars =
                [
                    new Car
                    {
                        Plate = sp.Plate, Model = sp.Model, ModelID = sp.ModelId, ModelCode = sp.ModelCode,
                        TradeMarkCode = "HYUNDAI", TradeMarkName = "Hyundai", Year = sp.Year, Vin = sp.Vin,
                        EngineNo = $"G4{sp.ModelCode}99", Color = sp.Color, CurrentKm = sp.Km,
                        DealerCode = sp.DealerCode, FlagPlateNo = "1", IsActive = "1", CreatedBy = "seed",
                        WarrantyRegistrationDate = today.AddYears(-1), WarrantyExpiresDate = today.AddYears(4)
                    }
                ]
            });
        }
        if (newCustomers.Count > 0)
        {
            db.Customers.AddRange(newCustomers);
            await db.SaveChangesAsync();
        }

        // 2. Bổ sung phụ tùng lên 16+ mã & công việc lên 16+ mã
        var existingParts = (await db.Parts.AsNoTracking().Select(p => p.Code).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var partSpecs = new (string Code, string Name, string EngName, string Unit, decimal Price, decimal Cost, decimal Vat, int Qty, int MinQty, string GroupId, string GroupName, string TypeId, string TypeName, string Loc, string Model)[]
        {
            ("PT006", "Lọc gió điều hòa than hoạt tính", "Cabin Air Filter Carbon", "cái", 320000m, 220000m, 10m, 28, 8, "PG01", "Phụ tùng chính hãng", "PT01", "Phụ tùng bảo dưỡng", "K1-B02", "Accent/Creta/Tucson"),
            ("PT007", "Dầu hộp số tự động ATF SP-IV (4L)", "Hyundai ATF SP-IV 4L", "can", 980000m, 720000m, 10m, 18, 6, "PG02", "Dầu nhớt & Hóa chất", "PT01", "Phụ tùng bảo dưỡng", "K1-A03", "All AT"),
            ("PT008", "Nước làm mát động cơ Hyundai (2L)", "Hyundai Genuine Coolant 2L", "can", 260000m, 180000m, 10m, 35, 10, "PG02", "Dầu nhớt & Hóa chất", "PT01", "Phụ tùng bảo dưỡng", "K1-A04", "All"),
            ("PT009", "Đĩa phanh trước Tucson/SantaFe", "Front Brake Disc Rotor", "cái", 1650000m, 1220000m, 10m, 14, 4, "PG01", "Phụ tùng chính hãng", "PT02", "Phụ tùng sửa chữa chung", "K2-A02", "Tucson/SantaFe"),
            ("PT010", "Chổi gạt mưa trước chính hãng", "Front Wiper Blade Set", "bộ", 420000m, 290000m, 10m, 24, 8, "PG03", "Phụ kiện & Đồ chơi", "PT01", "Phụ tùng bảo dưỡng", "K1-D01", "Accent/Elantra/Creta"),
            ("PT011", "Dây curoa tổng Elantra/Accent", "Drive V-Ribbed Belt", "sợi", 490000m, 340000m, 10m, 16, 5, "PG01", "Phụ tùng chính hãng", "PT02", "Phụ tùng sửa chữa chung", "K2-B01", "Accent/Elantra"),
            ("PT012", "Bình ắc quy Hyundai 12V-60Ah", "Battery 12V 60Ah Genuine", "bình", 2150000m, 1680000m, 10m, 10, 4, "PG01", "Phụ tùng chính hãng", "PT02", "Phụ tùng sửa chữa chung", "K2-C01", "Accent/Creta/Tucson"),
            ("PT013", "Lọc nhiên liệu SantaFe Diesel", "Fuel Filter Cartridge Diesel", "cái", 740000m, 530000m, 10m, 20, 6, "PG01", "Phụ tùng chính hãng", "PT01", "Phụ tùng bảo dưỡng", "K1-B03", "SantaFe/Palisade"),
            ("PT014", "Má phanh sau Creta/Accent", "Rear Brake Pad Kit", "bộ", 790000m, 560000m, 10m, 15, 5, "PG01", "Phụ tùng chính hãng", "PT02", "Phụ tùng sửa chữa chung", "K2-A03", "Accent/Creta"),
            ("PT015", "Dung dịch vệ sinh kim phun GDI", "Fuel Injector Cleaner", "chai", 290000m, 195000m, 10m, 45, 12, "PG02", "Dầu nhớt & Hóa chất", "PT01", "Phụ tùng bảo dưỡng", "K1-A05", "All"),
            ("PT016", "Cảm biến áp suất lốp TPMS", "TPMS Tire Pressure Sensor", "cái", 1180000m, 860000m, 10m, 12, 4, "PG01", "Phụ tùng chính hãng", "PT02", "Phụ tùng sửa chữa chung", "K2-D01", "Creta/Tucson/SantaFe")
        };
        var addParts = new List<Part>();
        foreach (var ps in partSpecs)
        {
            if (existingParts.Contains(ps.Code)) continue;
            addParts.Add(new Part
            {
                Code = ps.Code, Name = ps.Name, EngName = ps.EngName, Unit = ps.Unit,
                Price = ps.Price, Cost = ps.Cost, VAT = ps.Vat,
                OnHand = ps.Qty, Quantity = ps.Qty, InStockQuantity = ps.Qty, InventoryQuantity = ps.Qty, CouldUseQuantity = ps.Qty,
                MinStock = ps.MinQty, MinQuantity = ps.MinQty, DealerCode = "VNN054",
                PartGroupID = ps.GroupId, PartGroupName = ps.GroupName, GroupName = ps.GroupName,
                PartTypeID = ps.TypeId, PartTypeName = ps.TypeName, TypeName = ps.TypeName,
                Location = ps.Loc, LocationId = ps.Loc, LocationCode = ps.Loc, BalanceLocationId = ps.Loc, BalanceLocationCode = ps.Loc,
                Model = ps.Model, FreqUsed = "1", FlagInTST = "1", IsActive = "1", CreatedBy = "seed"
            });
        }
        if (addParts.Count > 0)
        {
            db.Parts.AddRange(addParts);
            await db.SaveChangesAsync();
        }

        var existingSerIds = (await db.SerMstServices.AsNoTracking().Select(s => s.SerId).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var svcSpecs = new (string SerId, string TypeId, string SerCode, string SerName, decimal Hours, decimal Cost, decimal Price)[]
        {
            ("SV04", "BDD", "BD10K", "Công bảo dưỡng cấp 10.000km", 1.0m, 220000m, 380000m),
            ("SV05", "BDD", "BD40K", "Công bảo dưỡng cấp lớn 40.000km", 2.5m, 650000m, 1150000m),
            ("SV06", "BDD", "BD80K", "Công bảo dưỡng toàn diện 80.000km", 3.5m, 950000m, 1650000m),
            ("SV07", "SCC", "SCG01", "Thay má phanh & láng đĩa phanh trước", 1.5m, 350000m, 620000m),
            ("SV08", "SCC", "SCG02", "Kiểm tra & thay thế giảm xóc trước", 2.0m, 480000m, 850000m),
            ("SV09", "SCD", "SCD01", "Sơn dặm cản trước / sau tiêu chuẩn PPG", 3.0m, 900000m, 1550000m),
            ("SV10", "SCD", "SCD02", "Gò phục hồi & sơn cánh cửa thân vỏ", 4.5m, 1400000m, 2350000m),
            ("SV11", "SCC", "DCD01", "Đọc lỗi & chẩn đoán điện tử GDS Mobile", 0.5m, 150000m, 280000m),
            ("SV12", "SCC", "DLH01", "Bảo dưỡng & nạp gas điều hòa R134a", 1.5m, 380000m, 680000m),
            ("SV13", "SCC", "CAN01", "Cân chỉnh thước lái & góc đặt bánh xe 3D", 1.0m, 280000m, 520000m),
            ("SV14", "PDI", "PDI01", "Kiểm tra xe mới trước giao khách (PDI)", 1.0m, 250000m, 450000m),
            ("SV15", "SCC", "KTD01", "Kiểm tra hệ thống sạc & bình ắc quy", 0.5m, 120000m, 220000m),
            ("SV16", "BDD", "VSB01", "Vệ sinh họng hút bướm ga & kim phun", 1.2m, 320000m, 580000m)
        };
        var addSvcs = new List<SerMstService>();
        foreach (var sv in svcSpecs)
        {
            if (existingSerIds.Contains(sv.SerId)) continue;
            addSvcs.Add(new SerMstService
            {
                SerId = sv.SerId, TypeID = sv.TypeId, SerTypeID = sv.TypeId, DealerCode = "VNN054",
                SerCode = sv.SerCode, SerName = sv.SerName, StdManHour = sv.Hours,
                Cost = sv.Cost, Price = sv.Price, VAT = 10m, ROType = sv.TypeId, Factor = 1m,
                Model = "All", FlagWarranty = "0", FlagActive = "1", IsActive = "1", CreatedBy = "seed"
            });
        }
        if (addSvcs.Count > 0)
        {
            db.SerMstServices.AddRange(addSvcs);
            await db.SaveChangesAsync();
        }

        // 3. Bổ sung 13+ Lệnh sửa chữa (tổng 14+ RO) phủ đủ trạng thái WAIT/W4P/RPR/RPRD/CEND/PAID/FNS
        // Lưu ý giữ nguyên constraint kiểm thử: VNN054 chỉ có ROSEED-001 ở trạng thái InGarage và 0 RO Finished trên VNN054.
        var existingRos = (await db.ROs.AsNoTracking().Select(r => r.Code).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var carsByPlate = (await db.Cars.Include(c => c.Customer).ToListAsync())
            .GroupBy(c => c.Plate).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var roSpecs = new (string Code, string Plate, string DealerCode, ROStatus Status, int DaysAgo, string Advisor, string Tech, string Req, string LaborCode, string LaborName, decimal LaborPrice, string PartCode, string PartName, decimal PartQty, decimal PartPrice)[]
        {
            ("ROSEED-002", "30K-386.68", "VNN054", ROStatus.Created, 1, "CVDV Nam", "KTV Hùng", "Báo giá bảo dưỡng cấp 20.000km", "BD20K", "Công bảo dưỡng cấp 20.000km", 500000m, "PT001", "Dầu động cơ Hyundai 5W-30 (4L)", 1m, 650000m),
            ("ROSEED-003", "30K-512.89", "VNN054", ROStatus.Printed, 1, "CVDV Tuấn", "KTV Minh", "Chờ khách duyệt báo giá sơn cản trước", "SCD01", "Sơn dặm cản trước / sau tiêu chuẩn PPG", 1550000m, "PT010", "Chổi gạt mưa trước chính hãng", 1m, 420000m),
            ("ROSEED-004", "51K-745.21", "VNN054", ROStatus.Wait4Part, 2, "CVDV Nam", "KTV Hùng", "Chờ về đĩa phanh trước chính hãng", "SCG01", "Thay má phanh & láng đĩa phanh trước", 620000m, "PT009", "Đĩa phanh trước Tucson/SantaFe", 2m, 1650000m),
            ("ROSEED-005", "30K-668.19", "VNN054", ROStatus.HasRO, 1, "CVDV Lan", "KTV Đức", "Đã lập lệnh sửa chữa bảo dưỡng 40.000km", "BD40K", "Công bảo dưỡng cấp lớn 40.000km", 1150000m, "PT007", "Dầu hộp số tự động ATF SP-IV (4L)", 2m, 980000m),
            ("ROSEED-006", "51K-892.34", "VNN054", ROStatus.Repaired, 12, "CVDV Nam", "KTV Hùng", "Thay má phanh sau & vệ sinh kim phun", "VSB01", "Vệ sinh họng hút bướm ga & kim phun", 580000m, "PT014", "Má phanh sau Creta/Accent", 1m, 790000m),
            ("ROSEED-007", "30K-234.56", "VNN054", ROStatus.Repaired, 18, "CVDV Tuấn", "KTV Minh", "Bảo dưỡng hệ thống điều hòa R134a", "DLH01", "Bảo dưỡng & nạp gas điều hòa R134a", 680000m, "PT006", "Lọc gió điều hòa than hoạt tính", 2m, 320000m),
            ("ROSEED-008", "30K-909.45", "VNN054", ROStatus.CheckEnd, 15, "CVDV Lan", "KTV Đức", "Kiểm tra hệ thống điện & cân chỉnh thước lái", "CAN01", "Cân chỉnh thước lái & góc đặt bánh xe 3D", 520000m, "PT012", "Bình ắc quy Hyundai 12V-60Ah", 1m, 2150000m),
            ("ROSEED-009", "51K-418.77", "VNN054", ROStatus.CheckEnd, 22, "CVDV Nam", "KTV Hùng", "Bảo dưỡng định kỳ 10.000km + thay lọc gió", "BD10K", "Công bảo dưỡng cấp 10.000km", 380000m, "PT006", "Lọc gió điều hòa than hoạt tính", 1m, 320000m),
            ("ROSEED-010", "30K-175.88", "VNN054", ROStatus.Paid, 25, "CVDV Tuấn", "KTV Minh", "Bảo dưỡng 40.000km + thay dây curoa tổng", "BD40K", "Công bảo dưỡng cấp lớn 40.000km", 1150000m, "PT011", "Dây curoa tổng Elantra/Accent", 1m, 490000m),
            ("ROSEED-011", "43A-562.90", "VNN054", ROStatus.Paid, 45, "CVDV Nam", "KTV Hùng", "Sửa chữa thân vỏ & thay cảm biến TPMS", "SCD02", "Gò phục hồi & sơn cánh cửa thân vỏ", 2350000m, "PT016", "Cảm biến áp suất lốp TPMS", 2m, 1180000m),
            ("ROSEED-012", "30K-386.68", "VNN054", ROStatus.Paid, 75, "CVDV Lan", "KTV Đức", "Bảo dưỡng toàn diện & lọc nhiên liệu Diesel", "BD80K", "Công bảo dưỡng toàn diện 80.000km", 1650000m, "PT013", "Lọc nhiên liệu SantaFe Diesel", 2m, 740000m),
            ("ROSEED-013", "30K-440.12", "VNN001", ROStatus.InGarage, 1, "CVDV Quân", "KTV Thắng", "Kiểm tra gầm & thay má phanh trước", "SCG01", "Thay má phanh & láng đĩa phanh trước", 620000m, "PT009", "Đĩa phanh trước Tucson/SantaFe", 1m, 1650000m),
            ("ROSEED-014", "51K-618.99", "VNN001", ROStatus.Finished, 32, "CVDV Quân", "KTV Thắng", "Bảo dưỡng cấp 40.000km xe Solati hợp đồng", "BD40K", "Công bảo dưỡng cấp lớn 40.000km", 1150000m, "PT007", "Dầu hộp số tự động ATF SP-IV (4L)", 2m, 980000m),
            ("ROSEED-015", "30K-440.12", "VNN001", ROStatus.Finished, 64, "CVDV Quân", "KTV Thắng", "Thay nước làm mát & vệ sinh kim phun", "VSB01", "Vệ sinh họng hút bướm ga & kim phun", 580000m, "PT008", "Nước làm mát động cơ Hyundai (2L)", 2m, 260000m)
        };

        var addRos = new List<RepairOrder>();
        foreach (var rs in roSpecs)
        {
            if (existingRos.Contains(rs.Code)) continue;
            if (!carsByPlate.TryGetValue(rs.Plate, out var car)) continue;
            var dt = today.AddDays(-rs.DaysAgo).AddHours(9);
            addRos.Add(new RepairOrder
            {
                Code = rs.Code, DealerCode = rs.DealerCode, CarId = car.Id, CustomerId = car.CustomerId,
                Status = rs.Status, Odometer = car.CurrentKm,
                IntakeNote = "Kiểm tra tổng quát ngoại thất & khoang máy", CustomerRequest = rs.Req,
                ServiceAdvisor = rs.Advisor, Technician = rs.Tech, CreatedBy = "seed",
                CreatedAt = dt, IntakeAt = dt,
                StartDate = rs.Status >= ROStatus.InGarage ? dt.AddMinutes(30) : null,
                FinishedDate = rs.Status >= ROStatus.Repaired ? dt.AddHours(3) : null,
                CheckEndDate = rs.Status >= ROStatus.CheckEnd ? dt.AddHours(3.5) : null,
                PaidCreatedDate = rs.Status >= ROStatus.Paid ? dt.AddHours(4) : null,
                FinishedAt = rs.Status == ROStatus.Finished ? dt.AddHours(4.5) : null,
                ExpectedDelivery = dt.AddHours(5),
                CusName = car.Customer?.Name, CusAddress = car.Customer?.Address, CusMobile = car.Customer?.Mobile,
                PlateNo = car.Plate, FrameNo = car.Vin, EngineNo = car.EngineNo,
                ColorCode = car.Color, TradeMarkCode = car.TradeMarkCode, TradeMarkName = car.TradeMarkName,
                ModelID = car.ModelID, ModelCode = car.ModelCode, ModelName = car.Model,
                Lines =
                [
                    new RepairLine { Type = LineType.Labor, ItemCode = rs.LaborCode, Name = rs.LaborName, Quantity = 1m, UnitPrice = rs.LaborPrice, Factor = 1m, VAT = 10m, ROType = "BDD", ExpenseType = "ROREPAIR", Status = rs.Status >= ROStatus.Repaired ? "1" : "0" },
                    new RepairLine { Type = LineType.Part, ItemCode = rs.PartCode, Name = rs.PartName, Unit = "cái", Quantity = rs.PartQty, Need = rs.PartQty, UnitPrice = rs.PartPrice, Factor = 1m, VAT = 10m, ExpenseType = "ROREPAIR" }
                ]
            });
        }
        if (addRos.Count > 0)
        {
            db.ROs.AddRange(addRos);
            await db.SaveChangesAsync();
        }

        // 4. Bổ sung 8 Lịch hẹn dịch vụ (tổng 9 lịch hẹn Ser_App)
        var existingApps = (await db.SerApps.AsNoTracking().Select(a => a.AppNo).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var cavs = await db.SerCavities.OrderBy(c => c.Id).ToListAsync();
        var appSpecs = new (string AppNo, string Plate, int DaysOffset, string TimeFrom, string TimeTo, string TypeCode, string Status, string Req)[]
        {
            ("HEN-VNN054-261206-002", "30K-386.68", 0, "08:30:00", "10:30:00", "BDD", SerAppStatusCode.Confirm, "Bảo dưỡng 20.000km + đảo lốp"),
            ("HEN-VNN054-261206-003", "30K-512.89", 0, "10:00:00", "12:00:00", "SCC", SerAppStatusCode.Pending, "Kiểm tra tiếng ồn phanh trước"),
            ("HEN-VNN054-261206-004", "51K-745.21", 1, "09:00:00", "11:30:00", "BDD", SerAppStatusCode.Confirm, "Bảo dưỡng cấp 10.000km"),
            ("HEN-VNN054-261206-005", "30K-668.19", 1, "13:30:00", "16:00:00", "BDD", SerAppStatusCode.Pending, "Bảo dưỡng 15.000km + vệ sinh điều hòa"),
            ("HEN-VNN054-261206-006", "51K-892.34", 2, "08:00:00", "11:00:00", "SCD", SerAppStatusCode.Confirm, "Sơn dặm cản sau"),
            ("HEN-VNN054-261206-007", "30K-234.56", 2, "14:00:00", "16:30:00", "SCC", SerAppStatusCode.Pending, "Kiểm tra hệ thống làm mát"),
            ("HEN-VNN054-261206-008", "30K-909.45", 3, "09:30:00", "11:30:00", "BH", SerAppStatusCode.Confirm, "Kiểm tra cập nhật phần mềm pin EV"),
            ("HEN-VNN054-261206-009", "30K-175.88", -1, "15:00:00", "17:00:00", "BDD", SerAppStatusCode.Cancel, "Khách báo dời lịch sang tuần sau")
        };
        var addApps = new List<SerApp>();
        for (int i = 0; i < appSpecs.Length; i++)
        {
            var ap = appSpecs[i];
            if (existingApps.Contains(ap.AppNo)) continue;
            if (!carsByPlate.TryGetValue(ap.Plate, out var car)) continue;
            var cav = cavs.Count > 0 ? cavs[i % cavs.Count] : null;
            var dt = today.AddDays(ap.DaysOffset);
            addApps.Add(new SerApp
            {
                AppNo = ap.AppNo, DealerCode = car.DealerCode ?? "VNN054",
                CusID = car.CustomerId, CusName = car.Customer?.Name, CusTel = car.Customer?.Phone, CusMobile = car.Customer?.Mobile, CusAddress = car.Customer?.Address,
                CarID = car.Id, PlateNo = car.Plate, FrameNo = car.Vin, EngineNo = car.EngineNo,
                TradeMarkCode = car.TradeMarkCode, TradeMarkName = car.TradeMarkName, ModelID = car.ModelID, ModelName = car.Model,
                TrademarkNameModel = $"{car.TradeMarkName} - {car.Model}",
                CavityID = cav?.Id.ToString() ?? "1", CavityName = cav?.CavityName ?? "Khoang Bảo dưỡng nhanh 01",
                sc_CavityNo = cav?.CavityNo ?? "K01", sc_CavityName = cav?.CavityName ?? "Khoang Bảo dưỡng nhanh 01",
                AppTypeCode = ap.TypeCode, AppDateTimeFrom = dt, AppTimeFrom = ap.TimeFrom,
                AppDateTime = dt, AppTime = ap.TimeTo, AppStatus = ap.Status,
                CusRequest = ap.Req, CVDVCode = "CVDV01", EngineerName = "Nguyễn Hoàng Nam",
                Creator = "seed", UserName = "seed", Source = "DMS",
                ServiceItems = [new SerAppServiceItem { SerID = "SV03", SerCode = "BD20K", SerName = "Công bảo dưỡng định kỳ", StdManHour = 1.5m }]
            });
        }
        if (addApps.Count > 0)
        {
            db.SerApps.AddRange(addApps);
            await db.SaveChangesAsync();
        }

        // 5. Bổ sung 5 Phiếu nhập kho (tổng 6) & 6 Phiếu xuất kho (ngày <= Today-18d để tách biệt khung 10 ngày của báo cáo test)
        var partsByCode = (await db.Parts.Where(p => p.DealerCode == "VNN054").ToListAsync())
            .GroupBy(p => p.Code).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var existingSis = (await db.SerInvStockIns.AsNoTracking().Select(s => s.StockInNo).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var siSpecs = new (string No, int DaysAgo, string Status, string PartCode, decimal Qty, string BillNo, string Desc)[]
        {
            ("PN-VNN054-261206-002", 20, SerInvStockInStatusCode.Finished, "PT006", 12m, "HD-TST-1105", "Nhập bổ sung lọc gió điều hòa"),
            ("PN-VNN054-261206-003", 24, SerInvStockInStatusCode.Finished, "PT007", 8m, "HD-TST-1108", "Nhập dầu hộp số ATF SP-IV"),
            ("PN-VNN054-261206-004", 29, SerInvStockInStatusCode.Finished, "PT009", 6m, "HD-TST-1112", "Nhập đĩa phanh trước Tucson/SantaFe"),
            ("PN-VNN054-261206-005", 35, SerInvStockInStatusCode.Executing, "PT012", 5m, "HD-TST-1116", "Đang kiểm đếm ắc quy 12V-60Ah"),
            ("PN-VNN054-261206-006", 42, SerInvStockInStatusCode.Pending, "PT016", 10m, "HD-TST-1120", "Chờ nhập cảm biến áp suất lốp TPMS")
        };
        var addSis = new List<SerInvStockIn>();
        foreach (var si in siSpecs)
        {
            if (existingSis.Contains(si.No)) continue;
            if (!partsByCode.TryGetValue(si.PartCode, out var pt)) continue;
            var unitCost = pt.Cost > 0 ? pt.Cost : pt.Price * 0.7m;
            var dt = today.AddDays(-si.DaysAgo);
            addSis.Add(new SerInvStockIn
            {
                StockInNo = si.No, StockInType = "1", StockInDate = dt, CreatedDate = dt,
                DealerCode = "VNN054", SupplierID = "SUP02", SupplierName = "Kho Phụ tùng Chính hãng TST",
                StaffID = "NVK01", UserCode = "nvk01", UserName = "Nguyễn Văn Kho", BillNo = si.BillNo,
                Status = si.Status, Description = si.Desc, CreatedBy = "seed",
                StockCommitted = si.Status == SerInvStockInStatusCode.Finished,
                Details =
                [
                    new SerInvStockInDetail
                    {
                        StockInNO = si.No, DealerCode = "VNN054", PartID = pt.Id, PartCode = pt.Code, VieName = pt.Name, Unit = pt.Unit,
                        Quantity = si.Qty, Price = unitCost, VAT = pt.VAT, InStock = pt.Quantity,
                        BeforeTax = si.Qty * unitCost, AfterTax = si.Qty * unitCost * (1m + pt.VAT / 100m),
                        PlanLocationID = pt.LocationId ?? "LOC01", PlanLocationCode = pt.LocationCode ?? "K1-A01",
                        PlanLocationName = pt.Location ?? "K1-A01", ActualLocationID = pt.LocationId ?? "LOC01"
                    }
                ]
            });
        }
        if (addSis.Count > 0)
        {
            db.SerInvStockIns.AddRange(addSis);
            await db.SaveChangesAsync();
        }

        var existingSos = (await db.SerInvStockOuts.AsNoTracking().Select(s => s.StockOutNo).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var soSpecs = new (string No, int DaysAgo, string Status, string OutType, string RoNo, string Plate, string CusName, string PartCode, decimal Qty, string Desc)[]
        {
            ("XK-VNN054-261108-001", 18, SerInvStockOutStatusCode.Finished, "1", "ROSEED-007", "30K-234.56", "Công ty CP Vận tải Đông Đô", "PT006", 2m, "Xuất kho lọc gió điều hòa cho ROSEED-007"),
            ("XK-VNN054-261110-002", 22, SerInvStockOutStatusCode.Finished, "1", "ROSEED-008", "30K-909.45", "Hoàng Văn Dũng", "PT012", 1m, "Xuất ắc quy chính hãng cho ROSEED-008"),
            ("XK-VNN054-261113-003", 26, SerInvStockOutStatusCode.Finished, "1", "ROSEED-010", "30K-175.88", "Bùi Tiến Đạt", "PT011", 1m, "Xuất dây curoa tổng cho ROSEED-010"),
            ("XK-VNN054-261115-004", 31, SerInvStockOutStatusCode.Finished, "2", "", "51K-745.21", "Nguyễn Quốc Khánh", "PT010", 2m, "Xuất bán lẻ bộ chổi gạt mưa chính hãng"),
            ("XK-VNN054-261118-005", 38, SerInvStockOutStatusCode.Executing, "1", "ROSEED-005", "30K-668.19", "Vũ Hoàng Long", "PT007", 2m, "Đang soạn dầu hộp số ATF SP-IV"),
            ("XK-VNN054-261120-006", 45, SerInvStockOutStatusCode.Pending, "2", "", "43A-562.90", "Nguyễn Thanh Hải", "PT015", 3m, "Phiếu xuất chờ duyệt dung dịch GDI")
        };
        var addSos = new List<SerInvStockOut>();
        foreach (var so in soSpecs)
        {
            if (existingSos.Contains(so.No)) continue;
            if (!partsByCode.TryGetValue(so.PartCode, out var pt)) continue;
            var dt = today.AddDays(-so.DaysAgo);
            var amt = so.Qty * pt.Price * (1m + pt.VAT / 100m);
            addSos.Add(new SerInvStockOut
            {
                DealerCode = "VNN054", StockOutNo = so.No, StockOutTime = dt, CreatedDate = dt,
                StockOutType = so.OutType, Status = so.Status, RONo = string.IsNullOrEmpty(so.RoNo) ? null : so.RoNo,
                PlateNo = so.Plate, CusName = so.CusName, Description = so.Desc,
                StaffID = "NVK01", UserCode = "nvk01", UserName = "Nguyễn Văn Kho",
                StockDeducted = so.Status == SerInvStockOutStatusCode.Finished, TotalAmount = amt,
                Details =
                [
                    new SerInvStockOutDetail
                    {
                        DealerCode = "VNN054", PartId = pt.Id, PartCode = pt.Code, VieName = pt.Name, Unit = pt.Unit,
                        Quantity = so.Qty, OrderQuantity = so.Qty, InStockQuantity = pt.Quantity,
                        Price = pt.Price, PartPrice = pt.Price, VAT = pt.VAT, PartVAT = pt.VAT,
                        Amount = amt, PlanLocationID = pt.LocationId ?? "LOC01", ActualLocationID = pt.LocationId ?? "LOC01"
                    }
                ]
            });
        }
        if (addSos.Count > 0)
        {
            db.SerInvStockOuts.AddRange(addSos);
            await db.SaveChangesAsync();
        }

        // 6. Bổ sung 3 Báo cáo bảo hành (tổng 6 hồ sơ bảo hành đa trạng thái PEND / SENT / ACCE)
        var existingWrs = (await db.SerROWarrantyReports.AsNoTracking().Select(w => w.ROWNo).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var wrExtra = new[]
        {
            new SerROWarrantyReport
            {
                ROWNo = "WR-VNN054-SB-004", DealerCode = "VNN054", ROId = 9004, RONo = "RO-SB-9004",
                Creator = "CVDV Nam", CreatorName = "Nguyễn Hoàng Nam", CreatedDate = now.AddDays(-18), CreatedBy = "seed",
                Assistant = "CVDV Nam", CusId = 3, CusName = "Phạm Minh Tuấn", CusAddress = "88 Giải Phóng, Hà Nội", CusTel = "0912386688",
                CarId = 3, FrameNo = "KMHSF81ABRU000301", PlateNo = "30K-386.68", ModelName = "Hyundai SantaFe 2.2D Premium",
                WarrantyRegistrationDate = now.AddYears(-1).Date, CheckInDate = now.AddDays(-19), StartDate = now.AddDays(-19), FinishedDate = now.AddDays(-18),
                CusRequest = "Cảnh báo áp suất lốp hiển thị sai trên taplo", CarStatus = "Hỏng cảm biến TPMS bánh trước", Km = 18500,
                WarrantyStatus = SerWarrantyStatusCode.Pending,
                ROWTID = "8", ROWTypeCode = "SB", ROWTypeName = "Bảo hành xe sau bán", ROWTypeDtlCode = "W", ROWTypeDtlName = "Báo cáo bảo hành thông thường",
                ErrorCodePN = "PN01", ErrorNamePN = "Cảnh báo hệ thống điện tử", ErrorCodeCD = "CD01", ErrorNameCD = "Lỗi cảm biến TPMS",
                FlagReadySend = "0", TotalAmount = 1584000m,
                ServiceItems = [new SerROWarrantyReportServiceItem { ROWNo = "WR-VNN054-SB-004", ROId = 9004, SerId = "SV11", SerCode = "DCD01", SerName = "Kiểm tra & cài đặt cảm biến TPMS", Factor = 1m, Price = 260000m, VAT = 10m, Amount = 286000m, WarrantyStatus = SerWarrantyStatusCode.Pending }],
                PartItems = [new SerROWarrantyReportPartItem { ROWNo = "WR-VNN054-SB-004", ROId = 9004, PartId = 16, PartCode = "PT016", VieName = "Cảm biến áp suất lốp TPMS", Unit = "cái", Quantity = 1m, Need = 1m, Factor = 1m, Price = 1180000m, VAT = 10m, Amount = 1298000m, WarrantyStatus = SerWarrantyStatusCode.Pending, FlagMainPart = "1", ROWPartType = "PTC" }],
                Transactions = [new SerROWarrantyReportTransaction { ROWNo = "WR-VNN054-SB-004", Creator = "CVDV Nam", CreatedDate = now.AddDays(-18), CurrentStatus = SerWarrantyStatusCode.Pending, Note = "Khởi tạo báo cáo bảo hành" }]
            },
            new SerROWarrantyReport
            {
                ROWNo = "WR-VNN054-PT-005", DealerCode = "VNN054", ROId = 9005, RONo = "RO-PT-9005",
                Creator = "CVDV Tuấn", CreatorName = "Trần Minh Tuấn", CreatedDate = now.AddDays(-24), CreatedBy = "seed",
                Assistant = "CVDV Tuấn", CusId = 4, CusName = "Lê Thị Thu Hà", CusAddress = "215 Nguyễn Xiển, Hà Nội", CusTel = "0983512890",
                CarId = 4, FrameNo = "MHHCR81BARU000402", PlateNo = "30K-512.89", ModelName = "Hyundai Creta 1.5 Đặc biệt",
                WarrantyRegistrationDate = now.AddMonths(-9).Date, CheckInDate = now.AddDays(-25), StartDate = now.AddDays(-25), FinishedDate = now.AddDays(-24),
                CusRequest = "Đề máy yếu vào buổi sáng", CarStatus = "Ắc quy suy giảm dung lượng dưới chuẩn", Km = 12400,
                WarrantyStatus = SerWarrantyStatusCode.Sent,
                ROWTID = "6", ROWTypeCode = "SB", ROWTypeName = "Bảo hành xe sau bán", ROWTypeDtlCode = "B", ROWTypeDtlName = "Báo cáo bảo hành bình ắc quy",
                ErrorCodePN = "PN01", ErrorNamePN = "Khởi động yếu", ErrorCodeCD = "CD01", ErrorNameCD = "Hỏng bình ắc quy 12V",
                FlagReadySend = "1", TotalAmount = 2607000m,
                ServiceItems = [new SerROWarrantyReportServiceItem { ROWNo = "WR-VNN054-PT-005", ROId = 9005, SerId = "SV15", SerCode = "KTD01", SerName = "Kiểm tra & thay bình ắc quy BH", Factor = 1m, Price = 220000m, VAT = 10m, Amount = 242000m, WarrantyStatus = SerWarrantyStatusCode.Sent }],
                PartItems = [new SerROWarrantyReportPartItem { ROWNo = "WR-VNN054-PT-005", ROId = 9005, PartId = 12, PartCode = "PT012", VieName = "Bình ắc quy Hyundai 12V-60Ah", Unit = "bình", Quantity = 1m, Need = 1m, Factor = 1m, Price = 2150000m, VAT = 10m, Amount = 2365000m, WarrantyStatus = SerWarrantyStatusCode.Sent, FlagMainPart = "1", ROWPartType = "PTC" }],
                Transactions = [new SerROWarrantyReportTransaction { ROWNo = "WR-VNN054-PT-005", Creator = "CVDV Tuấn", CreatedDate = now.AddDays(-24), CurrentStatus = SerWarrantyStatusCode.Sent, Note = "Đã gửi NPP thẩm định" }]
            },
            new SerROWarrantyReport
            {
                ROWNo = "WR-VNN054-TC-006", DealerCode = "VNN054", ROId = 9006, RONo = "RO-TC-9006",
                Creator = "CVDV Lan", CreatorName = "Nguyễn Thị Lan", CreatedDate = now.AddDays(-30), CreatedBy = "seed",
                Assistant = "CVDV Lan", CusId = 6, CusName = "Vũ Hoàng Long", CusAddress = "42 Lê Văn Lương, Hà Nội", CusTel = "0918892340",
                CarId = 6, FrameNo = "KMHPL81CDRU000604", PlateNo = "30K-668.19", ModelName = "Hyundai Palisade Exclusive",
                WarrantyRegistrationDate = now.AddMonths(-14).Date, CheckInDate = now.AddDays(-31), StartDate = now.AddDays(-31), FinishedDate = now.AddDays(-30),
                CusRequest = "Phanh trước có tiếng rít nhẹ khi rà phanh", CarStatus = "Thay đĩa phanh theo chính sách thiện chí", Km = 14200,
                WarrantyStatus = SerWarrantyStatusCode.Accepted,
                ROWTID = "11", ROWTypeCode = "TC", ROWTypeName = "Bảo hành thiện chí", ROWTypeDtlCode = "R", ROWTypeDtlName = "Bảo hành thiện chí",
                ErrorCodePN = "PN03", ErrorNamePN = "Tiếng ồn phanh", ErrorCodeCD = "CD03", ErrorNameCD = "Biến dạng bề mặt đĩa phanh",
                FlagReadySend = "1", ApprovedDate = now.AddDays(-28), ApprovedBy = "htc-admin", SyncHMCDateTime = now.AddDays(-27),
                HMCApiStatus = "1", ClmRcptNo = "CLM-TC-9006", HTCROWNo = "HTC-BH-TC-006", TotalAmount = 4312000m,
                ServiceItems = [new SerROWarrantyReportServiceItem { ROWNo = "WR-VNN054-TC-006", ROId = 9006, SerId = "SV07", SerCode = "SCG01", SerName = "Thay đĩa phanh trước bảo hành", Factor = 1m, Price = 620000m, VAT = 10m, Amount = 682000m, WarrantyStatus = SerWarrantyStatusCode.Accepted }],
                PartItems = [new SerROWarrantyReportPartItem { ROWNo = "WR-VNN054-TC-006", ROId = 9006, PartId = 9, PartCode = "PT009", VieName = "Đĩa phanh trước Tucson/SantaFe", Unit = "cái", Quantity = 2m, Need = 2m, Factor = 1m, Price = 1650000m, VAT = 10m, Amount = 3630000m, WarrantyStatus = SerWarrantyStatusCode.Accepted, FlagMainPart = "1", ROWPartType = "PTC" }],
                Transactions = [new SerROWarrantyReportTransaction { ROWNo = "WR-VNN054-TC-006", Creator = "htc-admin", CreatedDate = now.AddDays(-28), CurrentStatus = SerWarrantyStatusCode.Accepted, Note = "HTC duyệt bảo hành thiện chí" }]
            }
        };
        var toAddWr = wrExtra.Where(w => !existingWrs.Contains(w.ROWNo)).ToList();
        if (toAddWr.Count > 0)
        {
            db.SerROWarrantyReports.AddRange(toAddWr);
            await db.SaveChangesAsync();
        }
    }

    /// <summary>Lớp chặn cuối cho phiếu thu trùng trên DB có sẵn. Phiếu cũ để trống SettleNo nên không vướng; tạo không được thì app vẫn chạy và ghi cảnh báo.</summary>
    public static async Task EnsurePaymentUniqueAsync(AppDbContext db)
    {
        var schema = db.Database.IsNpgsql() ? "miniservice." : "";
        var sql = $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Payments_OrgId_ROId_SettleNo\" ON {schema}\"Payments\" (\"OrgId\", \"ROId\", \"SettleNo\")";
        try { await db.Database.ExecuteSqlRawAsync(sql); }
        catch (System.Data.Common.DbException ex) { Serilog.Log.Warning(ex, "Seeder: chưa tạo được ràng buộc chống phiếu thu trùng, kiểm tra bảng Payments."); }
    }

    /// <summary>
    /// Bẫy #28: EnsureCreated() là NO-OP khi DB SQLite cũ đã tồn tại.
    /// Tự động CREATE TABLE IF NOT EXISTS và ALTER TABLE ADD COLUMN idempotent dựa trên pragma_table_info.
    /// </summary>
    private static async Task MigrateSqliteAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var def = TenantContext.DefaultOrgId.ToString();

        var createSql = new[]
        {
            $@"CREATE TABLE IF NOT EXISTS ""Parts"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""Code"" TEXT NOT NULL DEFAULT '', ""Name"" TEXT NOT NULL DEFAULT '', ""Unit"" TEXT NOT NULL DEFAULT 'cái',
                ""Price"" TEXT NOT NULL DEFAULT '0', ""OnHand"" INTEGER NOT NULL DEFAULT 0, ""MinStock"" INTEGER NOT NULL DEFAULT 5)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_Parts_OrgId_Code"" ON ""Parts"" (""OrgId"", ""Code"")",
            $@"CREATE TABLE IF NOT EXISTS ""StockOuts"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""Code"" TEXT NOT NULL DEFAULT '', ""PartId"" INTEGER NOT NULL DEFAULT 0, ""PartName"" TEXT NOT NULL DEFAULT '',
                ""Quantity"" INTEGER NOT NULL DEFAULT 0, ""UnitPrice"" TEXT NOT NULL DEFAULT '0',
                ""ROId"" INTEGER, ""ROCode"" TEXT, ""Reason"" TEXT, ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP)",
            $@"CREATE TABLE IF NOT EXISTS ""Payments"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ROId"" INTEGER NOT NULL DEFAULT 0, ""ROCode"" TEXT NOT NULL DEFAULT '', ""Amount"" TEXT NOT NULL DEFAULT '0',
                ""Method"" INTEGER NOT NULL DEFAULT 0, ""Note"" TEXT, ""PaidAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP)",
            $@"CREATE TABLE IF NOT EXISTS ""SerROAttachments"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ROId"" INTEGER NOT NULL DEFAULT 0, ""RONo"" TEXT, ""AttachmentType"" TEXT, ""ImagePath"" TEXT,
                ""ImageName"" TEXT NOT NULL DEFAULT '', ""ROWPTCode"" TEXT, ""Remark"" TEXT, ""FlagHMC"" TEXT NOT NULL DEFAULT '0',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT)",
            $@"CREATE TABLE IF NOT EXISTS ""SerInsuranceAttachments"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT, ""Code"" TEXT NOT NULL DEFAULT '', ""Name"" TEXT, ""Note"" TEXT,
                ""MstAttachmentID"" TEXT NOT NULL DEFAULT '', ""ROId"" INTEGER NOT NULL DEFAULT 0,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT)",
            $@"CREATE TABLE IF NOT EXISTS ""SerROMemberVouchers"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""Check"" TEXT NOT NULL DEFAULT '0', ""ROId"" INTEGER NOT NULL DEFAULT 0, ""MemberNo"" TEXT NOT NULL DEFAULT '',
                ""VoucherNo"" TEXT NOT NULL DEFAULT '', ""PointVCTotal"" TEXT NOT NULL DEFAULT '0', ""PointVCRemain"" TEXT NOT NULL DEFAULT '0',
                ""PointVCLimit"" TEXT NOT NULL DEFAULT '0', ""PointExpireDate"" TEXT, ""PointVCUse"" TEXT NOT NULL DEFAULT '0',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""FlagEdit"" TEXT NOT NULL DEFAULT '1')",
            $@"CREATE TABLE IF NOT EXISTS ""SerCusDebits"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT, ""CusId"" INTEGER NOT NULL DEFAULT 0, ""ROId"" INTEGER,
                ""DebitAmount"" TEXT NOT NULL DEFAULT '0', ""DebitDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""Note"" TEXT,
                ""InsNo"" TEXT, ""StockInID"" INTEGER, ""SupplierID"" INTEGER, ""DebitType"" TEXT NOT NULL DEFAULT '1',
                ""RONo"" TEXT, ""PlateNo"" TEXT, ""StockInNo"" TEXT, ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            $@"CREATE TABLE IF NOT EXISTS ""SerStockOutOrders"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""OrderNo"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT, ""ROId"" INTEGER NOT NULL DEFAULT 0,
                ""RONo"" TEXT NOT NULL DEFAULT '', ""QuoteId"" INTEGER, ""QuoteNo"" TEXT, ""StockOutType"" TEXT NOT NULL DEFAULT '1',
                ""CusId"" INTEGER, ""CusName"" TEXT, ""Status"" TEXT NOT NULL DEFAULT 'CRE', ""Note"" TEXT,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT)",
            @"DROP INDEX IF EXISTS ""IX_SerStockOutOrders_OrgId_ROId""",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerStockOutOrders_OrgId_ROId"" ON ""SerStockOutOrders"" (""OrgId"", ""ROId"") WHERE ""ROId"" > 0",
            $@"CREATE TABLE IF NOT EXISTS ""SerROServiceItemEngineers"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ROId"" INTEGER NOT NULL DEFAULT 0, ""ItemId"" INTEGER NOT NULL DEFAULT 0, ""DealerCode"" TEXT,
                ""EngineerId"" TEXT NOT NULL DEFAULT '', ""EngineerName"" TEXT, ""GroupRId"" TEXT, ""GroupRName"" TEXT,
                ""ActManHour"" TEXT NOT NULL DEFAULT '0', ""Status"" TEXT NOT NULL DEFAULT '0',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT)",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstPartGroups"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""PartGroupID"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT, ""GroupCode"" TEXT NOT NULL DEFAULT '',
                ""GroupName"" TEXT NOT NULL DEFAULT '', ""IsActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstPartGroups_OrgId_PartGroupID"" ON ""SerMstPartGroups"" (""OrgId"", ""PartGroupID"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstPartTypes"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""PartTypeID"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT, ""TypeName"" TEXT NOT NULL DEFAULT '',
                ""IsActive"" TEXT NOT NULL DEFAULT '1', ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstPartTypes_OrgId_PartTypeID"" ON ""SerMstPartTypes"" (""OrgId"", ""PartTypeID"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerInvQuotes"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""QuoteNo"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT, ""Creator"" TEXT, ""CreatedBy"" TEXT, ""CreatedByName"" TEXT,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""Remark"" TEXT, ""Status"" TEXT NOT NULL DEFAULT '1',
                ""IsActive"" TEXT NOT NULL DEFAULT '1', ""Note"" TEXT, ""CusId"" INTEGER NOT NULL DEFAULT 0,
                ""PaymentMethod"" TEXT, ""ReceiveName"" TEXT, ""CusName"" TEXT, ""Address"" TEXT, ""Phone"" TEXT, ""Tel"" TEXT,
                ""Mobile"" TEXT, ""Fax"" TEXT, ""IDCardNo"" TEXT, ""TotalBeforeVat"" TEXT NOT NULL DEFAULT '0',
                ""TotalVat"" TEXT NOT NULL DEFAULT '0', ""SumAmount"" TEXT NOT NULL DEFAULT '0',
                ""StockOutOrderID"" INTEGER, ""StockOutOrderNo"" TEXT, ""StockOutID"" INTEGER, ""SOStatus"" TEXT,
                ""ROId"" INTEGER, ""RONo"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvQuotes_OrgId_QuoteNo"" ON ""SerInvQuotes"" (""OrgId"", ""QuoteNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerInvQuotePartItems"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""QuoteId"" INTEGER NOT NULL DEFAULT 0, ""PartId"" INTEGER NOT NULL DEFAULT 0, ""PartCode"" TEXT, ""VieName"" TEXT,
                ""Unit"" TEXT, ""PartPriceId"" TEXT, ""Quantity"" TEXT NOT NULL DEFAULT '1', ""Price"" TEXT NOT NULL DEFAULT '0',
                ""Factor"" TEXT NOT NULL DEFAULT '1', ""DiscountRate"" TEXT NOT NULL DEFAULT '0', ""VAT"" TEXT NOT NULL DEFAULT '10',
                ""Amount"" TEXT NOT NULL DEFAULT '0', ""Note"" TEXT, ""FlagInTST"" TEXT NOT NULL DEFAULT '0',
                ""InventoryQuantity"" TEXT NOT NULL DEFAULT '0')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvQuotePartItems_OrgId_QuoteId_PartId"" ON ""SerInvQuotePartItems"" (""OrgId"", ""QuoteId"", ""PartId"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerInvStockOuts"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT, ""StockOutNo"" TEXT NOT NULL DEFAULT '', ""StockOutOrderID"" INTEGER, ""StockOutOrderNo"" TEXT,
                ""QuoteId"" INTEGER, ""QuoteNo"" TEXT, ""ROId"" INTEGER, ""RONo"" TEXT, ""PlateNo"" TEXT,
                ""CusId"" INTEGER, ""CusName"" TEXT, ""Address"" TEXT, ""Tel"" TEXT, ""Mobile"" TEXT,
                ""StockOutType"" TEXT NOT NULL DEFAULT '2', ""StockOutTime"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""Status"" TEXT NOT NULL DEFAULT '1', ""Description"" TEXT, ""StaffID"" TEXT, ""UserCode"" TEXT, ""UserName"" TEXT,
                ""StockName"" TEXT, ""DriverName"" TEXT, ""DrivingLicense"" TEXT, ""DriverID"" TEXT, ""TruckNo"" TEXT,
                ""AdjustmentBy"" TEXT, ""AdjustmentDate"" TEXT, ""AdjustmentNote"" TEXT, ""OldStockOutID"" INTEGER, ""OldStockOutNo"" TEXT,
                ""RejectDescription"" TEXT, ""RejectDate"" TEXT, ""RejectBy"" TEXT, ""StockDeducted"" INTEGER NOT NULL DEFAULT 0,
                ""TotalAmount"" TEXT NOT NULL DEFAULT '0', ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT, ""LogLUByName"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvStockOuts_OrgId_StockOutNo"" ON ""SerInvStockOuts"" (""OrgId"", ""StockOutNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerInvStockOutDetails"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""StockOutId"" INTEGER NOT NULL DEFAULT 0, ""StockOutDetailIndex"" INTEGER NOT NULL DEFAULT 0, ""DealerCode"" TEXT,
                ""StockOutOrderID"" INTEGER, ""StockOutOrderNo"" TEXT, ""PartId"" INTEGER NOT NULL DEFAULT 0,
                ""PartCode"" TEXT, ""VieName"" TEXT, ""Unit"" TEXT, ""FlagInTST"" TEXT NOT NULL DEFAULT '0',
                ""Quantity"" TEXT NOT NULL DEFAULT '0', ""OrderQuantity"" TEXT NOT NULL DEFAULT '0', ""InStockQuantity"" TEXT NOT NULL DEFAULT '0',
                ""Price"" TEXT NOT NULL DEFAULT '0', ""PartPriceId"" TEXT, ""PartPrice"" TEXT NOT NULL DEFAULT '0',
                ""VAT"" TEXT NOT NULL DEFAULT '10', ""PartVAT"" TEXT NOT NULL DEFAULT '10',
                ""PlanLocationID"" TEXT, ""BalanceLocationID"" TEXT, ""ActualLocationID"" TEXT,
                ""Amount"" TEXT NOT NULL DEFAULT '0', ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            $@"CREATE TABLE IF NOT EXISTS ""SerInsurances"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""InsNo"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT, ""InsVieName"" TEXT NOT NULL DEFAULT '', ""InsEngName"" TEXT,
                ""Address"" TEXT NOT NULL DEFAULT '', ""TelePhone"" TEXT, ""Fax"" TEXT, ""Email"" TEXT, ""Website"" TEXT, ""TaxCode"" TEXT,
                ""IsActive"" TEXT NOT NULL DEFAULT '1', ""Description"" TEXT, ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInsurances_OrgId_InsNo"" ON ""SerInsurances"" (""OrgId"", ""InsNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstSuppliers"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""SupplierID"" TEXT NOT NULL DEFAULT '', ""SupplierCode"" TEXT NOT NULL DEFAULT '', ""SupplierName"" TEXT NOT NULL DEFAULT '',
                ""DealerCode"" TEXT, ""Address"" TEXT, ""Phone"" TEXT, ""IsActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstSuppliers_OrgId_SupplierID"" ON ""SerMstSuppliers"" (""OrgId"", ""SupplierID"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerOrderParts"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""OrderPartNo"" TEXT NOT NULL DEFAULT '', ""OrderPartType"" TEXT NOT NULL DEFAULT 'OTHER', ""FlagTST"" TEXT NOT NULL DEFAULT '0',
                ""DealerCode"" TEXT, ""SupplierID"" TEXT NOT NULL DEFAULT '', ""PartGroupID"" TEXT NOT NULL DEFAULT '',
                ""DeliveryFormCode"" TEXT NOT NULL DEFAULT '', ""DeliveryLocationCode"" TEXT NOT NULL DEFAULT '',
                ""EstimatedDeliverDate"" TEXT, ""RequestSuppierDate"" TEXT, ""ResponseSuppierDate"" TEXT, ""OrderSuppierNo"" TEXT,
                ""TotalValOrderBeforeDc"" TEXT NOT NULL DEFAULT '0', ""TotalValOrderAfterDc"" TEXT NOT NULL DEFAULT '0', ""TotalValOrderAfterVAT"" TEXT NOT NULL DEFAULT '0',
                ""TSTID"" TEXT, ""VIN"" TEXT, ""SupplierLUDTime"" TEXT, ""CreateDTime"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""CreateBy"" TEXT, ""LUDTime"" TEXT, ""LUBy"" TEXT, ""ApprDTime"" TEXT, ""ApprBy"" TEXT, ""FinishDTime"" TEXT, ""FinishBy"" TEXT,
                ""OrderPartStatus"" TEXT NOT NULL DEFAULT 'P', ""SupplierStatus"" TEXT NOT NULL DEFAULT '1', ""Remark"" TEXT,
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerOrderParts_OrgId_OrderPartNo"" ON ""SerOrderParts"" (""OrgId"", ""OrderPartNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerOrderPartDtls"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""OrderPartId"" INTEGER NOT NULL DEFAULT 0, ""OrderPartNo"" TEXT NOT NULL DEFAULT '', ""PartId"" INTEGER NOT NULL DEFAULT 0,
                ""QtyOrd"" TEXT NOT NULL DEFAULT '0', ""QtyAppr"" TEXT NOT NULL DEFAULT '0', ""Price"" TEXT NOT NULL DEFAULT '0',
                ""UPBeforeDc"" TEXT NOT NULL DEFAULT '0', ""TPBeforeDc"" TEXT NOT NULL DEFAULT '0', ""DiscountRate"" TEXT NOT NULL DEFAULT '0',
                ""UPAfterDc"" TEXT NOT NULL DEFAULT '0', ""TPAfterDc"" TEXT NOT NULL DEFAULT '0', ""VAT"" TEXT NOT NULL DEFAULT '0',
                ""ValVAT"" TEXT NOT NULL DEFAULT '0', ""TPAfterVAT"" TEXT NOT NULL DEFAULT '0', ""OrderPartStatusDtl"" TEXT NOT NULL DEFAULT 'P',
                ""Remark"" TEXT, ""OrderSuppierNo"" TEXT, ""TSTID"" TEXT, ""TotalQuantityIn"" TEXT NOT NULL DEFAULT '0',
                ""ExchangeRate"" TEXT NOT NULL DEFAULT '1', ""StockInDateLastest"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerOrderPartDtls_OrgId_OrderPartId_PartId"" ON ""SerOrderPartDtls"" (""OrgId"", ""OrderPartId"", ""PartId"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstROWarrantyTypes"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ROWTID"" TEXT NOT NULL DEFAULT '', ""ROWTypeCode"" TEXT NOT NULL DEFAULT '', ""ROWTypeName"" TEXT NOT NULL DEFAULT '',
                ""ROWTypeDtlCode"" TEXT NOT NULL DEFAULT '', ""ROWTypeDtlName"" TEXT NOT NULL DEFAULT '', ""FlagActive"" TEXT NOT NULL DEFAULT '1')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstROWarrantyTypes_OrgId_ROWTID"" ON ""SerMstROWarrantyTypes"" (""OrgId"", ""ROWTID"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstROComplaintDiagnosticErrors"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ErrorCode"" TEXT NOT NULL DEFAULT '', ""ErrorName"" TEXT NOT NULL DEFAULT '', ""ErrorTypeCode"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstROComplaintDiagnosticErrors_OrgId_ErrorTypeCode_ErrorCode"" ON ""SerMstROComplaintDiagnosticErrors"" (""OrgId"", ""ErrorTypeCode"", ""ErrorCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstServices"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""SerId"" TEXT NOT NULL DEFAULT '', ""SerCode"" TEXT NOT NULL DEFAULT '', ""SerName"" TEXT NOT NULL DEFAULT '',
                ""StdManHour"" TEXT NOT NULL DEFAULT '1', ""Price"" TEXT NOT NULL DEFAULT '0', ""VAT"" TEXT NOT NULL DEFAULT '10',
                ""FlagWarranty"" TEXT NOT NULL DEFAULT '1', ""FlagActive"" TEXT NOT NULL DEFAULT '1')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstServices_OrgId_SerId"" ON ""SerMstServices"" (""OrgId"", ""SerId"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerROWarrantyReports"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ROWNo"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT, ""ROId"" INTEGER NOT NULL DEFAULT 0, ""RONo"" TEXT,
                ""Creator"" TEXT, ""CreatorName"" TEXT, ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""Assistant"" TEXT,
                ""CusId"" INTEGER NOT NULL DEFAULT 0, ""CusName"" TEXT, ""CusAddress"" TEXT, ""CusTel"" TEXT, ""CusPhone"" TEXT,
                ""CarId"" INTEGER NOT NULL DEFAULT 0, ""FrameNo"" TEXT, ""PlateNo"" TEXT, ""ModelName"" TEXT, ""BatteryNo"" TEXT, ""SerialNo"" TEXT,
                ""WarrantyRegistrationDate"" TEXT, ""WarrantyExpiresDate"" TEXT, ""CusConfirmedWarrantyDate"" TEXT,
                ""CheckInDate"" TEXT, ""StartDate"" TEXT, ""FinishedDate"" TEXT, ""CusRequest"" TEXT NOT NULL DEFAULT '', ""CarStatus"" TEXT NOT NULL DEFAULT '',
                ""Km"" INTEGER NOT NULL DEFAULT 0, ""NaturalCode"" TEXT, ""CauseCode"" TEXT, ""WarrantyStatus"" TEXT NOT NULL DEFAULT 'PEND',
                ""ROWTID"" TEXT NOT NULL DEFAULT '', ""ROWTypeCode"" TEXT NOT NULL DEFAULT '', ""ROWTypeName"" TEXT,
                ""ROWTypeDtlCode"" TEXT NOT NULL DEFAULT '', ""ROWTypeDtlName"" TEXT,
                ""ErrorCodePN"" TEXT NOT NULL DEFAULT '', ""ErrorNamePN"" TEXT, ""ErrorCodeCD"" TEXT NOT NULL DEFAULT '', ""ErrorNameCD"" TEXT,
                ""PartIDError"" INTEGER, ""PartCodeError"" TEXT, ""PartNameError"" TEXT, ""FlagReadySend"" TEXT NOT NULL DEFAULT '0', ""Note"" TEXT,
                ""ApprovedDate"" TEXT, ""ApprovedBy"" TEXT, ""SyncHMCDateTime"" TEXT, ""HMCApiStatus"" TEXT, ""ClmRcptNo"" TEXT, ""HTCROWNo"" TEXT,
                ""UserCode"" TEXT, ""UserName"" TEXT, ""UserPhone"" TEXT, ""SerIDCVC"" TEXT, ""SerCodeCVC"" TEXT, ""PartIDPTC"" INTEGER,
                ""PartCodePTC"" TEXT, ""BulletinIDCVC"" TEXT, ""BulletinNoCVC"" TEXT, ""WarrantyStaffInCharge"" TEXT,
                ""TotalAmount"" TEXT NOT NULL DEFAULT '0', ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerROWarrantyReports_OrgId_ROId"" ON ""SerROWarrantyReports"" (""OrgId"", ""ROId"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerROWarrantyReportServiceItems"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ROWId"" INTEGER NOT NULL DEFAULT 0, ""ROWNo"" TEXT, ""ROId"" INTEGER NOT NULL DEFAULT 0, ""SerId"" TEXT NOT NULL DEFAULT '',
                ""SerCode"" TEXT, ""SerName"" TEXT, ""StdManHour"" TEXT NOT NULL DEFAULT '1', ""ActManHour"" TEXT NOT NULL DEFAULT '1',
                ""Factor"" TEXT NOT NULL DEFAULT '1', ""Price"" TEXT NOT NULL DEFAULT '0', ""VAT"" TEXT NOT NULL DEFAULT '0',
                ""Amount"" TEXT NOT NULL DEFAULT '0', ""WarrantyStatus"" TEXT NOT NULL DEFAULT 'PEND', ""BulletinID"" TEXT,
                ""BulletinNo"" TEXT, ""BulletinNoHMC"" TEXT, ""Note"" TEXT, ""ExpenseType"" TEXT NOT NULL DEFAULT 'ROWARRANTY',
                ""ROWSerType"" TEXT NOT NULL DEFAULT 'CVC', ""FlagAdd"" TEXT NOT NULL DEFAULT '0', ""FlagWarranty"" TEXT NOT NULL DEFAULT '1',
                ""ApprovedDate"" TEXT, ""ApprovedBy"" TEXT, ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT,
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerROWarrantyReportServiceItems_OrgId_ROWId"" ON ""SerROWarrantyReportServiceItems"" (""OrgId"", ""ROWId"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerROWarrantyReportPartItems"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ROWId"" INTEGER NOT NULL DEFAULT 0, ""ROWNo"" TEXT, ""ROId"" INTEGER NOT NULL DEFAULT 0, ""PartId"" INTEGER NOT NULL DEFAULT 0,
                ""PartCode"" TEXT, ""VieName"" TEXT, ""Unit"" TEXT, ""Quantity"" TEXT NOT NULL DEFAULT '0', ""Need"" TEXT NOT NULL DEFAULT '0',
                ""Factor"" TEXT NOT NULL DEFAULT '1', ""Price"" TEXT NOT NULL DEFAULT '0', ""VAT"" TEXT NOT NULL DEFAULT '0',
                ""Amount"" TEXT NOT NULL DEFAULT '0', ""FlagMainPart"" TEXT NOT NULL DEFAULT '0', ""WarrantyStatus"" TEXT NOT NULL DEFAULT 'PEND',
                ""Note"" TEXT, ""ExpenseType"" TEXT NOT NULL DEFAULT 'ROWARRANTY', ""ROWPartType"" TEXT NOT NULL DEFAULT 'PTTT',
                ""FlagInTST"" TEXT NOT NULL DEFAULT '0', ""FlagAdd"" TEXT NOT NULL DEFAULT '0', ""PartOrderType"" TEXT NOT NULL DEFAULT 'OTHER',
                ""PartOrderNo"" TEXT, ""ApprovedDate"" TEXT, ""ApprovedBy"" TEXT, ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerROWarrantyReportPartItems_OrgId_ROWId"" ON ""SerROWarrantyReportPartItems"" (""OrgId"", ""ROWId"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerROWarrantyReportTransactions"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ROWId"" INTEGER NOT NULL DEFAULT 0, ""ROWNo"" TEXT, ""Creator"" TEXT, ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""CurrentStatus"" TEXT NOT NULL DEFAULT '', ""Note"" TEXT, ""CreatedBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerROWarrantyReportTransactions_OrgId_ROWId"" ON ""SerROWarrantyReportTransactions"" (""OrgId"", ""ROWId"")",
            // Wave 4 SQLite tables & indexes
            $@"CREATE TABLE IF NOT EXISTS ""SerInvStockIns"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""StockInNo"" TEXT NOT NULL DEFAULT '', ""StockInType"" TEXT NOT NULL DEFAULT '1', ""StockInDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""Description"" TEXT, ""DriverName"" TEXT, ""DrivingLicense"" TEXT, ""DriverID"" TEXT, ""TruckNo"" TEXT, ""StockOutNo"" TEXT,
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT, ""SupplierID"" TEXT NOT NULL DEFAULT '', ""UserCode"" TEXT, ""Status"" TEXT NOT NULL DEFAULT '1',
                ""DealerCode"" TEXT, ""BillNo"" TEXT, ""IsAdjustment"" TEXT NOT NULL DEFAULT '0', ""AdjustmentBy"" TEXT, ""AdjustmentDate"" TEXT, ""AdjustmentNote"" TEXT,
                ""OldStockInID"" INTEGER, ""RejectBy"" TEXT, ""RejectDate"" TEXT, ""RejectDescription"" TEXT, ""OrderPartId"" INTEGER, ""OrderPartNo"" TEXT,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""TSTRequestNo"" TEXT, ""SupplierName"" TEXT, ""UserName"" TEXT,
                ""OldStockInNo"" TEXT, ""OrderPartType"" TEXT, ""FlagOrderNCC"" TEXT NOT NULL DEFAULT '0', ""StaffID"" TEXT NOT NULL DEFAULT '', ""StockCommitted"" INTEGER NOT NULL DEFAULT 0)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvStockIns_OrgId_StockInNo"" ON ""SerInvStockIns"" (""OrgId"", ""StockInNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerInvStockInDetails"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""StockInID"" INTEGER NOT NULL DEFAULT 0, ""StockInNO"" TEXT NOT NULL DEFAULT '', ""PartID"" INTEGER NOT NULL DEFAULT 0,
                ""PartCode"" TEXT, ""VieName"" TEXT, ""Unit"" TEXT, ""Quantity"" TEXT NOT NULL DEFAULT '0', ""Description"" TEXT, ""StockOutOrderNo"" TEXT,
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT, ""DealerCode"" TEXT, ""PlanLocationID"" TEXT, ""PlanLocationName"" TEXT, ""PlanLocationCode"" TEXT,
                ""ActualLocationID"" TEXT, ""Price"" TEXT NOT NULL DEFAULT '0', ""VAT"" TEXT NOT NULL DEFAULT '10', ""InStock"" TEXT NOT NULL DEFAULT '0',
                ""BeforeTax"" TEXT NOT NULL DEFAULT '0', ""AfterTax"" TEXT NOT NULL DEFAULT '0', ""GCOLCOLOR"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvStockInDetails_OrgId_StockInID_PartID"" ON ""SerInvStockInDetails"" (""OrgId"", ""StockInID"", ""PartID"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstOrderComplainTypes"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""OrderComplainType"" TEXT NOT NULL DEFAULT '', ""OrderComplainTypeName"" TEXT NOT NULL DEFAULT '', ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstOrderComplainTypes_OrgId_OrderComplainType"" ON ""MstOrderComplainTypes"" (""OrgId"", ""OrderComplainType"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstOrderComplainImageTypes"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""OrderComplainImageType"" TEXT NOT NULL DEFAULT '', ""OrderComplainImageName"" TEXT NOT NULL DEFAULT '', ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstOrderComplainImageTypes_OrgId_OrderComplainImageType"" ON ""MstOrderComplainImageTypes"" (""OrgId"", ""OrderComplainImageType"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerOrderComplains"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""OrderComplainNo"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT, ""DealerName"" TEXT, ""OrderComplainType"" TEXT NOT NULL DEFAULT '', ""OrderComplainTypeName"" TEXT,
                ""PartCode"" TEXT NOT NULL DEFAULT '', ""VieName"" TEXT, ""Quantity"" TEXT NOT NULL DEFAULT '0', ""VINCode"" TEXT, ""Description"" TEXT,
                ""RequestOrderNo"" TEXT, ""OrderNo"" TEXT, ""TSTOrderComplainNo"" TEXT, ""TSTEmployeeCode"" TEXT, ""TSTSolution"" TEXT, ""TSTID"" TEXT, ""TSTLUDTime"" TEXT,
                ""TransportUnit"" TEXT, ""DeliveryDateTime"" TEXT, ""DeliveryBy"" TEXT, ""DeliveryLocation"" TEXT, ""ReceiveBy"" TEXT, ""AssembleDateTime"" TEXT, ""AssembleBy"" TEXT,
                ""CreateDTime"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreateBy"" TEXT, ""DMSOrderComplainStatus"" TEXT NOT NULL DEFAULT 'P',
                ""TSTOrderComplainStatus"" TEXT, ""LogLUDTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerOrderComplains_OrgId_OrderComplainNo"" ON ""SerOrderComplains"" (""OrgId"", ""OrderComplainNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerOrderComplainAttachFiles"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""OrderComplainId"" INTEGER NOT NULL DEFAULT 0, ""OrderComplainNo"" TEXT NOT NULL DEFAULT '', ""OrderComplainImageType"" TEXT NOT NULL DEFAULT '',
                ""OrderComplainImageName"" TEXT, ""ImageName"" TEXT NOT NULL DEFAULT '', ""ImagePath"" TEXT)",
            $@"CREATE TABLE IF NOT EXISTS ""MstSerAppTypes"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""AppTypeCode"" TEXT NOT NULL DEFAULT '', ""AppTypeName"" TEXT NOT NULL DEFAULT '')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstSerAppTypes_OrgId_AppTypeCode"" ON ""MstSerAppTypes"" (""OrgId"", ""AppTypeCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerCavities"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""CavityNo"" TEXT NOT NULL DEFAULT '', ""CavityName"" TEXT NOT NULL DEFAULT '', ""CavityType"" TEXT, ""DealerCode"" TEXT, ""IsActive"" TEXT NOT NULL DEFAULT '1', ""Note"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCavities_OrgId_CavityNo"" ON ""SerCavities"" (""OrgId"", ""CavityNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerApps"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""AppNo"" TEXT NOT NULL DEFAULT '', ""ReceptionFNo"" TEXT, ""DealerCode"" TEXT, ""CusID"" INTEGER NOT NULL DEFAULT 0,
                ""CusName"" TEXT, ""CusTel"" TEXT, ""CusMobile"" TEXT, ""CusAddress"" TEXT, ""OwnerName"" TEXT, ""TaxCode"" TEXT,
                ""ProvinceCode"" TEXT, ""ProvinceName"" TEXT, ""DistrictCode"" TEXT, ""DistrictName"" TEXT,
                ""CarID"" INTEGER NOT NULL DEFAULT 0, ""PlateNo"" TEXT, ""FrameNo"" TEXT, ""EngineNo"" TEXT, ""ColorCode"" TEXT, ""ProductionCode"" TEXT, ""ProductYear"" TEXT, ""MemberCarID"" TEXT,
                ""TradeMarkCode"" TEXT, ""TradeMarkName"" TEXT, ""ModelID"" TEXT, ""ModelName"" TEXT, ""TrademarkNameModel"" TEXT,
                ""UserName"" TEXT, ""Creator"" TEXT, ""Source"" TEXT NOT NULL DEFAULT 'DMS', ""EngineerName"" TEXT, ""CVDVCode"" TEXT,
                ""CavityID"" TEXT NOT NULL DEFAULT '', ""CavityName"" TEXT, ""sc_CavityNo"" TEXT, ""sc_CavityName"" TEXT,
                ""se_EngineerNo"" TEXT, ""se_EngineerId"" TEXT, ""se_EngineerName"" TEXT, ""srf_ReceptionFNo"" TEXT,
                ""AppDateTimeFrom"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""AppTimeFrom"" TEXT NOT NULL DEFAULT '08:00:00',
                ""AppDateTime"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""AppTime"" TEXT NOT NULL DEFAULT '17:00:00',
                ""AppStatus"" TEXT NOT NULL DEFAULT '1', ""CusRequest"" TEXT, ""AppTypeCode"" TEXT NOT NULL DEFAULT '',
                ""ROID"" INTEGER, ""RONo"" TEXT, ""InsNo"" TEXT, ""Note"" TEXT, ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerApps_OrgId_AppNo"" ON ""SerApps"" (""OrgId"", ""AppNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerAppServiceItems"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""AppId"" INTEGER NOT NULL DEFAULT 0, ""SerID"" TEXT NOT NULL DEFAULT '', ""SerCode"" TEXT, ""SerName"" TEXT, ""Note"" TEXT, ""StdManHour"" TEXT NOT NULL DEFAULT '1')",
            $@"CREATE TABLE IF NOT EXISTS ""SerAppPartItems"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""AppId"" INTEGER NOT NULL DEFAULT 0, ""PartID"" INTEGER NOT NULL DEFAULT 0, ""PartCode"" TEXT, ""VieName"" TEXT, ""EngName"" TEXT, ""Unit"" TEXT,
                ""InventoryQuantity"" TEXT NOT NULL DEFAULT '0', ""Quantity"" TEXT NOT NULL DEFAULT '0', ""Note"" TEXT, ""Need"" TEXT NOT NULL DEFAULT '0')",
            $@"CREATE TABLE IF NOT EXISTS ""SerTechnicalLibraries"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""TechnicalLibraryCode"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT, ""DealerName"" TEXT, ""PlateNo"" TEXT,
                ""Model"" TEXT NOT NULL DEFAULT '', ""Engine"" TEXT NOT NULL DEFAULT '', ""Gear"" TEXT, ""Version"" TEXT NOT NULL DEFAULT '',
                ""ReRepairType"" TEXT NOT NULL DEFAULT '', ""ReRepairRemark"" TEXT, ""ReRepairFeedback"" TEXT NOT NULL DEFAULT '',
                ""ReRepairReason"" TEXT NOT NULL DEFAULT '', ""ReRepairSolution"" TEXT NOT NULL DEFAULT '', ""ExclusionTest"" TEXT,
                ""Type"" TEXT NOT NULL DEFAULT '0', ""Remark"" TEXT, ""IsActive"" TEXT NOT NULL DEFAULT '0', ""ApprovedDate"" TEXT, ""ApprovedBy"" TEXT,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerTechnicalLibraries_OrgId_TechnicalLibraryCode"" ON ""SerTechnicalLibraries"" (""OrgId"", ""TechnicalLibraryCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerCampaignMarketings"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""CamMarketingNo"" TEXT NOT NULL DEFAULT '', ""CreateDTime"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreateBy"" TEXT,
                ""CamMarketingName"" TEXT NOT NULL DEFAULT '', ""CamMarketingDesc"" TEXT, ""EffDateStart"" TEXT, ""WarrantyDateStart"" TEXT,
                ""EffDateEnd"" TEXT, ""WarrantyDateEnd"" TEXT, ""ConditionPlateNo"" TEXT, ""ConditionDealer"" TEXT, ""ConditionFullVIN"" TEXT, ""ConditionVIN"" TEXT,
                ""ApprDTime"" TEXT, ""ApprBy"" TEXT, ""CamMarketingStatus"" TEXT NOT NULL DEFAULT 'P', ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCampaignMarketings_OrgId_CamMarketingNo"" ON ""SerCampaignMarketings"" (""OrgId"", ""CamMarketingNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerCampaignMarketingParts"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""CampaignMarketingId"" INTEGER NOT NULL DEFAULT 0, ""CamMarketingNo"" TEXT NOT NULL DEFAULT '', ""PartCode"" TEXT NOT NULL DEFAULT '',
                ""PercentDiscount"" TEXT NOT NULL DEFAULT '0', ""CamMarketingPartStatus"" TEXT NOT NULL DEFAULT 'P')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCampaignMarketingParts_OrgId_CampaignMarketingId_PartCode"" ON ""SerCampaignMarketingParts"" (""OrgId"", ""CampaignMarketingId"", ""PartCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerCampaignMarketingVINs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""CampaignMarketingId"" INTEGER NOT NULL DEFAULT 0, ""CamMarketingNo"" TEXT NOT NULL DEFAULT '', ""VIN"" TEXT NOT NULL DEFAULT '',
                ""CamMarketingVINStatus"" TEXT NOT NULL DEFAULT 'P')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCampaignMarketingVINs_OrgId_CampaignMarketingId_VIN"" ON ""SerCampaignMarketingVINs"" (""OrgId"", ""CampaignMarketingId"", ""VIN"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerCampaignMarketingFullVINs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""CampaignMarketingId"" INTEGER NOT NULL DEFAULT 0, ""CamMarketingNo"" TEXT NOT NULL DEFAULT '', ""FullVIN"" TEXT NOT NULL DEFAULT '',
                ""CamMarketingFullVINStatus"" TEXT NOT NULL DEFAULT 'P')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCampaignMarketingFullVINs_OrgId_CampaignMarketingId_FullVIN"" ON ""SerCampaignMarketingFullVINs"" (""OrgId"", ""CampaignMarketingId"", ""FullVIN"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerCampaignMarketingDealers"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""CampaignMarketingId"" INTEGER NOT NULL DEFAULT 0, ""CamMarketingNo"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT NOT NULL DEFAULT '',
                ""CamMarketingDealerStatus"" TEXT NOT NULL DEFAULT 'P')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCampaignMarketingDealers_OrgId_CampaignMarketingId_DealerCode"" ON ""SerCampaignMarketingDealers"" (""OrgId"", ""CampaignMarketingId"", ""DealerCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerCampaignMarketingPlateNos"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""CampaignMarketingId"" INTEGER NOT NULL DEFAULT 0, ""CamMarketingNo"" TEXT NOT NULL DEFAULT '', ""StartPlateNo"" TEXT NOT NULL DEFAULT '',
                ""CamMarketingPlateNoStatus"" TEXT NOT NULL DEFAULT 'P')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCampaignMarketingPlateNos_OrgId_CampaignMarketingId_StartPlateNo"" ON ""SerCampaignMarketingPlateNos"" (""OrgId"", ""CampaignMarketingId"", ""StartPlateNo"")",
            // Wave 5 SQLite tables & unique indexes
            $@"CREATE TABLE IF NOT EXISTS ""SerMstServiceTypes"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""TypeID"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT, ""TypeName"" TEXT NOT NULL DEFAULT '',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLuBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstServiceTypes_OrgId_TypeID"" ON ""SerMstServiceTypes"" (""OrgId"", ""TypeID"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerCampaigns"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""CamNo"" TEXT NOT NULL DEFAULT '', ""CamName"" TEXT NOT NULL DEFAULT '',
                ""StartDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""FinishedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""Note"" TEXT, ""DealerCode"" TEXT, ""IsActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCampaigns_OrgId_CamNo"" ON ""SerCampaigns"" (""OrgId"", ""CamNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerCamContacts"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""CamId"" INTEGER NOT NULL DEFAULT 0, ""CusID"" INTEGER, ""CarID"" INTEGER NOT NULL DEFAULT 0,
                ""CusName"" TEXT, ""Tel"" TEXT, ""Mobile"" TEXT, ""Email"" TEXT, ""Address"" TEXT,
                ""ContName"" TEXT, ""ContTel"" TEXT, ""ContMobile"" TEXT, ""ContEmail"" TEXT,
                ""PlateNo"" TEXT, ""TradeMarkCode"" TEXT, ""ModelName"" TEXT, ""ContactDate"" TEXT,
                ""Status"" TEXT NOT NULL DEFAULT '0', ""NewStatus"" TEXT, ""Remark"" TEXT)",
            $@"CREATE TABLE IF NOT EXISTS ""BtlBulletins"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""BulletinNo"" TEXT NOT NULL DEFAULT '', ""BulletinNoHMC"" TEXT NOT NULL DEFAULT '',
                ""CreateDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""DateExpired"" TEXT,
                ""FileNameAttachment"" TEXT, ""FileAttachmentBase64"" TEXT, ""IsActive"" TEXT NOT NULL DEFAULT '1',
                ""Status"" TEXT NOT NULL DEFAULT 'P', ""Remark"" TEXT, ""UserCreate"" TEXT,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT,
                ""VinNo"" TEXT, ""PartCode"" TEXT, ""PartName"" TEXT, ""SerCode"" TEXT, ""SerName"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_BtlBulletins_OrgId_BulletinNo"" ON ""BtlBulletins"" (""OrgId"", ""BulletinNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""BtlBulletinDtls"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""BulletinId"" INTEGER NOT NULL DEFAULT 0, ""BulletinNo"" TEXT, ""BulletinNoHMC"" TEXT, ""DateExpired"" TEXT,
                ""SerCode"" TEXT NOT NULL DEFAULT '', ""SerName"" TEXT, ""PartCode"" TEXT, ""PartName"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_BtlBulletinDtls_OrgId_BulletinId_SerCode_PartCode"" ON ""BtlBulletinDtls"" (""OrgId"", ""BulletinId"", ""SerCode"", ""PartCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""BtlBulletinVINs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""BulletinId"" INTEGER NOT NULL DEFAULT 0, ""VinNo"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT, ""Status"" TEXT NOT NULL DEFAULT 'P')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_BtlBulletinVINs_OrgId_BulletinId_VinNo"" ON ""BtlBulletinVINs"" (""OrgId"", ""BulletinId"", ""VinNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerSupplierPayments"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""SupplierPaymentNo"" TEXT NOT NULL DEFAULT '', ""SupplierID"" TEXT NOT NULL DEFAULT '', ""SupplierName"" TEXT,
                ""Address"" TEXT, ""DealerCode"" TEXT, ""CreateDTime"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""PaymentDTime"" TEXT,
                ""SupplierPaymentStatus"" TEXT NOT NULL DEFAULT 'P', ""Description"" TEXT, ""CreateBy"" TEXT,
                ""LogLUBy"" TEXT, ""LogLUDTime"" TEXT, ""ApprDTime"" TEXT, ""ApprBy"" TEXT, ""PaymentBy"" TEXT,
                ""PaymentType"" TEXT, ""TSTRequestNo"" TEXT, ""OrderPartNo"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerSupplierPayments_OrgId_SupplierPaymentNo"" ON ""SerSupplierPayments"" (""OrgId"", ""SupplierPaymentNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerSupplierPaymentDtls"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""SupplierPaymentId"" INTEGER NOT NULL DEFAULT 0, ""SupplierPaymentNo"" TEXT NOT NULL DEFAULT '',
                ""PartID"" INTEGER NOT NULL DEFAULT 0, ""PartCode"" TEXT, ""VieName"" TEXT, ""Unit"" TEXT,
                ""StockInID"" INTEGER NOT NULL DEFAULT 0, ""StockInNo"" TEXT NOT NULL DEFAULT '',
                ""QtyPay"" TEXT NOT NULL DEFAULT '0', ""Price"" TEXT NOT NULL DEFAULT '0', ""VAT"" TEXT NOT NULL DEFAULT '0',
                ""PriceAfterVAT"" TEXT NOT NULL DEFAULT '0', ""QtyInventory"" TEXT NOT NULL DEFAULT '0',
                ""LocationID"" TEXT, ""LocationCode"" TEXT, ""LocationName"" TEXT,
                ""SupplierPaymentDtlStatus"" TEXT NOT NULL DEFAULT 'P', ""LogLUDTime"" TEXT, ""LogLUBy"" TEXT)",
            // Wave 6 SQLite tables & unique indexes
            $@"CREATE TABLE IF NOT EXISTS ""SerMstROWarrantyRenewals"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""VIN"" TEXT NOT NULL DEFAULT '', ""WrtReneCateCode"" TEXT NOT NULL DEFAULT '', ""WrtReneCateName"" TEXT NOT NULL DEFAULT '',
                ""WrtReneDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""Remark"" TEXT, ""DealerCode"" TEXT, ""IsActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerMstROWarrantyRenewals_OrgId_VIN_WrtReneCateCode"" ON ""SerMstROWarrantyRenewals"" (""OrgId"", ""VIN"", ""WrtReneCateCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""IcicClaimByPlateNos"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ClaimNo"" TEXT NOT NULL DEFAULT '', ""PlateNo"" TEXT NOT NULL DEFAULT '', ""FrameNo"" TEXT,
                ""CreatDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""ReceiveDate"" TEXT, ""DealerCode"" TEXT,
                ""CusRequest"" TEXT, ""ProcessDetail"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_IcicClaimByPlateNos_OrgId_ClaimNo"" ON ""IcicClaimByPlateNos"" (""OrgId"", ""ClaimNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""DlrPDIRequests"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""DlrPDIReqNo"" TEXT NOT NULL DEFAULT '',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""ApprovedDate"" TEXT, ""Remark"" TEXT,
                ""DlrPDIReqStatus"" TEXT NOT NULL DEFAULT 'A', ""CreatedBy"" TEXT, ""FlagAccessory"" TEXT NOT NULL DEFAULT '0',
                ""VinTotal"" INTEGER NOT NULL DEFAULT 0, ""VinFTotal"" INTEGER NOT NULL DEFAULT 0)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DlrPDIRequests_OrgId_DlrPDIReqNo"" ON ""DlrPDIRequests"" (""OrgId"", ""DlrPDIReqNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""DlrPDIRequestDtls"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DlrPDIRequestId"" INTEGER NOT NULL DEFAULT 0, ""DlrPDIReqNo"" TEXT NOT NULL DEFAULT '', ""VIN"" TEXT NOT NULL DEFAULT '',
                ""CVModelCode"" TEXT, ""MCMModelName"" TEXT, ""CVSpecCode"" TEXT, ""MCSSpecDescription"" TEXT, ""MCCColorNameVn"" TEXT,
                ""DCDDlvExpectedDate"" TEXT, ""DlrContractNo"" TEXT, ""DDCFullName"" TEXT, ""RONo"" TEXT, ""ROCreatedDate"" TEXT, ""ROStatus"" TEXT,
                ""DlrPDIReqDtlStatus"" TEXT NOT NULL DEFAULT 'A', ""CVSerialNo"" TEXT, ""CVBatteryNo"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DlrPDIRequestDtls_OrgId_DlrPDIRequestId_VIN"" ON ""DlrPDIRequestDtls"" (""OrgId"", ""DlrPDIRequestId"", ""VIN"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstBOMs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""BOMCode"" TEXT NOT NULL DEFAULT '', ""BOMDesc"" TEXT NOT NULL DEFAULT '', ""Remark"" TEXT,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstBOMs_OrgId_BOMCode"" ON ""MstBOMs"" (""OrgId"", ""BOMCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstBOMDtls"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""BOMId"" INTEGER NOT NULL DEFAULT 0, ""BOMCode"" TEXT NOT NULL DEFAULT '', ""PartCode"" TEXT NOT NULL DEFAULT '',
                ""PartName"" TEXT, ""Unit"" TEXT, ""QtyMin"" TEXT NOT NULL DEFAULT '0', ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstBOMDtls_OrgId_BOMId_PartCode"" ON ""MstBOMDtls"" (""OrgId"", ""BOMId"", ""PartCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstCalendars"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""CalendarType"" TEXT NOT NULL DEFAULT 'DEFAULT', ""Date"" TEXT NOT NULL DEFAULT '', ""StatusValue"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstCalendars_OrgId_CalendarType_Date"" ON ""MstCalendars"" (""OrgId"", ""CalendarType"", ""Date"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstCompartments"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""CompartmentCode"" TEXT NOT NULL DEFAULT '', ""CompartmentName"" TEXT NOT NULL DEFAULT '', ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstCompartments_OrgId_CompartmentCode"" ON ""MstCompartments"" (""OrgId"", ""CompartmentCode"")",
            // Wave 7 SQLite tables & unique indexes
            $@"CREATE TABLE IF NOT EXISTS ""MstTempPrintTypes"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""TempPrintType"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT, ""TempPrintName"" TEXT NOT NULL DEFAULT '', ""Remark"" TEXT,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDTimeUTC"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstTempPrintTypes_OrgId_TempPrintType"" ON ""MstTempPrintTypes"" (""OrgId"", ""TempPrintType"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstTempPrintGroups"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""TempPrintType"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT, ""TempGrpPrintBody"" TEXT, ""Remark"" TEXT,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDTimeUTC"" TEXT, ""LogLUBy"" TEXT, ""LinkPDF"" TEXT, ""TempPrint"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_MstTempPrintGroups_OrgId_TempPrintType_DealerCode"" ON ""MstTempPrintGroups"" (""OrgId"", ""TempPrintType"", ""DealerCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""DlrMstDealerContractFormPrints"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""TempPrint"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT NOT NULL DEFAULT '', ""TempPrintType"" TEXT NOT NULL DEFAULT '',
                ""TempPrintName"" TEXT, ""TempPrintBody"" TEXT, ""CreateDTimeUTC"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreateBy"" TEXT,
                ""Remark"" TEXT, ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDTimeUTC"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DlrMstDealerContractFormPrints_OrgId_TempPrint"" ON ""DlrMstDealerContractFormPrints"" (""OrgId"", ""TempPrint"")",
            $@"CREATE TABLE IF NOT EXISTS ""FileSvFiles"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""FileId"" TEXT NOT NULL DEFAULT '', ""NodeID"" TEXT, ""NetworkID"" TEXT, ""SolutionCode"" TEXT, ""FileUrlLocal"" TEXT, ""FileUrlFS"" TEXT,
                ""FileFullName"" TEXT NOT NULL DEFAULT '', ""FileType"" TEXT NOT NULL DEFAULT '', ""FileSize"" INTEGER NOT NULL DEFAULT 0, ""FileContent"" TEXT,
                ""RefNo"" TEXT, ""RefType"" TEXT, ""FileIdDelete"" TEXT, ""CreateDTimeUTC"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreateBy"" TEXT,
                ""LUDTimeUTC"" TEXT, ""LUBy"" TEXT, ""UpdDTimeUTC"" TEXT, ""UpdBy"" TEXT, ""DeleteDTimeUTC"" TEXT, ""DeleteBy"" TEXT,
                ""FlagIsDeleted"" TEXT NOT NULL DEFAULT '0', ""FlagIsRecycle"" TEXT NOT NULL DEFAULT '0', ""LogLUDTimeUTC"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_FileSvFiles_OrgId_FileId"" ON ""FileSvFiles"" (""OrgId"", ""FileId"")",
            $@"CREATE TABLE IF NOT EXISTS ""JdpMstJDPowerTerms"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""JDPTermCode"" TEXT NOT NULL DEFAULT '', ""JDPTermName"" TEXT NOT NULL DEFAULT '',
                ""JDPStartDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""JPDEndDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT,
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_JdpMstJDPowerTerms_OrgId_JDPTermCode"" ON ""JdpMstJDPowerTerms"" (""OrgId"", ""JDPTermCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""JdpMstJDPowerTermDtls"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""JdpTermId"" INTEGER NOT NULL DEFAULT 0, ""JDPTermCode"" TEXT NOT NULL DEFAULT '', ""VIN"" TEXT NOT NULL DEFAULT '',
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_JdpMstJDPowerTermDtls_OrgId_JdpTermId_VIN"" ON ""JdpMstJDPowerTermDtls"" (""OrgId"", ""JdpTermId"", ""VIN"")",
            $@"CREATE TABLE IF NOT EXISTS ""SysObjects"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ObjectCode"" TEXT NOT NULL DEFAULT '', ""ObjectName"" TEXT NOT NULL DEFAULT '', ""ServiceCode"" TEXT,
                ""ObjectType"" TEXT NOT NULL DEFAULT 'MENU', ""FlagExecModal"" TEXT NOT NULL DEFAULT '0', ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""BizUserType"" TEXT, ""DealerCode"" TEXT, ""PartnerCode"" TEXT NOT NULL DEFAULT 'WEB')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysObjects_OrgId_ObjectCode_PartnerCode"" ON ""SysObjects"" (""OrgId"", ""ObjectCode"", ""PartnerCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""MapSGSOs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""GroupCode"" TEXT NOT NULL DEFAULT '', ""ObjectCode"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT, ""PartnerCode"" TEXT NOT NULL DEFAULT 'WEB',
                ""BizUserType"" TEXT, ""so_ObjectCode"" TEXT, ""so_ObjectName"" TEXT, ""so_ServiceCode"" TEXT, ""so_ObjectType"" TEXT,
                ""so_FlagExecModal"" TEXT, ""so_FlagActive"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MapSGSOs_OrgId_GroupCode_ObjectCode_DealerCode_PartnerCode"" ON ""MapSGSOs"" (""OrgId"", ""GroupCode"", ""ObjectCode"", ""DealerCode"", ""PartnerCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""SysGroups"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""GroupCode"" TEXT NOT NULL DEFAULT '', ""GroupName"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT, ""PartnerCode"" TEXT NOT NULL DEFAULT 'WEB',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysGroups_OrgId_GroupCode_DealerCode_PartnerCode"" ON ""SysGroups"" (""OrgId"", ""GroupCode"", ""DealerCode"", ""PartnerCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""SysUsers"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""UserCode"" TEXT NOT NULL DEFAULT '', ""UserName"" TEXT NOT NULL DEFAULT '', ""SUDealerCode"" TEXT,
                ""FlagSysAdmin"" TEXT NOT NULL DEFAULT '0', ""SUFlagActive"" TEXT NOT NULL DEFAULT '1', ""UserPhone"" TEXT, ""UserEmail"" TEXT,
                ""PartnerCode"" TEXT NOT NULL DEFAULT 'WEB')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysUsers_OrgId_UserCode_PartnerCode"" ON ""SysUsers"" (""OrgId"", ""UserCode"", ""PartnerCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""MapSGSUs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""GroupCode"" TEXT NOT NULL DEFAULT '', ""GroupName"" TEXT, ""sg_GroupName"" TEXT, ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""UserName"" TEXT, ""su_UserName"" TEXT, ""SUDealerCode"" TEXT, ""FlagSysAdmin"" TEXT, ""SUFlagActive"" TEXT,
                ""UserPhone"" TEXT, ""UserEmail"" TEXT, ""PartnerCode"" TEXT NOT NULL DEFAULT 'WEB', ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MapSGSUs_OrgId_GroupCode_UserCode_SUDealerCode_PartnerCode"" ON ""MapSGSUs"" (""OrgId"", ""GroupCode"", ""UserCode"", ""SUDealerCode"", ""PartnerCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstCarModelStds"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ModelCode"" TEXT NOT NULL DEFAULT '', ""ModelName"" TEXT NOT NULL DEFAULT '', ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""Remark"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstCarModelStds_OrgId_ModelCode"" ON ""MstCarModelStds"" (""OrgId"", ""ModelCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstDealerBankAccounts"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""AccountNo"" TEXT NOT NULL DEFAULT '', ""Idx"" INTEGER NOT NULL DEFAULT 0,
                ""AccountName"" TEXT NOT NULL DEFAULT '', ""AccountBankName"" TEXT NOT NULL DEFAULT '', ""AccountBankBin"" TEXT,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""Remark"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDealerBankAccounts_OrgId_DealerCode_AccountNo"" ON ""MstDealerBankAccounts"" (""OrgId"", ""DealerCode"", ""AccountNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstDealers"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""AreaCode"" TEXT, ""BUCode"" TEXT, ""BUPattern"" TEXT, ""DealerName"" TEXT NOT NULL DEFAULT '',
                ""DealerStatus"" TEXT, ""DealerScale"" TEXT, ""CompanyName"" TEXT, ""CompanyAddress"" TEXT, ""ShowroomAddress"" TEXT,
                ""PhoneNo"" TEXT, ""FaxNo"" TEXT, ""GarageAddress"" TEXT, ""GaragePhoneNo"" TEXT, ""GarageFaxNo"" TEXT,
                ""DirectorName"" TEXT, ""DirectorPhoneNo"" TEXT, ""DirectorEmail"" TEXT, ""SalesManagerName"" TEXT, ""SalesManagerPhoneNo"" TEXT, ""SalesManagerEmail"" TEXT,
                ""GarageManagerName"" TEXT, ""GarageManagerPhoneNo"" TEXT, ""GarageManagerEmail"" TEXT, ""TaxCode"" TEXT, ""ContactName"" TEXT,
                ""Remark"" TEXT, ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT,
                ""FlagDealerHTC"" TEXT NOT NULL DEFAULT '1', ""ProvinceCode"" TEXT, ""FlagHQ"" TEXT NOT NULL DEFAULT '0', ""WarrantyStaffInCharge"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDealers_OrgId_DealerCode"" ON ""MstDealers"" (""OrgId"", ""DealerCode"")",
            // Wave 8 SQLite tables & unique indexes
            $@"CREATE TABLE IF NOT EXISTS ""MstDealerTargetTypes"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""TargetTypeCode"" TEXT NOT NULL DEFAULT '', ""Idx"" INTEGER NOT NULL DEFAULT 0, ""TargetTypeName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""Remark"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDealerTargetTypes_OrgId_TargetTypeCode"" ON ""MstDealerTargetTypes"" (""OrgId"", ""TargetTypeCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstDealerTargets"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""TargetYear"" TEXT NOT NULL DEFAULT '', ""CreatedBy"" TEXT, ""CreatedDateTime"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""UpdateBy"" TEXT, ""UpdateDateTime"" TEXT, ""LogLUBy"" TEXT, ""LogLUDateTime"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDealerTargets_OrgId_TargetYear"" ON ""MstDealerTargets"" (""OrgId"", ""TargetYear"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstDealerTargetDetails"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerTargetId"" INTEGER NOT NULL DEFAULT 0, ""TargetYear"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT NOT NULL DEFAULT '',
                ""DealerName"" TEXT, ""TargetMonth"" TEXT NOT NULL DEFAULT '', ""TargetTypeCode"" TEXT NOT NULL DEFAULT '',
                ""TargetValue"" INTEGER NOT NULL DEFAULT 0, ""CreatedBy"" TEXT, ""CreatedDateTime"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""LogLUBy"" TEXT, ""LogLUDateTime"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDealerTargetDetails_OrgId_DealerTargetId_DealerCode_TargetMonth_TargetTypeCode"" ON ""MstDealerTargetDetails"" (""OrgId"", ""DealerTargetId"", ""DealerCode"", ""TargetMonth"", ""TargetTypeCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstDeliveryLocations"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DeliveryLocationCode"" TEXT NOT NULL DEFAULT '', ""DeliveryLocationName"" TEXT NOT NULL DEFAULT '',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""DealerName"" TEXT, ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDeliveryLocations_OrgId_DealerCode_DeliveryLocationCode"" ON ""MstDeliveryLocations"" (""OrgId"", ""DealerCode"", ""DeliveryLocationCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstDistricts"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ProvinceCode"" TEXT NOT NULL DEFAULT '', ""DistrictCode"" TEXT NOT NULL DEFAULT '', ""DistrictName"" TEXT NOT NULL DEFAULT '',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDistricts_OrgId_ProvinceCode_DistrictCode"" ON ""MstDistricts"" (""OrgId"", ""ProvinceCode"", ""DistrictCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstParams"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ParamCode"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT NOT NULL DEFAULT '', ""ParamValue"" TEXT NOT NULL DEFAULT '',
                ""ParamType"" TEXT NOT NULL DEFAULT '', ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstParams_OrgId_DealerCode_ParamType_ParamCode"" ON ""MstParams"" (""OrgId"", ""DealerCode"", ""ParamType"", ""ParamCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstPlateColors"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""PlateColorCode"" TEXT NOT NULL DEFAULT '', ""PlateColorName"" TEXT NOT NULL DEFAULT '', ""ColorHexCode"" TEXT NOT NULL DEFAULT '')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstPlateColors_OrgId_PlateColorCode"" ON ""MstPlateColors"" (""OrgId"", ""PlateColorCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstProvinces"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ProvinceCode"" TEXT NOT NULL DEFAULT '', ""AreaCode"" TEXT, ""ProvinceName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT,
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstProvinces_OrgId_ProvinceCode"" ON ""MstProvinces"" (""OrgId"", ""ProvinceCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstStaffs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""StaffCode"" TEXT NOT NULL DEFAULT '', ""StaffName"" TEXT NOT NULL DEFAULT '', ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstStaffs_OrgId_StaffCode"" ON ""MstStaffs"" (""OrgId"", ""StaffCode"")",
            // Wave 9 SQLite tables & unique indexes
            $@"CREATE TABLE IF NOT EXISTS ""MstDeliveryForms"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DeliveryFormCode"" TEXT NOT NULL DEFAULT '', ""DeliveryFormName"" TEXT NOT NULL DEFAULT '', ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDeliveryForms_OrgId_DeliveryFormCode"" ON ""MstDeliveryForms"" (""OrgId"", ""DeliveryFormCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstVINModelOrginals"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""VINCode"" TEXT NOT NULL DEFAULT '', ""ModelCode"" TEXT NOT NULL DEFAULT '', ""OrginalCode"" TEXT NOT NULL DEFAULT '',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT,
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT, ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""Remark"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstVINModelOrginals_OrgId_VINCode"" ON ""MstVINModelOrginals"" (""OrgId"", ""VINCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerEngineers"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""GroupRID"" INTEGER, ""DealerCode"" TEXT NOT NULL DEFAULT '', ""EngineerNo"" TEXT NOT NULL DEFAULT '', ""EngineerName"" TEXT NOT NULL DEFAULT '',
                ""Note"" TEXT, ""IsActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT,
                ""IsEngineer"" TEXT NOT NULL DEFAULT '1', ""PaidCreatedDate"" TEXT, ""StartWorkDate"" TEXT, ""FinishWorkDate"" TEXT,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""GroupRName"" TEXT, ""TypeEngineer"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerEngineers_OrgId_DealerCode_EngineerNo"" ON ""SerEngineers"" (""OrgId"", ""DealerCode"", ""EngineerNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""ReqPartPrices"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ReqPartPriceNo"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT NOT NULL DEFAULT '', ""TSTReqPartPriceID"" TEXT, ""TSTSentDate"" TEXT,
                ""CreateDTime"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreateBy"" TEXT, ""LUDTime"" TEXT, ""LUBy"" TEXT,
                ""ApprDTime"" TEXT, ""ApprBy"" TEXT, ""FinishDTime"" TEXT, ""FinishBy"" TEXT, ""Description"" TEXT,
                ""DMSReqPartPriceStatus"" TEXT NOT NULL DEFAULT 'P', ""TSTReqPartPriceStatus"" TEXT NOT NULL DEFAULT '1',
                ""IsUpdatePrice"" TEXT NOT NULL DEFAULT 'P', ""LogLUDTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_ReqPartPrices_OrgId_ReqPartPriceNo"" ON ""ReqPartPrices"" (""OrgId"", ""ReqPartPriceNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""ReqPartPriceDtls"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ReqPartPriceId"" INTEGER NOT NULL DEFAULT 0, ""ReqPartPriceNo"" TEXT NOT NULL DEFAULT '',
                ""DeliveryFormCode"" TEXT NOT NULL DEFAULT '', ""DeliveryFormName"" TEXT, ""VINCode"" TEXT,
                ""DMSPartCode"" TEXT NOT NULL DEFAULT '', ""VieName"" TEXT, ""ReqPartPriceDtlStatus"" TEXT NOT NULL DEFAULT 'P',
                ""TSTPrice"" TEXT NOT NULL DEFAULT '0', ""DateEffect"" TEXT, ""TSTPartCode"" TEXT, ""Remark"" TEXT,
                ""LogLUDTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_ReqPartPriceDtls_OrgId_ReqPartPriceId_DMSPartCode"" ON ""ReqPartPriceDtls"" (""OrgId"", ""ReqPartPriceId"", ""DMSPartCode"")",
            // Wave 10 SQLite tables & unique indexes
            $@"CREATE TABLE IF NOT EXISTS ""SerGroupRepairs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""GroupRNo"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT NOT NULL DEFAULT '', ""GroupRName"" TEXT NOT NULL DEFAULT '',
                ""Note"" TEXT, ""IsActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerGroupRepairs_OrgId_DealerCode_GroupRNo"" ON ""SerGroupRepairs"" (""OrgId"", ""DealerCode"", ""GroupRNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstLocations"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""LocationCode"" TEXT NOT NULL DEFAULT '', ""LocationName"" TEXT NOT NULL DEFAULT '',
                ""LocationType"" INTEGER NOT NULL DEFAULT 0, ""LocationSurface"" INTEGER NOT NULL DEFAULT 0, ""LocationHight"" INTEGER NOT NULL DEFAULT 0,
                ""StockNo"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT NOT NULL DEFAULT '', ""IsActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstLocations_OrgId_DealerCode_LocationCode"" ON ""SerMstLocations"" (""OrgId"", ""DealerCode"", ""LocationCode"")",
            // Wave 11 SQLite tables & indexes
            $@"CREATE TABLE IF NOT EXISTS ""SerMstTradeMarks"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""TradeMarkCode"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT NOT NULL DEFAULT '', ""TradeMarkName"" TEXT NOT NULL DEFAULT '',
                ""IsActive"" TEXT NOT NULL DEFAULT '1', ""Logo"" TEXT,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstTradeMarks_OrgId_DealerCode_TradeMarkCode"" ON ""SerMstTradeMarks"" (""OrgId"", ""DealerCode"", ""TradeMarkCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstModels"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""TradeMarkCode"" TEXT NOT NULL DEFAULT '', ""ProductionCode"" TEXT,
                ""ModelName"" TEXT NOT NULL DEFAULT '', ""ModelCode"" TEXT NOT NULL DEFAULT '', ""IsActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerMstModels_OrgId_DealerCode_TradeMarkCode_ModelName"" ON ""SerMstModels"" (""OrgId"", ""DealerCode"", ""TradeMarkCode"", ""ModelName"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstCustomerTypes"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""CusTypeName"" TEXT NOT NULL DEFAULT '', ""CusFactor"" REAL NOT NULL DEFAULT 1,
                ""IsActive"" TEXT NOT NULL DEFAULT '1', ""CusPersonType"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstCustomerTypes_OrgId_DealerCode_CusTypeName"" ON ""SerMstCustomerTypes"" (""OrgId"", ""DealerCode"", ""CusTypeName"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstCusServiceFactors"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""CusTypeID"" INTEGER NOT NULL DEFAULT 0, ""SerID"" INTEGER NOT NULL DEFAULT 0,
                ""Factor"" REAL NOT NULL DEFAULT 1, ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstCusServiceFactors_OrgId_DealerCode_SerID_CusTypeID"" ON ""SerMstCusServiceFactors"" (""OrgId"", ""DealerCode"", ""SerID"", ""CusTypeID"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstROMaintanceSettings"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""STT"" INTEGER NOT NULL DEFAULT 0, ""Km"" INTEGER NOT NULL DEFAULT 0, ""Maintances"" INTEGER NOT NULL DEFAULT 0,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstROMaintanceSettings_OrgId_Km"" ON ""SerMstROMaintanceSettings"" (""OrgId"", ""Km"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstROWarrantyPhotoTypes"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ROWPTCode"" TEXT NOT NULL DEFAULT '', ""ROWPTName"" TEXT NOT NULL DEFAULT '', ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstROWarrantyPhotoTypes_OrgId_ROWPTCode"" ON ""SerMstROWarrantyPhotoTypes"" (""OrgId"", ""ROWPTCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstROWarrantyTypePhotoTypes"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ROWTID"" TEXT NOT NULL DEFAULT '', ""ROWPTCode"" TEXT NOT NULL DEFAULT '', ""ROWPTName"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstROWarrantyTypePhotoTypes_OrgId_ROWTID_ROWPTCode"" ON ""SerMstROWarrantyTypePhotoTypes"" (""OrgId"", ""ROWTID"", ""ROWPTCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstROWarrantyWorks"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""STT"" INTEGER NOT NULL DEFAULT 0, ""ROWWorkCode"" TEXT NOT NULL DEFAULT '', ""ROWWorkName"" TEXT NOT NULL DEFAULT '',
                ""Model"" TEXT, ""AppTypeCode"" TEXT, ""Price"" REAL NOT NULL DEFAULT 0, ""RatePrice"" REAL NOT NULL DEFAULT 0,
                ""RateHour"" REAL NOT NULL DEFAULT 0, ""VAT"" REAL NOT NULL DEFAULT 0, ""Remark"" TEXT, ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstROWarrantyWorks_OrgId_ROWWorkCode"" ON ""SerMstROWarrantyWorks"" (""OrgId"", ""ROWWorkCode"")",
            // Wave 12 SQLite tables & indexes
            $@"CREATE TABLE IF NOT EXISTS ""SerInvStocks"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""StockNo"" TEXT NOT NULL DEFAULT '', ""DealerCode"" TEXT NOT NULL DEFAULT '', ""StockName"" TEXT NOT NULL DEFAULT '',
                ""Contact"" TEXT, ""Address"" TEXT NOT NULL DEFAULT '', ""Email"" TEXT, ""Telephone"" TEXT, ""Fax"" TEXT,
                ""Mobi"" TEXT, ""Manager"" TEXT, ""Description"" TEXT, ""IsActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvStocks_OrgId_DealerCode_StockNo"" ON ""SerInvStocks"" (""OrgId"", ""DealerCode"", ""StockNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerInvPartPrices"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""PartID"" INTEGER NOT NULL DEFAULT 0, ""PartCode"" TEXT NOT NULL DEFAULT '',
                ""VieName"" TEXT, ""EngName"" TEXT, ""Price"" REAL NOT NULL DEFAULT 0, ""DateEffect"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""Remark"" TEXT, ""FlagInTST"" TEXT NOT NULL DEFAULT '0', ""IsActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerInvPartPrices_OrgId_DealerCode_PartID_DateEffect"" ON ""SerInvPartPrices"" (""OrgId"", ""DealerCode"", ""PartID"", ""DateEffect"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerInvStockOutOrders"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""StockOutOrderNo"" TEXT NOT NULL DEFAULT '', ""StockOutOrderTime"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""RequestDeliveryTime"" TEXT, ""Priority"" INTEGER, ""Description"" TEXT, ""BackOrderIndex"" INTEGER NOT NULL DEFAULT 0,
                ""Status"" TEXT NOT NULL DEFAULT '1', ""UserCode"" TEXT, ""CusID"" INTEGER, ""CusName"" TEXT, ""ROID"" INTEGER, ""RONo"" TEXT,
                ""StockOutType"" TEXT NOT NULL DEFAULT '1', ""QuoteID"" INTEGER, ""StockOutID"" INTEGER, ""StockNo"" TEXT, ""StockName"" TEXT, ""PlateNo"" TEXT,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvStockOutOrders_OrgId_DealerCode_StockOutOrderNo"" ON ""SerInvStockOutOrders"" (""OrgId"", ""DealerCode"", ""StockOutOrderNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerInvStockOutOrderDetails"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""StockOutOrderID"" INTEGER NOT NULL DEFAULT 0, ""StockOutOrderNo"" TEXT NOT NULL DEFAULT '', ""PartID"" INTEGER NOT NULL DEFAULT 0,
                ""PartCode"" TEXT NOT NULL DEFAULT '', ""VieName"" TEXT, ""Unit"" TEXT, ""OrderQuantity"" REAL NOT NULL DEFAULT 0,
                ""Quantity"" REAL NOT NULL DEFAULT 0, ""SOOQuantity"" REAL NOT NULL DEFAULT 0, ""SOQuantity"" REAL NOT NULL DEFAULT 0,
                ""Price"" REAL NOT NULL DEFAULT 0, ""VAT"" REAL NOT NULL DEFAULT 0, ""MSTPrice"" REAL NOT NULL DEFAULT 0, ""MSTVAT"" REAL NOT NULL DEFAULT 0,
                ""PartPriceID"" TEXT, ""FlagInTST"" TEXT NOT NULL DEFAULT '0', ""InstockQuantity"" REAL NOT NULL DEFAULT 0,
                ""BalanceLocationID"" INTEGER, ""InStockLocationID"" INTEGER, ""Description"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerInvStockOutOrderDetails_OrgId_StockOutOrderID_PartID"" ON ""SerInvStockOutOrderDetails"" (""OrgId"", ""StockOutOrderID"", ""PartID"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerInvStockAdjs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""StockAdjNo"" TEXT NOT NULL DEFAULT '', ""StockAdjDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""Status"" TEXT NOT NULL DEFAULT '1', ""UserCreate"" TEXT, ""UserName"" TEXT, ""Remark"" TEXT,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvStockAdjs_OrgId_DealerCode_StockAdjNo"" ON ""SerInvStockAdjs"" (""OrgId"", ""DealerCode"", ""StockAdjNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerInvStockAdjDetails"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""StockAdjId"" INTEGER NOT NULL DEFAULT 0, ""PartID"" INTEGER NOT NULL DEFAULT 0, ""PartCode"" TEXT NOT NULL DEFAULT '',
                ""VieName"" TEXT, ""Unit"" TEXT, ""Quantity"" REAL NOT NULL DEFAULT 0, ""BalanceQuantity"" REAL NOT NULL DEFAULT 0,
                ""BalanceLocationID"" INTEGER, ""InStockLocationId"" INTEGER NOT NULL DEFAULT 0, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerInvStockAdjDetails_OrgId_StockAdjId_PartID"" ON ""SerInvStockAdjDetails"" (""OrgId"", ""StockAdjId"", ""PartID"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerServicePackages"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""ServicePackageNo"" TEXT NOT NULL DEFAULT '', ""ServicePackageName"" TEXT NOT NULL DEFAULT '',
                ""TakingTime"" REAL NOT NULL DEFAULT 0, ""Description"" TEXT, ""Creator"" TEXT, ""IsPublicFlag"" TEXT NOT NULL DEFAULT '0',
                ""IsUserBasePrice"" TEXT NOT NULL DEFAULT '0', ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT,
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerServicePackages_OrgId_DealerCode_ServicePackageNo"" ON ""SerServicePackages"" (""OrgId"", ""DealerCode"", ""ServicePackageNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerServicePackageServiceItems"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ServicePackageID"" INTEGER NOT NULL DEFAULT 0, ""SerID"" INTEGER NOT NULL DEFAULT 0, ""SerCode"" TEXT NOT NULL DEFAULT '',
                ""SerName"" TEXT, ""Factor"" REAL NOT NULL DEFAULT 1, ""ActManHour"" REAL NOT NULL DEFAULT 1, ""Price"" REAL NOT NULL DEFAULT 0,
                ""VAT"" REAL NOT NULL DEFAULT 0, ""Amount"" REAL NOT NULL DEFAULT 0, ""ExpenseType"" TEXT, ""ROType"" TEXT,
                ""FlagWarranty"" TEXT NOT NULL DEFAULT '0', ""Note"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerServicePackageServiceItems_OrgId_ServicePackageID_SerID"" ON ""SerServicePackageServiceItems"" (""OrgId"", ""ServicePackageID"", ""SerID"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerServicePackagePartItems"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ServicePackageID"" INTEGER NOT NULL DEFAULT 0, ""PartID"" INTEGER NOT NULL DEFAULT 0, ""PartCode"" TEXT NOT NULL DEFAULT '',
                ""VieName"" TEXT, ""EngName"" TEXT, ""Unit"" TEXT, ""Factor"" REAL NOT NULL DEFAULT 1, ""Quantity"" REAL NOT NULL DEFAULT 1,
                ""Price"" REAL NOT NULL DEFAULT 0, ""VAT"" REAL NOT NULL DEFAULT 0, ""Amount"" REAL NOT NULL DEFAULT 0, ""ExpenseType"" TEXT,
                ""FlagInTST"" TEXT NOT NULL DEFAULT '0', ""Note"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerServicePackagePartItems_OrgId_ServicePackageID_PartID"" ON ""SerServicePackagePartItems"" (""OrgId"", ""ServicePackageID"", ""PartID"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerInsuranceContracts"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""InContractNo"" TEXT NOT NULL DEFAULT '', ""InContractCode"" TEXT NOT NULL DEFAULT '',
                ""StartDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""FinishDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""TypePayment"" TEXT NOT NULL DEFAULT '1', ""InsNo"" TEXT NOT NULL DEFAULT '', ""InsVieName"" TEXT,
                ""PaymentLimit"" REAL NOT NULL DEFAULT 0, ""IsActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInsuranceContracts_OrgId_DealerCode_InContractNo"" ON ""SerInsuranceContracts"" (""OrgId"", ""DealerCode"", ""InContractNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerCustomerGroups"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""GroupNo"" TEXT NOT NULL DEFAULT '', ""GroupName"" TEXT NOT NULL DEFAULT '',
                ""Address"" TEXT NOT NULL DEFAULT '', ""TelePhone"" TEXT, ""Fax"" TEXT, ""Email"" TEXT, ""TaxCode"" TEXT,
                ""Description"" TEXT, ""IsActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCustomerGroups_OrgId_DealerCode_GroupNo"" ON ""SerCustomerGroups"" (""OrgId"", ""DealerCode"", ""GroupNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerCustomerGroupCustomers"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""CustomerGroupId"" INTEGER NOT NULL DEFAULT 0, ""GroupNo"" TEXT NOT NULL DEFAULT '', ""CusID"" INTEGER NOT NULL DEFAULT 0,
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""CusName"" TEXT, ""Address"" TEXT, ""Mobile"" TEXT, ""Description"" TEXT,
                ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCustomerGroupCustomers_OrgId_CustomerGroupId_CusID"" ON ""SerCustomerGroupCustomers"" (""OrgId"", ""CustomerGroupId"", ""CusID"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerAssignmentWorks"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ROID"" INTEGER NOT NULL DEFAULT 0, ""DealerCode"" TEXT NOT NULL DEFAULT '', ""RONo"" TEXT, ""PlateNo"" TEXT, ""FrameNo"" TEXT,
                ""ModelCode"" TEXT, ""ModelName"" TEXT,
                ""SCCPlanStartDTime"" TEXT, ""SCCActualStartDTime"" TEXT, ""SCCPlanFinishDTime"" TEXT, ""SCCActualFinishDTime"" TEXT, ""SCCCavityID"" INTEGER,
                ""SCDPlanStartDTime"" TEXT, ""SCDActualStartDTime"" TEXT, ""SCDPlanFinishDTime"" TEXT, ""SCDActualFinishDTime"" TEXT, ""SCDCavityID"" INTEGER,
                ""SCNPlanStartDTime"" TEXT, ""SCNActualStartDTime"" TEXT, ""SCNPlanFinishDTime"" TEXT, ""SCNActualFinishDTime"" TEXT, ""SCNCavityID"" INTEGER,
                ""SCSPlanStartDTime"" TEXT, ""SCSActualStartDTime"" TEXT, ""SCSPlanFinishDTime"" TEXT, ""SCSActualFinishDTime"" TEXT, ""SCSCavityID"" INTEGER,
                ""SCDBPlanStartDTime"" TEXT, ""SCDBActualStartDTime"" TEXT, ""SCDBPlanFinishDTime"" TEXT, ""SCDBActualFinishDTime"" TEXT, ""SCDBCavityID"" INTEGER,
                ""SCLRPlanStartDTime"" TEXT, ""SCLRActualStartDTime"" TEXT, ""SCLRPlanFinishDTime"" TEXT, ""SCLRActualFinishDTime"" TEXT, ""SCLRCavityID"" INTEGER,
                ""SCKSCPlanStartDTime"" TEXT, ""SCKSCActualStartDTime"" TEXT, ""SCKSCPlanFinishDTime"" TEXT, ""SCKSCActualFinishDTime"" TEXT, ""SCKSCCavityID"" INTEGER,
                ""WorkTypeStart"" TEXT, ""WorkTypePause"" TEXT, ""WorkTypeFinish"" TEXT, ""FlagArise"" TEXT, ""WorkTypeArise"" TEXT,
                ""CreateDTime"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreateBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerAssignmentWorks_OrgId_DealerCode_ROID"" ON ""SerAssignmentWorks"" (""OrgId"", ""DealerCode"", ""ROID"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerAssignmentWorkEngineers"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""AssignmentWorkId"" INTEGER NOT NULL DEFAULT 0, ""ROID"" INTEGER NOT NULL DEFAULT 0, ""DealerCode"" TEXT NOT NULL DEFAULT '',
                ""EngineerID"" INTEGER NOT NULL DEFAULT 0, ""EngineerNo"" TEXT, ""EngineerName"" TEXT, ""GroupRID"" TEXT, ""GroupRName"" TEXT,
                ""WorkType"" TEXT NOT NULL DEFAULT '', ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerAssignmentWorkEngineers_OrgId_AssignmentWorkId_EngineerID_WorkType"" ON ""SerAssignmentWorkEngineers"" (""OrgId"", ""AssignmentWorkId"", ""EngineerID"", ""WorkType"")",
            // Wave 13 SQLite tables & indexes
            $@"CREATE TABLE IF NOT EXISTS ""SerPayments"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""CusID"" INTEGER, ""InsNo"" TEXT, ""SupplierID"" INTEGER,
                ""PaymentNo"" TEXT NOT NULL DEFAULT '', ""PaymentType"" TEXT NOT NULL DEFAULT '1', ""PaymentAmount"" TEXT NOT NULL DEFAULT '0',
                ""PayPersonName"" TEXT, ""PayPersonIDCardNo"" TEXT, ""PayDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""Note"" TEXT,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerPayments_OrgId_DealerCode_PaymentNo"" ON ""SerPayments"" (""OrgId"", ""DealerCode"", ""PaymentNo"")",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerPayments_OrgId_DealerCode_PaymentType"" ON ""SerPayments"" (""OrgId"", ""DealerCode"", ""PaymentType"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerPaymentDetails"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""CusDebitID"" INTEGER NOT NULL DEFAULT 0, ""PaymentID"" INTEGER NOT NULL DEFAULT 0,
                ""PaymentDetailAmount"" TEXT NOT NULL DEFAULT '0', ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerPaymentDetails_OrgId_DealerCode_PaymentID_CusDebitID"" ON ""SerPaymentDetails"" (""OrgId"", ""DealerCode"", ""PaymentID"", ""CusDebitID"")",
            $@"CREATE TABLE IF NOT EXISTS ""TSTMstPartTypes"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""TypeCode"" TEXT NOT NULL DEFAULT '', ""TypeName"" TEXT NOT NULL DEFAULT '', ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_TSTMstPartTypes_OrgId_TypeCode"" ON ""TSTMstPartTypes"" (""OrgId"", ""TypeCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""TSTMstPartGroups"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""GroupCode"" TEXT NOT NULL DEFAULT '', ""GroupName"" TEXT NOT NULL DEFAULT '', ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_TSTMstPartGroups_OrgId_GroupCode"" ON ""TSTMstPartGroups"" (""OrgId"", ""GroupCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""TSTMstParts"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""TSTPartCode"" TEXT NOT NULL DEFAULT '', ""TSTPrice"" TEXT NOT NULL DEFAULT '0', ""TSTPriceBefore"" TEXT NOT NULL DEFAULT '0',
                ""LUDTime"" TEXT, ""LUBy"" TEXT, ""VieName"" TEXT NOT NULL DEFAULT '', ""VAT"" TEXT NOT NULL DEFAULT '0', ""Unit"" TEXT,
                ""DateEffect"" TEXT, ""TSTCost"" TEXT NOT NULL DEFAULT '0', ""VieNameHTC"" TEXT, ""TSTWarrantyPrice"" TEXT NOT NULL DEFAULT '0',
                ""TypeCode"" TEXT, ""TypeName"" TEXT, ""GroupCode"" TEXT, ""GroupName"" TEXT, ""UpdateDateTime"" TEXT, ""UpdateBy"" TEXT,
                ""MinOrderQuantity"" TEXT NOT NULL DEFAULT '0', ""Remark"" TEXT, ""EngName"" TEXT, ""TSTUnit"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_TSTMstParts_OrgId_TSTPartCode"" ON ""TSTMstParts"" (""OrgId"", ""TSTPartCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""TSTMstExchangeUnits"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""TSTPartCode"" TEXT NOT NULL DEFAULT '', ""VieName"" TEXT NOT NULL DEFAULT '', ""TSTUnit"" TEXT NOT NULL DEFAULT '',
                ""DMSUnit"" TEXT NOT NULL DEFAULT '', ""ExchangeRate"" TEXT NOT NULL DEFAULT '1', ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_TSTMstExchangeUnits_OrgId_TSTPartCode"" ON ""TSTMstExchangeUnits"" (""OrgId"", ""TSTPartCode"")",
            // Wave 14 SQLite DDL
            $@"CREATE TABLE IF NOT EXISTS ""SerCustomerCare24hs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""CusID"" INTEGER NOT NULL DEFAULT 0, ""ROID"" INTEGER NOT NULL DEFAULT 0,
                ""CusName"" TEXT, ""CusSex"" TEXT, ""Address"" TEXT, ""Tel"" TEXT, ""Mobile"" TEXT, ""Email"" TEXT, ""RONO"" TEXT,
                ""CheckInDate"" TEXT, ""ActualDeliveryDate"" TEXT, ""FinishedDate"" TEXT, ""ContName"" TEXT, ""ContAddress"" TEXT, ""ContEmail"" TEXT,
                ""ContMobile"" TEXT, ""ContTel"" TEXT, ""PlateNo"" TEXT, ""FrameNo"" TEXT, ""TradeMarkCode"" TEXT, ""ModelName"" TEXT,
                ""ProvinceCode"" TEXT, ""DistrictCode"" TEXT, ""IDCardNo"" TEXT, ""ContactDate"" TEXT, ""DanhGiaCuaKH"" TEXT, ""YKienCuaKH"" TEXT,
                ""LoaiDichVu"" TEXT, ""Status"" TEXT NOT NULL DEFAULT 'PEND', ""StatusText"" TEXT, ""YourCarProblem24"" TEXT, ""YourSatisfyQSv24"" TEXT,
                ""FyourCSSH24"" TEXT, ""YourRIWN24"" TEXT, ""WFBasicNeeds24"" TEXT, ""C24Note"" TEXT, ""YourHopeOfOur24"" TEXT,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerCustomerCare24hs_OrgId_DealerCode_Status"" ON ""SerCustomerCare24hs"" (""OrgId"", ""DealerCode"", ""Status"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerCustomerCare72hs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""CusID"" INTEGER NOT NULL DEFAULT 0, ""ROID"" INTEGER NOT NULL DEFAULT 0,
                ""CusName"" TEXT, ""CusSex"" TEXT, ""Sex"" TEXT, ""Address"" TEXT, ""Tel"" TEXT, ""Mobile"" TEXT, ""Email"" TEXT, ""RONo"" TEXT,
                ""CheckInDate"" TEXT, ""ActualDeliveryDate"" TEXT, ""FinishedDate"" TEXT, ""ContName"" TEXT, ""ContAddress"" TEXT, ""ContEmail"" TEXT,
                ""ContMobile"" TEXT, ""ContTel"" TEXT, ""PlateNo"" TEXT, ""FrameNo"" TEXT, ""TradeMarkCode"" TEXT, ""ModelName"" TEXT,
                ""ProvinceCode"" TEXT, ""DistrictCode"" TEXT, ""IDCardNo"" TEXT, ""ContactDate"" TEXT, ""DanhGiaCuaKH"" TEXT, ""YKienCuaKH"" TEXT,
                ""LoaiDichVu"" TEXT, ""Status"" TEXT NOT NULL DEFAULT 'PEND', ""StatusText"" TEXT,
                ""YourCarProblem"" TEXT, ""YourSatisfyQSv"" TEXT, ""FyourCSSH"" TEXT, ""YourRIWN"" TEXT, ""WFBasicNeeds"" TEXT, ""YourHopeOfOur"" TEXT,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerCustomerCare72hs_OrgId_DealerCode_Status"" ON ""SerCustomerCare72hs"" (""OrgId"", ""DealerCode"", ""Status"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerCustomerCareBths"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""CusName"" TEXT, ""DateBth"" TEXT, ""Tel"" TEXT, ""Mobile"" TEXT, ""Email"" TEXT,
                ""PlateNo"" TEXT, ""FrameNo"" TEXT, ""TradeMarkCode"" TEXT, ""ModelName"" TEXT, ""Status"" TEXT NOT NULL DEFAULT '0', ""StatusText"" TEXT,
                ""ContactDate"" TEXT, ""Remark"" TEXT, ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerCustomerCareBths_OrgId_DealerCode_Status"" ON ""SerCustomerCareBths"" (""OrgId"", ""DealerCode"", ""Status"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerCustomerCareMaces"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""MaceType"" TEXT, ""MaceTypeText"" TEXT, ""Km"" INTEGER NOT NULL DEFAULT 0,
                ""MaceRecomentDate"" TEXT, ""ApointDate"" TEXT, ""Remark"" TEXT, ""CarID"" INTEGER, ""CusID"" INTEGER, ""ROID"" INTEGER, ""CusCareID"" INTEGER,
                ""CusName"" TEXT, ""CusSex"" TEXT, ""Sex"" TEXT, ""Address"" TEXT, ""Tel"" TEXT, ""Mobile"" TEXT, ""Email"" TEXT,
                ""ContName"" TEXT, ""ContAddress"" TEXT, ""ContTel"" TEXT, ""ContMobile"" TEXT, ""ContEmail"" TEXT, ""RONo"" TEXT,
                ""CheckInDate"" TEXT, ""ActualDeliveryDate"" TEXT, ""PlateNo"" TEXT, ""FrameNo"" TEXT, ""TradeMarkCode"" TEXT, ""ModelName"" TEXT,
                ""ContactDate"" TEXT, ""Status"" TEXT NOT NULL DEFAULT '0', ""StatusText"" TEXT, ""C72Note"" TEXT, ""YourCarProblem"" TEXT,
                ""YourSatisfyQSv"" TEXT, ""FyourCSSH"" TEXT, ""YourRIWN"" TEXT, ""WFBasicNeeds"" TEXT,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerCustomerCareMaces_OrgId_DealerCode_Status"" ON ""SerCustomerCareMaces"" (""OrgId"", ""DealerCode"", ""Status"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstFilePathVideos"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""FilePathVideoCode"" TEXT NOT NULL DEFAULT '', ""FilePathVideoName"" TEXT NOT NULL DEFAULT '', ""Remark"" TEXT, ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""FilePathVideo"" TEXT, ""FilePathAvatar"" TEXT, ""FileFullPathAvatar"" TEXT, ""IdxView"" INTEGER NOT NULL DEFAULT 0, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstFilePathVideos_OrgId_FilePathVideoCode"" ON ""SerMstFilePathVideos"" (""OrgId"", ""FilePathVideoCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstModelAudImages"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ReceptionFAudType"" TEXT NOT NULL DEFAULT '', ""ModelCode"" TEXT NOT NULL DEFAULT '', ""FilePath"" TEXT, ""Remark"" TEXT,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstModelAudImages_OrgId_ReceptionFAudType_ModelCode"" ON ""SerMstModelAudImages"" (""OrgId"", ""ReceptionFAudType"", ""ModelCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerReceptionFs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ReceptionFNo"" TEXT NOT NULL DEFAULT '', ""CreatedDateTime"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""Remark"" TEXT,
                ""ReceptionFStatus"" TEXT NOT NULL DEFAULT 'P', ""ReceptionFStatusName"" TEXT, ""CusID"" INTEGER NOT NULL DEFAULT 0, ""CarID"" INTEGER NOT NULL DEFAULT 0,
                ""Km"" INTEGER NOT NULL DEFAULT 0, ""FuelLevel"" TEXT, ""CusRequest"" TEXT, ""DealerCode"" TEXT NOT NULL DEFAULT '',
                ""DeliveryDateTime"" TEXT, ""DeliveryBy"" TEXT, ""AppStatus"" TEXT, ""BackRepairStatus"" TEXT, ""WarrantlyStatus"" TEXT, ""InsuaranceStatus"" TEXT,
                ""BodyPaintFilePath"" TEXT, ""AppId"" INTEGER, ""CardNo"" TEXT, ""MemberNo"" TEXT, ""CardType"" TEXT, ""RemarkErrOrther"" TEXT, ""LevelOfInspection"" TEXT,
                ""PlateNo"" TEXT, ""TradeMarkCode"" TEXT, ""TradeMarkName"" TEXT, ""ModelID"" TEXT, ""ModelName"" TEXT, ""ColorCode"" TEXT,
                ""Frameno"" TEXT, ""EngineNo"" TEXT, ""ProductYear"" TEXT, ""OwnerName"" TEXT, ""CusName"" TEXT, ""CusAddress"" TEXT, ""CusTel"" TEXT, ""CusMobile"" TEXT,
                ""RONo"" TEXT, ""md_DistrictCode"" TEXT, ""md_DistrictName"" TEXT, ""mp_ProvinceCode"" TEXT, ""mp_ProvinceName"" TEXT, ""mstd_DealerCode"" TEXT, ""mstd_DealerName"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerReceptionFs_OrgId_DealerCode_ReceptionFNo"" ON ""SerReceptionFs"" (""OrgId"", ""DealerCode"", ""ReceptionFNo"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerReceptionFDtls"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ReceptionFId"" INTEGER NOT NULL DEFAULT 0, ""ReceptionFNo"" TEXT NOT NULL DEFAULT '', ""ReceptionFAudCode"" TEXT NOT NULL DEFAULT '',
                ""ReceptionFAudType"" TEXT, ""Remark"" TEXT, ""ReceptionFStatusDtl"" TEXT, ""ReceptionAudStatus"" TEXT, ""DeliveryAudStatus"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            $@"CREATE TABLE IF NOT EXISTS ""SerReceptionFAttachFiles"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ReceptionFId"" INTEGER NOT NULL DEFAULT 0, ""FileIndex"" INTEGER NOT NULL DEFAULT 0, ""ReceptionFNo"" TEXT NOT NULL DEFAULT '',
                ""ReceptionFilePath"" TEXT, ""ReceptionFileName"" TEXT, ""ReceptionFileType"" TEXT, ""Remark"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            $@"CREATE TABLE IF NOT EXISTS ""SerPartOOs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""PartID"" INTEGER NOT NULL DEFAULT 0, ""PartCode"" TEXT NOT NULL DEFAULT '', ""VieName"" TEXT,
                ""SoLuongNo"" TEXT NOT NULL DEFAULT '0', ""SoLuongTra"" TEXT NOT NULL DEFAULT '0', ""CVDV"" TEXT, ""OOPlateNo"" TEXT NOT NULL DEFAULT '',
                ""LoaiXe"" TEXT, ""NgayDatHang"" TEXT, ""NgayVeDuKien"" TEXT, ""NgayHenTra"" TEXT, ""GhiChu"" TEXT,
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerPartOOs_OrgId_DealerCode_OOPlateNo_PartCode"" ON ""SerPartOOs"" (""OrgId"", ""DealerCode"", ""OOPlateNo"", ""PartCode"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerMstPartSPs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""PartID"" INTEGER NOT NULL DEFAULT 0, ""PartCode"" TEXT NOT NULL DEFAULT '', ""VieName"" TEXT,
                ""InStockQuantity"" TEXT NOT NULL DEFAULT '0', ""MinQuantity"" TEXT NOT NULL DEFAULT '0', ""KLuanChuyen"" INTEGER NOT NULL DEFAULT 0,
                ""MaxStockInDate"" TEXT, ""MaxStockOutDate"" TEXT, ""SSPDQuantityShare"" TEXT NOT NULL DEFAULT '0', ""QuantityShare"" TEXT NOT NULL DEFAULT '0',
                ""Unit"" TEXT, ""Remark"" TEXT, ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstPartSPs_OrgId_DealerCode_PartID"" ON ""SerMstPartSPs"" (""OrgId"", ""DealerCode"", ""PartID"")",
            $@"CREATE TABLE IF NOT EXISTS ""SPSharePartDetails"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""SharePartID"" INTEGER NOT NULL DEFAULT 0, ""PartID"" INTEGER NOT NULL DEFAULT 0, ""PartCode"" TEXT NOT NULL DEFAULT '', ""VieName"" TEXT,
                ""Unit"" TEXT, ""QuantityShare"" TEXT NOT NULL DEFAULT '0', ""DealerCode"" TEXT NOT NULL DEFAULT '', ""DealerName"" TEXT, ""Remark"" TEXT,
                ""SOPrice"" TEXT NOT NULL DEFAULT '0', ""InStockQuantity"" TEXT NOT NULL DEFAULT '0', ""MinQuantity"" TEXT NOT NULL DEFAULT '0',
                ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""CreatedBy"" TEXT, ""LogLUDateTime"" TEXT, ""LogLUBy"" TEXT)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SPSharePartDetails_OrgId_DealerCode_PartID"" ON ""SPSharePartDetails"" (""OrgId"", ""DealerCode"", ""PartID"")",
            // Wave 15 SQLite DDL
            $@"CREATE TABLE IF NOT EXISTS ""SerROHistories"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""ROID"" INTEGER NOT NULL DEFAULT 0, ""RONo"" TEXT NOT NULL DEFAULT '',
                ""Status"" TEXT NOT NULL DEFAULT '', ""HistoryDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ""Note"" TEXT,
                ""CreatedBy"" TEXT, ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerROHistories_OrgId_DealerCode_ROID_Status"" ON ""SerROHistories"" (""OrgId"", ""DealerCode"", ""ROID"", ""Status"")",
            $@"CREATE TABLE IF NOT EXISTS ""SerInvStockOutOrderStockOuts"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""ROID"" INTEGER NOT NULL DEFAULT 0, ""StockOutOrderID"" INTEGER NOT NULL DEFAULT 0,
                ""StockOutOrderNo"" TEXT NOT NULL DEFAULT '', ""StockOutID"" INTEGER NOT NULL DEFAULT 0, ""StockOutNo"" TEXT NOT NULL DEFAULT '',
                ""CreatedBy"" TEXT, ""CreatedDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP)",
            @"CREATE INDEX IF NOT EXISTS ""IX_SerInvStockOutOrderStockOuts_OrgId_DealerCode_ROID"" ON ""SerInvStockOutOrderStockOuts"" (""OrgId"", ""DealerCode"", ""ROID"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstProductLookups"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ProductCodeUser"" TEXT NOT NULL DEFAULT '', ""ProductName"" TEXT NOT NULL DEFAULT '', ""UnitCode"" TEXT, ""UnitName"" TEXT,
                ""QtyOrderMin"" TEXT NOT NULL DEFAULT '0', ""VATRate"" TEXT NOT NULL DEFAULT '0', ""Remark"" TEXT,
                ""ProductCodeUserOld"" TEXT, ""ProductCodeUserNew"" TEXT, ""CarType"" TEXT)",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstProductLookups_OrgId_ProductCodeUser"" ON ""MstProductLookups"" (""OrgId"", ""ProductCodeUser"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstProductLookupPrices"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ProductCodeUser"" TEXT NOT NULL DEFAULT '', ""OrderType"" TEXT NOT NULL DEFAULT '', ""OrderTypeName"" TEXT, ""ChannelCode"" TEXT,
                ""PriceBeforeVAT"" TEXT NOT NULL DEFAULT '0')",
            @"CREATE INDEX IF NOT EXISTS ""IX_MstProductLookupPrices_OrgId_ProductCodeUser_OrderType"" ON ""MstProductLookupPrices"" (""OrgId"", ""ProductCodeUser"", ""OrderType"")",
            $@"CREATE TABLE IF NOT EXISTS ""MstProductLookupInvs"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ProductCodeUser"" TEXT NOT NULL DEFAULT '', ""QtyDA"" TEXT NOT NULL DEFAULT '0', ""QtyCM"" TEXT NOT NULL DEFAULT '0', ""QtyHM"" TEXT NOT NULL DEFAULT '0')",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstProductLookupInvs_OrgId_ProductCodeUser"" ON ""MstProductLookupInvs"" (""OrgId"", ""ProductCodeUser"")",
            $@"CREATE TABLE IF NOT EXISTS ""ShpShippingNoteDtls"" (""Id"" INTEGER PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL DEFAULT '{def}',
                ""ProductCodeUser"" TEXT NOT NULL DEFAULT '', ""ProductName"" TEXT NOT NULL DEFAULT '', ""UnitCode"" TEXT, ""UnitName"" TEXT,
                ""VATRate"" TEXT NOT NULL DEFAULT '0', ""ShpNoteNo"" TEXT NOT NULL DEFAULT '', ""PackageCode"" TEXT, ""ProductCode"" TEXT,
                ""OrderDLNoSys"" TEXT, ""OrderDLNo"" TEXT, ""Quantity"" TEXT NOT NULL DEFAULT '0', ""IF_InvOutNo"" TEXT, ""VATRateCode"" TEXT,
                ""ActualReceiptDTimeUTC"" TEXT, ""UPAfterDC"" TEXT NOT NULL DEFAULT '0', ""TPAfterDC"" TEXT NOT NULL DEFAULT '0',
                ""ValVAT"" TEXT NOT NULL DEFAULT '0', ""TPAfterVAT"" TEXT NOT NULL DEFAULT '0', ""ApprDTimeUTC"" TEXT,
                ""DealerCode"" TEXT NOT NULL DEFAULT '', ""DealerName"" TEXT, ""PartID"" INTEGER, ""BalanceLocationCode"" TEXT, ""BalanceLocationID"" INTEGER)",
            @"CREATE INDEX IF NOT EXISTS ""IX_ShpShippingNoteDtls_OrgId_DealerCode_ShpNoteNo_ProductCodeUser"" ON ""ShpShippingNoteDtls"" (""OrgId"", ""DealerCode"", ""ShpNoteNo"", ""ProductCodeUser"")"
        };
        foreach (var s in createSql)
            await db.Database.ExecuteSqlRawAsync(s);

        // Customers — bổ sung cột Ser_Customer 1:1
        var cusCols = new (string col, string ddl)[]
        {
            ("Address", "TEXT"), ("TaxCode", "TEXT"), ("DealerCode", "TEXT"),
            ("Sex", "TEXT"), ("Tel", "TEXT"), ("Mobile", "TEXT"), ("Fax", "TEXT"),
            ("Website", "TEXT"), ("Bank", "TEXT"), ("BankAccountNo", "TEXT"),
            ("IsContact", "TEXT DEFAULT '0'"), ("Note", "TEXT"),
            ("ContName", "TEXT"), ("ContSex", "TEXT"), ("ContAddress", "TEXT"),
            ("ContTel", "TEXT"), ("ContMobile", "TEXT"), ("ContFax", "TEXT"), ("ContEmail", "TEXT"),
            ("CusTypeID", "TEXT"), ("CusTypeName", "TEXT"), ("OrgTypeID", "TEXT"), ("CusPersonType", "TEXT"),
            ("IsActive", "TEXT NOT NULL DEFAULT '1'"), ("DOB", "TEXT"), ("SalesCusID", "TEXT"),
            ("ProvinceCode", "TEXT"), ("ProvinceName", "TEXT"), ("DistrictCode", "TEXT"), ("DistrictName", "TEXT"),
            ("IDCardNo", "TEXT"), ("IsNormal", "TEXT DEFAULT '0'"),
            ("CreatedDate", "TEXT NOT NULL DEFAULT '2026-01-01 00:00:00'"), ("CreatedBy", "TEXT"),
            ("LogLUDateTime", "TEXT"), ("LogLUBy", "TEXT")
        };
        foreach (var (col, ddl) in cusCols)
            await AddSqliteColumnIfMissingAsync(db, "Customers", col, ddl);

        // Cars — bổ sung cột Ser_Car 1:1
        var carCols = new (string col, string ddl)[]
        {
            ("EngineNo", "TEXT"), ("Color", "TEXT"), ("CurrentKm", "INTEGER NOT NULL DEFAULT 0"),
            ("DealerCode", "TEXT"), ("Note", "TEXT"), ("ModelID", "TEXT"), ("ModelCode", "TEXT"),
            ("TradeMarkCode", "TEXT"), ("TradeMarkName", "TEXT"),
            ("WarrantyRegistrationDate", "TEXT"), ("WarrantyExpiresDate", "TEXT"),
            ("CusConfirmedWarrantyDate", "TEXT"), ("WarrantyKM", "INTEGER"), ("DateBuyCar", "TEXT"),
            ("SalesCarID", "TEXT"), ("InsNo", "TEXT"), ("InsName", "TEXT"), ("InsAddress", "TEXT"),
            ("InsPhone", "TEXT"), ("InsTaxCode", "TEXT"), ("InsStartDate", "TEXT"),
            ("InsFinishedDate", "TEXT"), ("InsContractNo", "TEXT"),
            ("IsActive", "TEXT NOT NULL DEFAULT '1'"), ("MemberCarID", "TEXT"),
            ("BatteryNo", "TEXT"), ("SerialNo", "TEXT"), ("CurrentServiceDate", "TEXT"),
            ("PlateColorCode", "TEXT"), ("FlagPlateNo", "TEXT NOT NULL DEFAULT '1'"),
            ("CreatedDate", "TEXT NOT NULL DEFAULT '2026-01-01 00:00:00'"), ("CreatedBy", "TEXT"),
            ("LogLUDateTime", "TEXT"), ("LogLUBy", "TEXT")
        };
        foreach (var (col, ddl) in carCols)
            await AddSqliteColumnIfMissingAsync(db, "Cars", col, ddl);

        // ROs — bổ sung cột Ser_RO 1:1
        var roCols = new (string col, string ddl)[]
        {
            ("CustomerRequest", "TEXT"), ("ServiceAdvisor", "TEXT"), ("ExpectedDelivery", "TEXT"),
            ("EInvoiceCode", "TEXT"), ("EInvoiceStatus", "TEXT"), ("EInvoiceError", "TEXT"), ("EInvoiceAt", "TEXT"),
            ("InsuranceClaimCode", "TEXT"), ("InsuranceClaimStatus", "TEXT"), ("LoyaltyInfo", "TEXT"),
            ("DealerCode", "TEXT"), ("FlagPause", "TEXT NOT NULL DEFAULT '0'"),
            ("Remark", "TEXT"), ("SRPDDHRemark", "TEXT"),
            ("QA", "TEXT"), ("Operator", "TEXT"), ("QuanDoc", "TEXT"),
            ("CusName", "TEXT"), ("CusAddress", "TEXT"), ("CusTel", "TEXT"), ("CusMobile", "TEXT"),
            ("CusTaxCode", "TEXT"), ("CusTypeID", "TEXT"), ("IDCardNo", "TEXT"),
            ("PlateNo", "TEXT"), ("FrameNo", "TEXT"), ("EngineNo", "TEXT"), ("ColorCode", "TEXT"),
            ("TradeMarkCode", "TEXT"), ("TradeMarkName", "TEXT"), ("ModelID", "TEXT"),
            ("ModelCode", "TEXT"), ("ModelName", "TEXT"), ("BatteryNo", "TEXT"), ("SerialNo", "TEXT"),
            ("ScheduleDate", "TEXT"), ("StartDate", "TEXT"), ("FinishedDate", "TEXT"), ("CheckEndDate", "TEXT"),
            ("PlanedDuration", "TEXT"), ("TotalActHours", "TEXT"),
            ("CusWaiting", "TEXT NOT NULL DEFAULT '0'"), ("CarWashRequested", "TEXT NOT NULL DEFAULT '0'"),
            ("UseSHPart", "TEXT NOT NULL DEFAULT '0'"), ("PayByCard", "TEXT NOT NULL DEFAULT '0'"),
            ("IsReRepair", "TEXT NOT NULL DEFAULT '0'"), ("IsCusPaymentAll", "TEXT NOT NULL DEFAULT '0'"),
            ("FlagOnlyPoint", "TEXT NOT NULL DEFAULT '0'"), ("FlagBackLSC", "TEXT NOT NULL DEFAULT '0'"),
            ("ReminderMaintanceDate", "TEXT"), ("ReminderMaintanceKm", "INTEGER"), ("WorkDoneSoon", "TEXT"),
            ("ROType", "TEXT"), ("TermsOfRepair", "TEXT"), ("LevelOfInspection", "TEXT"),
            ("InsNo", "TEXT"), ("InsName", "TEXT"), ("InsAddress", "TEXT"), ("InsPhone", "TEXT"), ("InsTaxCode", "TEXT"),
            ("InsuranceMienThuong", "TEXT NOT NULL DEFAULT '0'"), ("InsuranceCheTai", "TEXT NOT NULL DEFAULT '0'"),
            ("InsuranceDeductible", "TEXT NOT NULL DEFAULT '0'"),
            ("InvoiceBy", "TEXT"), ("AdvisoryCode", "TEXT"), ("AdvisoryPhone", "TEXT"),
            ("StockOutOrderID", "TEXT"), ("ROWID", "TEXT"), ("AppId", "TEXT"),
            ("ReceptionFNo", "TEXT"), ("DlrPDIReqNo", "TEXT"),
            ("WarrantyRegistrationDate", "TEXT"), ("WarrantyExpiresDate", "TEXT"), ("WarrantyKM", "INTEGER"),
            ("ModifyDate", "TEXT"), ("ModifyBy", "TEXT"), ("ROCreateBy", "TEXT"), ("ROCreateDate", "TEXT"),
            ("PaidCreatedDate", "TEXT"), ("RejectDate", "TEXT"), ("RejectNote", "TEXT"),
            ("AmountFromMC", "TEXT NOT NULL DEFAULT '0'"), ("AmountDiscountOther", "TEXT NOT NULL DEFAULT '0'"),
            ("CardNo", "TEXT"), ("MemberNo", "TEXT"), ("CardNoInv", "TEXT"),
            ("CardTypeInv", "TEXT"), ("CardTypeExpectInv", "TEXT"),
            ("PointTotal", "TEXT NOT NULL DEFAULT '0'"), ("PointEndInv", "TEXT NOT NULL DEFAULT '0'"),
            ("AmountEndInv", "TEXT NOT NULL DEFAULT '0'"), ("PointRankTotalInv", "TEXT NOT NULL DEFAULT '0'"),
            ("PointConsumptionPrm", "TEXT NOT NULL DEFAULT '0'"), ("PointVoucher", "TEXT NOT NULL DEFAULT '0'")
        };
        foreach (var (col, ddl) in roCols)
            await AddSqliteColumnIfMissingAsync(db, "ROs", col, ddl);

        // Lines — bổ sung cột Ser_ROServiceItems & Ser_ROPartItems 1:1
        var lineCols = new (string col, string ddl)[]
        {
            ("PartId", "INTEGER"), ("ItemCode", "TEXT"), ("EngName", "TEXT"), ("Unit", "TEXT"), ("SerId", "TEXT"),
            ("StdManHour", "TEXT NOT NULL DEFAULT '1'"), ("ActManHour", "TEXT NOT NULL DEFAULT '1'"),
            ("Factor", "TEXT NOT NULL DEFAULT '1'"), ("VAT", "TEXT NOT NULL DEFAULT '0'"),
            ("Need", "TEXT NOT NULL DEFAULT '1'"), ("Note", "TEXT"), ("Remark", "TEXT"), ("ROType", "TEXT"),
            ("ExpenseType", "TEXT NOT NULL DEFAULT 'ROREPAIR'"), ("WarrantyStatus", "TEXT"),
            ("InsurancePrice", "TEXT NOT NULL DEFAULT '0'"), ("CamMarketingNo", "TEXT"), ("CamId", "TEXT"),
            ("PartPriceId", "TEXT"), ("SIPPPrice", "TEXT NOT NULL DEFAULT '0'"),
            ("InventoryQuantity", "TEXT NOT NULL DEFAULT '0'"),
            ("EngineerId", "TEXT"), ("EngineerName", "TEXT"), ("GroupRId", "TEXT"), ("GroupRName", "TEXT"),
            ("Status", "TEXT NOT NULL DEFAULT '0'"), ("FlagAccrual", "TEXT NOT NULL DEFAULT '0'"),
            ("FlagInTST", "TEXT NOT NULL DEFAULT '0'"), ("FlagAccessory", "TEXT NOT NULL DEFAULT '0'"),
            ("FlagPTC", "TEXT NOT NULL DEFAULT '0'"), ("FlagWarranty", "TEXT NOT NULL DEFAULT '0'"),
            ("TypeName", "TEXT"), ("NguyenNhan", "TEXT"), ("Result", "TEXT")
        };
        foreach (var (col, ddl) in lineCols)
            await AddSqliteColumnIfMissingAsync(db, "Lines", col, ddl);

        // Parts — bổ sung cột Ser_MST_Part 1:1 (43 cột nghiệp vụ)
        var partCols = new (string col, string ddl)[]
        {
            ("DealerCode", "TEXT"), ("PartGroupID", "TEXT"), ("PartGroupName", "TEXT"), ("GroupName", "TEXT"),
            ("PartTypeID", "TEXT"), ("PartTypeName", "TEXT"), ("TypeName", "TEXT"),
            ("EngName", "TEXT"), ("Note", "TEXT"), ("Location", "TEXT"),
            ("VAT", "TEXT NOT NULL DEFAULT '10'"), ("Quantity", "TEXT NOT NULL DEFAULT '0'"),
            ("MinQuantity", "TEXT NOT NULL DEFAULT '5'"), ("Cost", "TEXT NOT NULL DEFAULT '0'"),
            ("Model", "TEXT"), ("IsActive", "TEXT NOT NULL DEFAULT '1'"), ("FreqUsed", "TEXT NOT NULL DEFAULT '0'"),
            ("CusDebt", "TEXT"), ("FlagInTST", "TEXT NOT NULL DEFAULT '0'"), ("Factor", "TEXT NOT NULL DEFAULT '1'"),
            ("InStockQuantity", "TEXT NOT NULL DEFAULT '0'"), ("InShipmentQuantity", "TEXT NOT NULL DEFAULT '0'"),
            ("CouldUseQuantity", "TEXT NOT NULL DEFAULT '0'"), ("InventoryQuantity", "TEXT NOT NULL DEFAULT '0'"),
            ("BalanceLocationId", "TEXT"), ("BalanceLocationCode", "TEXT"),
            ("LocationId", "TEXT"), ("LocationCode", "TEXT"),
            ("PartPriceID", "TEXT"), ("PriceEffect", "TEXT NOT NULL DEFAULT '0'"), ("PriceEffectTmp", "TEXT NOT NULL DEFAULT '0'"),
            ("TSTPartCode", "TEXT"), ("TSTPrice", "TEXT NOT NULL DEFAULT '0'"), ("TSTPriceBefore", "TEXT NOT NULL DEFAULT '0'"),
            ("CreatedDate", "TEXT NOT NULL DEFAULT '2026-01-01 00:00:00'"), ("CreatedBy", "TEXT"),
            ("LogLUDateTime", "TEXT"), ("LogLUBy", "TEXT")
        };
        foreach (var (col, ddl) in partCols)
            await AddSqliteColumnIfMissingAsync(db, "Parts", col, ddl);

        // SerStockOutOrders — bổ sung cột liên kết Quote & Loại xuất
        var sooCols = new (string col, string ddl)[]
        {
            ("QuoteId", "INTEGER"), ("QuoteNo", "TEXT"),
            ("StockOutType", "TEXT NOT NULL DEFAULT '1'"),
            ("CusId", "INTEGER"), ("CusName", "TEXT")
        };
        foreach (var (col, ddl) in sooCols)
            await AddSqliteColumnIfMissingAsync(db, "SerStockOutOrders", col, ddl);

        await AddSqliteColumnIfMissingAsync(db, "SerCusDebits", "SupplierIDCode", "TEXT");

        // Wave 5: mở rộng cột chuẩn 1:1 cho SerMstSuppliers & SerMstServices
        var supplierCols = new (string col, string ddl)[]
        {
            ("Fax", "TEXT"), ("ContactName", "TEXT"), ("ContactPhone", "TEXT"),
            ("LogLUDateTime", "TEXT"), ("LogLUBy", "TEXT")
        };
        foreach (var (col, ddl) in supplierCols)
            await AddSqliteColumnIfMissingAsync(db, "SerMstSuppliers", col, ddl);

        var serviceCols = new (string col, string ddl)[]
        {
            ("TypeID", "TEXT"), ("DealerCode", "TEXT"), ("SerTypeID", "TEXT"),
            ("Cost", "TEXT NOT NULL DEFAULT '0'"), ("Model", "TEXT"), ("Note", "TEXT"),
            ("IsActive", "TEXT NOT NULL DEFAULT '1'"), ("Factor", "TEXT NOT NULL DEFAULT '1'"),
            ("ROType", "TEXT DEFAULT 'SCC'"), ("CreatedDate", "TEXT NOT NULL DEFAULT '2026-01-01 00:00:00'"),
            ("CreatedDTime", "TEXT"), ("CreatedBy", "TEXT"), ("LogLUDateTime", "TEXT"), ("LogLUBy", "TEXT")
        };
        foreach (var (col, ddl) in serviceCols)
            await AddSqliteColumnIfMissingAsync(db, "SerMstServices", col, ddl);

        // Wave 10: mở rộng cột chuẩn 1:1 cho SerCavities, SerMstPartGroups, SerMstPartTypes, SerMstROComplaintDiagnosticErrors
        var cavityCols = new (string col, string ddl)[]
        {
            ("NewCavityType", "TEXT"), ("Status", "TEXT DEFAULT '1'"),
            ("StartUseDate", "TEXT"), ("FinishUseDate", "TEXT"),
            ("CreatedDate", "TEXT NOT NULL DEFAULT '2026-01-01 00:00:00'"), ("CreatedBy", "TEXT"),
            ("LogLUDateTime", "TEXT"), ("LogLUBy", "TEXT")
        };
        foreach (var (col, ddl) in cavityCols)
            await AddSqliteColumnIfMissingAsync(db, "SerCavities", col, ddl);

        var partGroupCols = new (string col, string ddl)[]
        {
            ("ParentID", "INTEGER"), ("FamilyID", "TEXT"), ("OrderID", "INTEGER"),
            ("LogLUDateTime", "TEXT"), ("LogLUBy", "TEXT")
        };
        foreach (var (col, ddl) in partGroupCols)
            await AddSqliteColumnIfMissingAsync(db, "SerMstPartGroups", col, ddl);

        var partTypeCols = new (string col, string ddl)[]
        {
            ("LogLUDateTime", "TEXT"), ("LogLUBy", "TEXT"), ("TypeCodeTST", "TEXT")
        };
        foreach (var (col, ddl) in partTypeCols)
            await AddSqliteColumnIfMissingAsync(db, "SerMstPartTypes", col, ddl);

        var diagErrCols = new (string col, string ddl)[]
        {
            ("ErrorDesc", "TEXT"), ("Remark", "TEXT"),
            ("CreatedDate", "TEXT NOT NULL DEFAULT '2026-01-01 00:00:00'"), ("CreatedBy", "TEXT"),
            ("LogLUDateTime", "TEXT"), ("LogLUBy", "TEXT")
        };
        foreach (var (col, ddl) in diagErrCols)
            await AddSqliteColumnIfMissingAsync(db, "SerMstROComplaintDiagnosticErrors", col, ddl);

        var rowTypeCols = new (string col, string ddl)[]
        {
            ("ROWPhotoType", "TEXT"), ("LogLUDateTime", "TEXT"), ("LogLUBy", "TEXT")
        };
        foreach (var (col, ddl) in rowTypeCols)
            await AddSqliteColumnIfMissingAsync(db, "SerMstROWarrantyTypes", col, ddl);

        // Wave 14 AUDIT_FIX: cột khảo sát 72h + FrameNo cho Bth
        foreach (var col in new[] { "YourCarProblem", "YourSatisfyQSv", "FyourCSSH", "YourRIWN", "WFBasicNeeds", "YourHopeOfOur" })
            await AddSqliteColumnIfMissingAsync(db, "SerCustomerCare72hs", col, "TEXT");
        await AddSqliteColumnIfMissingAsync(db, "SerCustomerCareBths", "FrameNo", "TEXT");
        await AddSqliteColumnIfMissingAsync(db, "SerPayments", "CancelledAt", "TEXT");
        await AddSqliteColumnIfMissingAsync(db, "SerPayments", "CancelledBy", "TEXT");
    }

    private static async Task AddSqliteColumnIfMissingAsync(AppDbContext db, string table, string column, string ddlType)
    {
        if (!SafeIdent.IsMatch(table) || !SafeIdent.IsMatch(column))
            throw new InvalidOperationException($"Tên bảng/cột không hợp lệ: {table}.{column}");
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();
        using var checkCmd = conn.CreateCommand();
        checkCmd.CommandText = $"SELECT COUNT(1) FROM pragma_table_info('{table}') WHERE name='{column}'";
        var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
        if (exists == 0)
        {
            using var alterCmd = conn.CreateCommand();
            alterCmd.CommandText = $"ALTER TABLE \"{table}\" ADD COLUMN \"{column}\" {ddlType}";
            await alterCmd.ExecuteNonQueryAsync();
        }
    }

    private static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var def = TenantContext.DefaultOrgId;
        var tables = new[] { "Customers", "Cars", "ROs", "Lines" };
        var sql = new List<string>
        {
            "CREATE TABLE IF NOT EXISTS miniservice.\"Orgs\" (\"Id\" uuid PRIMARY KEY, \"Name\" text NOT NULL DEFAULT '', \"ApiKey\" text NOT NULL DEFAULT '', \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Orgs_ApiKey\" ON miniservice.\"Orgs\" (\"ApiKey\")",
        };
        foreach (var t in tables) sql.Add($"ALTER TABLE miniservice.\"{t}\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'");

        // Bảng mới tồn kho/thanh toán + 5 bảng con SerRO/SerCustomer
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""Parts"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""Code"" text NOT NULL DEFAULT '', ""Name"" text NOT NULL DEFAULT '', ""Unit"" text NOT NULL DEFAULT 'cái',
            ""Price"" numeric(18,2) NOT NULL DEFAULT 0, ""OnHand"" integer NOT NULL DEFAULT 0, ""MinStock"" integer NOT NULL DEFAULT 5)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""StockOuts"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""Code"" text NOT NULL DEFAULT '', ""PartId"" integer NOT NULL DEFAULT 0, ""PartName"" text NOT NULL DEFAULT '',
            ""Quantity"" integer NOT NULL DEFAULT 0, ""UnitPrice"" numeric(18,2) NOT NULL DEFAULT 0,
            ""ROId"" integer, ""ROCode"" text, ""Reason"" text, ""CreatedAt"" timestamp NOT NULL DEFAULT now())");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""Payments"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ROId"" integer NOT NULL DEFAULT 0, ""ROCode"" text NOT NULL DEFAULT '', ""Amount"" numeric(18,2) NOT NULL DEFAULT 0,
            ""Method"" integer NOT NULL DEFAULT 0, ""Note"" text, ""PaidAt"" timestamp NOT NULL DEFAULT now())");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerROAttachments"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ROId"" integer NOT NULL DEFAULT 0, ""RONo"" text, ""AttachmentType"" text, ""ImagePath"" text,
            ""ImageName"" text NOT NULL DEFAULT '', ""ROWPTCode"" text, ""Remark"" text, ""FlagHMC"" text NOT NULL DEFAULT '0',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInsuranceAttachments"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text, ""Code"" text NOT NULL DEFAULT '', ""Name"" text, ""Note"" text,
            ""MstAttachmentID"" text NOT NULL DEFAULT '', ""ROId"" integer NOT NULL DEFAULT 0,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerROMemberVouchers"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""Check"" text NOT NULL DEFAULT '0', ""ROId"" integer NOT NULL DEFAULT 0, ""MemberNo"" text NOT NULL DEFAULT '',
            ""VoucherNo"" text NOT NULL DEFAULT '', ""PointVCTotal"" numeric(18,2) NOT NULL DEFAULT 0, ""PointVCRemain"" numeric(18,2) NOT NULL DEFAULT 0,
            ""PointVCLimit"" numeric(18,2) NOT NULL DEFAULT 0, ""PointExpireDate"" timestamp, ""PointVCUse"" numeric(18,2) NOT NULL DEFAULT 0,
            ""FlagActive"" text NOT NULL DEFAULT '1', ""FlagEdit"" text NOT NULL DEFAULT '1')");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCusDebits"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text, ""CusId"" integer NOT NULL DEFAULT 0, ""ROId"" integer,
            ""DebitAmount"" numeric(18,2) NOT NULL DEFAULT 0, ""DebitDate"" timestamp NOT NULL DEFAULT now(), ""Note"" text,
            ""InsNo"" text, ""StockInID"" integer, ""SupplierID"" integer, ""DebitType"" text NOT NULL DEFAULT '1',
            ""RONo"" text, ""PlateNo"" text, ""StockInNo"" text, ""CreatedDate"" timestamp NOT NULL DEFAULT now(),
            ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerStockOutOrders"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""OrderNo"" text NOT NULL DEFAULT '', ""DealerCode"" text, ""ROId"" integer NOT NULL DEFAULT 0,
            ""RONo"" text NOT NULL DEFAULT '', ""QuoteId"" integer, ""QuoteNo"" text, ""StockOutType"" text NOT NULL DEFAULT '1',
            ""CusId"" integer, ""CusName"" text, ""Status"" text NOT NULL DEFAULT 'CRE', ""Note"" text,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text)");
        sql.Add(@"DROP INDEX IF EXISTS miniservice.""IX_SerStockOutOrders_OrgId_ROId""");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerStockOutOrders_OrgId_ROId"" ON miniservice.""SerStockOutOrders"" (""OrgId"", ""ROId"") WHERE ""ROId"" > 0");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerROServiceItemEngineers"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ROId"" integer NOT NULL DEFAULT 0, ""ItemId"" integer NOT NULL DEFAULT 0, ""DealerCode"" text,
            ""EngineerId"" text NOT NULL DEFAULT '', ""EngineerName"" text, ""GroupRId"" text, ""GroupRName"" text,
            ""ActManHour"" numeric(18,2) NOT NULL DEFAULT 0, ""Status"" text NOT NULL DEFAULT '0',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstPartGroups"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""PartGroupID"" text NOT NULL DEFAULT '', ""DealerCode"" text, ""GroupCode"" text NOT NULL DEFAULT '',
            ""GroupName"" text NOT NULL DEFAULT '', ""IsActive"" text NOT NULL DEFAULT '1',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstPartGroups_OrgId_PartGroupID"" ON miniservice.""SerMstPartGroups"" (""OrgId"", ""PartGroupID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstPartTypes"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""PartTypeID"" text NOT NULL DEFAULT '', ""DealerCode"" text, ""TypeName"" text NOT NULL DEFAULT '',
            ""IsActive"" text NOT NULL DEFAULT '1', ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstPartTypes_OrgId_PartTypeID"" ON miniservice.""SerMstPartTypes"" (""OrgId"", ""PartTypeID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInvQuotes"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""QuoteNo"" text NOT NULL DEFAULT '', ""DealerCode"" text, ""Creator"" text, ""CreatedBy"" text, ""CreatedByName"" text,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""Remark"" text, ""Status"" text NOT NULL DEFAULT '1',
            ""IsActive"" text NOT NULL DEFAULT '1', ""Note"" text, ""CusId"" integer NOT NULL DEFAULT 0,
            ""PaymentMethod"" text, ""ReceiveName"" text, ""CusName"" text, ""Address"" text, ""Phone"" text, ""Tel"" text,
            ""Mobile"" text, ""Fax"" text, ""IDCardNo"" text, ""TotalBeforeVat"" numeric(18,2) NOT NULL DEFAULT 0,
            ""TotalVat"" numeric(18,2) NOT NULL DEFAULT 0, ""SumAmount"" numeric(18,2) NOT NULL DEFAULT 0,
            ""StockOutOrderID"" integer, ""StockOutOrderNo"" text, ""StockOutID"" integer, ""SOStatus"" text,
            ""ROId"" integer, ""RONo"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvQuotes_OrgId_QuoteNo"" ON miniservice.""SerInvQuotes"" (""OrgId"", ""QuoteNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInvQuotePartItems"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""QuoteId"" integer NOT NULL DEFAULT 0, ""PartId"" integer NOT NULL DEFAULT 0, ""PartCode"" text, ""VieName"" text,
            ""Unit"" text, ""PartPriceId"" text, ""Quantity"" numeric(18,2) NOT NULL DEFAULT 1, ""Price"" numeric(18,2) NOT NULL DEFAULT 0,
            ""Factor"" numeric(18,4) NOT NULL DEFAULT 1, ""DiscountRate"" numeric(18,2) NOT NULL DEFAULT 0, ""VAT"" numeric(18,2) NOT NULL DEFAULT 10,
            ""Amount"" numeric(18,2) NOT NULL DEFAULT 0, ""Note"" text, ""FlagInTST"" text NOT NULL DEFAULT '0',
            ""InventoryQuantity"" numeric(18,2) NOT NULL DEFAULT 0)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvQuotePartItems_OrgId_QuoteId_PartId"" ON miniservice.""SerInvQuotePartItems"" (""OrgId"", ""QuoteId"", ""PartId"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInvStockOuts"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text, ""StockOutNo"" text NOT NULL DEFAULT '', ""StockOutOrderID"" integer, ""StockOutOrderNo"" text,
            ""QuoteId"" integer, ""QuoteNo"" text, ""ROId"" integer, ""RONo"" text, ""PlateNo"" text,
            ""CusId"" integer, ""CusName"" text, ""Address"" text, ""Tel"" text, ""Mobile"" text,
            ""StockOutType"" text NOT NULL DEFAULT '2', ""StockOutTime"" timestamp NOT NULL DEFAULT now(),
            ""Status"" text NOT NULL DEFAULT '1', ""Description"" text, ""StaffID"" text, ""UserCode"" text, ""UserName"" text,
            ""StockName"" text, ""DriverName"" text, ""DrivingLicense"" text, ""DriverID"" text, ""TruckNo"" text,
            ""AdjustmentBy"" text, ""AdjustmentDate"" timestamp, ""AdjustmentNote"" text, ""OldStockOutID"" integer, ""OldStockOutNo"" text,
            ""RejectDescription"" text, ""RejectDate"" timestamp, ""RejectBy"" text, ""StockDeducted"" boolean NOT NULL DEFAULT false,
            ""TotalAmount"" numeric(18,2) NOT NULL DEFAULT 0, ""CreatedDate"" timestamp NOT NULL DEFAULT now(),
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text, ""LogLUByName"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvStockOuts_OrgId_StockOutNo"" ON miniservice.""SerInvStockOuts"" (""OrgId"", ""StockOutNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInvStockOutDetails"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""StockOutId"" integer NOT NULL DEFAULT 0, ""StockOutDetailIndex"" integer NOT NULL DEFAULT 0, ""DealerCode"" text,
            ""StockOutOrderID"" integer, ""StockOutOrderNo"" text, ""PartId"" integer NOT NULL DEFAULT 0,
            ""PartCode"" text, ""VieName"" text, ""Unit"" text, ""FlagInTST"" text NOT NULL DEFAULT '0',
            ""Quantity"" numeric(18,2) NOT NULL DEFAULT 0, ""OrderQuantity"" numeric(18,2) NOT NULL DEFAULT 0, ""InStockQuantity"" numeric(18,2) NOT NULL DEFAULT 0,
            ""Price"" numeric(18,2) NOT NULL DEFAULT 0, ""PartPriceId"" text, ""PartPrice"" numeric(18,2) NOT NULL DEFAULT 0,
            ""VAT"" numeric(18,2) NOT NULL DEFAULT 10, ""PartVAT"" numeric(18,2) NOT NULL DEFAULT 10,
            ""PlanLocationID"" text, ""BalanceLocationID"" text, ""ActualLocationID"" text,
            ""Amount"" numeric(18,2) NOT NULL DEFAULT 0, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInsurances"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""InsNo"" text NOT NULL DEFAULT '', ""DealerCode"" text, ""InsVieName"" text NOT NULL DEFAULT '', ""InsEngName"" text,
            ""Address"" text NOT NULL DEFAULT '', ""TelePhone"" text, ""Fax"" text, ""Email"" text, ""Website"" text, ""TaxCode"" text,
            ""IsActive"" text NOT NULL DEFAULT '1', ""Description"" text, ""CreatedDate"" timestamp NOT NULL DEFAULT now(),
            ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInsurances_OrgId_InsNo"" ON miniservice.""SerInsurances"" (""OrgId"", ""InsNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstSuppliers"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""SupplierID"" text NOT NULL DEFAULT '', ""SupplierCode"" text NOT NULL DEFAULT '', ""SupplierName"" text NOT NULL DEFAULT '',
            ""DealerCode"" text, ""Address"" text, ""Phone"" text, ""IsActive"" text NOT NULL DEFAULT '1',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstSuppliers_OrgId_SupplierID"" ON miniservice.""SerMstSuppliers"" (""OrgId"", ""SupplierID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerOrderParts"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""OrderPartNo"" text NOT NULL DEFAULT '', ""OrderPartType"" text NOT NULL DEFAULT 'OTHER', ""FlagTST"" text NOT NULL DEFAULT '0',
            ""DealerCode"" text, ""SupplierID"" text NOT NULL DEFAULT '', ""PartGroupID"" text NOT NULL DEFAULT '',
            ""DeliveryFormCode"" text NOT NULL DEFAULT '', ""DeliveryLocationCode"" text NOT NULL DEFAULT '',
            ""EstimatedDeliverDate"" timestamp, ""RequestSuppierDate"" timestamp, ""ResponseSuppierDate"" timestamp, ""OrderSuppierNo"" text,
            ""TotalValOrderBeforeDc"" numeric(18,2) NOT NULL DEFAULT 0, ""TotalValOrderAfterDc"" numeric(18,2) NOT NULL DEFAULT 0, ""TotalValOrderAfterVAT"" numeric(18,2) NOT NULL DEFAULT 0,
            ""TSTID"" text, ""VIN"" text, ""SupplierLUDTime"" timestamp, ""CreateDTime"" timestamp NOT NULL DEFAULT now(),
            ""CreateBy"" text, ""LUDTime"" timestamp, ""LUBy"" text, ""ApprDTime"" timestamp, ""ApprBy"" text, ""FinishDTime"" timestamp, ""FinishBy"" text,
            ""OrderPartStatus"" text NOT NULL DEFAULT 'P', ""SupplierStatus"" text NOT NULL DEFAULT '1', ""Remark"" text,
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerOrderParts_OrgId_OrderPartNo"" ON miniservice.""SerOrderParts"" (""OrgId"", ""OrderPartNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerOrderPartDtls"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""OrderPartId"" integer NOT NULL DEFAULT 0, ""OrderPartNo"" text NOT NULL DEFAULT '', ""PartId"" integer NOT NULL DEFAULT 0,
            ""QtyOrd"" numeric(18,2) NOT NULL DEFAULT 0, ""QtyAppr"" numeric(18,2) NOT NULL DEFAULT 0, ""Price"" numeric(18,2) NOT NULL DEFAULT 0,
            ""UPBeforeDc"" numeric(18,2) NOT NULL DEFAULT 0, ""TPBeforeDc"" numeric(18,2) NOT NULL DEFAULT 0, ""DiscountRate"" numeric(18,2) NOT NULL DEFAULT 0,
            ""UPAfterDc"" numeric(18,2) NOT NULL DEFAULT 0, ""TPAfterDc"" numeric(18,2) NOT NULL DEFAULT 0, ""VAT"" numeric(18,2) NOT NULL DEFAULT 0,
            ""ValVAT"" numeric(18,2) NOT NULL DEFAULT 0, ""TPAfterVAT"" numeric(18,2) NOT NULL DEFAULT 0, ""OrderPartStatusDtl"" text NOT NULL DEFAULT 'P',
            ""Remark"" text, ""OrderSuppierNo"" text, ""TSTID"" text, ""TotalQuantityIn"" numeric(18,2) NOT NULL DEFAULT 0,
            ""ExchangeRate"" numeric(18,4) NOT NULL DEFAULT 1, ""StockInDateLastest"" timestamp, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerOrderPartDtls_OrgId_OrderPartId_PartId"" ON miniservice.""SerOrderPartDtls"" (""OrgId"", ""OrderPartId"", ""PartId"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstROWarrantyTypes"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ROWTID"" text NOT NULL DEFAULT '', ""ROWTypeCode"" text NOT NULL DEFAULT '', ""ROWTypeName"" text NOT NULL DEFAULT '',
            ""ROWTypeDtlCode"" text NOT NULL DEFAULT '', ""ROWTypeDtlName"" text NOT NULL DEFAULT '', ""FlagActive"" text NOT NULL DEFAULT '1')");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstROWarrantyTypes_OrgId_ROWTID"" ON miniservice.""SerMstROWarrantyTypes"" (""OrgId"", ""ROWTID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstROComplaintDiagnosticErrors"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ErrorCode"" text NOT NULL DEFAULT '', ""ErrorName"" text NOT NULL DEFAULT '', ""ErrorTypeCode"" text NOT NULL DEFAULT '',
            ""FlagActive"" text NOT NULL DEFAULT '1')");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstROComplaintDiagnosticErrors_OrgId_ErrorTypeCode_ErrorCode"" ON miniservice.""SerMstROComplaintDiagnosticErrors"" (""OrgId"", ""ErrorTypeCode"", ""ErrorCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstServices"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""SerId"" text NOT NULL DEFAULT '', ""SerCode"" text NOT NULL DEFAULT '', ""SerName"" text NOT NULL DEFAULT '',
            ""StdManHour"" numeric(18,2) NOT NULL DEFAULT 1, ""Price"" numeric(18,2) NOT NULL DEFAULT 0, ""VAT"" numeric(18,2) NOT NULL DEFAULT 10,
            ""FlagWarranty"" text NOT NULL DEFAULT '1', ""FlagActive"" text NOT NULL DEFAULT '1')");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstServices_OrgId_SerId"" ON miniservice.""SerMstServices"" (""OrgId"", ""SerId"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerROWarrantyReports"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ROWNo"" text NOT NULL DEFAULT '', ""DealerCode"" text, ""ROId"" integer NOT NULL DEFAULT 0, ""RONo"" text,
            ""Creator"" text, ""CreatorName"" text, ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""Assistant"" text,
            ""CusId"" integer NOT NULL DEFAULT 0, ""CusName"" text, ""CusAddress"" text, ""CusTel"" text, ""CusPhone"" text,
            ""CarId"" integer NOT NULL DEFAULT 0, ""FrameNo"" text, ""PlateNo"" text, ""ModelName"" text, ""BatteryNo"" text, ""SerialNo"" text,
            ""WarrantyRegistrationDate"" timestamp, ""WarrantyExpiresDate"" timestamp, ""CusConfirmedWarrantyDate"" timestamp,
            ""CheckInDate"" timestamp, ""StartDate"" timestamp, ""FinishedDate"" timestamp, ""CusRequest"" text NOT NULL DEFAULT '', ""CarStatus"" text NOT NULL DEFAULT '',
            ""Km"" integer NOT NULL DEFAULT 0, ""NaturalCode"" text, ""CauseCode"" text, ""WarrantyStatus"" text NOT NULL DEFAULT 'PEND',
            ""ROWTID"" text NOT NULL DEFAULT '', ""ROWTypeCode"" text NOT NULL DEFAULT '', ""ROWTypeName"" text,
            ""ROWTypeDtlCode"" text NOT NULL DEFAULT '', ""ROWTypeDtlName"" text,
            ""ErrorCodePN"" text NOT NULL DEFAULT '', ""ErrorNamePN"" text, ""ErrorCodeCD"" text NOT NULL DEFAULT '', ""ErrorNameCD"" text,
            ""PartIDError"" integer, ""PartCodeError"" text, ""PartNameError"" text, ""FlagReadySend"" text NOT NULL DEFAULT '0', ""Note"" text,
            ""ApprovedDate"" timestamp, ""ApprovedBy"" text, ""SyncHMCDateTime"" timestamp, ""HMCApiStatus"" text, ""ClmRcptNo"" text, ""HTCROWNo"" text,
            ""UserCode"" text, ""UserName"" text, ""UserPhone"" text, ""SerIDCVC"" text, ""SerCodeCVC"" text, ""PartIDPTC"" integer,
            ""PartCodePTC"" text, ""BulletinIDCVC"" text, ""BulletinNoCVC"" text, ""WarrantyStaffInCharge"" text,
            ""TotalAmount"" numeric(18,2) NOT NULL DEFAULT 0, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerROWarrantyReports_OrgId_ROId"" ON miniservice.""SerROWarrantyReports"" (""OrgId"", ""ROId"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerROWarrantyReportServiceItems"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ROWId"" integer NOT NULL DEFAULT 0, ""ROWNo"" text, ""ROId"" integer NOT NULL DEFAULT 0, ""SerId"" text NOT NULL DEFAULT '',
            ""SerCode"" text, ""SerName"" text, ""StdManHour"" numeric(18,2) NOT NULL DEFAULT 1, ""ActManHour"" numeric(18,2) NOT NULL DEFAULT 1,
            ""Factor"" numeric(18,4) NOT NULL DEFAULT 1, ""Price"" numeric(18,2) NOT NULL DEFAULT 0, ""VAT"" numeric(18,2) NOT NULL DEFAULT 0,
            ""Amount"" numeric(18,2) NOT NULL DEFAULT 0, ""WarrantyStatus"" text NOT NULL DEFAULT 'PEND', ""BulletinID"" text,
            ""BulletinNo"" text, ""BulletinNoHMC"" text, ""Note"" text, ""ExpenseType"" text NOT NULL DEFAULT 'ROWARRANTY',
            ""ROWSerType"" text NOT NULL DEFAULT 'CVC', ""FlagAdd"" text NOT NULL DEFAULT '0', ""FlagWarranty"" text NOT NULL DEFAULT '1',
            ""ApprovedDate"" timestamp, ""ApprovedBy"" text, ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text,
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerROWarrantyReportPartItems"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ROWId"" integer NOT NULL DEFAULT 0, ""ROWNo"" text, ""ROId"" integer NOT NULL DEFAULT 0, ""PartId"" integer NOT NULL DEFAULT 0,
            ""PartCode"" text, ""VieName"" text, ""Unit"" text, ""Quantity"" numeric(18,2) NOT NULL DEFAULT 0, ""Need"" numeric(18,2) NOT NULL DEFAULT 0,
            ""Factor"" numeric(18,4) NOT NULL DEFAULT 1, ""Price"" numeric(18,2) NOT NULL DEFAULT 0, ""VAT"" numeric(18,2) NOT NULL DEFAULT 0,
            ""Amount"" numeric(18,2) NOT NULL DEFAULT 0, ""FlagMainPart"" text NOT NULL DEFAULT '0', ""WarrantyStatus"" text NOT NULL DEFAULT 'PEND',
            ""Note"" text, ""ExpenseType"" text NOT NULL DEFAULT 'ROWARRANTY', ""ROWPartType"" text NOT NULL DEFAULT 'PTTT',
            ""FlagInTST"" text NOT NULL DEFAULT '0', ""FlagAdd"" text NOT NULL DEFAULT '0', ""PartOrderType"" text NOT NULL DEFAULT 'OTHER',
            ""PartOrderNo"" text, ""ApprovedDate"" timestamp, ""ApprovedBy"" text, ""CreatedDate"" timestamp NOT NULL DEFAULT now(),
            ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerROWarrantyReportTransactions"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ROWId"" integer NOT NULL DEFAULT 0, ""ROWNo"" text, ""Creator"" text, ""CreatedDate"" timestamp NOT NULL DEFAULT now(),
            ""CurrentStatus"" text NOT NULL DEFAULT '', ""Note"" text, ""CreatedBy"" text)");
        // Wave 4 Postgres tables & unique indexes
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInvStockIns"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""StockInNo"" text NOT NULL DEFAULT '', ""StockInType"" text NOT NULL DEFAULT '1', ""StockInDate"" timestamp NOT NULL DEFAULT now(),
            ""Description"" text, ""DriverName"" text, ""DrivingLicense"" text, ""DriverID"" text, ""TruckNo"" text, ""StockOutNo"" text,
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text, ""SupplierID"" text NOT NULL DEFAULT '', ""UserCode"" text, ""Status"" text NOT NULL DEFAULT '1',
            ""DealerCode"" text, ""BillNo"" text, ""IsAdjustment"" text NOT NULL DEFAULT '0', ""AdjustmentBy"" text, ""AdjustmentDate"" timestamp, ""AdjustmentNote"" text,
            ""OldStockInID"" integer, ""RejectBy"" text, ""RejectDate"" timestamp, ""RejectDescription"" text, ""OrderPartId"" integer, ""OrderPartNo"" text,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""TSTRequestNo"" text, ""SupplierName"" text, ""UserName"" text,
            ""OldStockInNo"" text, ""OrderPartType"" text, ""FlagOrderNCC"" text NOT NULL DEFAULT '0', ""StaffID"" text NOT NULL DEFAULT '', ""StockCommitted"" boolean NOT NULL DEFAULT false)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvStockIns_OrgId_StockInNo"" ON miniservice.""SerInvStockIns"" (""OrgId"", ""StockInNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInvStockInDetails"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""StockInID"" integer NOT NULL DEFAULT 0, ""StockInNO"" text NOT NULL DEFAULT '', ""PartID"" integer NOT NULL DEFAULT 0,
            ""PartCode"" text, ""VieName"" text, ""Unit"" text, ""Quantity"" numeric(18,2) NOT NULL DEFAULT 0, ""Description"" text, ""StockOutOrderNo"" text,
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text, ""DealerCode"" text, ""PlanLocationID"" text, ""PlanLocationName"" text, ""PlanLocationCode"" text,
            ""ActualLocationID"" text, ""Price"" numeric(18,2) NOT NULL DEFAULT 0, ""VAT"" numeric(18,2) NOT NULL DEFAULT 10, ""InStock"" numeric(18,2) NOT NULL DEFAULT 0,
            ""BeforeTax"" numeric(18,2) NOT NULL DEFAULT 0, ""AfterTax"" numeric(18,2) NOT NULL DEFAULT 0, ""GCOLCOLOR"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvStockInDetails_OrgId_StockInID_PartID"" ON miniservice.""SerInvStockInDetails"" (""OrgId"", ""StockInID"", ""PartID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstOrderComplainTypes"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""OrderComplainType"" text NOT NULL DEFAULT '', ""OrderComplainTypeName"" text NOT NULL DEFAULT '', ""FlagActive"" text NOT NULL DEFAULT '1', ""LogLUDTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstOrderComplainTypes_OrgId_OrderComplainType"" ON miniservice.""MstOrderComplainTypes"" (""OrgId"", ""OrderComplainType"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstOrderComplainImageTypes"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""OrderComplainImageType"" text NOT NULL DEFAULT '', ""OrderComplainImageName"" text NOT NULL DEFAULT '', ""FlagActive"" text NOT NULL DEFAULT '1', ""LogLUDTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstOrderComplainImageTypes_OrgId_OrderComplainImageType"" ON miniservice.""MstOrderComplainImageTypes"" (""OrgId"", ""OrderComplainImageType"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerOrderComplains"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""OrderComplainNo"" text NOT NULL DEFAULT '', ""DealerCode"" text, ""DealerName"" text, ""OrderComplainType"" text NOT NULL DEFAULT '', ""OrderComplainTypeName"" text,
            ""PartCode"" text NOT NULL DEFAULT '', ""VieName"" text, ""Quantity"" numeric(18,2) NOT NULL DEFAULT 0, ""VINCode"" text, ""Description"" text,
            ""RequestOrderNo"" text, ""OrderNo"" text, ""TSTOrderComplainNo"" text, ""TSTEmployeeCode"" text, ""TSTSolution"" text, ""TSTID"" text, ""TSTLUDTime"" timestamp,
            ""TransportUnit"" text, ""DeliveryDateTime"" timestamp, ""DeliveryBy"" text, ""DeliveryLocation"" text, ""ReceiveBy"" text, ""AssembleDateTime"" timestamp, ""AssembleBy"" text,
            ""CreateDTime"" timestamp NOT NULL DEFAULT now(), ""CreateBy"" text, ""DMSOrderComplainStatus"" text NOT NULL DEFAULT 'P',
            ""TSTOrderComplainStatus"" text, ""LogLUDTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerOrderComplains_OrgId_OrderComplainNo"" ON miniservice.""SerOrderComplains"" (""OrgId"", ""OrderComplainNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerOrderComplainAttachFiles"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""OrderComplainId"" integer NOT NULL DEFAULT 0, ""OrderComplainNo"" text NOT NULL DEFAULT '', ""OrderComplainImageType"" text NOT NULL DEFAULT '',
            ""OrderComplainImageName"" text, ""ImageName"" text NOT NULL DEFAULT '', ""ImagePath"" text)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstSerAppTypes"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""AppTypeCode"" text NOT NULL DEFAULT '', ""AppTypeName"" text NOT NULL DEFAULT '')");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstSerAppTypes_OrgId_AppTypeCode"" ON miniservice.""MstSerAppTypes"" (""OrgId"", ""AppTypeCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCavities"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""CavityNo"" text NOT NULL DEFAULT '', ""CavityName"" text NOT NULL DEFAULT '', ""CavityType"" text, ""DealerCode"" text, ""IsActive"" text NOT NULL DEFAULT '1', ""Note"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCavities_OrgId_CavityNo"" ON miniservice.""SerCavities"" (""OrgId"", ""CavityNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerApps"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""AppNo"" text NOT NULL DEFAULT '', ""ReceptionFNo"" text, ""DealerCode"" text, ""CusID"" integer NOT NULL DEFAULT 0,
            ""CusName"" text, ""CusTel"" text, ""CusMobile"" text, ""CusAddress"" text, ""OwnerName"" text, ""TaxCode"" text,
            ""ProvinceCode"" text, ""ProvinceName"" text, ""DistrictCode"" text, ""DistrictName"" text,
            ""CarID"" integer NOT NULL DEFAULT 0, ""PlateNo"" text, ""FrameNo"" text, ""EngineNo"" text, ""ColorCode"" text, ""ProductionCode"" text, ""ProductYear"" text, ""MemberCarID"" text,
            ""TradeMarkCode"" text, ""TradeMarkName"" text, ""ModelID"" text, ""ModelName"" text, ""TrademarkNameModel"" text,
            ""UserName"" text, ""Creator"" text, ""Source"" text NOT NULL DEFAULT 'DMS', ""EngineerName"" text, ""CVDVCode"" text,
            ""CavityID"" text NOT NULL DEFAULT '', ""CavityName"" text, ""sc_CavityNo"" text, ""sc_CavityName"" text,
            ""se_EngineerNo"" text, ""se_EngineerId"" text, ""se_EngineerName"" text, ""srf_ReceptionFNo"" text,
            ""AppDateTimeFrom"" timestamp NOT NULL DEFAULT now(), ""AppTimeFrom"" text NOT NULL DEFAULT '08:00:00',
            ""AppDateTime"" timestamp NOT NULL DEFAULT now(), ""AppTime"" text NOT NULL DEFAULT '17:00:00',
            ""AppStatus"" text NOT NULL DEFAULT '1', ""CusRequest"" text, ""AppTypeCode"" text NOT NULL DEFAULT '',
            ""ROID"" integer, ""RONo"" text, ""InsNo"" text, ""Note"" text, ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerApps_OrgId_AppNo"" ON miniservice.""SerApps"" (""OrgId"", ""AppNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerAppServiceItems"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""AppId"" integer NOT NULL DEFAULT 0, ""SerID"" text NOT NULL DEFAULT '', ""SerCode"" text, ""SerName"" text, ""Note"" text, ""StdManHour"" numeric(18,2) NOT NULL DEFAULT 1)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerAppPartItems"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""AppId"" integer NOT NULL DEFAULT 0, ""PartID"" integer NOT NULL DEFAULT 0, ""PartCode"" text, ""VieName"" text, ""EngName"" text, ""Unit"" text,
            ""InventoryQuantity"" numeric(18,2) NOT NULL DEFAULT 0, ""Quantity"" numeric(18,2) NOT NULL DEFAULT 0, ""Note"" text, ""Need"" numeric(18,2) NOT NULL DEFAULT 0)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerTechnicalLibraries"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""TechnicalLibraryCode"" text NOT NULL DEFAULT '', ""DealerCode"" text, ""DealerName"" text, ""PlateNo"" text,
            ""Model"" text NOT NULL DEFAULT '', ""Engine"" text NOT NULL DEFAULT '', ""Gear"" text, ""Version"" text NOT NULL DEFAULT '',
            ""ReRepairType"" text NOT NULL DEFAULT '', ""ReRepairRemark"" text, ""ReRepairFeedback"" text NOT NULL DEFAULT '',
            ""ReRepairReason"" text NOT NULL DEFAULT '', ""ReRepairSolution"" text NOT NULL DEFAULT '', ""ExclusionTest"" text,
            ""Type"" text NOT NULL DEFAULT '0', ""Remark"" text, ""IsActive"" text NOT NULL DEFAULT '0', ""ApprovedDate"" timestamp, ""ApprovedBy"" text,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerTechnicalLibraries_OrgId_TechnicalLibraryCode"" ON miniservice.""SerTechnicalLibraries"" (""OrgId"", ""TechnicalLibraryCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCampaignMarketings"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""CamMarketingNo"" text NOT NULL DEFAULT '', ""CreateDTime"" timestamp NOT NULL DEFAULT now(), ""CreateBy"" text,
            ""CamMarketingName"" text NOT NULL DEFAULT '', ""CamMarketingDesc"" text, ""EffDateStart"" timestamp, ""WarrantyDateStart"" timestamp,
            ""EffDateEnd"" timestamp, ""WarrantyDateEnd"" timestamp, ""ConditionPlateNo"" text, ""ConditionDealer"" text, ""ConditionFullVIN"" text, ""ConditionVIN"" text,
            ""ApprDTime"" timestamp, ""ApprBy"" text, ""CamMarketingStatus"" text NOT NULL DEFAULT 'P', ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCampaignMarketings_OrgId_CamMarketingNo"" ON miniservice.""SerCampaignMarketings"" (""OrgId"", ""CamMarketingNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCampaignMarketingParts"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""CampaignMarketingId"" integer NOT NULL DEFAULT 0, ""CamMarketingNo"" text NOT NULL DEFAULT '', ""PartCode"" text NOT NULL DEFAULT '',
            ""PercentDiscount"" numeric(18,2) NOT NULL DEFAULT 0, ""CamMarketingPartStatus"" text NOT NULL DEFAULT 'P')");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCampaignMarketingParts_OrgId_CampaignMarketingId_PartCode"" ON miniservice.""SerCampaignMarketingParts"" (""OrgId"", ""CampaignMarketingId"", ""PartCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCampaignMarketingVINs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""CampaignMarketingId"" integer NOT NULL DEFAULT 0, ""CamMarketingNo"" text NOT NULL DEFAULT '', ""VIN"" text NOT NULL DEFAULT '',
            ""CamMarketingVINStatus"" text NOT NULL DEFAULT 'P')");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCampaignMarketingVINs_OrgId_CampaignMarketingId_VIN"" ON miniservice.""SerCampaignMarketingVINs"" (""OrgId"", ""CampaignMarketingId"", ""VIN"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCampaignMarketingFullVINs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""CampaignMarketingId"" integer NOT NULL DEFAULT 0, ""CamMarketingNo"" text NOT NULL DEFAULT '', ""FullVIN"" text NOT NULL DEFAULT '',
            ""CamMarketingFullVINStatus"" text NOT NULL DEFAULT 'P')");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCampaignMarketingFullVINs_OrgId_CampaignMarketingId_FullVIN"" ON miniservice.""SerCampaignMarketingFullVINs"" (""OrgId"", ""CampaignMarketingId"", ""FullVIN"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCampaignMarketingDealers"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""CampaignMarketingId"" integer NOT NULL DEFAULT 0, ""CamMarketingNo"" text NOT NULL DEFAULT '', ""DealerCode"" text NOT NULL DEFAULT '',
            ""CamMarketingDealerStatus"" text NOT NULL DEFAULT 'P')");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCampaignMarketingDealers_OrgId_CampaignMarketingId_DealerCode"" ON miniservice.""SerCampaignMarketingDealers"" (""OrgId"", ""CampaignMarketingId"", ""DealerCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCampaignMarketingPlateNos"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""CampaignMarketingId"" integer NOT NULL DEFAULT 0, ""CamMarketingNo"" text NOT NULL DEFAULT '', ""StartPlateNo"" text NOT NULL DEFAULT '',
            ""CamMarketingPlateNoStatus"" text NOT NULL DEFAULT 'P')");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCampaignMarketingPlateNos_OrgId_CampaignMarketingId_StartPlateNo"" ON miniservice.""SerCampaignMarketingPlateNos"" (""OrgId"", ""CampaignMarketingId"", ""StartPlateNo"")");
        // Wave 5 Postgres tables & unique indexes
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstServiceTypes"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""TypeID"" text NOT NULL DEFAULT '', ""DealerCode"" text, ""TypeName"" text NOT NULL DEFAULT '',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLuBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstServiceTypes_OrgId_TypeID"" ON miniservice.""SerMstServiceTypes"" (""OrgId"", ""TypeID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCampaigns"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""CamNo"" text NOT NULL DEFAULT '', ""CamName"" text NOT NULL DEFAULT '',
            ""StartDate"" timestamp NOT NULL DEFAULT now(), ""FinishedDate"" timestamp NOT NULL DEFAULT now(),
            ""Note"" text, ""DealerCode"" text, ""IsActive"" text NOT NULL DEFAULT '1',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCampaigns_OrgId_CamNo"" ON miniservice.""SerCampaigns"" (""OrgId"", ""CamNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCamContacts"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""CamId"" integer NOT NULL DEFAULT 0, ""CusID"" integer, ""CarID"" integer NOT NULL DEFAULT 0,
            ""CusName"" text, ""Tel"" text, ""Mobile"" text, ""Email"" text, ""Address"" text,
            ""ContName"" text, ""ContTel"" text, ""ContMobile"" text, ""ContEmail"" text,
            ""PlateNo"" text, ""TradeMarkCode"" text, ""ModelName"" text, ""ContactDate"" timestamp,
            ""Status"" text NOT NULL DEFAULT '0', ""NewStatus"" text, ""Remark"" text)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""BtlBulletins"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""BulletinNo"" text NOT NULL DEFAULT '', ""BulletinNoHMC"" text NOT NULL DEFAULT '',
            ""CreateDate"" timestamp NOT NULL DEFAULT now(), ""DateExpired"" timestamp,
            ""FileNameAttachment"" text, ""FileAttachmentBase64"" text, ""IsActive"" text NOT NULL DEFAULT '1',
            ""Status"" text NOT NULL DEFAULT 'P', ""Remark"" text, ""UserCreate"" text,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text,
            ""VinNo"" text, ""PartCode"" text, ""PartName"" text, ""SerCode"" text, ""SerName"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_BtlBulletins_OrgId_BulletinNo"" ON miniservice.""BtlBulletins"" (""OrgId"", ""BulletinNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""BtlBulletinDtls"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""BulletinId"" integer NOT NULL DEFAULT 0, ""BulletinNo"" text, ""BulletinNoHMC"" text, ""DateExpired"" timestamp,
            ""SerCode"" text NOT NULL DEFAULT '', ""SerName"" text, ""PartCode"" text, ""PartName"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_BtlBulletinDtls_OrgId_BulletinId_SerCode_PartCode"" ON miniservice.""BtlBulletinDtls"" (""OrgId"", ""BulletinId"", ""SerCode"", ""PartCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""BtlBulletinVINs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""BulletinId"" integer NOT NULL DEFAULT 0, ""VinNo"" text NOT NULL DEFAULT '', ""DealerCode"" text, ""Status"" text NOT NULL DEFAULT 'P')");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_BtlBulletinVINs_OrgId_BulletinId_VinNo"" ON miniservice.""BtlBulletinVINs"" (""OrgId"", ""BulletinId"", ""VinNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerSupplierPayments"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""SupplierPaymentNo"" text NOT NULL DEFAULT '', ""SupplierID"" text NOT NULL DEFAULT '', ""SupplierName"" text,
            ""Address"" text, ""DealerCode"" text, ""CreateDTime"" timestamp NOT NULL DEFAULT now(), ""PaymentDTime"" timestamp,
            ""SupplierPaymentStatus"" text NOT NULL DEFAULT 'P', ""Description"" text, ""CreateBy"" text,
            ""LogLUBy"" text, ""LogLUDTime"" timestamp, ""ApprDTime"" timestamp, ""ApprBy"" text, ""PaymentBy"" text,
            ""PaymentType"" text, ""TSTRequestNo"" text, ""OrderPartNo"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerSupplierPayments_OrgId_SupplierPaymentNo"" ON miniservice.""SerSupplierPayments"" (""OrgId"", ""SupplierPaymentNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerSupplierPaymentDtls"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""SupplierPaymentId"" integer NOT NULL DEFAULT 0, ""SupplierPaymentNo"" text NOT NULL DEFAULT '',
            ""PartID"" integer NOT NULL DEFAULT 0, ""PartCode"" text, ""VieName"" text, ""Unit"" text,
            ""StockInID"" integer NOT NULL DEFAULT 0, ""StockInNo"" text NOT NULL DEFAULT '',
            ""QtyPay"" numeric(18,2) NOT NULL DEFAULT 0, ""Price"" numeric(18,2) NOT NULL DEFAULT 0, ""VAT"" numeric(18,2) NOT NULL DEFAULT 0,
            ""PriceAfterVAT"" numeric(18,2) NOT NULL DEFAULT 0, ""QtyInventory"" numeric(18,2) NOT NULL DEFAULT 0,
            ""LocationID"" text, ""LocationCode"" text, ""LocationName"" text,
            ""SupplierPaymentDtlStatus"" text NOT NULL DEFAULT 'P', ""LogLUDTime"" timestamp, ""LogLUBy"" text)");
        // Wave 6 Postgres tables & unique indexes
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstROWarrantyRenewals"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""VIN"" text NOT NULL DEFAULT '', ""WrtReneCateCode"" text NOT NULL DEFAULT '', ""WrtReneCateName"" text NOT NULL DEFAULT '',
            ""WrtReneDate"" timestamp NOT NULL DEFAULT now(), ""Remark"" text, ""DealerCode"" text, ""IsActive"" text NOT NULL DEFAULT '1',
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""IcicClaimByPlateNos"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ClaimNo"" text NOT NULL DEFAULT '', ""PlateNo"" text NOT NULL DEFAULT '', ""FrameNo"" text,
            ""CreatDate"" timestamp NOT NULL DEFAULT now(), ""ReceiveDate"" timestamp, ""DealerCode"" text,
            ""CusRequest"" text, ""ProcessDetail"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_IcicClaimByPlateNos_OrgId_ClaimNo"" ON miniservice.""IcicClaimByPlateNos"" (""OrgId"", ""ClaimNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""DlrPDIRequests"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""DlrPDIReqNo"" text NOT NULL DEFAULT '',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""ApprovedDate"" timestamp, ""Remark"" text,
            ""DlrPDIReqStatus"" text NOT NULL DEFAULT 'A', ""CreatedBy"" text, ""FlagAccessory"" text NOT NULL DEFAULT '0',
            ""VinTotal"" integer NOT NULL DEFAULT 0, ""VinFTotal"" integer NOT NULL DEFAULT 0)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DlrPDIRequests_OrgId_DlrPDIReqNo"" ON miniservice.""DlrPDIRequests"" (""OrgId"", ""DlrPDIReqNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""DlrPDIRequestDtls"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DlrPDIRequestId"" integer NOT NULL DEFAULT 0, ""DlrPDIReqNo"" text NOT NULL DEFAULT '', ""VIN"" text NOT NULL DEFAULT '',
            ""CVModelCode"" text, ""MCMModelName"" text, ""CVSpecCode"" text, ""MCSSpecDescription"" text, ""MCCColorNameVn"" text,
            ""DCDDlvExpectedDate"" timestamp, ""DlrContractNo"" text, ""DDCFullName"" text, ""RONo"" text, ""ROCreatedDate"" timestamp, ""ROStatus"" text,
            ""DlrPDIReqDtlStatus"" text NOT NULL DEFAULT 'A', ""CVSerialNo"" text, ""CVBatteryNo"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DlrPDIRequestDtls_OrgId_DlrPDIRequestId_VIN"" ON miniservice.""DlrPDIRequestDtls"" (""OrgId"", ""DlrPDIRequestId"", ""VIN"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstBOMs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""BOMCode"" text NOT NULL DEFAULT '', ""BOMDesc"" text NOT NULL DEFAULT '', ""Remark"" text,
            ""FlagActive"" text NOT NULL DEFAULT '1', ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstBOMs_OrgId_BOMCode"" ON miniservice.""MstBOMs"" (""OrgId"", ""BOMCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstBOMDtls"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""BOMId"" integer NOT NULL DEFAULT 0, ""BOMCode"" text NOT NULL DEFAULT '', ""PartCode"" text NOT NULL DEFAULT '',
            ""PartName"" text, ""Unit"" text, ""QtyMin"" numeric(18,2) NOT NULL DEFAULT 0, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstBOMDtls_OrgId_BOMId_PartCode"" ON miniservice.""MstBOMDtls"" (""OrgId"", ""BOMId"", ""PartCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstCalendars"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""CalendarType"" text NOT NULL DEFAULT 'DEFAULT', ""Date"" text NOT NULL DEFAULT '', ""StatusValue"" text NOT NULL DEFAULT '1',
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstCalendars_OrgId_CalendarType_Date"" ON miniservice.""MstCalendars"" (""OrgId"", ""CalendarType"", ""Date"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstCompartments"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""CompartmentCode"" text NOT NULL DEFAULT '', ""CompartmentName"" text NOT NULL DEFAULT '', ""FlagActive"" text NOT NULL DEFAULT '1',
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstCompartments_OrgId_CompartmentCode"" ON miniservice.""MstCompartments"" (""OrgId"", ""CompartmentCode"")");
        // Wave 7 Postgres tables & unique indexes
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstTempPrintTypes"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""TempPrintType"" text NOT NULL DEFAULT '', ""DealerCode"" text, ""TempPrintName"" text NOT NULL DEFAULT '', ""Remark"" text,
            ""FlagActive"" text NOT NULL DEFAULT '1', ""LogLUDTimeUTC"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstTempPrintTypes_OrgId_TempPrintType"" ON miniservice.""MstTempPrintTypes"" (""OrgId"", ""TempPrintType"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstTempPrintGroups"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""TempPrintType"" text NOT NULL DEFAULT '', ""DealerCode"" text, ""TempGrpPrintBody"" text, ""Remark"" text,
            ""FlagActive"" text NOT NULL DEFAULT '1', ""LogLUDTimeUTC"" timestamp, ""LogLUBy"" text, ""LinkPDF"" text, ""TempPrint"" text)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""DlrMstDealerContractFormPrints"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""TempPrint"" text NOT NULL DEFAULT '', ""DealerCode"" text NOT NULL DEFAULT '', ""TempPrintType"" text NOT NULL DEFAULT '',
            ""TempPrintName"" text, ""TempPrintBody"" text, ""CreateDTimeUTC"" timestamp NOT NULL DEFAULT now(), ""CreateBy"" text,
            ""Remark"" text, ""FlagActive"" text NOT NULL DEFAULT '1', ""LogLUDTimeUTC"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DlrMstDealerContractFormPrints_OrgId_TempPrint"" ON miniservice.""DlrMstDealerContractFormPrints"" (""OrgId"", ""TempPrint"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""FileSvFiles"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""FileId"" text NOT NULL DEFAULT '', ""NodeID"" text, ""NetworkID"" text, ""SolutionCode"" text, ""FileUrlLocal"" text, ""FileUrlFS"" text,
            ""FileFullName"" text NOT NULL DEFAULT '', ""FileType"" text NOT NULL DEFAULT '', ""FileSize"" bigint NOT NULL DEFAULT 0, ""FileContent"" text,
            ""RefNo"" text, ""RefType"" text, ""FileIdDelete"" text, ""CreateDTimeUTC"" timestamp NOT NULL DEFAULT now(), ""CreateBy"" text,
            ""LUDTimeUTC"" timestamp, ""LUBy"" text, ""UpdDTimeUTC"" timestamp, ""UpdBy"" text, ""DeleteDTimeUTC"" timestamp, ""DeleteBy"" text,
            ""FlagIsDeleted"" text NOT NULL DEFAULT '0', ""FlagIsRecycle"" text NOT NULL DEFAULT '0', ""LogLUDTimeUTC"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_FileSvFiles_OrgId_FileId"" ON miniservice.""FileSvFiles"" (""OrgId"", ""FileId"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""JdpMstJDPowerTerms"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""JDPTermCode"" text NOT NULL DEFAULT '', ""JDPTermName"" text NOT NULL DEFAULT '',
            ""JDPStartDate"" timestamp NOT NULL DEFAULT now(), ""JPDEndDate"" timestamp NOT NULL DEFAULT now(),
            ""FlagActive"" text NOT NULL DEFAULT '1', ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text,
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_JdpMstJDPowerTerms_OrgId_JDPTermCode"" ON miniservice.""JdpMstJDPowerTerms"" (""OrgId"", ""JDPTermCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""JdpMstJDPowerTermDtls"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""JdpTermId"" integer NOT NULL DEFAULT 0, ""JDPTermCode"" text NOT NULL DEFAULT '', ""VIN"" text NOT NULL DEFAULT '',
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_JdpMstJDPowerTermDtls_OrgId_JdpTermId_VIN"" ON miniservice.""JdpMstJDPowerTermDtls"" (""OrgId"", ""JdpTermId"", ""VIN"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SysObjects"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ObjectCode"" text NOT NULL DEFAULT '', ""ObjectName"" text NOT NULL DEFAULT '', ""ServiceCode"" text,
            ""ObjectType"" text NOT NULL DEFAULT 'MENU', ""FlagExecModal"" text NOT NULL DEFAULT '0', ""FlagActive"" text NOT NULL DEFAULT '1',
            ""BizUserType"" text, ""DealerCode"" text, ""PartnerCode"" text NOT NULL DEFAULT 'WEB')");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysObjects_OrgId_ObjectCode_PartnerCode"" ON miniservice.""SysObjects"" (""OrgId"", ""ObjectCode"", ""PartnerCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MapSGSOs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""GroupCode"" text NOT NULL DEFAULT '', ""ObjectCode"" text NOT NULL DEFAULT '', ""DealerCode"" text, ""PartnerCode"" text NOT NULL DEFAULT 'WEB',
            ""BizUserType"" text, ""so_ObjectCode"" text, ""so_ObjectName"" text, ""so_ServiceCode"" text, ""so_ObjectType"" text,
            ""so_FlagExecModal"" text, ""so_FlagActive"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MapSGSOs_OrgId_GroupCode_ObjectCode_DealerCode_PartnerCode"" ON miniservice.""MapSGSOs"" (""OrgId"", ""GroupCode"", ""ObjectCode"", ""DealerCode"", ""PartnerCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SysGroups"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""GroupCode"" text NOT NULL DEFAULT '', ""GroupName"" text NOT NULL DEFAULT '', ""DealerCode"" text, ""PartnerCode"" text NOT NULL DEFAULT 'WEB',
            ""FlagActive"" text NOT NULL DEFAULT '1')");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysGroups_OrgId_GroupCode_DealerCode_PartnerCode"" ON miniservice.""SysGroups"" (""OrgId"", ""GroupCode"", ""DealerCode"", ""PartnerCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SysUsers"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""UserCode"" text NOT NULL DEFAULT '', ""UserName"" text NOT NULL DEFAULT '', ""SUDealerCode"" text,
            ""FlagSysAdmin"" text NOT NULL DEFAULT '0', ""SUFlagActive"" text NOT NULL DEFAULT '1', ""UserPhone"" text, ""UserEmail"" text,
            ""PartnerCode"" text NOT NULL DEFAULT 'WEB')");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysUsers_OrgId_UserCode_PartnerCode"" ON miniservice.""SysUsers"" (""OrgId"", ""UserCode"", ""PartnerCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MapSGSUs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""GroupCode"" text NOT NULL DEFAULT '', ""GroupName"" text, ""sg_GroupName"" text, ""UserCode"" text NOT NULL DEFAULT '',
            ""UserName"" text, ""su_UserName"" text, ""SUDealerCode"" text, ""FlagSysAdmin"" text, ""SUFlagActive"" text,
            ""UserPhone"" text, ""UserEmail"" text, ""PartnerCode"" text NOT NULL DEFAULT 'WEB', ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MapSGSUs_OrgId_GroupCode_UserCode_SUDealerCode_PartnerCode"" ON miniservice.""MapSGSUs"" (""OrgId"", ""GroupCode"", ""UserCode"", ""SUDealerCode"", ""PartnerCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstCarModelStds"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ModelCode"" text NOT NULL DEFAULT '', ""ModelName"" text NOT NULL DEFAULT '', ""FlagActive"" text NOT NULL DEFAULT '1',
            ""Remark"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstCarModelStds_OrgId_ModelCode"" ON miniservice.""MstCarModelStds"" (""OrgId"", ""ModelCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstDealerBankAccounts"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""AccountNo"" text NOT NULL DEFAULT '', ""Idx"" integer NOT NULL DEFAULT 0,
            ""AccountName"" text NOT NULL DEFAULT '', ""AccountBankName"" text NOT NULL DEFAULT '', ""AccountBankBin"" text,
            ""FlagActive"" text NOT NULL DEFAULT '1', ""Remark"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDealerBankAccounts_OrgId_DealerCode_AccountNo"" ON miniservice.""MstDealerBankAccounts"" (""OrgId"", ""DealerCode"", ""AccountNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstDealers"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""AreaCode"" text, ""BUCode"" text, ""BUPattern"" text, ""DealerName"" text NOT NULL DEFAULT '',
            ""DealerStatus"" text, ""DealerScale"" text, ""CompanyName"" text, ""CompanyAddress"" text, ""ShowroomAddress"" text,
            ""PhoneNo"" text, ""FaxNo"" text, ""GarageAddress"" text, ""GaragePhoneNo"" text, ""GarageFaxNo"" text,
            ""DirectorName"" text, ""DirectorPhoneNo"" text, ""DirectorEmail"" text, ""SalesManagerName"" text, ""SalesManagerPhoneNo"" text, ""SalesManagerEmail"" text,
            ""GarageManagerName"" text, ""GarageManagerPhoneNo"" text, ""GarageManagerEmail"" text, ""TaxCode"" text, ""ContactName"" text,
            ""Remark"" TEXT, ""FlagActive"" text NOT NULL DEFAULT '1', ""LogLUDateTime"" timestamp, ""LogLUBy"" text,
            ""FlagDealerHTC"" text NOT NULL DEFAULT '1', ""ProvinceCode"" text, ""FlagHQ"" text NOT NULL DEFAULT '0', ""WarrantyStaffInCharge"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDealers_OrgId_DealerCode"" ON miniservice.""MstDealers"" (""OrgId"", ""DealerCode"")");
        // Wave 8 Postgres tables & unique indexes
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstDealerTargetTypes"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""TargetTypeCode"" text NOT NULL DEFAULT '', ""Idx"" integer NOT NULL DEFAULT 0, ""TargetTypeName"" text NOT NULL DEFAULT '',
            ""FlagActive"" text NOT NULL DEFAULT '1', ""Remark"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDealerTargetTypes_OrgId_TargetTypeCode"" ON miniservice.""MstDealerTargetTypes"" (""OrgId"", ""TargetTypeCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstDealerTargets"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""TargetYear"" text NOT NULL DEFAULT '', ""CreatedBy"" text, ""CreatedDateTime"" timestamp NOT NULL DEFAULT now(),
            ""UpdateBy"" text, ""UpdateDateTime"" timestamp, ""LogLUBy"" text, ""LogLUDateTime"" timestamp)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDealerTargets_OrgId_TargetYear"" ON miniservice.""MstDealerTargets"" (""OrgId"", ""TargetYear"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstDealerTargetDetails"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerTargetId"" integer NOT NULL DEFAULT 0, ""TargetYear"" text NOT NULL DEFAULT '', ""DealerCode"" text NOT NULL DEFAULT '',
            ""DealerName"" text, ""TargetMonth"" text NOT NULL DEFAULT '', ""TargetTypeCode"" text NOT NULL DEFAULT '',
            ""TargetValue"" bigint NOT NULL DEFAULT 0, ""CreatedBy"" text, ""CreatedDateTime"" timestamp NOT NULL DEFAULT now(),
            ""LogLUBy"" text, ""LogLUDateTime"" timestamp)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDealerTargetDetails_OrgId_DealerTargetId_DealerCode_TargetMonth_TargetTypeCode"" ON miniservice.""MstDealerTargetDetails"" (""OrgId"", ""DealerTargetId"", ""DealerCode"", ""TargetMonth"", ""TargetTypeCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstDeliveryLocations"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DeliveryLocationCode"" text NOT NULL DEFAULT '', ""DeliveryLocationName"" text NOT NULL DEFAULT '',
            ""DealerCode"" text NOT NULL DEFAULT '', ""DealerName"" text, ""FlagActive"" text NOT NULL DEFAULT '1',
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDeliveryLocations_OrgId_DealerCode_DeliveryLocationCode"" ON miniservice.""MstDeliveryLocations"" (""OrgId"", ""DealerCode"", ""DeliveryLocationCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstDistricts"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ProvinceCode"" text NOT NULL DEFAULT '', ""DistrictCode"" text NOT NULL DEFAULT '', ""DistrictName"" text NOT NULL DEFAULT '',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""FlagActive"" text NOT NULL DEFAULT '1',
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDistricts_OrgId_ProvinceCode_DistrictCode"" ON miniservice.""MstDistricts"" (""OrgId"", ""ProvinceCode"", ""DistrictCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstParams"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ParamCode"" text NOT NULL DEFAULT '', ""DealerCode"" text NOT NULL DEFAULT '', ""ParamValue"" text NOT NULL DEFAULT '',
            ""ParamType"" text NOT NULL DEFAULT '', ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstParams_OrgId_DealerCode_ParamType_ParamCode"" ON miniservice.""MstParams"" (""OrgId"", ""DealerCode"", ""ParamType"", ""ParamCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstPlateColors"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""PlateColorCode"" text NOT NULL DEFAULT '', ""PlateColorName"" text NOT NULL DEFAULT '', ""ColorHexCode"" text NOT NULL DEFAULT '')");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstPlateColors_OrgId_PlateColorCode"" ON miniservice.""MstPlateColors"" (""OrgId"", ""PlateColorCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstProvinces"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ProvinceCode"" text NOT NULL DEFAULT '', ""AreaCode"" text, ""ProvinceName"" text NOT NULL DEFAULT '',
            ""FlagActive"" text NOT NULL DEFAULT '1', ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text,
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstProvinces_OrgId_ProvinceCode"" ON miniservice.""MstProvinces"" (""OrgId"", ""ProvinceCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstStaffs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""StaffCode"" text NOT NULL DEFAULT '', ""StaffName"" text NOT NULL DEFAULT '', ""FlagActive"" text NOT NULL DEFAULT '1',
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstStaffs_OrgId_StaffCode"" ON miniservice.""MstStaffs"" (""OrgId"", ""StaffCode"")");
        // Wave 9 Postgres tables & unique indexes
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstDeliveryForms"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DeliveryFormCode"" text NOT NULL DEFAULT '', ""DeliveryFormName"" text NOT NULL DEFAULT '', ""FlagActive"" text NOT NULL DEFAULT '1',
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDeliveryForms_OrgId_DeliveryFormCode"" ON miniservice.""MstDeliveryForms"" (""OrgId"", ""DeliveryFormCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstVINModelOrginals"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""VINCode"" text NOT NULL DEFAULT '', ""ModelCode"" text NOT NULL DEFAULT '', ""OrginalCode"" text NOT NULL DEFAULT '',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text,
            ""FlagActive"" text NOT NULL DEFAULT '1', ""Remark"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstVINModelOrginals_OrgId_VINCode"" ON miniservice.""MstVINModelOrginals"" (""OrgId"", ""VINCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerEngineers"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""GroupRID"" integer, ""DealerCode"" text NOT NULL DEFAULT '', ""EngineerNo"" text NOT NULL DEFAULT '', ""EngineerName"" text NOT NULL DEFAULT '',
            ""Note"" text, ""IsActive"" text NOT NULL DEFAULT '1', ""LogLUDateTime"" timestamp, ""LogLUBy"" text,
            ""IsEngineer"" text NOT NULL DEFAULT '1', ""PaidCreatedDate"" timestamp, ""StartWorkDate"" timestamp, ""FinishWorkDate"" timestamp,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""GroupRName"" text, ""TypeEngineer"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerEngineers_OrgId_DealerCode_EngineerNo"" ON miniservice.""SerEngineers"" (""OrgId"", ""DealerCode"", ""EngineerNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""ReqPartPrices"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ReqPartPriceNo"" text NOT NULL DEFAULT '', ""DealerCode"" text NOT NULL DEFAULT '', ""TSTReqPartPriceID"" text, ""TSTSentDate"" timestamp,
            ""CreateDTime"" timestamp NOT NULL DEFAULT now(), ""CreateBy"" text, ""LUDTime"" timestamp, ""LUBy"" text,
            ""ApprDTime"" timestamp, ""ApprBy"" text, ""FinishDTime"" timestamp, ""FinishBy"" text, ""Description"" text,
            ""DMSReqPartPriceStatus"" text NOT NULL DEFAULT 'P', ""TSTReqPartPriceStatus"" text NOT NULL DEFAULT '1',
            ""IsUpdatePrice"" text NOT NULL DEFAULT 'P', ""LogLUDTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_ReqPartPrices_OrgId_ReqPartPriceNo"" ON miniservice.""ReqPartPrices"" (""OrgId"", ""ReqPartPriceNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""ReqPartPriceDtls"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ReqPartPriceId"" integer NOT NULL DEFAULT 0, ""ReqPartPriceNo"" text NOT NULL DEFAULT '',
            ""DeliveryFormCode"" text NOT NULL DEFAULT '', ""DeliveryFormName"" text, ""VINCode"" text,
            ""DMSPartCode"" text NOT NULL DEFAULT '', ""VieName"" text, ""ReqPartPriceDtlStatus"" text NOT NULL DEFAULT 'P',
            ""TSTPrice"" numeric(18,2) NOT NULL DEFAULT 0, ""DateEffect"" timestamp, ""TSTPartCode"" text, ""Remark"" text,
            ""LogLUDTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_ReqPartPriceDtls_OrgId_ReqPartPriceId_DMSPartCode"" ON miniservice.""ReqPartPriceDtls"" (""OrgId"", ""ReqPartPriceId"", ""DMSPartCode"")");
        // Wave 10 Postgres tables & unique indexes
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerGroupRepairs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""GroupRNo"" text NOT NULL DEFAULT '', ""DealerCode"" text NOT NULL DEFAULT '', ""GroupRName"" text NOT NULL DEFAULT '',
            ""Note"" text, ""IsActive"" text NOT NULL DEFAULT '1',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerGroupRepairs_OrgId_DealerCode_GroupRNo"" ON miniservice.""SerGroupRepairs"" (""OrgId"", ""DealerCode"", ""GroupRNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstLocations"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""LocationCode"" text NOT NULL DEFAULT '', ""LocationName"" text NOT NULL DEFAULT '',
            ""LocationType"" integer NOT NULL DEFAULT 0, ""LocationSurface"" integer NOT NULL DEFAULT 0, ""LocationHight"" integer NOT NULL DEFAULT 0,
            ""StockNo"" text NOT NULL DEFAULT '', ""DealerCode"" text NOT NULL DEFAULT '', ""IsActive"" text NOT NULL DEFAULT '1',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstLocations_OrgId_DealerCode_LocationCode"" ON miniservice.""SerMstLocations"" (""OrgId"", ""DealerCode"", ""LocationCode"")");
        // Wave 11 Postgres tables & indexes
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstTradeMarks"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""TradeMarkCode"" text NOT NULL DEFAULT '', ""DealerCode"" text NOT NULL DEFAULT '', ""TradeMarkName"" text NOT NULL DEFAULT '',
            ""IsActive"" text NOT NULL DEFAULT '1', ""Logo"" text,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstTradeMarks_OrgId_DealerCode_TradeMarkCode"" ON miniservice.""SerMstTradeMarks"" (""OrgId"", ""DealerCode"", ""TradeMarkCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstModels"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""TradeMarkCode"" text NOT NULL DEFAULT '', ""ProductionCode"" text,
            ""ModelName"" text NOT NULL DEFAULT '', ""ModelCode"" text NOT NULL DEFAULT '', ""IsActive"" text NOT NULL DEFAULT '1',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerMstModels_OrgId_DealerCode_TradeMarkCode_ModelName"" ON miniservice.""SerMstModels"" (""OrgId"", ""DealerCode"", ""TradeMarkCode"", ""ModelName"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstCustomerTypes"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""CusTypeName"" text NOT NULL DEFAULT '', ""CusFactor"" numeric(18,4) NOT NULL DEFAULT 1,
            ""IsActive"" text NOT NULL DEFAULT '1', ""CusPersonType"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstCustomerTypes_OrgId_DealerCode_CusTypeName"" ON miniservice.""SerMstCustomerTypes"" (""OrgId"", ""DealerCode"", ""CusTypeName"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstCusServiceFactors"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""CusTypeID"" integer NOT NULL DEFAULT 0, ""SerID"" integer NOT NULL DEFAULT 0,
            ""Factor"" numeric(18,4) NOT NULL DEFAULT 1, ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstCusServiceFactors_OrgId_DealerCode_SerID_CusTypeID"" ON miniservice.""SerMstCusServiceFactors"" (""OrgId"", ""DealerCode"", ""SerID"", ""CusTypeID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstROMaintanceSettings"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""STT"" integer NOT NULL DEFAULT 0, ""Km"" integer NOT NULL DEFAULT 0, ""Maintances"" integer NOT NULL DEFAULT 0,
            ""FlagActive"" text NOT NULL DEFAULT '1', ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstROMaintanceSettings_OrgId_Km"" ON miniservice.""SerMstROMaintanceSettings"" (""OrgId"", ""Km"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstROWarrantyPhotoTypes"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ROWPTCode"" text NOT NULL DEFAULT '', ""ROWPTName"" text NOT NULL DEFAULT '', ""FlagActive"" text NOT NULL DEFAULT '1',
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstROWarrantyPhotoTypes_OrgId_ROWPTCode"" ON miniservice.""SerMstROWarrantyPhotoTypes"" (""OrgId"", ""ROWPTCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstROWarrantyTypePhotoTypes"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ROWTID"" text NOT NULL DEFAULT '', ""ROWPTCode"" text NOT NULL DEFAULT '', ""ROWPTName"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstROWarrantyTypePhotoTypes_OrgId_ROWTID_ROWPTCode"" ON miniservice.""SerMstROWarrantyTypePhotoTypes"" (""OrgId"", ""ROWTID"", ""ROWPTCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstROWarrantyWorks"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""STT"" integer NOT NULL DEFAULT 0, ""ROWWorkCode"" text NOT NULL DEFAULT '', ""ROWWorkName"" text NOT NULL DEFAULT '',
            ""Model"" text, ""AppTypeCode"" text, ""Price"" numeric(18,2) NOT NULL DEFAULT 0, ""RatePrice"" numeric(18,2) NOT NULL DEFAULT 0,
            ""RateHour"" numeric(18,2) NOT NULL DEFAULT 0, ""VAT"" numeric(18,2) NOT NULL DEFAULT 0, ""Remark"" text, ""FlagActive"" text NOT NULL DEFAULT '1',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstROWarrantyWorks_OrgId_ROWWorkCode"" ON miniservice.""SerMstROWarrantyWorks"" (""OrgId"", ""ROWWorkCode"")");
        // Wave 12 Postgres tables & indexes
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInvStocks"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""StockNo"" text NOT NULL DEFAULT '', ""DealerCode"" text NOT NULL DEFAULT '', ""StockName"" text NOT NULL DEFAULT '',
            ""Contact"" text, ""Address"" text NOT NULL DEFAULT '', ""Email"" text, ""Telephone"" text, ""Fax"" text,
            ""Mobi"" text, ""Manager"" text, ""Description"" text, ""IsActive"" text NOT NULL DEFAULT '1',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvStocks_OrgId_DealerCode_StockNo"" ON miniservice.""SerInvStocks"" (""OrgId"", ""DealerCode"", ""StockNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInvPartPrices"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""PartID"" integer NOT NULL DEFAULT 0, ""PartCode"" text NOT NULL DEFAULT '',
            ""VieName"" text, ""EngName"" text, ""Price"" numeric(18,2) NOT NULL DEFAULT 0, ""DateEffect"" timestamp NOT NULL DEFAULT now(),
            ""Remark"" text, ""FlagInTST"" text NOT NULL DEFAULT '0', ""IsActive"" text NOT NULL DEFAULT '1',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerInvPartPrices_OrgId_DealerCode_PartID_DateEffect"" ON miniservice.""SerInvPartPrices"" (""OrgId"", ""DealerCode"", ""PartID"", ""DateEffect"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInvStockOutOrders"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""StockOutOrderNo"" text NOT NULL DEFAULT '', ""StockOutOrderTime"" timestamp NOT NULL DEFAULT now(),
            ""RequestDeliveryTime"" timestamp, ""Priority"" integer, ""Description"" text, ""BackOrderIndex"" integer NOT NULL DEFAULT 0,
            ""Status"" text NOT NULL DEFAULT '1', ""UserCode"" text, ""CusID"" integer, ""CusName"" text, ""ROID"" integer, ""RONo"" text,
            ""StockOutType"" text NOT NULL DEFAULT '1', ""QuoteID"" integer, ""StockOutID"" integer, ""StockNo"" text, ""StockName"" text, ""PlateNo"" text,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvStockOutOrders_OrgId_DealerCode_StockOutOrderNo"" ON miniservice.""SerInvStockOutOrders"" (""OrgId"", ""DealerCode"", ""StockOutOrderNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInvStockOutOrderDetails"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""StockOutOrderID"" integer NOT NULL DEFAULT 0, ""StockOutOrderNo"" text NOT NULL DEFAULT '', ""PartID"" integer NOT NULL DEFAULT 0,
            ""PartCode"" text NOT NULL DEFAULT '', ""VieName"" text, ""Unit"" text, ""OrderQuantity"" numeric(18,2) NOT NULL DEFAULT 0,
            ""Quantity"" numeric(18,2) NOT NULL DEFAULT 0, ""SOOQuantity"" numeric(18,2) NOT NULL DEFAULT 0, ""SOQuantity"" numeric(18,2) NOT NULL DEFAULT 0,
            ""Price"" numeric(18,2) NOT NULL DEFAULT 0, ""VAT"" numeric(18,2) NOT NULL DEFAULT 0, ""MSTPrice"" numeric(18,2) NOT NULL DEFAULT 0, ""MSTVAT"" numeric(18,2) NOT NULL DEFAULT 0,
            ""PartPriceID"" text, ""FlagInTST"" text NOT NULL DEFAULT '0', ""InstockQuantity"" numeric(18,2) NOT NULL DEFAULT 0,
            ""BalanceLocationID"" integer, ""InStockLocationID"" integer, ""Description"" text)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerInvStockOutOrderDetails_OrgId_StockOutOrderID_PartID"" ON miniservice.""SerInvStockOutOrderDetails"" (""OrgId"", ""StockOutOrderID"", ""PartID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInvStockAdjs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""StockAdjNo"" text NOT NULL DEFAULT '', ""StockAdjDate"" timestamp NOT NULL DEFAULT now(),
            ""Status"" text NOT NULL DEFAULT '1', ""UserCreate"" text, ""UserName"" text, ""Remark"" text,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInvStockAdjs_OrgId_DealerCode_StockAdjNo"" ON miniservice.""SerInvStockAdjs"" (""OrgId"", ""DealerCode"", ""StockAdjNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInvStockAdjDetails"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""StockAdjId"" integer NOT NULL DEFAULT 0, ""PartID"" integer NOT NULL DEFAULT 0, ""PartCode"" text NOT NULL DEFAULT '',
            ""VieName"" text, ""Unit"" text, ""Quantity"" numeric(18,2) NOT NULL DEFAULT 0, ""BalanceQuantity"" numeric(18,2) NOT NULL DEFAULT 0,
            ""BalanceLocationID"" integer, ""InStockLocationId"" integer NOT NULL DEFAULT 0, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerInvStockAdjDetails_OrgId_StockAdjId_PartID"" ON miniservice.""SerInvStockAdjDetails"" (""OrgId"", ""StockAdjId"", ""PartID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerServicePackages"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""ServicePackageNo"" text NOT NULL DEFAULT '', ""ServicePackageName"" text NOT NULL DEFAULT '',
            ""TakingTime"" numeric(18,2) NOT NULL DEFAULT 0, ""Description"" text, ""Creator"" text, ""IsPublicFlag"" text NOT NULL DEFAULT '0',
            ""IsUserBasePrice"" text NOT NULL DEFAULT '0', ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text,
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerServicePackages_OrgId_DealerCode_ServicePackageNo"" ON miniservice.""SerServicePackages"" (""OrgId"", ""DealerCode"", ""ServicePackageNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerServicePackageServiceItems"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ServicePackageID"" integer NOT NULL DEFAULT 0, ""SerID"" integer NOT NULL DEFAULT 0, ""SerCode"" text NOT NULL DEFAULT '',
            ""SerName"" text, ""Factor"" numeric(18,4) NOT NULL DEFAULT 1, ""ActManHour"" numeric(18,2) NOT NULL DEFAULT 1, ""Price"" numeric(18,2) NOT NULL DEFAULT 0,
            ""VAT"" numeric(18,2) NOT NULL DEFAULT 0, ""Amount"" numeric(18,2) NOT NULL DEFAULT 0, ""ExpenseType"" text, ""ROType"" text,
            ""FlagWarranty"" text NOT NULL DEFAULT '0', ""Note"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerServicePackageServiceItems_OrgId_ServicePackageID_SerID"" ON miniservice.""SerServicePackageServiceItems"" (""OrgId"", ""ServicePackageID"", ""SerID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerServicePackagePartItems"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ServicePackageID"" integer NOT NULL DEFAULT 0, ""PartID"" integer NOT NULL DEFAULT 0, ""PartCode"" text NOT NULL DEFAULT '',
            ""VieName"" text, ""EngName"" text, ""Unit"" text, ""Factor"" numeric(18,4) NOT NULL DEFAULT 1, ""Quantity"" numeric(18,2) NOT NULL DEFAULT 1,
            ""Price"" numeric(18,2) NOT NULL DEFAULT 0, ""VAT"" numeric(18,2) NOT NULL DEFAULT 0, ""Amount"" numeric(18,2) NOT NULL DEFAULT 0, ""ExpenseType"" text,
            ""FlagInTST"" text NOT NULL DEFAULT '0', ""Note"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerServicePackagePartItems_OrgId_ServicePackageID_PartID"" ON miniservice.""SerServicePackagePartItems"" (""OrgId"", ""ServicePackageID"", ""PartID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInsuranceContracts"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""InContractNo"" text NOT NULL DEFAULT '', ""InContractCode"" text NOT NULL DEFAULT '',
            ""StartDate"" timestamp NOT NULL DEFAULT now(), ""FinishDate"" timestamp NOT NULL DEFAULT now(),
            ""TypePayment"" text NOT NULL DEFAULT '1', ""InsNo"" text NOT NULL DEFAULT '', ""InsVieName"" text,
            ""PaymentLimit"" numeric(18,2) NOT NULL DEFAULT 0, ""IsActive"" text NOT NULL DEFAULT '1',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerInsuranceContracts_OrgId_DealerCode_InContractNo"" ON miniservice.""SerInsuranceContracts"" (""OrgId"", ""DealerCode"", ""InContractNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCustomerGroups"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""GroupNo"" text NOT NULL DEFAULT '', ""GroupName"" text NOT NULL DEFAULT '',
            ""Address"" text NOT NULL DEFAULT '', ""TelePhone"" text, ""Fax"" text, ""Email"" text, ""TaxCode"" text,
            ""Description"" text, ""IsActive"" text NOT NULL DEFAULT '1',
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCustomerGroups_OrgId_DealerCode_GroupNo"" ON miniservice.""SerCustomerGroups"" (""OrgId"", ""DealerCode"", ""GroupNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCustomerGroupCustomers"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""CustomerGroupId"" integer NOT NULL DEFAULT 0, ""GroupNo"" text NOT NULL DEFAULT '', ""CusID"" integer NOT NULL DEFAULT 0,
            ""DealerCode"" text NOT NULL DEFAULT '', ""CusName"" text, ""Address"" text, ""Mobile"" text, ""Description"" text,
            ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerCustomerGroupCustomers_OrgId_CustomerGroupId_CusID"" ON miniservice.""SerCustomerGroupCustomers"" (""OrgId"", ""CustomerGroupId"", ""CusID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerAssignmentWorks"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ROID"" integer NOT NULL DEFAULT 0, ""DealerCode"" text NOT NULL DEFAULT '', ""RONo"" text, ""PlateNo"" text, ""FrameNo"" text,
            ""ModelCode"" text, ""ModelName"" text,
            ""SCCPlanStartDTime"" timestamp, ""SCCActualStartDTime"" timestamp, ""SCCPlanFinishDTime"" timestamp, ""SCCActualFinishDTime"" timestamp, ""SCCCavityID"" integer,
            ""SCDPlanStartDTime"" timestamp, ""SCDActualStartDTime"" timestamp, ""SCDPlanFinishDTime"" timestamp, ""SCDActualFinishDTime"" timestamp, ""SCDCavityID"" integer,
            ""SCNPlanStartDTime"" timestamp, ""SCNActualStartDTime"" timestamp, ""SCNPlanFinishDTime"" timestamp, ""SCNActualFinishDTime"" timestamp, ""SCNCavityID"" integer,
            ""SCSPlanStartDTime"" timestamp, ""SCSActualStartDTime"" timestamp, ""SCSPlanFinishDTime"" timestamp, ""SCSActualFinishDTime"" timestamp, ""SCSCavityID"" integer,
            ""SCDBPlanStartDTime"" timestamp, ""SCDBActualStartDTime"" timestamp, ""SCDBPlanFinishDTime"" timestamp, ""SCDBActualFinishDTime"" timestamp, ""SCDBCavityID"" integer,
            ""SCLRPlanStartDTime"" timestamp, ""SCLRActualStartDTime"" timestamp, ""SCLRPlanFinishDTime"" timestamp, ""SCLRActualFinishDTime"" timestamp, ""SCLRCavityID"" integer,
            ""SCKSCPlanStartDTime"" timestamp, ""SCKSCActualStartDTime"" timestamp, ""SCKSCPlanFinishDTime"" timestamp, ""SCKSCActualFinishDTime"" timestamp, ""SCKSCCavityID"" integer,
            ""WorkTypeStart"" text, ""WorkTypePause"" text, ""WorkTypeFinish"" text, ""FlagArise"" text, ""WorkTypeArise"" text,
            ""CreateDTime"" timestamp NOT NULL DEFAULT now(), ""CreateBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerAssignmentWorks_OrgId_DealerCode_ROID"" ON miniservice.""SerAssignmentWorks"" (""OrgId"", ""DealerCode"", ""ROID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerAssignmentWorkEngineers"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""AssignmentWorkId"" integer NOT NULL DEFAULT 0, ""ROID"" integer NOT NULL DEFAULT 0, ""DealerCode"" text NOT NULL DEFAULT '',
            ""EngineerID"" integer NOT NULL DEFAULT 0, ""EngineerNo"" text, ""EngineerName"" text, ""GroupRID"" text, ""GroupRName"" text,
            ""WorkType"" text NOT NULL DEFAULT '', ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerAssignmentWorkEngineers_OrgId_AssignmentWorkId_EngineerID_WorkType"" ON miniservice.""SerAssignmentWorkEngineers"" (""OrgId"", ""AssignmentWorkId"", ""EngineerID"", ""WorkType"")");
        // Wave 13 Postgres tables & indexes
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerPayments"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""CusID"" integer, ""InsNo"" text, ""SupplierID"" integer,
            ""PaymentNo"" text NOT NULL DEFAULT '', ""PaymentType"" text NOT NULL DEFAULT '1', ""PaymentAmount"" numeric(18,2) NOT NULL DEFAULT 0,
            ""PayPersonName"" text, ""PayPersonIDCardNo"" text, ""PayDate"" timestamp NOT NULL DEFAULT now(), ""Note"" text,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerPayments_OrgId_DealerCode_PaymentNo"" ON miniservice.""SerPayments"" (""OrgId"", ""DealerCode"", ""PaymentNo"")");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerPayments_OrgId_DealerCode_PaymentType"" ON miniservice.""SerPayments"" (""OrgId"", ""DealerCode"", ""PaymentType"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerPaymentDetails"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""CusDebitID"" integer NOT NULL DEFAULT 0, ""PaymentID"" integer NOT NULL DEFAULT 0,
            ""PaymentDetailAmount"" numeric(18,2) NOT NULL DEFAULT 0, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerPaymentDetails_OrgId_DealerCode_PaymentID_CusDebitID"" ON miniservice.""SerPaymentDetails"" (""OrgId"", ""DealerCode"", ""PaymentID"", ""CusDebitID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""TSTMstPartTypes"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""TypeCode"" text NOT NULL DEFAULT '', ""TypeName"" text NOT NULL DEFAULT '', ""FlagActive"" text NOT NULL DEFAULT '1',
            ""LogLUDTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_TSTMstPartTypes_OrgId_TypeCode"" ON miniservice.""TSTMstPartTypes"" (""OrgId"", ""TypeCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""TSTMstPartGroups"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""GroupCode"" text NOT NULL DEFAULT '', ""GroupName"" text NOT NULL DEFAULT '', ""FlagActive"" text NOT NULL DEFAULT '1',
            ""LogLUDTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_TSTMstPartGroups_OrgId_GroupCode"" ON miniservice.""TSTMstPartGroups"" (""OrgId"", ""GroupCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""TSTMstParts"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""TSTPartCode"" text NOT NULL DEFAULT '', ""TSTPrice"" numeric(18,2) NOT NULL DEFAULT 0, ""TSTPriceBefore"" numeric(18,2) NOT NULL DEFAULT 0,
            ""LUDTime"" timestamp, ""LUBy"" text, ""VieName"" text NOT NULL DEFAULT '', ""VAT"" numeric(18,2) NOT NULL DEFAULT 0, ""Unit"" text,
            ""DateEffect"" timestamp, ""TSTCost"" numeric(18,2) NOT NULL DEFAULT 0, ""VieNameHTC"" text, ""TSTWarrantyPrice"" numeric(18,2) NOT NULL DEFAULT 0,
            ""TypeCode"" text, ""TypeName"" text, ""GroupCode"" text, ""GroupName"" text, ""UpdateDateTime"" timestamp, ""UpdateBy"" text,
            ""MinOrderQuantity"" numeric(18,2) NOT NULL DEFAULT 0, ""Remark"" text, ""EngName"" text, ""TSTUnit"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_TSTMstParts_OrgId_TSTPartCode"" ON miniservice.""TSTMstParts"" (""OrgId"", ""TSTPartCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""TSTMstExchangeUnits"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""TSTPartCode"" text NOT NULL DEFAULT '', ""VieName"" text NOT NULL DEFAULT '', ""TSTUnit"" text NOT NULL DEFAULT '',
            ""DMSUnit"" text NOT NULL DEFAULT '', ""ExchangeRate"" numeric(18,4) NOT NULL DEFAULT 1, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_TSTMstExchangeUnits_OrgId_TSTPartCode"" ON miniservice.""TSTMstExchangeUnits"" (""OrgId"", ""TSTPartCode"")");
        // Wave 14 Postgres tables & indexes
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCustomerCare24hs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""CusID"" integer NOT NULL DEFAULT 0, ""ROID"" integer NOT NULL DEFAULT 0,
            ""CusName"" text, ""CusSex"" text, ""Address"" text, ""Tel"" text, ""Mobile"" text, ""Email"" text, ""RONO"" text,
            ""CheckInDate"" timestamp, ""ActualDeliveryDate"" timestamp, ""FinishedDate"" timestamp, ""ContName"" text, ""ContAddress"" text, ""ContEmail"" text,
            ""ContMobile"" text, ""ContTel"" text, ""PlateNo"" text, ""FrameNo"" text, ""TradeMarkCode"" text, ""ModelName"" text,
            ""ProvinceCode"" text, ""DistrictCode"" text, ""IDCardNo"" text, ""ContactDate"" timestamp, ""DanhGiaCuaKH"" text, ""YKienCuaKH"" text,
            ""LoaiDichVu"" text, ""Status"" text NOT NULL DEFAULT 'PEND', ""StatusText"" text, ""YourCarProblem24"" text, ""YourSatisfyQSv24"" text,
            ""FyourCSSH24"" text, ""YourRIWN24"" text, ""WFBasicNeeds24"" text, ""C24Note"" text, ""YourHopeOfOur24"" text,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerCustomerCare24hs_OrgId_DealerCode_Status"" ON miniservice.""SerCustomerCare24hs"" (""OrgId"", ""DealerCode"", ""Status"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCustomerCare72hs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""CusID"" integer NOT NULL DEFAULT 0, ""ROID"" integer NOT NULL DEFAULT 0,
            ""CusName"" text, ""CusSex"" text, ""Sex"" text, ""Address"" text, ""Tel"" text, ""Mobile"" text, ""Email"" text, ""RONo"" text,
            ""CheckInDate"" timestamp, ""ActualDeliveryDate"" timestamp, ""FinishedDate"" timestamp, ""ContName"" text, ""ContAddress"" text, ""ContEmail"" text,
            ""ContMobile"" text, ""ContTel"" text, ""PlateNo"" text, ""FrameNo"" text, ""TradeMarkCode"" text, ""ModelName"" text,
            ""ProvinceCode"" text, ""DistrictCode"" text, ""IDCardNo"" text, ""ContactDate"" timestamp, ""DanhGiaCuaKH"" text, ""YKienCuaKH"" text,
            ""LoaiDichVu"" text, ""Status"" text NOT NULL DEFAULT 'PEND', ""StatusText"" text,
            ""YourCarProblem"" text, ""YourSatisfyQSv"" text, ""FyourCSSH"" text, ""YourRIWN"" text, ""WFBasicNeeds"" text, ""YourHopeOfOur"" text,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerCustomerCare72hs_OrgId_DealerCode_Status"" ON miniservice.""SerCustomerCare72hs"" (""OrgId"", ""DealerCode"", ""Status"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCustomerCareBths"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""CusName"" text, ""DateBth"" timestamp, ""Tel"" text, ""Mobile"" text, ""Email"" text,
            ""PlateNo"" text, ""FrameNo"" text, ""TradeMarkCode"" text, ""ModelName"" text, ""Status"" text NOT NULL DEFAULT '0', ""StatusText"" text,
            ""ContactDate"" timestamp, ""Remark"" text, ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerCustomerCareBths_OrgId_DealerCode_Status"" ON miniservice.""SerCustomerCareBths"" (""OrgId"", ""DealerCode"", ""Status"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerCustomerCareMaces"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""MaceType"" text, ""MaceTypeText"" text, ""Km"" integer NOT NULL DEFAULT 0,
            ""MaceRecomentDate"" timestamp, ""ApointDate"" timestamp, ""Remark"" text, ""CarID"" integer, ""CusID"" integer, ""ROID"" integer, ""CusCareID"" integer,
            ""CusName"" text, ""CusSex"" text, ""Sex"" text, ""Address"" text, ""Tel"" text, ""Mobile"" text, ""Email"" text,
            ""ContName"" text, ""ContAddress"" text, ""ContTel"" text, ""ContMobile"" text, ""ContEmail"" text, ""RONo"" text,
            ""CheckInDate"" timestamp, ""ActualDeliveryDate"" timestamp, ""PlateNo"" text, ""FrameNo"" text, ""TradeMarkCode"" text, ""ModelName"" text,
            ""ContactDate"" timestamp, ""Status"" text NOT NULL DEFAULT '0', ""StatusText"" text, ""C72Note"" text, ""YourCarProblem"" text,
            ""YourSatisfyQSv"" text, ""FyourCSSH"" text, ""YourRIWN"" text, ""WFBasicNeeds"" text,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerCustomerCareMaces_OrgId_DealerCode_Status"" ON miniservice.""SerCustomerCareMaces"" (""OrgId"", ""DealerCode"", ""Status"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstFilePathVideos"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""FilePathVideoCode"" text NOT NULL DEFAULT '', ""FilePathVideoName"" text NOT NULL DEFAULT '', ""Remark"" text, ""FlagActive"" text NOT NULL DEFAULT '1',
            ""FilePathVideo"" text, ""FilePathAvatar"" text, ""FileFullPathAvatar"" text, ""IdxView"" integer NOT NULL DEFAULT 0, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstFilePathVideos_OrgId_FilePathVideoCode"" ON miniservice.""SerMstFilePathVideos"" (""OrgId"", ""FilePathVideoCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstModelAudImages"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ReceptionFAudType"" text NOT NULL DEFAULT '', ""ModelCode"" text NOT NULL DEFAULT '', ""FilePath"" text, ""Remark"" text,
            ""FlagActive"" text NOT NULL DEFAULT '1', ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstModelAudImages_OrgId_ReceptionFAudType_ModelCode"" ON miniservice.""SerMstModelAudImages"" (""OrgId"", ""ReceptionFAudType"", ""ModelCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerReceptionFs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ReceptionFNo"" text NOT NULL DEFAULT '', ""CreatedDateTime"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""Remark"" text,
            ""ReceptionFStatus"" text NOT NULL DEFAULT 'P', ""ReceptionFStatusName"" text, ""CusID"" integer NOT NULL DEFAULT 0, ""CarID"" integer NOT NULL DEFAULT 0,
            ""Km"" integer NOT NULL DEFAULT 0, ""FuelLevel"" text, ""CusRequest"" text, ""DealerCode"" text NOT NULL DEFAULT '',
            ""DeliveryDateTime"" timestamp, ""DeliveryBy"" text, ""AppStatus"" text, ""BackRepairStatus"" text, ""WarrantlyStatus"" text, ""InsuaranceStatus"" text,
            ""BodyPaintFilePath"" text, ""AppId"" integer, ""CardNo"" text, ""MemberNo"" text, ""CardType"" text, ""RemarkErrOrther"" text, ""LevelOfInspection"" text,
            ""PlateNo"" text, ""TradeMarkCode"" text, ""TradeMarkName"" text, ""ModelID"" text, ""ModelName"" text, ""ColorCode"" text,
            ""Frameno"" text, ""EngineNo"" text, ""ProductYear"" text, ""OwnerName"" text, ""CusName"" text, ""CusAddress"" text, ""CusTel"" text, ""CusMobile"" text,
            ""RONo"" text, ""md_DistrictCode"" text, ""md_DistrictName"" text, ""mp_ProvinceCode"" text, ""mp_ProvinceName"" text, ""mstd_DealerCode"" text, ""mstd_DealerName"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerReceptionFs_OrgId_DealerCode_ReceptionFNo"" ON miniservice.""SerReceptionFs"" (""OrgId"", ""DealerCode"", ""ReceptionFNo"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerReceptionFDtls"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ReceptionFId"" integer NOT NULL DEFAULT 0, ""ReceptionFNo"" text NOT NULL DEFAULT '', ""ReceptionFAudCode"" text NOT NULL DEFAULT '',
            ""ReceptionFAudType"" text, ""Remark"" text, ""ReceptionFStatusDtl"" text, ""ReceptionAudStatus"" text, ""DeliveryAudStatus"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerReceptionFAttachFiles"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ReceptionFId"" integer NOT NULL DEFAULT 0, ""FileIndex"" integer NOT NULL DEFAULT 0, ""ReceptionFNo"" text NOT NULL DEFAULT '',
            ""ReceptionFilePath"" text, ""ReceptionFileName"" text, ""ReceptionFileType"" text, ""Remark"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerPartOOs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""PartID"" integer NOT NULL DEFAULT 0, ""PartCode"" text NOT NULL DEFAULT '', ""VieName"" text,
            ""SoLuongNo"" numeric(18,2) NOT NULL DEFAULT 0, ""SoLuongTra"" numeric(18,2) NOT NULL DEFAULT 0, ""CVDV"" text, ""OOPlateNo"" text NOT NULL DEFAULT '',
            ""LoaiXe"" text, ""NgayDatHang"" timestamp, ""NgayVeDuKien"" timestamp, ""NgayHenTra"" timestamp, ""GhiChu"" text,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerPartOOs_OrgId_DealerCode_OOPlateNo_PartCode"" ON miniservice.""SerPartOOs"" (""OrgId"", ""DealerCode"", ""OOPlateNo"", ""PartCode"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerMstPartSPs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""PartID"" integer NOT NULL DEFAULT 0, ""PartCode"" text NOT NULL DEFAULT '', ""VieName"" text,
            ""InStockQuantity"" numeric(18,2) NOT NULL DEFAULT 0, ""MinQuantity"" numeric(18,2) NOT NULL DEFAULT 0, ""KLuanChuyen"" integer NOT NULL DEFAULT 0,
            ""MaxStockInDate"" timestamp, ""MaxStockOutDate"" timestamp, ""SSPDQuantityShare"" numeric(18,2) NOT NULL DEFAULT 0, ""QuantityShare"" numeric(18,2) NOT NULL DEFAULT 0,
            ""Unit"" text, ""Remark"" text, ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerMstPartSPs_OrgId_DealerCode_PartID"" ON miniservice.""SerMstPartSPs"" (""OrgId"", ""DealerCode"", ""PartID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SPSharePartDetails"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""SharePartID"" integer NOT NULL DEFAULT 0, ""PartID"" integer NOT NULL DEFAULT 0, ""PartCode"" text NOT NULL DEFAULT '', ""VieName"" text,
            ""Unit"" text, ""QuantityShare"" numeric(18,2) NOT NULL DEFAULT 0, ""DealerCode"" text NOT NULL DEFAULT '', ""DealerName"" text, ""Remark"" text,
            ""SOPrice"" numeric(18,2) NOT NULL DEFAULT 0, ""InStockQuantity"" numeric(18,2) NOT NULL DEFAULT 0, ""MinQuantity"" numeric(18,2) NOT NULL DEFAULT 0,
            ""CreatedDate"" timestamp NOT NULL DEFAULT now(), ""CreatedBy"" text, ""LogLUDateTime"" timestamp, ""LogLUBy"" text)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SPSharePartDetails_OrgId_DealerCode_PartID"" ON miniservice.""SPSharePartDetails"" (""OrgId"", ""DealerCode"", ""PartID"")");
        // Wave 15 Postgres tables & indexes
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerROHistories"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""ROID"" integer NOT NULL DEFAULT 0, ""RONo"" text NOT NULL DEFAULT '',
            ""Status"" text NOT NULL DEFAULT '', ""HistoryDate"" timestamp NOT NULL DEFAULT now(), ""Note"" text,
            ""CreatedBy"" text, ""CreatedDate"" timestamp NOT NULL DEFAULT now())");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerROHistories_OrgId_DealerCode_ROID_Status"" ON miniservice.""SerROHistories"" (""OrgId"", ""DealerCode"", ""ROID"", ""Status"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""SerInvStockOutOrderStockOuts"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""DealerCode"" text NOT NULL DEFAULT '', ""ROID"" integer NOT NULL DEFAULT 0, ""StockOutOrderID"" integer NOT NULL DEFAULT 0,
            ""StockOutOrderNo"" text NOT NULL DEFAULT '', ""StockOutID"" integer NOT NULL DEFAULT 0, ""StockOutNo"" text NOT NULL DEFAULT '',
            ""CreatedBy"" text, ""CreatedDate"" timestamp NOT NULL DEFAULT now())");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_SerInvStockOutOrderStockOuts_OrgId_DealerCode_ROID"" ON miniservice.""SerInvStockOutOrderStockOuts"" (""OrgId"", ""DealerCode"", ""ROID"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstProductLookups"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ProductCodeUser"" text NOT NULL DEFAULT '', ""ProductName"" text NOT NULL DEFAULT '', ""UnitCode"" text, ""UnitName"" text,
            ""QtyOrderMin"" numeric(18,2) NOT NULL DEFAULT 0, ""VATRate"" numeric(18,2) NOT NULL DEFAULT 0, ""Remark"" text,
            ""ProductCodeUserOld"" text, ""ProductCodeUserNew"" text, ""CarType"" text)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstProductLookups_OrgId_ProductCodeUser"" ON miniservice.""MstProductLookups"" (""OrgId"", ""ProductCodeUser"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstProductLookupPrices"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ProductCodeUser"" text NOT NULL DEFAULT '', ""OrderType"" text NOT NULL DEFAULT '', ""OrderTypeName"" text, ""ChannelCode"" text,
            ""PriceBeforeVAT"" numeric(18,2) NOT NULL DEFAULT 0)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_MstProductLookupPrices_OrgId_ProductCodeUser_OrderType"" ON miniservice.""MstProductLookupPrices"" (""OrgId"", ""ProductCodeUser"", ""OrderType"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""MstProductLookupInvs"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ProductCodeUser"" text NOT NULL DEFAULT '', ""QtyDA"" numeric(18,2) NOT NULL DEFAULT 0, ""QtyCM"" numeric(18,2) NOT NULL DEFAULT 0, ""QtyHM"" numeric(18,2) NOT NULL DEFAULT 0)");
        sql.Add(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstProductLookupInvs_OrgId_ProductCodeUser"" ON miniservice.""MstProductLookupInvs"" (""OrgId"", ""ProductCodeUser"")");
        sql.Add(@"CREATE TABLE IF NOT EXISTS miniservice.""ShpShippingNoteDtls"" (""Id"" serial PRIMARY KEY, ""OrgId"" uuid NOT NULL DEFAULT '" + def + @"',
            ""ProductCodeUser"" text NOT NULL DEFAULT '', ""ProductName"" text NOT NULL DEFAULT '', ""UnitCode"" text, ""UnitName"" text,
            ""VATRate"" numeric(18,2) NOT NULL DEFAULT 0, ""ShpNoteNo"" text NOT NULL DEFAULT '', ""PackageCode"" text, ""ProductCode"" text,
            ""OrderDLNoSys"" text, ""OrderDLNo"" text, ""Quantity"" numeric(18,2) NOT NULL DEFAULT 0, ""IF_InvOutNo"" text, ""VATRateCode"" text,
            ""ActualReceiptDTimeUTC"" timestamp, ""UPAfterDC"" numeric(18,2) NOT NULL DEFAULT 0, ""TPAfterDC"" numeric(18,2) NOT NULL DEFAULT 0,
            ""ValVAT"" numeric(18,2) NOT NULL DEFAULT 0, ""TPAfterVAT"" numeric(18,2) NOT NULL DEFAULT 0, ""ApprDTimeUTC"" timestamp,
            ""DealerCode"" text NOT NULL DEFAULT '', ""DealerName"" text, ""PartID"" integer, ""BalanceLocationCode"" text, ""BalanceLocationID"" integer)");
        sql.Add(@"CREATE INDEX IF NOT EXISTS ""IX_ShpShippingNoteDtls_OrgId_DealerCode_ShpNoteNo_ProductCodeUser"" ON miniservice.""ShpShippingNoteDtls"" (""OrgId"", ""DealerCode"", ""ShpNoteNo"", ""ProductCodeUser"")");

        // Cột bổ sung Postgres (Customers / Cars / ROs / Lines)
        var pgAlters = new (string tbl, string col, string typ)[]
        {
            ("Customers","Address","text"),("Customers","TaxCode","text"),("Customers","DealerCode","text"),
            ("Customers","Sex","text"),("Customers","Tel","text"),("Customers","Mobile","text"),("Customers","Fax","text"),
            ("Customers","Website","text"),("Customers","Bank","text"),("Customers","BankAccountNo","text"),
            ("Customers","IsContact","text DEFAULT '0'"),("Customers","Note","text"),
            ("Customers","ContName","text"),("Customers","ContSex","text"),("Customers","ContAddress","text"),
            ("Customers","ContTel","text"),("Customers","ContMobile","text"),("Customers","ContFax","text"),("Customers","ContEmail","text"),
            ("Customers","CusTypeID","text"),("Customers","CusTypeName","text"),("Customers","OrgTypeID","text"),("Customers","CusPersonType","text"),
            ("Customers","IsActive","text NOT NULL DEFAULT '1'"),("Customers","DOB","timestamp"),("Customers","SalesCusID","text"),
            ("Customers","ProvinceCode","text"),("Customers","ProvinceName","text"),("Customers","DistrictCode","text"),("Customers","DistrictName","text"),
            ("Customers","IDCardNo","text"),("Customers","IsNormal","text DEFAULT '0'"),
            ("Customers","CreatedDate","timestamp NOT NULL DEFAULT now()"),("Customers","CreatedBy","text"),
            ("Customers","LogLUDateTime","timestamp"),("Customers","LogLUBy","text"),
            ("Cars","EngineNo","text"),("Cars","Color","text"),("Cars","CurrentKm","integer NOT NULL DEFAULT 0"),
            ("Cars","DealerCode","text"),("Cars","Note","text"),("Cars","ModelID","text"),("Cars","ModelCode","text"),
            ("Cars","TradeMarkCode","text"),("Cars","TradeMarkName","text"),
            ("Cars","WarrantyRegistrationDate","timestamp"),("Cars","WarrantyExpiresDate","timestamp"),
            ("Cars","CusConfirmedWarrantyDate","timestamp"),("Cars","WarrantyKM","integer"),("Cars","DateBuyCar","timestamp"),
            ("Cars","SalesCarID","text"),("Cars","InsNo","text"),("Cars","InsName","text"),("Cars","InsAddress","text"),
            ("Cars","InsPhone","text"),("Cars","InsTaxCode","text"),("Cars","InsStartDate","timestamp"),
            ("Cars","InsFinishedDate","timestamp"),("Cars","InsContractNo","text"),
            ("Cars","IsActive","text NOT NULL DEFAULT '1'"),("Cars","MemberCarID","text"),
            ("Cars","BatteryNo","text"),("Cars","SerialNo","text"),("Cars","CurrentServiceDate","timestamp"),
            ("Cars","PlateColorCode","text"),("Cars","FlagPlateNo","text NOT NULL DEFAULT '1'"),
            ("Cars","CreatedDate","timestamp NOT NULL DEFAULT now()"),("Cars","CreatedBy","text"),
            ("Cars","LogLUDateTime","timestamp"),("Cars","LogLUBy","text"),
            ("ROs","EInvoiceCode","text"),("ROs","EInvoiceStatus","text"),("ROs","EInvoiceError","text"),("ROs","EInvoiceAt","timestamp"),
            ("ROs","CustomerRequest","text"),("ROs","ServiceAdvisor","text"),("ROs","ExpectedDelivery","timestamp"),
            ("ROs","InsuranceClaimCode","text"),("ROs","InsuranceClaimStatus","text"),("ROs","LoyaltyInfo","text"),
            ("ROs","DealerCode","text"),("ROs","FlagPause","text NOT NULL DEFAULT '0'"),("ROs","Remark","text"),("ROs","SRPDDHRemark","text"),
            ("ROs","QA","text"),("ROs","Operator","text"),("ROs","QuanDoc","text"),
            ("ROs","CusName","text"),("ROs","CusAddress","text"),("ROs","CusTel","text"),("ROs","CusMobile","text"),
            ("ROs","CusTaxCode","text"),("ROs","CusTypeID","text"),("ROs","IDCardNo","text"),
            ("ROs","PlateNo","text"),("ROs","FrameNo","text"),("ROs","EngineNo","text"),("ROs","ColorCode","text"),
            ("ROs","TradeMarkCode","text"),("ROs","TradeMarkName","text"),("ROs","ModelID","text"),("ROs","ModelCode","text"),
            ("ROs","ModelName","text"),("ROs","BatteryNo","text"),("ROs","SerialNo","text"),
            ("ROs","ScheduleDate","timestamp"),("ROs","StartDate","timestamp"),("ROs","FinishedDate","timestamp"),("ROs","CheckEndDate","timestamp"),
            ("ROs","PlanedDuration","numeric(18,2)"),("ROs","TotalActHours","numeric(18,2)"),
            ("ROs","CusWaiting","text NOT NULL DEFAULT '0'"),("ROs","CarWashRequested","text NOT NULL DEFAULT '0'"),
            ("ROs","UseSHPart","text NOT NULL DEFAULT '0'"),("ROs","PayByCard","text NOT NULL DEFAULT '0'"),
            ("ROs","IsReRepair","text NOT NULL DEFAULT '0'"),("ROs","IsCusPaymentAll","text NOT NULL DEFAULT '0'"),
            ("ROs","FlagOnlyPoint","text NOT NULL DEFAULT '0'"),("ROs","FlagBackLSC","text NOT NULL DEFAULT '0'"),
            ("ROs","ReminderMaintanceDate","timestamp"),("ROs","ReminderMaintanceKm","integer"),("ROs","WorkDoneSoon","text"),
            ("ROs","ROType","text"),("ROs","TermsOfRepair","text"),("ROs","LevelOfInspection","text"),
            ("ROs","InsNo","text"),("ROs","InsName","text"),("ROs","InsAddress","text"),("ROs","InsPhone","text"),("ROs","InsTaxCode","text"),
            ("ROs","InsuranceMienThuong","numeric(18,2) NOT NULL DEFAULT 0"),("ROs","InsuranceCheTai","numeric(18,2) NOT NULL DEFAULT 0"),
            ("ROs","InsuranceDeductible","numeric(18,2) NOT NULL DEFAULT 0"),
            ("ROs","InvoiceBy","text"),("ROs","AdvisoryCode","text"),("ROs","AdvisoryPhone","text"),
            ("ROs","StockOutOrderID","text"),("ROs","ROWID","text"),("ROs","AppId","text"),("ROs","ReceptionFNo","text"),("ROs","DlrPDIReqNo","text"),
            ("ROs","WarrantyRegistrationDate","timestamp"),("ROs","WarrantyExpiresDate","timestamp"),("ROs","WarrantyKM","integer"),
            ("ROs","ModifyDate","timestamp"),("ROs","ModifyBy","text"),("ROs","ROCreateBy","text"),("ROs","ROCreateDate","timestamp"),
            ("ROs","PaidCreatedDate","timestamp"),("ROs","RejectDate","timestamp"),("ROs","RejectNote","text"),
            ("ROs","AmountFromMC","numeric(18,2) NOT NULL DEFAULT 0"),("ROs","AmountDiscountOther","numeric(18,2) NOT NULL DEFAULT 0"),
            ("ROs","CardNo","text"),("ROs","MemberNo","text"),("ROs","CardNoInv","text"),("ROs","CardTypeInv","text"),("ROs","CardTypeExpectInv","text"),
            ("ROs","PointTotal","numeric(18,2) NOT NULL DEFAULT 0"),("ROs","PointEndInv","numeric(18,2) NOT NULL DEFAULT 0"),
            ("ROs","AmountEndInv","numeric(18,2) NOT NULL DEFAULT 0"),("ROs","PointRankTotalInv","numeric(18,2) NOT NULL DEFAULT 0"),
            ("ROs","PointConsumptionPrm","numeric(18,2) NOT NULL DEFAULT 0"),("ROs","PointVoucher","numeric(18,2) NOT NULL DEFAULT 0"),
            ("Lines","PartId","integer"),("Lines","ItemCode","text"),("Lines","EngName","text"),("Lines","Unit","text"),("Lines","SerId","text"),
            ("Lines","StdManHour","numeric(18,2) NOT NULL DEFAULT 1"),("Lines","ActManHour","numeric(18,2) NOT NULL DEFAULT 1"),
            ("Lines","Factor","numeric(18,4) NOT NULL DEFAULT 1"),("Lines","VAT","numeric(18,2) NOT NULL DEFAULT 0"),
            ("Lines","Need","numeric(18,2) NOT NULL DEFAULT 1"),("Lines","Note","text"),("Lines","Remark","text"),("Lines","ROType","text"),
            ("Lines","ExpenseType","text NOT NULL DEFAULT 'ROREPAIR'"),("Lines","WarrantyStatus","text"),
            ("Lines","InsurancePrice","numeric(18,2) NOT NULL DEFAULT 0"),("Lines","CamMarketingNo","text"),("Lines","CamId","text"),
            ("Lines","PartPriceId","text"),("Lines","SIPPPrice","numeric(18,2) NOT NULL DEFAULT 0"),
            ("Lines","InventoryQuantity","numeric(18,2) NOT NULL DEFAULT 0"),
            ("Lines","EngineerId","text"),("Lines","EngineerName","text"),("Lines","GroupRId","text"),("Lines","GroupRName","text"),
            ("Lines","Status","text NOT NULL DEFAULT '0'"),("Lines","FlagAccrual","text NOT NULL DEFAULT '0'"),
            ("Lines","FlagInTST","text NOT NULL DEFAULT '0'"),("Lines","FlagAccessory","text NOT NULL DEFAULT '0'"),
            ("Lines","FlagPTC","text NOT NULL DEFAULT '0'"),("Lines","FlagWarranty","text NOT NULL DEFAULT '0'"),
            ("Lines","TypeName","text"),("Lines","NguyenNhan","text"),("Lines","Result","text"),
            ("Parts","DealerCode","text"),("Parts","PartGroupID","text"),("Parts","PartGroupName","text"),("Parts","GroupName","text"),
            ("Parts","PartTypeID","text"),("Parts","PartTypeName","text"),("Parts","TypeName","text"),
            ("Parts","EngName","text"),("Parts","Note","text"),("Parts","Location","text"),
            ("Parts","VAT","numeric(18,2) NOT NULL DEFAULT 10"),("Parts","Quantity","numeric(18,2) NOT NULL DEFAULT 0"),
            ("Parts","MinQuantity","numeric(18,2) NOT NULL DEFAULT 5"),("Parts","Cost","numeric(18,2) NOT NULL DEFAULT 0"),
            ("Parts","Model","text"),("Parts","IsActive","text NOT NULL DEFAULT '1'"),("Parts","FreqUsed","text NOT NULL DEFAULT '0'"),
            ("Parts","CusDebt","text"),("Parts","FlagInTST","text NOT NULL DEFAULT '0'"),("Parts","Factor","numeric(18,4) NOT NULL DEFAULT 1"),
            ("Parts","InStockQuantity","numeric(18,2) NOT NULL DEFAULT 0"),("Parts","InShipmentQuantity","numeric(18,2) NOT NULL DEFAULT 0"),
            ("Parts","CouldUseQuantity","numeric(18,2) NOT NULL DEFAULT 0"),("Parts","InventoryQuantity","numeric(18,2) NOT NULL DEFAULT 0"),
            ("Parts","BalanceLocationId","text"),("Parts","BalanceLocationCode","text"),
            ("Parts","LocationId","text"),("Parts","LocationCode","text"),
            ("Parts","PartPriceID","text"),("Parts","PriceEffect","numeric(18,2) NOT NULL DEFAULT 0"),("Parts","PriceEffectTmp","numeric(18,2) NOT NULL DEFAULT 0"),
            ("Parts","TSTPartCode","text"),("Parts","TSTPrice","numeric(18,2) NOT NULL DEFAULT 0"),("Parts","TSTPriceBefore","numeric(18,2) NOT NULL DEFAULT 0"),
            ("Parts","CreatedDate","timestamp NOT NULL DEFAULT now()"),("Parts","CreatedBy","text"),
            ("Parts","LogLUDateTime","timestamp"),("Parts","LogLUBy","text"),
            ("SerStockOutOrders","QuoteId","integer"),("SerStockOutOrders","QuoteNo","text"),
            ("SerStockOutOrders","StockOutType","text NOT NULL DEFAULT '1'"),
            ("SerStockOutOrders","CusId","integer"),("SerStockOutOrders","CusName","text"),
            ("SerCusDebits","SupplierIDCode","text"),
            ("SerMstSuppliers","Fax","text"),("SerMstSuppliers","ContactName","text"),("SerMstSuppliers","ContactPhone","text"),
            ("SerMstSuppliers","LogLUDateTime","timestamp"),("SerMstSuppliers","LogLUBy","text"),
            ("SerMstServices","TypeID","text"),("SerMstServices","DealerCode","text"),("SerMstServices","SerTypeID","text"),
            ("SerMstServices","Cost","numeric(18,2) NOT NULL DEFAULT 0"),("SerMstServices","Model","text"),("SerMstServices","Note","text"),
            ("SerMstServices","IsActive","text NOT NULL DEFAULT '1'"),("SerMstServices","Factor","numeric(18,4) NOT NULL DEFAULT 1"),
            ("SerMstServices","ROType","text DEFAULT 'SCC'"),("SerMstServices","CreatedDate","timestamp NOT NULL DEFAULT now()"),
            ("SerMstServices","CreatedDTime","timestamp"),("SerMstServices","CreatedBy","text"),
            ("SerMstServices","LogLUDateTime","timestamp"),("SerMstServices","LogLUBy","text"),
            // Wave 10 mở rộng cột chuẩn 1:1
            ("SerCavities","NewCavityType","text"),("SerCavities","Status","text DEFAULT '1'"),
            ("SerCavities","StartUseDate","timestamp"),("SerCavities","FinishUseDate","timestamp"),
            ("SerCavities","CreatedDate","timestamp NOT NULL DEFAULT now()"),("SerCavities","CreatedBy","text"),
            ("SerCavities","LogLUDateTime","timestamp"),("SerCavities","LogLUBy","text"),
            ("SerMstPartGroups","ParentID","integer"),("SerMstPartGroups","FamilyID","text"),("SerMstPartGroups","OrderID","integer"),
            ("SerMstPartGroups","LogLUDateTime","timestamp"),("SerMstPartGroups","LogLUBy","text"),
            ("SerMstPartTypes","LogLUDateTime","timestamp"),("SerMstPartTypes","LogLUBy","text"),("SerMstPartTypes","TypeCodeTST","text"),
            ("SerMstROComplaintDiagnosticErrors","ErrorDesc","text"),("SerMstROComplaintDiagnosticErrors","Remark","text"),
            ("SerMstROComplaintDiagnosticErrors","CreatedDate","timestamp NOT NULL DEFAULT now()"),("SerMstROComplaintDiagnosticErrors","CreatedBy","text"),
            ("SerMstROComplaintDiagnosticErrors","LogLUDateTime","timestamp"),("SerMstROComplaintDiagnosticErrors","LogLUBy","text"),
            // Wave 11 mở rộng cột chuẩn 1:1
            ("SerMstROWarrantyTypes","ROWPhotoType","text"),("SerMstROWarrantyTypes","LogLUDateTime","timestamp"),("SerMstROWarrantyTypes","LogLUBy","text"),
            // Wave 14 AUDIT_FIX
            ("SerCustomerCare72hs","YourCarProblem","text"),("SerCustomerCare72hs","YourSatisfyQSv","text"),
            ("SerCustomerCare72hs","FyourCSSH","text"),("SerCustomerCare72hs","YourRIWN","text"),
            ("SerCustomerCare72hs","WFBasicNeeds","text"),("SerCustomerCare72hs","YourHopeOfOur","text"),
            ("SerCustomerCareBths","FrameNo","text"),
            ("SerPayments","CancelledAt","timestamp"),("SerPayments","CancelledBy","text")
        };
        foreach (var (tbl, col, typ) in pgAlters)
            sql.Add($"ALTER TABLE miniservice.\"{tbl}\" ADD COLUMN IF NOT EXISTS \"{col}\" {typ}");

        foreach (var s in sql)
        {
            try { await db.Database.ExecuteSqlRawAsync(s); }
            catch (Exception ex) { Serilog.Log.Debug(ex, "Seeder: bỏ qua câu lệnh ALTER/DDL tương thích đã tồn tại."); }
        }
    }
}
