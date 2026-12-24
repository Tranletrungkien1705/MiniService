using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public record InvDash(int Parts, int LowStock, decimal StockValue, int StockOutsToday);

public interface IInventoryService
{
    Task<List<Part>> PartsAsync(string? q);
    Task<(bool ok, string msg, int id)> CreatePartAsync(Part p);
    Task<(bool ok, string msg)> ReceiveAsync(int partId, int qty);           // nhập kho
    Task<(bool ok, string msg)> IssueStockAsync(int partId, int qty, int? roId, string? reason);  // xuất kho
    Task<List<StockOut>> StockOutsAsync(int? roId);
    Task<(bool ok, string msg, decimal total, int issued)> SettleAsync(int roId, PayMethod method, string? note); // quyết toán
    Task<List<Payment>> PaymentsAsync(int roId);
    Task<InvDash> DashboardAsync();
}

public class InventoryService(AppDbContext db, ILogger<InventoryService> log, IRoService ros) : IInventoryService
{
    public Task<List<Part>> PartsAsync(string? q)
    {
        var query = db.Parts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = SerCustomerCarService.LikePat(q);
            query = query.Where(p => EF.Functions.Like(p.Name, pat, "\\") || EF.Functions.Like(p.Code, pat, "\\"));
        }
        return query.OrderBy(p => p.Code).AsNoTracking().ToListAsync();
    }

    public Task<(bool ok, string msg, int id)> CreatePartAsync(Part p) => StockTx.RunAsync(db, () => CreatePartCoreAsync(p), r => r.ok);

    private async Task<(bool ok, string msg, int id)> CreatePartCoreAsync(Part p)
    {
        if (string.IsNullOrWhiteSpace(p.Name)) return (false, "Cần tên phụ tùng.", 0);
        if (p.Price < 0 || p.Cost < 0 || p.OnHand < 0 || p.VAT is < 0 or > 100) return (false, "Giá, giá vốn, tồn không được âm; VAT từ 0 đến 100.", 0);
        if (string.IsNullOrWhiteSpace(p.Code)) p.Code = "PT" + (await db.Parts.CountAsync() + 1).ToString("D3");
        if (await db.Parts.AnyAsync(x => x.Code == p.Code)) return (false, "Mã phụ tùng đã tồn tại.", 0);
        if (p.Price is < 0 or > PartStock.MaxPrice || p.Cost is < 0 or > PartStock.MaxPrice) return (false, "Giá bán và giá vốn phải từ 0 trở lên.", 0);
        var opening = PartStock.Qty(p);
        if (opening is < 0 or > PartStock.MaxQty) return (false, "Số tồn không hợp lệ.", 0);
        p.Quantity = 0; p.OnHand = 0;
        db.Parts.Add(p); await db.SaveChangesAsync();
        PartStock.SetTo(db, p, opening, null, p.CreatedBy, "Tồn đầu khi thêm phụ tùng"); await db.SaveChangesAsync();
        return (true, "Đã thêm phụ tùng.", p.Id);
    }

    public Task<(bool ok, string msg)> ReceiveAsync(int partId, int qty) => StockTx.RunAsync(db, () => ReceiveCoreAsync(partId, qty), r => r.ok);

    private async Task<(bool ok, string msg)> ReceiveCoreAsync(int partId, int qty)
    {
        if (qty <= 0) return (false, "Số lượng phải > 0.");
        if (qty > PartStock.MaxQty) return (false, $"Số lượng tối đa mỗi lần là {PartStock.MaxQty:N0}.");
        var p = await db.Parts.FirstOrDefaultAsync(x => x.Id == partId);
        if (p == null) return (false, "Không tìm thấy phụ tùng.");
        PartStock.Move(db, p, qty, StockMoveKind.Receive, null, null, note: "Nhập nhanh"); await db.SaveChangesAsync();
        return (true, $"Đã nhập {qty} {p.Unit}. Tồn: {PartStock.Qty(p):0.##}.");
    }

    // Xuất kho: KHÔNG cho âm tồn.
    public Task<(bool ok, string msg)> IssueStockAsync(int partId, int qty, int? roId, string? reason) => StockTx.RunAsync(db, () => IssueStockCoreAsync(partId, qty, roId, reason), r => r.ok);

    private async Task<(bool ok, string msg)> IssueStockCoreAsync(int partId, int qty, int? roId, string? reason)
    {
        if (qty <= 0) return (false, "Số lượng phải > 0.");
        var p = await db.Parts.FirstOrDefaultAsync(x => x.Id == partId);
        if (p == null) return (false, "Không tìm thấy phụ tùng.");
        var stock = PartStock.Qty(p);
        if (stock < qty) return (false, $"Tồn kho không đủ (còn {stock:0.##} {p.Unit}, cần {qty}).");
        var held = (await PartStock.ReservedByOthersAsync(db, [partId], roId, null, null)).GetValueOrDefault(partId);
        if (stock - held < qty) return (false, $"Tồn kho không đủ: còn {stock:0.##} {p.Unit} nhưng đang giữ {held:0.##} cho lệnh khác, cần {qty}.");
        string? roCode = null;
        if (roId.HasValue) roCode = (await db.ROs.FirstOrDefaultAsync(r => r.Id == roId))?.Code;
        var code = PartStock.NextOutCode();
        PartStock.Move(db, p, -qty, StockMoveKind.Out, code, null, roId, reason);
        db.StockOuts.Add(new StockOut
        {
            Code = code, PartId = p.Id, PartName = p.Name,
            Quantity = qty, UnitPrice = p.Price, ROId = roId, ROCode = roCode, Reason = reason
        });
        await db.SaveChangesAsync();
        log.LogInformation("Xuất kho {Part} x{Qty} (RO={RO}), tồn còn {OnHand}", p.Code, qty, roCode, p.OnHand);
        return (true, $"Đã xuất {qty} {p.Unit} {p.Name}. Tồn còn {p.OnHand}.");
    }

    public Task<List<StockOut>> StockOutsAsync(int? roId)
    {
        var q = db.StockOuts.AsNoTracking().AsQueryable();
        if (roId.HasValue) q = q.Where(s => s.ROId == roId.Value);
        return q.OrderByDescending(s => s.Id).Take(300).ToListAsync();
    }

    // Quyết toán RO: ghi nhận thanh toán (tính cả Factor & VAT) + tự xuất kho phụ tùng + cập nhật trạng thái RO trong 1 transaction.
    public async Task<(bool ok, string msg, decimal total, int issued)> SettleAsync(int roId, PayMethod method, string? note)
    {
        var r = await StockTx.RunAsync(db, () => SettleCoreAsync(roId, method, note), x => x.ok);
        // Sau commit, để dịch vụ hóa đơn và tích điểm không giữ khóa kho.
        return r.ok ? r with { msg = $"{RoService.PaidMsg(await ros.AfterPaidAsync(roId))} {r.msg}" } : r;
    }

    private async Task<(bool ok, string msg, decimal total, int issued)> SettleCoreAsync(int roId, PayMethod method, string? note)
    {
        await RoService.LockRoAsync(db, roId);
        var ro = await db.ROs.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return (false, "Không tìm thấy RO.", 0, 0);
        if (ro.Status is ROStatus.Rejected or ROStatus.NotResponding) return (false, "RO đã hủy — không quyết toán.", 0, 0);
        if (ro.Lines.Sum(l => l.AfterVatAmount) <= 0) return (false, "RO chưa có chi phí.", 0, 0);
        if (await RoService.CollectAsync(db, ro, method, note) is { } err) return (false, err, 0, 0);
        var issued = db.ChangeTracker.Entries<StockOut>().Count(e => e.State == EntityState.Added);
        await db.SaveChangesAsync();
        log.LogInformation("Quyết toán RO {RO}: {Total}, xuất kho {Issued} dòng", ro.Code, ro.AmountEndInv, issued);
        return (true, $"Số khách phải trả {ro.AmountEndInv:N0}đ ({method}). Xuất kho {issued} dòng phụ tùng.", ro.AmountEndInv, issued);
    }

    public Task<List<Payment>> PaymentsAsync(int roId) =>
        db.Payments.AsNoTracking().Where(p => p.ROId == roId).OrderByDescending(p => p.Id).ToListAsync();

    public async Task<InvDash> DashboardAsync()
    {
        var today = DateTime.Today;
        int count = 0, low = 0; decimal value = 0;
        await foreach (var p in db.Parts.AsNoTracking().Select(p => new { p.Quantity, p.OnHand, p.MinStock, p.Cost }).AsAsyncEnumerable())
        {
            count++; value += (p.Quantity > 0m || p.OnHand <= 0 ? p.Quantity : p.OnHand) * p.Cost;
            if (Math.Max(p.Quantity, p.OnHand) <= p.MinStock) low++;
        }
        return new InvDash(count, low, value, await db.StockOuts.CountAsync(s => s.CreatedAt >= today));
    }
}
