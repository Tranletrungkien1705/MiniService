using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerDebitPaymentCreateDto
{
    public string? DealerCode { get; set; }
    public int? PaymentID { get; set; }
    public int? CusID { get; set; }
    public string? InsNo { get; set; }
    public int? SupplierID { get; set; }
    public decimal? PaymentAmount { get; set; }
    public string? PayPersonName { get; set; }
    public string? PayPersonIDCardNo { get; set; }
    public DateTime? PayDate { get; set; }
    public string? Note { get; set; }
}

internal static class SerDebitPaymentCore
{
    internal static string LikePattern(string raw)
    {
        var escaped = raw.Trim()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
        return $"%{escaped}%";
    }

    internal static string NormalizeDealer(string? dealerCode)
        => string.IsNullOrWhiteSpace(dealerCode) ? "" : dealerCode.Trim().ToUpperInvariant();

    internal static object ProjectPayment(SerPayment x) => new
    {
        paymentID = x.Id,
        x.Id,
        x.DealerCode,
        x.CusID,
        x.InsNo,
        x.SupplierID,
        x.PaymentNo,
        x.PaymentType,
        x.PaymentAmount,
        x.PayPersonName,
        x.PayPersonIDCardNo,
        x.PayDate,
        x.Note,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy,
        details = x.Details.Select(d => new
        {
            d.Id,
            d.DealerCode,
            d.CusDebitID,
            d.PaymentID,
            d.PaymentDetailAmount
        }).ToList()
    };

    internal static object ProjectDebit(SerCusDebit d) => new
    {
        cusDebitID = d.Id,
        d.Id,
        d.DealerCode,
        cusID = d.CusId,
        roID = d.ROId,
        d.DebitAmount,
        d.DebitDate,
        d.Note,
        d.InsNo,
        d.StockInID,
        d.SupplierID,
        d.SupplierIDCode,
        d.DebitType,
        d.RONo,
        d.PlateNo,
        d.StockInNo,
        d.CreatedDate,
        d.CreatedBy,
        d.LogLUDateTime,
        d.LogLUBy
    };

    /// <summary>Phiếu thu PT-, phiếu chi trả nhà cung cấp PC-. Đọc cả phiếu đã hủy để không cấp lại số cũ.</summary>
    internal static async Task<string> GeneratePaymentNoAsync(AppDbContext db, string dealerCode, DateTime payDate, string paymentType = "1")
    {
        var prefix = $"{(paymentType == "3" ? "PC" : "PT")}-{dealerCode}-{payDate:yyMMdd}-";
        var existing = await db.SerPayments.IncludeCancelled(db).AsNoTracking()
            .Where(x => x.DealerCode == dealerCode && EF.Functions.Like(x.PaymentNo, prefix + "%", "\\"))
            .Select(x => x.PaymentNo)
            .ToListAsync();
        var maxSeq = 0;
        foreach (var no in existing)
        {
            if (int.TryParse(no.AsSpan(prefix.Length), out var seq) && seq > maxSeq)
                maxSeq = seq;
        }
        return $"{prefix}{maxSeq + 1:D3}";
    }

    /// <summary>Phiếu đã hủy chỉ hiện khi cần dấu vết: vẫn giữ đúng tổ chức và đại lý.</summary>
    internal static IQueryable<SerPayment> IncludeCancelled(this IQueryable<SerPayment> q, AppDbContext db)
    {
        var org = db.CurrentOrgId; var mine = db.ScopeDealer;
        return q.IgnoreQueryFilters().Where(p => p.OrgId == org && (mine == null || p.DealerCode == mine));
    }

    /// <summary>Các khoản nợ của một bên (khách, hãng bảo hiểm hoặc nhà cung cấp) tại một đại lý.</summary>
    private static IQueryable<SerCusDebit> PartyDebits(AppDbContext db, string dc, string type, int? cusId, string? insNo, int? supplierId)
    {
        var q = db.SerCusDebits.Where(d => d.DealerCode == dc && d.DebitType == type);
        return type switch
        {
            "1" => q.Where(d => d.CusId == cusId),
            "2" => q.Where(d => d.InsNo == insNo),
            _ => q.Where(d => d.SupplierID == supplierId)
        };
    }

