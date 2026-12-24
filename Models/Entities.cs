namespace MiniService.Models;

public class Org
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
public interface IOrgOwned { Guid OrgId { get; set; } }

/// <summary>Trạng thái Lệnh Sửa Chữa (RO) — theo state machine idn.CarService.</summary>
public enum ROStatus
{
    Created = 0,       // CRE  — Lập báo giá
    Printed = 1,       // PRT  — In báo giá, chờ KH ký
    Wait4Part = 2,     // W4P  — Đặt phụ tùng, chờ về
    HasPart = 3,       // HPA  — Phụ tùng đã về
    HasRO = 4,         // HRO  — Lập lệnh sửa chữa chính thức
    InGarage = 5,      // INGA — Xe vào xưởng, đang sửa
    Repaired = 6,      // RPRD — Sửa xong, chờ kiểm tra
    CheckEnd = 7,      // CEND — Kiểm tra chất lượng xong
    Paid = 8,          // PAID — Khách đã thanh toán
    Finished = 9,      // FNS  — Giao xe, hoàn tất
    Rejected = 10,     // REJ  — KH từ chối / hủy
    NotResponding = 11 // NORE — Không liên lạc được
}

public enum LineType { Labor = 0, Part = 1 }   // Công / Phụ tùng

public class Customer : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";        // CusName — Tên khách hàng
    public string? Phone { get; set; }            // SĐT chính (đồng bộ Mobile/Tel)
    public string? Email { get; set; }            // Email
    // Bổ sung 1:1 theo Ser_Customer (idn.CarService.Common.Models.Ser_Customer)
    public string? Address { get; set; }          // Address — Số nhà, xã phường
    public string? TaxCode { get; set; }          // TaxCode — Mã số thuế
    public string? DealerCode { get; set; }       // DealerCode — Mã đại lý quản lý KH
    public string? Sex { get; set; }              // Sex — Giới tính ("0": Nữ, "1": Nam)
    public string? Tel { get; set; }              // Tel — Điện thoại cố định
    public string? Mobile { get; set; }           // Mobile — Di động
    public string? Fax { get; set; }              // Fax
    public string? Website { get; set; }          // Website
    public string? Bank { get; set; }             // Bank — Ngân hàng
    public string? BankAccountNo { get; set; }    // BankAccountNo — Số tài khoản
    public string? IsContact { get; set; } = "0"; // IsContact — Cờ KH là người liên lạc ("0"/"1")
    public string? Note { get; set; }             // Note — Ghi chú
    public string? ContName { get; set; }         // ContName — Người liên lạc
    public string? ContSex { get; set; }          // ContSex — Giới tính người liên lạc
    public string? ContAddress { get; set; }      // ContAddress — Địa chỉ người liên lạc
    public string? ContTel { get; set; }          // ContTel — ĐT người liên lạc
    public string? ContMobile { get; set; }       // ContMobile — Di động người liên lạc
    public string? ContFax { get; set; }          // ContFax — Fax người liên lạc
    public string? ContEmail { get; set; }        // ContEmail — Email người liên lạc
    public string? CusTypeID { get; set; }        // CusTypeID — Mã loại KH
    public string? CusTypeName { get; set; }      // CusTypeName — Tên loại KH
    public string? OrgTypeID { get; set; }        // OrgTypeID — Mã loại tổ chức
    public string? CusPersonType { get; set; }    // CusPersonType — Cá nhân / Tổ chức ("1"/"2")
    public string IsActive { get; set; } = "1";   // IsActive — Trạng thái hoạt động ("1"/"0")
    public DateTime? DOB { get; set; }            // DOB — Ngày sinh
    public string? SalesCusID { get; set; }       // SalesCusID — ID KH bên bán hàng
    public string? ProvinceCode { get; set; }     // ProvinceCode — Mã tỉnh/TP
    public string? ProvinceName { get; set; }     // ProvinceName — Tên tỉnh/TP
    public string? DistrictCode { get; set; }     // DistrictCode — Mã quận/huyện
    public string? DistrictName { get; set; }     // DistrictName — Tên quận/huyện
    public string? IDCardNo { get; set; }         // IDCardNo — CMND/CCCD
    public string? IsNormal { get; set; } = "0";  // IsNormal — Cờ KH vãng lai ("0"/"1")
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }        // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }  // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }          // LogLUBy — Người cập nhật cuối
    public List<Car> Cars { get; set; } = [];
}

