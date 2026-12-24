namespace MiniService.Models;

/// <summary>
/// Hãng bảo hiểm — port 1:1 idn.CarService.Common.Models.Ser_Insurance (16 cột nghiệp vụ).
/// Nguồn canonical: SerInsuranceController.cs &amp; BizCarSv.Master.cs.
/// </summary>
public class SerInsurance : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string InsNo { get; set; } = "";           // InsNo — Mã hãng bảo hiểm (bắt buộc, viết hoa)
    public string? DealerCode { get; set; }           // DealerCode — Mã đại lý
    public string InsVieName { get; set; } = "";      // InsVieName — Tên hãng bảo hiểm tiếng Việt (bắt buộc)
    public string? InsEngName { get; set; }           // InsEngName — Tên hãng bảo hiểm tiếng Anh
    public string Address { get; set; } = "";         // Address — Địa chỉ (bắt buộc)
    public string? TelePhone { get; set; }            // TelePhone — Số điện thoại
    public string? Fax { get; set; }                  // Fax — Số Fax
    public string? Email { get; set; }                // Email — Email
    public string? Website { get; set; }              // Website — Trang web
    public string? TaxCode { get; set; }              // TaxCode — Mã số thuế (tối đa 20 ký tự khi Update)
    public string IsActive { get; set; } = "1";       // IsActive — Trạng thái hoạt động ("1"/"0")
    public string? Description { get; set; }          // Description — Mô tả
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }            // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }      // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }              // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục Nhà cung cấp phụ tùng — port 1:1 idn.CarService.Common.Models.Ser_Mst_Supplier (14 cột nghiệp vụ).
/// Nguồn canonical: SerMstSupplierController.cs &amp; BizCarSv.Inventory.Master.cs.
/// </summary>
public class SerMstSupplier : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string SupplierID { get; set; } = "";      // SupplierID — ID nhà cung cấp
    public string SupplierCode { get; set; } = "";    // SupplierCode — Mã nhà cung cấp
    public string SupplierName { get; set; } = "";    // SupplierName — Tên nhà cung cấp
    public string? DealerCode { get; set; }           // DealerCode — Mã đại lý
    public string? Address { get; set; }              // Address — Địa chỉ
    public string? Phone { get; set; }                // Phone — Điện thoại
    public string? Fax { get; set; }                  // Fax — Số Fax
    public string? ContactName { get; set; }          // ContactName — Người liên hệ
    public string? ContactPhone { get; set; }         // ContactPhone — SĐT người liên hệ
    public string IsActive { get; set; } = "1";       // IsActive — Hoạt động ("1"/"0")
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }            // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }      // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }              // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Đơn đặt hàng phụ tùng NCC — port 1:1 idn.CarService.Common.Models.Ser_Order_Part (29 cột nghiệp vụ).
/// Nguồn canonical: SerOrderPartController.cs &amp; BizCarSv.A.02.OrderPart.cs.
/// </summary>
public class SerOrderPart : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string OrderPartNo { get; set; } = "";     // OrderPartNo — Số đơn hàng (DH-<Dealer>-<yyMMdd>-<001>)
    public string OrderPartType { get; set; } = "OTHER"; // OrderPartType — "TST" hoặc "OTHER"
    public string FlagTST { get; set; } = "0";        // FlagTST — Cờ đơn hàng TST ("1"/"0")
    public string? DealerCode { get; set; }           // DealerCode — Mã đại lý
    public string SupplierID { get; set; } = "";      // SupplierID — ID nhà cung cấp (bắt buộc)
    public string PartGroupID { get; set; } = "";     // PartGroupID — Phân nhóm vật tư (bắt buộc)
    public string DeliveryFormCode { get; set; } = ""; // DeliveryFormCode — Hình thức đặt hàng ("1": Thường, "2": Bảo hành)
    public string DeliveryLocationCode { get; set; } = ""; // DeliveryLocationCode — Địa điểm nhận hàng (bắt buộc)
    public DateTime? EstimatedDeliverDate { get; set; } // EstimatedDeliverDate — Ngày giao hàng dự kiến
    public DateTime? RequestSuppierDate { get; set; } // RequestSuppierDate — Ngày gửi ĐH NCC
    public DateTime? ResponseSuppierDate { get; set; }// ResponseSuppierDate — Ngày NCC xác nhận
    public string? OrderSuppierNo { get; set; }       // OrderSuppierNo — Số đơn hàng NCC
    public decimal TotalValOrderBeforeDc { get; set; } // TotalValOrderBeforeDc — Tổng tiền trước CK
    public decimal TotalValOrderAfterDc { get; set; }  // TotalValOrderAfterDc — Tổng tiền sau CK
    public decimal TotalValOrderAfterVAT { get; set; } // TotalValOrderAfterVAT — Tổng giá trị sau VAT
    public string? TSTID { get; set; }                // TSTID — ID đồng bộ TST
    public string? VIN { get; set; }                  // VIN — Số khung (bắt buộc nếu TST + Bảo hành)
    public DateTime? SupplierLUDTime { get; set; }    // SupplierLUDTime — Ngày NCC cập nhật cuối
    public DateTime CreateDTime { get; set; } = DateTime.Now; // CreateDTime — Ngày giờ tạo
    public string? CreateBy { get; set; }             // CreateBy — Người tạo
    public DateTime? LUDTime { get; set; }            // LUDTime — Ngày cập nhật cuối
    public string? LUBy { get; set; }                 // LUBy — Người cập nhật cuối
    public DateTime? ApprDTime { get; set; }          // ApprDTime — Ngày duyệt
    public string? ApprBy { get; set; }               // ApprBy — Người duyệt
    public DateTime? FinishDTime { get; set; }        // FinishDTime — Ngày hoàn thành
    public string? FinishBy { get; set; }             // FinishBy — Người hoàn thành
    public string OrderPartStatus { get; set; } = SerOrderPartStatusCode.Pending; // OrderPartStatus — P/A/F/R
    public string SupplierStatus { get; set; } = SerOrderPartSupplierStatusCode.Waiting; // SupplierStatus — 1/2/4/7
    public string? Remark { get; set; }               // Remark — Ghi chú
    public DateTime? LogLUDateTime { get; set; }      // LogLUDateTime
    public string? LogLUBy { get; set; }              // LogLUBy

    public List<SerOrderPartDtl> Details { get; set; } = [];
}

