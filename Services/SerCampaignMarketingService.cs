using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerCampaignMarketingDto
{
    public string? CamMarketingNo { get; set; }
    public string? CamMarketingName { get; set; }
    public string? CamMarketingDesc { get; set; }
    public DateTime? EffDateStart { get; set; }
    public DateTime? EffDateEnd { get; set; }
    public DateTime? WarrantyDateStart { get; set; }
    public DateTime? WarrantyDateEnd { get; set; }
    public string? ConditionPlateNo { get; set; }
    public string? ConditionVIN { get; set; }
    public string? ConditionDealer { get; set; }
}

public class SerCampaignMarketingPartDto
{
    public string? PartCode { get; set; }
    public decimal? PercentDiscount { get; set; }
}

public class SerCampaignMarketingFullVinDto
{
    public string? FullVIN { get; set; }
}

public class SerCampaignMarketingRqDto
{
    public SerCampaignMarketingDto? Ser_CampaignMarketing { get; set; }
    public List<SerCampaignMarketingPartDto>? Lst_Ser_CampaignMarketingPart { get; set; }
    public List<SerCampaignMarketingFullVinDto>? Lst_Ser_CampaignMarketingFullVIN { get; set; }
}

public interface ISerCampaignMarketingService
{
    Task<string> GetSeqAsync();
    Task<SerPagedData<object>> SearchAsync(
        string? camMarketingNo, string? camMarketingName, string? conditionDealer, string? status,
        DateTime? effFrom, DateTime? effTo, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByNoAsync(string camMarketingNo);
    Task<SerApiResult<object>> CreateHQAsync(SerCampaignMarketingRqDto? rq, string actor);
    Task<SerApiResult<object>> UpdateHQAsync(SerCampaignMarketingRqDto? rq, string actor);
    Task<SerApiResult<object>> ApproveHQAsync(string camMarketingNo, string actor);
    Task<SerApiResult<object>> StopHQAsync(string camMarketingNo, string actor);
    Task<SerApiResult<object>> DeleteHQAsync(string camMarketingNo);
    SerApiResult<object> ValidateImportVin(List<string>? vins);
    SerApiResult<object> ValidateImportPart(List<SerCampaignMarketingPartDto>? parts);
    string BuildVinTemplateCsv();
    string BuildPartTemplateCsv();
}

/// <summary>
/// Port 1:1 SerCampaignMarketingController.cs (17 actions) &amp; BizCarSv.CampaignMarketing.cs — Ser_CampaignMarketing + 5 bảng con.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerCampaignMarketingController.cs
/// </summary>
public class SerCampaignMarketingService(AppDbContext db) : ISerCampaignMarketingService
{
    private static SerApiResult<object> Fail(int status, string errCode, string msg)
        => new(false, status, errCode, msg, null);

    private static SerApiResult<object> Ok(object data, string? msg = null)
        => new(true, 200, "0", msg, data);

    public async Task<string> GetSeqAsync()
    {
        var day = DateTime.Now.ToString("yyMMdd", CultureInfo.InvariantCulture);
        var prefix = $"MK-{day}-";
        var existing = await db.SerCampaignMarketings.Where(x => x.CamMarketingNo.StartsWith(prefix)).Select(x => x.CamMarketingNo).ToListAsync();
        int maxIdx = 0;
        foreach (var no in existing)
        {
            if (no.Length >= prefix.Length + 3 && int.TryParse(no[^3..], out var idx) && idx > maxIdx)
                maxIdx = idx;
        }
        return $"{prefix}{(maxIdx + 1):D3}";
    }

