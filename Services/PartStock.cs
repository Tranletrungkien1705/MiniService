using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

/// <summary>
/// Chỗ DUY NHẤT được đổi số tồn của phụ tùng. Mỗi lần đổi ghi một dòng StockMove, không bao giờ xóa dòng cũ.
/// </summary>
public static class PartStock
{
    public const decimal MaxQty = 1_000_000m;
    public const decimal MaxPrice = 1_000_000_000_000m;

    // Quantity là cột gốc; OnHand > 0 mà Quantity = 0 là dữ liệu cũ trước khi có cột thập phân.
    public static decimal Qty(Part p) => p.Quantity > 0m || p.OnHand <= 0 ? p.Quantity : p.OnHand;

    public static void Move(AppDbContext db, Part p, decimal delta, string kind, string? refNo, string? actor, int? roId = null, string? note = null, decimal? costBefore = null)
    {
        if (delta == 0m) return;
        var after = Qty(p) + delta;
        if (after < 0m) throw new InvalidOperationException($"Tồn kho phụ tùng '{p.Code}' không đủ (còn {Qty(p):0.##}, cần {-delta:0.##}).");
        Assign(p, after);
        p.LogLUDateTime = DateTime.Now;
        if (actor != null) p.LogLUBy = actor;
        db.StockMoves.Add(new StockMove
        {
            DealerCode = p.DealerCode, PartId = p.Id, PartCode = p.Code, Delta = delta, Balance = after,
            UnitCost = p.Cost, CostBefore = costBefore ?? p.Cost, Kind = kind, RefNo = refNo, ROId = roId, Note = note, CreatedBy = actor
        });
    }

    /// <summary>Đặt tồn về một số đếm được (kiểm kê, sửa tồn): chỉ ghi phần chênh.</summary>
    public static void SetTo(AppDbContext db, Part p, decimal qty, string? refNo, string? actor, string? note)
    {
        Move(db, p, qty - Qty(p), StockMoveKind.Count, refNo, actor, note: note);
        Assign(p, qty);
    }

    private static void Assign(Part p, decimal qty)
    {
        p.Quantity = p.InStockQuantity = p.InventoryQuantity = p.CouldUseQuantity = qty;
        p.OnHand = (int)Math.Floor(qty);
    }

    /// <summary>Số đã xuất cho RO theo từng phụ tùng, tính cả phiếu cũ chưa có sổ StockMove.</summary>
    public static async Task<Dictionary<int, decimal>> IssuedForRoAsync(AppDbContext db, int roId)
    {
        var moves = await db.StockMoves.AsNoTracking().Where(m => m.ROId == roId).Select(m => new { m.PartId, No = m.RefNo ?? "", Qty = -m.Delta }).ToListAsync();
        var outs = await db.StockOuts.AsNoTracking().Where(s => s.ROId == roId).Select(s => new { s.PartId, No = s.Code, Qty = (decimal)s.Quantity }).ToListAsync();
        var byMove = moves.GroupBy(m => (m.PartId, m.No)).ToDictionary(g => g.Key, g => g.Sum(x => x.Qty));
        var byOut = outs.GroupBy(m => (m.PartId, m.No)).ToDictionary(g => g.Key, g => g.Sum(x => x.Qty));
        // StockOuts là số nguyên đã làm tròn: lệch dưới 1 thì tin sổ StockMove, lệch nhiều hơn là phiếu cũ trước khi có sổ.
        decimal Issued(decimal move, decimal o) => Math.Abs(move - o) < 1m ? move : Math.Max(0m, Math.Max(move, o));
        return byMove.Keys.Union(byOut.Keys).GroupBy(k => k.PartId)
            .ToDictionary(g => g.Key, g => g.Sum(k => Issued(byMove.GetValueOrDefault(k), byOut.GetValueOrDefault(k))));
    }

    /// <summary>Dòng phụ tùng gõ tay, không gắn mã trong danh mục thì không trừ kho được: phải nói ra, không im lặng.</summary>
    public static string? NoPartWarning(IEnumerable<RepairLine> lines)
    {
        var names = lines.Where(l => l.Type == LineType.Part && l.PartId is null or 0 && l.Quantity > 0m).Select(l => $"{l.Name} x{l.Quantity:0.##}").ToList();
        return names.Count == 0 ? null
            : $"CHƯA trừ kho {names.Count} dòng phụ tùng không gắn mã trong danh mục: {string.Join("; ", names)}. Hãy chọn lại phụ tùng từ danh mục trước khi quyết toán, hoặc báo kho xuất tay.";
    }

