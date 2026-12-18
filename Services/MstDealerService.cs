using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstDealerDto
{
    public string? DealerCode { get; set; }
    public string? AreaCode { get; set; }
    public string? BUCode { get; set; }
    public string? BUPattern { get; set; }
    public string? DealerName { get; set; }
    public string? DealerStatus { get; set; }
    public string? DealerScale { get; set; }
    public string? CompanyName { get; set; }
    public string? CompanyAddress { get; set; }
    public string? ShowroomAddress { get; set; }
    public string? PhoneNo { get; set; }
    public string? FaxNo { get; set; }
    public string? GarageAddress { get; set; }
    public string? GaragePhoneNo { get; set; }
    public string? GarageFaxNo { get; set; }
    public string? DirectorName { get; set; }
    public string? DirectorPhoneNo { get; set; }
    public string? DirectorEmail { get; set; }
    public string? SalesManagerName { get; set; }
    public string? SalesManagerPhoneNo { get; set; }
    public string? SalesManagerEmail { get; set; }
    public string? GarageManagerName { get; set; }
    public string? GarageManagerPhoneNo { get; set; }
    public string? GarageManagerEmail { get; set; }
    public string? TaxCode { get; set; }
    public string? ContactName { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? FlagDealerHTC { get; set; }
    public string? ProvinceCode { get; set; }
    public string? FlagHQ { get; set; }
    public string? WarrantyStaffInCharge { get; set; }
}

public interface IMstDealerService
{
    Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? dealerName, string? flagActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> GetAllActiveAsync();
    Task<SerPagedData<object>> GetAllDealerOfHTCAsync();
    Task<SerPagedData<object>> GetForSerCampaignMarketingAsync();
    Task<SerPagedData<object>> GetAllWarrantyStaffInChargeHQAsync();
    Task<SerPagedData<object>> SearchFromSalesAsync();
    Task<SerApiResult<object>> GetByDealerCodeAsync(string? dealerCode);
    Task<SerApiResult<object>> SaveAsync(MstDealerDto? rq, string actor);
}

/// <summary>
/// Port 1:1 MstDealerController.cs (6 actions) &amp; BizCarSv.Master.cs — Mst_Dealer (34 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstDealerController.cs
/// </summary>
public class MstDealerService(AppDbContext db) : IMstDealerService
{
    private const string HtcDealerCode = "HTC";

    private static object Project(MstDealer d) => new
    {
        d.Id,
        d.DealerCode,
        d.AreaCode,
        d.BUCode,
        d.BUPattern,
        d.DealerName,
        d.DealerStatus,
        d.DealerScale,
        d.CompanyName,
        d.CompanyAddress,
        d.ShowroomAddress,
        d.PhoneNo,
        d.FaxNo,
        d.GarageAddress,
        d.GaragePhoneNo,
        d.GarageFaxNo,
        d.DirectorName,
        d.DirectorPhoneNo,
        d.DirectorEmail,
        d.SalesManagerName,
        d.SalesManagerPhoneNo,
        d.SalesManagerEmail,
        d.GarageManagerName,
        d.GarageManagerPhoneNo,
        d.GarageManagerEmail,
        d.TaxCode,
        d.ContactName,
        d.Remark,
        d.FlagActive,
        d.LogLUDateTime,
        d.LogLUBy,
        d.FlagDealerHTC,
        d.ProvinceCode,
        d.FlagHQ,
        d.WarrantyStaffInCharge
    };

    public async Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? dealerName, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.MstDealers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(dealerName))
        {
            var pat = $"%{dealerName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.DealerName, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.DealerCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var items = rows.Select(Project).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerPagedData<object>> GetAllActiveAsync()
    {
        var rows = await db.MstDealers.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.DealerCode)
            .ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerPagedData<object>> GetAllDealerOfHTCAsync()
    {
        // MstDealerController.cs L577: loại bỏ DealerCode == "HTC" hoặc FlagDealerHTC == "0"
        var rows = await db.MstDealers.AsNoTracking()
            .Where(x => x.DealerCode != HtcDealerCode && x.FlagDealerHTC != "0")
            .OrderBy(x => x.DealerCode)
            .ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerPagedData<object>> GetForSerCampaignMarketingAsync()
    {
        // MstDealerController.cs L765: FlagActive == "1", loại bỏ HTC, FL001, FlagDealerHTC == "0"
        var rows = await db.MstDealers.AsNoTracking()
            .Where(x => x.FlagActive == "1"
                        && x.DealerCode != HtcDealerCode
                        && x.DealerCode != "FL001"
                        && x.FlagDealerHTC != "0")
            .OrderBy(x => x.DealerCode)
            .AsNoTracking().ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerPagedData<object>> GetAllWarrantyStaffInChargeHQAsync()
    {
        // BizCarSv.Master.cs L723: distinct WarrantyStaffInCharge khác rỗng với FlagActive == "1"
        var staff = await db.MstDealers.AsNoTracking()
            .Where(x => x.FlagActive == "1" && x.WarrantyStaffInCharge != null && x.WarrantyStaffInCharge != "")
            .Select(x => x.WarrantyStaffInCharge!)
            .Distinct()
            .OrderBy(s => s)
            .ToListAsync();

        var items = staff.Select(s => (object)new { WarrantyStaffInCharge = s }).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerPagedData<object>> SearchFromSalesAsync()
    {
        var rows = await db.MstDealers.AsNoTracking()
            .OrderBy(x => x.DealerCode)
            .ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerApiResult<object>> GetByDealerCodeAsync(string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(dealerCode))
            return new(false, 400, "ErrHTC.Mst_Dealer_Get", "Mã đại lý (DealerCode) không được trống.", null);

        var dc = dealerCode.Trim();
        var item = await db.MstDealers.AsNoTracking().FirstOrDefaultAsync(x => x.DealerCode == dc);
        if (item == null)
            return new(false, 404, "ErrHTC.Mst_Dealer_Get", $"Không tìm thấy đại lý '{dc}'.", null);

        return new(true, 200, "0", "OK", Project(item));
    }

    public async Task<SerApiResult<object>> SaveAsync(MstDealerDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.DealerCode))
            return new(false, 400, "ErrHTC.Mst_Dealer_Get", "Mã đại lý (DealerCode) không được trống.", null);

        var dc = rq.DealerCode.Trim().ToUpperInvariant();
        var now = DateTime.Now;
        var entity = await db.MstDealers.FirstOrDefaultAsync(x => x.DealerCode == dc);
        if (entity == null)
        {
            if (string.IsNullOrWhiteSpace(rq.DealerName))
                return new(false, 400, "ErrHTC.Mst_Dealer_Get", "Tên đại lý (DealerName) không được trống.", null);

            entity = new MstDealer
            {
                DealerCode = dc,
                AreaCode = rq.AreaCode,
                BUCode = rq.BUCode ?? "HTC",
                BUPattern = rq.BUPattern,
                DealerName = rq.DealerName.Trim(),
                DealerStatus = rq.DealerStatus ?? "ACTIVE",
                DealerScale = rq.DealerScale,
                CompanyName = rq.CompanyName,
                CompanyAddress = rq.CompanyAddress,
                ShowroomAddress = rq.ShowroomAddress,
                PhoneNo = rq.PhoneNo,
                FaxNo = rq.FaxNo,
                GarageAddress = rq.GarageAddress,
                GaragePhoneNo = rq.GaragePhoneNo,
                GarageFaxNo = rq.GarageFaxNo,
                DirectorName = rq.DirectorName,
                DirectorPhoneNo = rq.DirectorPhoneNo,
                DirectorEmail = rq.DirectorEmail,
                SalesManagerName = rq.SalesManagerName,
                SalesManagerPhoneNo = rq.SalesManagerPhoneNo,
                SalesManagerEmail = rq.SalesManagerEmail,
                GarageManagerName = rq.GarageManagerName,
                GarageManagerPhoneNo = rq.GarageManagerPhoneNo,
                GarageManagerEmail = rq.GarageManagerEmail,
                TaxCode = rq.TaxCode,
                ContactName = rq.ContactName,
                Remark = rq.Remark,
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                FlagDealerHTC = string.IsNullOrWhiteSpace(rq.FlagDealerHTC) ? "1" : rq.FlagDealerHTC.Trim(),
                ProvinceCode = rq.ProvinceCode,
                FlagHQ = string.IsNullOrWhiteSpace(rq.FlagHQ) ? "0" : rq.FlagHQ.Trim(),
                WarrantyStaffInCharge = rq.WarrantyStaffInCharge,
                LogLUDateTime = now,
                LogLUBy = actor
            };
            db.MstDealers.Add(entity);
        }
        else
        {
            // Partial PUT anti-wipe: trường null giữ nguyên giá trị cũ
            if (rq.AreaCode != null) entity.AreaCode = rq.AreaCode;
            if (rq.BUCode != null) entity.BUCode = rq.BUCode;
            if (rq.BUPattern != null) entity.BUPattern = rq.BUPattern;
            if (!string.IsNullOrWhiteSpace(rq.DealerName)) entity.DealerName = rq.DealerName.Trim();
            if (rq.DealerStatus != null) entity.DealerStatus = rq.DealerStatus;
            if (rq.DealerScale != null) entity.DealerScale = rq.DealerScale;
            if (rq.CompanyName != null) entity.CompanyName = rq.CompanyName;
            if (rq.CompanyAddress != null) entity.CompanyAddress = rq.CompanyAddress;
            if (rq.ShowroomAddress != null) entity.ShowroomAddress = rq.ShowroomAddress;
            if (rq.PhoneNo != null) entity.PhoneNo = rq.PhoneNo;
            if (rq.FaxNo != null) entity.FaxNo = rq.FaxNo;
            if (rq.GarageAddress != null) entity.GarageAddress = rq.GarageAddress;
            if (rq.GaragePhoneNo != null) entity.GaragePhoneNo = rq.GaragePhoneNo;
            if (rq.GarageFaxNo != null) entity.GarageFaxNo = rq.GarageFaxNo;
            if (rq.DirectorName != null) entity.DirectorName = rq.DirectorName;
            if (rq.DirectorPhoneNo != null) entity.DirectorPhoneNo = rq.DirectorPhoneNo;
            if (rq.DirectorEmail != null) entity.DirectorEmail = rq.DirectorEmail;
            if (rq.SalesManagerName != null) entity.SalesManagerName = rq.SalesManagerName;
            if (rq.SalesManagerPhoneNo != null) entity.SalesManagerPhoneNo = rq.SalesManagerPhoneNo;
            if (rq.SalesManagerEmail != null) entity.SalesManagerEmail = rq.SalesManagerEmail;
            if (rq.GarageManagerName != null) entity.GarageManagerName = rq.GarageManagerName;
            if (rq.GarageManagerPhoneNo != null) entity.GarageManagerPhoneNo = rq.GarageManagerPhoneNo;
            if (rq.GarageManagerEmail != null) entity.GarageManagerEmail = rq.GarageManagerEmail;
            if (rq.TaxCode != null) entity.TaxCode = rq.TaxCode;
            if (rq.ContactName != null) entity.ContactName = rq.ContactName;
            if (rq.Remark != null) entity.Remark = rq.Remark;
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
            if (!string.IsNullOrWhiteSpace(rq.FlagDealerHTC)) entity.FlagDealerHTC = rq.FlagDealerHTC.Trim();
            if (rq.ProvinceCode != null) entity.ProvinceCode = rq.ProvinceCode;
            if (!string.IsNullOrWhiteSpace(rq.FlagHQ)) entity.FlagHQ = rq.FlagHQ.Trim();
            if (rq.WarrantyStaffInCharge != null) entity.WarrantyStaffInCharge = rq.WarrantyStaffInCharge;
            entity.LogLUDateTime = now;
            entity.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }
}
