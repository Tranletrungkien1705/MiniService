using System.Text.Json.Serialization;

namespace MiniService.Models;

/// <summary>
/// Danh mục Kho phụ tùng — port 1:1 Ser_Inv_Stock (16 cột nghiệp vụ).
/// Nguồn canonical: SerInvStockController.cs &amp; Ser_Inv_Stock.cs.
/// </summary>
public class SerInvStock : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string StockNo { get; set; } = "";               // StockNo — Mã kho
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string StockName { get; set; } = "";             // StockName — Tên kho
    public string? Contact { get; set; }                    // Contact — Người liên hệ
    public string Address { get; set; } = "";               // Address — Địa chỉ kho
    public string? Email { get; set; }                      // Email — Thư điện tử
    public string? Telephone { get; set; }                  // Telephone — Điện thoại cố định
    public string? Fax { get; set; }                        // Fax — Số Fax
    public string? Mobi { get; set; }                       // Mobi — Điện thoại di động
    public string? Manager { get; set; }                    // Manager — Người quản lý kho
    public string? Description { get; set; }                // Description — Mô tả
    public string IsActive { get; set; } = "1";             // IsActive — Hoạt động ("1"/"0")
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Bảng giá phụ tùng theo ngày hiệu lực — port 1:1 Ser_Inv_PartPrice (13 cột nghiệp vụ).
/// Nguồn canonical: SerInvPartPriceController.cs &amp; Ser_Inv_PartPrice.cs.
/// </summary>
public class SerInvPartPrice : IOrgOwned
{
    public int Id { get; set; }                             // PartPriceID — ID bảng giá phụ tùng
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public int PartID { get; set; }                         // PartID — FK phụ tùng
    public string PartCode { get; set; } = "";              // PartCode — Mã phụ tùng
    public string? VieName { get; set; }                    // VieName — Tên tiếng Việt
    public string? EngName { get; set; }                    // EngName — Tên tiếng Anh
    public decimal Price { get; set; }                      // Price — Giá bán niêm yết
    public DateTime DateEffect { get; set; } = DateTime.Today; // DateEffect — Ngày hiệu lực
    public string? Remark { get; set; }                     // Remark — Ghi chú
    public string FlagInTST { get; set; } = "0";            // FlagInTST — Cờ phụ tùng TST ("1"/"0")
    public string? FlagApplied { get; set; }                // "0" chờ tới ngày áp vào giá bán, "1" đã áp, null: dòng cũ, không áp
    public string IsActive { get; set; } = "1";             // IsActive — Trạng thái ("1"/"0")
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Lệnh yêu cầu xuất kho phụ tùng — port 1:1 Ser_Inv_StockOutOrder (22 cột nghiệp vụ).
/// Nguồn canonical: SerInvStockOutOrderController.cs &amp; Ser_Inv_StockOutOrder.cs.
/// </summary>
public class SerInvStockOutOrder : IOrgOwned
{
    public int Id { get; set; }                             // StockOutOrderID — ID lệnh xuất kho
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string StockOutOrderNo { get; set; } = "";       // StockOutOrderNo — Số lệnh xuất kho
    public DateTime StockOutOrderTime { get; set; } = DateTime.Now; // StockOutOrderTime — Thời gian yêu cầu xuất
    public DateTime? RequestDeliveryTime { get; set; }      // RequestDeliveryTime — Thời gian yêu cầu giao
    public int? Priority { get; set; }                      // Priority — Độ ưu tiên
    public string? Description { get; set; }                // Description — Diễn giải
    public int BackOrderIndex { get; set; }                 // BackOrderIndex — Chỉ số xuất bổ sung
    public string Status { get; set; } = "1";               // Status — "1": Mới tạo, "2": Đang xuất, "3": Hoàn tất, "5": Đã hủy
    public string? UserCode { get; set; }                   // UserCode — Người lập lệnh
    public int? CusID { get; set; }                         // CusID — ID khách hàng
    public string? CusName { get; set; }                    // CusName — Tên khách hàng
    public int? ROID { get; set; }                          // ROID — ID lệnh sửa chữa
    public string? RONo { get; set; }                       // RONo — Số lệnh sửa chữa
    public string StockOutType { get; set; } = "1";         // StockOutType — "1": Dịch vụ (RO), "2": Thường (Báo giá)
    public int? QuoteID { get; set; }                       // QuoteID — ID báo giá phụ tùng
    public int? StockOutID { get; set; }                    // StockOutID — ID phiếu xuất kho liên kết
    public string? StockNo { get; set; }                    // StockNo — Mã kho xuất
    public string? StockName { get; set; }                  // StockName — Tên kho xuất
    public string? PlateNo { get; set; }                    // PlateNo — Biển số xe
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối

    public List<SerInvStockOutOrderDetail> Details { get; set; } = [];
}

/// <summary>
/// Chi tiết Lệnh yêu cầu xuất kho — port 1:1 Ser_Inv_StockOutOrderDetail (17 cột nghiệp vụ).
/// </summary>
public class SerInvStockOutOrderDetail : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int StockOutOrderID { get; set; }                // StockOutOrderID — FK lệnh xuất kho
    public string StockOutOrderNo { get; set; } = "";       // StockOutOrderNo — Số lệnh xuất kho
    public int PartID { get; set; }                         // PartID — ID phụ tùng
    public string PartCode { get; set; } = "";              // PartCode — Mã phụ tùng
    public string? VieName { get; set; }                    // VieName — Tên phụ tùng
    public string? Unit { get; set; }                       // Unit — Đơn vị tính
    public decimal OrderQuantity { get; set; }              // OrderQuantity — Số lượng yêu cầu
    public decimal Quantity { get; set; }                   // Quantity — Số lượng xuất
    public decimal SOOQuantity { get; set; }                // SOOQuantity — Số lượng cần xuất
    public decimal SOQuantity { get; set; }                 // SOQuantity — Số lượng đã xuất
    public decimal Price { get; set; }                      // Price — Đơn giá
    public decimal VAT { get; set; }                        // VAT — Thuế suất VAT (%)
    public decimal MSTPrice { get; set; }                   // MSTPrice — Đơn giá chuẩn
    public decimal MSTVAT { get; set; }                     // MSTVAT — VAT chuẩn
    public string? PartPriceID { get; set; }                // PartPriceID — ID bảng giá
    public string FlagInTST { get; set; } = "0";            // FlagInTST — Cờ phụ tùng TST
    public decimal InstockQuantity { get; set; }            // InstockQuantity — Tồn kho tại thời điểm lập
    public int? BalanceLocationID { get; set; }             // BalanceLocationID — ID vị trí tồn
    public int? InStockLocationID { get; set; }             // InStockLocationID — ID vị trí chuyển tới
    public string? Description { get; set; }                // Description — Mô tả

    [JsonIgnore]
    public SerInvStockOutOrder StockOutOrder { get; set; } = null!;
}

/// <summary>
/// Phiếu điều chỉnh / chuyển vị trí tồn kho — port 1:1 Ser_Inv_StockAdj (11 cột nghiệp vụ).
/// Nguồn canonical: SerInvStockAdjController.cs &amp; Ser_Inv_StockAdj.cs.
/// </summary>
public class SerInvStockAdj : IOrgOwned
{
    public int Id { get; set; }                             // StockAdjId — ID phiếu điều chuyển
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string StockAdjNo { get; set; } = "";            // StockAdjNo — Số phiếu điều chuyển
    public DateTime StockAdjDate { get; set; } = DateTime.Now; // StockAdjDate — Ngày điều chuyển
    public string Status { get; set; } = "0";               // Status — "0": Mới tạo (Create), "1": Kết thúc (Finished)
    public string? UserCreate { get; set; }                 // UserCreate — Mã người điều chuyển
    public string? UserName { get; set; }                   // UserName — Tên người điều chuyển
    public string? Remark { get; set; }                     // Remark — Ghi chú
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối

    public List<SerInvStockAdjDetail> Details { get; set; } = [];
}

/// <summary>
/// Chi tiết Phiếu điều chỉnh / chuyển vị trí tồn kho — port 1:1 Ser_Inv_StockAdjDetail (10 cột nghiệp vụ).
/// </summary>
public class SerInvStockAdjDetail : IOrgOwned
{
    public int Id { get; set; }                             // StockAdjDetailId — ID chi tiết
    public Guid OrgId { get; set; }
    public int StockAdjId { get; set; }                     // StockAdjId — FK phiếu điều chuyển
    public int PartID { get; set; }                         // PartID — ID phụ tùng
    public string PartCode { get; set; } = "";              // PartCode — Mã phụ tùng
    public string? VieName { get; set; }                    // VieName — Tên phụ tùng
    public string? Unit { get; set; }                       // Unit — Đơn vị tính
    public decimal Quantity { get; set; }                   // Quantity — Số lượng điều chuyển
    public decimal BalanceQuantity { get; set; }            // BalanceQuantity — Số lượng tồn tại vị trí nguồn
    public int? BalanceLocationID { get; set; }             // BalanceLocationID — ID vị trí nguồn
    public int InStockLocationId { get; set; }              // InStockLocationId — ID vị trí chuyển tới
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối

    [JsonIgnore]
    public SerInvStockAdj StockAdj { get; set; } = null!;
}

/// <summary>
/// Gói dịch vụ bảo dưỡng / sửa chữa — port 1:1 Ser_ServicePackage (12 cột nghiệp vụ).
/// Nguồn canonical: SerServicePackageController.cs &amp; Ser_ServicePackage.cs.
/// </summary>
public class SerServicePackage : IOrgOwned
{
    public int Id { get; set; }                             // ServicePackageID — ID gói dịch vụ
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string ServicePackageNo { get; set; } = "";      // ServicePackageNo — Mã gói dịch vụ
    public string ServicePackageName { get; set; } = "";    // ServicePackageName — Tên gói dịch vụ
    public decimal TakingTime { get; set; }                 // TakingTime — Thời gian sửa chữa dự kiến (giờ)
    public string? Description { get; set; }                // Description — Mô tả
    public string? Creator { get; set; }                    // Creator — Người lập gói
    public string IsPublicFlag { get; set; } = "0";         // IsPublicFlag — Cờ dùng chung toàn hệ thống ("1"/"0")
    public string IsUserBasePrice { get; set; } = "0";      // IsUserBasePrice — "1": Giá chung, "0": Giá theo gói
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối

    public List<SerServicePackageServiceItem> ServiceItems { get; set; } = [];
    public List<SerServicePackagePartItem> PartItems { get; set; } = [];
}

/// <summary>
/// Công việc dịch vụ trong Gói dịch vụ — port 1:1 Ser_ServicePackageServiceItems (14 cột nghiệp vụ).
/// </summary>
public class SerServicePackageServiceItem : IOrgOwned
{
    public int Id { get; set; }                             // ItemID — ID dòng công việc
    public Guid OrgId { get; set; }
    public int ServicePackageID { get; set; }               // ServicePackageID — FK gói dịch vụ
    public int SerID { get; set; }                          // SerID — ID dịch vụ
    public string SerCode { get; set; } = "";               // SerCode — Mã dịch vụ
    public string? SerName { get; set; }                    // SerName — Tên dịch vụ
    public decimal Factor { get; set; } = 1m;               // Factor — Hệ số giá
    public decimal ActManHour { get; set; } = 1m;           // ActManHour — Giờ định mức
    public decimal Price { get; set; }                      // Price — Đơn giá
    public decimal VAT { get; set; }                        // VAT — Thuế suất VAT (%)
    public decimal Amount { get; set; }                     // Amount — Thành tiền (Factor * Price)
    public string? ExpenseType { get; set; }                // ExpenseType — Đối tượng thanh toán
    public string? ROType { get; set; }                     // ROType — Loại sửa chữa (SCC/BDD/...)
    public string FlagWarranty { get; set; } = "0";         // FlagWarranty — Cờ bảo hành ("1"/"0")
    public string? Note { get; set; }                       // Note — Chú thích
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối

    [JsonIgnore]
    public SerServicePackage ServicePackage { get; set; } = null!;
}

/// <summary>
/// Phụ tùng trong Gói dịch vụ — port 1:1 Ser_ServicePackagePartItems (15 cột nghiệp vụ).
/// </summary>
public class SerServicePackagePartItem : IOrgOwned
{
    public int Id { get; set; }                             // ItemID — ID dòng phụ tùng
    public Guid OrgId { get; set; }
    public int ServicePackageID { get; set; }               // ServicePackageID — FK gói dịch vụ
    public int PartID { get; set; }                         // PartID — ID phụ tùng
    public string PartCode { get; set; } = "";              // PartCode — Mã phụ tùng
    public string? VieName { get; set; }                    // VieName — Tên phụ tùng
    public string? EngName { get; set; }                    // EngName — Tên tiếng Anh
    public string? Unit { get; set; }                       // Unit — Đơn vị tính
    public decimal Factor { get; set; } = 1m;               // Factor — Hệ số giá
    public decimal Quantity { get; set; } = 1m;             // Quantity — Số lượng
    public decimal Price { get; set; }                      // Price — Đơn giá
    public decimal VAT { get; set; }                        // VAT — Thuế suất VAT (%)
    public decimal Amount { get; set; }                     // Amount — Thành tiền (Factor * Price * Quantity)
    public string? ExpenseType { get; set; }                // ExpenseType — Đối tượng thanh toán
    public string FlagInTST { get; set; } = "0";            // FlagInTST — Cờ phụ tùng TST ("1"/"0")
    public string? Note { get; set; }                       // Note — Chú thích
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối

    [JsonIgnore]
    public SerServicePackage ServicePackage { get; set; } = null!;
}

/// <summary>
/// Hợp đồng bảo hiểm — port 1:1 Ser_InsuranceContract (14 cột nghiệp vụ).
/// Nguồn canonical: SerInsuranceContractController.cs &amp; Ser_InsuranceContract.cs.
/// </summary>
public class SerInsuranceContract : IOrgOwned
{
    public int Id { get; set; }                             // InContractID — ID hợp đồng bảo hiểm
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string InContractNo { get; set; } = "";          // InContractNo — Số hợp đồng bảo hiểm
    public string InContractCode { get; set; } = "";        // InContractCode — Mã hợp đồng bảo hiểm
    public DateTime StartDate { get; set; } = DateTime.Today; // StartDate — Ngày bắt đầu hiệu lực
    public DateTime FinishDate { get; set; } = DateTime.Today.AddYears(1); // FinishDate — Ngày hết hiệu lực
    public string TypePayment { get; set; } = "1";          // TypePayment — Phương thức thanh toán
    public string InsNo { get; set; } = "";                 // InsNo — Mã hãng bảo hiểm
    public string? InsVieName { get; set; }                 // InsVieName — Tên hãng bảo hiểm
    public decimal PaymentLimit { get; set; }               // PaymentLimit — Hạn mức thanh toán
    public string IsActive { get; set; } = "1";             // IsActive — Trạng thái ("1"/"0")
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Nhóm khách hàng / Khách đoàn — port 1:1 Ser_CustomerGroup (14 cột nghiệp vụ).
/// Nguồn canonical: SerCustomerGroupController.cs &amp; Ser_CustomerGroup.cs.
/// </summary>
public class SerCustomerGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string GroupNo { get; set; } = "";               // GroupNo — Mã nhóm khách hàng
    public string GroupName { get; set; } = "";             // GroupName — Tên nhóm khách hàng
    public string Address { get; set; } = "";               // Address — Địa chỉ
    public string? TelePhone { get; set; }                  // TelePhone — Điện thoại
    public string? Fax { get; set; }                        // Fax — Số Fax
    public string? Email { get; set; }                      // Email — Email
    public string? TaxCode { get; set; }                    // TaxCode — Mã số thuế
    public string? Description { get; set; }                // Description — Mô tả
    public string IsActive { get; set; } = "1";             // IsActive — Hoạt động ("1"/"0")
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối

    public List<SerCustomerGroupCustomer> Customers { get; set; } = [];
}

/// <summary>
/// Thành viên thuộc Nhóm khách hàng — port 1:1 Ser_CustomerGroupCustomer (9 cột nghiệp vụ).
/// </summary>
public class SerCustomerGroupCustomer : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int CustomerGroupId { get; set; }                // FK SerCustomerGroup.Id
    public string GroupNo { get; set; } = "";               // GroupNo — Mã nhóm khách hàng
    public int CusID { get; set; }                          // CusID — ID khách hàng
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string? CusName { get; set; }                    // CusName — Tên khách hàng
    public string? Address { get; set; }                    // Address — Địa chỉ
    public string? Mobile { get; set; }                     // Mobile — Di động
    public string? Description { get; set; }                // Description — Ghi chú
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối

    [JsonIgnore]
    public SerCustomerGroup CustomerGroup { get; set; } = null!;
}