/// <summary>
/// Chi tiết phụ tùng đơn đặt hàng NCC — port 1:1 idn.CarService.Common.Models.Ser_Order_PartDtl (19 cột DB + trường tính toán).
/// </summary>
public class SerOrderPartDtl : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int OrderPartId { get; set; }              // FK -> SerOrderPart.Id
    public string OrderPartNo { get; set; } = "";     // OrderPartNo — Số đơn hàng
    public int PartId { get; set; }                   // PartID — FK Ser_MST_Part
    public decimal QtyOrd { get; set; }               // QtyOrd — Số lượng đặt (> 0)
    public decimal QtyAppr { get; set; }              // QtyAppr — Số lượng duyệt (> 0 và <= QtyOrd)
    public decimal Price { get; set; }                // Price — Đơn giá gốc
    public decimal UPBeforeDc { get; set; }           // UPBeforeDc — Đơn giá trước chiết khấu
    public decimal TPBeforeDc { get; set; }           // TPBeforeDc — Thành tiền trước CK (= UPBeforeDc * QtyAppr)
    public decimal DiscountRate { get; set; }         // DiscountRate — % chiết khấu [0..100]
    public decimal UPAfterDc { get; set; }            // UPAfterDc — Đơn giá sau CK (= UPBeforeDc * (1 - DiscountRate/100))
    public decimal TPAfterDc { get; set; }            // TPAfterDc — Thành tiền sau CK (= QtyAppr * UPAfterDc)
    public decimal VAT { get; set; }                  // VAT — VAT (%)
    public decimal ValVAT { get; set; }               // ValVAT — Tiền VAT (= TPAfterDc * VAT/100)
    public decimal TPAfterVAT { get; set; }           // TPAfterVAT — Tổng tiền sau VAT (= TPAfterDc + ValVAT)
    public string OrderPartStatusDtl { get; set; } = SerOrderPartStatusCode.Pending; // OrderPartStatusDtl — P/A
    public string? Remark { get; set; }               // Remark — Ghi chú dòng
    public string? OrderSuppierNo { get; set; }       // OrderSuppierNo — Số đơn hàng NCC
    public string? TSTID { get; set; }                // TSTID
    public decimal TotalQuantityIn { get; set; }      // TotalQuantityIn — SL đã nhập kho (ĐV bán)
    public decimal ExchangeRate { get; set; } = 1;    // ExchangeRate — Tỷ lệ quy đổi đơn vị
    public DateTime? StockInDateLastest { get; set; } // StockInDateLastest — Ngày nhập cuối
    public DateTime? LogLUDateTime { get; set; }      // LogLUDateTime
    public string? LogLUBy { get; set; }              // LogLUBy

    public SerOrderPart OrderPart { get; set; } = null!;
}

