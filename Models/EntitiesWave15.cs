namespace MiniService.Models;

/// <summary>
/// Lịch sử trạng thái / từ chối báo giá sửa chữa — port 1:1 Ser_ROHistory (4 cột nghiệp vụ + DealerCode/RONo).
/// Nguồn canonical: SerROHistoryController.cs &amp; Ser_ROHistory.cs.
/// </summary>
public class SerROHistory : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý (phân quyền DL)
    public int ROID { get; set; }                           // ROID — ID báo giá / lệnh sửa chữa
    public string RONo { get; set; } = "";                  // RONo — Số báo giá / lệnh sửa chữa
    public string Status { get; set; } = "";                // Status — Trạng thái lịch sử (ví dụ REJ)
    public DateTime HistoryDate { get; set; } = DateTime.Now; // HistoryDate — Ngày thao tác
    public string? Note { get; set; }                       // Note — Ghi chú / lý do
    public string? CreatedBy { get; set; }                  // CreatedBy — Người thao tác
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày ghi nhận
}

/// <summary>
/// Liên kết lệnh xuất kho và phiếu xuất kho — port 1:1 Ser_Inv_StockOutOrderStockOut (5 cột nghiệp vụ + DealerCode/ROID).
/// Nguồn canonical: SerInvStockOutOrderStockOutController.cs &amp; Ser_Inv_StockOutOrderStockOut.cs.
/// </summary>
public class SerInvStockOutOrderStockOut : IOrgOwned
{
    public int Id { get; set; }                             // StockOutOrderStockOutID — ID bản ghi
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public int ROID { get; set; }                           // ROID — ID lệnh sửa chữa
    public int StockOutOrderID { get; set; }                // StockOutOrderID — Mã YC xuất
    public string StockOutOrderNo { get; set; } = "";       // StockOutOrderNo — Số YC xuất
    public int StockOutID { get; set; }                     // StockOutID — ID phiếu xuất
    public string StockOutNo { get; set; } = "";            // StockOutNo — Số phiếu xuất
    public string? CreatedBy { get; set; }                  // CreatedBy — Người tạo
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate — Ngày tạo
}

/// <summary>
/// Tra cứu thông tin vật tư phụ tùng TST — port 1:1 Mst_Product_Lookup (10 cột nghiệp vụ).
/// Nguồn canonical: TSTPartController.cs &amp; Mst_Product_Lookup.cs.
/// </summary>
public class MstProductLookup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ProductCodeUser { get; set; } = "";       // ProductCodeUser — Mã vật tư
    public string ProductName { get; set; } = "";           // ProductName — Tên vật tư
    public string? UnitCode { get; set; }                   // UnitCode — Mã đơn vị
    public string? UnitName { get; set; }                   // UnitName — Tên đơn vị đặt hàng
    public decimal QtyOrderMin { get; set; }                // QtyOrderMin — Số lượng đặt hàng tối thiểu
    public decimal VATRate { get; set; }                    // VATRate — Tỉ lệ VAT
    public string? Remark { get; set; }                     // Remark — Ghi chú
    public string? ProductCodeUserOld { get; set; }         // ProductCodeUserOld — Mã vật tư cũ
    public string? ProductCodeUserNew { get; set; }         // ProductCodeUserNew — Mã vật tư mới
    public string? CarType { get; set; }                    // CarType — Loại xe
}

/// <summary>
/// Bảng giá tra cứu phụ tùng TST theo loại đơn/kênh — port 1:1 Mst_Product_LookupPrice (5 cột nghiệp vụ).
/// Nguồn canonical: TSTPartController.cs &amp; Mst_Product_LookupPrice.cs.
/// </summary>
public class MstProductLookupPrice : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ProductCodeUser { get; set; } = "";       // ProductCodeUser — Mã vật tư
    public string OrderType { get; set; } = "";             // OrderType — Loại đơn hàng
    public string? OrderTypeName { get; set; }              // OrderTypeName — Tên loại đơn hàng
    public string? ChannelCode { get; set; }                // ChannelCode — Kênh bán hàng
    public decimal PriceBeforeVAT { get; set; }             // PriceBeforeVAT — Giá trước VAT
}

/// <summary>
/// Tồn kho các kho NPP khi tra cứu phụ tùng TST — port 1:1 Mst_Product_LookupInv (4 cột nghiệp vụ).
/// Nguồn canonical: TSTPartController.cs &amp; Mst_Product_LookupInv.cs.
/// </summary>
public class MstProductLookupInv : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ProductCodeUser { get; set; } = "";       // ProductCodeUser — Mã phụ tùng người dùng
    public decimal QtyDA { get; set; }                      // QtyDA — Tồn ĐA (Đông Anh)
    public decimal QtyCM { get; set; }                      // QtyCM — Tồn CM (Chúc Sơn / Chu Lai)
    public decimal QtyHM { get; set; }                      // QtyHM — Tồn HCM
}

/// <summary>
/// Chi tiết phiếu giao hàng phụ tùng — port 1:1 Shp_ShippingNoteDtl (24 cột nghiệp vụ).
/// Nguồn canonical: TSTPartController.cs (SearchForProductDL) &amp; Shp_ShippingNoteDtl.cs.
/// </summary>
public class ShpShippingNoteDtl : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ProductCodeUser { get; set; } = "";       // ProductCodeUser — Mã vật tư
    public string ProductName { get; set; } = "";           // ProductName — Tên vật tư
    public string? UnitCode { get; set; }                   // UnitCode — Mã đơn vị
    public string? UnitName { get; set; }                   // UnitName — Tên đơn vị đặt hàng
    public decimal VATRate { get; set; }                    // VATRate — Tỉ lệ VAT
    public string ShpNoteNo { get; set; } = "";             // ShpNoteNo — Số phiếu vận chuyển
    public string? PackageCode { get; set; }                // PackageCode — Mã kiện hàng
    public string? ProductCode { get; set; }                // ProductCode — Mã vật tư hệ thống
    public string? OrderDLNoSys { get; set; }               // OrderDLNoSys — Số đơn hàng đại lý hệ thống
    public string? OrderDLNo { get; set; }                  // OrderDLNo — Số đơn hàng đặt hàng đại lý
    public decimal Quantity { get; set; }                   // Quantity — Số lượng
    public string? IF_InvOutNo { get; set; }                // IF_InvOutNo — Số phiếu xuất kho
    public string? VATRateCode { get; set; }                // VATRateCode — Mã VAT
    public DateTime? ActualReceiptDTimeUTC { get; set; }    // ActualReceiptDTimeUTC — Ngày giao nhận
    public decimal UPAfterDC { get; set; }                  // UPAfterDC — Đơn giá sau CK
    public decimal TPAfterDC { get; set; }                  // TPAfterDC — Thành tiền sau CK (trước VAT)
    public decimal ValVAT { get; set; }                     // ValVAT — Tiền VAT
    public decimal TPAfterVAT { get; set; }                 // TPAfterVAT — Tổng tiền sau VAT
    public DateTime? ApprDTimeUTC { get; set; }             // ApprDTimeUTC — Thời điểm duyệt (ngày xuất kho)
    public string DealerCode { get; set; } = "";            // DealerCode — Mã đại lý
    public string? DealerName { get; set; }                 // DealerName — Tên đại lý
    public int? PartID { get; set; }                        // PartID — ID phụ tùng
    public string? BalanceLocationCode { get; set; }        // BalanceLocationCode — Mã vị trí tồn
    public int? BalanceLocationID { get; set; }             // BalanceLocationID — ID vị trí tồn
}
