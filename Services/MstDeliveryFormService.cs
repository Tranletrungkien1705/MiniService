using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstDeliveryFormDto
{
    public string? DeliveryFormCode { get; set; }
    public string? DeliveryFormName { get; set; }
    public string? FlagActive { get; set; }
}

public interface IMstDeliveryFormService
{
    Task<SerPagedData<object>> SearchAsync(string? deliveryFormCode, string? deliveryFormName, string? flagActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetAllActiveAsync();
    Task<SerApiResult<object>> GetByCodeAsync(string? deliveryFormCode);
    Task<SerApiResult<object>> SaveAsync(MstDeliveryFormDto? rq, string actor);
}

/// <summary>
/// Port 1:1 Mst_DeliveryFormController.cs (2 actions: Search, GetAllActive) &amp; BizCarSv.Master.cs — Mst_DeliveryForm (5 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\Mst_DeliveryFormController.cs
/// </summary>
public class MstDeliveryFormService(AppDbContext db) : IMstDeliveryFormService
{
    private static object Project(MstDeliveryForm x) => new
    {
        x.Id,
        x.DeliveryFormCode,
        x.DeliveryFormName,
        x.FlagActive,
        x.LogLUDateTime,
        x.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchAsync(string? deliveryFormCode, string? deliveryFormName, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        // Mst_DeliveryFormController.cs L133-135: GenLikeCondition2Percent trên cả 3 trường
        var q = db.MstDeliveryForms.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(deliveryFormCode))
        {
            var pat = $"%{deliveryFormCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.DeliveryFormCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(deliveryFormName))
        {
            var pat = $"%{deliveryFormName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.DeliveryFormName, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var pat = $"%{flagActive.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.FlagActive, pat));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.DeliveryFormCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetAllActiveAsync()
    {
        var rows = await db.MstDeliveryForms.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.DeliveryFormCode)
            .ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Mst_DeliveryForm = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> GetByCodeAsync(string? deliveryFormCode)
    {
        if (string.IsNullOrWhiteSpace(deliveryFormCode))
            return new(false, 400, "ErrCarSv.Mst_DeliveryForm_Get", "Mã hình thức đặt hàng (DeliveryFormCode) không được trống.", null);

        var code = deliveryFormCode.Trim().ToUpperInvariant();
        var item = await db.MstDeliveryForms.AsNoTracking().FirstOrDefaultAsync(x => x.DeliveryFormCode == code);
        if (item == null)
            return new(false, 404, "ErrCarSv.Mst_DeliveryForm_CheckDB_DeliveryFormNotFound", $"Không tìm thấy hình thức đặt hàng '{code}'.", null);

        return new(true, 200, "0", "OK", Project(item));
    }

    public async Task<SerApiResult<object>> SaveAsync(MstDeliveryFormDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.DeliveryFormCode))
            return new(false, 400, "ErrCarSv.Mst_DeliveryForm_Get", "Mã hình thức đặt hàng (DeliveryFormCode) không được trống.", null);

        var code = rq.DeliveryFormCode.Trim().ToUpperInvariant();
        var now = DateTime.Now;
        var entity = await db.MstDeliveryForms.FirstOrDefaultAsync(x => x.DeliveryFormCode == code);
        if (entity == null)
        {
            if (string.IsNullOrWhiteSpace(rq.DeliveryFormName))
                return new(false, 400, "ErrCarSv.Mst_DeliveryForm_Get", "Tên hình thức đặt hàng (DeliveryFormName) không được trống.", null);

            entity = new MstDeliveryForm
            {
                DeliveryFormCode = code,
                DeliveryFormName = rq.DeliveryFormName.Trim(),
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                LogLUDateTime = now,
                LogLUBy = actor
            };
            db.MstDeliveryForms.Add(entity);
        }
        else
        {
            // Partial PUT anti-wipe: giữ nguyên trường cũ nếu không truyền
            if (!string.IsNullOrWhiteSpace(rq.DeliveryFormName)) entity.DeliveryFormName = rq.DeliveryFormName.Trim();
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
            entity.LogLUDateTime = now;
            entity.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }
}
