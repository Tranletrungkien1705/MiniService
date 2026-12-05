using System.Text.Json.Serialization;

namespace MiniService.Models;

/// <summary>
/// Loại chỉ tiêu kinh doanh đại lý — port 1:1 Mst_DealerTargetType (7 cột nghiệp vụ).
/// Nguồn canonical: MstDealerTargetTypeController.cs &amp; Mst_DealerTargetType.cs.
/// </summary>
public class MstDealerTargetType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TargetTypeCode { get; set; } = "";      // TargetTypeCode — Mã loại chỉ tiêu
    public int Idx { get; set; }                          // Idx — Thứ tự hiển thị
    public string TargetTypeName { get; set; } = "";      // TargetTypeName — Tên loại chỉ tiêu
    public string FlagActive { get; set; } = "1";         // FlagActive — Hoạt động ("1"/"0")
    public string? Remark { get; set; }                   // Remark — Ghi chú
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Chỉ tiêu kinh doanh đại lý theo năm — port 1:1 Mst_DealerTarget (7 cột nghiệp vụ).
/// Nguồn canonical: MstDealerTargetController.cs &amp; Mst_DealerTarget.cs &amp; BizCarSv.Master.cs.
/// </summary>
public class MstDealerTarget : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TargetYear { get; set; } = "";          // TargetYear — Năm chỉ tiêu (yyyy)
    public string? CreatedBy { get; set; }                // CreatedBy — Người tạo
    public DateTime CreatedDateTime { get; set; } = DateTime.Now; // CreatedDateTime — Ngày giờ tạo
    public string? UpdateBy { get; set; }                 // UpdateBy — Người cập nhật
    public DateTime? UpdateDateTime { get; set; }         // UpdateDateTime — Ngày giờ cập nhật
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày giờ cập nhật cuối

    public List<MstDealerTargetDetail> Details { get; set; } = [];
}

/// <summary>
/// Chi tiết chỉ tiêu kinh doanh đại lý theo tháng/loại — port 1:1 Mst_DealerTargetDetail (10 cột nghiệp vụ).
/// Nguồn canonical: MstDealerTargetController.cs &amp; Mst_DealerTargetDetail.cs &amp; BizCarSv.Master.cs.
/// </summary>
public class MstDealerTargetDetail : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int DealerTargetId { get; set; }               // FK MstDealerTarget.Id
    public string TargetYear { get; set; } = "";          // TargetYear — Năm chỉ tiêu (yyyy)
    public string DealerCode { get; set; } = "";          // DealerCode — Mã đại lý
    public string? DealerName { get; set; }               // DealerName — Tên đại lý (join Mst_Dealer)
    public string TargetMonth { get; set; } = "";         // TargetMonth — Tháng chỉ tiêu (yyyy-MM-01)
    public string TargetTypeCode { get; set; } = "";      // TargetTypeCode — Mã loại chỉ tiêu
    public long TargetValue { get; set; }                 // TargetValue — Giá trị chỉ tiêu (>= 0)
    public string? CreatedBy { get; set; }                // CreatedBy — Người tạo
    public DateTime CreatedDateTime { get; set; } = DateTime.Now; // CreatedDateTime — Ngày giờ tạo
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày giờ cập nhật cuối

    [JsonIgnore]
    public MstDealerTarget? Target { get; set; }
}

/// <summary>
/// Địa điểm giao nhận phụ tùng/xe theo đại lý — port 1:1 Mst_DeliveryLocation (7 cột nghiệp vụ).
/// Nguồn canonical: MstDeliveryLocationController.cs &amp; Mst_DeliveryLocation.cs.
/// </summary>
public class MstDeliveryLocation : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DeliveryLocationCode { get; set; } = ""; // DeliveryLocationCode — Mã địa điểm giao hàng
    public string DeliveryLocationName { get; set; } = ""; // DeliveryLocationName — Tên địa điểm giao hàng
    public string DealerCode { get; set; } = "";           // DealerCode — Mã đại lý
    public string? DealerName { get; set; }                // DealerName — Tên đại lý (join Mst_Dealer)
    public string FlagActive { get; set; } = "1";          // FlagActive — Trạng thái ("1"/"0")
    public DateTime? LogLUDateTime { get; set; }           // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                   // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục Quận / Huyện — port 1:1 Mst_District (8 cột nghiệp vụ).
/// Nguồn canonical: MstDistrictController.cs &amp; Mst_District.cs.
/// </summary>
public class MstDistrict : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ProvinceCode { get; set; } = "";        // ProvinceCode — Mã tỉnh/thành phố
    public string DistrictCode { get; set; } = "";        // DistrictCode — Mã quận/huyện
    public string DistrictName { get; set; } = "";        // DistrictName — Tên quận/huyện
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                // CreatedBy — Người tạo
    public string FlagActive { get; set; } = "1";         // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Tham số cấu hình hệ thống / đại lý — port 1:1 Mst_Param (6 cột nghiệp vụ).
/// Nguồn canonical: MstParamController.cs &amp; CarSv/Mst_Param.cs.
/// </summary>
public class MstParam : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ParamCode { get; set; } = "";           // ParamCode — Mã tham số
    public string DealerCode { get; set; } = "";          // DealerCode — Mã đại lý / HTC
    public string ParamValue { get; set; } = "";          // ParamValue — Giá trị tham số
    public string ParamType { get; set; } = "";           // ParamType — Phân loại tham số
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục Màu biển số xe — port 1:1 Mst_PlateColor (3 cột nghiệp vụ).
/// Nguồn canonical: MstPlateColorController.cs &amp; Mst_PlateColor.cs.
/// </summary>
public class MstPlateColor : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string PlateColorCode { get; set; } = "";      // PlateColorCode — Mã màu biển số
    public string PlateColorName { get; set; } = "";      // PlateColorName — Tên màu biển số
    public string ColorHexCode { get; set; } = "";        // ColorHexCode — Mã màu HEX (#FFFFFF)
}

/// <summary>
/// Danh mục Tỉnh / Thành phố — port 1:1 Mst_Province (8 cột nghiệp vụ).
/// Nguồn canonical: MstProvinceController.cs &amp; Mst_Province.cs &amp; BizCarSv.Master.cs.
/// </summary>
public class MstProvince : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ProvinceCode { get; set; } = "";        // ProvinceCode — Mã tỉnh/thành phố
    public string? AreaCode { get; set; }                 // AreaCode — Mã vùng/miền
    public string ProvinceName { get; set; } = "";        // ProvinceName — Tên tỉnh/thành phố
    public string FlagActive { get; set; } = "1";         // FlagActive — Hoạt động ("1"/"0")
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục Nhân sự / Chuyên viên — port 1:1 Mst_Staff (5 cột nghiệp vụ).
/// Nguồn canonical: MstStaffController.cs &amp; Mst_Staff.cs.
/// </summary>
public class MstStaff : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string StaffCode { get; set; } = "";           // StaffCode — Mã nhân viên
    public string StaffName { get; set; } = "";           // StaffName — Tên nhân viên
    public string FlagActive { get; set; } = "1";         // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
}
