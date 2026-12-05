using System.Text.Json.Serialization;

namespace MiniService.Models;

/// <summary>
/// Loại mẫu in — port 1:1 Mst_TempPrintType (7 cột nghiệp vụ).
/// Nguồn canonical: DlrMstDealerContractFormPrintController.cs &amp; Mst_TempPrintType.cs.
/// </summary>
public class MstTempPrintType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TempPrintType { get; set; } = "";       // TempPrintType — Mã loại mẫu in
    public string? DealerCode { get; set; }               // DealerCode — Mã đại lý (nếu riêng)
    public string TempPrintName { get; set; } = "";       // TempPrintName — Tên loại mẫu in
    public string? Remark { get; set; }                   // Remark — Ghi chú
    public string FlagActive { get; set; } = "1";         // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDTimeUTC { get; set; }          // LogLUDTimeUTC — Thời gian cập nhật UTC
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Mẫu in chuẩn theo nhóm/loại — port 1:1 Mst_TempPrintGroup (9 cột nghiệp vụ).
/// Nguồn canonical: DlrMstDealerContractFormPrintController.cs &amp; Mst_TempPrintGroup.cs.
/// </summary>
public class MstTempPrintGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TempPrintType { get; set; } = "";       // TempPrintType — Mã loại mẫu in
    public string? DealerCode { get; set; }               // DealerCode — Mã đại lý
    public string? TempGrpPrintBody { get; set; }         // TempGrpPrintBody — Nội dung JSON template ReportBro
    public string? Remark { get; set; }                   // Remark — Ghi chú
    public string FlagActive { get; set; } = "1";         // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDTimeUTC { get; set; }          // LogLUDTimeUTC — Thời gian cập nhật UTC
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
    public string? LinkPDF { get; set; }                  // LinkPDF — Đường dẫn PDF preview
    public string? TempPrint { get; set; }                // TempPrint — Mã mẫu in tham chiếu
}

/// <summary>
/// Mẫu in hợp đồng / biểu mẫu riêng theo đại lý — port 1:1 Dlr_Mst_DealerContractFormPrint (11 cột nghiệp vụ).
/// Nguồn canonical: DlrMstDealerContractFormPrintController.cs &amp; Dlr_Mst_DealerContractFormPrint.cs.
/// </summary>
public class DlrMstDealerContractFormPrint : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TempPrint { get; set; } = "";           // TempPrint — Mã mẫu in duy nhất
    public string DealerCode { get; set; } = "";          // DealerCode — Mã đại lý
    public string TempPrintType { get; set; } = "";       // TempPrintType — Mã loại mẫu in
    public string? TempPrintName { get; set; }            // TempPrintName — Tên mẫu in
    public string? TempPrintBody { get; set; }            // TempPrintBody — Nội dung JSON cấu hình mẫu in
    public DateTime CreateDTimeUTC { get; set; } = DateTime.UtcNow; // CreateDTimeUTC — Ngày tạo UTC
    public string? CreateBy { get; set; }                 // CreateBy — Người tạo
    public string? Remark { get; set; }                   // Remark — Ghi chú
    public string FlagActive { get; set; } = "1";         // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDTimeUTC { get; set; }          // LogLUDTimeUTC — Thời gian cập nhật UTC
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Tệp tin lưu trữ trên File Server / cục bộ — port 1:1 FileSv_File (25 cột nghiệp vụ).
/// Nguồn canonical: FileSvFileController.cs &amp; FileSv_File.cs.
/// </summary>
public class FileSvFile : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string FileId { get; set; } = "";              // FileId — Mã định danh file (UUID)
    public string? NodeID { get; set; }                   // NodeID — Mã node lưu trữ
    public string? NetworkID { get; set; }                // NetworkID — Mã mạng/tenant
    public string? SolutionCode { get; set; }             // SolutionCode — Mã giải pháp (CARSV)
    public string? FileUrlLocal { get; set; }             // FileUrlLocal — URL file cục bộ
    public string? FileUrlFS { get; set; }                // FileUrlFS — URL File Server
    public string FileFullName { get; set; } = "";        // FileFullName — Tên đầy đủ của file
    public string FileType { get; set; } = "";            // FileType — Phần mở rộng / loại file
    public long FileSize { get; set; }                    // FileSize — Kích thước file (bytes)
    public string? FileContent { get; set; }              // FileContent — Nội dung Base64 / văn bản
    public string? RefNo { get; set; }                    // RefNo — Số chứng từ tham chiếu
    public string? RefType { get; set; }                  // RefType — Loại chứng từ tham chiếu
    public string? FileIdDelete { get; set; }             // FileIdDelete — FileId cũ bị thay thế/xóa
    public DateTime CreateDTimeUTC { get; set; } = DateTime.UtcNow; // CreateDTimeUTC — Ngày tạo UTC
    public string? CreateBy { get; set; }                 // CreateBy — Người tạo
    public DateTime? LUDTimeUTC { get; set; }             // LUDTimeUTC — Thời gian sửa đổi cuối UTC
    public string? LUBy { get; set; }                     // LUBy — Người sửa đổi cuối
    public DateTime? UpdDTimeUTC { get; set; }            // UpdDTimeUTC — Thời gian cập nhật UTC
    public string? UpdBy { get; set; }                    // UpdBy — Người cập nhật
    public DateTime? DeleteDTimeUTC { get; set; }         // DeleteDTimeUTC — Thời gian xóa UTC
    public string? DeleteBy { get; set; }                 // DeleteBy — Người xóa
    public string FlagIsDeleted { get; set; } = "0";      // FlagIsDeleted — Đã xóa mềm ("1"/"0")
    public string FlagIsRecycle { get; set; } = "0";      // FlagIsRecycle — Trong thùng rác ("1"/"0")
    public DateTime? LogLUDTimeUTC { get; set; }          // LogLUDTimeUTC — Log cập nhật UTC
    public string? LogLUBy { get; set; }                  // LogLUBy — Log người cập nhật
}