/// <summary>
/// Danh mục Loại báo cáo bảo hành — port 1:1 Ser_MST_ROWarrantyType.
/// </summary>
public class SerMstROWarrantyType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ROWTID { get; set; } = "";          // ROWTID — ID loại BCBH
    public string ROWTypeCode { get; set; } = "";     // ROWTypeCode — XM/SB/PT/TC/BT
    public string ROWTypeName { get; set; } = "";     // ROWTypeName — Tên loại BCBH
    public string ROWTypeDtlCode { get; set; } = "";  // ROWTypeDtlCode — A/B/P/W/S/R/C
    public string ROWTypeDtlName { get; set; } = "";  // ROWTypeDtlName — Tên chi tiết loại BCBH
    public string? ROWPhotoType { get; set; }         // ROWPhotoType — Các loại ảnh bắt buộc
    public string FlagActive { get; set; } = "1";     // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDateTime { get; set; }      // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }              // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục Mã lỗi Phàn nàn / Chẩn đoán — port 1:1 Ser_MST_ROComplaintDiagnosticError.
/// </summary>
public class SerMstROComplaintDiagnosticError : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ErrorCode { get; set; } = "";       // ErrorCode — Mã lỗi
    public string ErrorName { get; set; } = "";       // ErrorName — Tên lỗi
    public string ErrorTypeCode { get; set; } = "";   // ErrorTypeCode — "PN" (Phàn nàn) hoặc "CD" (Chẩn đoán)
    public string? ErrorDesc { get; set; }            // ErrorDesc — Mô tả chi tiết mã lỗi
    public string? Remark { get; set; }               // Remark — Ghi chú
    public string FlagActive { get; set; } = "1";     // FlagActive — Hoạt động ("1"/"0")
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }            // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }      // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }              // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục Công việc sửa chữa/bảo hành — port 1:1 idn.CarService.Common.Models.Ser_MST_Service (21 cột nghiệp vụ).
/// Nguồn canonical: SerMSTServiceController.cs &amp; BizCarSv.Service.cs.
/// </summary>
public class SerMstService : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string SerId { get; set; } = "";           // SerID — ID công việc hệ thống
    public string? TypeID { get; set; }               // TypeID — ID nhóm/loại dịch vụ
    public string? DealerCode { get; set; }           // DealerCode — Mã đại lý ("HTC" nếu dùng chung)
    public string SerCode { get; set; } = "";         // SerCode — Mã công việc
    public string SerName { get; set; } = "";         // SerName — Tên công việc
    public string? SerTypeID { get; set; }            // SerTypeID — ID loại công việc
    public decimal StdManHour { get; set; } = 1;      // StdManHour — Giờ định mức
    public decimal Cost { get; set; }                 // Cost — Giá định mức
    public decimal Price { get; set; }                // Price — Đơn giá bán chuẩn
    public decimal VAT { get; set; } = 10;            // VAT — Thuế suất (%)
    public string? Model { get; set; }                // Model — Loại xe áp dụng
    public string? Note { get; set; }                 // Note — Ghi chú
    public string IsActive { get; set; } = "1";       // IsActive — Cờ hiệu lực ("1"/"0")
    public string FlagWarranty { get; set; } = "1";   // FlagWarranty — Cờ công việc bảo hành ("1"/"0")
    public string FlagActive { get; set; } = "1";     // FlagActive — Hoạt động ("1"/"0")
    public decimal Factor { get; set; } = 1;          // Factor — Hệ số định mức
    public string? ROType { get; set; } = "SCC";      // ROType — Loại dịch vụ (BDD/SCC/SCD/SCS/PDI/SPK)
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public DateTime? CreatedDTime { get; set; }       // CreatedDTime — Thời điểm tạo
    public string? CreatedBy { get; set; }            // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }      // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }              // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Báo cáo bảo hành đại lý — port 1:1 idn.CarService.Common.Models.Ser_ROWarrantyReportDealer &amp; Ser_ROWarrantyReport (47 cột nghiệp vụ).
