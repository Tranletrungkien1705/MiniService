using System.Text.Json.Serialization;

namespace MiniService.Models;

/// <summary>
/// Gia hạn bảo hành theo VIN — port 1:1 Ser_MST_ROWarrantyRenewal &amp; Car_Warranty_InformationDtl (7 cột nghiệp vụ).
/// Nguồn canonical: CarWarrantyInformationController.cs &amp; BizCarSv.AssignmentOfWork.cs.
/// </summary>
public class SerMstROWarrantyRenewal : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string VIN { get; set; } = "";                 // VIN — Số khung xe
    public string WrtReneCateCode { get; set; } = "";     // WrtReneCateCode — Mã loại gia hạn bảo hành
    public string WrtReneCateName { get; set; } = "";     // WrtReneCateName — Nội dung gia hạn bảo hành
    public DateTime WrtReneDate { get; set; } = DateTime.Now; // WrtReneDate — Ngày gia hạn bảo hành
    public string? Remark { get; set; }                   // Remark — Ghi chú
    public string? DealerCode { get; set; }               // DealerCode — Mã đại lý
    public string IsActive { get; set; } = "1";           // IsActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày cập nhật cuối cùng
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối cùng
}

/// <summary>
/// Khiếu nại khách hàng liên đại lý theo biển số (iCIC) — port 1:1 Claim_ByPlateNo (7 cột nghiệp vụ).
/// Nguồn canonical: DealerHistoryShareMngController.cs (GetListClaimByPlateNoHQ).
/// </summary>
public class IcicClaimByPlateNo : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ClaimNo { get; set; } = "";             // ClaimNo — Số khiếu nại
    public string PlateNo { get; set; } = "";             // PlateNo — Biển số xe
    public string? FrameNo { get; set; }                  // FrameNo — Số khung VIN
    public DateTime CreatDate { get; set; } = DateTime.Now; // CreatDate — Ngày tạo KN
    public DateTime? ReceiveDate { get; set; }            // ReceiveDate — Ngày xử lý
    public string? DealerCode { get; set; }               // DealerCode — Đại lý tiếp nhận/xử lý
    public string? CusRequest { get; set; }               // CusRequest — Chi tiết khiếu nại
    public string? ProcessDetail { get; set; }            // ProcessDetail — Mô tả xử lý
}

/// <summary>
/// Yêu cầu PDI giao xe từ DMS Sales — port 1:1 Dlr_PDIRequest (10 cột nghiệp vụ).
/// Nguồn canonical: DlrPDIRequestController.cs &amp; BizCarSv.DMSSales.cs.
/// </summary>
public class DlrPDIRequest : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";          // DealerCode — Mã đại lý
    public string DlrPDIReqNo { get; set; } = "";         // DlrPDIReqNo — Số YC PDI
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public DateTime? ApprovedDate { get; set; }           // ApprovedDate — Ngày duyệt
    public string? Remark { get; set; }                   // Remark — Nội dung
    public string DlrPDIReqStatus { get; set; } = "A";    // DlrPDIReqStatus — Trạng thái ("P"/"A"/"R")
    public string? CreatedBy { get; set; }                // CreatedBy — Người tạo
    public string FlagAccessory { get; set; } = "0";      // FlagAccessory — Có lắp phụ kiện ("1"/"0")
    public int VinTotal { get; set; }                     // VinTotal — Số lượng xe
    public int VinFTotal { get; set; }                    // VinFTotal — Số xe hoàn thành

    public List<DlrPDIRequestDtl> Details { get; set; } = [];
}

