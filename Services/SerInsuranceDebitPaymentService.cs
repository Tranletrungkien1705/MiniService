using Microsoft.EntityFrameworkCore;
using MiniService.Data;

namespace MiniService.Services;

public interface ISerInsuranceDebitPaymentService
{
    Task<SerPagedData<object>> SearchDLAsync(string? dealerCode, string? insName, string? isDebit, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByInsNoDLAsync(string? insNo, string? dealerCode);
    Task<SerApiResult<object>> CreateDLAsync(SerDebitPaymentCreateDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> UpdateDLAsync(SerDebitPaymentCreateDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> DeleteDLAsync(int paymentId, string? scopedDealer, string? actor = null);
    Task<SerApiResult<object>> DeleteDebitDLAsync(int cusDebitId, string? scopedDealer);
    Task<SerApiResult<object>> PrintDLAsync(int paymentId, string? scopedDealer);
}

/// <summary>
/// Port 1:1 SerInsuranceDebitPaymentController.cs (10 actions) — Quản lý công nợ &amp; thu tiền hãng bảo hiểm.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerInsuranceDebitPaymentController.cs
/// </summary>
public class SerInsuranceDebitPaymentService(AppDbContext db) : ISerInsuranceDebitPaymentService
{
    public async Task<SerPagedData<object>> SearchDLAsync(string? dealerCode, string? insName, string? isDebit, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);

        var debitsQ = db.SerCusDebits.AsNoTracking().Where(d => d.DebitType == "2" && d.InsNo != null);
        var paysQ = db.SerPayments.AsNoTracking().Where(p => p.PaymentType == "2" && p.InsNo != null);
        if (!string.IsNullOrWhiteSpace(dc))
        {
            debitsQ = debitsQ.Where(d => d.DealerCode == dc);
            paysQ = paysQ.Where(p => p.DealerCode == dc);
        }

        var debits = await debitsQ.Select(d => new { InsNo = d.InsNo!, Dealer = d.DealerCode ?? "", d.DebitAmount }).ToListAsync();
        var pays = await paysQ.Select(p => new { InsNo = p.InsNo!, Dealer = p.DealerCode, p.PaymentAmount }).ToListAsync();

        var keySet = debits.Select(d => (InsNo: d.InsNo.ToUpperInvariant(), d.Dealer))
            .Concat(pays.Select(p => (InsNo: p.InsNo.ToUpperInvariant(), p.Dealer)))
            .Distinct()
            .ToList();

        var insQ = db.SerInsurances.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dc)) insQ = insQ.Where(i => i.DealerCode == dc);
        if (!string.IsNullOrWhiteSpace(insName))
        {
            var pat = SerDebitPaymentCore.LikePattern(insName);
            insQ = insQ.Where(i => EF.Functions.Like(i.InsVieName, pat, "\\") || EF.Functions.Like(i.InsNo, pat, "\\"));
        }
        var insList = await insQ.AsNoTracking().ToListAsync();

        var rows = new List<(string SortKey, object Row)>();
        foreach (var (ino, dcode) in keySet)
        {
            var ins = insList.FirstOrDefault(i => i.InsNo.Equals(ino, StringComparison.OrdinalIgnoreCase)
                && (string.IsNullOrWhiteSpace(dcode) || string.Equals(i.DealerCode, dcode, StringComparison.OrdinalIgnoreCase)));
            if (ins == null && !string.IsNullOrWhiteSpace(insName)) continue;

            var debitAmt = debits.Where(d => d.InsNo.Equals(ino, StringComparison.OrdinalIgnoreCase) && d.Dealer == dcode).Sum(d => d.DebitAmount);
            var payAmt = pays.Where(p => p.InsNo.Equals(ino, StringComparison.OrdinalIgnoreCase) && p.Dealer == dcode).Sum(p => p.PaymentAmount);
            var deb = debitAmt - payAmt;
            if (isDebit == "1" && deb <= 0) continue;

            var dispName = ins?.InsVieName ?? ino;
            rows.Add((dispName, new
            {
                insNo = ino,
                dealerCode = dcode,
                insVieName = dispName,
                address = ins?.Address,
                telePhone = ins?.TelePhone,
                debitAmount = debitAmt,
                paymentAmount = payAmt,
                deb
            }));
        }

        var ordered = rows.OrderBy(r => r.SortKey, StringComparer.OrdinalIgnoreCase).Select(r => r.Row).ToList();
        var total = ordered.Count;
        var pageItems = ordered.Skip(pageIndex * pageSize).Take(pageSize).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(pageItems, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByInsNoDLAsync(string? insNo, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(insNo))
            return new(false, 400, "ErrCarSv.Ser_InsuranceDebitDetail_Get_DL", "Mã hãng bảo hiểm chưa được nhập.", null);

        var code = insNo.Trim().ToUpperInvariant();
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);

        var insQ = db.SerInsurances.AsNoTracking().Where(i => i.InsNo == code);
        var debitQ = db.SerCusDebits.AsNoTracking().Where(d => d.InsNo == code && d.DebitType == "2");
        var payQ = db.SerPayments.AsNoTracking().Include(p => p.Details).Where(p => p.InsNo == code && p.PaymentType == "2");
        if (!string.IsNullOrWhiteSpace(dc))
        {
            insQ = insQ.Where(i => i.DealerCode == dc);
            debitQ = debitQ.Where(d => d.DealerCode == dc);
            payQ = payQ.Where(p => p.DealerCode == dc);
        }

        var ins = await insQ.FirstOrDefaultAsync();
        var debits = await debitQ.OrderByDescending(d => d.Id).AsNoTracking().ToListAsync();
        var payments = await payQ.OrderByDescending(p => p.Id).AsNoTracking().ToListAsync();
        if (ins == null && debits.Count == 0 && payments.Count == 0)
            return new(false, 404, "ErrCarSv.Ser_CusDebit_NotFound", $"Không tìm thấy công nợ bảo hiểm {code}.", null);

        return new(true, 200, "0", "OK", new
        {
            lst_Ser_Insurance = ins == null ? Array.Empty<object>() : [new { ins.Id, ins.InsNo, ins.InsVieName, ins.Address, ins.TelePhone, ins.DealerCode }],
            lst_Ser_InsuranceDebit = debits.Select(SerDebitPaymentCore.ProjectDebit).ToList(),
            lst_Ser_Payment = payments.Select(SerDebitPaymentCore.ProjectPayment).ToList()
        });
    }