/// Nguồn canonical: SerROWarrantyReportDealerController.cs &amp; BizCarSv.WarrantyReport.cs.
/// </summary>
public class SerROWarrantyReport : IOrgOwned
{
    public int Id { get; set; }                       // ROWID — ID báo cáo bảo hành
    public Guid OrgId { get; set; }
    public string ROWNo { get; set; } = "";           // ROWNo — Số báo cáo bảo hành (theo RONo)
    public string? DealerCode { get; set; }           // DealerCode — Mã đại lý
    public int ROId { get; set; }                     // ROID — FK RepairOrder (bắt buộc)
    public string? RONo { get; set; }                 // RONo — Số báo giá/RO
    public string? Creator { get; set; }              // Creator — CVDV lập
    public string? CreatorName { get; set; }          // CreatorName — Tên CVDV
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày gửi/tạo
    public string? CreatedBy { get; set; }            // CreatedBy — Tài khoản tạo
    public string? Assistant { get; set; }            // Assistant — Cố vấn dịch vụ
    public int CusId { get; set; }                    // CusID — ID khách hàng
    public string? CusName { get; set; }              // CusName — Tên khách hàng
    public string? CusAddress { get; set; }           // CusAddress — Địa chỉ khách hàng
    public string? CusTel { get; set; }               // CusTel — Điện thoại KH
    public string? CusPhone { get; set; }             // CusPhone — SĐT liên hệ KH
    public int CarId { get; set; }                    // CarID — ID xe
    public string? FrameNo { get; set; }              // FrameNo — Số khung (VIN)
    public string? PlateNo { get; set; }              // PlateNo — Biển số xe
    public string? ModelName { get; set; }            // ModelName — Tên model xe
    public string? BatteryNo { get; set; }            // BatteryNo — Mã bình ắc quy
    public string? SerialNo { get; set; }             // SerialNo — Số serial AVN
    public DateTime? WarrantyRegistrationDate { get; set; } // WarrantyRegistrationDate — Ngày đăng ký bảo hành
    public DateTime? WarrantyExpiresDate { get; set; }      // WarrantyExpiresDate — Ngày hết hạn bảo hành
    public DateTime? CusConfirmedWarrantyDate { get; set; } // CusConfirmedWarrantyDate — Ngày KH XN bảo hành
    public DateTime? CheckInDate { get; set; }        // CheckInDate — Ngày vào xưởng
    public DateTime? StartDate { get; set; }          // StartDate — Ngày xảy ra
    public DateTime? FinishedDate { get; set; }       // FinishedDate — Ngày sửa xong
    public string CusRequest { get; set; } = "";      // CusRequest — Triệu chứng lỗi / Nội dung CV (tối đa 1000 bytes)
    public string CarStatus { get; set; } = "";       // CarStatus — Kết quả chẩn đoán (tối đa 1000 bytes)
    public int Km { get; set; }                       // Km — Số km tại thời điểm bảo hành
    public string? NaturalCode { get; set; }          // NaturalCode — Mã hiện tượng (HTC/NPP)
    public string? CauseCode { get; set; }            // CauseCode — Mã nguyên nhân (HTC/NPP)
    public string WarrantyStatus { get; set; } = SerWarrantyStatusCode.Pending; // WarrantyStatus — PEND/SENT/CONF/ACCE/REJ/REVERT
    public string ROWTID { get; set; } = "";          // ROWTID — ID loại BCBH
    public string ROWTypeCode { get; set; } = "";     // ROWTypeCode — Mã loại BCBH (XM/SB/PT/TC/BT)
    public string? ROWTypeName { get; set; }          // ROWTypeName — Tên loại BCBH
    public string ROWTypeDtlCode { get; set; } = "";  // ROWTypeDtlCode — Mã chi tiết loại BH (A/B/P/W/S/R/C)
    public string? ROWTypeDtlName { get; set; }       // ROWTypeDtlName — Tên chi tiết loại BH
    public string ErrorCodePN { get; set; } = "";     // ErrorCodePN — Mã lỗi phàn nàn
    public string? ErrorNamePN { get; set; }          // ErrorNamePN — Tên lỗi phàn nàn
    public string ErrorCodeCD { get; set; } = "";     // ErrorCodeCD — Mã lỗi chẩn đoán
    public string? ErrorNameCD { get; set; }          // ErrorNameCD — Tên lỗi chẩn đoán
    public int? PartIDError { get; set; }             // PartIDError — ID phụ tùng lỗi (TST)
    public string? PartCodeError { get; set; }        // PartCodeError — Mã phụ tùng lỗi
    public string? PartNameError { get; set; }        // PartNameError — Tên phụ tùng lỗi
    public string FlagReadySend { get; set; } = "0";  // FlagReadySend — Sẵn sàng gửi HTV ("0"/"1")
    public string? Note { get; set; }                 // Note — Ghi chú
    public DateTime? ApprovedDate { get; set; }       // ApprovedDate — Ngày duyệt
    public string? ApprovedBy { get; set; }           // ApprovedBy — Người duyệt
    public DateTime? SyncHMCDateTime { get; set; }    // SyncHMCDateTime — Thời điểm gửi HMC
    public string? HMCApiStatus { get; set; }         // HMCApiStatus — Trạng thái API HMC (P/A/R)
    public string? ClmRcptNo { get; set; }            // ClmRcptNo — Số BCBH của HMC
    public string? HTCROWNo { get; set; }             // HTCROWNo — Số BCBH HTC
    public string? UserCode { get; set; }             // UserCode — Tài khoản lập
    public string? UserName { get; set; }             // UserName — Người lập
    public string? UserPhone { get; set; }            // UserPhone — Điện thoại người lập
    public string? SerIDCVC { get; set; }             // SerIDCVC — ID công việc chính
    public string? SerCodeCVC { get; set; }           // SerCodeCVC — Mã công việc chính
    public int? PartIDPTC { get; set; }               // PartIDPTC — ID phụ tùng chính
    public string? PartCodePTC { get; set; }          // PartCodePTC — Mã phụ tùng chính
    public string? BulletinIDCVC { get; set; }        // BulletinIDCVC — ID bản tin
    public string? BulletinNoCVC { get; set; }        // BulletinNoCVC — Số bản tin
    public string? WarrantyStaffInCharge { get; set; }// WarrantyStaffInCharge — Nhân viên BH phụ trách
    public decimal TotalAmount { get; set; }          // TotalAmount — Tổng giá trị BCBH
    public DateTime? LogLUDateTime { get; set; }      // LogLUDateTime
    public string? LogLUBy { get; set; }              // LogLUBy

