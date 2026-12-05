using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstCusServiceFactorItemDto
{
    public int CusTypeID { get; set; }
    public decimal Factor { get; set; }
}

public class SerMstCusServiceFactorUpdateRequest
{
    public int SerID { get; set; }
    public string? DealerCode { get; set; }
    public List<SerMstCusServiceFactorItemDto>? Lst_Ser_Mst_CusServiceFactor { get; set; }
}

public interface ISerMstCusServiceFactorService
{
    Task<SerApiResult<SerPagedData<object>>> SearchHQAsync(int? serId, string? dealerCode, int? cusTypeId, string? isActive, int pageIndex, int pageSize);
    Task<SerApiResult<SerPagedData<object>>> SearchDLAsync(int? serId, string? dealerCode, int? cusTypeId, string? isActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> UpdateAsync(SerMstCusServiceFactorUpdateRequest? rq, string actor);
}

/// <summary>
/// Port 1:1 SerMstCusServiceFactorController.cs (3 actions) &amp; BizCarSv.Master.cs — Ser_Mst_CusServiceFactor (8 cột vật lý + CusTypeName, Price).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMstCusServiceFactorController.cs
/// </summary>
public class SerMstCusServiceFactorService(AppDbContext db) : ISerMstCusServiceFactorService
{
    private async Task<SerApiResult<SerPagedData<object>>> SearchCoreAsync(
        int? serId, string? dealerCode, int? cusTypeId, string? isActive, int pageIndex, int pageSize)
    {
        if (string.IsNullOrWhiteSpace(dealerCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_CusServiceFactor_Get_WithoutDealerCode", "Mã đại lý (DealerCode) không được trống.", null);

        var dc = dealerCode.Trim();
        var svcQuery = db.SerMstServices.AsNoTracking()
            .Where(s => s.DealerCode == "HTC" || s.DealerCode == dc || s.DealerCode == null);
        if (serId is > 0) svcQuery = svcQuery.Where(s => s.Id == serId.Value);
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var norm = isActive.Trim().ToUpperInvariant() switch { "TRUE" => "1", "FALSE" => "0", var v => v };
            svcQuery = svcQuery.Where(s => s.IsActive == norm);
        }

        var ctQuery = db.SerMstCustomerTypes.AsNoTracking()
            .Where(ct => ct.DealerCode == dc && ct.IsActive == "1");
        if (cusTypeId is > 0) ctQuery = ctQuery.Where(ct => ct.Id == cusTypeId.Value);

        var services = await svcQuery.OrderBy(s => s.Id).ToListAsync();
        var cusTypes = await ctQuery.OrderBy(ct => ct.Id).ToListAsync();
        var overrides = await db.SerMstCusServiceFactors.AsNoTracking()
            .Where(f => f.DealerCode == dc)
            .ToDictionaryAsync(f => (f.SerID, f.CusTypeID));

        var all = new List<object>();
        foreach (var s in services)
        {
            foreach (var ct in cusTypes)
            {
                var ov = overrides.GetValueOrDefault((s.Id, ct.Id));
                var factor = ov?.Factor ?? (ct.CusFactor > 0 ? ct.CusFactor : 1m);
                var price = Math.Round(s.Price * factor, 2);
                all.Add(new
                {
                    DealerCode = dc,
                    SerID = s.Id,
                    s.SerCode,
                    s.SerName,
                    BasePrice = s.Price,
                    CusTypeID = ct.Id,
                    ct.CusTypeName,
                    Factor = factor,
                    Price = price,
                    LogLUDateTime = ov?.LogLUDateTime,
                    LogLUBy = ov?.LogLUBy
                });
            }
        }

        if (pageSize <= 0) pageSize = 20;
        if (pageIndex < 0) pageIndex = 0;
        var total = all.Count;
        var items = all.Skip(pageIndex * pageSize).Take(pageSize).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new(true, 200, "0", "OK", new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount));
    }

    public Task<SerApiResult<SerPagedData<object>>> SearchHQAsync(int? serId, string? dealerCode, int? cusTypeId, string? isActive, int pageIndex, int pageSize)
        => SearchCoreAsync(serId, dealerCode, cusTypeId, isActive, pageIndex, pageSize);

    public Task<SerApiResult<SerPagedData<object>>> SearchDLAsync(int? serId, string? dealerCode, int? cusTypeId, string? isActive, int pageIndex, int pageSize)
        => SearchCoreAsync(serId, dealerCode, cusTypeId, isActive, pageIndex, pageSize);

    public async Task<SerApiResult<object>> UpdateAsync(SerMstCusServiceFactorUpdateRequest? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Mst_CusServiceFactor_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (rq.SerID <= 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_CusServiceFactor_Update_WithoutService", "SerID không được trống.", null);
        if (rq.Lst_Ser_Mst_CusServiceFactor == null || rq.Lst_Ser_Mst_CusServiceFactor.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_CusServiceFactor_InvalidListInput", "Danh sách hệ số dịch vụ trống.", null);

        var dc = string.IsNullOrWhiteSpace(rq.DealerCode) ? "VNN054" : rq.DealerCode.Trim();
        using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var olds = await db.SerMstCusServiceFactors
                .Where(f => f.SerID == rq.SerID && f.DealerCode == dc)
                .ToListAsync();
            if (olds.Count > 0) db.SerMstCusServiceFactors.RemoveRange(olds);

            var now = DateTime.Now;
            var created = new List<object>();
            var seenCusTypes = new HashSet<int>();
            foreach (var item in rq.Lst_Ser_Mst_CusServiceFactor)
            {
                if (item.CusTypeID <= 0 || item.Factor <= 0)
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_Mst_CusServiceFactor_InvalidListInput", "CusTypeID hoặc Factor không hợp lệ (> 0).", null);
                }
                if (!seenCusTypes.Add(item.CusTypeID))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_Mst_CusServiceFactor_InvalidListInput", $"Trùng CusTypeID={item.CusTypeID} trong danh sách hệ số.", null);
                }
                var ownedCusType = await db.SerMstCustomerTypes.AsNoTracking()
                    .AnyAsync(ct => ct.Id == item.CusTypeID && ct.DealerCode == dc);
                if (!ownedCusType)
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_MST_CustomerTypeID_NotFound", $"CusTypeID={item.CusTypeID} không tồn tại hoặc không thuộc đại lý {dc}.", null);
                }
                var row = new SerMstCusServiceFactor
                {
                    DealerCode = dc,
                    SerID = rq.SerID,
                    CusTypeID = item.CusTypeID,
                    Factor = item.Factor,
                    CreatedDate = now,
                    CreatedBy = actor,
                    LogLUDateTime = now,
                    LogLUBy = actor
                };
                db.SerMstCusServiceFactors.Add(row);
                created.Add(new { row.DealerCode, row.SerID, row.CusTypeID, row.Factor, row.LogLUDateTime, row.LogLUBy });
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { SerID = rq.SerID, DealerCode = dc, Items = created });
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