    internal static string NextOutCode() => $"XK{DateTime.Now:yyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6]}";

    /// <summary>
    /// Xuất nốt phụ tùng lệnh còn thiếu khi quyết toán. Thiếu tồn thì trả lý do và chưa đổi gì.
    /// Gọi trong StockTx, sau khi đã khóa lệnh; phụ tùng đi theo Id tăng dần để hai lệnh không khóa chéo.
    /// </summary>
    public static async Task<string?> IssueRestAsync(AppDbContext db, RepairOrder ro)
    {
        // Dòng chỉ gõ mã phụ tùng: gắn với danh mục của đại lý (cùng cách yêu cầu xuất kho dò mã), nếu không thì thu tiền mà kho không trừ.
        var typed = ro.Lines.Where(l => l.Type == LineType.Part && l.PartId is null or 0 && !string.IsNullOrWhiteSpace(l.ItemCode)).ToList();
        if (typed.Count > 0)
        {
            var codes = typed.Select(l => l.ItemCode!.Trim()).ToList();
            var found = await db.Parts.Where(p => codes.Contains(p.Code) && p.DealerCode == ro.DealerCode).Select(p => new { p.Id, p.Code }).ToListAsync();
            foreach (var l in typed) l.PartId = found.FirstOrDefault(p => p.Code == l.ItemCode!.Trim())?.Id ?? l.PartId;
        }
        var done = await IssuedForRoAsync(db, ro.Id);
        var need = ro.Lines.Where(l => l.Type == LineType.Part && l.PartId.HasValue).GroupBy(l => l.PartId!.Value).OrderBy(g => g.Key)
            .Select(g => (Id: g.Key, Line: g.First(), Qty: g.Sum(l => l.Quantity) - done.GetValueOrDefault(g.Key))).Where(n => n.Qty > 0m).ToList();
        var ids = need.Select(n => n.Id).ToList();
        var parts = await db.Parts.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        decimal Have(int id) => parts.TryGetValue(id, out var p) ? Qty(p) : 0m;
        var missing = need.Where(n => Have(n.Id) < n.Qty)
            .Select(n => $"{parts.GetValueOrDefault(n.Id)?.Code ?? n.Line.ItemCode ?? n.Line.Name} cần {n.Qty:0.##}, còn {Have(n.Id):0.##}").ToList();
        if (missing.Count > 0) return $"Không đủ tồn kho: {string.Join("; ", missing)}. Chưa thu tiền.";

        foreach (var (id, _, qty) in need)
        {
            var p = parts[id]; var code = NextOutCode(); var why = "Quyết toán RO " + ro.Code;
            Move(db, p, -qty, StockMoveKind.Out, code, null, ro.Id, why);
            db.StockOuts.Add(new StockOut { Code = code, PartId = p.Id, PartName = p.Name, Quantity = (int)Math.Ceiling(qty), UnitPrice = p.Price, ROId = ro.Id, ROCode = ro.Code, Reason = why });
        }
        // Lệnh đã thu tiền và xuất đủ thì yêu cầu giữ hàng của nó không còn tác dụng.
        foreach (var rq in await OpenRequests(db).Where(o => o.ROID == ro.Id).ToListAsync()) rq.Status = "7";
        return null;
    }

    // Lệnh yêu cầu xuất còn mở: trừ "3" đã hủy và "7" kết thúc.
    public static IQueryable<SerInvStockOutOrder> OpenRequests(AppDbContext db)
        => db.SerInvStockOutOrders.Where(o => o.Status != "3" && o.Status != "7");