    public List<SerROWarrantyReportServiceItem> ServiceItems { get; set; } = [];
    public List<SerROWarrantyReportPartItem> PartItems { get; set; } = [];
    public List<SerROWarrantyReportTransaction> Transactions { get; set; } = [];

    public string WarrantyStatusText => SerWarrantyStatusCode.ToTextVi(WarrantyStatus);
}

/// <summary>
/// Chi tiết công việc bảo hành — port 1:1 Ser_ROWarrantyReportServiceItemsDealer (21 cột nghiệp vụ).
/// </summary>
public class SerROWarrantyReportServiceItem : IOrgOwned
{
    public int Id { get; set; }                       // ItemID
    public Guid OrgId { get; set; }
    public int ROWId { get; set; }                    // ROWID — FK SerROWarrantyReport
    public string? ROWNo { get; set; }                // ROWNo
    public int ROId { get; set; }                     // ROID
    public string SerId { get; set; } = "";           // SerID — ID công việc
    public string? SerCode { get; set; }              // SerCode — Mã CV
    public string? SerName { get; set; }              // SerName — Tên CV
    public decimal StdManHour { get; set; } = 1;      // StdManHour — Giờ định mức
    public decimal ActManHour { get; set; } = 1;      // ActManHour — Giờ thực tế
    public decimal Factor { get; set; } = 1;          // Factor — Hệ số
    public decimal Price { get; set; }                // Price — Đơn giá
    public decimal VAT { get; set; }                  // VAT — Thuế (%)
    public decimal Amount { get; set; }               // Amount — Thành tiền (= Factor * Price * (1 + VAT/100))
    public string WarrantyStatus { get; set; } = SerWarrantyStatusCode.Pending; // WarrantyStatus
    public string? BulletinID { get; set; }           // BulletinID — Số bản tin
    public string? BulletinNo { get; set; }           // BulletinNo
    public string? BulletinNoHMC { get; set; }        // BulletinNoHMC — Số bản tin HMC
    public string? Note { get; set; }                 // Note
    public string ExpenseType { get; set; } = "ROWARRANTY"; // ExpenseType
    public string ROWSerType { get; set; } = SerROWSerTypeCode.CVC; // ROWSerType — CVC / CVPSN
    public string FlagAdd { get; set; } = "0";        // FlagAdd — "1" nếu không có trong RO gốc
    public string FlagWarranty { get; set; } = "1";   // FlagWarranty — 1: CV bảo hành
    public DateTime? ApprovedDate { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public string? CreatedBy { get; set; }
    public DateTime? LogLUDateTime { get; set; }
    public string? LogLUBy { get; set; }

    [System.Text.Json.Serialization.JsonIgnore] public SerROWarrantyReport Report { get; set; } = null!;   // tránh vòng lặp khi trả JSON
}

/// <summary>
/// Chi tiết phụ tùng bảo hành — port 1:1 Ser_ROWarrantyReportPartItemsDealer (23 cột nghiệp vụ).
/// </summary>
public class SerROWarrantyReportPartItem : IOrgOwned
{
    public int Id { get; set; }                       // ItemID
    public Guid OrgId { get; set; }
    public int ROWId { get; set; }                    // ROWID — FK SerROWarrantyReport
    public string? ROWNo { get; set; }                // ROWNo
    public int ROId { get; set; }                     // ROID
    public int PartId { get; set; }                   // PartID — FK Part
    public string? PartCode { get; set; }             // PartCode — Mã PT
    public string? VieName { get; set; }              // VieName — Tên PT
    public string? Unit { get; set; }                 // Unit — ĐVT
    public decimal Quantity { get; set; }             // Quantity — SL cần lưu DB
    public decimal Need { get; set; }                 // Need — SL cần trả Client
    public decimal Factor { get; set; } = 1;          // Factor — Hệ số
    public decimal Price { get; set; }                // Price — Đơn giá
    public decimal VAT { get; set; }                  // VAT — Thuế (%)
    public decimal Amount { get; set; }               // Amount — Thành tiền (= Factor * Price * Quantity * (1 + VAT/100))
    public string FlagMainPart { get; set; } = "0";   // FlagMainPart — Cờ PT chính ("0"/"1")
    public string WarrantyStatus { get; set; } = SerWarrantyStatusCode.Pending; // WarrantyStatus
    public string? Note { get; set; }                 // Note
    public string ExpenseType { get; set; } = "ROWARRANTY"; // ExpenseType
    public string ROWPartType { get; set; } = SerROWPartTypeCode.PTTT; // ROWPartType — PTC / PTTT / VTP
    public string FlagInTST { get; set; } = "0";      // FlagInTST
    public string FlagAdd { get; set; } = "0";        // FlagAdd
    public string PartOrderType { get; set; } = SerROWPartOrderTypeCode.Other; // PartOrderType — TST / OTHER
    public string? PartOrderNo { get; set; }          // PartOrderNo — Số đơn hàng NCC (OrderSuppierNo)
    public DateTime? ApprovedDate { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public string? CreatedBy { get; set; }
    public DateTime? LogLUDateTime { get; set; }
    public string? LogLUBy { get; set; }

    [System.Text.Json.Serialization.JsonIgnore] public SerROWarrantyReport Report { get; set; } = null!;   // tránh vòng lặp khi trả JSON
}

/// <summary>
/// Lịch sử trạng thái báo cáo bảo hành — port 1:1 Ser_ROWarrantyReportTransactionDealer.
/// </summary>
public class SerROWarrantyReportTransaction : IOrgOwned
{
    public int Id { get; set; }                       // ROWRTransactionID
    public Guid OrgId { get; set; }
    public int ROWId { get; set; }                    // ROWID
    public string? ROWNo { get; set; }                // ROWNo
    public string? Creator { get; set; }              // Creator — Người thao tác
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày thao tác
    public string CurrentStatus { get; set; } = "";   // CurrentStatus — Trạng thái
    public string? Note { get; set; }                 // Note — Ghi chú
    public string? CreatedBy { get; set; }

