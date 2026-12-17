using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstROComplaintDiagnosticErrorDto
{
    public string? ErrorCode { get; set; }
    public string? ErrorName { get; set; }
    public string? ErrorTypeCode { get; set; }
    public string? ErrorDesc { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
}

public class SerMstROComplaintDiagnosticErrorBatchRq
{
    public List<SerMstROComplaintDiagnosticErrorDto> Lst_Ser_MST_ROComplaintDiagnosticError { get; set; } = [];
}

public interface ISerMstROComplaintDiagnosticErrorService
{
    Task<SerPagedData<object>> SearchAsync(string? errorCode, string? errorName, string? errorType, string? flagActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetAllActiveAsync();
    Task<SerApiResult<object>> GetPNAllActiveAsync();
    Task<SerApiResult<object>> GetCDAllActiveAsync();
    Task<SerApiResult<object>> SaveAsync(SerMstROComplaintDiagnosticErrorBatchRq? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(SerMstROComplaintDiagnosticErrorBatchRq? rq);
    Task<SerApiResult<object>> ImportExcelAsync(List<SerMstROComplaintDiagnosticErrorDto>? rows, string actor);
    Task<string> BuildExportCsvAsync(string? errorCode, string? errorName, string? errorType, string? flagActive);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 SerMSTROComplaintDiagnosticErrorController.cs (9 actions) &amp; BizCarSv.Master.cs — Ser_MST_ROComplaintDiagnosticError (10 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMSTROComplaintDiagnosticErrorController.cs
/// </summary>
public partial class SerMstROComplaintDiagnosticErrorService(AppDbContext db) : ISerMstROComplaintDiagnosticErrorService
{
    [GeneratedRegex("^[a-zA-Z0-9._-]+$")]
    private static partial Regex ValidCodeRegex();

    private static object Project(SerMstROComplaintDiagnosticError x) => new
    {
        x.Id,
        x.ErrorCode,
        x.ErrorName,
        x.ErrorTypeCode,
        x.ErrorDesc,
        x.Remark,
        x.FlagActive,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private IQueryable<SerMstROComplaintDiagnosticError> BuildQuery(string? errorCode, string? errorName, string? errorType, string? flagActive)
    {
        var q = db.SerMstROComplaintDiagnosticErrors.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(errorCode))
        {
            var pat = $"%{errorCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ErrorCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(errorName))
        {
            var pat = $"%{errorName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ErrorName, pat));
        }
        if (!string.IsNullOrWhiteSpace(errorType))
        {
            var pat = $"%{errorType.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ErrorTypeCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? errorCode, string? errorName, string? errorType, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var q = BuildQuery(errorCode, errorName, errorType, flagActive);
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.ErrorTypeCode).ThenBy(x => x.ErrorCode).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1);
    }

    public async Task<SerApiResult<object>> GetAllActiveAsync()
    {
        var rows = await db.SerMstROComplaintDiagnosticErrors.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.ErrorTypeCode).ThenBy(x => x.ErrorCode)
            .ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_MST_ROComplaintDiagnosticError = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> GetPNAllActiveAsync()
    {
        var rows = await db.SerMstROComplaintDiagnosticErrors.AsNoTracking()
            .Where(x => x.FlagActive == "1" && x.ErrorTypeCode == "PN")
            .OrderBy(x => x.ErrorCode).ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_MST_ROComplaintDiagnosticError = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> GetCDAllActiveAsync()
    {
        var rows = await db.SerMstROComplaintDiagnosticErrors.AsNoTracking()
            .Where(x => x.FlagActive == "1" && x.ErrorTypeCode == "CD")
            .OrderBy(x => x.ErrorCode).ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_MST_ROComplaintDiagnosticError = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> SaveAsync(SerMstROComplaintDiagnosticErrorBatchRq? rq, string actor)
    {
        var list = rq?.Lst_Ser_MST_ROComplaintDiagnosticError;
        if (list == null || list.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Save", "Danh sách mã lỗi phàn nàn / chẩn đoán không được trống.", null);

        var now = DateTime.Now;
        var saved = new List<object>();

        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var item in list)
        {
            if (string.IsNullOrWhiteSpace(item.ErrorCode))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Save_ErrorCodeNotEmpty", "Mã lỗi (ErrorCode) không được trống.", null);
            }
            if (string.IsNullOrWhiteSpace(item.ErrorName))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Save_ErrorNameNotEmpty", "Tên lỗi (ErrorName) không được trống.", null);
            }
            if (string.IsNullOrWhiteSpace(item.ErrorTypeCode))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Save_ErrorTypeCodeNotEmpty", "Loại lỗi (ErrorTypeCode) không được trống.", null);
            }
            var typeCode = item.ErrorTypeCode.Trim().ToUpperInvariant();
            if (typeCode != "PN" && typeCode != "CD")
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Import_ErrorTypeCodeInvalidCharacters", $"ErrorTypeCode '{typeCode}' chỉ chấp nhận 'PN' hoặc 'CD'.", null);
            }
            var flagActive = string.IsNullOrWhiteSpace(item.FlagActive) ? "1" : item.FlagActive.Trim();
            if (flagActive != "0" && flagActive != "1")
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Save_InvalidFlagActive", "FlagActive chỉ chấp nhận '1' hoặc '0'.", null);
            }

            var code = item.ErrorCode.Trim().ToUpperInvariant();
            var existing = await db.SerMstROComplaintDiagnosticErrors.FirstOrDefaultAsync(x => x.ErrorCode == code);
            if (existing == null)
            {
                existing = new SerMstROComplaintDiagnosticError
                {
                    ErrorCode = code,
                    ErrorName = item.ErrorName.Trim(),
                    ErrorTypeCode = typeCode,
                    ErrorDesc = item.ErrorDesc?.Trim(),
                    Remark = item.Remark?.Trim(),
                    FlagActive = flagActive,
                    CreatedDate = now,
                    CreatedBy = actor,
                    LogLUDateTime = now,
                    LogLUBy = actor
                };
                db.SerMstROComplaintDiagnosticErrors.Add(existing);
            }
            else
            {
                // Partial PUT anti-wipe: giữ ErrorDesc / Remark nếu không truyền
                existing.ErrorName = item.ErrorName.Trim();
                existing.ErrorTypeCode = typeCode;
                if (item.ErrorDesc != null) existing.ErrorDesc = item.ErrorDesc.Trim();
                if (item.Remark != null) existing.Remark = item.Remark.Trim();
                existing.FlagActive = flagActive;
                existing.LogLUDateTime = now;
                existing.LogLUBy = actor;
            }
            saved.Add(Project(existing));
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, 200, "0", "OK", new { count = saved.Count, items = saved });
    }

    public async Task<SerApiResult<object>> DeleteAsync(SerMstROComplaintDiagnosticErrorBatchRq? rq)
    {
        var list = rq?.Lst_Ser_MST_ROComplaintDiagnosticError;
        if (list == null || list.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticErrorSave_ErrorCodeEmpty", "Danh sách mã lỗi cần xóa không được trống.", null);

        var deleted = new List<string>();
        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var item in list)
        {
            if (string.IsNullOrWhiteSpace(item.ErrorCode))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticErrorSave_ErrorCodeEmpty", "Mã lỗi (ErrorCode) không được trống.", null);
            }
            var code = item.ErrorCode.Trim().ToUpperInvariant();
            var entity = await db.SerMstROComplaintDiagnosticErrors.FirstOrDefaultAsync(x => x.ErrorCode == code);
            if (entity == null)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_NotFound", $"Không tìm thấy mã lỗi '{code}'.", null);
            }

            if (await db.SerROWarrantyReports.AnyAsync(w => w.ErrorCodePN == code || w.ErrorCodeCD == code))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Delete", $"Mã lỗi '{code}' đang được sử dụng trong Báo cáo bảo hành, không thể xóa.", null);
            }

            db.SerMstROComplaintDiagnosticErrors.Remove(entity);
            deleted.Add(code);
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, 200, "0", "OK", new { count = deleted.Count, deleted });
    }

    public async Task<SerApiResult<object>> ImportExcelAsync(List<SerMstROComplaintDiagnosticErrorDto>? rows, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Import_InvalidExcelFileEmpty", "Danh sách import mã lỗi không có dữ liệu.", null);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var now = DateTime.Now;
        var imported = new List<object>();

        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.ErrorCode))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Import_InvalidErrorCode", "Mã lỗi (ErrorCode) không được trống.", null);
            }
            var code = r.ErrorCode.Trim().ToUpperInvariant();
            if (!ValidCodeRegex().IsMatch(code))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Import_ErrorCodeInvalidCharacters", $"Mã lỗi '{code}' chứa ký tự không hợp lệ.", null);
            }
            if (string.IsNullOrWhiteSpace(r.ErrorName))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Import_InvalidErrorName", $"Tên lỗi của mã '{code}' không được trống.", null);
            }
            if (string.IsNullOrWhiteSpace(r.ErrorTypeCode))
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Import_InvalidErrorTypeCode", $"Loại lỗi của mã '{code}' không được trống.", null);
            }
            var typeCode = r.ErrorTypeCode.Trim().ToUpperInvariant();
            if (typeCode != "PN" && typeCode != "CD")
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Import_ErrorTypeCodeInvalidCharacters", $"Loại lỗi '{typeCode}' phải là 'PN' hoặc 'CD'.", null);
            }
            var fa = string.IsNullOrWhiteSpace(r.FlagActive) ? "1" : r.FlagActive.Trim();
            if (fa != "0" && fa != "1")
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Import_InvalidFlagActive", $"FlagActive của mã '{code}' phải là '1' hoặc '0'.", null);
            }

            if (!seen.Add($"{typeCode}|{code}"))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Import_InvalidDuplicate", $"Mã lỗi '{code}' bị trùng lặp trong file import.", null);
            }
            if (await db.SerMstROComplaintDiagnosticErrors.AnyAsync(x => x.ErrorCode == code))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_MST_ROComplaintDiagnosticError_Import_InvalidDuplicateInDB", $"Mã lỗi '{code}' đã tồn tại trong CSDL.", null);
            }

            var entity = new SerMstROComplaintDiagnosticError
            {
                ErrorCode = code,
                ErrorName = r.ErrorName.Trim(),
                ErrorTypeCode = typeCode,
                ErrorDesc = r.ErrorDesc?.Trim(),
                Remark = r.Remark?.Trim(),
                FlagActive = fa,
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLUBy = actor
            };
            db.SerMstROComplaintDiagnosticErrors.Add(entity);
            imported.Add(Project(entity));
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, 200, "0", "OK", new { count = imported.Count, items = imported });
    }

    public async Task<string> BuildExportCsvAsync(string? errorCode, string? errorName, string? errorType, string? flagActive)
    {
        var rows = await BuildQuery(errorCode, errorName, errorType, flagActive).OrderBy(x => x.ErrorTypeCode).ThenBy(x => x.ErrorCode).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("ErrorCode,ErrorTypeCode,ErrorName,ErrorDesc,Remark,FlagActive,LogLUBy");
        foreach (var r in rows)
            sb.AppendLine($"{CsvEsc(r.ErrorCode)},{CsvEsc(r.ErrorTypeCode)},{CsvEsc(r.ErrorName)},{CsvEsc(r.ErrorDesc)},{CsvEsc(r.Remark)},{CsvEsc(r.FlagActive)},{CsvEsc(r.LogLUBy)}");
        return sb.ToString();
    }

    public string BuildTemplateCsv()
        => "ErrorCode,ErrorTypeCode,ErrorName,ErrorDesc,Remark,FlagActive\r\nPN04,PN,Mất trợ lực lái,Vô lăng nặng khi đánh lái chậm,Mẫu import,1\r\n";

    private static string CsvEsc(string? s)
        => string.IsNullOrEmpty(s) ? "" : (s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s);
}
