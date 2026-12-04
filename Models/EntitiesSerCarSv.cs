namespace MiniService.Models;

/// <summary>
/// Tệp đính kèm RO — port 1:1 từ idn.CarService.Common.Models.Ser_ROAttachment (9 cột nghiệp vụ).
/// </summary>
public class SerROAttachment : IOrgOwned
{
    public int Id { get; set; }                   // ID — ID bản ghi
    public Guid OrgId { get; set; }
    public int ROId { get; set; }                 // ROID — FK báo giá/lệnh SC
    public string? RONo { get; set; }             // RONo — Số báo giá
    public string? AttachmentType { get; set; }   // AttachmentType — Loại đính kèm
    public string? ImagePath { get; set; }        // ImagePath — Đường dẫn file
    public string ImageName { get; set; } = "";   // ImageName — Tên file (bắt buộc)
    public string? ROWPTCode { get; set; }        // ROWPTCode — Loại ảnh bảo hành/sửa chữa
    public string? Remark { get; set; }           // Remark — Giá trị / Ghi chú
    public string FlagHMC { get; set; } = "0";    // FlagHMC — Cờ ảnh gửi HMC ("0"/"1")
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public string? CreatedBy { get; set; }
}

/// <summary>
/// Tài liệu hồ sơ bảo hiểm RO — port 1:1 từ idn.CarService.Common.Models.Ser_InsuranceAttachment (9 cột nghiệp vụ).
/// </summary>
public class SerInsuranceAttachment : IOrgOwned
{
    public int Id { get; set; }                   // InsuranceAttachmentID — ID bản ghi
    public Guid OrgId { get; set; }
    public string? DealerCode { get; set; }       // DealerCode — Mã đại lý
    public string Code { get; set; } = "";        // Code — Mã tài liệu (bắt buộc)
    public string? Name { get; set; }             // Name — Tên tài liệu
    public string? Note { get; set; }             // Note — Ghi chú
    public string MstAttachmentID { get; set; } = ""; // MstAttachmentID — ID danh mục tài liệu (bắt buộc)
    public int ROId { get; set; }                 // ROID — ID báo giá (bắt buộc)
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate
    public string? CreatedBy { get; set; }        // CreatedBy
}

/// <summary>
/// Voucher hội viên MBS áp dụng trên RO — port 1:1 từ idn.CarService.Common.Models.Ser_RO_MemberVoucher (11 cột nghiệp vụ).
/// </summary>
public class SerROMemberVoucher : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Check { get; set; } = "0";      // Check — Cờ áp dụng ("1": áp dụng)
    public int ROId { get; set; }                 // ROID — ID báo giá
    public string MemberNo { get; set; } = "";    // MemberNo — Mã hội viên
    public string VoucherNo { get; set; } = "";   // VoucherNo — Mã voucher
    public decimal PointVCTotal { get; set; }     // PointVCTotal — Điểm voucher ban đầu
    public decimal PointVCRemain { get; set; }    // PointVCRemain — Điểm còn lại
    public decimal PointVCLimit { get; set; }     // PointVCLimit — Giới hạn điểm mỗi lần dùng
    public DateTime? PointExpireDate { get; set; }// PointExpireDate — Ngày hết hạn điểm voucher
    public decimal PointVCUse { get; set; }       // PointVCUse — Điểm sử dụng
    public string FlagActive { get; set; } = "1"; // FlagActive — Cờ hoạt động
    public string FlagEdit { get; set; } = "1";   // FlagEdit — Cờ được sửa ("1": được sửa)
}

/// <summary>
/// Công nợ khách hàng theo RO — port 1:1 từ idn.CarService.Common.Models.Ser_CusDebit (18 cột nghiệp vụ).
/// </summary>
public class SerCusDebit : IOrgOwned
{
    public int Id { get; set; }                   // CusDebitID — ID công nợ
    public Guid OrgId { get; set; }
    public string? DealerCode { get; set; }       // DealerCode — Mã đại lý
    public int CusId { get; set; }                // CusID — ID khách hàng
    public int? ROId { get; set; }                // ROID — ID báo giá/lệnh SC
    public decimal DebitAmount { get; set; }      // DebitAmount — Số tiền công nợ
    public DateTime DebitDate { get; set; } = DateTime.Now; // DebitDate — Ngày phát sinh công nợ
    public string? Note { get; set; }             // Note — Ghi chú (tối đa 500 ký tự)
    public string? InsNo { get; set; }            // InsNo — Mã hãng bảo hiểm (nếu nợ BH)
    public int? StockInID { get; set; }           // StockInID — ID phiếu nhập (nếu có)
    public int? SupplierID { get; set; }          // SupplierID — ID nhà cung cấp (số)
    public string? SupplierIDCode { get; set; }   // SupplierIDCode — Mã chuỗi nhà cung cấp (SUP01/...)
    public string DebitType { get; set; } = "1";  // DebitType — Loại công nợ ("1": KH, "2": BH, "3": NCC)
    public string? RONo { get; set; }             // RONo — Số báo giá
    public string? PlateNo { get; set; }          // PlateNo — Biển số xe
    public string? StockInNo { get; set; }        // StockInNo — Số phiếu nhập
    public DateTime CreatedDate { get; set; } = DateTime.Now; // CreatedDate
    public string? CreatedBy { get; set; }        // CreatedBy
    public DateTime? LogLUDateTime { get; set; }  // LogLUDateTime
    public string? LogLUBy { get; set; }          // LogLUBy
}

