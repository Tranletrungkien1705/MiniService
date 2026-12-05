using System.Text.Json.Serialization;

namespace MiniService.Models;

/// <summary>
/// Danh mục Hình thức đặt hàng — port 1:1 Mst_DeliveryForm (5 cột nghiệp vụ).
/// Nguồn canonical: Mst_DeliveryFormController.cs &amp; Mst_DeliveryForm.cs.
/// </summary>
public class MstDeliveryForm : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DeliveryFormCode { get; set; } = "";      // DeliveryFormCode — Mã hình thức đặt hàng
    public string DeliveryFormName { get; set; } = "";      // DeliveryFormName — Tên hình thức đặt hàng
    public string FlagActive { get; set; } = "1";           // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Thiết lập nguồn gốc, model theo đầu số VIN — port 1:1 Mst_VINModelOrginal (9 cột nghiệp vụ).
/// Nguồn canonical: Mst_VINModelOrginalController.cs &amp; Mst_VINModelOrginal.cs.
/// </summary>
public class MstVINModelOrginal : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string VINCode { get; set; } = "";               // VINCode — Đầu số VIN (4 hoặc 5 ký tự)
    public string ModelCode { get; set; } = "";             // ModelCode — Mã Model xe (<= 50 ký tự)
    public string OrginalCode { get; set; } = "";           // OrginalCode — Mã nguồn gốc xuất xứ (VN/KR/US...)
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
    public string FlagActive { get; set; } = "1";           // FlagActive — Hoạt động ("1"/"0")
    public string? Remark { get; set; }                     // Remark — Ghi chú
}

/// <summary>
/// Danh mục Cố vấn dịch vụ / Kỹ thuật viên xưởng — port 1:1 Ser_Engineer (16 cột nghiệp vụ + Id).
/// Nguồn canonical: OSHCCController.cs &amp; Ser_Engineer.cs &amp; BizCarSv.HCC.cs.
/// </summary>
public class SerEngineer : IOrgOwned
{
    public int Id { get; set; }                             // EngineerID — ID nhân sự xưởng
    public Guid OrgId { get; set; }
    public int? GroupRID { get; set; }                      // GroupRID — ID tổ sửa chữa
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string EngineerNo { get; set; } = "";            // EngineerNo — Mã CVDV / KTV
    public string EngineerName { get; set; } = "";          // EngineerName — Tên CVDV / KTV
    public string? Note { get; set; }                       // Note — Ghi chú
    public string IsActive { get; set; } = "1";             // IsActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
    public string IsEngineer { get; set; } = "1";           // IsEngineer — 1: CVDV, 2: KTV SCC, 3: KTV Đồng sơn, 4: Khác
    public DateTime? PaidCreatedDate { get; set; }          // PaidCreatedDate — Ngày tính lương
    public DateTime? StartWorkDate { get; set; }            // StartWorkDate — Ngày bắt đầu làm việc
    public DateTime? FinishWorkDate { get; set; }           // FinishWorkDate — Ngày nghỉ việc
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public string? GroupRName { get; set; }                 // GroupRName — Tên tổ sửa chữa
    public string? TypeEngineer { get; set; }               // TypeEngineer — Diễn giải loại nhân sự
}

/// <summary>
/// Đề nghị cung cấp giá phụ tùng — port 1:1 Req_PartPrice (18 cột nghiệp vụ).
/// Nguồn canonical: ReqPartPriceController.cs &amp; Req_PartPrice.cs &amp; BizCarSv.SuggestPrice.cs.
/// </summary>
public class ReqPartPrice : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ReqPartPriceNo { get; set; } = "";        // ReqPartPriceNo — Số đề nghị cung cấp giá
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string? TSTReqPartPriceID { get; set; }          // TSTReqPartPriceID — Số đề nghị phía NCC/TST
    public DateTime? TSTSentDate { get; set; }              // TSTSentDate — Ngày gửi/cập nhật NCC
    public DateTime CreateDTime { get; set; } = DateTime.Now; // CreateDTime — Ngày tạo
    public string? CreateBy { get; set; }                   // CreateBy — Người tạo
    public DateTime? LUDTime { get; set; }                  // LUDTime — Ngày sửa gần nhất
    public string? LUBy { get; set; }                       // LUBy — Người sửa gần nhất
    public DateTime? ApprDTime { get; set; }                // ApprDTime — Ngày duyệt/gửi TST
    public string? ApprBy { get; set; }                     // ApprBy — Người duyệt/gửi TST
    public DateTime? FinishDTime { get; set; }              // FinishDTime — Ngày hoàn thành
    public string? FinishBy { get; set; }                   // FinishBy — Người hoàn thành
    public string? Description { get; set; }                // Description — Nội dung đề nghị
    public string DMSReqPartPriceStatus { get; set; } = "P"; // DMSReqPartPriceStatus — P: Mới tạo, A: Đã gửi/Duyệt, F: Hoàn thành, R: Từ chối
    public string TSTReqPartPriceStatus { get; set; } = "1"; // TSTReqPartPriceStatus — 1: Chờ duyệt, 2: Đã duyệt chờ HT, 4: Đã hoàn thiện
    public string IsUpdatePrice { get; set; } = "P";        // IsUpdatePrice — P: Chờ cập nhật giá, A: Đã cập nhật
    public DateTime? LogLUDTime { get; set; }               // LogLUDTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối

    public List<ReqPartPriceDtl> Details { get; set; } = [];
}

/// <summary>
/// Chi tiết vật tư đề nghị cung cấp giá — port 1:1 Req_PartPriceDtl (13 cột nghiệp vụ).
/// Nguồn canonical: ReqPartPriceController.cs &amp; Req_PartPrice.cs &amp; BizCarSv.SuggestPrice.cs.
/// </summary>
public class ReqPartPriceDtl : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ReqPartPriceId { get; set; }                 // FK ReqPartPrice.Id
    public string ReqPartPriceNo { get; set; } = "";        // ReqPartPriceNo — Số đề nghị
    public string DeliveryFormCode { get; set; } = "";      // DeliveryFormCode — Mã hình thức đặt hàng
    public string? DeliveryFormName { get; set; }           // DeliveryFormName — Tên hình thức đặt hàng
    public string? VINCode { get; set; }                    // VINCode — Số VIN (<= 24 ký tự)
    public string DMSPartCode { get; set; } = "";           // DMSPartCode — Mã vật tư yêu cầu (<= 24 ký tự)
    public string? VieName { get; set; }                    // VieName — Tên vật tư (<= 192 ký tự)
    public string ReqPartPriceDtlStatus { get; set; } = "P"; // ReqPartPriceDtlStatus — Trạng thái chi tiết
    public decimal TSTPrice { get; set; }                   // TSTPrice — Đơn giá NCC cung cấp
    public DateTime? DateEffect { get; set; }               // DateEffect — Ngày áp dụng giá
    public string? TSTPartCode { get; set; }                // TSTPartCode — Mã vật tư giao dịch TST
    public string? Remark { get; set; }                     // Remark — Ghi chú (<= 254 ký tự)
    public DateTime? LogLUDTime { get; set; }               // LogLUDTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối

    [JsonIgnore]
    public ReqPartPrice? ReqPartPrice { get; set; }
}
