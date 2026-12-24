using System.ComponentModel.DataAnnotations.Schema;

namespace MiniService.Models;

// ============================================================================
// WAVE 4 — PORT 1:1 TỪ D:\idocNet\2023.H.CarServices (5 CONTROLLERS LỚN KẾ TIẾP)
// 1. SerInvStockInController.cs (20 actions) -> Ser_Inv_StockIn + Detail
// 2. SerOrderComplainController.cs (18 actions) -> Ser_OrderComplain + AttachFile + Mst
// 3. SerAppController.cs (18 actions) -> Ser_App + ServiceItems + PartItems + Mst_Ser_AppType + Ser_Cavity
// 4. SerTechnicalLibraryController.cs (17 actions) -> Ser_Technical_Library
// 5. SerCampaignMarketingController.cs (17 actions) -> Ser_CampaignMarketing + 5 bảng con
// ============================================================================

/// <summary>
/// Phiếu nhập kho — port 1:1 idn.CarService.Common.Models.Ser_Inv_StockIn (37 cột nghiệp vụ).
/// Nguồn canonical: SerInvStockInController.cs &amp; BizCarSv.Inventory.StockIn.cs.
/// </summary>
public class SerInvStockIn : IOrgOwned
{
    public int Id { get; set; }                                // StockInID — ID phiếu nhập
    public Guid OrgId { get; set; }
    public string StockInNo { get; set; } = "";                // StockInNo — Số phiếu nhập (PN-<Dealer>-<yyMMdd>-<001>)
    public string StockInType { get; set; } = "1";             // StockInType — Loại phiếu nhập ("1": Thường, "2": Điều chỉnh)
    public DateTime StockInDate { get; set; } = DateTime.Now;  // StockInDate — Ngày nhập kho
    public string? Description { get; set; }                   // Description — Mô tả / ghi chú
    public string? DriverName { get; set; }                    // DriverName — Tên tài xế
    public string? DrivingLicense { get; set; }                // DrivingLicense — Giấy phép lái xe
    public string? DriverID { get; set; }                      // DriverID — CMND/CCCD tài xế
    public string? TruckNo { get; set; }                       // TruckNo — Biển số xe tải giao hàng
    public string? StockOutNo { get; set; }                    // StockOutNo — Số phiếu xuất liên kết (nếu có)
    public DateTime? LogLUDateTime { get; set; }               // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                       // LogLUBy — Người cập nhật cuối
    public string SupplierID { get; set; } = "";               // SupplierID — ID nhà cung cấp (bắt buộc)
    public string? UserCode { get; set; }                      // UserCode — Mã nhân viên nhập
    public string Status { get; set; } = SerInvStockInStatusCode.Pending; // Status — "1": Mới tạo, "2": Tiến hành, "3": Kết thúc, "4": Điều chỉnh, "5": Đã hủy
    public string? DealerCode { get; set; }                    // DealerCode — Mã đại lý
    public string? BillNo { get; set; }                        // BillNo — Số hóa đơn NCC
    public string IsAdjustment { get; set; } = "0";            // IsAdjustment — Cờ phiếu điều chỉnh ("1"/"0")
    public string? AdjustmentBy { get; set; }                  // AdjustmentBy — Người điều chỉnh
    public DateTime? AdjustmentDate { get; set; }              // AdjustmentDate — Ngày điều chỉnh
    public string? AdjustmentNote { get; set; }                // AdjustmentNote — Ghi chú điều chỉnh
    public int? OldStockInID { get; set; }                     // OldStockInID — ID phiếu nhập gốc bị điều chỉnh
    public string? RejectBy { get; set; }                      // RejectBy — Người hủy phiếu
    public DateTime? RejectDate { get; set; }                  // RejectDate — Ngày hủy phiếu
    public string? RejectDescription { get; set; }             // RejectDescription — Lý do hủy phiếu
    public int? OrderPartId { get; set; }                      // OrderPartId — FK đơn đặt hàng SerOrderPart.Id
    public string? OrderPartNo { get; set; }                   // OrderPartNo — Số đơn đặt hàng NCC
    public DateTime CreatedDate { get; set; } = DateTime.Now;  // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                     // CreatedBy — Người tạo
    public string? TSTRequestNo { get; set; }                  // TSTRequestNo — Số yêu cầu giao hàng TST
    public string? SupplierName { get; set; }                  // SupplierName — Tên nhà cung cấp
    public string? UserName { get; set; }                      // UserName — Tên nhân viên nhập
    public string? OldStockInNo { get; set; }                  // OldStockInNo — Số phiếu nhập gốc
    public string? OrderPartType { get; set; }                 // OrderPartType — Loại đơn đặt hàng (TST/OTHER)
    public string FlagOrderNCC { get; set; } = "0";            // FlagOrderNCC — Cờ nhập theo ĐH NCC ("1"/"0")
    public string StaffID { get; set; } = "";                  // StaffID — Mã nhân viên lập phiếu (bắt buộc)
    public bool StockCommitted { get; set; }                   // Cờ nội bộ đánh dấu đã cộng tồn kho khi Finished

