using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

/// <summary>Doanh thu của các lệnh đã thanh toán trong một ngày; Count = số lệnh.</summary>
public class RevenueDay
{
    public DateTime Day { get; init; }
    public int Count { get; set; }
    public decimal LaborBefore { get; set; }
    public decimal LaborAfter { get; set; }
    public decimal PartBefore { get; set; }
    public decimal PartAfter { get; set; }
    public decimal After => LaborAfter + PartAfter;
}

public class PartQty
{
    public int PartId { get; init; }
    public decimal Qty { get; init; }
}

/// <summary>Truy vấn dùng chung cho bảng điều hành và báo cáo: bộ nhớ không tăng theo số RO.</summary>
public static class BigDataQueries
{
    /// <summary>
    /// Doanh thu theo ngày thu tiền, from tới trước to. Công thức nằm ở RoService.Revenue; ở đây chỉ đọc lần lượt từng lệnh, không giữ lại,
    /// nên bộ nhớ không tăng theo số lệnh. Điều kiện lọc phải khớp RoService.IsPaid và RoService.RevenueDate.
    /// </summary>
    public static async Task<List<RevenueDay>> RevenueByDayAsync(this IQueryable<RepairOrder> ros, DateTime from, DateTime to, CancellationToken ct = default)
    {
        var days = new Dictionary<DateTime, RevenueDay>();
        var paid = ros.Where(r => (r.Status == ROStatus.Paid || r.Status == ROStatus.Finished)
                && (r.PaidCreatedDate ?? r.FinishedAt ?? r.CreatedAt) >= from && (r.PaidCreatedDate ?? r.FinishedAt ?? r.CreatedAt) < to)
            .Select(r => new RepairOrder
            {
                Id = r.Id, Status = r.Status, PaidCreatedDate = r.PaidCreatedDate, FinishedAt = r.FinishedAt, CreatedAt = r.CreatedAt, AmountDiscountOther = r.AmountDiscountOther,
                Lines = r.Lines.Select(l => new RepairLine { Type = l.Type, ExpenseType = l.ExpenseType, Quantity = l.Quantity, UnitPrice = l.UnitPrice, Factor = l.Factor, VAT = l.VAT }).ToList()
            });
        await foreach (var ro in paid.AsAsyncEnumerable().WithCancellation(ct))
        {
            var day = RoService.RevenueDate(ro).Date;
            if (!days.TryGetValue(day, out var d)) days[day] = d = new RevenueDay { Day = day };
            d.Count++;
            d.LaborBefore += RoService.Revenue(ro, l => l.Type == LineType.Labor, beforeVat: true);
            d.LaborAfter += RoService.Revenue(ro, l => l.Type == LineType.Labor);
            d.PartBefore += RoService.Revenue(ro, l => l.Type != LineType.Labor, beforeVat: true);
            d.PartAfter += RoService.Revenue(ro, l => l.Type != LineType.Labor);
        }
        return [.. days.Values];
    }