/// <summary>
/// Chi tiết xe trong Yêu cầu PDI — port 1:1 Dlr_PDIRequestDtl (16 cột nghiệp vụ).
/// Nguồn canonical: DlrPDIRequestController.cs.
/// </summary>
public class DlrPDIRequestDtl : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int DlrPDIRequestId { get; set; }              // FK DlrPDIRequest.Id
    public string DlrPDIReqNo { get; set; } = "";         // DlrPDIReqNo — Số YC PDI
    public string VIN { get; set; } = "";                 // VIN — Số khung xe
    public string? CVModelCode { get; set; }              // CVModelCode — Mã model
    public string? MCMModelName { get; set; }             // MCMModelName — Tên model
    public string? CVSpecCode { get; set; }               // CVSpecCode — Mã Spec
    public string? MCSSpecDescription { get; set; }       // MCSSpecDescription — Tên Spec
    public string? MCCColorNameVn { get; set; }           // MCCColorNameVn — Tên màu TV
    public DateTime? DCDDlvExpectedDate { get; set; }     // DCDDlvExpectedDate — Ngày giao xe dự kiến
    public string? DlrContractNo { get; set; }            // DlrContractNo — Số hợp đồng
    public string? DDCFullName { get; set; }              // DDCFullName — Tên khách hàng
    public string? RONo { get; set; }                     // RONo — Số báo giá PDI
    public DateTime? ROCreatedDate { get; set; }          // ROCreatedDate — Ngày tạo BG PDI
    public string? ROStatus { get; set; }                 // ROStatus — TT báo giá
    public string DlrPDIReqDtlStatus { get; set; } = "A"; // DlrPDIReqDtlStatus — Trạng thái dòng PDI ("A"/"P"/"F")
    public string? CVSerialNo { get; set; }               // CVSerialNo — Số Serial AVN
    public string? CVBatteryNo { get; set; }              // CVBatteryNo — Mã bình ắc quy

    [JsonIgnore]
    public DlrPDIRequest? Request { get; set; }
}

/// <summary>
/// Định mức vật tư / phụ tùng BOM — port 1:1 Mst_BOM (6 cột nghiệp vụ).
/// Nguồn canonical: MstBOMController.cs &amp; BizCarSv.Master.cs.
/// </summary>
public class MstBOM : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string BOMCode { get; set; } = "";             // BOMCode — Mã định mức BOM
    public string BOMDesc { get; set; } = "";             // BOMDesc — Tên/mô tả BOM
    public string? Remark { get; set; }                   // Remark — Ghi chú
    public string FlagActive { get; set; } = "1";         // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối

    public List<MstBOMDtl> Details { get; set; } = [];
}

/// <summary>
/// Chi tiết phụ tùng định mức BOM — port 1:1 Mst_BOMDtl (7 cột nghiệp vụ).
/// Nguồn canonical: MstBOMController.cs &amp; BizCarSv.Master.cs.
/// </summary>
public class MstBOMDtl : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int BOMId { get; set; }                        // FK MstBOM.Id
    public string BOMCode { get; set; } = "";             // BOMCode — Mã BOM
    public string PartCode { get; set; } = "";            // PartCode — Mã phụ tùng
    public string? PartName { get; set; }                 // PartName — Tên phụ tùng
    public string? Unit { get; set; }                     // Unit — Đơn vị tính
    public decimal QtyMin { get; set; }                   // QtyMin — Số lượng định mức tối thiểu
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối

    [JsonIgnore]
    public MstBOM? Bom { get; set; }
}

/// <summary>
/// Lịch làm việc theo năm/ngày — port 1:1 Mst_Calendar (5 cột nghiệp vụ).
/// Nguồn canonical: MstCalendarController.cs &amp; BizCarSv.Master.cs.
/// </summary>
public class MstCalendar : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string CalendarType { get; set; } = "DEFAULT"; // CalendarType — Loại lịch (VD: WARRANTY / SERVICE)
    public string Date { get; set; } = "";                // Date — Ngày (yyyy-MM-dd)
    public string StatusValue { get; set; } = "1";        // StatusValue — Trạng thái ngày ("1": Làm việc / "0": Nghỉ)
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục loại khoang sửa chữa — port 1:1 Mst_Compartment (5 cột nghiệp vụ).
/// Nguồn canonical: MstCompartmentController.cs &amp; BizCarSv.Master.cs.
/// </summary>
public class MstCompartment : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string CompartmentCode { get; set; } = "";     // CompartmentCode — Mã loại khoang
    public string CompartmentName { get; set; } = "";     // CompartmentName — Tên loại khoang
    public string FlagActive { get; set; } = "1";         // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
}
