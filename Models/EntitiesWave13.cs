using System.Text.Json.Serialization;

namespace MiniService.Models;

/// <summary>
/// Phiếu thu / chi công nợ (KH, Bảo hiểm, NCC) — port 1:1 Ser_Payment (16 cột nghiệp vụ).
/// Nguồn canonical: SerCusDebitPaymentController.cs, SerInsuranceDebitPaymentController.cs, SerSupplierDebitPaymentController.cs, SerPaymentController.cs &amp; BizCarSv.Master.cs.
/// </summary>
public class SerPayment : IOrgOwned
{
    public int Id { get; set; }                                 // PaymentID — ID phiếu thu/chi
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";                // DealerCode — Mã đại lý
    public int? CusID { get; set; }                             // CusID — FK khách hàng
    public string? InsNo { get; set; }                          // InsNo — Mã hãng bảo hiểm
    public int? SupplierID { get; set; }                        // SupplierID — FK nhà cung cấp
    public string PaymentNo { get; set; } = "";                 // PaymentNo — Số phiếu thu/chi (PT-<Dealer>-<yyMMdd>-<001>)
    public string PaymentType { get; set; } = "1";              // PaymentType — "1": Khách hàng, "2": Bảo hiểm, "3": Nhà cung cấp
    public decimal PaymentAmount { get; set; }                  // PaymentAmount — Số tiền thanh toán
    public string? PayPersonName { get; set; }                  // PayPersonName — Người nộp/nhận tiền (tối đa 100 ký tự)
    public string? PayPersonIDCardNo { get; set; }              // PayPersonIDCardNo — CCCD/CMND (tối đa 50 ký tự)
    public DateTime PayDate { get; set; } = DateTime.Now;       // PayDate — Ngày thanh toán
    public string? Note { get; set; }                           // Note — Ghi chú / Lý do thu chi
    public DateTime CreatedDate { get; set; } = DateTime.Now;   // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                      // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }                // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối
    public DateTime? CancelledAt { get; set; }                  // Thời điểm hủy phiếu; phiếu hủy bị bộ lọc chung ẩn đi
    public string? CancelledBy { get; set; }                    // Người hủy phiếu

    public List<SerPaymentDetail> Details { get; set; } = [];
}

/// <summary>
/// Chi tiết phân bổ phiếu thu/chi vào từng dòng công nợ — port 1:1 Ser_PaymentDetail (6 cột nghiệp vụ).
/// Nguồn canonical: BizCarSv.Master.cs (Ser_Payment_Create_DL).
/// </summary>
public class SerPaymentDetail : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";                // DealerCode — Mã đại lý
    public int CusDebitID { get; set; }                         // CusDebitID — FK công nợ (Ser_CusDebit)
    public int PaymentID { get; set; }                          // PaymentID — FK phiếu thu/chi (Ser_Payment)
    public decimal PaymentDetailAmount { get; set; }            // PaymentDetailAmount — Số tiền phân bổ cho dòng nợ
    public DateTime? LogLUDateTime { get; set; }                // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối

    [JsonIgnore]
    public SerPayment Payment { get; set; } = null!;
}

/// <summary>
/// Phân nhóm vật tư phụ tùng TST — port 1:1 TST_Mst_PartType (5 cột nghiệp vụ).
/// Nguồn canonical: TSTMstPartTypeController.cs &amp; TST_Mst_PartType.cs.
/// </summary>
public class TSTMstPartType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TypeCode { get; set; } = "";                  // TypeCode — Mã phân nhóm vật tư TST
    public string TypeName { get; set; } = "";                  // TypeName — Tên phân nhóm vật tư TST
    public string FlagActive { get; set; } = "1";               // FlagActive — Trạng thái hoạt động ("1"/"0")
    public DateTime? LogLUDTime { get; set; }                   // LogLUDTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Nhóm vật tư phụ tùng TST — port 1:1 TST_Mst_PartGroup (5 cột nghiệp vụ).
