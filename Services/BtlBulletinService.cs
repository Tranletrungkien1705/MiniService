using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class BtlBulletinHeaderDto
{
    public int? BulletinID { get; set; }
    public string? BulletinNo { get; set; }
    public string? BulletinNoHMC { get; set; }
    public DateTime? DateExpired { get; set; }
    public string? FileNameAttachment { get; set; }
    public string? FileAttachmentBase64 { get; set; }
    public string? IsActive { get; set; }
    public string? Remark { get; set; }
}

public class BtlBulletinDtlDto
{
    public string? SerCode { get; set; }
    public string? SerName { get; set; }
    public string? PartCode { get; set; }
    public string? PartName { get; set; }
}

public class BtlBulletinVinDto
{
    public string? VinNo { get; set; }
    public string? DealerCode { get; set; }
    public string? Status { get; set; }
}

public class BtlBulletinRqDto
{
    public BtlBulletinHeaderDto? Btl_Bulletin { get; set; }
    public List<BtlBulletinDtlDto>? Lst_Btl_BulletinDtl { get; set; }
    public List<BtlBulletinVinDto>? Lst_Btl_Bulletin_VIN { get; set; }
}

public interface IBtlBulletinService
{
    Task<SerPagedData<object>> SearchHQAsync(string? bulletinNo, string? bulletinNoHMC, string? vinNo, string? serCode, string? partCode, string? isActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByBulletinIDHQAsync(int bulletinId);
    Task<SerApiResult<object>> CreateHQAsync(BtlBulletinRqDto? rq, string actor);
    Task<SerApiResult<object>> UpdateHQAsync(BtlBulletinRqDto? rq, string actor);
    Task<SerApiResult<object>> DeleteHQAsync(int bulletinId);
    Task<SerApiResult<object>> GetFileAttachmentAsync(int bulletinId, bool isHq);
    SerApiResult<object> ValidateImportVin(List<BtlBulletinVinDto>? vins);
    SerApiResult<object> ValidateImportService(List<BtlBulletinDtlDto>? dtls);
    Task<string> BuildExportCsvAsync(string? bulletinNo, string? bulletinNoHMC, string? isActive);
    string BuildVinTemplateCsv();
    string BuildServiceTemplateCsv();
}

/// <summary>
/// Port 1:1 BtlBulletinController.cs (12 actions) &amp; BizCarSv.Bulletin.cs — Btl_Bulletin + Btl_BulletinDtl + Btl_Bulletin_VIN.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\BtlBulletinController.cs
/// </summary>
public class BtlBulletinService(AppDbContext db) : IBtlBulletinService
{
    private static readonly Regex SafeBulletinNo = new(@"^[A-Za-z0-9._-]+$", RegexOptions.Compiled);
    private static readonly Regex SafeVin17 = new(@"^[A-Z0-9]{17}$", RegexOptions.Compiled);