    /// <summary>Số xe đã giao theo ngày giao, from tới trước to. Lệnh mới thu tiền chưa tính là đã giao.</summary>
    public static Task<Dictionary<DateTime, int>> DeliveredByDayAsync(this IQueryable<RepairOrder> ros, DateTime from, DateTime to)
        => ros.Where(r => r.Status == ROStatus.Finished && (r.FinishedAt ?? r.FinishedDate) >= from && (r.FinishedAt ?? r.FinishedDate) < to)
            .GroupBy(r => (r.FinishedAt ?? r.FinishedDate)!.Value.Date).Select(g => new { Day = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Day, x => x.Count);

    // SQLite không SUM được decimal: cộng dần từng dòng (không giữ lại); PostgreSQL cộng ngay trong SQL. Hai đường cho cùng một số.
    public static async Task<Dictionary<int, decimal>> SumByPartAsync(this IQueryable<PartQty> q, AppDbContext db, CancellationToken ct = default)
    {
        if (db.Database.IsNpgsql()) return await SumInSql(q).ToDictionaryAsync(x => x.PartId, x => x.Qty, ct);
        var sum = new Dictionary<int, decimal>();
        await foreach (var x in q.AsAsyncEnumerable().WithCancellation(ct))
            sum[x.PartId] = sum.GetValueOrDefault(x.PartId) + x.Qty;
        return sum;
    }

    internal static IQueryable<PartQty> SumInSql(IQueryable<PartQty> q)
        => q.GroupBy(x => x.PartId).Select(g => new PartQty { PartId = g.Key, Qty = g.Sum(x => x.Qty) });

    /// <summary>Một trang RO. Lọc biển số bỏ dấu cách, chấm, gạch nên chỉ đọc cột biển số để tìm, rồi mới lấy đủ các RO của trang.</summary>
    public static async Task<(List<RepairOrder> Items, int Total)> PageAsync(this IQueryable<RepairOrder> ordered, int pageIndex, int pageSize, Func<string, bool>? plate)
    {
        if (plate == null)
            return (await ordered.Skip(pageIndex * pageSize).Take(pageSize).ToListAsync(), await ordered.CountAsync());
        var ids = new List<int>();
        await foreach (var r in ordered.Select(r => new { r.Id, Plate = r.PlateNo ?? r.Car.Plate }).AsAsyncEnumerable())
            if (plate(SerCustomerCarService.NormPlate(r.Plate))) ids.Add(r.Id);
        var page = ids.Skip(pageIndex * pageSize).Take(pageSize).ToList();
        return (await ordered.Where(r => page.Contains(r.Id)).ToListAsync(), ids.Count);
    }

    /// <summary>RO chỉ gồm các cột mà báo cáo và danh sách cần; cột khác để trống. Báo cáo cần thêm cột thì thêm ở đây.</summary>
    public static readonly Expression<Func<RepairOrder, RepairOrder>> Slim = r => new RepairOrder
    {
        Id = r.Id, Code = r.Code, DealerCode = r.DealerCode, Status = r.Status, ROType = r.ROType, IsReRepair = r.IsReRepair, Technician = r.Technician,
        CreatedAt = r.CreatedAt, IntakeAt = r.IntakeAt, StartDate = r.StartDate, FinishedDate = r.FinishedDate, FinishedAt = r.FinishedAt,
        PaidCreatedDate = r.PaidCreatedDate, ExpectedDelivery = r.ExpectedDelivery, TotalActHours = r.TotalActHours,
        PlateNo = r.PlateNo, ModelName = r.ModelName, CusName = r.CusName, CustomerRequest = r.CustomerRequest,
        AmountDiscountOther = r.AmountDiscountOther, AmountFromMC = r.AmountFromMC, AmountEndInv = r.AmountEndInv, InsuranceMienThuong = r.InsuranceMienThuong, InsuranceCheTai = r.InsuranceCheTai,
        InsuranceDeductible = r.InsuranceDeductible, EInvoiceCode = r.EInvoiceCode,
        Car = new Car { Plate = r.Car.Plate, Model = r.Car.Model },
        Customer = new Customer { Name = r.Customer.Name },
        Lines = r.Lines.OrderBy(l => l.Id).Select(l => new RepairLine
        {
            Id = l.Id, ROId = l.ROId, Type = l.Type, PartId = l.PartId, ROType = l.ROType, ExpenseType = l.ExpenseType, FlagAccessory = l.FlagAccessory,
            InsurancePrice = l.InsurancePrice, Quantity = l.Quantity, UnitPrice = l.UnitPrice, Factor = l.Factor, VAT = l.VAT, StdManHour = l.StdManHour, ActManHour = l.ActManHour,
            Status = l.Status, EngineerId = l.EngineerId, EngineerName = l.EngineerName
        }).ToList()
    };
}