    [System.Text.Json.Serialization.JsonIgnore] public SerROWarrantyReport Report { get; set; } = null!;   // tránh vòng lặp khi trả JSON
}

/// <summary>Mã trạng thái đơn đặt hàng NCC chuẩn (Const.Main.cs#L19327).</summary>
public static class SerOrderPartStatusCode
{
    public const string Pending = "P";
    public const string Approved = "A";
    public const string Finished = "F";
    public const string Rejected = "R";

    public static string ToTextVi(string? status) => (status ?? "").Trim().ToUpperInvariant() switch
    {
        Pending => "Mới tạo",
        Approved => "Đã gửi NCC",
        Finished => "Hoàn thành",
        Rejected => "Đã hủy",
        _ => "Không xác định"
    };
}

/// <summary>Mã trạng thái xử lý của NCC chuẩn (Const.Main.cs#L19335).</summary>
public static class SerOrderPartSupplierStatusCode
{
    public const string Waiting = "1";        // Chờ duyệt
    public const string Approved = "2";       // Đã duyệt, chờ hoàn thiện
    public const string Finished = "4";       // Đã hoàn thiện
    public const string ErrorAdjust = "7";    // Đơn lỗi, chờ kinh doanh điều chỉnh

    public static string ToTextVi(string? status) => (status ?? "").Trim() switch
    {
        Waiting => "Chờ duyệt",
        Approved => "Đã duyệt, chờ hoàn thiện",
        Finished => "Đã hoàn thiện",
        ErrorAdjust => "Đơn lỗi, chờ kinh doanh điều chỉnh",
        _ => ""
    };
}

/// <summary>Mã trạng thái Báo cáo bảo hành chuẩn (Const.Main.cs#L19086).</summary>
public static class SerWarrantyStatusCode
{
    public const string Pending = "PEND";     // Chưa gửi
    public const string Sent = "SENT";        // Chờ xem xét
    public const string Confirmed = "CONF";   // Chờ duyệt
    public const string Accepted = "ACCE";    // Chấp thuận B.H
    public const string Rejected = "REJ";     // Không duyệt
    public const string HTCRevert = "REVERT"; // HTC Hoàn trả
    public const string Cancelled = "CANC";   // Đại lý hủy sau khi đã gửi