public class Car : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Plate { get; set; } = "";       // PlateNo — Biển số xe
    public string? Vin { get; set; }              // FrameNo — Số khung (VIN)
    public string Model { get; set; } = "";       // ModelName — Tên model
    public int Year { get; set; }                 // ProductYear — Đời xe
    // Bổ sung 1:1 theo Ser_Car (idn.CarService.Common.Models.Ser_Car)
    public string? EngineNo { get; set; }         // EngineNo — Số máy
    public string? Color { get; set; }            // ColorCode — Mã màu xe
    public int CurrentKm { get; set; }            // CurrentKm — Số km hiện tại
    public int CustomerId { get; set; }           // CusID — FK khách hàng
    public string? DealerCode { get; set; }       // DealerCode — Mã đại lý
    public string? Note { get; set; }             // Note — Ghi chú
    public string? ModelID { get; set; }          // ModelID — ID model
    public string? ModelCode { get; set; }        // ModelCode — Mã model
    public string? TradeMarkCode { get; set; }    // TradeMarkCode — Mã hiệu xe
    public string? TradeMarkName { get; set; }    // TradeMarkName — Tên hiệu xe
    public DateTime? WarrantyRegistrationDate { get; set; } // Ngày đăng ký bảo hành
    public DateTime? WarrantyExpiresDate { get; set; }      // Ngày hết hạn bảo hành
    public DateTime? CusConfirmedWarrantyDate { get; set; } // Ngày KH xác nhận bảo hành
    public int? WarrantyKM { get; set; }          // WarrantyKM — Số KM giới hạn bảo hành
    public DateTime? DateBuyCar { get; set; }     // DateBuyCar — Ngày mua xe
    public string? SalesCarID { get; set; }       // SalesCarID — ID xe bên bán hàng
    public string? InsNo { get; set; }            // InsNo — Mã hãng bảo hiểm gắn xe
    public string? InsName { get; set; }          // InsName — Tên hãng bảo hiểm
    public string? InsAddress { get; set; }       // InsAddress — Địa chỉ hãng bảo hiểm
    public string? InsPhone { get; set; }         // InsPhone — SĐT hãng bảo hiểm
    public string? InsTaxCode { get; set; }       // InsTaxCode — MST hãng bảo hiểm
    public DateTime? InsStartDate { get; set; }   // InsStartDate — Ngày bắt đầu BH
    public DateTime? InsFinishedDate { get; set; }// InsFinishedDate — Ngày hết hạn BH
    public string? InsContractNo { get; set; }    // InsContractNo — Số hợp đồng BH
    public string IsActive { get; set; } = "1";   // IsActive — Trạng thái xe ("1"/"0")
    public string? MemberCarID { get; set; }      // MemberCarID — ID xe hội viên MBS
    public string? BatteryNo { get; set; }        // BatteryNo — Mã bình ắc quy
    public string? SerialNo { get; set; }         // SerialNo — Số serial
    public DateTime? CurrentServiceDate { get; set; } // Ngày bảo dưỡng gần nhất
    public string? PlateColorCode { get; set; }   // PlateColorCode — Mã màu biển số
    public string FlagPlateNo { get; set; } = "1";// FlagPlateNo — 0: Không biển (ĐL+VIN), 1: Có biển
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public string? CreatedBy { get; set; }
    public DateTime? LogLUDateTime { get; set; }
    public string? LogLUBy { get; set; }
    public Customer Customer { get; set; } = null!;
}