    [NotMapped]
    public string StatusText => SerInvStockInStatusCode.ToTextVi(Status);

    public List<SerInvStockInDetail> Details { get; set; } = [];
}

/// <summary>
/// Chi tiết phụ tùng phiếu nhập kho — port 1:1 idn.CarService.Common.Models.Ser_Inv_StockInDetail (23 cột nghiệp vụ).
/// </summary>
public class SerInvStockInDetail : IOrgOwned
{
    public int Id { get; set; }                                // StockInDetailIndex — ID dòng chi tiết
    public Guid OrgId { get; set; }
    public int StockInID { get; set; }                         // StockInID — FK SerInvStockIn.Id
    public string StockInNO { get; set; } = "";                // StockInNO — Số phiếu nhập
    public int PartID { get; set; }                            // PartID — FK Part.Id
    public string? PartCode { get; set; }                      // PartCode — Mã phụ tùng
    public string? VieName { get; set; }                       // VieName — Tên tiếng Việt phụ tùng
    public string? Unit { get; set; }                          // Unit — Đơn vị tính
    public decimal Quantity { get; set; }                      // Quantity — Số lượng nhập (> 0)
    public string? Description { get; set; }                   // Description — Mô tả dòng
    public string? StockOutOrderNo { get; set; }               // StockOutOrderNo — Mã lệnh xuất liên quan
    public DateTime? LogLUDateTime { get; set; }               // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                       // LogLUBy — Người cập nhật cuối
    public string? DealerCode { get; set; }                    // DealerCode — Mã đại lý
    public string? PlanLocationID { get; set; }                // PlanLocationID — ID vị trí dự kiến
    public string? PlanLocationName { get; set; }              // PlanLocationName — Tên vị trí dự kiến
    public string? PlanLocationCode { get; set; }              // PlanLocationCode — Mã vị trí dự kiến
    public string? ActualLocationID { get; set; }              // ActualLocationID — ID vị trí thực tế (bắt buộc khi Finished)
    public decimal Price { get; set; }                         // Price — Đơn giá nhập chưa VAT
    public decimal VAT { get; set; } = 10;                     // VAT — Thuế suất VAT (%)
    public decimal InStock { get; set; }                       // InStock — SL tồn khả dụng tại thời điểm nhập
    public decimal BeforeTax { get; set; }                     // BeforeTax — Thành tiền trước thuế (= Price * Quantity)
    public decimal AfterTax { get; set; }                      // AfterTax — Thành tiền sau thuế (= BeforeTax * (1 + VAT/100))
    public string? GCOLCOLOR { get; set; }                     // GCOLCOLOR — Màu hiển thị dòng trên lưới

    [System.Text.Json.Serialization.JsonIgnore]
    public SerInvStockIn StockIn { get; set; } = null!;
}

/// <summary>Danh mục phân loại khiếu nại đơn hàng — port 1:1 Mst_OrderComplainType.</summary>
public class MstOrderComplainType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string OrderComplainType { get; set; } = "";        // OrderComplainType — Mã phân loại KN
    public string OrderComplainTypeName { get; set; } = "";    // OrderComplainTypeName — Tên phân loại KN
    public string FlagActive { get; set; } = "1";              // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDTime { get; set; }
    public string? LogLUBy { get; set; }
}

/// <summary>Danh mục loại hình ảnh đính kèm khiếu nại — port 1:1 Mst_OrderComplainImageType.</summary>
public class MstOrderComplainImageType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string OrderComplainImageType { get; set; } = "";   // OrderComplainImageType — Mã loại hình ảnh
    public string OrderComplainImageName { get; set; } = "";   // OrderComplainImageName — Tên loại hình ảnh
    public string FlagActive { get; set; } = "1";              // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDTime { get; set; }
    public string? LogLUBy { get; set; }
}