/// <summary>
/// Phiếu yêu cầu xuất kho phụ tùng cho RO hoặc Báo giá — sinh/tra bởi SerROController.GetOrCreateStockOutOrderDL &amp; SerInvQuote/SerInvStockOut.
/// </summary>
public class SerStockOutOrder : IOrgOwned
{
    public int Id { get; set; }                   // StockOutOrderID
    public Guid OrgId { get; set; }
    public string OrderNo { get; set; } = "";     // PX-<RONo> hoặc PXBG-<QuoteNo>
    public string? DealerCode { get; set; }
    public int ROId { get; set; }                 // > 0 nếu xuất dịch vụ RO; = 0 nếu xuất thường từ Báo giá
    public string RONo { get; set; } = "";
    public int? QuoteId { get; set; }             // QuoteID — FK báo giá phụ tùng (Xuất thường)
    public string? QuoteNo { get; set; }          // QuoteNo — Số báo giá phụ tùng
    public string StockOutType { get; set; } = "1"; // "1": Xuất dịch vụ (RO), "2": Xuất thường (Báo giá)
    public int? CusId { get; set; }               // CusID — FK khách hàng
    public string? CusName { get; set; }          // CusName — Tên khách hàng
    public string Status { get; set; } = "CRE";   // CRE / FNS
    public string? Note { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public string? CreatedBy { get; set; }
}

/// <summary>
/// Phân công kỹ thuật viên theo từng dòng công việc RO — port 1:1 Ser_ROServiceItemsEngineer (SerROController.cs:14250-14255).
/// </summary>
public class SerROServiceItemEngineer : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ROId { get; set; }                   // ROID — FK RO
    public int ItemId { get; set; }                 // ItemID — FK dòng công việc (RepairLine.Id)
    public string? DealerCode { get; set; }         // DealerCode — Mã đại lý
    public string EngineerId { get; set; } = "";    // EngineerID — Mã kỹ thuật viên
    public string? EngineerName { get; set; }       // EngineerName — Tên kỹ thuật viên
    public string? GroupRId { get; set; }           // GroupRID — Mã tổ kỹ thuật
    public string? GroupRName { get; set; }         // GroupRName — Tên tổ kỹ thuật
    public decimal ActManHour { get; set; }         // ActManHour — Giờ công phân bổ
    public string Status { get; set; } = "0";       // Status — Trạng thái ("0"/"1")
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public string? CreatedBy { get; set; }
}

/// <summary>
/// Bản đồ mã trạng thái chuẩn Ser_RO_Stage (Const.Main.cs) ↔ ROStatus enum.
/// </summary>
public static class SerRoStageCode
{
    public const string Create = "CRE";
    public const string Print = "PRT";
    public const string Wait4Part = "W4P";
    public const string HasPart = "HPA";
    public const string HasRO = "HRO";
    public const string InGarage = "INGA";
    public const string Repaired = "RPRD";
    public const string CheckEnd = "CEND";
    public const string Paid = "PAID";
    public const string Finished = "FNS";
    public const string Reject = "REJ";
    public const string NotResponding = "NORE";

    public static string ToCode(ROStatus s) => s switch
    {
        ROStatus.Created => Create,
        ROStatus.Printed => Print,
        ROStatus.Wait4Part => Wait4Part,
        ROStatus.HasPart => HasPart,
        ROStatus.HasRO => HasRO,
        ROStatus.InGarage => InGarage,
        ROStatus.Repaired => Repaired,
        ROStatus.CheckEnd => CheckEnd,
        ROStatus.Paid => Paid,
        ROStatus.Finished => Finished,
        ROStatus.Rejected => Reject,
        ROStatus.NotResponding => NotResponding,
        _ => Create
    };

    public static ROStatus? FromCode(string? code) => (code ?? "").Trim().ToUpperInvariant() switch
    {
        Create or "0" => ROStatus.Created,
        Print or "1" => ROStatus.Printed,
        Wait4Part or "2" => ROStatus.Wait4Part,
        HasPart or "3" => ROStatus.HasPart,
        HasRO or "4" => ROStatus.HasRO,
        InGarage or "5" => ROStatus.InGarage,
        Repaired or "6" => ROStatus.Repaired,
        CheckEnd or "7" => ROStatus.CheckEnd,
        Paid or "8" => ROStatus.Paid,
        Finished or "9" => ROStatus.Finished,
        Reject or "10" => ROStatus.Rejected,
        NotResponding or "11" => ROStatus.NotResponding,
        _ => null
    };

    public static string StatusNameVi(ROStatus s) => s switch
    {
        ROStatus.Created or ROStatus.Printed or ROStatus.HasRO => "Chờ sửa",
        ROStatus.InGarage => "Đang sửa",
        ROStatus.Repaired => "Sửa xong",
        ROStatus.CheckEnd => "K.Tra C.Cùng",
        ROStatus.Paid => "Thanh toán xong",
        ROStatus.Finished => "Đã giao xe",
        ROStatus.Rejected => "Lệnh hủy",
        ROStatus.Wait4Part or ROStatus.HasPart or ROStatus.NotResponding => "Hủy, Hẹn lại",
        _ => "Không xác định"
    };
}
