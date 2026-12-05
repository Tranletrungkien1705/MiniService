namespace MiniService.Models;

/// <summary>
/// Danh mục Nhóm phụ tùng / vật tư — port 1:1 Ser_MST_PartGroup.
/// </summary>
public class SerMstPartGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string PartGroupID { get; set; } = "";   // PartGroupID — Mã nhóm phụ tùng (VD: PG01)
    public string? DealerCode { get; set; }         // DealerCode — Mã đại lý
    public int? ParentID { get; set; }              // ParentID — ID nhóm cha (0 hoặc null = gốc)
    public string? FamilyID { get; set; }           // FamilyID — Chuỗi phân cấp phả hệ
    public int? OrderID { get; set; }               // OrderID — Thứ tự hiển thị
    public string GroupCode { get; set; } = "";     // GroupCode — Mã code nhóm
    public string GroupName { get; set; } = "";     // GroupName — Tên nhóm vật tư
    public string IsActive { get; set; } = "1";     // IsActive — Trạng thái hoạt động ("1"/"0")
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public string? CreatedBy { get; set; }
    public DateTime? LogLUDateTime { get; set; }    // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }            // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục Loại hàng phụ tùng — port 1:1 Ser_MST_PartType.
/// </summary>
public class SerMstPartType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string PartTypeID { get; set; } = "";    // PartTypeID — Mã loại hàng (VD: PT01)
    public string? DealerCode { get; set; }         // DealerCode — Mã đại lý
    public string TypeName { get; set; } = "";      // TypeName — Tên loại hàng
    public string IsActive { get; set; } = "1";     // IsActive — Trạng thái hoạt động ("1"/"0")
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public string? CreatedBy { get; set; }
    public DateTime? LogLUDateTime { get; set; }    // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }            // LogLUBy — Người cập nhật cuối
    public string? TypeCodeTST { get; set; }        // TypeCodeTST — Mã loại hàng đồng bộ TST
}

/// <summary>
/// Báo giá phụ tùng — port 1:1 idn.CarService.Common.Models.Ser_Inv_Quote (30 cột nghiệp vụ).
/// Nguồn canonical: SerInvQuoteController.cs.
/// </summary>
public class SerInvQuote : IOrgOwned
{
    public int Id { get; set; }                     // QuoteID — ID báo giá
    public Guid OrgId { get; set; }
    public string QuoteNo { get; set; } = "";       // QuoteNo — Số báo giá (BG-<Dealer>-<yyMMdd>-<001>)
    public string? DealerCode { get; set; }         // DealerCode — Mã đại lý
    public string? Creator { get; set; }            // Creator — Người lập báo giá
    public string? CreatedBy { get; set; }          // CreatedBy — Tài khoản tạo
    public string? CreatedByName { get; set; }      // CreatedByName — Họ tên người tạo
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày lập báo giá
    public string? Remark { get; set; }             // Remark — Điều khoản báo giá
    public string Status { get; set; } = SerInvQuoteStatusCode.Created; // Status / StatusValue ("1".."6")
    public string IsActive { get; set; } = "1";     // IsActive — Cờ hiệu lực ("1"/"0")
    public string? Note { get; set; }               // Note — Ghi chú nội bộ
    public int CusId { get; set; }                  // CusID — FK khách hàng
    public string? PaymentMethod { get; set; }      // PaymentMethod — Hình thức thanh toán
    public string? ReceiveName { get; set; }        // ReceiveName — Người nhận báo giá/phụ tùng
    // Snapshot khách hàng tại thời điểm lập báo giá
    public string? CusName { get; set; }            // CusName — Tên khách hàng
    public string? Address { get; set; }            // Address — Địa chỉ khách hàng
    public string? Phone { get; set; }              // Phone — SĐT liên hệ
    public string? Tel { get; set; }                // Tel — Điện thoại cố định
    public string? Mobile { get; set; }             // Mobile — Di động
    public string? Fax { get; set; }                // Fax — Số Fax
    public string? IDCardNo { get; set; }           // IDCardNo — CMND/CCCD
    // Tổng tiền báo giá (tính server-side)
    public decimal TotalBeforeVat { get; set; }     // Tổng trước thuế VAT
    public decimal TotalVat { get; set; }           // Tổng tiền thuế VAT
    public decimal SumAmount { get; set; }          // SumAmount — Tổng giá trị báo giá sau VAT
    // Liên kết phiếu yêu cầu xuất kho, phiếu xuất kho & RO
    public int? StockOutOrderID { get; set; }       // StockOutOrderID — ID lệnh yêu cầu xuất kho
    public string? StockOutOrderNo { get; set; }    // StockOutOrderNo — Số lệnh yêu cầu xuất kho
    public int? StockOutID { get; set; }            // StockOutID — ID phiếu xuất kho
    public string? SOStatus { get; set; }           // SOStatus — Trạng thái phiếu xuất liên kết
    public int? ROId { get; set; }                  // ROId — ID RO nếu đã chuyển thành Lệnh sửa chữa
    public string? RONo { get; set; }               // RONo — Số RO liên kết
    // Audit cập nhật cuối
    public DateTime? LogLUDateTime { get; set; }    // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }            // LogLUBy — Người cập nhật cuối