    public async Task<SerPagedData<object>> SearchAsync(
        string? camMarketingNo, string? camMarketingName, string? conditionDealer, string? status,
        DateTime? effFrom, DateTime? effTo, int pageIndex, int pageSize)
    {
        if (pageIndex < 0) pageIndex = 0;
        if (pageSize <= 0) pageSize = 10;

        var q = db.SerCampaignMarketings.AsNoTracking()
            .Include(x => x.Parts).Include(x => x.FullVINs).Include(x => x.VINs).Include(x => x.Dealers).Include(x => x.PlateNos)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(camMarketingNo))
        {
            var no = camMarketingNo.Trim();
            q = q.Where(x => x.CamMarketingNo == no || EF.Functions.Like(x.CamMarketingNo, $"%{no}%"));
        }
        if (!string.IsNullOrWhiteSpace(camMarketingName))
        {
            var nm = camMarketingName.Trim();
            q = q.Where(x => EF.Functions.Like(x.CamMarketingName, $"%{nm}%"));
        }
        if (!string.IsNullOrWhiteSpace(conditionDealer))
        {
            var dlr = conditionDealer.Trim();
            q = q.Where(x => (x.ConditionDealer != null && EF.Functions.Like(x.ConditionDealer, $"%{dlr}%")) || x.Dealers.Any(d => d.DealerCode == dlr));
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            q = q.Where(x => x.CamMarketingStatus == st);
        }
        if (effFrom.HasValue) q = q.Where(x => x.EffDateStart == null || x.EffDateStart >= effFrom.Value.Date);
        if (effTo.HasValue) q = q.Where(x => x.EffDateEnd == null || x.EffDateEnd <= effTo.Value.Date.AddDays(1).AddSeconds(-1));

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items.Select(x => ProjectHeader(x, false)).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByNoAsync(string camMarketingNo)
    {
        var no = (camMarketingNo ?? "").Trim();
        var item = await db.SerCampaignMarketings.AsNoTracking()
            .Include(x => x.Parts).Include(x => x.FullVINs).Include(x => x.VINs).Include(x => x.Dealers).Include(x => x.PlateNos)
            .FirstOrDefaultAsync(x => x.CamMarketingNo == no);
        if (item == null)
            return Fail(404, "ErrCarSv.Ser_CampaignMarketing_Check_CamMarketingNoNotFound", $"Không tìm thấy chiến dịch '{no}'.");
        return Ok(new
        {
            ser_CampaignMarketing = ProjectHeader(item, true),
            lst_Ser_CampaignMarketingPart = item.Parts,
            lst_Ser_CampaignMarketingFullVIN = item.FullVINs,
            lst_Ser_CampaignMarketingVIN = item.VINs,
            lst_Ser_CampaignMarketingDealer = item.Dealers,
            lst_Ser_CampaignMarketingPlateNo = item.PlateNos
        });
    }

    public async Task<SerApiResult<object>> CreateHQAsync(SerCampaignMarketingRqDto? rq, string actor)
    {
        var dto = rq?.Ser_CampaignMarketing;
        if (dto == null) return Fail(400, "ErrCarSv.Ser_CampaignMarketing_Create", "Dữ liệu chiến dịch Marketing không hợp lệ.");

        var no = string.IsNullOrWhiteSpace(dto.CamMarketingNo) ? await GetSeqAsync() : dto.CamMarketingNo.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(no)) return Fail(400, "ErrCarSv.Ser_CampaignMarketing_Create_InvalidCamMarketingNo", "Mã chiến dịch trống.");
        if (string.IsNullOrWhiteSpace(dto.CamMarketingName)) return Fail(400, "ErrCarSv.Ser_CampaignMarketing_Create_InvalidCamMarketingName", "Tên chiến dịch trống.");
        if (await db.SerCampaignMarketings.AnyAsync(x => x.CamMarketingNo == no))
            return Fail(400, "ErrCarSv.Ser_CampaignMarketing_Check_CamMarketingIDExist", $"Mã chiến dịch '{no}' đã tồn tại.");

        if (dto.EffDateStart.HasValue && dto.EffDateEnd.HasValue && dto.EffDateEnd.Value.Date < dto.EffDateStart.Value.Date)
            return Fail(400, "ErrCarSv.Ser_CampaignMarketing_Create_EffDateEndAftereEffDateStart", "Ngày kết thúc hiệu lực phải >= ngày bắt đầu.");
        if (dto.WarrantyDateStart.HasValue && dto.WarrantyDateEnd.HasValue && dto.WarrantyDateEnd.Value.Date < dto.WarrantyDateStart.Value.Date)
            return Fail(400, "ErrCarSv.Ser_CampaignMarketing_Create_WarrantyDateEndAftereWarrantyDateStart", "Ngày kích hoạt BH đến phải >= ngày từ.");

