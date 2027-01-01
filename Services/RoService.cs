using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public record SvcDash(int OpenRO, int InGarage, int DoneToday, decimal RevenueMonth, int Cars,
    List<StatusCount> ByStatus);

/// <summary>Có tên trường để cache Redis (JSON) giữ được giá trị; tuple thì mất.</summary>
public record StatusCount(ROStatus Status, int Count);

/// <summary>Một dòng hóa đơn điện tử, số tiền đã sau giảm giá.</summary>
public record InvoiceLine(string Name, decimal Quantity, decimal Amount, decimal VatRate, decimal VatAmount, decimal TotalAmount);

public interface IRoService
{
    // master
    Task<List<Customer>> CustomersAsync(string? q);
    Task<int> CreateCustomerAsync(Customer c);
    Task<List<Car>> CarsAsync(string? q);
    Task<int> CreateCarAsync(Car car);
    // RO
    Task<List<RepairOrder>> ROsAsync(ROStatus? status, string? q);
    /// <summary>Như ROsAsync nhưng đọc tới đâu trả tới đó, không giữ cả danh sách trong bộ nhớ.</summary>
    IAsyncEnumerable<RepairOrder> ROsStream(ROStatus? status, string? q) => throw new NotSupportedException();
    Task<RepairOrder?> GetROAsync(int id);
    Task<int> CreateROAsync(RepairOrder ro);
    Task AddLineAsync(int roId, LineType type, string name, decimal qty, decimal price);
    Task RemoveLineAsync(int lineId);
    Task<(bool ok, string msg)> TransitionAsync(int roId, ROStatus to);
    Task<(bool ok, string msg)> IssueEInvoiceAsync(int roId);
    /// <summary>Gửi lại sau khi đã tự kiểm trên MiniTVAN là lần trước chưa tạo hóa đơn.</summary>
    Task<(bool ok, string msg)> ReissueEInvoiceAsync(int roId) => IssueEInvoiceAsync(roId);
    /// <summary>Tích điểm + phát hành HĐĐT sau khi giao dịch quyết toán đã commit.</summary>
    Task<(bool ok, string msg)> AfterPaidAsync(int roId) => Task.FromResult((true, ""));
    Task<(bool ok, string msg)> FileInsuranceClaimAsync(int roId);
    Task<(bool ok, string msg)> DeleteROAsync(int roId);
    Task<SvcDash> DashboardAsync();
    // dropdown data
    Task<List<Car>> CarsForSelectAsync();
}

public class RoService(AppDbContext db, IIntegrationService integ) : IRoService
{
    /// <summary>Chuyển trạng thái hợp lệ theo state machine idn.CarService.</summary>
    public static ROStatus[] AllowedNext(ROStatus s) => RoStatusFlow.Next(s);

    /// <summary>
    /// Phần KH thực trả theo từng dòng (hệ số + VAT từng dòng): bỏ phần bảo hành hãng / nội bộ (LOCAL),
    /// bảo hiểm chỉ tính phần chênh KH tự trả (after - InsurancePrice).
    /// </summary>
    public static (decimal before, decimal vat, decimal after) CustomerPayable(RepairOrder ro)
    {
        decimal b = 0, v = 0, a = 0;
        foreach (var l in ro.Lines)
        {
            var lb = l.BeforeVatAmount; var lv = l.VatAmount; var la = lb + lv;
            if (la <= 0) continue;
            var exp = (l.ExpenseType ?? "ROREPAIR").ToUpperInvariant();
            decimal cus = exp switch
            {
                "ROWARRANTY" or "LOCAL" or "ROLOCAL" => 0m,
                "ROINSURANCE" => l.InsurancePrice > 0 ? Math.Max(0m, la - l.InsurancePrice) : 0m,
                _ => la
            };
            if (cus <= 0) continue;
            var ratio = cus / la;
            b += lb * ratio; v += lv * ratio; a += cus;
        }
        return (Math.Round(b, 0, MidpointRounding.AwayFromZero), Math.Round(v, 0, MidpointRounding.AwayFromZero),
                Math.Round(a, 0, MidpointRounding.AwayFromZero));
    }