/// <summary>
/// Khiếu nại đơn hàng phụ tùng — port 1:1 idn.CarService.Common.Models.Ser_OrderComplain (32 cột nghiệp vụ).
/// Nguồn canonical: SerOrderComplainController.cs.
/// </summary>
public class SerOrderComplain : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string OrderComplainNo { get; set; } = "";          // OrderComplainNo — Số khiếu nại (KN-<Dealer>-<yyMMdd>-<001>)
    public string? DealerCode { get; set; }                    // DealerCode — Mã đại lý
    public string? DealerName { get; set; }                    // DealerName — Tên đại lý
    public string OrderComplainType { get; set; } = "";        // OrderComplainType — Mã phân loại KN
    public string? OrderComplainTypeName { get; set; }         // OrderComplainTypeName — Tên phân loại KN
    public string PartCode { get; set; } = "";                 // PartCode — Mã vật tư khiếu nại
    public string? VieName { get; set; }                       // VieName — Tên vật tư
    public decimal Quantity { get; set; }                      // Quantity — Số lượng khiếu nại (> 0)
    public string? VINCode { get; set; }                       // VINCode — Số khung VIN
    public string? Description { get; set; }                   // Description — Tình trạng hỏng và nguyên nhân ban đầu
    public string? RequestOrderNo { get; set; }                // RequestOrderNo — Số yêu cầu giao hàng
    public string? OrderNo { get; set; }                       // OrderNo — Số đơn đặt hàng
    public string? TSTOrderComplainNo { get; set; }            // TSTOrderComplainNo — Số khiếu nại phía NCC/TST
    public string? TSTEmployeeCode { get; set; }               // TSTEmployeeCode — Nhân viên xử lý phía TST
    public string? TSTSolution { get; set; }                   // TSTSolution — Phương án xử lý của TST
    public string? TSTID { get; set; }                         // TSTID — ID đồng bộ TST
    public DateTime? TSTLUDTime { get; set; }                  // TSTLUDTime — Ngày cập nhật từ TST
    public string? TransportUnit { get; set; }                 // TransportUnit — Đơn vị vận tải (<= 50 ký tự)
    public DateTime? DeliveryDateTime { get; set; }            // DeliveryDateTime — Ngày giao nhận
    public string? DeliveryBy { get; set; }                    // DeliveryBy — Người giao nhận (<= 50 ký tự)
    public string? DeliveryLocation { get; set; }              // DeliveryLocation — Địa chỉ giao hàng (<= 200 ký tự)
    public string? ReceiveBy { get; set; }                     // ReceiveBy — Người nhận hàng (<= 50 ký tự)
    public DateTime? AssembleDateTime { get; set; }            // AssembleDateTime — Ngày lắp ráp
    public string? AssembleBy { get; set; }                    // AssembleBy — Người lắp ráp
    public DateTime CreateDTime { get; set; } = DateTime.Now;  // CreateDTime — Ngày giờ tạo
    public string? CreateBy { get; set; }                      // CreateBy — Người tạo
    public string DMSOrderComplainStatus { get; set; } = SerOrderComplainDmsStatusCode.Pending; // DMSOrderComplainStatus — "P": Mới tạo, "A": Đã gửi
    public string? TSTOrderComplainStatus { get; set; }        // TSTOrderComplainStatus — "1": Chờ duyệt, "15": Đang xử lý, "21": Không chấp thuận, "31": Chấp thuận
    public DateTime? LogLUDTime { get; set; }                  // LogLUDTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                       // LogLUBy — Người cập nhật cuối

    [NotMapped]
    public string DMSOrderComplainStatusName => SerOrderComplainDmsStatusCode.ToTextVi(DMSOrderComplainStatus);
    [NotMapped]
    public string TSTOrderComplainStatusName => SerOrderComplainTstStatusCode.ToTextVi(TSTOrderComplainStatus);

    public List<SerOrderComplainAttachFile> AttachFiles { get; set; } = [];
}

/// <summary>Ảnh đính kèm khiếu nại đơn hàng — port 1:1 Ser_OrderComplainAttachFile (5 cột nghiệp vụ).</summary>
public class SerOrderComplainAttachFile : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int OrderComplainId { get; set; }                   // FK -> SerOrderComplain.Id
    public string OrderComplainNo { get; set; } = "";          // OrderComplainNo — Số khiếu nại
    public string OrderComplainImageType { get; set; } = "";   // OrderComplainImageType — Mã loại hình ảnh
    public string? OrderComplainImageName { get; set; }        // OrderComplainImageName — Tên loại hình ảnh
    public string ImageName { get; set; } = "";                // ImageName — Tên file ảnh
    public string? ImagePath { get; set; }                     // ImagePath — Đường dẫn file ảnh

    [System.Text.Json.Serialization.JsonIgnore]
    public SerOrderComplain OrderComplain { get; set; } = null!;
}