        var partRes = ValidateAndBuildParts(rq?.Lst_Ser_CampaignMarketingPart, no, isCreate: true);
        if (!partRes.Ok) return Fail(400, partRes.ErrorCode!, partRes.Message!);

        var fullVins = BuildFullVins(rq?.Lst_Ser_CampaignMarketingFullVIN, no);
        var entity = new SerCampaignMarketing
        {
            CamMarketingNo = no,
            CreateDTime = DateTime.Now,
            CreateBy = actor,
            CamMarketingName = dto.CamMarketingName.Trim(),
            CamMarketingDesc = dto.CamMarketingDesc,
            EffDateStart = dto.EffDateStart,
            EffDateEnd = dto.EffDateEnd,
            WarrantyDateStart = dto.WarrantyDateStart,
            WarrantyDateEnd = dto.WarrantyDateEnd,
            ConditionPlateNo = dto.ConditionPlateNo,
            ConditionVIN = dto.ConditionVIN,
            ConditionDealer = dto.ConditionDealer,
            ConditionFullVIN = string.Join(",", fullVins.Select(v => v.FullVIN)),
            CamMarketingStatus = SerCamMarketingStatusCode.Pending,
            LogLUDateTime = DateTime.Now,
            LogLUBy = actor,
            Parts = partRes.Data!,
            FullVINs = fullVins,
            VINs = SplitCsv(dto.ConditionVIN).Select(v => new SerCampaignMarketingVIN { CamMarketingNo = no, VIN = v, CamMarketingVINStatus = SerCamMarketingStatusCode.Pending }).ToList(),
            Dealers = SplitCsv(dto.ConditionDealer).Select(d => new SerCampaignMarketingDealer { CamMarketingNo = no, DealerCode = d, CamMarketingDealerStatus = SerCamMarketingStatusCode.Pending }).ToList(),
            PlateNos = SplitCsv(dto.ConditionPlateNo).Select(p => new SerCampaignMarketingPlateNo { CamMarketingNo = no, StartPlateNo = p, CamMarketingPlateNoStatus = SerCamMarketingStatusCode.Pending }).ToList()
        };

        db.SerCampaignMarketings.Add(entity);
        await db.SaveChangesAsync();
        return Ok(ProjectHeader(entity, true), "Tạo chiến dịch Marketing thành công.");
    }