/// <summary>
/// Phân công công việc KTV &amp; Khoang sửa chữa theo RO — port 1:1 Ser_AssignmentWork (46 cột nghiệp vụ).
/// Nguồn canonical: SerAssignmentWorkController.cs &amp; Ser_AssignmentWork.cs.
/// </summary>
public class SerAssignmentWork : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ROID { get; set; }                           // ROID — FK RepairOrder.Id
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string? RONo { get; set; }                       // RONo — Số RO
    public string? PlateNo { get; set; }                    // PlateNo — Biển số xe
    public string? FrameNo { get; set; }                    // FrameNo — Số khung (VIN)
    public string? ModelCode { get; set; }                  // ModelCode — Mã model
    public string? ModelName { get; set; }                  // ModelName — Tên model
    // SCC — Sửa chữa chung
    public DateTime? SCCPlanStartDTime { get; set; }
    public DateTime? SCCActualStartDTime { get; set; }
    public DateTime? SCCPlanFinishDTime { get; set; }
    public DateTime? SCCActualFinishDTime { get; set; }
    public int? SCCCavityID { get; set; }
    // SCD — Sửa chữa đồng
    public DateTime? SCDPlanStartDTime { get; set; }
    public DateTime? SCDActualStartDTime { get; set; }
    public DateTime? SCDPlanFinishDTime { get; set; }
    public DateTime? SCDActualFinishDTime { get; set; }
    public int? SCDCavityID { get; set; }
    // SCN — Sửa chữa nhanh
    public DateTime? SCNPlanStartDTime { get; set; }
    public DateTime? SCNActualStartDTime { get; set; }
    public DateTime? SCNPlanFinishDTime { get; set; }
    public DateTime? SCNActualFinishDTime { get; set; }
    public int? SCNCavityID { get; set; }
    // SCS — Sửa chữa sơn
    public DateTime? SCSPlanStartDTime { get; set; }
    public DateTime? SCSActualStartDTime { get; set; }
    public DateTime? SCSPlanFinishDTime { get; set; }
    public DateTime? SCSActualFinishDTime { get; set; }
    public int? SCSCavityID { get; set; }
    // SCDB — Sửa chữa đặc biệt
    public DateTime? SCDBPlanStartDTime { get; set; }
    public DateTime? SCDBActualStartDTime { get; set; }
    public DateTime? SCDBPlanFinishDTime { get; set; }
    public DateTime? SCDBActualFinishDTime { get; set; }
    public int? SCDBCavityID { get; set; }
    // SCLR — Sửa chữa lưu động / khác
    public DateTime? SCLRPlanStartDTime { get; set; }
    public DateTime? SCLRActualStartDTime { get; set; }
    public DateTime? SCLRPlanFinishDTime { get; set; }
    public DateTime? SCLRActualFinishDTime { get; set; }
    public int? SCLRCavityID { get; set; }
    // SCKSC — Kiểm soát cuối
    public DateTime? SCKSCPlanStartDTime { get; set; }
    public DateTime? SCKSCActualStartDTime { get; set; }
    public DateTime? SCKSCPlanFinishDTime { get; set; }
    public DateTime? SCKSCActualFinishDTime { get; set; }
    public int? SCKSCCavityID { get; set; }
    // Trạng thái công việc
    public string? WorkTypeStart { get; set; }              // WorkTypeStart — Công việc đang bắt đầu
    public string? WorkTypePause { get; set; }              // WorkTypePause — Công việc đang tạm dừng
    public string? WorkTypeFinish { get; set; }             // WorkTypeFinish — Công việc đã kết thúc
    public string? FlagArise { get; set; }                  // FlagArise — Cờ phát sinh
    public string? WorkTypeArise { get; set; }              // WorkTypeArise — Loại công việc phát sinh
    public DateTime CreateDTime { get; set; } = DateTime.Now; // CreateDTime — Thời gian tạo
    public string? CreateBy { get; set; }                   // CreateBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối

    public List<SerAssignmentWorkEngineer> Engineers { get; set; } = [];
}

/// <summary>
/// Kỹ thuật viên được phân công trên phiếu phân công — port 1:1 Ser_AssignmentWorkEngineer (9 cột nghiệp vụ).
/// </summary>
public class SerAssignmentWorkEngineer : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int AssignmentWorkId { get; set; }               // FK SerAssignmentWork.Id
    public int ROID { get; set; }                           // ROID — ID lệnh sửa chữa
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public int EngineerID { get; set; }                     // EngineerID — ID kỹ thuật viên
    public string? EngineerNo { get; set; }                 // EngineerNo — Mã kỹ thuật viên
    public string? EngineerName { get; set; }               // EngineerName — Tên kỹ thuật viên
    public string? GroupRID { get; set; }                   // GroupRID — ID tổ kỹ thuật
    public string? GroupRName { get; set; }                 // GroupRName — Tên tổ kỹ thuật
    public string WorkType { get; set; } = "";              // WorkType — Loại công việc (SCC/SCD/SCS/...)
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối

    [JsonIgnore]
    public SerAssignmentWork AssignmentWork { get; set; } = null!;
}