    public List<SerInvQuotePartItem> Items { get; set; } = [];

    public string StatusValue => Status;
    public string StatusText => SerInvQuoteStatusCode.ToTextVi(Status);
}

/// <summary>
/// Chi tiết phụ tùng báo giá — port 1:1 idn.CarService.Common.Models.Ser_Inv_QuotePartItems (15 cột nghiệp vụ).
/// </summary>
public class SerInvQuotePartItem : IOrgOwned
{
    public int Id { get; set; }                     // ItemID — ID dòng chi tiết
    public Guid OrgId { get; set; }
    public int QuoteId { get; set; }                // QuoteID — FK báo giá
    public int PartId { get; set; }                 // PartID — FK danh mục phụ tùng
    public string? PartCode { get; set; }           // PartCode — Mã phụ tùng
    public string? VieName { get; set; }            // VieName — Tên phụ tùng tiếng Việt
    public string? Unit { get; set; }               // Unit — Đơn vị tính
    public string? PartPriceId { get; set; }        // PartPriceId — ID bảng giá
    public decimal Quantity { get; set; } = 1;      // Quantity — Số lượng
    public decimal Price { get; set; }              // Price — Đơn giá trước VAT
    public decimal Factor { get; set; } = 1;        // Factor — Hệ số giá (mặc định 1)
    public decimal DiscountRate { get; set; }       // DiscountRate — Tỷ lệ chiết khấu (%) [0..100]
    public decimal VAT { get; set; } = 10;          // VAT — Thuế suất VAT (%)
    public decimal Amount { get; set; }             // Amount — Thành tiền sau chiết khấu & VAT
    public string? Note { get; set; }               // Note — Ghi chú dòng
    public string FlagInTST { get; set; } = "0";    // FlagInTST — Cờ phụ tùng TST ("1": khóa VAT)
    public decimal InventoryQuantity { get; set; }  // InventoryQuantity — SL tồn tại thời điểm báo giá

    public SerInvQuote Quote { get; set; } = null!;
}