    /// <summary>
    /// Dòng hóa đơn: chỉ phần khách trả, đã phân bổ miễn thường/giảm giá theo từng dòng và giữ thuế suất riêng.
    /// Tổng các dòng luôn bằng AmountDue.
    /// </summary>
    public static List<InvoiceLine> InvoiceLines(RepairOrder ro)
    {
        var due = Math.Round(AmountDue(ro), 0, MidpointRounding.AwayFromZero);
        var rows = new List<(RepairLine line, decimal cus, decimal ins)>();
        foreach (var l in ro.Lines)
        {
            var la = l.AfterVatAmount;
            if (la <= 0) continue;
            switch ((l.ExpenseType ?? "ROREPAIR").ToUpperInvariant())
            {
                case "ROWARRANTY" or "LOCAL" or "ROLOCAL": break;
                case "ROINSURANCE":
                    var ins = l.InsurancePrice > 0 ? Math.Min(la, l.InsurancePrice) : la;
                    rows.Add((l, la - ins, ins));
                    break;
                default: rows.Add((l, la, 0m)); break;
            }
        }
        // Miễn thường/chế tài là phần khách gánh của các dòng bảo hiểm.
        var insTotal = rows.Sum(x => x.ins);
        var share = rows.Select(x => x.cus + (insTotal > 0 ? Deductible(ro) * x.ins / insTotal : 0m)).ToList();
        var total = share.Sum();
        var result = new List<InvoiceLine>();
        if (due <= 0 || total <= 0) return result;

        var left = due;
        var last = share.FindLastIndex(x => x > 0);
        for (var i = 0; i <= last; i++)
        {
            if (share[i] <= 0) continue;
            var after = i == last ? left : Math.Min(left, Math.Round(due * share[i] / total, 0, MidpointRounding.AwayFromZero));
            left -= after;
            if (after <= 0) continue;
            var l = rows[i].line;
            var before = Math.Round(after / (1m + l.VAT / 100m), 0, MidpointRounding.AwayFromZero);
            var qty = l.Type == LineType.Part && l.Quantity > 0 ? l.Quantity : 1m;
            result.Add(new InvoiceLine(l.Name, qty, before, l.VAT, after - before, after));
        }
        return result;
    }

    /// <summary>Phần hãng bảo hiểm chịu, trước khi trừ miễn thường/chế tài.</summary>
    public static decimal InsurancePayable(RepairOrder ro) => Math.Round(ro.Lines
        .Where(l => string.Equals(l.ExpenseType, "ROINSURANCE", StringComparison.OrdinalIgnoreCase))
        .Sum(l => l.InsurancePrice > 0 ? Math.Min(l.InsurancePrice, l.AfterVatAmount) : l.AfterVatAmount), 0, MidpointRounding.AwayFromZero);

    /// <summary>Miễn thường + chế tài khách trả thay hãng bảo hiểm; không có phần bảo hiểm thì bằng 0.</summary>
    public static decimal Deductible(RepairOrder ro)
        => Math.Min(Math.Max(0m, ro.InsuranceDeductible > 0 ? ro.InsuranceDeductible : ro.InsuranceMienThuong + ro.InsuranceCheTai), InsurancePayable(ro));

    /// <summary>Số khách phải trả: phần của khách + miễn thường - giảm giá - tiền thẻ. Mọi màn thu tiền, công nợ, hóa đơn dùng hàm này.</summary>
    public static decimal AmountDue(RepairOrder ro) => ro.Status is ROStatus.Paid or ROStatus.Finished && ro.AmountEndInv > 0
        ? ro.AmountEndInv
        : Math.Max(0m, Math.Round(CustomerPayable(ro).after + Deductible(ro) - ro.AmountDiscountOther - ro.AmountFromMC, 0, MidpointRounding.AwayFromZero));

