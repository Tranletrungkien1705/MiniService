using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class ReqPartPriceHeaderDto
{
    public string? ReqPartPriceNo { get; set; }
    public string? DealerCode { get; set; }
    public string? Description { get; set; }
    public string? FlagIsCheck { get; set; }
}

public class ReqPartPriceDtlDto
{
    public string? DMSPartCode { get; set; }
    public string? VieName { get; set; }
    public string? VINCode { get; set; }
    public string? DeliveryFormCode { get; set; }
    public string? Remark { get; set; }
    public decimal? TSTPrice { get; set; }
    public string? TSTPartCode { get; set; }
}

public class ReqPartPriceSaveRqDto
{
    public ReqPartPriceHeaderDto? Req_PartPrice { get; set; }
    public List<ReqPartPriceDtlDto>? Lst_Req_PartPriceDtl { get; set; }
}

public interface IReqPartPriceService
{
    Task<string> GetReqPartPriceNoAsync(string? dealerCode);
    Task<SerPagedData<object>> SearchDLAsync(string? reqPartPriceNo, DateTime? createFrom, DateTime? createTo, string? dmsStatus, string? tstStatus, string? dmsPartCode, string? dealerCode, int pageIndex, int pageSize, bool isWh = false);
    Task<SerApiResult<object>> GetByNoAsync(string? reqPartPriceNo, bool isWh = false, string? dealerScope = null);
    Task<SerApiResult<object>> CreateDLAsync(ReqPartPriceSaveRqDto? rq, string actor);
    Task<SerApiResult<object>> UpdateDLAsync(ReqPartPriceSaveRqDto? rq, string actor, string? dealerScope = null);
    Task<SerApiResult<object>> DeleteDLAsync(string? reqPartPriceNo, string? dealerScope = null);
    Task<SerApiResult<object>> SendDLAsync(string? reqPartPriceNo, string actor, string? dealerScope = null);
    Task<string> BuildExportCsvAsync(string? reqPartPriceNo, DateTime? createFrom, DateTime? createTo, string? dmsStatus, string? tstStatus, string? dmsPartCode, string? dealerCode, bool isWh = false);
}

/// <summary>
/// Port 1:1 ReqPartPriceController.cs (11 actions) &amp; BizCarSv.SuggestPrice.cs — Req_PartPrice + Req_PartPriceDtl.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\ReqPartPriceController.cs
/// </summary>
public partial class ReqPartPriceService(AppDbContext db) : IReqPartPriceService
{
    [GeneratedRegex("[^a-zA-Z0-9._-]")]
    private static partial Regex DisallowedCodeCharRegex();

    private static string ToTstStatusName(string? st) => st switch
    {
        "1" => "Chờ duyệt",
        "2" => "Đã duyệt, chờ hoàn thiện",
        "4" => "Đã hoàn thiện",
        _ => st ?? ""
    };

    private static object ProjectHeader(ReqPartPrice x) => new
    {
        x.Id,
        x.ReqPartPriceNo,
        x.DealerCode,
        x.Description,
        x.TSTReqPartPriceID,
        createDTime = x.CreateDTime.ToString("yyyy-MM-dd"),
        x.CreateBy,
        x.DMSReqPartPriceStatus,
        dmsReqPartPriceStatusName = x.DMSReqPartPriceStatus,
        x.TSTReqPartPriceStatus,
        tstReqPartPriceStatusName = ToTstStatusName(x.TSTReqPartPriceStatus),
        tstSentDate = x.TSTSentDate?.ToString("yyyy-MM-dd"),
        x.IsUpdatePrice,
        x.ApprDTime,
        x.ApprBy,
        x.LUDTime,
        x.LUBy
    };

    private static object ProjectDetail(ReqPartPriceDtl d) => new
    {
        d.Id,
        d.ReqPartPriceId,
        d.ReqPartPriceNo,
        d.DMSPartCode,
        d.VieName,
        d.VINCode,
        d.DeliveryFormCode,
        d.DeliveryFormName,
        d.ReqPartPriceDtlStatus,
        d.TSTPrice,
        d.DateEffect,
        d.TSTPartCode,
        d.Remark
    };

    public async Task<string> GetReqPartPriceNoAsync(string? dealerCode)
    {
        var dc = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim().ToUpperInvariant();
        var prefix = $"DNCG-{dc}-{DateTime.Now:yyMMdd}-";
        var count = await db.ReqPartPrices.CountAsync(x => x.ReqPartPriceNo.StartsWith(prefix));
        return $"{prefix}{(count + 1):D3}";
    }

