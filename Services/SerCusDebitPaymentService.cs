using Microsoft.EntityFrameworkCore;
using MiniService.Data;

namespace MiniService.Services;

public interface ISerCusDebitPaymentService
{
    Task<SerPagedData<object>> SearchDLAsync(string? dealerCode, string? cusName, string? groupName, string? isDebit, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByCusIdDLAsync(int cusId, string? dealerCode);
    Task<SerApiResult<object>> CreateDLAsync(SerDebitPaymentCreateDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> UpdateDLAsync(SerDebitPaymentCreateDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> DeleteDLAsync(int paymentId, string? scopedDealer, string? actor = null);
    Task<SerApiResult<object>> DeleteDebitDLAsync(int cusDebitId, string? scopedDealer);
    Task<SerApiResult<object>> PrintDLAsync(int paymentId, string? scopedDealer);
}

/// <summary>
/// Port 1:1 SerCusDebitPaymentController.cs (10 actions) — Quản lý công nợ &amp; thu tiền khách hàng.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerCusDebitPaymentController.cs
/// </summary>
public class SerCusDebitPaymentService(AppDbContext db) : ISerCusDebitPaymentService
{
    public async Task<SerPagedData<object>> SearchDLAsync(string? dealerCode, string? cusName, string? groupName, string? isDebit, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);

        var debitsQ = db.SerCusDebits.AsNoTracking().Where(d => d.DebitType == "1");
        var paysQ = db.SerPayments.AsNoTracking().Where(p => p.PaymentType == "1");
        if (!string.IsNullOrWhiteSpace(dc))
        {
            debitsQ = debitsQ.Where(d => d.DealerCode == dc);
            paysQ = paysQ.Where(p => p.DealerCode == dc);
        }

        var debits = await debitsQ.Select(d => new { d.CusId, d.DealerCode, d.DebitAmount }).ToListAsync();
        var pays = await paysQ.Where(p => p.CusID != null).Select(p => new { CusId = p.CusID!.Value, p.DealerCode, p.PaymentAmount }).ToListAsync();

        var keySet = debits.Select(d => (d.CusId, Dealer: d.DealerCode ?? ""))
            .Concat(pays.Select(p => (p.CusId, Dealer: p.DealerCode)))
            .Distinct()
            .ToList();

        var cusIds = keySet.Select(k => k.CusId).Distinct().ToList();
        var cusQuery = db.Customers.AsNoTracking().Where(c => cusIds.Contains(c.Id));
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = SerDebitPaymentCore.LikePattern(cusName);
            cusQuery = cusQuery.Where(c => EF.Functions.Like(c.Name, pat, "\\"));
        }
        var customers = await cusQuery.ToDictionaryAsync(c => c.Id);

        var grpLinks = await db.SerCustomerGroupCustomers.AsNoTracking()
            .Where(g => cusIds.Contains(g.CusID))
            .Join(db.SerCustomerGroups.AsNoTracking(), l => l.CustomerGroupId, g => g.Id, (l, g) => new { l.CusID, g.GroupNo, g.GroupName, g.Address })
            .ToListAsync();
        var grpByCus = grpLinks.GroupBy(x => x.CusID).ToDictionary(g => g.Key, g => g.First());

        var rows = new List<(string SortKey, object Row)>();
        foreach (var (cid, dcode) in keySet)
        {
            if (!customers.TryGetValue(cid, out var c)) continue;
            grpByCus.TryGetValue(cid, out var grp);
            var gName = grp?.GroupName ?? c.Name;
            if (!string.IsNullOrWhiteSpace(groupName) && !gName.Contains(groupName.Trim(), StringComparison.OrdinalIgnoreCase))
                continue;

            var debitAmt = debits.Where(d => d.CusId == cid && (d.DealerCode ?? "") == dcode).Sum(d => d.DebitAmount);
            var payAmt = pays.Where(p => p.CusId == cid && p.DealerCode == dcode).Sum(p => p.PaymentAmount);
            var deb = debitAmt - payAmt;
            if (isDebit == "1" && deb <= 0) continue;

            rows.Add((gName, new
            {
                cusID = cid,
                dealerCode = dcode,
                cusName = c.Name,
                address = c.Address,
                contName = c.ContName,
                groupName = gName,
                groupNo = grp?.GroupNo ?? "",
                groupAddress = grp?.Address ?? c.Address,
                debitAmount = debitAmt,
                paymentAmount = payAmt,
                deb,
                mobile = c.Mobile ?? c.Phone,
                plateNo = (string?)null,
                modelCode = (string?)null,
                modelName = (string?)null
            }));
        }

        var ordered = rows.OrderBy(r => r.SortKey, StringComparer.OrdinalIgnoreCase).Select(r => r.Row).ToList();
        var total = ordered.Count;
        var pageItems = ordered.Skip(pageIndex * pageSize).Take(pageSize).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(pageItems, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByCusIdDLAsync(int cusId, string? dealerCode)
    {
        if (cusId <= 0)
            return new(false, 400, "ErrCarSv.Ser_CusDebit_CusIDEmpty", "Khách hàng chưa được nhập.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        var cusQ = db.Customers.AsNoTracking().Where(c => c.Id == cusId);
        if (!string.IsNullOrWhiteSpace(dc))
            cusQ = cusQ.Where(c => c.DealerCode == dc);
        var cus = await cusQ.FirstOrDefaultAsync();
        if (cus == null)
            return new(false, 404, "ErrCarSv.Ser_CusDebit_NotFound", $"Không tìm thấy khách hàng {cusId}.", null);

        var debitQ = db.SerCusDebits.AsNoTracking().Where(d => d.CusId == cusId && d.DebitType == "1");
        var payQ = db.SerPayments.AsNoTracking().Include(p => p.Details).Where(p => p.CusID == cusId && p.PaymentType == "1");
        if (!string.IsNullOrWhiteSpace(dc))
        {
            debitQ = debitQ.Where(d => d.DealerCode == dc);
            payQ = payQ.Where(p => p.DealerCode == dc);
        }

        var debits = await debitQ.OrderByDescending(d => d.Id).AsNoTracking().ToListAsync();
        var payments = await payQ.OrderByDescending(p => p.Id).AsNoTracking().ToListAsync();
        var carQ = db.Cars.AsNoTracking().Where(c => c.CustomerId == cusId);
        if (!string.IsNullOrWhiteSpace(dc))
            carQ = carQ.Where(c => c.DealerCode == dc);
        var car = await carQ.FirstOrDefaultAsync();

        return new(true, 200, "0", "OK", new
        {
            lst_Ser_Customer = new[] { new { cus.Id, cusName = cus.Name, cus.Address, plateNo = car?.Plate, cus.ContName, cus.Mobile, cus.DealerCode } },
            lst_Ser_CusDebit = debits.Select(SerDebitPaymentCore.ProjectDebit).ToList(),
            lst_Ser_Payment = payments.Select(SerDebitPaymentCore.ProjectPayment).ToList()
        });
    }

    public Task<SerApiResult<object>> CreateDLAsync(SerDebitPaymentCreateDto? rq, string? scopedDealer, string actor)
        => SerDebitPaymentCore.CreatePaymentAsync(
            db, rq, scopedDealer, "1",
            "ErrCarSv.SerCusDebitPayment_CreateDL_PayPersonName_IsMaxLength",
            "ErrCarSv.SerCusDebitPayment_CreateDL_PayPersonIDCardNo_IsMaxLength",
            actor);

    public Task<SerApiResult<object>> UpdateDLAsync(SerDebitPaymentCreateDto? rq, string? scopedDealer, string actor)
        => SerDebitPaymentCore.UpdatePaymentAsync(
            db, rq, scopedDealer, "1",
            "ErrCarSv.SerCusDebitPayment_CreateDL_PayPersonName_IsMaxLength",
            "ErrCarSv.SerCusDebitPayment_CreateDL_PayPersonIDCardNo_IsMaxLength",
            actor);

    public Task<SerApiResult<object>> DeleteDLAsync(int paymentId, string? scopedDealer, string? actor = null)
        => SerDebitPaymentCore.DeletePaymentAsync(db, paymentId, scopedDealer, "1", actor);

    public Task<SerApiResult<object>> DeleteDebitDLAsync(int cusDebitId, string? scopedDealer)
        => SerDebitPaymentCore.DeleteDebitAsync(db, cusDebitId, scopedDealer, "1");

    public async Task<SerApiResult<object>> PrintDLAsync(int paymentId, string? scopedDealer)
    {
        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer);
        var q = db.SerPayments.AsNoTracking().Where(p => p.Id == paymentId && p.PaymentType == "1");
        if (!string.IsNullOrWhiteSpace(dc)) q = q.Where(p => p.DealerCode == dc);
        var p = await q.FirstOrDefaultAsync();
        if (p == null)
            return new(false, 404, "ErrCarSv.Ser_Payment_NotFound", $"Không tìm thấy phiếu thu {paymentId}.", null);

        var cus = p.CusID.HasValue ? await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == p.CusID.Value) : null;
        var dealer = await db.MstDealers.AsNoTracking().FirstOrDefaultAsync(d => d.DealerCode == p.DealerCode);
        return new(true, 200, "0", "OK", new
        {
            paymentID = p.Id,
            reportNo = p.PaymentNo,
            date = p.PayDate.ToString("yyyy-MM-dd"),
            dealerName = dealer?.DealerName ?? p.DealerCode,
            customerName = cus?.Name ?? p.PayPersonName ?? "",
            address = cus?.Address ?? "",
            note = p.Note ?? "",
            payPerson = p.PayPersonName ?? "",
            paymentAmount = p.PaymentAmount,
            userName = p.CreatedBy ?? p.LogLUBy ?? ""
        });
    }
}
