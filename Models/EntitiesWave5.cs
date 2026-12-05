using System.Text.Json.Serialization;

namespace MiniService.Models;

/// <summary>
/// Loại công việc dịch vụ — port 1:1 idn.CarService.Common.Models.Ser_Mst_ServiceType (7 cột nghiệp vụ).
/// Nguồn canonical: SerMSTServiceController.cs &amp; BizCarSv.Master.cs.
/// </summary>
public class SerMstServiceType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TypeID { get; set; } = "";              // TypeID — Mã loại công việc
    public string? DealerCode { get; set; }               // DealerCode — Mã đại lý
    public string TypeName { get; set; } = "";            // TypeName — Tên loại công việc
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLuBy { get; set; }                  // LogLuBy — Người cập nhật cuối
}

/// <summary>
/// Chiến dịch dịch vụ / triệu hồi — port 1:1 idn.CarService.Common.Models.Ser_Campaign (12 cột nghiệp vụ).
/// Nguồn canonical: SerCampaignController.cs &amp; BizCarSv.Service.cs.
/// </summary>
public class SerCampaign : IOrgOwned
{
    public int Id { get; set; }                           // CamID — ID chiến dịch
    public Guid OrgId { get; set; }
    public string CamNo { get; set; } = "";               // CamNo — Mã chiến dịch (tối đa 20 ký tự, viết hoa)
    public string CamName { get; set; } = "";             // CamName — Tên chiến dịch
    public DateTime StartDate { get; set; } = DateTime.Now; // StartDate — Ngày bắt đầu
    public DateTime FinishedDate { get; set; } = DateTime.Now.AddMonths(1); // FinishedDate — Ngày kết thúc
    public string? Note { get; set; }                     // Note — Ghi chú (tối đa 500 ký tự)
    public string? DealerCode { get; set; }               // DealerCode — Mã đại lý
    public string IsActive { get; set; } = "1";           // IsActive — Hoạt động ("1"/"0")
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối

    public List<SerCamContact> Contacts { get; set; } = [];
}

/// <summary>
/// Danh sách khách hàng/xe liên hệ chiến dịch — port 1:1 idn.CarService.Common.Models.Ser_CamContact (19 cột nghiệp vụ).
/// Nguồn canonical: SerCampaignController.cs.
/// </summary>
public class SerCamContact : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int CamId { get; set; }                        // CamID — FK SerCampaign.Id
    public int? CusID { get; set; }                       // CusID — ID khách hàng
    public int CarID { get; set; }                        // CarID — ID xe (bắt buộc)
    public string? CusName { get; set; }                  // CusName — Tên khách hàng
    public string? Tel { get; set; }                      // Tel — Điện thoại bàn
    public string? Mobile { get; set; }                   // Mobile — Di động
    public string? Email { get; set; }                    // Email — Email
    public string? Address { get; set; }                  // Address — Địa chỉ
    public string? ContName { get; set; }                 // ContName — Họ tên người liên hệ
    public string? ContTel { get; set; }                  // ContTel — SĐT người liên hệ
    public string? ContMobile { get; set; }               // ContMobile — Di động người liên hệ
    public string? ContEmail { get; set; }                // ContEmail — Email người liên hệ
    public string? PlateNo { get; set; }                  // PlateNo — Biển số xe
    public string? TradeMarkCode { get; set; }            // TradeMarkCode — Hiệu xe
    public string? ModelName { get; set; }                // ModelName — Model xe
    public DateTime? ContactDate { get; set; }            // ContactDate — Ngày liên hệ (bắt buộc nếu Status="1")
    public string Status { get; set; } = "0";             // Status — Tình trạng ("1" Đã liên hệ / "0" Chưa liên hệ)
    public string? NewStatus { get; set; }                // NewStatus — Tình trạng mới
    public string? Remark { get; set; }                   // Remark — Ghi chú

    [JsonIgnore]
    public SerCampaign? Campaign { get; set; }
}