/// <summary>Danh mục loại cuộc hẹn dịch vụ — port 1:1 Mst_Ser_AppType.</summary>
public class MstSerAppType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string AppTypeCode { get; set; } = "";              // AppTypeCode — Mã loại cuộc hẹn
    public string AppTypeName { get; set; } = "";              // AppTypeName — Tên loại cuộc hẹn
}

/// <summary>Danh mục khoang sửa chữa xưởng — port 1:1 Ser_Cavity (15 cột nghiệp vụ).</summary>
public class SerCavity : IOrgOwned
{
    public int Id { get; set; }                                // CavityID
    public Guid OrgId { get; set; }
    public string CavityNo { get; set; } = "";                 // CavityNo — Mã khoang
    public string CavityName { get; set; } = "";               // CavityName — Tên khoang
    public string? CavityType { get; set; }                    // CavityType — Loại khoang (SCC/BDD/SCD)
    public string? NewCavityType { get; set; }                 // NewCavityType — Tên loại khoang (từ Mst_Compartment)
    public string? DealerCode { get; set; }                    // DealerCode — Mã đại lý
    public string? Status { get; set; } = "1";                 // Status — Trạng thái sử dụng ("1": Sẵn sàng, "2": Đang sửa, "0": Ngừng)
    public string IsActive { get; set; } = "1";                // IsActive — Hoạt động ("1"/"0")
    public string? Note { get; set; }                          // Note — Ghi chú
    public DateTime? StartUseDate { get; set; }                // StartUseDate — Ngày bắt đầu sử dụng
    public DateTime? FinishUseDate { get; set; }               // FinishUseDate — Ngày ngừng sử dụng
    public DateTime CreatedDate { get; set; } = DateTime.Now;  // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                     // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }               // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                       // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Cuộc hẹn dịch vụ xưởng — port 1:1 idn.CarService.Common.Models.Ser_App (53 cột nghiệp vụ).
/// Nguồn canonical: SerAppController.cs.
/// </summary>
public class SerApp : IOrgOwned
{
    public int Id { get; set; }                                // AppId — ID cuộc hẹn
    public Guid OrgId { get; set; }
    public string AppNo { get; set; } = "";                    // AppNo — Số cuộc hẹn (HEN-<Dealer>-<yyMMdd>-<001>)
    public string? ReceptionFNo { get; set; }                  // ReceptionFNo — Số phiếu tiếp nhận kiểm tra
    public string? DealerCode { get; set; }                    // DealerCode — Mã đại lý
    public int CusID { get; set; }                             // CusID — FK Customer.Id (bắt buộc)
    public string? CusName { get; set; }                       // CusName — Tên khách hàng
    public string? CusTel { get; set; }                        // CusTel — Điện thoại bàn KH
    public string? CusMobile { get; set; }                     // CusMobile — Di động KH
    public string? CusAddress { get; set; }                    // CusAddress — Địa chỉ KH
    public string? OwnerName { get; set; }                     // OwnerName — Chủ xe
    public string? TaxCode { get; set; }                       // TaxCode — Mã số thuế
    public string? ProvinceCode { get; set; }                  // ProvinceCode — Mã tỉnh/TP
    public string? ProvinceName { get; set; }                  // ProvinceName — Tên tỉnh/TP
    public string? DistrictCode { get; set; }                  // DistrictCode — Mã quận/huyện
    public string? DistrictName { get; set; }                  // DistrictName — Tên quận/huyện
    public int CarID { get; set; }                             // CarID — FK Car.Id (bắt buộc)
    public string? PlateNo { get; set; }                       // PlateNo — Biển số xe
    public string? FrameNo { get; set; }                       // FrameNo — Số khung VIN
    public string? EngineNo { get; set; }                      // EngineNo — Số máy
    public string? ColorCode { get; set; }                     // ColorCode — Mã màu xe
    public string? ProductionCode { get; set; }                // ProductionCode — Mã sản xuất
    public string? ProductYear { get; set; }                   // ProductYear — Năm sản xuất
    public string? MemberCarID { get; set; }                   // MemberCarID — ID xe hội viên MBS
    public string? TradeMarkCode { get; set; }                 // TradeMarkCode — Mã hiệu xe
    public string? TradeMarkName { get; set; }                 // TradeMarkName — Tên hiệu xe
    public string? ModelID { get; set; }                       // ModelID — ID model
    public string? ModelName { get; set; }                     // ModelName — Tên model
    public string? TrademarkNameModel { get; set; }            // TrademarkNameModel — Hãng - Model ghép
    public string? UserName { get; set; }                      // UserName — Tên người tạo
    public string? Creator { get; set; }                       // Creator — Mã người tạo
    public string Source { get; set; } = "DMS";                // Source — Nguồn đặt hẹn (DMS/OSHCC/APP)
    public string? EngineerName { get; set; }                  // EngineerName — Tên CVDV tiếp nhận
    public string? CVDVCode { get; set; }                      // CVDVCode — Mã CVDV tiếp nhận
    public string CavityID { get; set; } = "";                 // CavityID — ID khoang sửa chữa (bắt buộc)
    public string? CavityName { get; set; }                    // CavityName — Tên khoang sửa chữa
    public string? sc_CavityNo { get; set; }                   // sc_CavityNo — Mã khoang chuẩn
    public string? sc_CavityName { get; set; }                 // sc_CavityName — Tên khoang chuẩn
    public string? se_EngineerNo { get; set; }                 // se_EngineerNo — Mã KTV
    public string? se_EngineerId { get; set; }                 // se_EngineerId — ID KTV
    public string? se_EngineerName { get; set; }               // se_EngineerName — Tên KTV
    public string? srf_ReceptionFNo { get; set; }              // srf_ReceptionFNo — Số phiếu tiếp nhận F
    public DateTime AppDateTimeFrom { get; set; }              // AppDateTimeFrom — Ngày hẹn (bắt buộc)
    public string AppTimeFrom { get; set; } = "08:00:00";      // AppTimeFrom — Giờ hẹn bắt đầu (HH:mm:ss)
    public DateTime AppDateTime { get; set; }                  // AppDateTime — Ngày dự kiến giao xe (bắt buộc)
    public string AppTime { get; set; } = "17:00:00";          // AppTime — Giờ dự kiến giao xe (HH:mm:ss)
    public string AppStatus { get; set; } = SerAppStatusCode.Pending; // AppStatus — "1": Mới tạo, "2": Xác nhận, "3": Tiếp nhận, "4": Hủy, "5": Đã liên hệ
    public string? CusRequest { get; set; }                    // CusRequest — Yêu cầu khách hàng
    public string AppTypeCode { get; set; } = "";              // AppTypeCode — Mã loại cuộc hẹn (bắt buộc)
    public int? ROID { get; set; }                             // ROID — FK RepairOrder.Id (nếu gắn báo giá)
    public string? RONo { get; set; }                          // RONo — Số báo giá/RO
    public string? InsNo { get; set; }                         // InsNo — Mã hãng bảo hiểm
    public string? Note { get; set; }                          // Note — Ghi chú
    public DateTime CreatedDate { get; set; } = DateTime.Now;  // CreatedDate — Ngày tạo
    public DateTime? LogLUDateTime { get; set; }               // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                       // LogLUBy — Người cập nhật cuối

