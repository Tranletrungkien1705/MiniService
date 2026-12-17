using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerTechnicalLibraryDto
{
    public string? TechnicalLibraryCode { get; set; }
    public string? DealerCode { get; set; }
    public string? DealerName { get; set; }
    public string? PlateNo { get; set; }
    public string? Model { get; set; }
    public string? Engine { get; set; }
    public string? Gear { get; set; }
    public string? Version { get; set; }
    public string? ReRepairType { get; set; }
    public string? ReRepairRemark { get; set; }
    public string? ReRepairFeedback { get; set; }
    public string? ReRepairReason { get; set; }
    public string? ReRepairSolution { get; set; }
    public string? ExclusionTest { get; set; }
    public string? Type { get; set; }
}

public class SerTechnicalLibraryDeleteRqDto
{
    public List<SerTechnicalLibraryDto>? Lst_Ser_Technical_Library { get; set; }
}

public interface ISerTechnicalLibraryService
{
    Task<SerPagedData<object>> SearchAsync(
        string? dealerCode, string? currentUserDealerCode, bool scopeDealer,
        string? model, string? engine, string? remark, string? type, string? version,
        DateTime? createdFrom, DateTime? createdTo, string? isActive,
        int pageIndex, int pageSize);
    Task<SerApiResult<object>> ImportExReRepairAsync(List<SerTechnicalLibraryDto>? rows, string? dealerCode, string actor);
    Task<SerApiResult<object>> ImportExNormalAsync(List<SerTechnicalLibraryDto>? rows, string? dealerCode, string actor);
    Task<SerApiResult<object>> ApproveHQAsync(string? technicalLibraryCode, string? remark, string? callerDealerCode, string actor);
    Task<SerApiResult<object>> DeleteAsync(SerTechnicalLibraryDeleteRqDto? rq, string? callerDealerCode, bool scopeDealer);
    Task<string> BuildExportCsvAsync(string? dealerCode, string? currentUserDealerCode, bool scopeDealer, string? model, string? engine, string? type, string? isActive);
    string BuildTemplateCsv(bool isReRepair);
}

/// <summary>
/// Port 1:1 SerTechnicalLibraryController.cs (17 actions) — Ser_Technical_Library.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerTechnicalLibraryController.cs
/// </summary>
public class SerTechnicalLibraryService(AppDbContext db) : ISerTechnicalLibraryService
{
    private static SerApiResult<object> Fail(int status, string errCode, string msg)
        => new(false, status, errCode, msg, null);

    private static SerApiResult<object> Ok(object data, string? msg = null)
        => new(true, 200, "0", msg, data);

    private async Task<string> GenCodeAsync(string dealerCode)
    {
        var day = DateTime.Now.ToString("yyMMdd", CultureInfo.InvariantCulture);
        var prefix = $"TL-{dealerCode}-{day}-";
        var existing = await db.SerTechnicalLibraries.Where(x => x.TechnicalLibraryCode.StartsWith(prefix)).Select(x => x.TechnicalLibraryCode).ToListAsync();
        int maxIdx = 0;
        foreach (var c in existing)
        {
            if (c.Length >= prefix.Length + 3 && int.TryParse(c[^3..], out var idx) && idx > maxIdx)
                maxIdx = idx;
        }
        return $"{prefix}{(maxIdx + 1):D3}";
    }