/// <summary>
/// Bản tin kỹ thuật HQ — port 1:1 idn.CarService.Common.Models.Btl_Bulletin (18 cột nghiệp vụ).
/// Nguồn canonical: BtlBulletinController.cs &amp; BizCarSv.Bulletin.cs.
/// </summary>
public class BtlBulletin : IOrgOwned
{
    public int Id { get; set; }                           // BulletinID — ID bản tin
    public Guid OrgId { get; set; }
    public string BulletinNo { get; set; } = "";          // BulletinNo — Số bản tin
    public string BulletinNoHMC { get; set; } = "";       // BulletinNoHMC — Số bản tin HMC
    public DateTime CreateDate { get; set; } = DateTime.Now; // CreateDate — Ngày tạo
    public DateTime? DateExpired { get; set; }            // DateExpired — Ngày hết hạn bản tin
    public string? FileNameAttachment { get; set; }       // FileNameAttachment — Tên file đính kèm
    public string? FileAttachmentBase64 { get; set; }     // FileAttachment — Nội dung file đính kèm (Base64)
    public string IsActive { get; set; } = "1";           // IsActive — Trạng thái hiệu lực ("1"/"0")
    public string Status { get; set; } = "P";             // Status — Trạng thái ("P"/"F")
    public string? Remark { get; set; }                   // Remark — Ghi chú / mô tả
    public string? UserCreate { get; set; }               // UserCreate — Người tạo hiển thị
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo hệ thống
    public string? CreatedBy { get; set; }                // CreatedBy — Tài khoản tạo
    public string? VinNo { get; set; }                    // VinNo — Số VIN đại diện
    public string? PartCode { get; set; }                 // PartCode — Mã phụ tùng đại diện
    public string? PartName { get; set; }                 // PartName — Tên phụ tùng đại diện
    public string? SerCode { get; set; }                  // SerCode — Mã công việc đại diện
    public string? SerName { get; set; }                  // SerName — Tên công việc đại diện

    public List<BtlBulletinDtl> Details { get; set; } = [];
    public List<BtlBulletinVIN> VINs { get; set; } = [];
}

/// <summary>
/// Chi tiết công việc &amp; phụ tùng của Bản tin kỹ thuật — port 1:1 Btl_BulletinDtl (8 cột nghiệp vụ).
/// Nguồn canonical: BtlBulletinController.cs.
/// </summary>
public class BtlBulletinDtl : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int BulletinId { get; set; }                   // BulletinID — FK BtlBulletin.Id
    public string? BulletinNo { get; set; }               // BulletinNo — Số bản tin
    public string? BulletinNoHMC { get; set; }            // BulletinNoHMC — Số bản tin HMC
    public DateTime? DateExpired { get; set; }            // DateExpired — Hạn bản tin
    public string SerCode { get; set; } = "";             // SerCode — Mã công việc (bắt buộc)
    public string? SerName { get; set; }                  // SerName — Tên công việc
    public string? PartCode { get; set; }                 // PartCode — Mã phụ tùng
    public string? PartName { get; set; }                 // PartName — Tên phụ tùng

    [JsonIgnore]
    public BtlBulletin? Bulletin { get; set; }
}

/// <summary>
/// Danh sách VIN áp dụng Bản tin kỹ thuật — port 1:1 Btl_Bulletin_VIN (5 cột nghiệp vụ).
/// Nguồn canonical: BtlBulletinController.cs &amp; BizCarSv.Bulletin.cs.
/// </summary>
public class BtlBulletinVIN : IOrgOwned
{
    public int Id { get; set; }                           // IDDetail — ID bản ghi VIN
    public Guid OrgId { get; set; }
    public int BulletinId { get; set; }                   // BulletinID — FK BtlBulletin.Id
    public string VinNo { get; set; } = "";               // VinNo — Số VIN (17 ký tự chữ/số viết hoa)
    public string? DealerCode { get; set; }               // DealerCode — Đại lý thực hiện
    public string Status { get; set; } = "P";             // Status — "P" (Chưa thực hiện) / "F" (Đã thực hiện)

    [JsonIgnore]
    public BtlBulletin? Bulletin { get; set; }
}