/// <summary>Lệnh sửa chữa (Repair Order — Ser_RO) — chứng từ trung tâm.</summary>
public class RepairOrder : IOrgOwned
{
    public int Id { get; set; }                   // ROID — ID báo giá/lệnh SC
    public Guid OrgId { get; set; }
    public string Code { get; set; } = "";        // RONo — Số báo giá/lệnh SC
    public int CarId { get; set; }                // CarID — FK xe
    public int CustomerId { get; set; }           // CusID — FK khách hàng
    public ROStatus Status { get; set; } = ROStatus.Created; // Status — Trạng thái RO
    public int Odometer { get; set; }             // Km — Số km vào xưởng
    public string? IntakeNote { get; set; }       // CarStatus — Tình trạng xe khi nhận
    public string? CustomerRequest { get; set; }  // CusRequest — Yêu cầu của khách hàng
    public string? ServiceAdvisor { get; set; }   // Assistant — Cố vấn dịch vụ tiếp nhận
    public string? Technician { get; set; }       // Engineer — Kỹ thuật viên phụ trách
    public DateTime? ExpectedDelivery { get; set; } // PlanedDeliveryDate — Ngày hẹn trả xe
    public string CreatedBy { get; set; } = "";   // Creator — CVDV lập phiếu
    public DateTime CreatedAt { get; set; } = DateTime.Now; // CreatedDate — Thời gian tạo
    public DateTime? IntakeAt { get; set; }       // CheckInDate — Thời điểm xe vào xưởng
    public DateTime? FinishedAt { get; set; }     // ActualDeliveryDate — Ngày giao xe thực tế