/// <summary>
/// Kỳ khảo sát J.D. Power — port 1:1 JDP_Mst_JDPowerTerm (9 cột nghiệp vụ).
/// Nguồn canonical: JDPMstJDPowerTermController.cs &amp; BizCarSv.Master.cs.
/// </summary>
public class JdpMstJDPowerTerm : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string JDPTermCode { get; set; } = "";         // JDPTermCode — Mã kỳ khảo sát (4..25 ký tự)
    public string JDPTermName { get; set; } = "";         // JDPTermName — Nội dung/tên kỳ khảo sát (4..25 ký tự)
    public DateTime JDPStartDate { get; set; }            // JDPStartDate — Thời gian bắt đầu
    public DateTime JPDEndDate { get; set; }              // JPDEndDate — Thời gian kết thúc
    public string FlagActive { get; set; } = "1";         // FlagActive — Trạng thái ("1"/"0", tối đa 1 kỳ active)
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối

    public List<JdpMstJDPowerTermDtl> Details { get; set; } = [];
}

/// <summary>
/// Danh sách VIN thuộc kỳ khảo sát J.D. Power — port 1:1 JDP_Mst_JDPowerTermDtl (4 cột nghiệp vụ).
/// Nguồn canonical: JDPMstJDPowerTermController.cs &amp; JDP_Mst_JDPowerTermDtl.cs.
/// </summary>
public class JdpMstJDPowerTermDtl : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int JdpTermId { get; set; }                    // FK JdpMstJDPowerTerm.Id
    public string JDPTermCode { get; set; } = "";         // JDPTermCode — Mã kỳ khảo sát
    public string VIN { get; set; } = "";                 // VIN — Số khung xe (17 ký tự)
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối

    [JsonIgnore]
    public JdpMstJDPowerTerm? Term { get; set; }
}

/// <summary>
/// Đối tượng chức năng/menu/nút hệ thống — port 1:1 Sys_Object (phục vụ MapSGSOController.cs).
/// </summary>
public class SysObject : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ObjectCode { get; set; } = "";          // ObjectCode — Mã đối tượng
    public string ObjectName { get; set; } = "";          // ObjectName — Tên đối tượng
    public string? ServiceCode { get; set; }              // ServiceCode — Mã dịch vụ/module
    public string ObjectType { get; set; } = "MENU";      // ObjectType — Loại ("MENU"/"BTN")
    public string FlagExecModal { get; set; } = "0";      // FlagExecModal — Mở dạng modal ("1"/"0")
    public string FlagActive { get; set; } = "1";         // FlagActive — Hoạt động ("1"/"0")
    public string? BizUserType { get; set; }              // BizUserType — Loại user nghiệp vụ
    public string? DealerCode { get; set; }               // DealerCode — Mã đại lý
    public string PartnerCode { get; set; } = "WEB";      // PartnerCode — Kênh đối tác ("WEB")
}