/// <summary>
/// Phiếu thanh toán / xuất trả Nhà cung cấp — port 1:1 idn.CarService.Common.Models.Ser_SupplierPayment (18 cột nghiệp vụ).
/// Nguồn canonical: SerSupplierPaymentController.cs &amp; BizCarSv.Inventory.StockOut.cs.
/// </summary>
public class SerSupplierPayment : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string SupplierPaymentNo { get; set; } = "";   // SupplierPaymentNo — Số phiếu xuất trả NCC (PTN-<Dealer>-<yyMMdd>-<001>)
    public string SupplierID { get; set; } = "";          // SupplierID — ID nhà cung cấp
    public string? SupplierName { get; set; }             // SupplierName — Tên nhà cung cấp
    public string? Address { get; set; }                  // Address — Địa chỉ NCC
    public string? DealerCode { get; set; }               // DealerCode — Mã đại lý
    public DateTime CreateDTime { get; set; } = DateTime.Now; // CreateDTime — Ngày tạo
    public DateTime? PaymentDTime { get; set; }           // PaymentDTime — Ngày xuất kho/thanh toán
    public string SupplierPaymentStatus { get; set; } = "P"; // SupplierPaymentStatus — "P" (Mới tạo) / "A" (Đã duyệt)
    public string? Description { get; set; }              // Description — Mô tả
    public string? CreateBy { get; set; }                 // CreateBy — Người tạo
    public string? LogLUBy { get; set; }                  // LogLUBy — Người thao tác cuối
    public DateTime? LogLUDTime { get; set; }             // LogLUDTime — Ngày thao tác cuối
    public DateTime? ApprDTime { get; set; }              // ApprDTime — Thời điểm duyệt
    public string? ApprBy { get; set; }                   // ApprBy — Người duyệt
    public string? PaymentBy { get; set; }                // PaymentBy — Người xuất kho/chi
    public string? PaymentType { get; set; }              // PaymentType — Loại YC xuất
    public string? TSTRequestNo { get; set; }             // TSTRequestNo — Số yêu cầu xuất NCC (TST)
    public string? OrderPartNo { get; set; }              // OrderPartNo — Số đơn hàng liên quan

    public string SupplierPaymentStatusName => SupplierPaymentStatus == "A" ? "Đã duyệt" : "Mới tạo";
    public List<SerSupplierPaymentDtl> Details { get; set; } = [];
}

/// <summary>
/// Chi tiết phiếu xuất trả Nhà cung cấp — port 1:1 idn.CarService.Common.Models.Ser_SupplierPaymentDtl (18 cột nghiệp vụ).
/// Nguồn canonical: SerSupplierPaymentController.cs &amp; BizCarSv.Inventory.StockOut.cs.
/// </summary>
public class SerSupplierPaymentDtl : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int SupplierPaymentId { get; set; }            // FK SerSupplierPayment.Id
    public string SupplierPaymentNo { get; set; } = "";   // SupplierPaymentNo — Số phiếu xuất trả NCC
    public int PartID { get; set; }                       // PartID — ID phụ tùng
    public string? PartCode { get; set; }                 // PartCode — Mã phụ tùng
    public string? VieName { get; set; }                  // VieName — Tên phụ tùng
    public string? Unit { get; set; }                     // Unit — Đơn vị tính
    public int StockInID { get; set; }                    // StockInID — ID phiếu nhập kho
    public string StockInNo { get; set; } = "";           // StockInNo — Số phiếu nhập kho
    public decimal QtyPay { get; set; }                   // QtyPay — Số lượng trả
    public decimal Price { get; set; }                    // Price — Đơn giá nhập
    public decimal VAT { get; set; }                      // VAT — Thuế VAT (%)
    public decimal PriceAfterVAT { get; set; }            // PriceAfterVAT — Thành tiền sau VAT
    public decimal QtyInventory { get; set; }             // QtyInventory — Tồn kho tại thời điểm lập
    public string? LocationID { get; set; }               // LocationID — ID vị trí xuất
    public string? LocationCode { get; set; }             // LocationCode — Mã vị trí xuất
    public string? LocationName { get; set; }             // LocationName — Tên vị trí xuất
    public string SupplierPaymentDtlStatus { get; set; } = "P"; // SupplierPaymentDtlStatus — Trạng thái chi tiết ("P"/"A")
    public DateTime? LogLUDTime { get; set; }             // LogLUDTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối

    [JsonIgnore]
    public SerSupplierPayment? Payment { get; set; }
}