    public static string ToTextVi(string? status) => (status ?? "").Trim().ToUpperInvariant() switch
    {
        Pending => "Chưa gửi",
        Sent => "Chờ xem xét",
        Confirmed => "Chờ duyệt",
        Accepted => "Chấp thuận B.H",
        Rejected => "Không duyệt",
        HTCRevert => "HTC Hoàn trả",
        Cancelled => "Đã hủy",
        _ => "Không xác định"
    };
}

public static class SerROWSerTypeCode
{
    public const string CVC = "CVC";
    public const string CVPSN = "CVPSN";

    public static string ToTextVi(string? code) => code switch
    {
        CVC => "CV chính",
        CVPSN => "CV phát sinh ngoài",
        _ => ""
    };
}

public static class SerROWPartTypeCode
{
    public const string PTC = "PTC";
    public const string PTTT = "PTTT";
    public const string VTP = "VTP";

    public static string ToTextVi(string? code) => code switch
    {
        PTC => "PT chính",
        PTTT => "PT thay thế",
        VTP => "VT phụ",
        _ => ""
    };
}

public static class SerROWPartOrderTypeCode
{
    public const string TST = "TST";
    public const string Other = "OTHER";

    public static string ToTextVi(string? code) => code switch
    {
        TST => "TST",
        Other => "Khác",
        _ => ""
    };
}