/// <summary>
/// Phân quyền Nhóm người dùng - Đối tượng chức năng — port 1:1 Map_SG_SO (13 cột nghiệp vụ).
/// Nguồn canonical: MapSGSOController.cs &amp; System.cs.
/// </summary>
public class MapSGSO : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";           // GroupCode — Mã nhóm người dùng
    public string ObjectCode { get; set; } = "";          // ObjectCode — Mã đối tượng
    public string? DealerCode { get; set; }               // DealerCode — Mã đại lý
    public string PartnerCode { get; set; } = "WEB";      // PartnerCode — Mã kênh ("WEB")
    public string? BizUserType { get; set; }              // BizUserType — Loại người dùng nghiệp vụ
    public string? so_ObjectCode { get; set; }            // so_ObjectCode — Mã đối tượng join
    public string? so_ObjectName { get; set; }            // so_ObjectName — Tên đối tượng join
    public string? so_ServiceCode { get; set; }           // so_ServiceCode — Mã service join
    public string? so_ObjectType { get; set; }            // so_ObjectType — Loại đối tượng join
    public string? so_FlagExecModal { get; set; }         // so_FlagExecModal — Cờ modal join
    public string? so_FlagActive { get; set; }            // so_FlagActive — Trạng thái đối tượng join
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Nhóm người dùng hệ thống — port 1:1 Sys_Group (phục vụ MapSGSO/MapSGSU).
/// </summary>
public class SysGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";           // GroupCode — Mã nhóm
    public string GroupName { get; set; } = "";           // GroupName — Tên nhóm
    public string? DealerCode { get; set; }               // DealerCode — Mã đại lý
    public string PartnerCode { get; set; } = "WEB";      // PartnerCode — Kênh ("WEB")
    public string FlagActive { get; set; } = "1";         // FlagActive — Hoạt động ("1"/"0")
}

/// <summary>
/// Người dùng hệ thống — port 1:1 Sys_User (phục vụ MapSGSUController.cs).
/// </summary>
public class SysUser : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string UserCode { get; set; } = "";            // UserCode — Mã người dùng / email
    public string UserName { get; set; } = "";            // UserName — Tên người dùng
    public string? SUDealerCode { get; set; }             // DealerCode — Mã đại lý của user
    public string FlagSysAdmin { get; set; } = "0";       // FlagSysAdmin — Quản trị hệ thống ("1"/"0")
    public string SUFlagActive { get; set; } = "1";       // FlagActive — Hoạt động ("1"/"0")
    public string? UserPhone { get; set; }                // UserPhone — Số điện thoại
    public string? UserEmail { get; set; }                // UserEmail — Email
    public string PartnerCode { get; set; } = "WEB";      // PartnerCode — Kênh ("WEB")
}