    [NotMapped]
    public string NewAppStatus => SerAppStatusCode.ToTextVi(AppStatus);

    public List<SerAppServiceItem> ServiceItems { get; set; } = [];
    public List<SerAppPartItem> PartItems { get; set; } = [];
}

/// <summary>Công việc dự kiến của cuộc hẹn — port 1:1 Ser_AppServiceItems (7 cột nghiệp vụ).</summary>
public class SerAppServiceItem : IOrgOwned
{
    public int Id { get; set; }                                // ItemID
    public Guid OrgId { get; set; }
    public int AppId { get; set; }                             // AppId — FK SerApp.Id
    public string SerID { get; set; } = "";                    // SerID — ID công việc
    public string? SerCode { get; set; }                       // SerCode — Mã công việc
    public string? SerName { get; set; }                       // SerName — Tên công việc
    public string? Note { get; set; }                          // Note — Ghi chú
    public decimal StdManHour { get; set; } = 1;               // StdManHour — Giờ định mức tiêu chuẩn

    [System.Text.Json.Serialization.JsonIgnore]
    public SerApp App { get; set; } = null!;
}

/// <summary>Phụ tùng dự kiến của cuộc hẹn — port 1:1 Ser_AppPartItems (10 cột nghiệp vụ).</summary>
public class SerAppPartItem : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int AppId { get; set; }                             // AppId — FK SerApp.Id
    public int PartID { get; set; }                            // PartID — ID phụ tùng
    public string? PartCode { get; set; }                      // PartCode — Mã phụ tùng
    public string? VieName { get; set; }                       // VieName — Tên tiếng Việt phụ tùng
    public string? EngName { get; set; }                       // EngName — Tên tiếng Anh phụ tùng
    public string? Unit { get; set; }                          // Unit — Đơn vị tính
    public decimal InventoryQuantity { get; set; }             // InventoryQuantity — Số lượng tồn kho
    public decimal Quantity { get; set; }                      // Quantity — Số lượng dự kiến
    public string? Note { get; set; }                          // Note — Ghi chú
    public decimal Need { get; set; }                          // Need — Số lượng cần

