using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public interface IBtlBulletinDealerService
{
    Task<SerApiResult<SerPagedData<object>>> SearchDLAsync(string? dealerCode, string? vin, int pageIndex, int pageSize);
    Task<SerApiResult<SerPagedData<object>>> SearchWHDLAsync(string? dealerCode, string? vin, int pageIndex, int pageSize);
    Task<SerPagedData<object>> GetAllActiveByVINAsync(string? vin);
    Task<SerPagedData<object>> GetAllActiveByVINMapStatusPAsync(string? vin);
    Task<SerApiResult<object>> GetForROAsync(string? vin, string? roId, string? flagDataWH, string? dealerCode);
    Task<SerApiResult<object>> GetFileAttachmentDLAsync(int? bulletinId);
}

/// <summary>
/// Port 1:1 BtlBulletinDealerController.cs (6 actions) &amp; BizCarSv.Bulletin.cs.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\BtlBulletinDealerController.cs
/// </summary>
public class BtlBulletinDealerService(AppDbContext db) : IBtlBulletinDealerService
{
    public Task<SerApiResult<SerPagedData<object>>> SearchDLAsync(string? dealerCode, string? vin, int pageIndex, int pageSize)
        => SearchInternalAsync(vin, pageIndex, pageSize, "ErrCarSv.Btl_Bulletin_Dealer_SearchDL_InvalidBulletinNoNullOrEmpty");

    public Task<SerApiResult<SerPagedData<object>>> SearchWHDLAsync(string? dealerCode, string? vin, int pageIndex, int pageSize)
        => SearchInternalAsync(vin, pageIndex, pageSize, "ErrCarSv.Btl_Bulletin_Dealer_SearchWHDL_InvalidBulletinNoNullOrEmpty");