/// <summary>
/// Phiếu xuất kho phụ tùng / vật tư — port 1:1 idn.CarService.Common.Models.Ser_Inv_StockOut (37 cột nghiệp vụ).
/// Nguồn canonical: SerInvStockOutController.cs.
/// </summary>
public class SerInvStockOut : IOrgOwned
{
    public int Id { get; set; }                     // StockOutID — ID phiếu xuất
    public Guid OrgId { get; set; }
    public string? DealerCode { get; set; }         // DealerCode — Mã đại lý
    public string StockOutNo { get; set; } = "";    // StockOutNo — Số phiếu xuất (XK-<Dealer>-<yyMMdd>-<001>)
    public int? StockOutOrderID { get; set; }       // StockOutOrderID — ID yêu cầu xuất kho
    public string? StockOutOrderNo { get; set; }    // StockOutOrderNo — Số yêu cầu xuất kho
    public int? QuoteId { get; set; }               // QuoteID — FK báo giá (Xuất thường)
    public string? QuoteNo { get; set; }            // QuoteNo — Số báo giá
    public int? ROId { get; set; }                  // ROID — FK Lệnh sửa chữa (Xuất dịch vụ)
    public string? RONo { get; set; }               // RONo — Số Lệnh sửa chữa
    public string? PlateNo { get; set; }            // PlateNo — Biển số xe
    public int? CusId { get; set; }                 // CusID — ID khách hàng
    public string? CusName { get; set; }            // CusName — Tên khách hàng
    public string? Address { get; set; }            // Address — Địa chỉ
    public string? Tel { get; set; }                // Tel — Điện thoại cố định
    public string? Mobile { get; set; }             // Mobile — Di động
    public string StockOutType { get; set; } = SerInvStockOutTypeCode.Normal; // "1": Dịch vụ (RO), "2": Thường (Báo giá)
    public DateTime StockOutTime { get; set; } = DateTime.Now; // StockOutTime — Ngày giờ xuất kho
    public string Status { get; set; } = SerInvStockOutStatusCode.Pending; // "1" Pending, "2" Executing, "3" Finished, "4" Adjustment, "5" Reject
    public string? Description { get; set; }        // Description — Ghi chú / Mô tả
    public string? StaffID { get; set; }            // StaffID — Nhân viên lập phiếu
    public string? UserCode { get; set; }           // UserCode — Tài khoản lập
    public string? UserName { get; set; }           // UserName — Tên người lập
    public string? StockName { get; set; }          // StockName — Tên kho xuất
    public string? DriverName { get; set; }         // DriverName — Tên tài xế
    public string? DrivingLicense { get; set; }     // DrivingLicense — GPLX
    public string? DriverID { get; set; }           // DriverID — Mã tài xế
    public string? TruckNo { get; set; }            // TruckNo — Biển số xe chở hàng
    public string? AdjustmentBy { get; set; }       // AdjustmentBy — Người điều chỉnh
    public DateTime? AdjustmentDate { get; set; }   // AdjustmentDate — Ngày điều chỉnh
    public string? AdjustmentNote { get; set; }     // AdjustmentNote — Lý do điều chỉnh
    public int? OldStockOutID { get; set; }         // OldStockOutID — ID phiếu xuất gốc (khi điều chỉnh)
    public string? OldStockOutNo { get; set; }      // OldStockOutNo — Số phiếu xuất gốc
    public string? RejectDescription { get; set; }  // RejectDescription — Lý do hủy phiếu
    public DateTime? RejectDate { get; set; }       // RejectDate — Ngày hủy phiếu
    public string? RejectBy { get; set; }           // RejectBy — Người hủy phiếu
    public bool StockDeducted { get; set; }         // Cờ kiểm soát idempotent: đã trừ tồn kho thực tế hay chưa
    public decimal TotalAmount { get; set; }        // Tổng giá trị phiếu xuất (sau VAT)
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public DateTime? LogLUDateTime { get; set; }    // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }            // LogLUBy — Tài khoản cập nhật cuối
    public string? LogLUByName { get; set; }        // LogLUByName — Tên người cập nhật cuối

    public List<SerInvStockOutDetail> Details { get; set; } = [];

    public string StatusText => SerInvStockOutStatusCode.ToTextVi(Status);
    public string StockOutTypeText => SerInvStockOutTypeCode.ToTextVi(StockOutType);
}