    public async Task<SerPagedData<object>> SearchAsync(
        string? dealerCode, string? currentUserDealerCode, bool scopeDealer,
        string? model, string? engine, string? remark, string? type, string? version,
        DateTime? createdFrom, DateTime? createdTo, string? isActive,
        int pageIndex, int pageSize)
    {
        if (pageIndex < 0) pageIndex = 0;
        if (pageSize <= 0) pageSize = 10;

        var q = db.SerTechnicalLibraries.AsNoTracking().AsQueryable();

        // SerTechnicalLibraryController.cs:158 — DL xem đại lý khác hoặc all đại lý chỉ thấy IsActive = "1"
        if (scopeDealer && (string.IsNullOrWhiteSpace(dealerCode) || !string.Equals(dealerCode.Trim(), currentUserDealerCode?.Trim(), StringComparison.OrdinalIgnoreCase)))
            isActive = "1";

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var d = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == d);
        }
        if (!string.IsNullOrWhiteSpace(model))
        {
            var m = model.Trim();
            q = q.Where(x => x.Model == m);
        }
        if (!string.IsNullOrWhiteSpace(engine))
        {
            var e = engine.Trim();
            q = q.Where(x => x.Engine == e);
        }
        if (!string.IsNullOrWhiteSpace(remark))
        {
            var r = remark.Trim();
            q = q.Where(x => (x.ReRepairRemark != null && EF.Functions.Like(x.ReRepairRemark, $"%{r}%"))
                || EF.Functions.Like(x.ReRepairFeedback, $"%{r}%")
                || EF.Functions.Like(x.ReRepairReason, $"%{r}%")
                || EF.Functions.Like(x.ReRepairSolution, $"%{r}%"));
        }
        if (!string.IsNullOrWhiteSpace(type))
        {
            var tp = type.Trim();
            q = q.Where(x => x.Type == tp);
        }
        if (!string.IsNullOrWhiteSpace(version))
        {
            var v = version.Trim();
            q = q.Where(x => x.Version == v);
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var act = isActive.Trim();
            q = q.Where(x => x.IsActive == act);
        }
        if (createdFrom.HasValue) q = q.Where(x => x.CreatedDate >= createdFrom.Value.Date);
        if (createdTo.HasValue) q = q.Where(x => x.CreatedDate <= createdTo.Value.Date.AddDays(1).AddSeconds(-1));

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items.Select(ProjectItem).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> ImportExReRepairAsync(List<SerTechnicalLibraryDto>? rows, string? dealerCode, string actor)
    {
        if (rows == null || rows.Count == 0)
            return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExReRepair_InvalidExcelFileEmpty", "Danh sách trường hợp phản tu trống.");

        var dlr = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim();
        var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var added = new List<SerTechnicalLibrary>();

        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.PlateNo)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExReRepair_InvalidPlateNo", "Biển số không được trống.");
            if (string.IsNullOrWhiteSpace(r.Model)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExReRepair_InvalidModel", "Model không được trống.");
            if (string.IsNullOrWhiteSpace(r.Engine)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExReRepair_InvalidEngine", "Động cơ không được trống.");
            if (string.IsNullOrWhiteSpace(r.Version)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExReRepair_InvalidVersion", "Đời xe không được trống.");
            if (string.IsNullOrWhiteSpace(r.ReRepairType)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExReRepair_InvalidReRepairType", "Loại hình sửa chữa phản tu không được trống.");
            if (string.IsNullOrWhiteSpace(r.ReRepairRemark)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExReRepair_InvalidReRepairRemark", "Nội dung sửa chữa trước không được trống.");
            if (string.IsNullOrWhiteSpace(r.ReRepairFeedback)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExReRepair_InvalidReRepairFeedback", "Ý kiến KH phản tu không được trống.");
            if (string.IsNullOrWhiteSpace(r.ReRepairReason)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExReRepair_InvalidReRepairReason", "Nguyên nhân không được trống.");
            if (string.IsNullOrWhiteSpace(r.ReRepairSolution)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExReRepair_InvalidReRepairSolution", "Giải pháp khắc phục không được trống.");

            var rowDealer = string.IsNullOrWhiteSpace(r.DealerCode) ? dlr : r.DealerCode.Trim();
            var code = string.IsNullOrWhiteSpace(r.TechnicalLibraryCode) ? await GenUniqueBatchCodeAsync(rowDealer, seenCodes) : r.TechnicalLibraryCode.Trim().ToUpperInvariant();
            if (!seenCodes.Add(code) || await db.SerTechnicalLibraries.AnyAsync(x => x.TechnicalLibraryCode == code))
                return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExReRepair_DuplicateTechnicalLibraryCode", $"Mã kỹ thuật '{code}' bị trùng.");

            var entity = new SerTechnicalLibrary
            {
                TechnicalLibraryCode = code,
                DealerCode = rowDealer,
                DealerName = r.DealerName ?? $"Đại lý {rowDealer}",
                PlateNo = r.PlateNo.Trim(),
                Model = r.Model.Trim(),
                Engine = r.Engine.Trim(),
                Gear = r.Gear,
                Version = r.Version.Trim(),
                ReRepairType = r.ReRepairType.Trim(),
                ReRepairRemark = r.ReRepairRemark.Trim(),
                ReRepairFeedback = r.ReRepairFeedback.Trim(),
                ReRepairReason = r.ReRepairReason.Trim(),
                ReRepairSolution = r.ReRepairSolution.Trim(),
                ExclusionTest = r.ExclusionTest,
                Type = SerTechnicalLibraryTypeCode.ReRepair,
                IsActive = "0",
                CreatedDate = DateTime.Now,
                CreatedBy = actor,
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            };
            added.Add(entity);
        }

        db.SerTechnicalLibraries.AddRange(added);
        await db.SaveChangesAsync();
        return Ok(new { count = added.Count, items = added.Select(ProjectItem).ToList() }, $"Đã thêm {added.Count} hồ sơ Thư viện kỹ thuật (Phản tu).");
    }

    private async Task<string> GenUniqueBatchCodeAsync(string dealerCode, HashSet<string> seenCodes)
    {
        var day = DateTime.Now.ToString("yyMMdd", CultureInfo.InvariantCulture);
        var prefix = $"TL-{dealerCode}-{day}-";
        var existing = await db.SerTechnicalLibraries.Where(x => x.TechnicalLibraryCode.StartsWith(prefix)).Select(x => x.TechnicalLibraryCode).ToListAsync();
        int maxIdx = 0;
        foreach (var c in existing.Concat(seenCodes.Where(s => s.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))))
        {
            if (c.Length >= prefix.Length + 3 && int.TryParse(c[^3..], out var idx) && idx > maxIdx)
                maxIdx = idx;
        }
        return $"{prefix}{(maxIdx + 1):D3}";
    }

    public async Task<SerApiResult<object>> ImportExNormalAsync(List<SerTechnicalLibraryDto>? rows, string? dealerCode, string actor)
    {
        if (rows == null || rows.Count == 0)
            return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExNormal_InvalidExcelFileEmpty", "Danh sách trường hợp thông thường trống.");

        var dlr = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim();
        var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var added = new List<SerTechnicalLibrary>();

        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.Model)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExNormal_InvalidModel", "Model không được trống.");
            if (string.IsNullOrWhiteSpace(r.Engine)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExNormal_InvalidEngine", "Động cơ không được trống.");
            if (string.IsNullOrWhiteSpace(r.Gear)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExNormal_InvalidGear", "Hộp số không được trống.");
            if (string.IsNullOrWhiteSpace(r.Version)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExNormal_InvalidVersion", "Đời xe không được trống.");
            if (string.IsNullOrWhiteSpace(r.ReRepairType)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExNormal_InvalidReRepairType", "Loại hình sửa chữa không được trống.");
            if (string.IsNullOrWhiteSpace(r.ExclusionTest)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExNormal_InvalidExclusionTest", "Kiểm tra loại trừ không được trống.");
            if (string.IsNullOrWhiteSpace(r.ReRepairFeedback)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExNormal_InvalidReRepairFeedback", "Triệu chứng không được trống.");
            if (string.IsNullOrWhiteSpace(r.ReRepairReason)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExNormal_InvalidReRepairReason", "Nguyên nhân không được trống.");
            if (string.IsNullOrWhiteSpace(r.ReRepairSolution)) return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExNormal_InvalidReRepairSolution", "Giải pháp khắc phục không được trống.");

            var rowDealer = string.IsNullOrWhiteSpace(r.DealerCode) ? dlr : r.DealerCode.Trim();
            var code = string.IsNullOrWhiteSpace(r.TechnicalLibraryCode) ? await GenUniqueBatchCodeAsync(rowDealer, seenCodes) : r.TechnicalLibraryCode.Trim().ToUpperInvariant();
            if (!seenCodes.Add(code) || await db.SerTechnicalLibraries.AnyAsync(x => x.TechnicalLibraryCode == code))
                return Fail(400, "ErrCarSv.SerTechnicalLibraryImportExNormal_DuplicateTechnicalLibraryCode", $"Mã kỹ thuật '{code}' bị trùng.");

            var entity = new SerTechnicalLibrary
            {
                TechnicalLibraryCode = code,
                DealerCode = rowDealer,
                DealerName = r.DealerName ?? $"Đại lý {rowDealer}",
                PlateNo = r.PlateNo,
                Model = r.Model.Trim(),
                Engine = r.Engine.Trim(),
                Gear = r.Gear.Trim(),
                Version = r.Version.Trim(),
                ReRepairType = r.ReRepairType.Trim(),
                ReRepairRemark = r.ReRepairRemark,
                ReRepairFeedback = r.ReRepairFeedback.Trim(),
                ReRepairReason = r.ReRepairReason.Trim(),
                ReRepairSolution = r.ReRepairSolution.Trim(),
                ExclusionTest = r.ExclusionTest.Trim(),
                Type = SerTechnicalLibraryTypeCode.Normal,
                IsActive = "0",
                CreatedDate = DateTime.Now,
                CreatedBy = actor,
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            };
            added.Add(entity);
        }

        db.SerTechnicalLibraries.AddRange(added);
        await db.SaveChangesAsync();
        return Ok(new { count = added.Count, items = added.Select(ProjectItem).ToList() }, $"Đã thêm {added.Count} hồ sơ Thư viện kỹ thuật (Thông thường).");
    }

    public async Task<SerApiResult<object>> ApproveHQAsync(string? technicalLibraryCode, string? remark, string? callerDealerCode, string actor)
    {
        if (string.IsNullOrWhiteSpace(technicalLibraryCode))
            return Fail(400, "ErrCarSv.SerTechnicalLibraryApproveHQ_TechnicalLibraryCodeEmpty", "Mã kỹ thuật (TechnicalLibraryCode) không được trống.");
        if (!string.Equals(callerDealerCode?.Trim(), "HTC", StringComparison.OrdinalIgnoreCase))
            return Fail(400, "ErrCarSv.SerTechnicalLibraryApproveHQ_DealerCodeUnAuthorize", "Chỉ tài khoản HTC mới có quyền duyệt Thư viện kỹ thuật.");

        var code = technicalLibraryCode.Trim();
        var item = await db.SerTechnicalLibraries.FirstOrDefaultAsync(x => x.TechnicalLibraryCode == code);
        if (item == null)
            return Fail(404, "ErrCarSv.Ser_Technical_Library_CheckDB_TechnicalLibraryCodeNotFound", $"Không tìm thấy mã kỹ thuật '{code}'.");
        if (item.IsActive == "1")
            return Fail(400, "ErrCarSv.Ser_Technical_Library_Approve_InvalidIsActive", "Hồ sơ kỹ thuật đã được duyệt trước đó.");

        item.IsActive = "1";
        item.Remark = remark;
        item.ApprovedDate = DateTime.Now;
        item.ApprovedBy = actor;
        item.LogLUDateTime = DateTime.Now;
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectItem(item), "Đã duyệt Thư viện kỹ thuật.");
    }

    public async Task<SerApiResult<object>> DeleteAsync(SerTechnicalLibraryDeleteRqDto? rq, string? callerDealerCode, bool scopeDealer)
    {
        if (rq?.Lst_Ser_Technical_Library == null || rq.Lst_Ser_Technical_Library.Count == 0)
            return Fail(400, scopeDealer ? "ErrCarSv.SerTechnicalLibraryDeleteDL_InvalidInput" : "ErrCarSv.SerTechnicalLibraryDeleteHQ_InvalidInput", "Danh sách mã kỹ thuật cần xóa trống.");

        var codes = rq.Lst_Ser_Technical_Library.Select(x => (x.TechnicalLibraryCode ?? "").Trim()).Where(x => x.Length > 0).Distinct().ToList();
        if (codes.Count == 0)
            return Fail(400, "ErrCarSv.Ser_Technical_Library_Detele_Ser_Technical_LibraryTblInvalid", "Thiếu TechnicalLibraryCode.");

        var items = await db.SerTechnicalLibraries.Where(x => codes.Contains(x.TechnicalLibraryCode)).ToListAsync();
        if (items.Count == 0)
            return Fail(404, "ErrCarSv.Ser_Technical_Library_CheckDB_TechnicalLibraryCodeNotFound", "Không tìm thấy hồ sơ kỹ thuật.");

        if (scopeDealer && !string.IsNullOrWhiteSpace(callerDealerCode))
        {
            var dlr = callerDealerCode.Trim();
            if (items.Any(i => !string.Equals(i.DealerCode, dlr, StringComparison.OrdinalIgnoreCase)))
                return Fail(400, "ErrCarSv.Ser_Technical_Library_Save_CanNotSaveForAnotherDealer", "Không được xóa hồ sơ kỹ thuật thuộc đại lý khác.");
        }

        db.SerTechnicalLibraries.RemoveRange(items);
        await db.SaveChangesAsync();
        return Ok(new { deleted = items.Count, codes }, $"Đã xóa {items.Count} hồ sơ kỹ thuật.");
    }

    public async Task<string> BuildExportCsvAsync(string? dealerCode, string? currentUserDealerCode, bool scopeDealer, string? model, string? engine, string? type, string? isActive)
    {
        var paged = await SearchAsync(dealerCode, currentUserDealerCode, scopeDealer, model, engine, null, type, null, null, null, isActive, 0, 5000);
        var sb = new StringBuilder();
        sb.AppendLine("TechnicalLibraryCode,DealerCode,DealerName,PlateNo,Model,Engine,Gear,Version,TypeName,ReRepairType,ReRepairFeedback,ReRepairReason,ReRepairSolution,ExclusionTest,IsActive,CreatedDate");
        foreach (dynamic item in paged.Items)
            sb.AppendLine($"\"{item.technicalLibraryCode}\",\"{item.dealerCode}\",\"{item.dealerName}\",\"{item.plateNo}\",\"{item.model}\",\"{item.engine}\",\"{item.gear}\",\"{item.version}\",\"{item.typeName}\",\"{item.reRepairType}\",\"{item.reRepairFeedback}\",\"{item.reRepairReason}\",\"{item.reRepairSolution}\",\"{item.exclusionTest}\",\"{item.isActive}\",{item.createdDate:yyyy-MM-dd}");
        return sb.ToString();
    }

    public string BuildTemplateCsv(bool isReRepair)
        => isReRepair
            ? "TechnicalLibraryCode,DealerCode,PlateNo,Model,Engine,Version,ReRepairType,ReRepairRemark,ReRepairFeedback,ReRepairReason,ReRepairSolution\r\n"
            : "TechnicalLibraryCode,DealerCode,Model,Engine,Gear,Version,ReRepairType,ExclusionTest,ReRepairFeedback,ReRepairReason,ReRepairSolution\r\n";

    private static object ProjectItem(SerTechnicalLibrary x) => new
    {
        id = x.Id,
        technicalLibraryCode = x.TechnicalLibraryCode,
        dealerCode = x.DealerCode,
        dealerName = x.DealerName,
        plateNo = x.PlateNo,
        model = x.Model,
        engine = x.Engine,
        gear = x.Gear,
        version = x.Version,
        reRepairType = x.ReRepairType,
        reRepairRemark = x.ReRepairRemark,
        reRepairFeedback = x.ReRepairFeedback,
        reRepairReason = x.ReRepairReason,
        reRepairSolution = x.ReRepairSolution,
        exclusionTest = x.ExclusionTest,
        type = x.Type,
        typeName = x.TypeName,
        remark = x.Remark,
        isActive = x.IsActive,
        approvedDate = x.ApprovedDate,
        approvedBy = x.ApprovedBy,
        createdDate = x.CreatedDate,
        createdBy = x.CreatedBy,
        logLUDateTime = x.LogLUDateTime,
        logLUBy = x.LogLUBy
    };
}