    /// <summary>Lệnh đã thanh toán: điều kiện duy nhất để tính doanh thu.</summary>
    public static bool IsPaid(ROStatus s) => s is ROStatus.Paid or ROStatus.Finished;

    /// <summary>Ngày ghi nhận doanh thu: ngày thu tiền.</summary>
    public static DateTime RevenueDate(RepairOrder ro) => ro.PaidCreatedDate ?? ro.FinishedAt ?? ro.CreatedAt;

    /// <summary>
    /// Doanh thu sau VAT của một lệnh: mọi dòng trừ chi phí nội bộ (LOCAL), trừ giảm giá. Lệnh chưa thanh toán = 0.
    /// Tiền thẻ là cách trả tiền nên không trừ. Mọi báo cáo doanh thu dùng hàm này.
    /// pick: chỉ lấy phần của các dòng thỏa điều kiện, giảm giá chia theo tỷ lệ. beforeVat: số trước thuế.
    /// </summary>
    public static decimal Revenue(RepairOrder ro, Func<RepairLine, bool>? pick = null, bool beforeVat = false)
    {
        if (!IsPaid(ro.Status)) return 0m;
        var lines = ro.Lines.Where(l => !IsLocal(l.ExpenseType)).ToList();
        var gross = lines.Sum(l => l.AfterVatAmount);
        if (gross <= 0m) return 0m;
        var net = Math.Max(0m, gross - ro.AmountDiscountOther);
        if (pick == null && !beforeVat) return net;
        return lines.Where(l => pick?.Invoke(l) ?? true).Sum(l => beforeVat ? l.BeforeVatAmount : l.AfterVatAmount) * net / gross;
    }

    /// <summary>Chi phí nội bộ: lệnh dùng mã LOCAL, gói dịch vụ dùng mã ROLOCAL.</summary>
    public static bool IsLocal(string? expenseType) => expenseType?.Trim().ToUpperInvariant() is "LOCAL" or "ROLOCAL";

    /// <summary>Khóa dòng lệnh trong giao dịch: người bấm sau phải đợi rồi đọc lại trạng thái mới. Gọi trước khi đọc lệnh.</summary>
    public static async Task LockRoAsync(AppDbContext db, int roId)
    {
        if (db.Database.IsRelational())
            await db.ROs.Where(r => r.Id == roId).ExecuteUpdateAsync(s => s.SetProperty(r => r.ModifyDate, r => r.ModifyDate));
    }

    /// <summary>
    /// Chốt thu tiền một lệnh CEND đã khóa: xuất nốt phụ tùng, phần chưa ghi nợ thành phiếu thu, lệnh sang PAID.
    /// Trả lỗi hoặc null; người gọi lưu và commit. Phải mở StockTx trước rồi mới LockRoAsync: mọi cửa cùng thứ tự kho, lệnh, phụ tùng.
    /// </summary>
    public static async Task<string?> CollectAsync(AppDbContext db, RepairOrder ro, PayMethod method, string? note)
    {
        if (IsPaid(ro.Status)) return "RO đã được quyết toán.";
        if (!AllowedNext(ro.Status).Contains(ROStatus.Paid)) return "RO phải qua kiểm tra cuối cùng (CEND) mới được quyết toán.";
        if (await RecallLock.BlockReasonAsync(db, ro) is { } lockMsg) return lockMsg;
        if (!Enum.IsDefined(method)) return "Hình thức thanh toán không hợp lệ.";
        if (ro.AmountFromMC > 0) return CardUnavailable;
        var due = AmountDue(ro);
        var debt = (await db.SerCusDebits.Where(d => d.ROId == ro.Id && d.DebitType == "1").Select(d => d.DebitAmount).ToListAsync()).Sum();
        if (debt > due) return $"Công nợ đã ghi ({debt:N0}đ) lớn hơn số khách phải trả ({due:N0}đ). Hãy sửa công nợ trước.";
        // Hãng hoàn trả bảo hành thì lệnh đã thu tiền lùi về CEND: chỉ thu phần còn thiếu, không thu lại từ đầu.
        var payments = await db.Payments.Where(p => p.ROId == ro.Id).Select(p => p.Amount).ToListAsync();
        var paid = payments.Sum();
        if (paid > 0 && paid + debt > due)
            return $"Chưa quyết toán lại được: lệnh đã thu {paid:N0}đ, ghi nợ {debt:N0}đ nhưng khách chỉ phải trả {due:N0}đ, thừa {paid + debt - due:N0}đ. "
                + (debt > 0 ? "Cách xử lý: giảm công nợ của lệnh ở tab Thanh toán, hoặc sửa" : "Cách xử lý: sửa")
                + " giảm giá, dòng việc, phụ tùng trên lệnh để số phải trả khớp số đã thu, rồi quyết toán lại. "
                + "Nếu phải trả lại tiền cho khách: phần mềm chưa có phiếu chi hoàn tiền, hãy để lệnh ở bước này và báo kế toán.";
        if (await PartStock.IssueRestAsync(db, ro) is { } shortage) return shortage;
        if (due > debt + paid) db.Payments.Add(new Payment { ROId = ro.Id, ROCode = ro.Code, Amount = due - debt - paid, Method = method, Note = note, SettleNo = payments.Count + 1 });
        RoStatusFlow.Move(db, ro, ROStatus.Paid, ro.ModifyBy);
        ro.AmountEndInv = due;
        return null;
    }

