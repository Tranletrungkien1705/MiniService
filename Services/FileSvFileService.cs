using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class FileSvFileDto
{
    public string? FileId { get; set; }
    public string? NodeID { get; set; }
    public string? NetworkID { get; set; }
    public string? SolutionCode { get; set; }
    public string? FileUrlLocal { get; set; }
    public string? FileUrlFS { get; set; }
    public string? FileFullName { get; set; }
    public string? FileType { get; set; }
    public long? FileSize { get; set; }
    public string? FileContent { get; set; }
    public string? RefNo { get; set; }
    public string? RefType { get; set; }
    public string? FileIdDelete { get; set; }
    public string? FlagIsDeleted { get; set; }
    public string? FlagIsRecycle { get; set; }
}

public class FileSvFileRqDto
{
    public string? TableName { get; set; }
    public FileSvFileDto? FileSv_File { get; set; }
}

public interface IFileSvFileService
{
    Task<SerPagedData<object>> SearchAsync(string? fileId, string? refNo, string? refType, string? fileFullName, string? flagIsDeleted, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByFileIdAsync(string? fileId);
    Task<SerApiResult<object>> CreateLocalAsync(FileSvFileRqDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(FileSvFileDto? dto, string actor);
    Task<SerApiResult<object>> DeleteAsync(string? fileId, string actor);
}

/// <summary>
/// Port 1:1 FileSvFileController.cs &amp; FileSv_File.cs (25 cột nghiệp vụ) — Quản lý tệp đính kèm File Server.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\FileSvFileController.cs
/// </summary>
public class FileSvFileService(AppDbContext db) : IFileSvFileService
{
    private static object Project(FileSvFile f) => new
    {
        f.Id,
        f.FileId,
        f.NodeID,
        f.NetworkID,
        f.SolutionCode,
        f.FileUrlLocal,
        f.FileUrlFS,
        f.FileFullName,
        f.FileType,
        f.FileSize,
        f.FileContent,
        f.RefNo,
        f.RefType,
        f.FileIdDelete,
        f.CreateDTimeUTC,
        f.CreateBy,
        f.LUDTimeUTC,
        f.LUBy,
        f.UpdDTimeUTC,
        f.UpdBy,
        f.DeleteDTimeUTC,
        f.DeleteBy,
        f.FlagIsDeleted,
        f.FlagIsRecycle,
        f.LogLUDTimeUTC,
        f.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchAsync(string? fileId, string? refNo, string? refType, string? fileFullName, string? flagIsDeleted, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.FileSvFiles.AsNoTracking().AsQueryable();
        var delFlag = string.IsNullOrWhiteSpace(flagIsDeleted) ? "0" : flagIsDeleted.Trim();
        q = q.Where(x => x.FlagIsDeleted == delFlag);

        if (!string.IsNullOrWhiteSpace(fileId))
        {
            var fid = fileId.Trim();
            q = q.Where(x => x.FileId == fid);
        }
        if (!string.IsNullOrWhiteSpace(refNo))
        {
            var pat = $"%{refNo.Trim()}%";
            q = q.Where(x => x.RefNo != null && EF.Functions.Like(x.RefNo, pat));
        }
        if (!string.IsNullOrWhiteSpace(refType))
        {
            var rt = refType.Trim();
            q = q.Where(x => x.RefType == rt);
        }
        if (!string.IsNullOrWhiteSpace(fileFullName))
        {
            var pat = $"%{fileFullName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.FileFullName, pat));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.CreateDTimeUTC)
            .ThenBy(x => x.FileId)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var items = rows.Select(Project).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByFileIdAsync(string? fileId)
    {
        if (string.IsNullOrWhiteSpace(fileId))
            return new(false, 400, "ErrCarSv.FileSvFile_CreateLocal_InvalidInput", "Mã FileId không được trống.", null);

        var fid = fileId.Trim();
        var f = await db.FileSvFiles.AsNoTracking().FirstOrDefaultAsync(x => x.FileId == fid);
        if (f == null)
            return new(false, 404, "ErrCarSv.FileSvFile_CreateLocal_InvalidInput", $"Không tìm thấy tệp '{fid}'.", null);

        return new(true, 200, "0", "OK", Project(f));
    }

    public async Task<SerApiResult<object>> CreateLocalAsync(FileSvFileRqDto? rq, string actor)
    {
        if (rq?.FileSv_File == null)
            return new(false, 400, "ErrCarSv.FileSvFile_CreateLocal_InvalidInput", "Dữ liệu tạo tệp không hợp lệ.", null);

        var dto = rq.FileSv_File;
        if (string.IsNullOrWhiteSpace(dto.FileFullName))
            return new(false, 400, "ErrCarSv.FileSvFile_CreateLocal_InvalidInput", "Tên file (FileFullName) không được trống.", null);

        var fid = string.IsNullOrWhiteSpace(dto.FileId)
            ? $"FS-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}"
            : dto.FileId.Trim();

        if (await db.FileSvFiles.AnyAsync(x => x.FileId == fid))
            return new(false, 400, "ErrCarSv.FileSvFile_CreateLocal_InvalidInput", $"Mã FileId '{fid}' đã tồn tại.", null);

        var fileName = dto.FileFullName.Trim();
        var fileType = string.IsNullOrWhiteSpace(dto.FileType) ? Path.GetExtension(fileName).ToLowerInvariant() : dto.FileType.Trim();
        var now = DateTime.UtcNow;

        var entity = new FileSvFile
        {
            FileId = fid,
            NodeID = dto.NodeID ?? "NODE01",
            NetworkID = dto.NetworkID ?? "NET-HTC",
            SolutionCode = dto.SolutionCode ?? "CARSV",
            FileUrlLocal = dto.FileUrlLocal ?? $"/uploads/local/{fid}{fileType}",
            FileUrlFS = dto.FileUrlFS ?? $"https://files.htc.local/CARSV/{fid}{fileType}",
            FileFullName = fileName,
            FileType = fileType,
            FileSize = dto.FileSize ?? (dto.FileContent?.Length ?? 0),
            FileContent = dto.FileContent,
            RefNo = dto.RefNo?.Trim(),
            RefType = dto.RefType?.Trim(),
            FileIdDelete = dto.FileIdDelete?.Trim(),
            CreateDTimeUTC = now,
            CreateBy = actor,
            LUDTimeUTC = now,
            LUBy = actor,
            FlagIsDeleted = "0",
            FlagIsRecycle = "0",
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };

        db.FileSvFiles.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(FileSvFileDto? dto, string actor)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.FileId))
            return new(false, 400, "ErrCarSv.FileSvFile_CreateLocal_InvalidInput", "Thiếu FileId cần cập nhật.", null);

        var fid = dto.FileId.Trim();
        var entity = await db.FileSvFiles.FirstOrDefaultAsync(x => x.FileId == fid);
        if (entity == null)
            return new(false, 404, "ErrCarSv.FileSvFile_CreateLocal_InvalidInput", $"Không tìm thấy tệp '{fid}'.", null);

        var now = DateTime.UtcNow;
        // Partial PUT anti-wipe
        if (dto.NodeID != null) entity.NodeID = dto.NodeID;
        if (dto.NetworkID != null) entity.NetworkID = dto.NetworkID;
        if (dto.SolutionCode != null) entity.SolutionCode = dto.SolutionCode;
        if (dto.FileUrlLocal != null) entity.FileUrlLocal = dto.FileUrlLocal;
        if (dto.FileUrlFS != null) entity.FileUrlFS = dto.FileUrlFS;
        if (!string.IsNullOrWhiteSpace(dto.FileFullName)) entity.FileFullName = dto.FileFullName.Trim();
        if (dto.FileType != null) entity.FileType = dto.FileType.Trim();
        if (dto.FileSize.HasValue) entity.FileSize = dto.FileSize.Value;
        if (dto.FileContent != null) entity.FileContent = dto.FileContent;
        if (dto.RefNo != null) entity.RefNo = dto.RefNo.Trim();
        if (dto.RefType != null) entity.RefType = dto.RefType.Trim();
        if (dto.FileIdDelete != null) entity.FileIdDelete = dto.FileIdDelete.Trim();
        if (!string.IsNullOrWhiteSpace(dto.FlagIsRecycle)) entity.FlagIsRecycle = dto.FlagIsRecycle.Trim();
        entity.UpdDTimeUTC = now;
        entity.UpdBy = actor;
        entity.LUDTimeUTC = now;
        entity.LUBy = actor;
        entity.LogLUDTimeUTC = now;
        entity.LogLUBy = actor;

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(string? fileId, string actor)
    {
        if (string.IsNullOrWhiteSpace(fileId))
            return new(false, 400, "ErrCarSv.FileSvFile_CreateLocal_InvalidInput", "Mã FileId không được trống.", null);

        var fid = fileId.Trim();
        var entity = await db.FileSvFiles.FirstOrDefaultAsync(x => x.FileId == fid);
        if (entity == null)
            return new(false, 404, "ErrCarSv.FileSvFile_CreateLocal_InvalidInput", $"Không tìm thấy tệp '{fid}'.", null);

        var now = DateTime.UtcNow;
        entity.FlagIsDeleted = "1";
        entity.FlagIsRecycle = "1";
        entity.DeleteDTimeUTC = now;
        entity.DeleteBy = actor;
        entity.LogLUDTimeUTC = now;
        entity.LogLUBy = actor;

        await db.SaveChangesAsync();
        return new(true, 200, "0", $"Đã xóa tệp '{fid}'.", new { fileId = fid });
    }
}
