namespace MiniService.Models;

public static class StockMoveKind
{
    public const string In = "IN";            // nhập theo phiếu
    public const string Receive = "RECEIVE";  // nhập nhanh
    public const string Out = "OUT";          // xuất
    public const string Undo = "UNDO";        // hoàn tác / hủy chứng từ
    public const string Return = "RETURN";    // trả nhà cung cấp
    public const string Count = "COUNT";      // kiểm kê, sửa tồn
}

/// <summary>Sổ kho: mỗi lần đổi tồn một dòng, chỉ thêm, không sửa, không xóa.</summary>
public class StockMove : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string? DealerCode { get; set; }
    public int PartId { get; set; }
    public string PartCode { get; set; } = "";
    public decimal Delta { get; set; }        // + nhập, - xuất
    public decimal Balance { get; set; }      // tồn sau khi đổi
    public decimal UnitCost { get; set; }     // giá vốn sau khi đổi
    public decimal CostBefore { get; set; }   // giá vốn trước khi đổi, dùng để hoàn khi hủy phiếu nhập
    public string Kind { get; set; } = "";
    public string? RefNo { get; set; }
    public int? ROId { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string? CreatedBy { get; set; }
}