    public Task<SerApiResult<object>> CreateDLAsync(SerDebitPaymentCreateDto? rq, string? scopedDealer, string actor)
        => SerDebitPaymentCore.CreatePaymentAsync(
            db, rq, scopedDealer, "2",
            "ErrCarSv.SerInsuranceDebitPayment_CreateDL_PayPersonName_IsMaxLength",
            "ErrCarSv.SerInsuranceDebitPayment_CreateDL_PayPersonIDCardNo_IsMaxLength",
            actor);

    public Task<SerApiResult<object>> UpdateDLAsync(SerDebitPaymentCreateDto? rq, string? scopedDealer, string actor)
        => SerDebitPaymentCore.UpdatePaymentAsync(
            db, rq, scopedDealer, "2",
            "ErrCarSv.SerInsuranceDebitPayment_CreateDL_PayPersonName_IsMaxLength",
            "ErrCarSv.SerInsuranceDebitPayment_CreateDL_PayPersonIDCardNo_IsMaxLength",
            actor);

    public Task<SerApiResult<object>> DeleteDLAsync(int paymentId, string? scopedDealer, string? actor = null)
        => SerDebitPaymentCore.DeletePaymentAsync(db, paymentId, scopedDealer, "2", actor);

    public Task<SerApiResult<object>> DeleteDebitDLAsync(int cusDebitId, string? scopedDealer)
        => SerDebitPaymentCore.DeleteDebitAsync(db, cusDebitId, scopedDealer, "2");

    public async Task<SerApiResult<object>> PrintDLAsync(int paymentId, string? scopedDealer)
    {
        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer);
        var q = db.SerPayments.AsNoTracking().Where(p => p.Id == paymentId && p.PaymentType == "2");
        if (!string.IsNullOrWhiteSpace(dc)) q = q.Where(p => p.DealerCode == dc);
        var p = await q.FirstOrDefaultAsync();
        if (p == null)
            return new(false, 404, "ErrCarSv.Ser_Payment_NotFound", $"Không tìm thấy phiếu thu {paymentId}.", null);

        var ins = !string.IsNullOrWhiteSpace(p.InsNo)
            ? await db.SerInsurances.AsNoTracking().FirstOrDefaultAsync(i => i.InsNo == p.InsNo && i.DealerCode == p.DealerCode)
            : null;
        return new(true, 200, "0", "OK", new
        {
            paymentID = p.Id,
            reportNo = p.PaymentNo,
            date = p.PayDate.ToString("yyyy-MM-dd"),
            dealerCode = p.DealerCode,
            customerName = ins?.InsVieName ?? p.InsNo ?? "",
            address = ins?.Address ?? "",
            note = p.Note ?? "",
            payPerson = p.PayPersonName ?? "",
            paymentAmount = p.PaymentAmount,
            userName = p.CreatedBy ?? p.LogLUBy ?? ""
        });
    }
}
