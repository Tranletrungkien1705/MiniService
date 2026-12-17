using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstROWarrantyWorkDto
{
    public int? STT { get; set; }
    public string? ROWWorkCode { get; set; }
    public string? ROWWorkName { get; set; }
    public string? Model { get; set; }
    public string? AppTypeCode { get; set; }
    public decimal? Price { get; set; }
    public decimal? RatePrice { get; set; }
    public decimal? RateHour { get; set; }
    public decimal? VAT { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
}

public class SerMstROWarrantyWorkBatchRequest
{
    public List<SerMstROWarrantyWorkDto>? Lst_Ser_MST_ROWarrantyWork { get; set; }
}

public interface ISerMstROWarrantyWorkService
{
    Task<SerPagedData<object>> SearchAsync(string? rowWorkCode, string? rowWorkName, string? modelCode, string? flagActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByROWWorkCodeAsync(string? rowWorkCode);
    Task<SerApiResult<object>> SaveAsync(SerMstROWarrantyWorkBatchRequest? rq, string actor);
    Task<SerApiResult<object>> SaveDealerAsync(string? dealerCode, SerMstROWarrantyWorkBatchRequest? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(SerMstROWarrantyWorkBatchRequest? rq, string actor);
    Task<SerApiResult<object>> DeleteDealerAsync(string? dealerCode, SerMstROWarrantyWorkBatchRequest? rq, string actor);
    Task<SerApiResult<object>> ImportAsync(List<SerMstROWarrantyWorkDto>? rows, string actor);
    byte[] ExportTemplateCsv();
    Task<byte[]> ExportCsvAsync(string? rowWorkCode, string? rowWorkName, string? modelCode, string? flagActive);
}

/// <summary>
/// Port 1:1 SerMSTROWarrantyWorkController.cs (9 actions) &amp; BizCarSv.Master.cs — Ser_MST_ROWarrantyWork (15 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMSTROWarrantyWorkController.cs
/// </summary>
public partial class SerMstROWarrantyWorkService(AppDbContext db) : ISerMstROWarrantyWorkService
{
    [GeneratedRegex("^[a-zA-Z0-9._-]+$")]
    private static partial Regex ValidCodeRegex();

    private static object Project(SerMstROWarrantyWork x) => new
    {
        x.Id,
        x.STT,
        x.ROWWorkCode,
        x.ROWWorkName,
        x.Model,
        x.AppTypeCode,
        x.Price,
        x.RatePrice,
        x.RateHour,
        x.VAT,
        x.Remark,
        x.FlagActive,
        x.CreatedBy,
        x.CreatedDate,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private IQueryable<SerMstROWarrantyWork> BuildQuery(string? rowWorkCode, string? rowWorkName, string? modelCode, string? flagActive)
    {
        var q = db.SerMstROWarrantyWorks.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(rowWorkCode))
        {
            var pat = $"%{rowWorkCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ROWWorkCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(rowWorkName))
        {
            var pat = $"%{rowWorkName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ROWWorkName, pat));
        }
        if (!string.IsNullOrWhiteSpace(modelCode))
        {
            var pat = $"%{modelCode.Trim()}%";
            q = q.Where(x => x.Model != null && EF.Functions.Like(x.Model, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? rowWorkCode, string? rowWorkName, string? modelCode, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var q = BuildQuery(rowWorkCode, rowWorkName, modelCode, flagActive);
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.ROWWorkCode).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByROWWorkCodeAsync(string? rowWorkCode)
    {
        if (string.IsNullOrWhiteSpace(rowWorkCode))
            return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Import_ROWWorkCodeNullOrEmpty", "ROWWorkCode không được trống.", null);
        var code = rowWorkCode.Trim().ToUpperInvariant();
        var item = await db.SerMstROWarrantyWorks.AsNoTracking().FirstOrDefaultAsync(x => x.ROWWorkCode == code);
        if (item == null)
            return new(false, 404, "ErrCarSv.Ser_MST_ROWarrantyWork_NotFound", $"Không tìm thấy công việc bảo hành {code}.", null);
        return new(true, 200, "0", "OK", Project(item));
    }

    public async Task<SerApiResult<object>> SaveAsync(SerMstROWarrantyWorkBatchRequest? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Save_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (rq.Lst_Ser_MST_ROWarrantyWork == null || rq.Lst_Ser_MST_ROWarrantyWork.Count == 0)
            return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Save_InvalidListInput", "Danh sách công việc bảo hành trống.", null);

        using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var saved = new List<object>();
            var now = DateTime.Now;
            var nextStt = (await db.SerMstROWarrantyWorks.MaxAsync(x => (int?)x.STT) ?? 0) + 1;

            foreach (var r in rq.Lst_Ser_MST_ROWarrantyWork)
            {
                if (string.IsNullOrWhiteSpace(r.ROWWorkCode))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Import_ROWWorkCodeNullOrEmpty", "Mã công việc bảo hành (ROWWorkCode) không được trống.", null);
                }
                if (string.IsNullOrWhiteSpace(r.ROWWorkName))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Save_ROWWorkNameIsEmpty", "Tên công việc bảo hành (ROWWorkName) không được trống.", null);
                }
                if (r.Price is < 0)
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Save_InvalidPrice", "Giá bán (Price) phải >= 0.", null);
                }
                if (r.VAT is < 0 or > 100)
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Save_InvalidVAT", "Thuế suất (VAT) phải trong [0..100].", null);
                }

                var code = r.ROWWorkCode.Trim().ToUpperInvariant();
                var existing = await db.SerMstROWarrantyWorks.FirstOrDefaultAsync(x => x.ROWWorkCode == code);
                if (existing != null)
                {
                    // Partial PUT anti-wipe
                    existing.ROWWorkName = r.ROWWorkName.Trim();
                    if (r.Model != null) existing.Model = string.IsNullOrWhiteSpace(r.Model) ? null : r.Model.Trim();
                    if (r.AppTypeCode != null) existing.AppTypeCode = string.IsNullOrWhiteSpace(r.AppTypeCode) ? null : r.AppTypeCode.Trim();
                    if (r.Price != null) existing.Price = r.Price.Value;
                    if (r.RatePrice != null) existing.RatePrice = r.RatePrice.Value;
                    if (r.RateHour != null) existing.RateHour = r.RateHour.Value;
                    if (r.VAT != null) existing.VAT = r.VAT.Value;
                    if (r.Remark != null) existing.Remark = string.IsNullOrWhiteSpace(r.Remark) ? null : r.Remark.Trim();
                    if (!string.IsNullOrWhiteSpace(r.FlagActive)) existing.FlagActive = r.FlagActive.Trim();
                    existing.LogLUDateTime = now;
                    existing.LogLUBy = actor;
                    saved.Add(Project(existing));
                }
                else
                {
                    var entity = new SerMstROWarrantyWork
                    {
                        STT = r.STT is > 0 ? r.STT.Value : nextStt++,
                        ROWWorkCode = code,
                        ROWWorkName = r.ROWWorkName.Trim(),
                        Model = r.Model?.Trim(),
                        AppTypeCode = r.AppTypeCode?.Trim(),
                        Price = r.Price ?? 0m,
                        RatePrice = r.RatePrice ?? 0m,
                        RateHour = r.RateHour ?? 1m,
                        VAT = r.VAT ?? 10m,
                        Remark = r.Remark?.Trim(),
                        FlagActive = string.IsNullOrWhiteSpace(r.FlagActive) ? "1" : r.FlagActive.Trim(),
                        CreatedDate = now,
                        CreatedBy = actor,
                        LogLUDateTime = now,
                        LogLUBy = actor
                    };
                    db.SerMstROWarrantyWorks.Add(entity);
                    saved.Add(Project(entity));
                }
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { Count = saved.Count, Items = saved });
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<SerApiResult<object>> SaveDealerAsync(string? dealerCode, SerMstROWarrantyWorkBatchRequest? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_SaveDealer_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (rq.Lst_Ser_MST_ROWarrantyWork == null || rq.Lst_Ser_MST_ROWarrantyWork.Count == 0)
            return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_SaveDealer_InvalidListInput", "Danh sách công việc đồng bộ đại lý trống.", null);

        var dc = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim();
        using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var synced = new List<object>();
            var now = DateTime.Now;
            foreach (var r in rq.Lst_Ser_MST_ROWarrantyWork)
            {
                if (string.IsNullOrWhiteSpace(r.ROWWorkCode))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_SaveDealer_InvalidListInput", "ROWWorkCode không được trống.", null);
                }
                var code = r.ROWWorkCode.Trim().ToUpperInvariant();
                var work = await db.SerMstROWarrantyWorks.AsNoTracking().FirstOrDefaultAsync(x => x.ROWWorkCode == code);
                if (work == null)
                {
                    await tx.RollbackAsync();
                    return new(false, 404, "ErrCarSv.Ser_MST_ROWarrantyWork_NotFound", $"Không tìm thấy công việc bảo hành {code}.", null);
                }

                var svc = await db.SerMstServices.FirstOrDefaultAsync(s => s.DealerCode == dc && s.SerCode == code);
                if (svc != null)
                {
                    svc.Model = work.Model;
                    svc.SerName = work.ROWWorkName;
                    svc.Price = work.Price;
                    svc.Cost = work.RatePrice;
                    svc.VAT = work.VAT;
                    svc.Note = work.Remark;
                    svc.StdManHour = work.RateHour > 0 ? work.RateHour : 1m;
                    svc.FlagWarranty = "1";
                    svc.LogLUDateTime = now;
                    svc.LogLUBy = actor;
                }
                else
                {
                    svc = new SerMstService
                    {
                        SerCode = code,
                        SerName = work.ROWWorkName,
                        TypeID = "1",
                        SerTypeID = "1",
                        DealerCode = dc,
                        StdManHour = work.RateHour > 0 ? work.RateHour : 1m,
                        Cost = work.RatePrice,
                        Price = work.Price,
                        VAT = work.VAT,
                        Model = work.Model,
                        Note = work.Remark,
                        IsActive = "1",
                        FlagActive = "1",
                        FlagWarranty = "1",
                        CreatedDate = now,
                        CreatedBy = actor,
                        LogLUDateTime = now,
                        LogLUBy = actor
                    };
                    db.SerMstServices.Add(svc);
                }
                synced.Add(new { svc.DealerCode, svc.SerCode, svc.SerName, svc.FlagWarranty, svc.Price });
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { DealerCode = dc, Count = synced.Count, Items = synced });
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<SerApiResult<object>> DeleteAsync(SerMstROWarrantyWorkBatchRequest? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Delete_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (rq.Lst_Ser_MST_ROWarrantyWork == null || rq.Lst_Ser_MST_ROWarrantyWork.Count == 0)
            return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Delete_InvalidListInput", "Danh sách xóa trống.", null);

        using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var deleted = new List<string>();
            foreach (var r in rq.Lst_Ser_MST_ROWarrantyWork)
            {
                if (string.IsNullOrWhiteSpace(r.ROWWorkCode))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_MST_ROWarrantyWorkSave_ROWWIDNotExistInList", "ROWWorkCode không được trống.", null);
                }
                var code = r.ROWWorkCode.Trim().ToUpperInvariant();
                var entity = await db.SerMstROWarrantyWorks.FirstOrDefaultAsync(x => x.ROWWorkCode == code);
                if (entity == null)
                {
                    await tx.RollbackAsync();
                    return new(false, 404, "ErrCarSv.Ser_MST_ROWarrantyWork_NotFound", $"Không tìm thấy công việc bảo hành {code}.", null);
                }
                db.SerMstROWarrantyWorks.Remove(entity);
                deleted.Add(code);
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { Deleted = deleted });
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<SerApiResult<object>> DeleteDealerAsync(string? dealerCode, SerMstROWarrantyWorkBatchRequest? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_DeleteDealer_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (rq.Lst_Ser_MST_ROWarrantyWork == null || rq.Lst_Ser_MST_ROWarrantyWork.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_MST_ROWarrantyWork_DeleteDealer_InvalidListInput", "Danh sách gỡ cờ bảo hành trống.", null);

        var dc = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim();
        using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var updated = new List<string>();
            var now = DateTime.Now;
            foreach (var r in rq.Lst_Ser_MST_ROWarrantyWork)
            {
                if (string.IsNullOrWhiteSpace(r.ROWWorkCode)) continue;
                var code = r.ROWWorkCode.Trim().ToUpperInvariant();
                var svc = await db.SerMstServices.FirstOrDefaultAsync(s => s.DealerCode == dc && s.SerCode == code);
                if (svc != null)
                {
                    svc.FlagWarranty = "0";
                    svc.LogLUDateTime = now;
                    svc.LogLUBy = actor;
                    updated.Add(code);
                }
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { DealerCode = dc, Updated = updated });
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<SerApiResult<object>> ImportAsync(List<SerMstROWarrantyWorkDto>? rows, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Import_InvalidExcelFileEmpty", "Danh sách import công việc bảo hành trống.", null);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var imported = new List<object>();
            var now = DateTime.Now;
            var nextStt = (await db.SerMstROWarrantyWorks.MaxAsync(x => (int?)x.STT) ?? 0) + 1;

            foreach (var r in rows)
            {
                if (string.IsNullOrWhiteSpace(r.ROWWorkCode))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Import_ROWWorkCodeNullOrEmpty", "ROWWorkCode không được trống.", null);
                }
                var code = r.ROWWorkCode.Trim().ToUpperInvariant();
                if (!ValidCodeRegex().IsMatch(code))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Import_ROWWorkCodeInvalidCharacters", $"ROWWorkCode '{code}' chứa ký tự không hợp lệ.", null);
                }
                if (string.IsNullOrWhiteSpace(r.ROWWorkName))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Import_ROWWorkNameNullOrEmpty", $"ROWWorkName của '{code}' không được trống.", null);
                }
                if (r.RateHour is null or <= 0)
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Import_RateHourGreaterThanZero", $"RateHour của '{code}' phải > 0.", null);
                }
                if (r.RatePrice is null or <= 0)
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Import_RatePriceGreaterThanZero", $"RatePrice của '{code}' phải > 0.", null);
                }
                if (r.Price is null or < 0)
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Import_PriceGreaterThanOrEqualZero", $"Price của '{code}' phải >= 0.", null);
                }
                if (r.VAT is null or < 0 or > 100)
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Import_VATRateMustBeRange0To100", $"VAT của '{code}' phải trong [0..100].", null);
                }
                var flag = string.IsNullOrWhiteSpace(r.FlagActive) ? "1" : r.FlagActive.Trim();
                if (flag != "0" && flag != "1")
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Import_InvalidFlagActive", $"FlagActive của '{code}' chỉ nhận '0' hoặc '1'.", null);
                }
                if (!seen.Add(code))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.SerMSTROWarrantyWork_Import_InvalidDuplicateROWWorkCode", $"Trùng mã '{code}' trong danh sách import.", null);
                }

                var existing = await db.SerMstROWarrantyWorks.FirstOrDefaultAsync(x => x.ROWWorkCode == code);
                if (existing != null)
                {
                    existing.ROWWorkName = r.ROWWorkName.Trim();
                    existing.Model = r.Model?.Trim();
                    existing.AppTypeCode = r.AppTypeCode?.Trim();
                    existing.Price = r.Price.Value;
                    existing.RatePrice = r.RatePrice.Value;
                    existing.RateHour = r.RateHour.Value;
                    existing.VAT = r.VAT.Value;
                    existing.Remark = r.Remark?.Trim();
                    existing.FlagActive = flag;
                    existing.LogLUDateTime = now;
                    existing.LogLUBy = actor;
                    imported.Add(Project(existing));
                }
                else
                {
                    var entity = new SerMstROWarrantyWork
                    {
                        STT = nextStt++,
                        ROWWorkCode = code,
                        ROWWorkName = r.ROWWorkName.Trim(),
                        Model = r.Model?.Trim(),
                        AppTypeCode = r.AppTypeCode?.Trim(),
                        Price = r.Price.Value,
                        RatePrice = r.RatePrice.Value,
                        RateHour = r.RateHour.Value,
                        VAT = r.VAT.Value,
                        Remark = r.Remark?.Trim(),
                        FlagActive = flag,
                        CreatedDate = now,
                        CreatedBy = actor,
                        LogLUDateTime = now,
                        LogLUBy = actor
                    };
                    db.SerMstROWarrantyWorks.Add(entity);
                    imported.Add(Project(entity));
                }
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { Count = imported.Count, Items = imported });
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public byte[] ExportTemplateCsv()
        => Encoding.UTF8.GetBytes("\uFEFFROWWorkCode,ROWWorkName,Model,AppTypeCode,Price,RatePrice,RateHour,VAT,Remark,FlagActive\r\nBH003,Thay cảm biến lùi,ACCENT,ELEC-03,1200000,950000,0.5,10,Động cơ Gamma,1\r\n");

    public async Task<byte[]> ExportCsvAsync(string? rowWorkCode, string? rowWorkName, string? modelCode, string? flagActive)
    {
        var rows = await BuildQuery(rowWorkCode, rowWorkName, modelCode, flagActive).OrderBy(x => x.ROWWorkCode).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("STT,ROWWorkCode,ROWWorkName,Model,AppTypeCode,Price,RatePrice,RateHour,VAT,Remark,FlagActive");
        foreach (var x in rows)
            sb.AppendLine($"{x.STT},{CsvEsc(x.ROWWorkCode)},{CsvEsc(x.ROWWorkName)},{CsvEsc(x.Model)},{CsvEsc(x.AppTypeCode)},{x.Price},{x.RatePrice},{x.RateHour},{x.VAT},{CsvEsc(x.Remark)},{CsvEsc(x.FlagActive)}");
        return Encoding.UTF8.GetBytes("\uFEFF" + sb);
    }

    private static string CsvEsc(string? s)
        => string.IsNullOrEmpty(s) ? "" : (s.Contains(',') || s.Contains('"') || s.Contains('\n')) ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
}