    public async Task<SerPagedData<object>> SearchHQAsync(
        string? bulletinNo, string? bulletinNoHMC, string? vinNo, string? serCode, string? partCode, string? isActive,
        int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.BtlBulletins.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(bulletinNo)) { var bn = $"%{bulletinNo.Trim()}%"; q = q.Where(x => EF.Functions.Like(x.BulletinNo, bn)); }
        if (!string.IsNullOrWhiteSpace(bulletinNoHMC)) { var bnh = bulletinNoHMC.Trim(); q = q.Where(x => x.BulletinNoHMC == bnh); }
        if (!string.IsNullOrWhiteSpace(isActive)) { var ia = isActive.Trim(); q = q.Where(x => x.IsActive == ia); }
        if (!string.IsNullOrWhiteSpace(vinNo))
        {
            var vn = $"%{vinNo.Trim()}%";
            q = q.Where(x => x.VINs.Any(v => EF.Functions.Like(v.VinNo, vn)));
        }
        if (!string.IsNullOrWhiteSpace(serCode))
        {
            var sc = serCode.Trim();
            q = q.Where(x => x.Details.Any(d => d.SerCode == sc));
        }
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pc = partCode.Trim();
            q = q.Where(x => x.Details.Any(d => d.PartCode == pc));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id)
            .Include(x => x.Details)
            .Include(x => x.VINs)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var dataList = rows.Select(b => (object)new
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
            b.VinNo,
            detailCount = b.Details.Count,
            vinCount = b.VINs.Count,
            finishedVinCount = b.VINs.Count(v => v.Status == "F")
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(dataList, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByBulletinIDHQAsync(int bulletinId)
    {
        var b = await db.BtlBulletins.AsNoTracking()
            .Include(x => x.Details)
            .Include(x => x.VINs)
            .FirstOrDefaultAsync(x => x.Id == bulletinId);
        if (b == null)
            return new(false, 404, "ErrCarSv.Blt_Bulletin_NotFound", $"Không tìm thấy bản tin BulletinID={bulletinId}.", null);

        return new(true, 200, "0", "OK", new
        {
            Btl_Bulletin = new
            {
                bulletinID = b.Id, b.BulletinNo, b.BulletinNoHMC, b.CreateDate, b.DateExpired,
                b.FileNameAttachment, hasAttachment = !string.IsNullOrEmpty(b.FileAttachmentBase64),
                b.IsActive, b.Status, b.Remark, b.UserCreate, b.CreatedDate, b.CreatedBy,
                b.VinNo, b.SerCode, b.SerName, b.PartCode, b.PartName
            },
            Lst_Btl_BulletinDtl = b.Details.Select(d => new
            {
                d.Id, bulletinID = d.BulletinId, d.BulletinNo, d.BulletinNoHMC, d.DateExpired,
                d.SerCode, d.SerName, d.PartCode, d.PartName
            }).ToList(),
            Lst_Btl_Bulletin_VIN = b.VINs.Select(v => new
            {
                idDetail = v.Id, bulletinID = v.BulletinId, v.VinNo, v.DealerCode, v.Status
            }).ToList()
        });
    }

    private static SerApiResult<object>? ValidateBulletin(BtlBulletinRqDto? rq, bool isUpdate, bool hasExistingFile)
    {
        var p = isUpdate ? "BtlBulletin_UpdateHQ" : "BtlBulletin_CreateHQ";
        if (rq?.Btl_Bulletin == null)
            return new(false, 400, $"ErrCarSv.{p}_InvalidBulletinNoNullOrEmpty", "Dữ liệu bản tin không hợp lệ.", null);

        var h = rq.Btl_Bulletin;
        if (string.IsNullOrWhiteSpace(h.BulletinNo))
            return new(false, 400, $"ErrCarSv.{p}_InvalidBulletinNoNullOrEmpty", "Số bản tin (BulletinNo) không được trống.", null);
        if (!SafeBulletinNo.IsMatch(h.BulletinNo.Trim()))
            return new(false, 400, $"ErrCarSv.{p}_InvalidBulletinNoContainSpecialCharacter", "Số bản tin không được chứa ký tự đặc biệt.", null);
        if (!isUpdate && !h.DateExpired.HasValue)
            return new(false, 400, "ErrCarSv.BtlBulletin_CreateHQ_InvalidDateExpiredNullOrEmpty", "Ngày hết hạn bản tin (DateExpired) không được trống.", null);
        if (string.IsNullOrWhiteSpace(h.BulletinNoHMC))
            return new(false, 400, $"ErrCarSv.{p}_InvalidBulletinNoHMCNullOrEmpty", "Số bản tin HMC không được trống.", null);
        if (!hasExistingFile && string.IsNullOrWhiteSpace(h.FileNameAttachment) && string.IsNullOrWhiteSpace(h.FileAttachmentBase64))
            return new(false, 400, $"ErrCarSv.{p}_InvalidFile", "File đính kèm bản tin bắt buộc nhập.", null);

        if (rq.Lst_Btl_Bulletin_VIN == null || rq.Lst_Btl_Bulletin_VIN.Count == 0)
            return new(false, 400, $"ErrCarSv.{p}_InvalidTableVINNullOrEmpty", "Danh sách VIN áp dụng không được trống.", null);
        var vinSet = new HashSet<string>(StringComparer.Ordinal);
        foreach (var v in rq.Lst_Btl_Bulletin_VIN)
        {
            var vn = (v.VinNo ?? "").Trim().ToUpperInvariant();
            if (vn.Length != 17)
                return new(false, 400, $"ErrCarSv.{p}_InvalidLengthVinNo", $"Số VIN '{vn}' phải đúng 17 ký tự.", null);
            if (!SafeVin17.IsMatch(vn))
                return new(false, 400, $"ErrCarSv.{p}_InvalidFormatVinNo", $"Số VIN '{vn}' sai định dạng chữ/số.", null);
            if (!vinSet.Add(vn))
                return new(false, 400, $"ErrCarSv.{p}_InvalidDuplicateVinNo", $"Số VIN '{vn}' bị trùng lặp.", null);
        }

        if (rq.Lst_Btl_BulletinDtl == null || rq.Lst_Btl_BulletinDtl.Count == 0)
            return new(false, 400, $"ErrCarSv.{p}_InvalidTableDtlNullOrEmpty", "Danh sách công việc/phụ tùng bản tin không được trống.", null);
        var dtlSet = new HashSet<string>(StringComparer.Ordinal);
        foreach (var d in rq.Lst_Btl_BulletinDtl)
        {
            if (string.IsNullOrWhiteSpace(d.SerCode))
                return new(false, 400, $"ErrCarSv.{p}_InvalidSerCodeNullOrEmpty", "Mã công việc (SerCode) không được trống.", null);
            var key = $"{d.SerCode.Trim().ToUpperInvariant()}|{(d.PartCode ?? "").Trim().ToUpperInvariant()}";
            if (!dtlSet.Add(key))
                return new(false, 400, $"ErrCarSv.{p}_InvalidSerCodeAndPartCodeDuplicate", $"Cặp SerCode/PartCode '{key}' bị trùng lặp.", null);
        }

        return null;
    }

    public async Task<SerApiResult<object>> CreateHQAsync(BtlBulletinRqDto? rq, string actor)
    {
        var err = ValidateBulletin(rq, false, false);
        if (err != null) return err;

        var h = rq!.Btl_Bulletin!;
        var bNo = h.BulletinNo!.Trim().ToUpperInvariant();
        if (await db.BtlBulletins.AnyAsync(x => x.BulletinNo == bNo))
            return new(false, 400, "ErrCarSv.Blt_BulletinNo_Exist", $"Số bản tin '{bNo}' đã tồn tại.", null);

        var firstDtl = rq.Lst_Btl_BulletinDtl!.First();
        var firstVin = rq.Lst_Btl_Bulletin_VIN!.First();
        var now = DateTime.Now;

        var entity = new BtlBulletin
        {
            BulletinNo = bNo,
            BulletinNoHMC = h.BulletinNoHMC!.Trim(),
            CreateDate = now,
            CreatedDate = now,
            DateExpired = h.DateExpired!.Value,
            FileNameAttachment = string.IsNullOrWhiteSpace(h.FileNameAttachment) ? $"{bNo}.pdf" : h.FileNameAttachment.Trim(),
            FileAttachmentBase64 = string.IsNullOrWhiteSpace(h.FileAttachmentBase64)
                ? Convert.ToBase64String(Encoding.UTF8.GetBytes($"Bulletin {bNo}"))
                : h.FileAttachmentBase64,
            IsActive = string.IsNullOrWhiteSpace(h.IsActive) ? "1" : h.IsActive.Trim(),
            Status = "P",
            Remark = h.Remark,
            UserCreate = actor,
            CreatedBy = actor,
            SerCode = firstDtl.SerCode!.Trim(),
            SerName = firstDtl.SerName,
            PartCode = firstDtl.PartCode?.Trim(),
            PartName = firstDtl.PartName,
            VinNo = firstVin.VinNo!.Trim().ToUpperInvariant(),
            Details = rq.Lst_Btl_BulletinDtl.Select(d => new BtlBulletinDtl
            {
                BulletinNo = bNo,
                BulletinNoHMC = h.BulletinNoHMC.Trim(),
                DateExpired = h.DateExpired.Value,
                SerCode = d.SerCode!.Trim(),
                SerName = d.SerName,
                PartCode = d.PartCode?.Trim() ?? "",
                PartName = d.PartName
            }).ToList(),
            VINs = rq.Lst_Btl_Bulletin_VIN.Select(v => new BtlBulletinVIN
            {
                VinNo = v.VinNo!.Trim().ToUpperInvariant(),
                DealerCode = v.DealerCode?.Trim(),
                Status = string.IsNullOrWhiteSpace(v.Status) ? "P" : v.Status.Trim()
            }).ToList()
        };

        db.BtlBulletins.Add(entity);
        await db.SaveChangesAsync();
        return await GetByBulletinIDHQAsync(entity.Id);
    }

    public async Task<SerApiResult<object>> UpdateHQAsync(BtlBulletinRqDto? rq, string actor)
    {
        if (rq?.Btl_Bulletin == null || !rq.Btl_Bulletin.BulletinID.HasValue || rq.Btl_Bulletin.BulletinID.Value <= 0)
            return new(false, 400, "ErrCarSv.BtlBulletin_UpdateHQ_InvalidBulletinNoNullOrEmpty", "BulletinID không được trống.", null);

        var entity = await db.BtlBulletins
            .Include(x => x.Details)
            .Include(x => x.VINs)
            .FirstOrDefaultAsync(x => x.Id == rq.Btl_Bulletin.BulletinID.Value);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Blt_Bulletin_NotFound", $"Không tìm thấy bản tin BulletinID={rq.Btl_Bulletin.BulletinID.Value}.", null);

        var h = rq.Btl_Bulletin;
        // Partial PUT anti-wipe: giữ lại Details/VINs/File cũ nếu omit
        var merged = new BtlBulletinRqDto
        {
            Btl_Bulletin = new BtlBulletinHeaderDto
            {
                BulletinID = entity.Id,
                BulletinNo = h.BulletinNo ?? entity.BulletinNo,
                BulletinNoHMC = h.BulletinNoHMC ?? entity.BulletinNoHMC,
                DateExpired = h.DateExpired ?? entity.DateExpired,
                FileNameAttachment = h.FileNameAttachment ?? entity.FileNameAttachment,
                FileAttachmentBase64 = h.FileAttachmentBase64 ?? entity.FileAttachmentBase64,
                IsActive = h.IsActive ?? entity.IsActive,
                Remark = h.Remark ?? entity.Remark
            },
            Lst_Btl_BulletinDtl = rq.Lst_Btl_BulletinDtl ?? entity.Details.Select(d => new BtlBulletinDtlDto
            {
                SerCode = d.SerCode, SerName = d.SerName, PartCode = d.PartCode, PartName = d.PartName
            }).ToList(),
            Lst_Btl_Bulletin_VIN = rq.Lst_Btl_Bulletin_VIN ?? entity.VINs.Select(v => new BtlBulletinVinDto
            {
                VinNo = v.VinNo, DealerCode = v.DealerCode, Status = v.Status
            }).ToList()
        };

        var err = ValidateBulletin(merged, true, !string.IsNullOrEmpty(entity.FileAttachmentBase64));
        if (err != null) return err;

        var newNo = merged.Btl_Bulletin.BulletinNo!.Trim().ToUpperInvariant();
        if (await db.BtlBulletins.AnyAsync(x => x.BulletinNo == newNo && x.Id != entity.Id))
            return new(false, 400, "ErrCarSv.Blt_BulletinNo_Exist", $"Số bản tin '{newNo}' đã tồn tại.", null);

        // Chặn xóa VIN đã thực hiện ("F")
        if (rq.Lst_Btl_Bulletin_VIN != null)
        {
            var incomingVins = rq.Lst_Btl_Bulletin_VIN.Select(v => v.VinNo!.Trim().ToUpperInvariant()).ToHashSet(StringComparer.Ordinal);
            if (entity.VINs.Any(v => v.Status == "F" && !incomingVins.Contains(v.VinNo)))
                return new(false, 400, "ErrCarSv.Blt_Bulletin_NotDelete", "Không thể xóa VIN đã thực hiện bản tin (Status = F).", null);
        }

        entity.BulletinNo = newNo;
        entity.BulletinNoHMC = merged.Btl_Bulletin.BulletinNoHMC!.Trim();
        entity.DateExpired = merged.Btl_Bulletin.DateExpired!.Value;
        if (h.FileNameAttachment != null) entity.FileNameAttachment = h.FileNameAttachment.Trim();
        if (h.FileAttachmentBase64 != null) entity.FileAttachmentBase64 = h.FileAttachmentBase64;
        if (h.IsActive != null) entity.IsActive = h.IsActive.Trim();
        if (h.Remark != null) entity.Remark = h.Remark;

        if (rq.Lst_Btl_BulletinDtl != null)
        {
            db.BtlBulletinDtls.RemoveRange(entity.Details);
            foreach (var d in rq.Lst_Btl_BulletinDtl)
            {
                entity.Details.Add(new BtlBulletinDtl
                {
                    BulletinId = entity.Id,
                    BulletinNo = entity.BulletinNo,
                    BulletinNoHMC = entity.BulletinNoHMC,
                    DateExpired = entity.DateExpired,
                    SerCode = d.SerCode!.Trim(),
                    SerName = d.SerName,
                    PartCode = d.PartCode?.Trim() ?? "",
                    PartName = d.PartName
                });
            }
            var firstDtl = rq.Lst_Btl_BulletinDtl.First();
            entity.SerCode = firstDtl.SerCode!.Trim();
            entity.SerName = firstDtl.SerName;
            entity.PartCode = firstDtl.PartCode?.Trim();
            entity.PartName = firstDtl.PartName;
        }

        if (rq.Lst_Btl_Bulletin_VIN != null)
        {
            var oldStatusByVin = entity.VINs.ToDictionary(v => v.VinNo, v => v.Status);
            db.BtlBulletinVINs.RemoveRange(entity.VINs);
            foreach (var v in rq.Lst_Btl_Bulletin_VIN)
            {
                var vn = v.VinNo!.Trim().ToUpperInvariant();
                entity.VINs.Add(new BtlBulletinVIN
                {
                    BulletinId = entity.Id,
                    VinNo = vn,
                    DealerCode = v.DealerCode?.Trim(),
                    Status = oldStatusByVin.TryGetValue(vn, out var st) ? st : (string.IsNullOrWhiteSpace(v.Status) ? "P" : v.Status.Trim())
                });
            }
            entity.VinNo = rq.Lst_Btl_Bulletin_VIN.First().VinNo!.Trim().ToUpperInvariant();
        }

        await db.SaveChangesAsync();
        return await GetByBulletinIDHQAsync(entity.Id);
    }

    public async Task<SerApiResult<object>> DeleteHQAsync(int bulletinId)
    {
        if (bulletinId <= 0)
            return new(false, 400, "ErrCarSv.BtlBulletin_DeleteHQ_BulletinIDEmpty", "BulletinID không được trống.", null);

        var entity = await db.BtlBulletins
            .Include(x => x.Details)
            .Include(x => x.VINs)
            .FirstOrDefaultAsync(x => x.Id == bulletinId);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Blt_Bulletin_NotFound", $"Không tìm thấy bản tin BulletinID={bulletinId}.", null);

        if (entity.VINs.Any(v => v.Status == "F"))
            return new(false, 400, "ErrCarSv.Blt_Bulletin_NotDelete", "Bản tin đã có xe thực hiện (Status = F), không thể xóa.", null);

        db.BtlBulletinDtls.RemoveRange(entity.Details);
        db.BtlBulletinVINs.RemoveRange(entity.VINs);
        db.BtlBulletins.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", $"Đã xóa bản tin {entity.BulletinNo}.", new { bulletinID = bulletinId, entity.BulletinNo });
    }

    public async Task<SerApiResult<object>> GetFileAttachmentAsync(int bulletinId, bool isHq)
    {
        if (bulletinId <= 0)
            return new(false, isHq ? 404 : 400, isHq ? "ErrCarSv.BtlBulletin_GetFileAttachmentHQ_BulletinIDNotFound" : "ErrCarSv.BtlBulletin_GetFileAttachmentDL_BulletinIDEmpty",
                isHq ? $"Không tìm thấy file đính kèm bản tin BulletinID={bulletinId}." : "BulletinID không được trống.", null);

        var b = await db.BtlBulletins.AsNoTracking().FirstOrDefaultAsync(x => x.Id == bulletinId);
        if (b == null)
            return new(false, 404, isHq ? "ErrCarSv.BtlBulletin_GetFileAttachmentHQ_BulletinIDNotFound" : "ErrCarSv.BtlBulletin_GetFileAttachmentDL_BulletinIDNotFound",
                $"Không tìm thấy file đính kèm bản tin BulletinID={bulletinId}.", null);

        return new(true, 200, "0", "OK", new
        {
            bulletinID = b.Id, b.BulletinNo, b.FileNameAttachment, b.FileAttachmentBase64
        });
    }

    public SerApiResult<object> ValidateImportVin(List<BtlBulletinVinDto>? vins)
    {
        if (vins == null || vins.Count == 0)
            return new(false, 400, "ErrCarSv.BtlBulletin_ImportExVINHQ_InvalidExcelFileEmpty", "Danh sách VIN import rỗng.", null);
        var result = new List<BtlBulletinVinDto>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var v in vins)
        {
            var vn = (v.VinNo ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(vn))
                return new(false, 400, "ErrCarSv.BtlBulletin_ImportExVINHQ_InvalidVinNoNullOrEmpty", "Số VIN không được trống.", null);
            if (vn.Length != 17)
                return new(false, 400, "ErrCarSv.BtlBulletin_CreateHQ_InvalidLengthVinNo", $"VIN '{vn}' phải đúng 17 ký tự.", null);
            if (!SafeVin17.IsMatch(vn))
                return new(false, 400, "ErrCarSv.BtlBulletin_CreateHQ_InvalidFormatVinNo", $"VIN '{vn}' sai định dạng.", null);
            if (!seen.Add(vn))
                return new(false, 400, "ErrCarSv.BtlBulletin_ImportExVINHQ_InvalidVinNoDuplicate", $"VIN '{vn}' bị trùng lặp.", null);
            result.Add(new BtlBulletinVinDto { VinNo = vn, DealerCode = v.DealerCode, Status = "P" });
        }
        return new(true, 200, "0", $"Hợp lệ {result.Count} VIN.", result);
    }

    public SerApiResult<object> ValidateImportService(List<BtlBulletinDtlDto>? dtls)
    {
        if (dtls == null || dtls.Count == 0)
            return new(false, 400, "ErrCarSv.BtlBulletin_ImportExServiceHQ_InvalidExcelFileEmpty", "Danh sách công việc import rỗng.", null);
        var result = new List<BtlBulletinDtlDto>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var d in dtls)
        {
            if (string.IsNullOrWhiteSpace(d.SerCode))
                return new(false, 400, "ErrCarSv.BtlBulletin_ImportExServiceHQ_InvalidSerCodeNullOrEmpty", "SerCode không được trống.", null);
            var key = $"{d.SerCode.Trim().ToUpperInvariant()}|{(d.PartCode ?? "").Trim().ToUpperInvariant()}";
            if (!seen.Add(key)) continue;
            result.Add(new BtlBulletinDtlDto
            {
                SerCode = d.SerCode.Trim(), SerName = d.SerName, PartCode = d.PartCode?.Trim(), PartName = d.PartName
            });
        }
        return new(true, 200, "0", $"Hợp lệ {result.Count} dòng công việc/phụ tùng.", result);
    }