    // ===== Bổ sung 1:1 cột nghiệp vụ từ idn.CarService.Common.Models.Ser_RO =====
    public string? DealerCode { get; set; }       // DealerCode — Mã đại lý
    public string FlagPause { get; set; } = "0";  // FlagPause — Cờ tạm dừng ("0"/"1")
    public string? Remark { get; set; }           // Remark — Ghi chú chung
    public string? SRPDDHRemark { get; set; }     // SRPDDHRemark — Ghi chú thay đổi ngày dự kiến GX
    public string? QA { get; set; }               // QA — Nhân viên KCS kiểm tra chất lượng
    public string? Operator { get; set; }         // Operator — Nhân viên điều phối
    public string? QuanDoc { get; set; }          // QuanDoc — Quản đốc xưởng
    // Snapshot khách hàng & xe trên chứng từ RO
    public string? CusName { get; set; }          // CusName — Tên KH trên RO
    public string? CusAddress { get; set; }       // CusAddress — Địa chỉ KH trên RO
    public string? CusTel { get; set; }           // CusTel — SĐT cố định KH trên RO
    public string? CusMobile { get; set; }        // CusMobile — Di động KH trên RO
    public string? CusTaxCode { get; set; }       // CusTaxCode — MST KH trên RO
    public string? CusTypeID { get; set; }        // CusTypeID — Loại KH
    public string? IDCardNo { get; set; }         // IDCardNo — CCCD/CMND
    public string? PlateNo { get; set; }          // PlateNo — Biển số snapshot trên RO
    public string? FrameNo { get; set; }          // FrameNo — Số khung snapshot trên RO
    public string? EngineNo { get; set; }         // EngineNo — Số máy snapshot trên RO
    public string? ColorCode { get; set; }        // ColorCode — Màu xe snapshot
    public string? TradeMarkCode { get; set; }    // TradeMarkCode — Hiệu xe snapshot
    public string? TradeMarkName { get; set; }    // TradeMarkName — Tên hiệu xe snapshot
    public string? ModelID { get; set; }          // ModelID — ID model snapshot
    public string? ModelCode { get; set; }        // ModelCode — Mã model snapshot
    public string? ModelName { get; set; }        // ModelName — Tên model snapshot
    public string? BatteryNo { get; set; }        // BatteryNo — Mã bình ắc quy
    public string? SerialNo { get; set; }         // SerialNo — Số serial
    // Mốc thời gian & tiến độ sửa chữa
    public DateTime? ScheduleDate { get; set; }   // ScheduleDate — Ngày hẹn
    public DateTime? StartDate { get; set; }      // StartDate — Bắt đầu sửa chữa
    public DateTime? FinishedDate { get; set; }   // FinishedDate — Kết thúc sửa chữa (RPRD)
    public DateTime? CheckEndDate { get; set; }   // CheckEndDate — Kiểm tra cuối cùng (CEND)
    public decimal? PlanedDuration { get; set; }  // PlanedDuration — Thời gian SC dự kiến (giờ)
    public decimal? TotalActHours { get; set; }   // TotalActHours — Tổng giờ công thực tế
    // Các cờ nghiệp vụ RO
    public string CusWaiting { get; set; } = "0";       // Cờ KH chờ tại xưởng
    public string CarWashRequested { get; set; } = "0"; // Cờ yêu cầu rửa xe
    public string UseSHPart { get; set; } = "0";        // Cờ KH lấy phụ tùng cũ
    public string PayByCard { get; set; } = "0";        // Cờ thanh toán bằng thẻ
    public string IsReRepair { get; set; } = "0";       // Cờ phản tu
    public string IsCusPaymentAll { get; set; } = "0";  // Cờ KH thanh toán hết
    public string FlagOnlyPoint { get; set; } = "0";    // Cờ chỉ tích điểm
    public string FlagBackLSC { get; set; } = "0";      // Cờ lùi LSC
    // Nhắc bảo dưỡng (bắt buộc trước khi PAID trong SerROController.UpdateStatusToPaidDL)
    public DateTime? ReminderMaintanceDate { get; set; }// Ngày nhắc bảo dưỡng kế tiếp
    public int? ReminderMaintanceKm { get; set; }       // Số KM nhắc bảo dưỡng kế tiếp
    public string? WorkDoneSoon { get; set; }           // Công việc cần làm sớm
    public string? ROType { get; set; }                 // Loại BG (null hoặc "PDI")
    public string? TermsOfRepair { get; set; }          // Điều khoản sửa chữa
    public string? LevelOfInspection { get; set; }      // Phân cấp kiểm tra (bắt buộc ở UpdateRODL)
    public string? FuelLevel { get; set; }              // Mức nhiên liệu lúc nhận xe: E, 1/4, 1/2, 3/4, F
    public string? ReceptionChecklist { get; set; }     // Các mục đã kiểm lúc nhận xe, cách nhau dấu phẩy
    // Bảo hiểm trên RO
    public string? InsNo { get; set; }                  // Mã hãng bảo hiểm
    public string? InsName { get; set; }                // Tên hãng bảo hiểm
    public string? InsAddress { get; set; }             // Địa chỉ hãng bảo hiểm
    public string? InsPhone { get; set; }               // SĐT hãng bảo hiểm
    public string? InsTaxCode { get; set; }             // MST hãng bảo hiểm
    public decimal InsuranceMienThuong { get; set; }    // Miễn thường (>=0)
    public decimal InsuranceCheTai { get; set; }        // Chế tài (>=0)
    public decimal InsuranceDeductible { get; set; }    // Tổng Miễn thường + Chế tài
    // Chứng từ liên kết & Audit
    public string? InvoiceBy { get; set; }              // Người lập quyết toán
    public string? AdvisoryCode { get; set; }           // Mã tư vấn
    public string? AdvisoryPhone { get; set; }          // SĐT tư vấn
    public string? StockOutOrderID { get; set; }        // ID phiếu yêu cầu xuất kho
    public string? ROWID { get; set; }                  // ID báo cáo bảo hành
    public string? AppId { get; set; }                  // ID cuộc hẹn
    public string? ReceptionFNo { get; set; }           // Số phiếu tiếp nhận
    public string? DlrPDIReqNo { get; set; }            // Số yêu cầu PDI
    public DateTime? WarrantyRegistrationDate { get; set; } // WarrantyRegistrationDate — Ngày đăng ký BH trên RO
    public DateTime? WarrantyExpiresDate { get; set; }      // WarrantyExpiresDate — Ngày hết hạn BH trên RO
    public int? WarrantyKM { get; set; }                    // WarrantyKM — Số KM giới hạn BH trên RO
    public DateTime? ModifyDate { get; set; }           // Ngày sửa cuối
    public string? ModifyBy { get; set; }               // Người sửa cuối
    public string? ROCreateBy { get; set; }             // Người lập lệnh SC (HRO)
    public DateTime? ROCreateDate { get; set; }         // Ngày lập lệnh SC (HRO)
    public DateTime? PaidCreatedDate { get; set; }      // Ngày thanh toán/quyết toán
    public DateTime? RejectDate { get; set; }           // Ngày hủy lệnh SC
    public string? RejectNote { get; set; }             // Lý do hủy lệnh SC
    // Giảm giá, thẻ hội viên MBS & điểm
    public decimal AmountFromMC { get; set; }           // Tiền sử dụng từ thẻ hội viên
    public decimal AmountDiscountOther { get; set; }    // Giảm giá khác
    public string? CardNo { get; set; }                 // Số thẻ
    public string? MemberNo { get; set; }               // Mã hội viên MBS
    public string? CardNoInv { get; set; }              // Số thẻ trên quyết toán
    public string? CardTypeInv { get; set; }            // Hạng thẻ hiện tại
    public string? CardTypeExpectInv { get; set; }      // Hạng thẻ dự kiến sau tích
    public decimal PointTotal { get; set; }             // Tổng điểm tích
    public decimal PointEndInv { get; set; }            // Điểm cuối kỳ quyết toán
    public decimal AmountEndInv { get; set; }           // Giá trị tiêu dùng còn lại
    public decimal PointRankTotalInv { get; set; }      // Tổng điểm xét hạng
    public decimal PointConsumptionPrm { get; set; }    // Điểm tiêu dùng KMDV
    public decimal PointVoucher { get; set; }           // Điểm sử dụng Voucher