/// <summary>
/// Chi tiết phụ tùng xuất kho — port 1:1 idn.CarService.Common.Models.Ser_Inv_StockOutDetail (23 cột nghiệp vụ).
/// </summary>
public class SerInvStockOutDetail : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int StockOutId { get; set; }             // StockOutID — FK phiếu xuất
    public int StockOutDetailIndex { get; set; }    // StockOutDetailIndex — Số thứ tự dòng
    public string? DealerCode { get; set; }         // DealerCode — Mã đại lý
    public int? StockOutOrderID { get; set; }       // StockOutOrderID — ID yêu cầu xuất
    public string? StockOutOrderNo { get; set; }    // StockOutOrderNo — Số yêu cầu xuất
    public int PartId { get; set; }                 // PartID — FK phụ tùng
    public string? PartCode { get; set; }           // PartCode — Mã phụ tùng
    public string? VieName { get; set; }            // VieName — Tên phụ tùng
    public string? Unit { get; set; }               // Unit — Đơn vị tính
    public string FlagInTST { get; set; } = "0";    // FlagInTST — Cờ phụ tùng TST
    public decimal Quantity { get; set; }           // Quantity — Số lượng thực xuất
    public decimal OrderQuantity { get; set; }      // OrderQuantity — Số lượng theo yêu cầu xuất
    public decimal InStockQuantity { get; set; }    // InStockQuantity — Số lượng tồn tại thời điểm lập
    public decimal Price { get; set; }              // Price — Đơn giá xuất trước VAT
    public string? PartPriceId { get; set; }        // PartPriceId — ID bảng giá phụ tùng
    public decimal PartPrice { get; set; }          // PartPrice — Giá niêm yết phụ tùng
    public decimal VAT { get; set; } = 10;          // VAT — Thuế suất VAT xuất (%)
    public decimal PartVAT { get; set; } = 10;      // PartVAT — Thuế suất VAT chuẩn của phụ tùng
    public string? PlanLocationID { get; set; }     // PlanLocationID — Vị trí lấy hàng dự kiến
    public string? BalanceLocationID { get; set; }  // BalanceLocationID — Vị trí tồn kho
    public string? ActualLocationID { get; set; }   // ActualLocationID — Vị trí lấy hàng thực tế
    public decimal Amount { get; set; }             // Thành tiền sau VAT = Quantity * Price * (1 + VAT/100)
    public DateTime? LogLUDateTime { get; set; }    // LogLUDateTime
    public string? LogLUBy { get; set; }            // LogLUBy

    public SerInvStockOut StockOut { get; set; } = null!;
}

/// <summary>Bộ mã trạng thái chuẩn Ser_Inv_Quote_Status (Const.Main.cs#L19193).</summary>
public static class SerInvQuoteStatusCode
{
    public const string Created = "1";     // Mới tạo
    public const string Rejected = "2";    // Báo giá hủy
    public const string SOO = "3";         // Đã tạo phiếu yêu cầu xuất
    public const string SO = "4";          // Đã xuất kho
    public const string SOAdjusted = "5";  // Đã điều chỉnh phiếu xuất
    public const string SORejected = "6";  // Đã hủy phiếu xuất

    public static string ToTextVi(string? status) => (status ?? "").Trim() switch
    {
        Created => "Mới tạo",
        Rejected => "Báo giá hủy",
        SOO => "Đã có phiếu YC xuất",
        SO => "Đã xuất kho",
        SOAdjusted => "Đã điều chỉnh PX",
        SORejected => "Đã hủy PX",
        _ => "Không xác định"
    };
}

/// <summary>Bộ mã trạng thái chuẩn StockOutStatus (Const.Main.cs#L18124).</summary>
public static class SerInvStockOutStatusCode
{
    public const string New = "0";
    public const string Pending = "1";     // Mới tạo
    public const string Executing = "2";   // Tiến hành
    public const string Finished = "3";    // Kết thúc
    public const string Adjustment = "4";  // Đã điều chỉnh
    public const string Reject = "5";      // Đã hủy

    public static string ToTextVi(string? status) => (status ?? "").Trim() switch
    {
        Pending => "Mới tạo",
        Executing => "Tiến hành",
        Finished => "Kết thúc",
        Adjustment => "Đã điều chỉnh",
        Reject => "Đã hủy",
        _ => "Mới tạo"
    };
}

/// <summary>Bộ mã loại xuất kho chuẩn StockOutType (Const.Main.cs#L18138).</summary>
public static class SerInvStockOutTypeCode
{
    public const string Service = "1"; // Xuất dịch vụ (RO)
    public const string Normal = "2";  // Xuất thường (Báo giá)

    public static string ToTextVi(string? type) => (type ?? "").Trim() switch
    {
        Service => "Xuất dịch vụ",
        Normal => "Xuất thường",
        _ => "Xuất thường"
    };
}
