using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstCustomerTypeDto
{
    public int? CusTypeID { get; set; }
    public string? DealerCode { get; set; }
    public string? CusTypeName { get; set; }
    public decimal? CusFactor { get; set; }
    public string? CusPersonType { get; set; }
    public string? IsActive { get; set; }
}

public interface ISerMstCustomerTypeService
{
    Task<SerPagedData<object>> SearchHQAsync(int? cusTypeId, string? dealerCode, string? cusTypeName, string? isActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(int? cusTypeId, string? dealerCode, string? cusTypeName, string? isActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetForCustomerCarAsync(string? dealerCode);
    Task<SerApiResult<object>> CreateAsync(SerMstCustomerTypeDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerMstCustomerTypeDto? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(int? cusTypeId, string? dealerCode, string actor);
}

/// <summary>
/// Port 1:1 SerMSTCustomerTypeController.cs (6 actions) &amp; BizCarSv.Master.cs — Ser_MST_CustomerType (8 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMSTCustomerTypeController.cs
/// </summary>
public class SerMstCustomerTypeService(AppDbContext db) : ISerMstCustomerTypeService
{
    private static object Project(SerMstCustomerType x) => new
    {
        CusTypeID = x.Id,
        x.Id,
        x.DealerCode,
        x.CusTypeName,
        x.CusFactor,
        x.IsActive,
        x.CusPersonType,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private IQueryable<SerMstCustomerType> BuildQuery(int? cusTypeId, string? dealerCode, string? cusTypeName, string? isActive)
    {
        var q = db.SerMstCustomerTypes.AsNoTracking().AsQueryable();
        if (cusTypeId is > 0) q = q.Where(x => x.Id == cusTypeId.Value);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(cusTypeName))
        {
            var pat = $"%{cusTypeName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.CusTypeName, pat));
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var ia = isActive.Trim();
            q = q.Where(x => x.IsActive == ia);
        }
        return q;
    }

    private static async Task<SerPagedData<object>> PageAsync(IQueryable<SerMstCustomerType> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public Task<SerPagedData<object>> SearchHQAsync(int? cusTypeId, string? dealerCode, string? cusTypeName, string? isActive, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(cusTypeId, dealerCode, cusTypeName, isActive), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(int? cusTypeId, string? dealerCode, string? cusTypeName, string? isActive, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(cusTypeId, dealerCode, cusTypeName, isActive), pageIndex, pageSize);

    public async Task<SerApiResult<object>> GetForCustomerCarAsync(string? dealerCode)
    {
        var q = db.SerMstCustomerTypes.AsNoTracking().Where(x => x.IsActive == "1" && x.CusPersonType == "2");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var rows = await q.OrderBy(x => x.Id).AsNoTracking().ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_MST_CustomerType = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> CreateAsync(SerMstCustomerTypeDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.DealerCode))
            return new(false, 400, "ErrCarSv.Ser_MST_CustomerType_Create_InvalidDealerCode", "Mã đại lý (DealerCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.CusTypeName))
            return new(false, 400, "ErrCarSv.Ser_MST_CustomerType_Create_InvalidCusTypeName", "Tên loại khách hàng (CusTypeName) không được trống.", null);
        var personType = rq.CusPersonType?.Trim();
        if (personType != "1" && personType != "2")
            return new(false, 400, "ErrCarSv.Ser_MST_CustomerType_Create_InvalidCusPersonType", "Đối tượng khách hàng (CusPersonType) chỉ nhận '1' (Cá nhân) hoặc '2' (Tổ chức).", null);
        if (rq.CusFactor == null || rq.CusFactor <= 0)
            return new(false, 400, "ErrCarSv.Ser_MST_CustomerType_Create_InvalidCusFactor", "Hệ số giá (CusFactor) phải > 0.", null);

        var dc = rq.DealerCode.Trim();
        var name = rq.CusTypeName.Trim();
        if (await db.SerMstCustomerTypes.AnyAsync(x => x.DealerCode == dc && x.CusTypeName == name))
            return new(false, 409, "ErrCarSv.Ser_CustomerType_Exist", $"Tên loại khách hàng '{name}' đã tồn tại ở đại lý {dc}.", null);

        var entity = new SerMstCustomerType
        {
            DealerCode = dc,
            CusTypeName = name,
            CusFactor = rq.CusFactor.Value,
            CusPersonType = rq.CusPersonType.Trim(),
            IsActive = string.IsNullOrWhiteSpace(rq.IsActive) ? "1" : rq.IsActive.Trim(),
            LogLUDateTime = DateTime.Now,
            LogLUBy = actor
        };
        db.SerMstCustomerTypes.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerMstCustomerTypeDto? rq, string actor)
    {
        if (rq == null || rq.CusTypeID == null || rq.CusTypeID <= 0)
            return new(false, 400, "ErrCarSv.Ser_MST_CustomerTypeID_NotFound", "CusTypeID không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.DealerCode))
            return new(false, 400, "ErrCarSv.Ser_MST_CustomerType_Update_InvalidDealerCode", "Mã đại lý (DealerCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.CusTypeName))
            return new(false, 400, "ErrCarSv.Ser_MST_CustomerType_Update_InvalidCusTypeName", "Tên loại khách hàng (CusTypeName) không được trống.", null);
        if (rq.CusFactor != null && rq.CusFactor <= 0)
            return new(false, 400, "ErrCarSv.Ser_MST_CustomerType_Update_InvalidCusFactor", "Hệ số giá (CusFactor) phải > 0.", null);
        if (rq.CusPersonType != null)
        {
            var pt = rq.CusPersonType.Trim();
            if (pt != "1" && pt != "2")
                return new(false, 400, "ErrCarSv.Ser_MST_CustomerType_Update_InvalidCusPersonType", "Đối tượng khách hàng (CusPersonType) chỉ nhận '1' hoặc '2'.", null);
        }

        var dc = rq.DealerCode.Trim();
        var entity = await db.SerMstCustomerTypes.FirstOrDefaultAsync(x => x.Id == rq.CusTypeID.Value && x.DealerCode == dc);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_MST_CustomerType_NotFound", $"Không tìm thấy loại khách hàng CusTypeID={rq.CusTypeID}.", null);

        var name = rq.CusTypeName.Trim();
        if (await db.SerMstCustomerTypes.AnyAsync(x => x.DealerCode == dc && x.CusTypeName == name && x.Id != entity.Id))
            return new(false, 409, "ErrCarSv.Ser_CustomerType_Exist", $"Tên loại khách hàng '{name}' đã tồn tại.", null);

        // Partial PUT anti-wipe
        entity.CusTypeName = name;
        if (rq.CusFactor != null) entity.CusFactor = rq.CusFactor.Value;
        if (!string.IsNullOrWhiteSpace(rq.CusPersonType)) entity.CusPersonType = rq.CusPersonType.Trim();
        if (!string.IsNullOrWhiteSpace(rq.IsActive)) entity.IsActive = rq.IsActive.Trim();
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(int? cusTypeId, string? dealerCode, string actor)
    {
        if (cusTypeId == null || cusTypeId <= 0)
            return new(false, 400, "ErrCarSv.Ser_MST_CustomerTypeID_NotFound", "CusTypeID không hợp lệ.", null);

        var q = db.SerMstCustomerTypes.Where(x => x.Id == cusTypeId.Value);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_MST_CustomerType_NotFound", $"Không tìm thấy CusTypeID={cusTypeId}.", null);

        var idStr = entity.Id.ToString();
        var inUse = await db.Customers.AnyAsync(c => c.DealerCode == entity.DealerCode && c.CusTypeID == idStr);
        if (inUse)
            return new(false, 400, "ErrCarSv.Ser_MST_CustomerType_Delete_CusExist", $"Loại khách hàng CusTypeID={cusTypeId} đang được sử dụng bởi khách hàng.", null);

        db.SerMstCustomerTypes.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { CusTypeID = entity.Id, entity.CusTypeName });
    }
}