    private async Task<SerApiResult<SerPagedData<object>>> SearchInternalAsync(string? vin, int pageIndex, int pageSize, string emptyErrorCode)
    {
        if (string.IsNullOrWhiteSpace(vin))
            return new(false, 400, emptyErrorCode, "Số VIN bắt buộc nhập.", null);

        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var vn = vin.Trim().ToUpperInvariant();
        var today = DateTime.Now.Date;

        var q = db.BtlBulletins.AsNoTracking()
            .Where(b => b.IsActive == "1"
                && (!b.DateExpired.HasValue || b.DateExpired.Value >= today)
                && b.VINs.Any(v => v.VinNo == vn && v.Status == "P"));

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(b => b.Id)
            .Include(b => b.Details)
            .Include(b => b.VINs)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var items = rows.Select(b => (object)new
        {
            bulletinID = b.Id,
            b.BulletinNo,
            b.BulletinNoHMC,
            b.CreateDate,
            b.DateExpired,
            b.FileNameAttachment,
            hasAttachment = !string.IsNullOrEmpty(b.FileAttachmentBase64),
            b.IsActive,
            b.Status,
            b.Remark,
            b.UserCreate,
            b.CreatedDate,
            b.CreatedBy,
            b.SerCode,
            b.SerName,
            b.PartCode,
            b.PartName,
            vinNo = vn,
            vinStatus = b.VINs.FirstOrDefault(v => v.VinNo == vn)?.Status ?? "P",
            detailCount = b.Details.Count
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new(true, 200, "0", "OK", new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount));
    }

    public Task<SerPagedData<object>> GetAllActiveByVINAsync(string? vin)
        => GetActiveDtlsByVinAsync(vin, onlyPending: false);

    public Task<SerPagedData<object>> GetAllActiveByVINMapStatusPAsync(string? vin)
        => GetActiveDtlsByVinAsync(vin, onlyPending: true);

    private async Task<SerPagedData<object>> GetActiveDtlsByVinAsync(string? vin, bool onlyPending)
    {
        if (string.IsNullOrWhiteSpace(vin))
            return new SerPagedData<object>([], 0, 0, 0, 0);

        var vn = vin.Trim().ToUpperInvariant();
        var today = DateTime.Now.Date;

        var bulletins = await db.BtlBulletins.AsNoTracking()
            .Include(b => b.Details)
            .Include(b => b.VINs)
            .Where(b => b.IsActive == "1"
                && b.VINs.Any(v => v.VinNo == vn && (!onlyPending || v.Status == "P")))
            .OrderByDescending(b => b.Id)
            .AsNoTracking().ToListAsync();

        // Lọc bản tin còn hạn (DateExpired >= today) khớp logic DateExpiredCal - DatenowCal >= 0
        var activeDetails = bulletins
            .Where(b => b.DateExpired.HasValue && b.DateExpired.Value.Date >= today)
            .SelectMany(b => b.Details.Select(d => (object)new
            {
                d.Id,
                bulletinID = d.BulletinId,
                bulletinNo = d.BulletinNo ?? b.BulletinNo,
                bulletinNoHMC = d.BulletinNoHMC ?? b.BulletinNoHMC,
                dateExpired = d.DateExpired ?? b.DateExpired,
                d.SerCode,
                d.SerName,
                d.PartCode,
                d.PartName
            }))
            .ToList();

        return new SerPagedData<object>(activeDetails, 0, activeDetails.Count, activeDetails.Count, activeDetails.Count > 0 ? 1 : 0);
    }

    public async Task<SerApiResult<object>> GetForROAsync(string? vin, string? roId, string? flagDataWH, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(vin))
            return new(false, 400, "ErrCarSv.BtlBulletinDealerGetForRO_VINEmpty", "Số VIN không được trống.", null);

        var vn = vin.Trim().ToUpperInvariant();
        var refDate = DateTime.Now.Date;

        if (!string.IsNullOrWhiteSpace(roId))
        {
            RepairOrder? ro = null;
            if (int.TryParse(roId.Trim(), out var rid))
                ro = await db.ROs.AsNoTracking().FirstOrDefaultAsync(r => r.Id == rid);
            else
                ro = await db.ROs.AsNoTracking().FirstOrDefaultAsync(r => r.Code == roId.Trim());

            if (ro == null)
                return new(false, 404, "ErrCarSv.BtlBulletinDealerGetForRO_ROIDNotFound", $"Không tìm thấy RO '{roId}'.", null);

            var roCreate = ro.ROCreateDate ?? ro.CreatedAt;
            if (roCreate == default)
                return new(false, 400, "ErrCarSv.BtlBulletinDealerGetForRO_InvalidROCreate", "Ngày tạo RO không hợp lệ.", null);

            refDate = roCreate.Date;
            if (string.IsNullOrWhiteSpace(dealerCode)) dealerCode = ro.DealerCode;
        }

        // Lấy các bản tin đang Pending cho VIN và còn hạn tại refDate
        var candidates = await db.BtlBulletins.AsNoTracking()
            .Include(b => b.VINs)
            .Include(b => b.Details)
            .Where(b => b.IsActive == "1"
                && b.VINs.Any(v => v.VinNo == vn && v.Status == "P"))
            .OrderByDescending(b => b.Id)
            .AsNoTracking().ToListAsync();

        var validByDate = candidates
            .Where(b => !b.DateExpired.HasValue || b.DateExpired.Value.Date >= refDate)
            .ToList();

        // Loại các bản tin đã xuất hiện trong Báo cáo bảo hành (SENT/CONF/ACCE) của VIN
        var claimedReportIds = await db.SerROWarrantyReports.AsNoTracking()
            .Where(r => r.FrameNo == vn
                && (r.WarrantyStatus == "SENT" || r.WarrantyStatus == "CONF" || r.WarrantyStatus == "ACCE")
                && (string.IsNullOrWhiteSpace(dealerCode) || r.DealerCode == dealerCode))
            .Select(r => r.Id)
            .ToListAsync();

        var claimedBulletinIds = new HashSet<string>(StringComparer.Ordinal);
        if (claimedReportIds.Count > 0)
        {
            var svcBulletins = await db.SerROWarrantyReportServiceItems.AsNoTracking()
                .Where(s => claimedReportIds.Contains(s.ROWId) && s.BulletinID != null && s.BulletinID != "")
                .Select(s => s.BulletinID!)
                .ToListAsync();
            foreach (var bid in svcBulletins) claimedBulletinIds.Add(bid);
        }

        var result = validByDate
            .Where(b => !claimedBulletinIds.Contains(b.Id.ToString()))
            .Select(b => new
            {
                bulletinID = b.Id,
                b.BulletinNo,
                b.BulletinNoHMC,
                b.CreateDate,
                b.DateExpired,
                b.FileNameAttachment,
                b.IsActive,
                b.Status,
                b.Remark,
                b.UserCreate,
                b.CreatedDate,
                b.CreatedBy,
                b.SerCode,
                b.SerName,
                b.PartCode,
                b.PartName,
                vinNo = vn
            })
            .ToList();

        return new(true, 200, "0", "OK", new { Lst_Btl_Bulletin = result });
    }

    public async Task<SerApiResult<object>> GetFileAttachmentDLAsync(int? bulletinId)
    {
        if (!bulletinId.HasValue || bulletinId.Value <= 0)
            return new(false, 400, "ErrCarSv.BtlBulletin_GetFileAttachmentDL_BulletinIDEmpty", "BulletinID không được trống.", null);

        var b = await db.BtlBulletins.AsNoTracking().FirstOrDefaultAsync(x => x.Id == bulletinId.Value);
        if (b == null)
            return new(false, 404, "ErrCarSv.BtlBulletin_GetFileAttachmentDL_BulletinIDNotFound", $"Không tìm thấy bản tin BulletinID={bulletinId.Value}.", null);

        var stamp = (b.CreatedDate == default ? DateTime.Now : b.CreatedDate).ToString("yyyy-MM-dd");
        var fileTag = $"{DateTime.Now:yyyyMMddHHmmss}_{b.FileNameAttachment ?? "attachment.bin"}";
        return new(true, 200, "0", "OK", new
        {
            bulletinID = b.Id,
            b.BulletinNo,
            b.FileNameAttachment,
            b.FileAttachmentBase64,
            virtualPath = $"/TempFiles/{stamp}/{fileTag}"
        });
    }
}