/// Nguồn canonical: TSTMstPartGroupController.cs &amp; TST_Mst_PartGroup.cs.
/// </summary>
public class TSTMstPartGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";                 // GroupCode — Mã nhóm vật tư TST
    public string GroupName { get; set; } = "";                 // GroupName — Tên nhóm vật tư TST
    public string FlagActive { get; set; } = "1";               // FlagActive — Trạng thái hoạt động ("1"/"0")
    public DateTime? LogLUDTime { get; set; }                   // LogLUDTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục phụ tùng chính hãng TST — port 1:1 TST_Mst_Part (22 cột nghiệp vụ).
/// Nguồn canonical: TSTMstPartController.cs &amp; TST_Mst_Part.cs.
/// </summary>
public class TSTMstPart : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TSTPartCode { get; set; } = "";               // TSTPartCode — Mã phụ tùng TST
    public decimal TSTPrice { get; set; }                       // TSTPrice — Giá hiệu lực hiện tại
    public decimal TSTPriceBefore { get; set; }                 // TSTPriceBefore — Giá trước khi điều chỉnh
    public DateTime? LUDTime { get; set; }                      // LUDTime — Thời gian đồng bộ TST
    public string? LUBy { get; set; }                           // LUBy — Người đồng bộ TST
    public string VieName { get; set; } = "";                   // VieName — Tên phụ tùng (Tiếng Việt)
    public decimal VAT { get; set; }                            // VAT — Thuế suất VAT (%)
    public string? Unit { get; set; }                           // Unit — Đơn vị tính bán
    public DateTime? DateEffect { get; set; }                   // DateEffect — Ngày hiệu lực giá mới
    public decimal TSTCost { get; set; }                        // TSTCost — Giá vốn TST
    public string? VieNameHTC { get; set; }                     // VieNameHTC — Tên phụ tùng (TV HTV/HTC)
    public decimal TSTWarrantyPrice { get; set; }               // TSTWarrantyPrice — Giá bảo hành TST
    public string? TypeCode { get; set; }                       // TypeCode — Mã phân nhóm vật tư
    public string? TypeName { get; set; }                       // TypeName — Tên phân nhóm vật tư
    public string? GroupCode { get; set; }                      // GroupCode — Mã nhóm vật tư
    public string? GroupName { get; set; }                      // GroupName — Tên nhóm vật tư
    public DateTime? UpdateDateTime { get; set; }               // UpdateDateTime — Ngày HTV sửa gần nhất
    public string? UpdateBy { get; set; }                       // UpdateBy — Người sửa HTV
    public decimal MinOrderQuantity { get; set; }               // MinOrderQuantity — Số lượng đặt hàng tối thiểu
    public string? Remark { get; set; }                         // Remark — Ghi chú
    public string? EngName { get; set; }                        // EngName — Tên phụ tùng (Tiếng Anh)
    public string? TSTUnit { get; set; }                        // TSTUnit — Đơn vị đặt hàng TST
}

/// <summary>
/// Quy đổi đơn vị tính phụ tùng TST — port 1:1 TST_Mst_Exchange_Unit (7 cột nghiệp vụ).
/// Nguồn canonical: TSTMstExchangeUnitController.cs &amp; TST_Mst_Exchange_Unit.cs.
/// </summary>
public class TSTMstExchangeUnit : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TSTPartCode { get; set; } = "";               // TSTPartCode — Mã phụ tùng TST
    public string VieName { get; set; } = "";                   // VieName — Tên phụ tùng
    public string TSTUnit { get; set; } = "";                   // TSTUnit — Đơn vị tính TST
    public string DMSUnit { get; set; } = "";                   // DMSUnit — Đơn vị tính Đại lý (DMS)
    public decimal ExchangeRate { get; set; }                   // ExchangeRate — Tỷ lệ quy đổi (> 0 và <= 100)
    public DateTime? LogLUDateTime { get; set; }                // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối
}