    // Tích hợp HĐĐT: khi quyết toán (PAID) tự đẩy hóa đơn sang MiniTVAN → lên cơ quan thuế.
    public string? EInvoiceCode { get; set; }      // mã tra cứu CQT cấp
    public string? EInvoiceStatus { get; set; }    // Accepted / Rejected / Error
    public string? EInvoiceError { get; set; }
    public DateTime? EInvoiceAt { get; set; }
    // Bồi thường bảo hiểm (tích hợp MiniInsurance) khi xe còn BH sửa sau tai nạn
    public string? InsuranceClaimCode { get; set; }
    public string? InsuranceClaimStatus { get; set; }
    // Điểm thưởng khách hàng thân thiết khi quyết toán (tích hợp MiniLoyalty)
    public string? LoyaltyInfo { get; set; }

    public Car Car { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public List<RepairLine> Lines { get; set; } = [];

    public decimal Total => Lines.Sum(l => l.Amount);
    public decimal LaborTotal => Lines.Where(l => l.Type == LineType.Labor).Sum(l => l.Amount);
    public decimal PartTotal => Lines.Where(l => l.Type == LineType.Part).Sum(l => l.Amount);
    public decimal TotalAfterVat => Lines.Sum(l => l.AfterVatAmount);
}

public class RepairLine : IOrgOwned
{
    public int Id { get; set; }                   // ItemID — ID bản ghi dòng công việc/phụ tùng
    public Guid OrgId { get; set; }
    public int ROId { get; set; }                 // ROID — FK RO
    public LineType Type { get; set; }            // Labor (Ser_ROServiceItems) / Part (Ser_ROPartItems)
    public string Name { get; set; } = "";        // SerName / VieName — Tên công việc / phụ tùng
    public decimal Quantity { get; set; } = 1;    // Quantity — Số lượng (Part) / SL (Labor)
    public decimal UnitPrice { get; set; }        // Price — Đơn giá trước VAT
    public int? PartId { get; set; }              // PartID — FK kho phụ tùng
    // Bổ sung 1:1 theo Ser_ROServiceItems & Ser_ROPartItems
    public string? ItemCode { get; set; }         // SerCode / PartCode — Mã công việc / Mã phụ tùng
    public string? EngName { get; set; }          // EngName — Tên tiếng Anh phụ tùng
    public string? Unit { get; set; }             // Unit — Đơn vị tính
    public string? SerId { get; set; }            // SerID — ID công việc master
    public decimal StdManHour { get; set; } = 1;  // StdManHour — Giờ định mức master
    public decimal ActManHour { get; set; } = 1;  // ActManHour — Giờ định mức theo BG
    public decimal Factor { get; set; } = 1;      // Factor — Hệ số giá (mặc định 1)
    public decimal VAT { get; set; } = 0;         // VAT — Thuế suất VAT (%)
    public decimal Need { get; set; } = 1;        // Need — Số lượng cần (= Quantity)
    public string? Note { get; set; }             // Note — Ghi chú
    public string? Remark { get; set; }           // Remark — Diễn giải
    public string? ROType { get; set; }           // ROType — SCC/BDD/SCD/SCS/PDI/SPK
    public string ExpenseType { get; set; } = "ROREPAIR"; // ROREPAIR/ROWARRANTY/ROINSURANCE/LOCAL
    public string? WarrantyStatus { get; set; }   // WarrantyStatus — Trạng thái bảo hành
    public decimal InsurancePrice { get; set; }   // InsurancePrice — Giá bảo hiểm chi trả
    public string? CamMarketingNo { get; set; }   // CamMarketingNo — Mã chiến dịch HTC
    public string? CamId { get; set; }            // CamID — ID chiến dịch đại lý
    public string? PartPriceId { get; set; }      // PartPriceID — ID bảng giá phụ tùng
    public decimal SIPPPrice { get; set; }        // SIPPPrice — Giá theo bảng giá
    public decimal InventoryQuantity { get; set; }// InventoryQuantity — Số lượng tồn kho
    public string? EngineerId { get; set; }       // EngineerID — ID kỹ thuật viên
    public string? EngineerName { get; set; }     // EngineerName — Tên kỹ thuật viên
    public string? GroupRId { get; set; }         // GroupRID — ID tổ kỹ thuật
    public string? GroupRName { get; set; }       // GroupRName — Tên tổ kỹ thuật
    public string Status { get; set; } = "0";     // Status — Trạng thái công việc ("0": chưa xong, "1": OK)
    public string FlagAccrual { get; set; } = "0";// FlagAccrual — Cờ phát sinh
    public string FlagInTST { get; set; } = "0";  // FlagInTST — Cờ phụ tùng TST
    public string FlagAccessory { get; set; } = "0"; // FlagAccessory — Cờ phụ kiện (chỉ "1" khi có CV SPK)
    public string FlagPTC { get; set; } = "0";    // FlagPTC — Cờ phụ tùng chính (bắt buộc đúng 1 khi ROWARRANTY)
    public string FlagWarranty { get; set; } = "0"; // FlagWarranty — Cờ công việc bảo hành
    public string? TypeName { get; set; }         // TypeName — Tên loại
    public string? NguyenNhan { get; set; }       // NguyenNhan — Nguyên nhân hư hỏng
    public string? Result { get; set; }           // Result — Kết quả kiểm tra/sửa chữa
    public DateTime? QcAt { get; set; }           // Thời điểm đánh dấu "Đạt QC" (null = chưa đạt)
    public string? QcBy { get; set; }             // Người đánh dấu "Đạt QC"

