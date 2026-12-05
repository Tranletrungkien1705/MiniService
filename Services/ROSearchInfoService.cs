using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public interface IROSearchInfoService
{
    Task<SerPagedData<object>> SearchAsync(
        string? dealerCode, DateTime? checkInDateFrom, DateTime? checkInDateTo,
        string? plateNo, string? frameNo, string? cusName,
        string? flagChoSua, string? flagDangSua, string? flagRepaired, string? flagCheckEnd,
        string? flagPaid, string? flagFinished, string? flagReject, string? flagKhongDung,
        bool isWh, int pageIndex, int pageSize);
}

/// <summary>
/// Port 1:1 ROSearchInfoController.cs (2 actions: SearchDL, SearchWHDL) — ROSearchInfo.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\ROSearchInfoController.cs
/// </summary>
public class ROSearchInfoService(AppDbContext db) : IROSearchInfoService
{
    public async Task<SerPagedData<object>> SearchAsync(
        string? dealerCode, DateTime? checkInDateFrom, DateTime? checkInDateTo,
        string? plateNo, string? frameNo, string? cusName,
        string? flagChoSua, string? flagDangSua, string? flagRepaired, string? flagCheckEnd,
        string? flagPaid, string? flagFinished, string? flagReject, string? flagKhongDung,
        bool isWh, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.ROs.AsNoTracking().Include(r => r.Car).Include(r => r.Customer).AsQueryable();

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(r => r.DealerCode == dc);
        }

        if (checkInDateFrom.HasValue)
        {
            var df = checkInDateFrom.Value.Date;
            q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) >= df);
        }
        if (checkInDateTo.HasValue)
        {
            var dt = checkInDateTo.Value.Date.AddDays(1).AddSeconds(-1);
            q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) <= dt);
        }

        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = $"%{plateNo.Trim()}%";
            q = q.Where(r => EF.Functions.Like(r.PlateNo ?? "", pat) || (r.Car != null && EF.Functions.Like(r.Car.Plate, pat)));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = $"%{frameNo.Trim()}%";
            q = q.Where(r => EF.Functions.Like(r.FrameNo ?? "", pat) || (r.Car != null && EF.Functions.Like(r.Car.Vin ?? "", pat)));
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = $"%{cusName.Trim()}%";
            q = q.Where(r => EF.Functions.Like(r.CusName ?? "", pat) || (r.Customer != null && EF.Functions.Like(r.Customer.Name, pat)));
        }

        // Lọc theo 8 cờ trạng thái RO giống hệt ROSearchInfoController.cs
        var statuses = new List<ROStatus>();
        if (flagChoSua == "1") { statuses.Add(ROStatus.Printed); statuses.Add(ROStatus.HasRO); statuses.Add(ROStatus.Created); }
        if (flagDangSua == "1") statuses.Add(ROStatus.InGarage);
        if (flagRepaired == "1") statuses.Add(ROStatus.Repaired);
        if (flagCheckEnd == "1") statuses.Add(ROStatus.CheckEnd);
        if (flagPaid == "1") statuses.Add(ROStatus.Paid);
        if (flagFinished == "1") statuses.Add(ROStatus.Finished);
        if (flagReject == "1") statuses.Add(ROStatus.Rejected);
        if (flagKhongDung == "1") { statuses.Add(ROStatus.Wait4Part); statuses.Add(ROStatus.HasPart); statuses.Add(ROStatus.NotResponding); }

        if (statuses.Count > 0)
            q = q.Where(r => statuses.Contains(r.Status));

        var total = await q.CountAsync();
        var ros = await q.OrderByDescending(r => r.Id)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .ToListAsync();

        var roIds = ros.Select(r => r.Id).ToList();
        var paidMap = roIds.Count > 0
            ? (await db.Payments.AsNoTracking()
                .Where(p => roIds.Contains(p.ROId))
                .GroupBy(p => p.ROId)
                .Select(g => new { ROId = g.Key, PaidAt = g.Max(x => x.PaidAt) })
                .ToListAsync())
                .ToDictionary(x => x.ROId, x => (DateTime?)x.PaidAt)
            : new Dictionary<int, DateTime?>();

        var items = ros.Select(r =>
        {
            var st = Ui.Status(r.Status);
            paidMap.TryGetValue(r.Id, out var paidAt);
            var trademark = r.TradeMarkName ?? r.Car?.TradeMarkName ?? r.TradeMarkCode ?? "";
            var model = r.ModelName ?? r.Car?.Model ?? "";
            var tmModel = string.IsNullOrWhiteSpace(trademark) ? model : $"{trademark} - {model}";
            return (object)new
            {
                roRONo = r.Code,
                roNo = r.Code,
                roID = r.Id,
                plateNo = r.PlateNo ?? r.Car?.Plate ?? "",
                frameNo = r.FrameNo ?? r.Car?.Vin ?? "",
                cusName = r.CusName ?? r.Customer?.Name ?? "",
                colorCode = r.ColorCode ?? r.Car?.Color ?? "",
                trademarkNameModel = tmModel,
                creator = string.IsNullOrWhiteSpace(r.ServiceAdvisor) ? r.CreatedBy : r.ServiceAdvisor,
                creatorName = string.IsNullOrWhiteSpace(r.ServiceAdvisor) ? r.CreatedBy : r.ServiceAdvisor,
                checkInDate = r.IntakeAt ?? r.CreatedAt,
                planedDeliveryDate = r.ExpectedDelivery,
                paidCreatedDate = r.PaidCreatedDate ?? paidAt,
                statusName = st.text,
                status = st.code,
                cusRequest = r.CustomerRequest ?? "",
                isWh
            };
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }
}