    [System.Text.Json.Serialization.JsonIgnore]
    public SerApp App { get; set; } = null!;
}

/// <summary>
/// Thư viện kỹ thuật / Trường hợp sửa chữa — port 1:1 idn.CarService.Common.Models.Ser_Technical_Library (19 cột nghiệp vụ).
/// Nguồn canonical: SerTechnicalLibraryController.cs.
/// </summary>
public class SerTechnicalLibrary : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TechnicalLibraryCode { get; set; } = "";     // TechnicalLibraryCode — Mã kỹ thuật (TL-<Dealer>-<yyMMdd>-<001>)
    public string? DealerCode { get; set; }                    // DealerCode — Mã đại lý
    public string? DealerName { get; set; }                    // DealerName — Tên đại lý
    public string? PlateNo { get; set; }                       // PlateNo — Biển số xe (bắt buộc khi Phản tu)
    public string Model { get; set; } = "";                    // Model — Model xe (bắt buộc)
    public string Engine { get; set; } = "";                   // Engine — Động cơ (bắt buộc)
    public string? Gear { get; set; }                          // Gear — Hộp số (bắt buộc khi Thông thường)
    public string Version { get; set; } = "";                  // Version — Đời xe (bắt buộc)
    public string ReRepairType { get; set; } = "";             // ReRepairType — Loại hình sửa chữa phản tu (bắt buộc)
    public string? ReRepairRemark { get; set; }                // ReRepairRemark — Nội dung sửa chữa trước (bắt buộc khi Phản tu)
    public string ReRepairFeedback { get; set; } = "";         // ReRepairFeedback — Ý kiến KH phản tu / Triệu chứng (bắt buộc)
    public string ReRepairReason { get; set; } = "";           // ReRepairReason — Nguyên nhân (bắt buộc)
    public string ReRepairSolution { get; set; } = "";         // ReRepairSolution — Giải pháp khắc phục (bắt buộc)
    public string? ExclusionTest { get; set; }                 // ExclusionTest — Kiểm tra loại trừ (bắt buộc khi Thông thường)
    public string Type { get; set; } = SerTechnicalLibraryTypeCode.Normal; // Type — "0": Thông thường, "1": Phản tu
    public string? Remark { get; set; }                        // Remark — Ghi chú duyệt HQ
    public string IsActive { get; set; } = "0";                // IsActive — "0": Chờ duyệt, "1": Đã duyệt (Active)
    public DateTime? ApprovedDate { get; set; }                // ApprovedDate — Ngày HTC duyệt
    public string? ApprovedBy { get; set; }                    // ApprovedBy — Người HTC duyệt
    public DateTime CreatedDate { get; set; } = DateTime.Now;  // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                     // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }               // LogLUDateTime — Ngày cập nhật cuối
    public string? LogLUBy { get; set; }                       // LogLUBy — Người cập nhật cuối

    [NotMapped]
    public string TypeName => SerTechnicalLibraryTypeCode.ToTextVi(Type);
}