    /// <summary>Khóa các khoản nợ rồi trả số còn phải thu/trả: tổng nợ - tổng phiếu, đúng công thức các màn công nợ đang hiện.</summary>
    private static async Task<decimal> LockAndGetBalanceAsync(AppDbContext db, string dc, string type, int? cusId, string? insNo, int? supplierId, int? exceptPaymentId)
    {
        var debits = PartyDebits(db, dc, type, cusId, insNo, supplierId);
        await debits.ExecuteUpdateAsync(s => s.SetProperty(d => d.LogLUBy, d => d.LogLUBy));
        var pays = db.SerPayments.Where(p => p.DealerCode == dc && p.PaymentType == type && p.Id != (exceptPaymentId ?? 0));
        pays = type switch
        {
            "1" => pays.Where(p => p.CusID == cusId),
            "2" => pays.Where(p => p.InsNo == insNo),
            _ => pays.Where(p => p.SupplierID == supplierId)
        };
        return (await debits.Select(d => d.DebitAmount).ToListAsync()).Sum() - (await pays.Select(p => p.PaymentAmount).ToListAsync()).Sum();
    }

    private static SerApiResult<object>? CheckAmountAndDate(decimal? amount, DateTime? payDate)
    {
        if (amount is { } a && a % 1 != 0)
            return new(false, 400, "ErrCarSv.Ser_CusDebit_ReceptAmountNotNumber", "Số tiền thanh toán phải là số nguyên đồng.", null);
        if (payDate is { } d && (d.Date > DateTime.Today || d.Date < DateTime.Today.AddYears(-1)))
            return new(false, 400, "ErrCarSv.Ser_CusDebit_PayDateInvalid", "Ngày trả tiền phải trong vòng một năm gần đây và không ở tương lai.", null);
        return null;
    }

    private static SerApiResult<object> OverBalance(decimal amount, decimal balance) => new(false, 400, "ErrCarSv.Ser_CusDebit_ReceptAmountOver",
        balance <= 0 ? "Không còn khoản nợ nào để thanh toán." : $"Số tiền ({amount:N0}đ) lớn hơn số còn nợ ({balance:N0}đ).", null);

    /// <summary>Lý do không được xóa một khoản nợ, null là xóa được. Gọi trong giao dịch.</summary>
    internal static async Task<string?> WhyKeepDebitAsync(AppDbContext db, SerCusDebit debit)
    {
        await db.SerCusDebits.Where(d => d.Id == debit.Id).ExecuteUpdateAsync(s => s.SetProperty(d => d.LogLUBy, d => d.LogLUBy));
        if (await db.SerPaymentDetails.AnyAsync(p => p.CusDebitID == debit.Id))
            return "Khoản nợ đã có phiếu thanh toán, hãy hủy phiếu đó trước khi xóa nợ.";
        if (debit.DebitType == "1" && debit.ROId is { } roId && await db.ROs.AnyAsync(r => r.Id == roId && (r.Status == ROStatus.Paid || r.Status == ROStatus.Finished)))
            return "Lệnh sửa chữa đã quyết toán theo khoản nợ này nên không xóa được.";
        return null;
    }

    internal static async Task<SerApiResult<object>> CreatePaymentAsync(
        AppDbContext db, SerDebitPaymentCreateDto? rq, string? scopedDealer, string paymentType, string maxNameErr, string maxCardErr, string actor)
    {
        for (var attempt = 1; ; attempt++)
            try { return await CreatePaymentOnceAsync(db, rq, scopedDealer, paymentType, maxNameErr, maxCardErr, actor); }
            // Hai bên nợ khác nhau thu cùng lúc có thể lấy trùng số phiếu: cấp số mới rồi ghi lại.
            catch (DbUpdateException) when (attempt < 3) { }
    }