    /// <summary>Áp giá trong bảng giá đã tới ngày hiệu lực vào giá bán của phụ tùng. Chỉ áp dòng tạo từ khi có tính năng này (FlagApplied = "0").</summary>
    public static async Task ApplyDuePricesAsync(AppDbContext db)
    {
        var today = DateTime.Today;
        var due = await db.SerInvPartPrices.Where(x => x.FlagApplied == "0" && x.IsActive == "1" && x.DateEffect <= today).OrderBy(x => x.DateEffect).ThenBy(x => x.Id).ToListAsync();
        if (due.Count == 0) return;
        var ids = due.Select(x => x.PartID).ToList();
        var parts = await db.Parts.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        var newest = (await db.SerInvPartPrices.AsNoTracking().Where(x => ids.Contains(x.PartID) && x.IsActive == "1" && x.DateEffect <= today).Select(x => new { x.PartID, x.DateEffect }).ToListAsync())
            .GroupBy(x => x.PartID).ToDictionary(g => g.Key, g => g.Max(x => x.DateEffect));
        foreach (var x in due)
        {
            x.FlagApplied = "1";
            if (parts.TryGetValue(x.PartID, out var p) && p.DealerCode == x.DealerCode && x.DateEffect == newest[x.PartID]) p.Price = x.Price;
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Số đang giữ cho các lệnh khác, lệnh lập trước được ưu tiên.</summary>
    public static async Task<Dictionary<int, decimal>> ReservedByOthersAsync(AppDbContext db, ICollection<int> partIds, int? roId, int? quoteId, int? requestId)
    {
        var rows = await db.SerInvStockOutOrderDetails.AsNoTracking()
            .Where(d => partIds.Contains(d.PartID) && d.StockOutOrder.Status != "3" && d.StockOutOrder.Status != "7")
            .Select(d => new { d.StockOutOrder.Id, d.StockOutOrder.ROID, d.StockOutOrder.QuoteID, d.PartID, Open = d.OrderQuantity - d.SOQuantity })
            .ToListAsync();
        bool Mine(int id, int? ro, int? quote) => id == requestId || (roId > 0 && ro == roId) || (quoteId > 0 && quote == quoteId);
        var mineFrom = rows.Where(r => Mine(r.Id, r.ROID, r.QuoteID)).Select(r => (int?)r.Id).Min() ?? int.MaxValue;
        return rows.Where(r => r.Open > 0 && r.Id < mineFrom && !Mine(r.Id, r.ROID, r.QuoteID))
            .GroupBy(r => r.PartID).ToDictionary(g => g.Key, g => g.Sum(x => x.Open));
    }
}

/// <summary>
/// Giao dịch kho: mọi thao tác đổi tồn, chứng từ kho và quyết toán của một tổ chức chạy lần lượt.
/// SQLite đã khóa ghi khi mở giao dịch; PostgreSQL khóa bằng advisory lock tới hết giao dịch. Lồng nhau thì dùng chung giao dịch ngoài.
/// shortcut: một khóa cho cả tổ chức, tách theo đại lý khi hàng đợi ghi kho kéo dài.
/// </summary>
public sealed class StockTx : IAsyncDisposable
{
    private readonly IDbContextTransaction? _own;
    private StockTx(IDbContextTransaction? own) => _own = own;

    public static async Task<StockTx> BeginAsync(AppDbContext db)
    {
        if (!db.Database.IsRelational() || db.Database.CurrentTransaction != null) return new(null);
        var tx = await db.Database.BeginTransactionAsync();
        if (db.Database.IsNpgsql()) await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({"stock:" + db.OrgId}, 0))");
        return new(tx);
    }

    public static async Task<T> RunAsync<T>(AppDbContext db, Func<Task<T>> work, Func<T, bool> ok)
    {
        if (db.Database.IsRelational() && db.Database.CurrentTransaction != null) return await work();
        await using var tx = await BeginAsync(db);
        try
        {
            var r = await work();
            if (ok(r)) await tx.CommitAsync();
            else { await tx.RollbackAsync(); if (db.ChangeTracker.HasChanges()) db.ChangeTracker.Clear(); }
            return r;
        }
        catch { db.ChangeTracker.Clear(); throw; }
    }

    public Task CommitAsync() => _own?.CommitAsync() ?? Task.CompletedTask;
    public Task RollbackAsync() => _own?.RollbackAsync() ?? Task.CompletedTask;
    public ValueTask DisposeAsync() => _own?.DisposeAsync() ?? ValueTask.CompletedTask;
}
