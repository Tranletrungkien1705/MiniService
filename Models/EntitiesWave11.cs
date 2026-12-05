namespace MiniService.Models;

/// <summary>
/// Danh mục Hiệu xe / Thương hiệu — port 1:1 Ser_Mst_TradeMark (9 cột nghiệp vụ).
/// Nguồn canonical: SerMstTradeMarkController.cs &amp; Ser_Mst_TradeMark.cs.
/// </summary>
public class SerMstTradeMark : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TradeMarkCode { get; set; } = "";         // TradeMarkCode — Mã hiệu xe
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string TradeMarkName { get; set; } = "";         // TradeMarkName — Tên hiệu xe
    public string IsActive { get; set; } = "1";             // IsActive — Hoạt động ("1"/"0")
    public string? Logo { get; set; }                       // Logo — Đường dẫn logo hiệu xe
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục Model xe theo đại lý — port 1:1 Ser_Mst_Model (11 cột vật lý).
/// Nguồn canonical: SerMstModelController.cs &amp; Ser_Mst_Model.cs.
/// </summary>
public class SerMstModel : IOrgOwned
{
    public int Id { get; set; }                             // ModelID — ID model xe
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string TradeMarkCode { get; set; } = "";         // TradeMarkCode — Mã hiệu xe
    public string? ProductionCode { get; set; }             // ProductionCode — Mã sản phẩm
    public string ModelName { get; set; } = "";             // ModelName — Tên model
    public string ModelCode { get; set; } = "";             // ModelCode — Mã model chuẩn (Mst_CarModelStd hoặc OTHER)
    public string IsActive { get; set; } = "1";             // IsActive — Hoạt động ("1"/"0")
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục Loại khách hàng — port 1:1 Ser_MST_CustomerType (8 cột nghiệp vụ).
/// Nguồn canonical: SerMSTCustomerTypeController.cs &amp; Ser_MST_CustomerType.cs.
/// </summary>
public class SerMstCustomerType : IOrgOwned
{
    public int Id { get; set; }                             // CusTypeID — ID loại khách hàng
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string CusTypeName { get; set; } = "";           // CusTypeName — Tên loại khách hàng
    public decimal CusFactor { get; set; } = 1m;            // CusFactor — Hệ số giá dịch vụ
    public string IsActive { get; set; } = "1";             // IsActive — Hoạt động ("1"/"0")
    public string? CusPersonType { get; set; }              // CusPersonType — Đối tượng khách hàng ("1": Cá nhân, "2": Tổ chức)
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Hệ số dịch vụ theo loại khách hàng — port 1:1 Ser_Mst_CusServiceFactor (8 cột vật lý).
/// Nguồn canonical: SerMstCusServiceFactorController.cs &amp; Ser_Mst_CusServiceFactor.cs.
/// </summary>
public class SerMstCusServiceFactor : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public int CusTypeID { get; set; }                      // CusTypeID — ID loại khách hàng
    public int SerID { get; set; }                          // SerID — ID dịch vụ (Ser_Mst_Service)
    public decimal Factor { get; set; } = 1m;               // Factor — Hệ số giá áp dụng
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Cài đặt định mức bảo dưỡng thỏa mãn CSBH — port 1:1 Ser_MST_ROMaintanceSetting (7 cột nghiệp vụ).
/// Nguồn canonical: SerMSTROMaintanceSettingController.cs &amp; Ser_MST_ROMaintanceSetting.cs.
/// </summary>
public class SerMstROMaintanceSetting : IOrgOwned
{
    public int Id { get; set; }                             // ROMSID — ID thiết lập bảo dưỡng
    public Guid OrgId { get; set; }
    public int STT { get; set; }                            // STT — Số thứ tự
    public int Km { get; set; }                             // Km — Số Km định mức
    public int Maintances { get; set; }                     // Maintances — Số lần bảo dưỡng thỏa mãn CSBH
    public string FlagActive { get; set; } = "1";           // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục Loại ảnh bảo hành — port 1:1 Ser_MST_ROWarrantyPhotoType (5 cột nghiệp vụ).
/// Nguồn canonical: SerMSTROWarrantyPhotoTypeController.cs &amp; Ser_MST_ROWarrantyPhotoType.cs.
/// </summary>
public class SerMstROWarrantyPhotoType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ROWPTCode { get; set; } = "";             // ROWPTCode — Mã loại ảnh bảo hành
    public string ROWPTName { get; set; } = "";             // ROWPTName — Tên loại ảnh bảo hành
    public string FlagActive { get; set; } = "1";           // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Bảng map Loại BCBH - Loại ảnh bảo hành bắt buộc — port 1:1 Ser_MST_ROWarrantyType_PhotoType (3 cột).
/// Nguồn canonical: SerMSTROWarrantyTypeController.cs &amp; Ser_MST_ROWarrantyType_PhotoType.cs.
/// </summary>
public class SerMstROWarrantyTypePhotoType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ROWTID { get; set; } = "";                // ROWTID — ID loại BCBH
    public string ROWPTCode { get; set; } = "";             // ROWPTCode — Mã loại ảnh
    public string? ROWPTName { get; set; }                  // ROWPTName — Tên loại ảnh
}

/// <summary>
/// Danh mục Công việc bảo hành — port 1:1 Ser_MST_ROWarrantyWork (15 cột nghiệp vụ).
/// Nguồn canonical: SerMSTROWarrantyWorkController.cs &amp; Ser_MST_ROWarrantyWork.cs.
/// </summary>
public class SerMstROWarrantyWork : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int STT { get; set; }                            // STT — Số thứ tự
    public string ROWWorkCode { get; set; } = "";           // ROWWorkCode — Mã công việc bảo hành
    public string ROWWorkName { get; set; } = "";           // ROWWorkName — Tên công việc bảo hành
    public string? Model { get; set; }                      // Model — Mã model áp dụng
    public string? AppTypeCode { get; set; }                // AppTypeCode — Mã công việc HTV
    public decimal Price { get; set; }                      // Price — Giá bán
    public decimal RatePrice { get; set; }                  // RatePrice — Giá định mức
    public decimal RateHour { get; set; }                   // RateHour — Giờ định mức
    public decimal VAT { get; set; }                        // VAT — Thuế suất (%)
    public string? Remark { get; set; }                     // Remark — Loại động cơ / Ghi chú
    public string FlagActive { get; set; } = "1";           // FlagActive — Hoạt động ("1"/"0")
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
}