    private static async Task<SerApiResult<object>> CreatePaymentOnceAsync(
        AppDbContext db,
        SerDebitPaymentCreateDto? rq,
        string? scopedDealer,
        string paymentType,
        string maxNameErr,
        string maxCardErr,
        string actor)
    {
        var dc = NormalizeDealer(!string.IsNullOrWhiteSpace(scopedDealer) ? scopedDealer : rq?.DealerCode);
        if (string.IsNullOrWhiteSpace(dc))
            return new(false, 400, "ErrCarSv.Ser_CusDebit_DealerCodeEmpty", "Mã đại lý không được trống.", null);
        if (rq == null || rq.PaymentAmount == null)
            return new(false, 400, "ErrCarSv.Ser_CusDebit_ReceptAmountEmpty", "Tiền nộp chưa được nhập.", null);
        if (rq.PaymentAmount.Value <= 0)
            return new(false, 400, "ErrCarSv.Ser_CusDebit_ReceptAmountNotNumber", "Số tiền thanh toán phải lớn hơn 0.", null);
        if (rq.PayDate == null)
            return new(false, 400, "ErrCarSv.Ser_CusDebit_PayDateEmpty", "Ngày trả tiền chưa được nhập.", null);
        if (CheckAmountAndDate(rq.PaymentAmount, rq.PayDate) is { } bad) return bad;

        var payPerson = rq.PayPersonName?.Trim();
        if (!string.IsNullOrEmpty(payPerson) && payPerson.Length > 100)
            return new(false, 400, maxNameErr, "Người trả không hợp lệ (tối đa 100 ký tự).", null);
        var idCard = rq.PayPersonIDCardNo?.Trim();
        if (!string.IsNullOrEmpty(idCard) && idCard.Length > 50)
            return new(false, 400, maxCardErr, "CCCD/CMND không hợp lệ (tối đa 50 ký tự).", null);

        int? cusId = paymentType == "1" ? rq.CusID : null;
        string? insNo = paymentType == "2" ? rq.InsNo?.Trim().ToUpperInvariant() : null;
        int? supplierId = paymentType == "3" ? rq.SupplierID : null;

        if (paymentType == "1" && (cusId == null || cusId <= 0))
            return new(false, 400, "ErrCarSv.Ser_CusDebit_CusIDEmpty", "Khách hàng chưa được nhập.", null);
        if (paymentType == "2" && string.IsNullOrWhiteSpace(insNo))
            return new(false, 400, "ErrCarSv.Ser_InsuranceDebitDetail_Get_DL", "Mã hãng bảo hiểm chưa được nhập.", null);
        if (paymentType == "3" && (supplierId == null || supplierId <= 0))
            return new(false, 400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_SupplierIDEmpty", "Mã nhà cung cấp chưa được nhập.", null);

        await using var tx = await StockTx.BeginAsync(db);
        try
        {
            var balance = await LockAndGetBalanceAsync(db, dc, paymentType, cusId, insNo, supplierId, null);
            if (rq.PaymentAmount.Value > balance) return OverBalance(rq.PaymentAmount.Value, balance);
            var paymentNo = await GeneratePaymentNoAsync(db, dc, rq.PayDate.Value, paymentType);
            var payment = new SerPayment
            {
                DealerCode = dc,
                CusID = cusId,
                InsNo = insNo,
                SupplierID = supplierId,
                PaymentNo = paymentNo,
                PaymentType = paymentType,
                PaymentAmount = rq.PaymentAmount.Value,
                PayPersonName = payPerson,
                PayPersonIDCardNo = idCard,
                PayDate = rq.PayDate.Value,
                Note = rq.Note?.Trim(),
                CreatedDate = DateTime.Now,
                CreatedBy = actor,
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            };

            var details = await AllocateFifoDetailsAsync(db, dc, paymentType, cusId, insNo, supplierId, rq.PaymentAmount.Value, excludePaymentId: null, actor);
            foreach (var d in details) payment.Details.Add(d);

            db.SerPayments.Add(payment);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", ProjectPayment(payment));
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private static async Task<List<SerPaymentDetail>> AllocateFifoDetailsAsync(
        AppDbContext db,
        string dc,
        string paymentType,
        int? cusId,
        string? insNo,
        int? supplierId,
        decimal paymentAmount,
        int? excludePaymentId,
        string actor)
    {
        var debitQuery = PartyDebits(db, dc, paymentType, cusId, insNo, supplierId).AsNoTracking();

        var debits = await debitQuery.OrderBy(d => d.DebitDate).ThenBy(d => d.Id).AsNoTracking().ToListAsync();
        var debitIds = debits.Select(d => d.Id).ToList();
        var allocatedQ = db.SerPaymentDetails.AsNoTracking()
            .Where(pd => pd.DealerCode == dc && debitIds.Contains(pd.CusDebitID));
        if (excludePaymentId.HasValue)
            allocatedQ = allocatedQ.Where(pd => pd.PaymentID != excludePaymentId.Value);
        var allocatedRows = debitIds.Count == 0
            ? []
            : await allocatedQ.Select(pd => new { pd.CusDebitID, pd.PaymentDetailAmount }).ToListAsync();
        var paidByDebit = allocatedRows
            .GroupBy(x => x.CusDebitID)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.PaymentDetailAmount));

        var list = new List<SerPaymentDetail>();
        var remaining = paymentAmount;
        foreach (var d in debits)
        {
            if (remaining <= 0) break;
            paidByDebit.TryGetValue(d.Id, out var alreadyPaid);
            var left = d.DebitAmount - alreadyPaid;
            if (left <= 0) continue;
            var alloc = left > remaining ? remaining : left;
            list.Add(new SerPaymentDetail
            {
                DealerCode = dc,
                CusDebitID = d.Id,
                PaymentDetailAmount = alloc,
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            });
            remaining -= alloc;
        }
        return list;
    }

    internal static async Task<SerApiResult<object>> UpdatePaymentAsync(
        AppDbContext db,
        SerDebitPaymentCreateDto? rq,
        string? scopedDealer,
        string paymentType,
        string maxNameErr,
        string maxCardErr,
        string actor)
    {
        var dc = NormalizeDealer(!string.IsNullOrWhiteSpace(scopedDealer) ? scopedDealer : rq?.DealerCode);
        if (string.IsNullOrWhiteSpace(dc))
            return new(false, 400, "ErrCarSv.Ser_CusDebit_DealerCodeEmpty", "Mã đại lý không được trống.", null);
        if (rq == null || rq.PaymentID == null || rq.PaymentID <= 0)
            return new(false, 400, "ErrCarSv.Ser_Payment_NotFound", "Thiếu mã phiếu thanh toán.", null);

        var payPerson = rq.PayPersonName?.Trim();
        if (!string.IsNullOrEmpty(payPerson) && payPerson.Length > 100)
            return new(false, 400, maxNameErr, "Người trả không hợp lệ (tối đa 100 ký tự).", null);
        var idCard = rq.PayPersonIDCardNo?.Trim();
        if (!string.IsNullOrEmpty(idCard) && idCard.Length > 50)
            return new(false, 400, maxCardErr, "CCCD/CMND không hợp lệ (tối đa 50 ký tự).", null);
        if (rq.PaymentAmount != null && rq.PaymentAmount.Value <= 0)
            return new(false, 400, "ErrCarSv.Ser_CusDebit_ReceptAmountNotNumber", "Số tiền thanh toán phải lớn hơn 0.", null);
        if (CheckAmountAndDate(rq.PaymentAmount, rq.PayDate) is { } bad) return bad;

        await using var tx = await StockTx.BeginAsync(db);
        try
        {
            // P1: filter DealerCode INSIDE FirstOrDefaultAsync
            var entity = await db.SerPayments
                .Include(x => x.Details)
                .FirstOrDefaultAsync(x => x.Id == rq.PaymentID.Value && x.DealerCode == dc && x.PaymentType == paymentType);
            if (entity == null)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErrCarSv.Ser_Payment_NotFound", $"Không tìm thấy phiếu thanh toán {rq.PaymentID} thuộc đại lý {dc}.", null);
            }

            var before = (entity.CusID, entity.InsNo, entity.SupplierID, entity.PaymentAmount);
            // Anti-wipe partial update
            if (rq.CusID != null && paymentType == "1") entity.CusID = rq.CusID;
            if (rq.InsNo != null && paymentType == "2") entity.InsNo = rq.InsNo.Trim().ToUpperInvariant();
            if (rq.SupplierID != null && paymentType == "3") entity.SupplierID = rq.SupplierID;
            if (rq.PaymentAmount != null) entity.PaymentAmount = rq.PaymentAmount.Value;
            if (rq.PayPersonName != null) entity.PayPersonName = payPerson;
            if (rq.PayPersonIDCardNo != null) entity.PayPersonIDCardNo = idCard;
            if (rq.PayDate != null) entity.PayDate = rq.PayDate.Value;
            if (rq.Note != null) entity.Note = rq.Note.Trim();
            entity.LogLUDateTime = DateTime.Now;
            entity.LogLUBy = actor;

            // Đổi số tiền hoặc đổi bên nợ đều phải phân bổ lại vào đúng khoản nợ.
            if (before != (entity.CusID, entity.InsNo, entity.SupplierID, entity.PaymentAmount))
            {
                var balance = await LockAndGetBalanceAsync(db, dc, paymentType, entity.CusID, entity.InsNo, entity.SupplierID, entity.Id);
                if (entity.PaymentAmount > balance)
                {
                    db.ChangeTracker.Clear();
                    return OverBalance(entity.PaymentAmount, balance);
                }
                if (entity.Details.Count > 0) db.SerPaymentDetails.RemoveRange(entity.Details);
                var newDetails = await AllocateFifoDetailsAsync(db, dc, paymentType, entity.CusID, entity.InsNo, entity.SupplierID, entity.PaymentAmount, entity.Id, actor);
                foreach (var d in newDetails) entity.Details.Add(d);
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", ProjectPayment(entity));
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    internal static async Task<SerApiResult<object>> DeletePaymentAsync(
        AppDbContext db,
        int paymentId,
        string? scopedDealer,
        string paymentType,
        string? actor = null)
    {
        var dc = NormalizeDealer(scopedDealer);
        if (string.IsNullOrWhiteSpace(dc))
            return new(false, 400, "ErrCarSv.Ser_CusDebit_DealerCodeEmpty", "Mã đại lý không được trống.", null);
        if (paymentId <= 0)
            return new(false, 400, "ErrCarSv.Ser_Payment_NotFound", "Mã phiếu thanh toán không hợp lệ.", null);

        await using var tx = await StockTx.BeginAsync(db);
        try
        {
            // P1: filter DealerCode INSIDE FirstOrDefaultAsync
            var entity = await db.SerPayments
                .Include(x => x.Details)
                .FirstOrDefaultAsync(x => x.Id == paymentId && x.DealerCode == dc && x.PaymentType == paymentType);
            if (entity == null)
                return new(false, 404, "ErrCarSv.Ser_Payment_NotFound", $"Không tìm thấy phiếu thanh toán {paymentId} thuộc đại lý {dc}.", null);

            if (entity.Details.Count > 0)
                db.SerPaymentDetails.RemoveRange(entity.Details);
            // Giữ phiếu làm dấu vết: chỉ nhả phần phân bổ và đánh dấu hủy, bộ lọc chung ẩn khỏi mọi màn và báo cáo.
            entity.CancelledAt = DateTime.Now;
            entity.CancelledBy = actor;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { deletedPaymentId = paymentId, entity.PaymentNo });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    internal static async Task<SerApiResult<object>> DeleteDebitAsync(
        AppDbContext db,
        int cusDebitId,
        string? scopedDealer,
        string debitType)
    {
        var dc = NormalizeDealer(scopedDealer);
        if (string.IsNullOrWhiteSpace(dc))
            return new(false, 400, "ErrCarSv.Ser_CusDebit_DealerCodeEmpty", "Mã đại lý không được trống.", null);
        if (cusDebitId <= 0)
            return new(false, 400, "ErrCarSv.Ser_CusDebit_NotFound", "Mã công nợ không hợp lệ.", null);

        await using var tx = await StockTx.BeginAsync(db);
        try
        {
            // P1: filter DealerCode INSIDE FirstOrDefaultAsync
            var debit = await db.SerCusDebits
                .FirstOrDefaultAsync(d => d.Id == cusDebitId && d.DealerCode == dc && d.DebitType == debitType);
            if (debit == null)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErrCarSv.Ser_CusDebit_NotFound", $"Không tìm thấy thông tin nợ {cusDebitId} thuộc đại lý {dc}.", null);
            }

            if (await WhyKeepDebitAsync(db, debit) is { } why)
                return new(false, 400, "ErrCarSv.Ser_CusDebit_StatusNotMatched", why, null);

            db.SerCusDebits.Remove(debit);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { deletedCusDebitId = cusDebitId });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }
}