    // shortcut: app chưa có nguồn số dư thẻ hội viên và MiniLoyalty chưa có API trừ điểm, nên chưa nhận trả bằng thẻ; mở lại khi có API đó.
    public const string CardUnavailable = "Chưa kiểm được số dư thẻ hội viên nên không trừ tiền thẻ. Hãy để số tiền thẻ bằng 0 và thu bằng tiền mặt, chuyển khoản hoặc thẻ ngân hàng.";

    /// <summary>Sinh số RO: RO-{dealer}-{yyMMdd}-{max+1}; max đọc từ DB (không dùng Count nên không trùng sau khi xóa); trùng thì thêm suffix.</summary>
    public static async Task<string> NextRoCodeAsync(AppDbContext db, string? dealerCode)
    {
        var dealer = string.IsNullOrWhiteSpace(dealerCode) ? "" : dealerCode.Trim().ToUpperInvariant();
        var prefix = dealer.Length > 0 ? $"RO-{dealer}-{DateTime.Now:yyMMdd}-" : $"RO{DateTime.Now:yyMMdd}-";
        var existing = await db.ROs.AsNoTracking().IgnoreQueryFilters().Where(r => r.Code.StartsWith(prefix)).Select(r => r.Code).ToListAsync();
        int max = 0;
        foreach (var c in existing)
        {
            var tail = c[prefix.Length..];
            var dash = tail.IndexOf('-');
            if (dash > 0) tail = tail[..dash];
            if (int.TryParse(tail, out var n) && n > max) max = n;
        }
        var code = $"{prefix}{max + 1:D3}";
        while (await db.ROs.IgnoreQueryFilters().AnyAsync(r => r.Code == code))
            code = $"{prefix}{max + 1:D3}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        return code;
    }

    private static string LikePat(string q)
        => "%" + q.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