    public async Task<SerApiResult<object>> UpdateHQAsync(SerCampaignMarketingRqDto? rq, string actor)
    {
        var dto = rq?.Ser_CampaignMarketing;
        if (dto == null || string.IsNullOrWhiteSpace(dto.CamMarketingNo))
            return Fail(400, "ErrCarSv.Ser_CampaignMarketing_Update_InvalidCamMarketingNo", "Thiếu CamMarketingNo.");

        var no = dto.CamMarketingNo.Trim();
        var entity = await db.SerCampaignMarketings
            .Include(x => x.Parts).Include(x => x.FullVINs).Include(x => x.VINs).Include(x => x.Dealers).Include(x => x.PlateNos)
            .FirstOrDefaultAsync(x => x.CamMarketingNo == no);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_CampaignMarketing_Check_CamMarketingNoNotFound", "Không tìm thấy chiến dịch.");
        if (entity.CamMarketingStatus != SerCamMarketingStatusCode.Pending)
            return Fail(400, "ErrCarSv.Ser_CampaignMarketing_Check_CamMarketingSatusNotMatched", "Chỉ được sửa chiến dịch ở trạng thái Mới tạo (P).");

        if (!string.IsNullOrWhiteSpace(dto.CamMarketingName)) entity.CamMarketingName = dto.CamMarketingName.Trim();
        if (dto.CamMarketingDesc != null) entity.CamMarketingDesc = dto.CamMarketingDesc;
        if (dto.EffDateStart.HasValue) entity.EffDateStart = dto.EffDateStart;
        if (dto.EffDateEnd.HasValue) entity.EffDateEnd = dto.EffDateEnd;
        if (dto.WarrantyDateStart.HasValue) entity.WarrantyDateStart = dto.WarrantyDateStart;
        if (dto.WarrantyDateEnd.HasValue) entity.WarrantyDateEnd = dto.WarrantyDateEnd;

        if (entity.EffDateStart.HasValue && entity.EffDateEnd.HasValue && entity.EffDateEnd.Value.Date < entity.EffDateStart.Value.Date)
            return Fail(400, "ErrCarSv.Ser_CampaignMarketing_Update_EffDateEndAftereEffDateStart", "Ngày kết thúc hiệu lực phải >= ngày bắt đầu.");
        if (entity.WarrantyDateStart.HasValue && entity.WarrantyDateEnd.HasValue && entity.WarrantyDateEnd.Value.Date < entity.WarrantyDateStart.Value.Date)
            return Fail(400, "ErrCarSv.Ser_CampaignMarketing_Update_WarrantyDateEndAftereWarrantyDateStart", "Ngày kích hoạt BH đến phải >= ngày từ.");

        if (dto.ConditionVIN != null)
        {
            entity.ConditionVIN = dto.ConditionVIN;
            db.SerCampaignMarketingVINs.RemoveRange(entity.VINs);
            entity.VINs = SplitCsv(dto.ConditionVIN).Select(v => new SerCampaignMarketingVIN { CamMarketingNo = no, VIN = v, CamMarketingVINStatus = SerCamMarketingStatusCode.Pending }).ToList();
        }
        if (dto.ConditionDealer != null)
        {
            entity.ConditionDealer = dto.ConditionDealer;
            db.SerCampaignMarketingDealers.RemoveRange(entity.Dealers);
            entity.Dealers = SplitCsv(dto.ConditionDealer).Select(d => new SerCampaignMarketingDealer { CamMarketingNo = no, DealerCode = d, CamMarketingDealerStatus = SerCamMarketingStatusCode.Pending }).ToList();
        }
        if (dto.ConditionPlateNo != null)
        {
            entity.ConditionPlateNo = dto.ConditionPlateNo;
            db.SerCampaignMarketingPlateNos.RemoveRange(entity.PlateNos);
            entity.PlateNos = SplitCsv(dto.ConditionPlateNo).Select(p => new SerCampaignMarketingPlateNo { CamMarketingNo = no, StartPlateNo = p, CamMarketingPlateNoStatus = SerCamMarketingStatusCode.Pending }).ToList();
        }
        if (rq?.Lst_Ser_CampaignMarketingFullVIN != null)
        {
            db.SerCampaignMarketingFullVINs.RemoveRange(entity.FullVINs);
            entity.FullVINs = BuildFullVins(rq.Lst_Ser_CampaignMarketingFullVIN, no);
            entity.ConditionFullVIN = string.Join(",", entity.FullVINs.Select(v => v.FullVIN));
        }
        if (rq?.Lst_Ser_CampaignMarketingPart != null)
        {
            var partRes = ValidateAndBuildParts(rq.Lst_Ser_CampaignMarketingPart, no, isCreate: false);
            if (!partRes.Ok) return Fail(400, partRes.ErrorCode!, partRes.Message!);
            db.SerCampaignMarketingParts.RemoveRange(entity.Parts);
            entity.Parts = partRes.Data!;
        }

        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectHeader(entity, true), "Cập nhật chiến dịch Marketing thành công.");
    }

    public async Task<SerApiResult<object>> ApproveHQAsync(string camMarketingNo, string actor)
    {
        var no = (camMarketingNo ?? "").Trim();
        var entity = await db.SerCampaignMarketings
            .Include(x => x.Parts).Include(x => x.FullVINs).Include(x => x.VINs).Include(x => x.Dealers).Include(x => x.PlateNos)
            .FirstOrDefaultAsync(x => x.CamMarketingNo == no);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_CampaignMarketing_Check_CamMarketingNoNotFound", "Không tìm thấy chiến dịch.");
        if (entity.CamMarketingStatus != SerCamMarketingStatusCode.Pending)
            return Fail(400, "ErrCarSv.Ser_CampaignMarketing_Check_CamMarketingSatusNotMatched", "Chiến dịch đã được duyệt trước đó.");
        if (!string.IsNullOrWhiteSpace(entity.CreateBy) && string.Equals(entity.CreateBy, actor, StringComparison.OrdinalIgnoreCase))
            return Fail(400, "ErrCarSv.Ser_CampaignMarketing_Approve_SelfApprove", "Người tạo chiến dịch không được tự duyệt.");

        entity.CamMarketingStatus = SerCamMarketingStatusCode.Approve;
        entity.ApprDTime = DateTime.Now;
        entity.ApprBy = actor;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        foreach (var p in entity.Parts) p.CamMarketingPartStatus = SerCamMarketingStatusCode.Approve;
        foreach (var v in entity.VINs) v.CamMarketingVINStatus = SerCamMarketingStatusCode.Approve;
        foreach (var fv in entity.FullVINs) fv.CamMarketingFullVINStatus = SerCamMarketingStatusCode.Approve;
        foreach (var d in entity.Dealers) d.CamMarketingDealerStatus = SerCamMarketingStatusCode.Approve;
        foreach (var pl in entity.PlateNos) pl.CamMarketingPlateNoStatus = SerCamMarketingStatusCode.Approve;

        await db.SaveChangesAsync();
        return Ok(ProjectHeader(entity, true), "Đã duyệt chiến dịch Marketing.");
    }

    public async Task<SerApiResult<object>> StopHQAsync(string camMarketingNo, string actor)
    {
        var no = (camMarketingNo ?? "").Trim();
        var entity = await db.SerCampaignMarketings.FirstOrDefaultAsync(x => x.CamMarketingNo == no);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_CampaignMarketing_Check_CamMarketingNoNotFound", "Không tìm thấy chiến dịch.");
        if (entity.CamMarketingStatus != SerCamMarketingStatusCode.Approve)
            return Fail(400, "ErrCarSv.Ser_CampaignMarketing_Check_CamMarketingSatusNotMatched", "Chỉ ngừng được chiến dịch đang áp dụng.");
        entity.CamMarketingStatus = SerCamMarketingStatusCode.Stopped;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectHeader(entity, true), "Đã ngừng chiến dịch Marketing.");
    }

    public async Task<SerApiResult<object>> DeleteHQAsync(string camMarketingNo)
    {
        var no = (camMarketingNo ?? "").Trim();
        var entity = await db.SerCampaignMarketings.FirstOrDefaultAsync(x => x.CamMarketingNo == no);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_CampaignMarketing_Check_CamMarketingNoNotFound", "Không tìm thấy chiến dịch.");
        if (entity.CamMarketingStatus != SerCamMarketingStatusCode.Pending)
            return Fail(400, "ErrCarSv.Ser_CampaignMarketing_Check_CamMarketingSatusNotMatched", "Chiến dịch đã duyệt không được phép xóa.");

        db.SerCampaignMarketings.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { camMarketingNo = no }, "Đã xóa chiến dịch Marketing.");
    }

    public SerApiResult<object> ValidateImportVin(List<string>? vins)
    {
        if (vins == null || vins.Count == 0)
            return Fail(400, "ErrCarSv.Ser_CampaignMarketing_ImportVIN_InvalidExcelFile", "Danh sách VIN trống.");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var clean = new List<string>();
        foreach (var v in vins)
        {
            var code = (v ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code)) return Fail(400, "ErrCarSv.Ser_CampaignMarketing_ImportVIN_InvalidVIN", "VIN không được trống.");
            if (!seen.Add(code)) return Fail(400, "ErrCarSv.Ser_CampaignMarketing_ImportVIN_DuplicateVIN", $"VIN '{code}' bị lặp.");
            clean.Add(code);
        }
        return Ok(new { items = clean.Select(x => new { fullVIN = x }).ToList() });
    }

    public SerApiResult<object> ValidateImportPart(List<SerCampaignMarketingPartDto>? parts)
    {
        if (parts == null || parts.Count == 0)
            return Fail(400, "ErrCarSv.Ser_CampaignMarketing_ImportPart_InvalidExcelFile", "Danh sách phụ tùng trống.");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var clean = new List<object>();
        foreach (var p in parts)
        {
            var code = (p.PartCode ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code)) return Fail(400, "ErrCarSv.Ser_CampaignMarketing_ImportPart_InvalidPart", "Mã phụ tùng trống.");
            if (!p.PercentDiscount.HasValue) return Fail(400, "ErrCarSv.Ser_CampaignMarketing_ImportPart_PercentDiscountIsEmpty", $"Chưa nhập % giảm giá cho '{code}'.");
            if (p.PercentDiscount.Value < 0 || p.PercentDiscount.Value > 100)
                return Fail(400, "ErrCarSv.Ser_CampaignMarketing_ImportPart_InvalidPercentDiscount", "Hệ số giảm (%) phải trong [0..100].");
            if (!seen.Add(code)) return Fail(400, "ErrCarSv.Ser_CampaignMarketing_ImportPart_DuplicatePartCode", $"Mã phụ tùng '{code}' bị lặp.");
            clean.Add(new { partCode = code, percentDiscount = Math.Round(p.PercentDiscount.Value, 2) });
        }
        return Ok(new { items = clean });
    }

    public string BuildVinTemplateCsv() => "FullVIN\r\nRLHXXAC001\r\n";
    public string BuildPartTemplateCsv() => "PartCode,PercentDiscount\r\nPT001,15\r\n";

    private static (bool Ok, string? ErrorCode, string? Message, List<SerCampaignMarketingPart>? Data) ValidateAndBuildParts(
        List<SerCampaignMarketingPartDto>? parts, string no, bool isCreate)
    {
        var result = new List<SerCampaignMarketingPart>();
        if (parts == null || parts.Count == 0) return (true, null, null, result);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in parts)
        {
            var code = (p.PartCode ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code)) continue;
            if (!seen.Add(code))
                return (false, isCreate ? "ErrCarSv.Ser_CampaignMarketing_CreateHQ_DuplicatePartCode" : "ErrCarSv.Ser_CampaignMarketing_UpdateHQ_DuplicatePartCode", $"Mã phụ tùng '{code}' bị lặp trên lưới!", null);
            var disc = p.PercentDiscount ?? 0;
            if (disc < 0 || disc > 100)
                return (false, isCreate ? "ErrCarSv.Ser_CampaignMarketing_CreateHQ_InvalidPercentDiscount" : "ErrCarSv.Ser_CampaignMarketing_UpdateHQ_InvalidPercentDiscount", "Hệ số giảm(%) phải >= 0 và <= 100!", null);
            result.Add(new SerCampaignMarketingPart
            {
                CamMarketingNo = no,
                PartCode = code,
                PercentDiscount = Math.Round(disc, 2),
                CamMarketingPartStatus = SerCamMarketingStatusCode.Pending
            });
        }
        return (true, null, null, result);
    }

    private static List<SerCampaignMarketingFullVIN> BuildFullVins(List<SerCampaignMarketingFullVinDto>? items, string no)
    {
        if (items == null || items.Count == 0) return [];
        return items.Select(x => (x.FullVIN ?? "").Trim().ToUpperInvariant()).Where(x => x.Length > 0).Distinct()
            .Select(v => new SerCampaignMarketingFullVIN { CamMarketingNo = no, FullVIN = v, CamMarketingFullVINStatus = SerCamMarketingStatusCode.Pending })
            .ToList();
    }

    private static List<string> SplitCsv(string? raw)
        => string.IsNullOrWhiteSpace(raw) ? [] : raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    private static object ProjectHeader(SerCampaignMarketing x, bool includeChildren) => new
    {
        id = x.Id,
        camMarketingNo = x.CamMarketingNo,
        createDTime = x.CreateDTime,
        createBy = x.CreateBy,
        camMarketingName = x.CamMarketingName,
        camMarketingDesc = x.CamMarketingDesc,
        effDateStart = x.EffDateStart,
        warrantyDateStart = x.WarrantyDateStart,
        effDateEnd = x.EffDateEnd,
        warrantyDateEnd = x.WarrantyDateEnd,
        conditionPlateNo = x.ConditionPlateNo,
        conditionDealer = x.ConditionDealer,
        conditionFullVIN = x.ConditionFullVIN,
        conditionVIN = x.ConditionVIN,
        apprDTime = x.ApprDTime,
        apprBy = x.ApprBy,
        camMarketingStatus = x.CamMarketingStatus,
        camMarketingStatusText = x.CamMarketingStatusText,
        partCount = x.Parts.Count,
        fullVinCount = x.FullVINs.Count,
        parts = includeChildren ? x.Parts : null,
        fullVINs = includeChildren ? x.FullVINs : null,
        vins = includeChildren ? x.VINs : null,
        dealers = includeChildren ? x.Dealers : null,
        plateNos = includeChildren ? x.PlateNos : null
    };
}