    private IQueryable<ReqPartPrice> BuildSearchQuery(string? reqPartPriceNo, DateTime? createFrom, DateTime? createTo, string? dmsStatus, string? tstStatus, string? dmsPartCode, string? dealerCode)
    {
        // ReqPartPriceController.cs L3049-3084:
        // ReqPartPriceNo LIKE, CreateDTime >=/<=, DMSReqPartPriceStatus ==, TSTReqPartPriceStatus ==, DMSPartCode LIKE
        var q = db.ReqPartPrices.AsNoTracking().Include(x => x.Details).AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(reqPartPriceNo))
        {
            var pat = $"%{reqPartPriceNo.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ReqPartPriceNo, pat));
        }
        if (createFrom.HasValue) q = q.Where(x => x.CreateDTime >= createFrom.Value.Date);
        if (createTo.HasValue) q = q.Where(x => x.CreateDTime <= createTo.Value.Date.AddDays(1).AddSeconds(-1));
        if (!string.IsNullOrWhiteSpace(dmsStatus))
        {
            var ds = dmsStatus.Trim();
            q = q.Where(x => x.DMSReqPartPriceStatus == ds);
        }
        if (!string.IsNullOrWhiteSpace(tstStatus))
        {
            var ts = tstStatus.Trim();
            q = q.Where(x => x.TSTReqPartPriceStatus == ts);
        }
        if (!string.IsNullOrWhiteSpace(dmsPartCode))
        {
            var pat = $"%{dmsPartCode.Trim()}%";
            q = q.Where(x => x.Details.Any(d => EF.Functions.Like(d.DMSPartCode, pat)));
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchDLAsync(string? reqPartPriceNo, DateTime? createFrom, DateTime? createTo, string? dmsStatus, string? tstStatus, string? dmsPartCode, string? dealerCode, int pageIndex, int pageSize, bool isWh = false)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildSearchQuery(reqPartPriceNo, createFrom, createTo, dmsStatus, tstStatus, dmsPartCode, dealerCode);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(ProjectHeader).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByNoAsync(string? reqPartPriceNo, bool isWh = false, string? dealerScope = null)
    {
        if (string.IsNullOrWhiteSpace(reqPartPriceNo))
            return new(false, 400, isWh ? "ErrCarSv.Req_PartPrice_Get_WH_DL" : "ErrCarSv.Req_PartPrice_Get_DL", "Số đề nghị (ReqPartPriceNo) không được trống.", null);

        var no = reqPartPriceNo.Trim().ToUpperInvariant();
        var q = db.ReqPartPrices.AsNoTracking().Include(x => x.Details).Where(x => x.ReqPartPriceNo == no);
        if (!string.IsNullOrWhiteSpace(dealerScope))
        {
            var dc = dealerScope.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var item = await q.FirstOrDefaultAsync();
        if (item == null)
            return new(false, 404, "ErrCarSv.Req_PartPrice_CheckDB_ReqPartPriceNotFound", $"Không tìm thấy đề nghị cung cấp giá '{no}'.", null);

        return new(true, 200, "0", "OK", new
        {
            req_PartPrice = ProjectHeader(item),
            lst_Req_PartPriceDtl = item.Details.Select(ProjectDetail).ToList(),
            isWh
        });
    }

    private async Task<(SerApiResult<object>? Error, List<ReqPartPriceDtl> Entities)> ValidateAndBuildDetailsAsync(
        List<ReqPartPriceDtlDto>? rows, string reqNo, string actor, bool isCreate)
    {
        var pfx = isCreate ? "CreateDL" : "UpdateDL";
        if (rows == null || rows.Count == 0)
            return (new(false, 400, $"ErrCarSv.ReqPartPrice_{pfx}_Input_Req_PartPriceDtl_NullOrEmpty", "Danh sách phụ tùng đề nghị giá không được trống.", null), []);

        var forms = await db.MstDeliveryForms.AsNoTracking().ToDictionaryAsync(f => f.DeliveryFormCode, f => f);
        var list = new List<ReqPartPriceDtl>();
        var now = DateTime.Now;

        foreach (var d in rows)
        {
            var partCode = (d.DMSPartCode ?? "").Trim();
            if (string.IsNullOrEmpty(partCode))
                return (new(false, 400, $"ErrCarSv.ReqPartPrice_{pfx}_Input_DMSPartCode_NullOrEmpty", "Mã vật tư (DMSPartCode) không được trống.", null), []);
            if (DisallowedCodeCharRegex().IsMatch(partCode))
                return (new(false, 400, $"ErrCarSv.ReqPartPrice_{pfx}_Input_PartCodeContainSpecialCharacter", $"Mã vật tư '{partCode}' chứa ký tự đặc biệt.", null), []);
            if (partCode.Length > 24)
                return (new(false, 400, $"ErrCarSv.ReqPartPrice_{pfx}_Input_PartCodeInvalidLength", $"Mã vật tư '{partCode}' vượt quá 24 ký tự.", null), []);

            var vieName = d.VieName?.Trim();
            if (!string.IsNullOrEmpty(vieName) && vieName.Length > 192)
                return (new(false, 400, $"ErrCarSv.ReqPartPrice_{pfx}_Input_VieNameInvalidLength", "Tên vật tư (VieName) không được vượt quá 192 ký tự.", null), []);

            var dfCode = (d.DeliveryFormCode ?? "").Trim();
            if (string.IsNullOrEmpty(dfCode))
                return (new(false, 400, $"ErrCarSv.ReqPartPrice_{pfx}_Input_DeliveryFormCodeNullOrEmpty", "Hình thức đặt hàng (DeliveryFormCode) không được trống.", null), []);
            if (!forms.TryGetValue(dfCode, out var df))
                return (new(false, 400, "ErrCarSv.Mst_DeliveryForm_CheckDB_DeliveryFormNotFound", $"Không tìm thấy hình thức đặt hàng '{dfCode}'.", null), []);
            if (df.FlagActive != "1")
                return (new(false, 400, "ErrCarSv.Mst_DeliveryForm_CheckDB_FlagActiveNotMatched", $"Hình thức đặt hàng '{dfCode}' đang ngừng hoạt động.", null), []);

            var vin = d.VINCode?.Trim();
            if (!string.IsNullOrEmpty(vin))
            {
                if (DisallowedCodeCharRegex().IsMatch(vin))
                    return (new(false, 400, $"ErrCarSv.ReqPartPrice_{pfx}_Input_VINCodeContainSpecialCharacter", $"Số VIN '{vin}' chứa ký tự đặc biệt.", null), []);
                if (vin.Length > 24)
                    return (new(false, 400, $"ErrCarSv.ReqPartPrice_{pfx}_Input_VINCodeInvalidLength", $"Số VIN '{vin}' vượt quá 24 ký tự.", null), []);
            }

            var remark = d.Remark?.Trim();
            if (!string.IsNullOrEmpty(remark) && remark.Length > 254)
                return (new(false, 400, $"ErrCarSv.ReqPartPrice_{pfx}_Input_RemarkInvalidLength", "Ghi chú không được vượt quá 254 ký tự.", null), []);

            list.Add(new ReqPartPriceDtl
            {
                ReqPartPriceNo = reqNo,
                DMSPartCode = partCode.ToUpperInvariant(),
                VieName = vieName,
                VINCode = vin?.ToUpperInvariant(),
                DeliveryFormCode = df.DeliveryFormCode,
                DeliveryFormName = df.DeliveryFormName,
                ReqPartPriceDtlStatus = "P",
                TSTPrice = d.TSTPrice ?? 0m,
                TSTPartCode = d.TSTPartCode?.Trim(),
                Remark = remark,
                LogLUDTime = now,
                LogLUBy = actor
            });
        }

        return (null, list);
    }

    public async Task<SerApiResult<object>> CreateDLAsync(ReqPartPriceSaveRqDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Req_PartPrice_Save", "Dữ liệu đề nghị cung cấp giá không hợp lệ.", null);

        var dc = string.IsNullOrWhiteSpace(rq.Req_PartPrice?.DealerCode) ? "VNN054" : rq.Req_PartPrice!.DealerCode!.Trim().ToUpperInvariant();
        var dealer = await db.MstDealers.AsNoTracking().FirstOrDefaultAsync(d => d.DealerCode == dc);
        if (dealer == null)
            return new(false, 400, "ErrCarSv.CommonAppData_MstDealerNotFound", $"Mã đại lý '{dc}' không tồn tại.", null);
        if (dealer.FlagActive != "1")
            return new(false, 400, "ErrHTC.CommonAppData_InvalidFlagActiveMstDealerNotMatch", $"Đại lý '{dc}' đang ngừng hoạt động.", null);

        var no = string.IsNullOrWhiteSpace(rq.Req_PartPrice?.ReqPartPriceNo)
            ? await GetReqPartPriceNoAsync(dc)
            : rq.Req_PartPrice!.ReqPartPriceNo!.Trim().ToUpperInvariant();

        if (await db.ReqPartPrices.AnyAsync(x => x.ReqPartPriceNo == no))
            return new(false, 400, "ErrCarSv.Req_PartPrice_CheckDB_ReqPartPriceExist", $"Số đề nghị '{no}' đã tồn tại.", null);

        var (err, details) = await ValidateAndBuildDetailsAsync(rq.Lst_Req_PartPriceDtl, no, actor, isCreate: true);
        if (err != null) return err;

        var now = DateTime.Now;
        await using var tx = await db.Database.BeginTransactionAsync();
        var entity = new ReqPartPrice
        {
            ReqPartPriceNo = no,
            DealerCode = dc,
            Description = rq.Req_PartPrice?.Description?.Trim(),
            CreateDTime = now,
            CreateBy = actor,
            LUDTime = now,
            LUBy = actor,
            DMSReqPartPriceStatus = "P",
            TSTReqPartPriceStatus = "1",
            IsUpdatePrice = "P",
            LogLUDTime = now,
            LogLUBy = actor,
            Details = details
        };
        db.ReqPartPrices.Add(entity);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return new(true, 200, "0", "OK", new { req_PartPrice = ProjectHeader(entity), lst_Req_PartPriceDtl = entity.Details.Select(ProjectDetail).ToList() });
    }

    public async Task<SerApiResult<object>> UpdateDLAsync(ReqPartPriceSaveRqDto? rq, string actor, string? dealerScope = null)
    {
        if (rq?.Req_PartPrice == null || string.IsNullOrWhiteSpace(rq.Req_PartPrice.ReqPartPriceNo))
            return new(false, 400, "ErrCarSv.Req_PartPrice_Save", "Số đề nghị (ReqPartPriceNo) không được trống.", null);

        var no = rq.Req_PartPrice.ReqPartPriceNo.Trim().ToUpperInvariant();
        var q = db.ReqPartPrices.Include(x => x.Details).Where(x => x.ReqPartPriceNo == no);
        if (!string.IsNullOrWhiteSpace(dealerScope))
        {
            var dc = dealerScope.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Req_PartPrice_CheckDB_ReqPartPriceNotFound", $"Không tìm thấy đề nghị '{no}'.", null);

        if (entity.DMSReqPartPriceStatus != "P")
            return new(false, 400, "ErrCarSv.Req_PartPrice_Save_InvalidDMSReqPartPriceStatus", $"Chỉ được sửa đề nghị ở trạng thái Mới tạo (P), hiện tại '{entity.DMSReqPartPriceStatus}'.", null);

        var (err, details) = await ValidateAndBuildDetailsAsync(rq.Lst_Req_PartPriceDtl, no, actor, isCreate: false);
        if (err != null) return err;

        var now = DateTime.Now;
        await using var tx = await db.Database.BeginTransactionAsync();
        if (rq.Req_PartPrice.Description != null) entity.Description = rq.Req_PartPrice.Description.Trim();
        entity.LUDTime = now;
        entity.LUBy = actor;
        entity.LogLUDTime = now;
        entity.LogLUBy = actor;

        db.ReqPartPriceDtls.RemoveRange(entity.Details);
        entity.Details = details;
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return new(true, 200, "0", "OK", new { req_PartPrice = ProjectHeader(entity), lst_Req_PartPriceDtl = entity.Details.Select(ProjectDetail).ToList() });
    }

    public async Task<SerApiResult<object>> DeleteDLAsync(string? reqPartPriceNo, string? dealerScope = null)
    {
        if (string.IsNullOrWhiteSpace(reqPartPriceNo))
            return new(false, 400, "ErrCarSv.ReqPartPrice_DeleteDL_ReqPartPriceNoNotFound", "Số đề nghị (ReqPartPriceNo) không được trống.", null);

        var no = reqPartPriceNo.Trim().ToUpperInvariant();
        var q = db.ReqPartPrices.Include(x => x.Details).Where(x => x.ReqPartPriceNo == no);
        if (!string.IsNullOrWhiteSpace(dealerScope))
        {
            var dc = dealerScope.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.ReqPartPrice_DeleteDL_ReqPartPriceNoNotFound", $"Không tìm thấy đề nghị '{no}'.", null);

        if (entity.DMSReqPartPriceStatus != "P")
            return new(false, 400, "ErrCarSv.Req_PartPrice_Save_InvalidDMSReqPartPriceStatus", $"Chỉ được xóa đề nghị ở trạng thái Mới tạo (P), hiện tại '{entity.DMSReqPartPriceStatus}'.", null);

        await using var tx = await db.Database.BeginTransactionAsync();
        db.ReqPartPriceDtls.RemoveRange(entity.Details);
        db.ReqPartPrices.Remove(entity);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return new(true, 200, "0", "OK", new { deleted = no });
    }

    public async Task<SerApiResult<object>> SendDLAsync(string? reqPartPriceNo, string actor, string? dealerScope = null)
    {
        if (string.IsNullOrWhiteSpace(reqPartPriceNo))
            return new(false, 400, "ErrCarSv.Req_PartPrice_SentTST", "Số đề nghị (ReqPartPriceNo) không được trống.", null);

        var no = reqPartPriceNo.Trim().ToUpperInvariant();
        var q = db.ReqPartPrices.Include(x => x.Details).Where(x => x.ReqPartPriceNo == no);
        if (!string.IsNullOrWhiteSpace(dealerScope))
        {
            var dc = dealerScope.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Req_PartPrice_CheckDB_ReqPartPriceNotFound", $"Không tìm thấy đề nghị '{no}'.", null);

        if (entity.DMSReqPartPriceStatus != "P")
            return new(false, 400, "ErrCarSv.Req_PartPrice_CheckDB_DMSReqPartPriceStatusNotMatch", "Chỉ được gửi NCC khi đề nghị đang ở trạng thái Mới tạo (P).", null);
        if (entity.TSTReqPartPriceStatus != "1")
            return new(false, 400, "ErrCarSv.Req_PartPrice_CheckDB_TSTReqPartPriceStatusNotMatch", "Chỉ được gửi NCC khi trạng thái TST đang là Chờ duyệt (1).", null);

        var now = DateTime.Now;
        entity.DMSReqPartPriceStatus = "A";
        entity.TSTReqPartPriceID = "TST-" + entity.ReqPartPriceNo;
        entity.TSTSentDate = now;
        entity.ApprDTime = now;
        entity.ApprBy = actor;
        entity.LUDTime = now;
        entity.LUBy = actor;
        entity.LogLUDTime = now;
        entity.LogLUBy = actor;

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", ProjectHeader(entity));
    }

    public async Task<string> BuildExportCsvAsync(string? reqPartPriceNo, DateTime? createFrom, DateTime? createTo, string? dmsStatus, string? tstStatus, string? dmsPartCode, string? dealerCode, bool isWh = false)
    {
        var headers = await BuildSearchQuery(reqPartPriceNo, createFrom, createTo, dmsStatus, tstStatus, dmsPartCode, dealerCode)
            .OrderByDescending(x => x.Id).Take(2000).AsNoTracking().ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("ReqPartPriceNo,TSTReqPartPriceID,CreateDTime,CreateBy,DMSReqPartPriceStatusName,TSTReqPartPriceStatusName,Description,TSTSentDate,DMSPartCode,VieName,VINCode,DeliveryFormName,Remark");
        foreach (var h in headers)
        {
            if (h.Details.Count == 0)
            {
                sb.AppendLine(string.Join(",", Csv(h.ReqPartPriceNo), Csv(h.TSTReqPartPriceID), Csv(h.CreateDTime.ToString("yyyy-MM-dd")),
                    Csv(h.CreateBy), Csv(h.DMSReqPartPriceStatus), Csv(ToTstStatusName(h.TSTReqPartPriceStatus)),
                    Csv(h.Description), Csv(h.TSTSentDate?.ToString("yyyy-MM-dd")), "", "", "", "", ""));
            }
            else
            {
                foreach (var d in h.Details)
                {
                    sb.AppendLine(string.Join(",", Csv(h.ReqPartPriceNo), Csv(h.TSTReqPartPriceID), Csv(h.CreateDTime.ToString("yyyy-MM-dd")),
                        Csv(h.CreateBy), Csv(h.DMSReqPartPriceStatus), Csv(ToTstStatusName(h.TSTReqPartPriceStatus)),
                        Csv(h.Description), Csv(h.TSTSentDate?.ToString("yyyy-MM-dd")),
                        Csv(d.DMSPartCode), Csv(d.VieName), Csv(d.VINCode), Csv(d.DeliveryFormName), Csv(d.Remark)));
                }
            }
        }
        return sb.ToString();
    }

    private static string Csv(string? s)
    {
        s ??= "";
        return s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
    }
}