    public Task<List<Customer>> CustomersAsync(string? q)
    {
        var query = db.Customers.AsNoTracking().Include(c => c.Cars).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = LikePat(q);
            query = query.Where(c => EF.Functions.Like(c.Name, pat, "\\")
                || EF.Functions.Like(c.Code, pat, "\\")
                || EF.Functions.Like(c.Phone ?? "", pat, "\\")
                || EF.Functions.Like(c.Mobile ?? "", pat, "\\"));
        }
        return query.OrderBy(c => c.Name).AsNoTracking().ToListAsync();
    }
    public async Task<int> CreateCustomerAsync(Customer c)
    {
        if (string.IsNullOrWhiteSpace(c.Code)) c.Code = await OrgUnique.NextCustomerCodeAsync(db);
        if (string.IsNullOrWhiteSpace(c.Mobile) && !string.IsNullOrWhiteSpace(c.Phone)) c.Mobile = c.Phone;
        if (string.IsNullOrWhiteSpace(c.Phone) && !string.IsNullOrWhiteSpace(c.Mobile)) c.Phone = c.Mobile;
        db.Customers.Add(c); await db.SaveChangesAsync(); return c.Id;
    }

    public Task<List<Car>> CarsAsync(string? q)
    {
        var query = db.Cars.AsNoTracking().Include(c => c.Customer).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = LikePat(q);
            query = query.Where(c => EF.Functions.Like(c.Plate, pat, "\\")
                || EF.Functions.Like(c.Model, pat, "\\")
                || EF.Functions.Like(c.Vin ?? "", pat, "\\"));
        }
        return query.OrderBy(c => c.Plate).AsNoTracking().ToListAsync();
    }
    public Task<List<Car>> CarsForSelectAsync() => db.Cars.AsNoTracking().Include(c => c.Customer).OrderBy(c => c.Plate).ToListAsync();
    public async Task<int> CreateCarAsync(Car car)
    {
        var owner = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == car.CustomerId)
            ?? throw new InvalidOperationException("Không tìm thấy khách hàng.");
        if (await OrgUnique.PlateTakenAsync(db, car.Plate)) throw new InvalidOperationException($"Biển số {car.Plate} đã tồn tại.");
        if (!string.IsNullOrWhiteSpace(car.Vin) && await OrgUnique.VinTakenAsync(db, car.Vin)) throw new InvalidOperationException($"Số khung {car.Vin} đã thuộc xe khác.");
        car.DealerCode = owner.DealerCode ?? car.DealerCode;
        db.Cars.Add(car); await db.SaveChangesAsync(); return car.Id;
    }

    public Task<List<RepairOrder>> ROsAsync(ROStatus? status, string? q) => ROsQuery(status, q).ToListAsync();

    public IAsyncEnumerable<RepairOrder> ROsStream(ROStatus? status, string? q) => ROsQuery(status, q).AsAsyncEnumerable();

    private IQueryable<RepairOrder> ROsQuery(ROStatus? status, string? q)
    {
        var query = db.ROs.AsNoTracking();
        if (status.HasValue) query = query.Where(r => r.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = LikePat(q);
            query = query.Where(r => EF.Functions.Like(r.Code, pat, "\\")
                || EF.Functions.Like(r.Car.Plate, pat, "\\")
                || EF.Functions.Like(r.Customer.Name, pat, "\\"));
        }
        return query.OrderByDescending(r => r.CreatedAt).ThenBy(r => r.Id).Select(BigDataQueries.Slim);
    }

    public Task<RepairOrder?> GetROAsync(int id) =>
        db.ROs.AsNoTracking().Include(r => r.Car).ThenInclude(c => c.Customer).Include(r => r.Customer).Include(r => r.Lines)
          .FirstOrDefaultAsync(r => r.Id == id);

    public async Task<int> CreateROAsync(RepairOrder ro)
    {
        var car = await db.Cars.FirstOrDefaultAsync(c => c.Id == ro.CarId) ?? throw new InvalidOperationException("Xe không tồn tại.");
        ro.CustomerId = car.CustomerId;
        ro.Code = await NextRoCodeAsync(db, ro.DealerCode);
        ro.Status = ROStatus.Created;
        db.ROs.Add(ro);
        await db.SaveChangesAsync();
        return ro.Id;
    }

    public async Task AddLineAsync(int roId, LineType type, string name, decimal qty, decimal price)
    {
        var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == roId) ?? throw new KeyNotFoundException();
        if (ro.Status is ROStatus.Repaired or ROStatus.CheckEnd or ROStatus.Finished or ROStatus.Paid or ROStatus.Rejected or ROStatus.NotResponding)
            throw new InvalidOperationException("RO đã sửa xong hoặc kết thúc — không thêm dòng.");
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Thiếu tên công việc hoặc phụ tùng.");
        if (price < 0) throw new InvalidOperationException("Đơn giá phải >= 0.");
        db.Lines.Add(new RepairLine { ROId = roId, Type = type, Name = name.Trim(), Quantity = qty <= 0 ? 1 : qty, UnitPrice = price });
        await db.SaveChangesAsync();
    }

    public async Task RemoveLineAsync(int lineId)
    {
        var l = await db.Lines.Include(x => x.RO).FirstOrDefaultAsync(x => x.Id == lineId);
        if (l == null) return;
        if (l.RO.Status is ROStatus.CheckEnd or ROStatus.Finished or ROStatus.Paid or ROStatus.Rejected or ROStatus.NotResponding)
            throw new InvalidOperationException("RO đã kết thúc — không xóa dòng.");
        db.Lines.Remove(l);
        await db.SaveChangesAsync();
    }

    public async Task<(bool ok, string msg)> TransitionAsync(int roId, ROStatus to)
    {
        await using var tx = to == ROStatus.Paid ? await StockTx.BeginAsync(db) : null;
        if (to == ROStatus.Paid) await LockRoAsync(db, roId);
        var ro = await db.ROs.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return (false, "Không tìm thấy RO.");
        if (!RoStatusFlow.Can(ro.Status, to)) return (false, $"Không thể chuyển {Ui.Status(ro.Status).text} → {Ui.Status(to).text}.");
        if (to == ROStatus.Paid)
        {
            var err = await CollectAsync(db, ro, ro.PayByCard == "1" ? PayMethod.Card : PayMethod.Cash, null);
            if (err != null) { if (db.ChangeTracker.HasChanges()) db.ChangeTracker.Clear(); return (false, err); }
        }
        else
        {
            if (to == ROStatus.Finished && await RecallLock.BlockReasonAsync(db, ro) is { } lockMsg) return (false, lockMsg);
            RoStatusFlow.Move(db, ro, to, ro.ModifyBy);
        }
        // Hai người bấm cùng lúc chỉ một người thắng: Status là khóa đồng thời, người sau không lưu được cả nhật ký.
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return (false, "Lệnh vừa được người khác chuyển trạng thái, vui lòng tải lại.");
        }
        if (to == ROStatus.Paid)
        {
            if (tx != null) await tx.CommitAsync();
            return (true, PaidMsg(await AfterPaidAsync(roId)));
        }
        return (true, $"Đã chuyển sang: {Ui.Status(to).text}.");
    }

    /// <summary>Tổng hóa đơn: cộng từ InvoiceLines để luôn khớp từng dòng.</summary>
    public static (decimal before, decimal vat, decimal after) InvoiceTotals(RepairOrder ro)
    {
        var rows = InvoiceLines(ro);
        return (rows.Sum(x => x.Amount), rows.Sum(x => x.VatAmount), rows.Sum(x => x.TotalAmount));
    }

    public static string PaidMsg((bool ok, string msg) after)
        => after.ok ? $"Đã quyết toán. {after.msg}".TrimEnd() : $"Đã quyết toán nhưng {after.msg}";

    /// <summary>Việc sau khi thu tiền xong, chung cho mọi cửa quyết toán: tích điểm, phát hành hóa đơn, nhắc dòng phụ tùng chưa trừ kho.</summary>
    public async Task<(bool ok, string msg)> AfterPaidAsync(int roId)
    {
        var (ok, msg) = await EarnAndInvoiceAsync(roId);
        if (!ok) msg = $"CHƯA có hóa đơn điện tử. {msg} Bấm \"Phát hành HĐĐT\" ở màn lệnh để gửi lại.";
        var lines = await db.Lines.AsNoTracking().Where(l => l.ROId == roId).ToListAsync();
        return (ok, $"{msg} {PartStock.NoPartWarning(lines)}".Trim());
    }

    private async Task<(bool ok, string msg)> EarnAndInvoiceAsync(int roId)
    {
        var ro = await db.ROs.Include(r => r.Customer).Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return (false, "Không tìm thấy RO.");
        if (string.IsNullOrEmpty(ro.LoyaltyInfo))
        {
            // Điểm thưởng chỉ tính trên phần KH thực trả (không tính bảo hành/bảo hiểm/nội bộ), trừ giảm giá & tiền thẻ.
            var info = await integ.EarnLoyaltyAsync(ro.Customer?.Phone, ro.Customer?.Name, AmountDue(ro), ro.Code);
            // Ghi thẳng: trong lúc gọi ra ngoài có thể lệnh đã được giao xe, lưu cả lệnh sẽ vướng khóa đồng thời Status và mất kết quả.
            if (info != null) { await db.ROs.Where(r => r.Id == roId).ExecuteUpdateAsync(s => s.SetProperty(r => r.LoyaltyInfo, info)); await db.Entry(ro).ReloadAsync(); }
        }
        if (!string.IsNullOrEmpty(ro.EInvoiceCode))
            return (true, $"Lệnh đã có hóa đơn {ro.EInvoiceCode} nên không phát hành lại; nếu số tiền đã đổi thì lập hóa đơn điều chỉnh trên MiniTVAN.");
        // Khách không phải trả đồng nào thì không có hóa đơn để xuất, không phải lỗi.
        return AmountDue(ro) <= 0 ? (true, "Khách không phải trả tiền nên không xuất hóa đơn.") : await IssueEInvoiceAsync(roId);
    }

    public const string InvoiceIssuing = "Issuing", InvoiceUnknown = "Unknown";

    public Task<(bool ok, string msg)> IssueEInvoiceAsync(int roId) => IssueEInvoiceCoreAsync(roId, retryUnknown: false);
    public Task<(bool ok, string msg)> ReissueEInvoiceAsync(int roId) => IssueEInvoiceCoreAsync(roId, retryUnknown: true);

    private async Task<(bool ok, string msg)> IssueEInvoiceCoreAsync(int roId, bool retryUnknown)
    {
        var ro = await db.ROs.Include(r => r.Customer).Include(r => r.Car).Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return (false, "Không tìm thấy RO.");
        if (!string.IsNullOrEmpty(ro.EInvoiceCode)) return (false, "RO đã có hóa đơn điện tử: " + ro.EInvoiceCode);
        if (AmountDue(ro) <= 0) return (false, "Không có phần khách hàng thanh toán — không thể xuất hóa đơn.");
        if (!IsPaid(ro.Status)) return (false, "Lệnh chưa quyết toán, khách chưa thanh toán nên chưa xuất được HĐĐT.");

        // Chỉ một yêu cầu được phát hành: ai đổi được cờ sang Issuing thì mới gọi TVAN.
        // Cờ cũ hơn 5 phút (máy chủ tắt giữa chừng) hoặc mất kết nối: không rõ TVAN đã tạo chưa, phải kiểm tay rồi mới gửi lại.
        var now = DateTime.Now; var stale = now.AddMinutes(-5);
        var claimed = await db.ROs.Where(r => r.Id == roId && (r.EInvoiceCode == null || r.EInvoiceCode == "")
                && (r.EInvoiceStatus == null || (r.EInvoiceStatus != InvoiceIssuing && r.EInvoiceStatus != InvoiceUnknown)
                    || (retryUnknown && (r.EInvoiceStatus == InvoiceUnknown || r.EInvoiceAt < stale))))
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.EInvoiceStatus, InvoiceIssuing).SetProperty(r => r.EInvoiceAt, now));
        if (claimed == 0)
        {
            await db.Entry(ro).ReloadAsync();
            if (!string.IsNullOrEmpty(ro.EInvoiceCode)) return (false, "RO đã có hóa đơn điện tử: " + ro.EInvoiceCode);
            return ro.EInvoiceStatus == InvoiceIssuing && ro.EInvoiceAt >= stale
                ? (false, "HĐĐT của lệnh này đang được phát hành, vui lòng đợi rồi tải lại.")
                : (false, "Lần gửi trước mất kết nối nên chưa rõ MiniTVAN đã tạo HĐĐT hay chưa. Kiểm tra trên MiniTVAN theo số " + ro.Code + "; nếu chưa có thì chọn gửi lại.");
        }

        var r = await integ.PushEInvoiceAsync(ro);
        // Ghi thẳng, không qua khóa đồng thời Status: lệnh giao xe trong lúc chờ TVAN cũng không được làm mất mã hóa đơn.
        var code = r.ok ? r.tctCode : null; var error = r.ok ? null : r.error; var at = DateTime.Now;
        await db.ROs.Where(x => x.Id == roId).ExecuteUpdateAsync(s => s.SetProperty(x => x.EInvoiceStatus, r.status).SetProperty(x => x.EInvoiceAt, at)
            .SetProperty(x => x.EInvoiceCode, code).SetProperty(x => x.EInvoiceError, error));
        await db.Entry(ro).ReloadAsync();
        if (r.ok) { await integ.NotifyCustomerAsync(ro); return (true, $"Đã xuất HĐĐT, mã tra cứu {r.tctCode}."); }
        return (false, "Xuất HĐĐT thất bại: " + r.error);
    }

    public async Task<(bool ok, string msg)> FileInsuranceClaimAsync(int roId)
    {
        var ro = await db.ROs.Include(r => r.Car).Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return (false, "Không tìm thấy RO.");
        if (!string.IsNullOrEmpty(ro.InsuranceClaimCode)) return (false, "RO đã có yêu cầu bồi thường: " + ro.InsuranceClaimCode);
        var claim = InsurancePayable(ro) - Deductible(ro);
        if (claim <= 0) return (false, "RO không có phần tiền bảo hiểm phải trả — không thể yêu cầu bồi thường.");

        var r = await integ.FileInsuranceClaimAsync(ro.Car?.Plate, claim, $"Sửa chữa {ro.Code}");
        if (r.ok)
        {
            ro.InsuranceClaimCode = r.code; ro.InsuranceClaimStatus = r.status;
            await db.SaveChangesAsync();
            return (true, $"Đã gửi yêu cầu bồi thường {r.code} ({r.status}).");
        }
        return (false, "Không lập được yêu cầu bồi thường: " + r.error);
    }

    public async Task<(bool ok, string msg)> DeleteROAsync(int roId)
    {
        var ro = await db.ROs.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return (false, "Không tìm thấy RO.");
        if (ro.Status is not (ROStatus.Created or ROStatus.Printed or ROStatus.Rejected or ROStatus.NotResponding))
            return (false, "Chỉ xóa được RO ở trạng thái Lập báo giá / In / Hủy / Không liên lạc.");
        if (!string.IsNullOrEmpty(ro.EInvoiceCode) || ro.EInvoiceStatus is InvoiceIssuing or InvoiceUnknown)
            return (false, "RO đã phát sinh hóa đơn điện tử, không thể xóa.");
        db.Lines.RemoveRange(ro.Lines);
        db.ROs.Remove(ro);
        await db.SaveChangesAsync();
        return (true, "Đã xóa RO.");
    }

    public async Task<SvcDash> DashboardAsync()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var ros = db.ROs.AsNoTracking();
        var byStatus = (await ros.GroupBy(r => r.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync())
            .Select(x => new StatusCount(x.Key, x.Count)).OrderBy(x => (int)x.Status).ToList();
        int Count(params ROStatus[] st) => byStatus.Where(x => st.Contains(x.Status)).Sum(x => x.Count);
        var month = await ros.RevenueByDayAsync(monthStart, monthStart.AddMonths(1));
        return new SvcDash(
            Count(ROStatus.Created, ROStatus.Printed, ROStatus.Wait4Part, ROStatus.HasPart, ROStatus.HasRO, ROStatus.InGarage, ROStatus.Repaired, ROStatus.CheckEnd),
            Count(ROStatus.InGarage),
            await ros.CountAsync(r => r.FinishedAt >= today && r.FinishedAt < tomorrow),
            month.Sum(x => x.After),
            await db.Cars.CountAsync(),
            byStatus);
    }
}