    public async Task<string> BuildExportCsvAsync(string? bulletinNo, string? bulletinNoHMC, string? isActive)
    {
        var q = db.BtlBulletins.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(bulletinNo)) { var bn = $"%{bulletinNo.Trim()}%"; q = q.Where(x => EF.Functions.Like(x.BulletinNo, bn)); }
        if (!string.IsNullOrWhiteSpace(bulletinNoHMC)) { var bnh = bulletinNoHMC.Trim(); q = q.Where(x => x.BulletinNoHMC == bnh); }
        if (!string.IsNullOrWhiteSpace(isActive)) { var ia = isActive.Trim(); q = q.Where(x => x.IsActive == ia); }

        var list = await q.OrderByDescending(x => x.Id).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("BulletinNo,BulletinNoHMC,CreateDate,FileNameAttachment,Remark,DateExpired,PartCode,PartName,SerCode,SerName");
        foreach (var b in list)
            sb.AppendLine($"{Csv(b.BulletinNo)},{Csv(b.BulletinNoHMC)},{b.CreateDate:yyyy-MM-dd},{Csv(b.FileNameAttachment)},{Csv(b.Remark)},{b.DateExpired:yyyy-MM-dd},{Csv(b.PartCode)},{Csv(b.PartName)},{Csv(b.SerCode)},{Csv(b.SerName)}");
        return sb.ToString();
    }

    public string BuildVinTemplateCsv() => "VinNo\nRLHXXAC0000000001\n";
    public string BuildServiceTemplateCsv() => "SerCode,SerName,PartCode,PartName\nSCBH01,Kiểm tra & thay thế phụ tùng bảo hành,PT002,Lọc dầu động cơ\n";
    private static string Csv(string? v) => $"\"{(v ?? "").Replace("\"", "\"\"")}\"";
}