    public decimal Amount => Quantity * UnitPrice;
    public decimal BeforeVatAmount => Type == LineType.Labor
        ? UnitPrice * Factor
        : Quantity * UnitPrice * Factor;
    public decimal VatAmount => BeforeVatAmount * (VAT / 100m);
    public decimal AfterVatAmount => BeforeVatAmount + VatAmount;
    public RepairOrder RO { get; set; } = null!;
}

// ===== TỒN KHO / XUẤT KHO (Ser_Car_Inv_*) =====
/// <summary>Phụ tùng (master — port 1:1 Ser_MST_Part 43 cột nghiệp vụ) + tồn kho hiện có.</summary>
public class Part : IOrgOwned
{
    public int Id { get; set; }                   // PartID — ID phụ tùng
    public Guid OrgId { get; set; }
    public string Code { get; set; } = "";        // PartCode — Mã phụ tùng
    public string Name { get; set; } = "";        // VieName — Tên tiếng Việt phụ tùng
    public string Unit { get; set; } = "cái";     // Unit — Đơn vị tính
    public decimal Price { get; set; }            // Price — Giá bán lẻ niêm yết
    public int OnHand { get; set; }               // InStockQuantity (int) — Tồn kho hiện có
    public int MinStock { get; set; } = 5;        // MinQuantity (int) — Định mức cảnh báo tối thiểu

