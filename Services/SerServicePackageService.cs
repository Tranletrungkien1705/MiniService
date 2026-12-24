using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerServicePackageServiceItemDto
{
    public int SerID { get; set; }
    public decimal? Factor { get; set; }
    public decimal? ActManHour { get; set; }
    public decimal? Price { get; set; }
    public decimal? VAT { get; set; }
    public string? ExpenseType { get; set; }
    public string? ROType { get; set; }
    public string? FlagWarranty { get; set; }
    public string? Note { get; set; }
}

public class SerServicePackagePartItemDto
{
    public int PartID { get; set; }
    public decimal? Factor { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? Price { get; set; }
    public decimal? VAT { get; set; }
    public string? ExpenseType { get; set; }
    public string? Note { get; set; }
}

public class SerServicePackageDto
{
    public int? ServicePackageID { get; set; }
    public string? DealerCode { get; set; }
    public string? ServicePackageNo { get; set; }
    public string? ServicePackageName { get; set; }
    public decimal? TakingTime { get; set; }
    public string? Description { get; set; }
    public string? Creator { get; set; }
    public string? IsPublicFlag { get; set; }
    public string? IsUserBasePrice { get; set; }
    public List<SerServicePackageServiceItemDto>? ServiceItems { get; set; }
    public List<SerServicePackagePartItemDto>? PartItems { get; set; }
}

public interface ISerServicePackageService
{
    Task<SerPagedData<object>> SearchHQAsync(string? servicePackageNo, string? servicePackageName, string? dealerCode, string? isPublicFlag, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(string? servicePackageNo, string? servicePackageName, string? dealerCode, string? isPublicFlag, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchCreateRODLAsync(string? servicePackageNo, string? servicePackageName, string? dealerCode, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByIdHQAsync(int servicePackageId, string? dealerCode);
    Task<SerApiResult<object>> GetByIdDLAsync(int servicePackageId, string? dealerCode, bool forCreateRo = false);
    Task<SerApiResult<object>> CreateAsync(SerServicePackageDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerServicePackageDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> DeleteAsync(int servicePackageId, string? scopedDealer, string actor);
}

/// <summary>
/// Port 1:1 SerServicePackageController.cs (9 actions) &amp; BizCarSv.Master.cs — Ser_ServicePackage + ServiceItems + PartItems.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerServicePackageController.cs
/// </summary>
public class SerServicePackageService(AppDbContext db) : ISerServicePackageService
{
    private static object ProjectHeader(SerServicePackage x) => new
    {
        ServicePackageID = x.Id,
        x.Id,
        x.DealerCode,
        x.ServicePackageNo,
        x.ServicePackageName,
        x.TakingTime,
        x.Description,
        x.Creator,
        x.IsPublicFlag,
        x.IsUserBasePrice,
        strUserBasePrice = x.IsUserBasePrice == "1" ? "Giá chung" : "Giá theo gói dịch vụ",
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private static object ProjectServiceItem(SerServicePackageServiceItem s) => new
    {
        ItemID = s.Id,
        s.Id,
        s.ServicePackageID,
        s.SerID,
        s.SerCode,
        s.SerName,
        s.Factor,
        s.ActManHour,
        s.Price,
        s.VAT,
        s.Amount,
        s.ExpenseType,
        s.ROType,
        s.FlagWarranty,
        s.Note,
        s.LogLUDateTime,
        s.LogLUBy
    };

    private static object ProjectPartItem(SerServicePackagePartItem p) => new
    {
        ItemID = p.Id,
        p.Id,
        p.ServicePackageID,
        p.PartID,
        p.PartCode,
        p.VieName,
        p.EngName,
        p.Unit,
        p.Factor,
        p.Quantity,
        Need = p.Quantity,
        p.Price,
        p.VAT,
        p.Amount,
        p.ExpenseType,
        p.FlagInTST,
        p.Note,
        p.LogLUDateTime,
        p.LogLUBy
    };

    private IQueryable<SerServicePackage> BuildQuery(string? no, string? name, string? dealerCode, bool dealerExact, string? isPublicFlag, bool includePublicInDl = false)
    {
        var q = db.SerServicePackages.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = (dealerExact && includePublicInDl)
                ? q.Where(x => x.DealerCode == dc || x.IsPublicFlag == "1")
                : q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(no))
        {
            var pat = SerDebitPaymentCore.LikePattern(no);
            q = q.Where(x => EF.Functions.Like(x.ServicePackageNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(name))
        {
            var pat = SerDebitPaymentCore.LikePattern(name);
            q = q.Where(x => EF.Functions.Like(x.ServicePackageName, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(isPublicFlag))
        {
            var pf = isPublicFlag.Trim();
            q = q.Where(x => x.IsPublicFlag == pf);
        }
        return q;
    }

    private static async Task<SerPagedData<object>> PageAsync(IQueryable<SerServicePackage> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(ProjectHeader).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public Task<SerPagedData<object>> SearchHQAsync(string? servicePackageNo, string? servicePackageName, string? dealerCode, string? isPublicFlag, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(servicePackageNo, servicePackageName, dealerCode, dealerExact: false, isPublicFlag), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(string? servicePackageNo, string? servicePackageName, string? dealerCode, string? isPublicFlag, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(servicePackageNo, servicePackageName, dealerCode, dealerExact: true, isPublicFlag, includePublicInDl: true), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchCreateRODLAsync(string? servicePackageNo, string? servicePackageName, string? dealerCode, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(servicePackageNo, servicePackageName, dealerCode, dealerExact: true, isPublicFlag: null, includePublicInDl: true), pageIndex, pageSize);

    public async Task<SerApiResult<object>> GetByIdHQAsync(int servicePackageId, string? dealerCode)
        => await GetByIdCoreAsync(servicePackageId, dealerCode, allowPublic: true, applyBasePrice: false);

    public async Task<SerApiResult<object>> GetByIdDLAsync(int servicePackageId, string? dealerCode, bool forCreateRo = false)
        => await GetByIdCoreAsync(servicePackageId, dealerCode, allowPublic: forCreateRo, applyBasePrice: forCreateRo);

    private async Task<SerApiResult<object>> GetByIdCoreAsync(int servicePackageId, string? dealerCode, bool allowPublic, bool applyBasePrice)
    {
        if (servicePackageId <= 0)
            return new(false, 400, "ErrCarSv.Ser_ServicePackageNo_NotFound", "ServicePackageID không hợp lệ.", null);

        var q = db.SerServicePackages.AsNoTracking()
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .Where(x => x.Id == servicePackageId);

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = allowPublic ? q.Where(x => x.DealerCode == dc || x.IsPublicFlag == "1") : q.Where(x => x.DealerCode == dc);
        }

        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_ServicePackageNo_NotFound", $"Không tìm thấy gói dịch vụ ID {servicePackageId}.", null);

        var svcItems = entity.ServiceItems.Select(ProjectServiceItem).ToList();
        var partItems = entity.PartItems.Select(ProjectPartItem).ToList();
        if (applyBasePrice && entity.IsUserBasePrice == "1")
        {
            var svcIds = entity.ServiceItems.Select(s => s.SerID).Distinct().ToList();
            var svcMap = await db.SerMstServices.AsNoTracking().Where(s => svcIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id);
            svcItems = entity.ServiceItems.Select(s =>
            {
                var basePrice = svcMap.TryGetValue(s.SerID, out var ms) ? ms.Price : s.Price;
                return (object)new
                {
                    ItemID = s.Id,
                    s.Id,
                    s.ServicePackageID,
                    s.SerID,
                    s.SerCode,
                    s.SerName,
                    s.Factor,
                    s.ActManHour,
                    Price = basePrice,
                    s.VAT,
                    Amount = s.Factor * basePrice,
                    s.ExpenseType,
                    s.ROType,
                    s.FlagWarranty,
                    s.Note
                };
            }).ToList();

            var partIds = entity.PartItems.Select(p => p.PartID).Distinct().ToList();
            var partMap = await db.Parts.AsNoTracking().Where(p => partIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
            partItems = entity.PartItems.Select(p =>
            {
                var basePrice = partMap.TryGetValue(p.PartID, out var mp) ? mp.Price : p.Price;
                return (object)new
                {
                    ItemID = p.Id,
                    p.Id,
                    p.ServicePackageID,
                    p.PartID,
                    p.PartCode,
                    p.VieName,
                    p.EngName,
                    p.Unit,
                    p.Factor,
                    p.Quantity,
                    Need = p.Quantity,
                    Price = basePrice,
                    p.VAT,
                    Amount = p.Factor * basePrice * p.Quantity,
                    p.ExpenseType,
                    p.FlagInTST,
                    p.Note
                };
            }).ToList();
        }

        return new(true, 200, "0", "OK", new
        {
            Header = ProjectHeader(entity),
            Lst_Ser_ServicePackageServiceItems = svcItems,
            Lst_Ser_ServicePackagePartItems = partItems
        });
    }

    private static readonly HashSet<string> ValidExpenseTypes = ["ROREPAIR", "ROLOCAL", "ROINSURANCE", "ROWARRANTY"];

    private async Task<(SerApiResult<object>? Err, List<SerServicePackageServiceItem> SvcItems, List<SerServicePackagePartItem> PartItems)> BuildChildItemsAsync(
        SerServicePackageDto rq, string actor, bool requireServices)
    {
        if (requireServices && (rq.ServiceItems == null || rq.ServiceItems.Count == 0))
            return (new(false, 400, "ErrCarSv.SerServicePackageCreate_ServiceTableNotBlank", "Gói dịch vụ phải có ít nhất 1 công việc dịch vụ.", null), [], []);

        var now = DateTime.Now;
        var svcList = new List<SerServicePackageServiceItem>();
        foreach (var s in rq.ServiceItems ?? [])
        {
            var svc = await db.SerMstServices.AsNoTracking().FirstOrDefaultAsync(x => x.Id == s.SerID);
            if (svc == null)
                return (new(false, 404, "ErrCarSv.SerServicePackageCreate_ServiceNotInList", $"Không tìm thấy dịch vụ SerID {s.SerID}.", null), [], []);
            var exp = string.IsNullOrWhiteSpace(s.ExpenseType) ? "ROREPAIR" : s.ExpenseType.Trim().ToUpperInvariant();
            if (!ValidExpenseTypes.Contains(exp))
                return (new(false, 400, "ErrCarSv.SerServicePackageCreate_Invalid_ExpenseType", $"ExpenseType '{exp}' không hợp lệ.", null), [], []);
            var roType = string.IsNullOrWhiteSpace(s.ROType) ? (svc.ROType ?? "SCC").Trim().ToUpperInvariant() : s.ROType.Trim().ToUpperInvariant();
            if (roType == "BDD" && exp is not ("ROREPAIR" or "ROLOCAL"))
                return (new(false, 400, "ErrCarSv.SerServicePackageCreate_Invalid_ROType", "Loại sửa chữa BDD chỉ áp dụng ExpenseType ROREPAIR hoặc ROLOCAL.", null), [], []);
            var factor = s.Factor ?? 1m;
            var price = s.Price ?? svc.Price;
            if (price < 0 || factor < 0 || (s.VAT ?? svc.VAT) is < 0 or > 100)
                return (new(false, 400, "ErrCarSv.SerServicePackageCreate_InvalidPrice", $"Đơn giá, hệ số của '{svc.SerName}' không được âm; VAT từ 0 đến 100.", null), [], []);
            svcList.Add(new SerServicePackageServiceItem
            {
                SerID = svc.Id,
                SerCode = svc.SerCode,
                SerName = svc.SerName,
                Factor = factor,
                ActManHour = s.ActManHour ?? svc.StdManHour,
                Price = price,
                VAT = s.VAT ?? svc.VAT,
                Amount = factor * price,
                ExpenseType = exp,
                ROType = roType,
                FlagWarranty = string.IsNullOrWhiteSpace(s.FlagWarranty) ? "0" : s.FlagWarranty.Trim(),
                Note = s.Note?.Trim(),
                LogLUDateTime = now,
                LogLUBy = actor
            });
        }

        var partList = new List<SerServicePackagePartItem>();
        foreach (var p in rq.PartItems ?? [])
        {
            var part = await db.Parts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == p.PartID);
            if (part == null)
                return (new(false, 404, "ErrCarSv.Ser_ServicePackagePartItems_ItemID_NotExist", $"Không tìm thấy phụ tùng PartID {p.PartID}.", null), [], []);
            var exp = string.IsNullOrWhiteSpace(p.ExpenseType) ? "ROREPAIR" : p.ExpenseType.Trim().ToUpperInvariant();
            if (!ValidExpenseTypes.Contains(exp))
                return (new(false, 400, "ErrCarSv.SerServicePackageCreate_Part_InvalidExpenseType", $"ExpenseType phụ tùng '{exp}' không hợp lệ.", null), [], []);
            var factor = p.Factor ?? 1m;
            var qty = p.Quantity ?? 1m;
            var price = p.Price ?? part.Price;
            if (price < 0 || factor < 0 || qty <= 0 || (p.VAT ?? part.VAT) is < 0 or > 100)
                return (new(false, 400, "ErrCarSv.SerServicePackageCreate_InvalidPrice", $"Đơn giá, hệ số của '{part.Name}' không được âm, số lượng phải lớn hơn 0; VAT từ 0 đến 100.", null), [], []);
            partList.Add(new SerServicePackagePartItem
            {
                PartID = part.Id,
                PartCode = part.Code,
                VieName = part.Name,
                EngName = part.EngName,
                Unit = part.Unit,
                Factor = factor,
                Quantity = qty,
                Price = price,
                VAT = p.VAT ?? part.VAT,
                Amount = factor * price * qty,
                ExpenseType = exp,
                FlagInTST = part.FlagInTST,
                Note = p.Note?.Trim(),
                LogLUDateTime = now,
                LogLUBy = actor
            });
        }

        return (null, svcList, partList);
    }

    public async Task<SerApiResult<object>> CreateAsync(SerServicePackageDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_ServicePackage_Create_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.ServicePackageNo))
            return new(false, 400, "ErrCarSv.Ser_ServicePackage_Create_InvalidServicePackageNo", "Mã gói dịch vụ không được trống.", null);
        if (rq.ServicePackageNo.Trim().Length > 50)
            return new(false, 400, "ErrCarSv.Ser_ServicePackage_Create_ServicePackageNo_IsMaxLength", "Mã gói dịch vụ vượt quá 50 ký tự.", null);
        if (string.IsNullOrWhiteSpace(rq.ServicePackageName))
            return new(false, 400, "ErrCarSv.Ser_ServicePackage_Create_InvalidServicePackageName", "Tên gói dịch vụ không được trống.", null);
        if (rq.ServicePackageName.Trim().Length > 200)
            return new(false, 400, "ErrCarSv.Ser_ServicePackage_Create_ServicePackageName_IsMaxLength", "Tên gói dịch vụ vượt quá 200 ký tự.", null);

        var dealer = !string.IsNullOrWhiteSpace(scopedDealer) ? scopedDealer.Trim().ToUpperInvariant() : rq.DealerCode?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(dealer))
            return new(false, 400, "ErrCarSv.Ser_ServicePackage_Create_InvalidDealerCode", "Mã đại lý không được trống.", null);

        var pkgNo = rq.ServicePackageNo.Trim().ToUpperInvariant();
        if (await db.SerServicePackages.AnyAsync(x => x.DealerCode == dealer && x.ServicePackageNo == pkgNo))
            return new(false, 409, "ErrCarSv.Ser_ServicePackageNo_Exist", $"Mã gói dịch vụ {pkgNo} đã tồn tại tại đại lý {dealer}.", null);

        var (err, svcList, partList) = await BuildChildItemsAsync(rq, actor, requireServices: true);
        if (err != null) return err;

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var now = DateTime.Now;
            var entity = new SerServicePackage
            {
                DealerCode = dealer,
                ServicePackageNo = pkgNo,
                ServicePackageName = rq.ServicePackageName.Trim(),
                TakingTime = rq.TakingTime ?? 0m,
                Description = rq.Description?.Trim(),
                Creator = rq.Creator?.Trim() ?? actor,
                IsPublicFlag = string.IsNullOrWhiteSpace(rq.IsPublicFlag) ? "0" : rq.IsPublicFlag.Trim(),
                IsUserBasePrice = string.IsNullOrWhiteSpace(rq.IsUserBasePrice) ? "0" : rq.IsUserBasePrice.Trim(),
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLUBy = actor,
                ServiceItems = svcList,
                PartItems = partList
            };
            db.SerServicePackages.Add(entity);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "Created", new
            {
                Header = ProjectHeader(entity),
                Lst_Ser_ServicePackageServiceItems = entity.ServiceItems.Select(ProjectServiceItem).ToList(),
                Lst_Ser_ServicePackagePartItems = entity.PartItems.Select(ProjectPartItem).ToList()
            });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerServicePackageDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || !rq.ServicePackageID.HasValue || rq.ServicePackageID.Value <= 0)
            return new(false, 400, "ErrCarSv.Ser_ServicePackageNo_NotFound", "ServicePackageID không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.ServicePackageNo))
            return new(false, 400, "ErrCarSv.Ser_ServicePackage_Update_InvalidServicePackageNo", "Mã gói dịch vụ không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.ServicePackageName))
            return new(false, 400, "ErrCarSv.Ser_ServicePackage_ServicePackageNameEmpty", "Tên gói dịch vụ không được trống.", null);

        var dealer = !string.IsNullOrWhiteSpace(scopedDealer) ? scopedDealer.Trim().ToUpperInvariant() : rq.DealerCode?.Trim().ToUpperInvariant();
        var q = db.SerServicePackages
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .Where(x => x.Id == rq.ServicePackageID.Value);
        if (!string.IsNullOrWhiteSpace(dealer))
            q = q.Where(x => x.DealerCode == dealer);

        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_ServicePackageNo_NotFound", $"Không tìm thấy gói dịch vụ ID {rq.ServicePackageID.Value}.", null);

        var pkgNo = rq.ServicePackageNo.Trim().ToUpperInvariant();
        if (await db.SerServicePackages.AnyAsync(x => x.Id != entity.Id && x.DealerCode == entity.DealerCode && x.ServicePackageNo == pkgNo))
            return new(false, 409, "ErrCarSv.Ser_ServicePackageNo_Exist", $"Mã gói dịch vụ {pkgNo} đã tồn tại.", null);

        List<SerServicePackageServiceItem>? newSvcs = null;
        List<SerServicePackagePartItem>? newParts = null;
        if (rq.ServiceItems != null || rq.PartItems != null)
        {
            var (err, svcList, partList) = await BuildChildItemsAsync(rq, actor, requireServices: rq.ServiceItems != null);
            if (err != null) return err;
            newSvcs = svcList;
            newParts = partList;
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            entity.ServicePackageNo = pkgNo;
            entity.ServicePackageName = rq.ServicePackageName.Trim();
            if (rq.TakingTime.HasValue) entity.TakingTime = rq.TakingTime.Value;
            if (rq.Description != null) entity.Description = rq.Description.Trim();
            if (!string.IsNullOrWhiteSpace(rq.IsPublicFlag)) entity.IsPublicFlag = rq.IsPublicFlag.Trim();
            if (!string.IsNullOrWhiteSpace(rq.IsUserBasePrice)) entity.IsUserBasePrice = rq.IsUserBasePrice.Trim();

            if (rq.ServiceItems != null && newSvcs != null)
            {
                db.SerServicePackageServiceItems.RemoveRange(entity.ServiceItems);
                entity.ServiceItems.Clear();
                foreach (var s in newSvcs) entity.ServiceItems.Add(s);
            }
            if (rq.PartItems != null && newParts != null)
            {
                db.SerServicePackagePartItems.RemoveRange(entity.PartItems);
                entity.PartItems.Clear();
                foreach (var p in newParts) entity.PartItems.Add(p);
            }

            entity.LogLUDateTime = DateTime.Now;
            entity.LogLUBy = actor;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "Updated", new
            {
                Header = ProjectHeader(entity),
                Lst_Ser_ServicePackageServiceItems = entity.ServiceItems.Select(ProjectServiceItem).ToList(),
                Lst_Ser_ServicePackagePartItems = entity.PartItems.Select(ProjectPartItem).ToList()
            });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> DeleteAsync(int servicePackageId, string? scopedDealer, string actor)
    {
        if (servicePackageId <= 0)
            return new(false, 400, "ErrCarSv.Ser_ServicePackageNo_NotFound", "ServicePackageID không hợp lệ.", null);

        var q = db.SerServicePackages
            .Include(x => x.ServiceItems)
            .Include(x => x.PartItems)
            .Where(x => x.Id == servicePackageId);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var dc = scopedDealer.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_ServicePackageNo_NotFound", $"Không tìm thấy gói dịch vụ ID {servicePackageId}.", null);

        db.SerServicePackages.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Deleted", new { ServicePackageID = servicePackageId, DeletedBy = actor });
    }
}
