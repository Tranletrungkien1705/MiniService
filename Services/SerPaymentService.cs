using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public interface ISerPaymentService
{
    Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, DateTime? paymentFromDate, DateTime? paymentDate, string? paymentType, int pageIndex, int pageSize);
    Task<SerApiResult<byte[]>> ExportSearchDLAsync(string? dealerCode, DateTime? paymentFromDate, DateTime? paymentDate, string? paymentType);
    Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, DateTime? paymentFromDate, DateTime? paymentDate, string? paymentType);
}

/// <summary>
/// Port 1:1 SerPaymentController.cs (3 actions) — Bảng kê phiếu thu nợ (Ser_Payment).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerPaymentController.cs &amp; BizCarSv.Service.Report.cs
/// </summary>
public class SerPaymentService(AppDbContext db) : ISerPaymentService
{
    private async Task<List<object>> QueryRowsAsync(string? dealerCode, DateTime? fromDate, DateTime toDate, string? paymentType)
    {
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        var q = db.SerPayments.AsNoTracking().Where(p => p.PaymentType == "1" || p.PaymentType == "2");
        if (!string.IsNullOrWhiteSpace(dc))
            q = q.Where(p => p.DealerCode == dc);
        if (fromDate.HasValue)
        {
            var f = fromDate.Value.Date;
            q = q.Where(p => p.PayDate >= f);
        }
        var tEnd = toDate.Date.AddDays(1).AddTicks(-1);
        q = q.Where(p => p.PayDate <= tEnd);

        if (!string.IsNullOrWhiteSpace(paymentType))
        {
            var types = paymentType.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (types.Length > 0) q = q.Where(p => types.Contains(p.PaymentType));
        }

        var payments = await q.OrderByDescending(p => p.PayDate).ThenByDescending(p => p.Id).AsNoTracking().ToListAsync();
        var cusIds = payments.Where(p => p.CusID.HasValue).Select(p => p.CusID!.Value).Distinct().ToList();
        var supIds = payments.Where(p => p.SupplierID.HasValue).Select(p => p.SupplierID!.Value).Distinct().ToList();
        var insNos = payments.Where(p => !string.IsNullOrWhiteSpace(p.InsNo)).Select(p => p.InsNo!).Distinct().ToList();

        var cusMap = cusIds.Count == 0 ? new Dictionary<int, Customer>() : await db.Customers.AsNoTracking().Where(c => cusIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id);
        var supMap = supIds.Count == 0 ? new Dictionary<int, SerMstSupplier>() : await db.SerMstSuppliers.AsNoTracking().Where(s => supIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id);
        var insList = insNos.Count == 0 ? new List<SerInsurance>() : await db.SerInsurances.AsNoTracking().Where(i => insNos.Contains(i.InsNo)).ToListAsync();

        var list = new List<object>(payments.Count);
        foreach (var p in payments)
        {
            Customer? cus = p.CusID.HasValue && cusMap.TryGetValue(p.CusID.Value, out var cv) ? cv : null;
            SerMstSupplier? sup = p.SupplierID.HasValue && supMap.TryGetValue(p.SupplierID.Value, out var sv) ? sv : null;
            SerInsurance? ins = !string.IsNullOrWhiteSpace(p.InsNo) ? insList.FirstOrDefault(i => i.InsNo == p.InsNo && i.DealerCode == p.DealerCode) : null;

            list.Add(new
            {
                paymentID = p.Id,
                p.DealerCode,
                p.CusID,
                p.PaymentAmount,
                p.PayPersonName,
                p.PayPersonIDCardNo,
                p.PayDate,
                p.Note,
                p.LogLUDateTime,
                p.LogLUBy,
                p.PaymentNo,
                p.PaymentType,
                p.InsNo,
                p.SupplierID,
                cusname = cus?.Name,
                cusphone = cus?.Tel ?? cus?.Mobile ?? cus?.Phone,
                insVieName = ins?.InsVieName,
                insPhone = ins?.TelePhone,
                supplierCode = sup?.SupplierCode,
                supplierName = sup?.SupplierName,
                sppPhone = sup?.Phone,
                paymentTypeText = p.PaymentType == "1" ? "Khách hàng" : p.PaymentType == "2" ? "Bảo hiểm" : ""
            });
        }
        return list;
    }

    public async Task<SerApiResult<object>> SearchDLAsync(string? dealerCode, DateTime? paymentFromDate, DateTime? paymentDate, string? paymentType, int pageIndex, int pageSize)
    {
        if (!paymentDate.HasValue)
            return new(false, 400, "ErrCarSv.SerPayment_SearchDL_InvalidPaymentDate", "Đến ngày thu nợ (PaymentDate) không được trống.", null);
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var rows = await QueryRowsAsync(dealerCode, paymentFromDate, paymentDate.Value, paymentType);
        var total = rows.Count;
        var items = rows.Skip(pageIndex * pageSize).Take(pageSize).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new(true, 200, "0", "OK", new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount));
    }

    public async Task<SerApiResult<byte[]>> ExportSearchDLAsync(string? dealerCode, DateTime? paymentFromDate, DateTime? paymentDate, string? paymentType)
    {
        if (!paymentDate.HasValue)
            return new(false, 400, "ErrCarSv.SerPayment_ExportSearchDL_InvalidPaymentDate", "Đến ngày thu nợ (PaymentDate) không được trống.", null);

        var rows = await QueryRowsAsync(dealerCode, paymentFromDate, paymentDate.Value, paymentType);
        var sb = new StringBuilder();
        sb.AppendLine("PaymentID,PaymentNo,DealerCode,PaymentType,PaymentTypeText,PayDate,PaymentAmount,PayPersonName,Note");
        foreach (dynamic r in rows)
        {
            var note = ((string?)r.Note ?? "").Replace("\"", "\"\"");
            var person = ((string?)r.PayPersonName ?? "").Replace("\"", "\"\"");
            sb.AppendLine($"{r.paymentID},\"{r.PaymentNo}\",\"{r.DealerCode}\",\"{r.PaymentType}\",\"{r.paymentTypeText}\",\"{(DateTime)r.PayDate:yyyy-MM-dd}\",{r.PaymentAmount},\"{person}\",\"{note}\"");
        }
        return new(true, 200, "0", "OK", Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray());
    }

    public async Task<SerApiResult<object>> PrintDLAsync(string? dealerCode, DateTime? paymentFromDate, DateTime? paymentDate, string? paymentType)
    {
        if (!paymentDate.HasValue)
            return new(false, 400, "ErrCarSv.SerPayment_PrintDL_InvalidPaymentDate", "Đến ngày thu nợ (PaymentDate) không được trống.", null);

        var rows = await QueryRowsAsync(dealerCode, paymentFromDate, paymentDate.Value, paymentType);
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        var dealer = string.IsNullOrWhiteSpace(dc) ? null : await db.MstDealers.AsNoTracking().FirstOrDefaultAsync(d => d.DealerCode == dc);
        return new(true, 200, "0", "OK", new
        {
            dealerName = dealer?.DealerName ?? dc,
            fromDateToDate = $"{(paymentFromDate?.ToString("yyyy-MM-dd") ?? "")} - {paymentDate.Value:yyyy-MM-dd}",
            currenDateTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            lst_SerPaymentDetailTempPrint = rows
        });
    }
}