/// <summary>
/// Phân quyền Nhóm người dùng - Người dùng — port 1:1 Map_SG_SU (14 cột nghiệp vụ).
/// Nguồn canonical: MapSGSUController.cs &amp; Map_SG_SU.cs.
/// </summary>
public class MapSGSU : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";           // GroupCode — Mã nhóm người dùng
    public string? GroupName { get; set; }                // GroupName — Tên nhóm
    public string? sg_GroupName { get; set; }             // sg_GroupName — Tên nhóm người dùng (join)
    public string UserCode { get; set; } = "";            // UserCode — Mã người dùng
    public string? UserName { get; set; }                 // UserName — Tên người dùng
    public string? su_UserName { get; set; }              // su_UserName — Tên người dùng (join)
    public string? SUDealerCode { get; set; }             // SUDealerCode — Mã đại lý
    public string? FlagSysAdmin { get; set; }             // FlagSysAdmin — Cờ admin ("1"/"0")
    public string? SUFlagActive { get; set; }             // SUFlagActive — Trạng thái user ("1"/"0")
    public string? UserPhone { get; set; }                // UserPhone — Điện thoại user
    public string? UserEmail { get; set; }                // UserEmail — Email user
    public string PartnerCode { get; set; } = "WEB";      // PartnerCode — Kênh ("WEB")
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục Model xe tiêu chuẩn — port 1:1 Mst_CarModelStd (6 cột nghiệp vụ).
/// Nguồn canonical: MstCarModelStdController.cs &amp; Mst_CarModelStd.cs.
/// </summary>
public class MstCarModelStd : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ModelCode { get; set; } = "";           // ModelCode — Mã model tiêu chuẩn
    public string ModelName { get; set; } = "";           // ModelName — Tên model tiêu chuẩn
    public string FlagActive { get; set; } = "1";         // FlagActive — Trạng thái ("1"/"0")
    public string? Remark { get; set; }                   // Remark — Ghi chú
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Tài khoản ngân hàng đại lý — port 1:1 Mst_DealerBankAccount (8 cột nghiệp vụ + audit).
/// Nguồn canonical: MstDealerBankAccountController.cs &amp; Mst_DealerBankAccount.cs.
/// </summary>
public class MstDealerBankAccount : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";          // DealerCode — Mã đại lý
    public string AccountNo { get; set; } = "";           // AccountNo — Số tài khoản ngân hàng
    public int Idx { get; set; }                          // Idx — Thứ tự ưu tiên hiển thị
    public string AccountName { get; set; } = "";         // AccountName — Tên chủ tài khoản
    public string AccountBankName { get; set; } = "";     // AccountBankName — Tên ngân hàng
    public string? AccountBankBin { get; set; }           // AccountBankBin — Mã BIN ngân hàng (VietQR)
    public string FlagActive { get; set; } = "1";         // FlagActive — Hoạt động ("1"/"0")
    public string? Remark { get; set; }                   // Remark — Ghi chú
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục Đại lý — port 1:1 Mst_Dealer (34 cột nghiệp vụ: 33 cột Mst_Dealer + WarrantyStaffInCharge).
/// Nguồn canonical: MstDealerController.cs &amp; Mst_Dealer.cs &amp; BizCarSv.Master.cs.
/// </summary>
public class MstDealer : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";          // DealerCode — Mã đại lý
    public string? AreaCode { get; set; }                 // AreaCode — Mã vùng/miền
    public string? BUCode { get; set; }                   // BUCode — Mã đơn vị kinh doanh
    public string? BUPattern { get; set; }                // BUPattern — Mẫu phân cấp BU
    public string DealerName { get; set; } = "";          // DealerName — Tên đại lý
    public string? DealerStatus { get; set; }             // DealerStatus — Trạng thái hoạt động đại lý
    public string? DealerScale { get; set; }              // DealerScale — Quy mô đại lý (3S/2S/1S)
    public string? CompanyName { get; set; }              // CompanyName — Tên công ty pháp nhân
    public string? CompanyAddress { get; set; }           // CompanyAddress — Địa chỉ công ty
    public string? ShowroomAddress { get; set; }          // ShowroomAddress — Địa chỉ showroom
    public string? PhoneNo { get; set; }                  // PhoneNo — Số điện thoại chính
    public string? FaxNo { get; set; }                    // FaxNo — Số fax
    public string? GarageAddress { get; set; }            // GarageAddress — Địa chỉ xưởng dịch vụ
    public string? GaragePhoneNo { get; set; }            // GaragePhoneNo — SĐT xưởng dịch vụ
    public string? GarageFaxNo { get; set; }              // GarageFaxNo — Fax xưởng dịch vụ
    public string? DirectorName { get; set; }             // DirectorName — Tên giám đốc
    public string? DirectorPhoneNo { get; set; }          // DirectorPhoneNo — SĐT giám đốc
    public string? DirectorEmail { get; set; }            // DirectorEmail — Email giám đốc
    public string? SalesManagerName { get; set; }         // SalesManagerName — Tên TP kinh doanh
    public string? SalesManagerPhoneNo { get; set; }      // SalesManagerPhoneNo — SĐT TP kinh doanh
    public string? SalesManagerEmail { get; set; }        // SalesManagerEmail — Email TP kinh doanh
    public string? GarageManagerName { get; set; }        // GarageManagerName — Tên GĐ/TP dịch vụ
    public string? GarageManagerPhoneNo { get; set; }     // GarageManagerPhoneNo — SĐT GĐ/TP dịch vụ
    public string? GarageManagerEmail { get; set; }       // GarageManagerEmail — Email GĐ/TP dịch vụ
    public string? TaxCode { get; set; }                  // TaxCode — Mã số thuế
    public string? ContactName { get; set; }              // ContactName — Người liên hệ
    public string? Remark { get; set; }                   // Remark — Ghi chú
    public string FlagActive { get; set; } = "1";         // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDateTime { get; set; }          // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                  // LogLUBy — Người cập nhật cuối
    public string FlagDealerHTC { get; set; } = "1";      // FlagDealerHTC — Đại lý thuộc HTC ("1"/"0")
    public string? ProvinceCode { get; set; }             // ProvinceCode — Mã tỉnh/thành
    public string FlagHQ { get; set; } = "0";             // FlagHQ — Cờ trụ sở chính HQ ("1"/"0")
    public string? WarrantyStaffInCharge { get; set; }    // WarrantyStaffInCharge — Chuyên viên BH phụ trách
}
