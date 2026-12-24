using Microsoft.EntityFrameworkCore;
using MiniService.Data;

namespace MiniService.Services;

public interface ISerSupplierDebitPaymentService
{
    Task<SerPagedData<object>> SearchDLAsync(string? dealerCode, string? supplierName, string? isDebit, int pageIndex, int pageSize, string? supplierCode = null, int? supplierId = null);
    Task<SerApiResult<object>> GetBySupplierIdDLAsync(int supplierId, string? dealerCode);
    Task<SerApiResult<object>> CreateDLAsync(SerDebitPaymentCreateDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> UpdateDLAsync(SerDebitPaymentCreateDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> DeleteDLAsync(int paymentId, string? scopedDealer, string? actor = null);
    Task<SerApiResult<object>> DeleteDebitDLAsync(int cusDebitId, string? scopedDealer);
    Task<SerApiResult<object>> PrintDLAsync(int paymentId, string? scopedDealer);
}

/// <summary>
/// Port 1:1 SerSupplierDebitPaymentController.cs (10 actions) — Quản lý công nợ &amp; chi trả nhà cung cấp.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerSupplierDebitPaymentController.cs
/// </summary>
public class SerSupplierDebitPaymentService(AppDbContext db) : ISerSupplierDebitPaymentService
{
    public async Task<SerPagedData<object>> SearchDLAsync(string? dealerCode, string? supplierName, string? isDebit, int pageIndex, int pageSize, string? supplierCode = null, int? supplierId = null)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);

        var debitsQ = db.SerCusDebits.AsNoTracking().Where(d => d.DebitType == "3" && d.SupplierID != null);
        var paysQ = db.SerPayments.AsNoTracking().Where(p => p.PaymentType == "3" && p.SupplierID != null);
        if (!string.IsNullOrWhiteSpace(dc))
        {
            debitsQ = debitsQ.Where(d => d.DealerCode == dc);
            paysQ = paysQ.Where(p => p.DealerCode == dc);
        }
        if (supplierId.HasValue && supplierId.Value > 0)
        {
            debitsQ = debitsQ.Where(d => d.SupplierID == supplierId.Value);
            paysQ = paysQ.Where(p => p.SupplierID == supplierId.Value);
        }

        var debits = await debitsQ.Select(d => new { SupplierID = d.SupplierID!.Value, Dealer = d.DealerCode ?? "", d.DebitAmount }).ToListAsync();
        var pays = await paysQ.Select(p => new { SupplierID = p.SupplierID!.Value, Dealer = p.DealerCode, p.PaymentAmount }).ToListAsync();

        var keySet = debits.Select(d => (d.SupplierID, d.Dealer))
            .Concat(pays.Select(p => (p.SupplierID, p.Dealer)))
            .Distinct()
            .ToList();

        var supIds = keySet.Select(k => k.SupplierID).Distinct().ToList();
        var supQ = db.SerMstSuppliers.AsNoTracking().Where(s => supIds.Contains(s.Id));
        if (!string.IsNullOrWhiteSpace(supplierCode))
        {
            var sc = supplierCode.Trim().ToUpperInvariant();
            supQ = supQ.Where(s => s.SupplierCode == sc);
        }
        if (!string.IsNullOrWhiteSpace(supplierName))
        {
            var pat = SerDebitPaymentCore.LikePattern(supplierName);
            supQ = supQ.Where(s => EF.Functions.Like(s.SupplierName, pat, "\\") || EF.Functions.Like(s.SupplierCode, pat, "\\"));
        }
        var suppliers = await supQ.ToDictionaryAsync(s => s.Id);

        var rows = new List<(string SortKey, object Row)>();
        foreach (var (sid, dcode) in keySet)
        {
            if (!suppliers.TryGetValue(sid, out var sup)) continue;
            var debitAmt = debits.Where(d => d.SupplierID == sid && d.Dealer == dcode).Sum(d => d.DebitAmount);
            var payAmt = pays.Where(p => p.SupplierID == sid && p.Dealer == dcode).Sum(p => p.PaymentAmount);
            var deb = debitAmt - payAmt;
            if (isDebit == "1" && deb <= 0) continue;

            rows.Add((sup.SupplierName, new
            {
                supplierID = sid,
                dealerCode = dcode,
                supplierCode = sup.SupplierCode,
                supplierName = sup.SupplierName,
                address = sup.Address,
                phone = sup.Phone,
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

    public async Task<SerApiResult<object>> GetBySupplierIdDLAsync(int supplierId, string? dealerCode)
    {
        if (supplierId <= 0)
            return new(false, 400, "ErrCarSv.Ser_Inv_StockIn_Ser_CusDebit_Create_SupplierIDEmpty", "Mã nhà cung cấp trống.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        var supQ = db.SerMstSuppliers.AsNoTracking().Where(s => s.Id == supplierId);
        if (!string.IsNullOrWhiteSpace(dc))
            supQ = supQ.Where(s => s.DealerCode == dc);
        var sup = await supQ.FirstOrDefaultAsync();
        if (sup == null)
            return new(false, 404, "ErrCarSv.SerSupplierDebitDetailGet_DL", $"Không tìm thấy nhà cung cấp {supplierId}.", null);

        var debitQ = db.SerCusDebits.AsNoTracking().Where(d => d.SupplierID == supplierId && d.DebitType == "3");
        var payQ = db.SerPayments.AsNoTracking().Include(p => p.Details).Where(p => p.SupplierID == supplierId && p.PaymentType == "3");
        if (!string.IsNullOrWhiteSpace(dc))
        {
            debitQ = debitQ.Where(d => d.DealerCode == dc);
            payQ = payQ.Where(p => p.DealerCode == dc);
        }

        var debits = await debitQ.OrderByDescending(d => d.Id).AsNoTracking().ToListAsync();
        var payments = await payQ.OrderByDescending(p => p.Id).AsNoTracking().ToListAsync();

        return new(true, 200, "0", "OK", new
        {
            lst_Ser_Mst_Supplier = new[] { new { sup.Id, sup.SupplierCode, sup.SupplierName, sup.Address, sup.Phone, sup.DealerCode } },
            lst_Ser_SupplierDebit = debits.Select(SerDebitPaymentCore.ProjectDebit).ToList(),
            lst_Ser_Payment = payments.Select(SerDebitPaymentCore.ProjectPayment).ToList()
        });
    }

    public Task<SerApiResult<object>> CreateDLAsync(SerDebitPaymentCreateDto? rq, string? scopedDealer, string actor)
        => SerDebitPaymentCore.CreatePaymentAsync(
            db, rq, scopedDealer, "3",
            "ErrCarSv.SerSupplierDebitPayment_CreateDL_PayPersonName_IsMaxLength",
            "ErrCarSv.SerSupplierDebitPayment_CreateDL_PayPersonIDCardNo_IsMaxLength",
            actor);

    public Task<SerApiResult<object>> UpdateDLAsync(SerDebitPaymentCreateDto? rq, string? scopedDealer, string actor)
        => SerDebitPaymentCore.UpdatePaymentAsync(
            db, rq, scopedDealer, "3",
            "ErrCarSv.SerSupplierDebitPayment_CreateDL_PayPersonName_IsMaxLength",
            "ErrCarSv.SerSupplierDebitPayment_CreateDL_PayPersonIDCardNo_IsMaxLength",
            actor);

    public Task<SerApiResult<object>> DeleteDLAsync(int paymentId, string? scopedDealer, string? actor = null)
        => SerDebitPaymentCore.DeletePaymentAsync(db, paymentId, scopedDealer, "3", actor);

    public Task<SerApiResult<object>> DeleteDebitDLAsync(int cusDebitId, string? scopedDealer)
        => SerDebitPaymentCore.DeleteDebitAsync(db, cusDebitId, scopedDealer, "3");

    public async Task<SerApiResult<object>> PrintDLAsync(int paymentId, string? scopedDealer)
    {
        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer);
        var q = db.SerPayments.AsNoTracking().Where(p => p.Id == paymentId && p.PaymentType == "3");
        if (!string.IsNullOrWhiteSpace(dc)) q = q.Where(p => p.DealerCode == dc);
        var p = await q.FirstOrDefaultAsync();
        if (p == null)
            return new(false, 404, "ErrCarSv.Ser_Payment_NotFound", $"Không tìm thấy phiếu chi {paymentId}.", null);

        var sup = p.SupplierID.HasValue ? await db.SerMstSuppliers.AsNoTracking().FirstOrDefaultAsync(s => s.Id == p.SupplierID.Value) : null;
        return new(true, 200, "0", "OK", new
        {
            paymentID = p.Id,
            reportNo = p.PaymentNo,
            date = p.PayDate.ToString("yyyy-MM-dd"),
            dealerCode = p.DealerCode,
            customerName = sup?.SupplierName ?? p.PayPersonName ?? "",
            address = sup?.Address ?? "",
            note = p.Note ?? "",
            payPerson = p.PayPersonName ?? "",
            paymentAmount = p.PaymentAmount,
            userName = p.CreatedBy ?? p.LogLUBy ?? ""
        });
    }
}