/// <summary>
/// Chiến dịch Marketing dịch vụ — port 1:1 idn.CarService.Common.Models.Ser_CampaignMarketing (16 cột nghiệp vụ).
/// Nguồn canonical: SerCampaignMarketingController.cs &amp; BizCarSv.CampaignMarketing.cs.
/// </summary>
public class SerCampaignMarketing : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string CamMarketingNo { get; set; } = "";           // CamMarketingNo — Mã chiến dịch (MK-<yyMMdd>-<001>)
    public DateTime CreateDTime { get; set; } = DateTime.Now;  // CreateDTime — Ngày tạo
    public string? CreateBy { get; set; }                      // CreateBy — Người tạo
    public string CamMarketingName { get; set; } = "";         // CamMarketingName — Tên chiến dịch (bắt buộc)
    public string? CamMarketingDesc { get; set; }              // CamMarketingDesc — Nội dung chiến dịch
    public DateTime? EffDateStart { get; set; }                // EffDateStart — Ngày hiệu lực từ
    public DateTime? WarrantyDateStart { get; set; }           // WarrantyDateStart — Ngày kích hoạt BH từ
    public DateTime? EffDateEnd { get; set; }                  // EffDateEnd — Ngày hiệu lực đến (>= EffDateStart)
    public DateTime? WarrantyDateEnd { get; set; }             // WarrantyDateEnd — Ngày kích hoạt BH đến (>= WarrantyDateStart)
    public string? ConditionPlateNo { get; set; }              // ConditionPlateNo — Đầu biển số (phân cách dấu phẩy)
    public string? ConditionDealer { get; set; }               // ConditionDealer — Đại lý áp dụng (phân cách dấu phẩy)
    public string? ConditionFullVIN { get; set; }              // ConditionFullVIN — Danh sách Full VIN tóm tắt
    public string? ConditionVIN { get; set; }                  // ConditionVIN — VIN chứa ký tự (phân cách dấu phẩy)
    public DateTime? ApprDTime { get; set; }                   // ApprDTime — Ngày duyệt
    public string? ApprBy { get; set; }                        // ApprBy — Người duyệt
    public string CamMarketingStatus { get; set; } = SerCamMarketingStatusCode.Pending; // CamMarketingStatus — "P": Mới tạo, "A": Đã duyệt
    public DateTime? LogLUDateTime { get; set; }               // LogLUDateTime
    public string? LogLUBy { get; set; }                       // LogLUBy

    [NotMapped]
    public string CamMarketingStatusText => SerCamMarketingStatusCode.ToTextVi(CamMarketingStatus);

    public List<SerCampaignMarketingPart> Parts { get; set; } = [];
    public List<SerCampaignMarketingVIN> VINs { get; set; } = [];
    public List<SerCampaignMarketingFullVIN> FullVINs { get; set; } = [];
    public List<SerCampaignMarketingDealer> Dealers { get; set; } = [];
    public List<SerCampaignMarketingPlateNo> PlateNos { get; set; } = [];
}

/// <summary>Phụ tùng áp dụng trong chiến dịch Marketing — port 1:1 Ser_CampaignMarketingPart.</summary>
public class SerCampaignMarketingPart : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int CampaignMarketingId { get; set; }               // FK -> SerCampaignMarketing.Id
    public string CamMarketingNo { get; set; } = "";           // CamMarketingNo — Mã chiến dịch
    public string PartCode { get; set; } = "";                 // PartCode — Mã phụ tùng
    public decimal PercentDiscount { get; set; }               // PercentDiscount — % giảm giá [0..100]
    public string CamMarketingPartStatus { get; set; } = SerCamMarketingStatusCode.Pending; // P/A

    [System.Text.Json.Serialization.JsonIgnore]
    public SerCampaignMarketing Campaign { get; set; } = null!;
}

/// <summary>Ký tự VIN áp dụng chiến dịch Marketing — port 1:1 Ser_CampaignMarketingVIN.</summary>
public class SerCampaignMarketingVIN : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int CampaignMarketingId { get; set; }               // FK -> SerCampaignMarketing.Id
    public string CamMarketingNo { get; set; } = "";
    public string VIN { get; set; } = "";                      // VIN — Chuỗi ký tự VIN
    public string CamMarketingVINStatus { get; set; } = SerCamMarketingStatusCode.Pending;

    [System.Text.Json.Serialization.JsonIgnore]
    public SerCampaignMarketing Campaign { get; set; } = null!;
}

/// <summary>Danh sách Full VIN áp dụng chiến dịch Marketing — port 1:1 Ser_CampaignMarketingFullVIN.</summary>
public class SerCampaignMarketingFullVIN : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int CampaignMarketingId { get; set; }               // FK -> SerCampaignMarketing.Id
    public string CamMarketingNo { get; set; } = "";
    public string FullVIN { get; set; } = "";                  // FullVIN — Số khung đầy đủ 17 ký tự
    public string CamMarketingFullVINStatus { get; set; } = SerCamMarketingStatusCode.Pending;

    [System.Text.Json.Serialization.JsonIgnore]
    public SerCampaignMarketing Campaign { get; set; } = null!;
}

/// <summary>Đại lý áp dụng chiến dịch Marketing — port 1:1 Ser_CampaignMarketingDealer.</summary>
public class SerCampaignMarketingDealer : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int CampaignMarketingId { get; set; }               // FK -> SerCampaignMarketing.Id
    public string CamMarketingNo { get; set; } = "";
    public string DealerCode { get; set; } = "";               // DealerCode — Mã đại lý
    public string CamMarketingDealerStatus { get; set; } = SerCamMarketingStatusCode.Pending;

    [System.Text.Json.Serialization.JsonIgnore]
    public SerCampaignMarketing Campaign { get; set; } = null!;
}

