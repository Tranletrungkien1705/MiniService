namespace MiniService.Models;

/// <summary>
/// Danh mục Tổ sửa chữa / Tổ kỹ thuật — port 1:1 Ser_GroupRepair (10 cột nghiệp vụ).
/// Nguồn canonical: SerGroupRepairController.cs &amp; Ser_GroupRepair.cs.
/// </summary>
public class SerGroupRepair : IOrgOwned
{
    public int Id { get; set; }                             // GroupRID — ID tổ sửa chữa
    public Guid OrgId { get; set; }
    public string GroupRNo { get; set; } = "";              // GroupRNo — Mã tổ sửa chữa
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string GroupRName { get; set; } = "";            // GroupRName — Tên tổ sửa chữa
    public string? Note { get; set; }                       // Note — Ghi chú
    public string IsActive { get; set; } = "1";             // IsActive — Hoạt động ("1"/"0")
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục Vị trí lưu kho phụ tùng — port 1:1 Ser_Mst_Location (13 cột nghiệp vụ).
/// Nguồn canonical: SerMstLocationController.cs &amp; Ser_Mst_Location.cs.
/// </summary>
public class SerMstLocation : IOrgOwned
{
    public int Id { get; set; }                             // LocationID — ID vị trí
    public Guid OrgId { get; set; }
    public string LocationCode { get; set; } = "";          // LocationCode — Mã vị trí
    public string LocationName { get; set; } = "";          // LocationName — Tên vị trí
    public int LocationType { get; set; }                   // LocationType — Loại vị trí (số nguyên >= 0)
    public int LocationSurface { get; set; }                // LocationSurface — Diện tích vị trí (số nguyên >= 0)
    public int LocationHight { get; set; }                  // LocationHight — Chiều cao vị trí (số nguyên >= 0)
    public string StockNo { get; set; } = "";               // StockNo — Mã kho phụ tùng
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string IsActive { get; set; } = "1";             // IsActive — Hoạt động ("1"/"0")
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }            // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
}