    // ===== Bổ sung 1:1 cột nghiệp vụ từ idn.CarService.Common.Models.Ser_MST_Part =====
    public string? DealerCode { get; set; }       // DealerCode — Mã đại lý quản lý
    public string? PartGroupID { get; set; }      // PartGroupID — Mã nhóm vật tư / phụ tùng
    public string? PartGroupName { get; set; }    // PartGroupName — Tên nhóm vật tư
    public string? GroupName { get; set; }        // GroupName — Tên nhóm hiển thị
    public string? PartTypeID { get; set; }       // PartTypeID — Mã loại hàng
    public string? PartTypeName { get; set; }     // PartTypeName — Tên loại hàng
    public string? TypeName { get; set; }         // TypeName — Tên loại hiển thị
    public string? EngName { get; set; }          // EngName — Tên tiếng Anh phụ tùng
    public string? Note { get; set; }             // Note — Ghi chú
    public string? Location { get; set; }         // Location — Vị trí lưu kho
    public decimal VAT { get; set; } = 10;        // VAT — Thuế suất VAT (%) [0..100]
    public decimal Quantity { get; set; }         // Quantity — Số lượng tồn (decimal chính xác)
    public decimal MinQuantity { get; set; } = 5; // MinQuantity — Số lượng tối thiểu
    public decimal Cost { get; set; }             // Cost — Giá nhập / giá vốn
    public string? Model { get; set; }            // Model — Dòng xe áp dụng
    public string IsActive { get; set; } = "1";   // IsActive — Trạng thái hoạt động ("1"/"0")
    public string FreqUsed { get; set; } = "0";   // FreqUsed — Cờ phụ tùng hay sử dụng ("1"/"0")
    public string? CusDebt { get; set; }          // CusDebt — Công nợ / ghi nhận KH
    public string FlagInTST { get; set; } = "0";  // FlagInTST — Cờ phụ tùng chính hãng TST ("1": cấm xóa & khóa VAT trên báo giá)
    public decimal Factor { get; set; } = 1;      // Factor — Hệ số giá
    public decimal InStockQuantity { get; set; }  // InStockQuantity — SL tồn kho khả dụng
    public decimal InShipmentQuantity { get; set; } // InShipmentQuantity — SL đang giao
    public decimal CouldUseQuantity { get; set; } // CouldUseQuantity — SL có thể xuất dùng
    public decimal InventoryQuantity { get; set; }// InventoryQuantity — SL tồn kho tổng
    public string? BalanceLocationId { get; set; }// BalanceLocationId — ID vị trí cân đối tồn
    public string? BalanceLocationCode { get; set; } // BalanceLocationCode — Mã vị trí tồn
    public string? LocationId { get; set; }       // LocationId — ID vị trí kho
    public string? LocationCode { get; set; }     // LocationCode — Mã vị trí kho
    public string? PartPriceID { get; set; }      // PartPriceID — ID bảng giá phụ tùng
    public decimal PriceEffect { get; set; }      // PriceEffect — Giá hãng hiệu lực
    public decimal PriceEffectTmp { get; set; }   // PriceEffectTmp — Giá hãng tạm tính
    public string? TSTPartCode { get; set; }      // TSTPartCode — Mã phụ tùng TST chuẩn
    public decimal TSTPrice { get; set; }         // TSTPrice — Giá bán NY từ TST hiện tại
    public decimal TSTPriceBefore { get; set; }   // TSTPriceBefore — Giá bán NY từ TST gần nhất
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }        // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }  // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }          // LogLUBy — Người cập nhật cuối

    public bool LowStock => OnHand <= MinStock;
    public decimal StockValue => OnHand * Cost;   // theo giá vốn
}

/// <summary>Phiếu xuất kho — giảm tồn, gắn với RO nếu xuất cho sửa chữa.</summary>
public class StockOut : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Code { get; set; } = "";
    public int PartId { get; set; }
    public string PartName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public int? ROId { get; set; }
    public string? ROCode { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public decimal Amount => Quantity * UnitPrice;
}

/// <summary>Thanh toán / quyết toán RO.</summary>
public enum PayMethod { Cash = 0, Transfer = 1, Card = 2 }
public class Payment : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ROId { get; set; }
    public string ROCode { get; set; } = "";
    public decimal Amount { get; set; }
    public PayMethod Method { get; set; }
    public string? Note { get; set; }
    /// <summary>Lần thu thứ mấy của lệnh. Duy nhất theo lệnh trên DB, chặn hai phiếu thu cùng lúc; phiếu cũ để trống.</summary>
    public int? SettleNo { get; set; }
    public DateTime PaidAt { get; set; } = DateTime.Now;
}