/// <summary>Đầu biển số áp dụng chiến dịch Marketing — port 1:1 Ser_CampaignMarketingPlateNo.</summary>
public class SerCampaignMarketingPlateNo : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int CampaignMarketingId { get; set; }               // FK -> SerCampaignMarketing.Id
    public string CamMarketingNo { get; set; } = "";
    public string StartPlateNo { get; set; } = "";             // StartPlateNo — Đầu biển số
    public string CamMarketingPlateNoStatus { get; set; } = SerCamMarketingStatusCode.Pending;

    [System.Text.Json.Serialization.JsonIgnore]
    public SerCampaignMarketing Campaign { get; set; } = null!;
}

// ============================================================================
// MÃ TRẠNG THÁI CHUẨN CANONICAL (Const.Main.cs & Const.Main.BE.cs)
// ============================================================================

/// <summary>Mã trạng thái Phiếu nhập kho chuẩn (Const.Main.cs#L18986).</summary>
public static class SerInvStockInStatusCode
{
    public const string Pending = "1";
    public const string Executing = "2";
    public const string Finished = "3";
    public const string Adjustment = "4";
    public const string Reject = "5";

    public static string ToTextVi(string? status) => (status ?? "").Trim() switch
    {
        Pending => "Mới tạo",
        Executing => "Tiến hành",
        Finished => "Kết thúc",
        Adjustment => "Đã điều chỉnh",
        Reject => "Đã hủy",
        _ => "Không xác định"
    };
}

/// <summary>Mã trạng thái Khiếu nại đơn hàng DMS chuẩn (Const.Main.cs#L19379).</summary>
public static class SerOrderComplainDmsStatusCode
{
    public const string Pending = "P";
    public const string Approved = "A";

    public static string ToTextVi(string? status) => (status ?? "").Trim().ToUpperInvariant() switch
    {
        Pending => "Mới tạo",
        Approved => "Đã gửi",
        _ => "Không xác định"
    };
}

/// <summary>Mã trạng thái Khiếu nại đơn hàng TST/NCC chuẩn (Const.Main.cs#L19385).</summary>
public static class SerOrderComplainTstStatusCode
{
    public const string Processing = "1";
    public const string Pending = "15";
    public const string Rejected = "21";
    public const string Approved = "31";

    public static string ToTextVi(string? status) => (status ?? "").Trim() switch
    {
        Processing => "Chờ duyệt",
        Pending => "Đang xử lý",
        Rejected => "Không chấp thuận khiếu nại",
        Approved => "Chấp thuận khiếu nại",
        _ => ""
    };
}

/// <summary>Mã trạng thái Lịch hẹn dịch vụ chuẩn (Const.Main.BE.cs#L1935).</summary>
public static class SerAppStatusCode
{
    public const string Pending = "1";
    public const string Confirm = "2";
    public const string Approve = "3";
    public const string Cancel = "4";
    public const string Contacted = "5";

    public static string ToTextVi(string? status) => (status ?? "").Trim() switch
    {
        Pending => "Mới tạo",
        Confirm => "Xác nhận",
        Approve => "Tiếp nhận",
        Cancel => "Hủy",
        Contacted => "Đã liên hệ và chưa xác nhận",
        _ => "Không xác định"
    };
}

/// <summary>Mã loại Thư viện kỹ thuật chuẩn (Const.Main.cs#L19267).</summary>
public static class SerTechnicalLibraryTypeCode
{
    public const string Normal = "0";
    public const string ReRepair = "1";

    public static string ToTextVi(string? type) => (type ?? "").Trim() switch
    {
        Normal => "Thông thường",
        ReRepair => "Phản tu",
        _ => "Không xác định"
    };
}

/// <summary>Mã trạng thái Chiến dịch Marketing chuẩn (Const.Main.BE.cs#L1930).</summary>
public static class SerCamMarketingStatusCode
{
    public const string Pending = "P";
    public const string Approve = "A";
    public const string Stopped = "C";

    public static string ToTextVi(string? status) => (status ?? "").Trim().ToUpperInvariant() switch
    {
        Pending => "Mới tạo",
        Approve => "Đã duyệt",
        Stopped => "Đã ngừng",
        _ => "Không xác định"
    };
}
