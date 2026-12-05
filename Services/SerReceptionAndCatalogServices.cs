using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstFilePathVideoDto
{
    public string? FilePathVideoCode { get; set; }
    public string? FilePathVideoName { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? FilePathVideo { get; set; }
    public string? FilePathAvatar { get; set; }
    public string? FileFullPathAvatar { get; set; }
    public int? IdxView { get; set; }
}

public class SerMstModelAudImageDto
{
    public string? ReceptionFAudType { get; set; }
    public string? ModelCode { get; set; }
    public string? FilePath { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
}

public class SerReceptionFCreateDto
{
    public string? ReceptionFNo { get; set; }
    public string? DealerCode { get; set; }
    public int CusID { get; set; }
    public int CarID { get; set; }
    public int Km { get; set; }
    public string? FuelLevel { get; set; }
    public string? CusRequest { get; set; }
    public string? BackRepairStatus { get; set; }
    public string? LevelOfInspection { get; set; }
    public string? PlateNo { get; set; }
    public string? ModelName { get; set; }
    public string? Frameno { get; set; }
    public string? CusName { get; set; }
    public string? CusMobile { get; set; }
    public string? Remark { get; set; }
    public string? ReceptionFStatus { get; set; }
    public string? RONo { get; set; }
}

public class SerCarWarrantyDateItemDto
{
    public string? FrameNo { get; set; }
    public string? WarrantyRegistrationDate { get; set; }
    public string? WarrantyExpiresDate { get; set; }
    public string? CusConfirmedWarrantyDate { get; set; }
}

public class SerCarWarrantyDateBatchDto
{
    public List<SerCarWarrantyDateItemDto>? Lst_Ser_Car { get; set; }
}

public interface ISerMstFilePathVideoService
{
    Task<SerPagedData<object>> SearchAsync(string? code, string? name, string? flagActive, int pageIndex, int pageSize);
    Task<List<object>> GetAllActiveAsync();
    Task<SerApiResult<object>> GetByCodeAsync(string? code);
    Task<SerApiResult<object>> CreateAsync(SerMstFilePathVideoDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerMstFilePathVideoDto? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(string? code);
    Task<byte[]> ExportCsvAsync(string? code, string? name, string? flagActive);
}

public class SerMstFilePathVideoService(AppDbContext db) : ISerMstFilePathVideoService
{
    private static object Project(SerMstFilePathVideo x) => new
    {
        x.Id, x.FilePathVideoCode, x.FilePathVideoName, x.Remark, x.FlagActive,
        x.FilePathVideo, x.FilePathAvatar, x.FileFullPathAvatar, x.IdxView,
        x.LogLUDateTime, x.LogLUBy
    };

    private IQueryable<SerMstFilePathVideo> BuildQuery(string? code, string? name, string? flagActive)
    {
        var q = db.SerMstFilePathVideos.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(code))
        {
            var pat = SerDebitPaymentCore.LikePattern(code);
            q = q.Where(x => EF.Functions.Like(x.FilePathVideoCode, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(name))
        {
            var pat = SerDebitPaymentCore.LikePattern(name);
            q = q.Where(x => EF.Functions.Like(x.FilePathVideoName, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? code, string? name, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 20;
        if (pageIndex < 0) pageIndex = 0;
        var q = BuildQuery(code, name, flagActive);
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.IdxView).ThenBy(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<List<object>> GetAllActiveAsync()
        => (await db.SerMstFilePathVideos.AsNoTracking().Where(x => x.FlagActive == "1").OrderBy(x => x.IdxView).ToListAsync()).Select(Project).ToList();

    public async Task<SerApiResult<object>> GetByCodeAsync(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return new(false, 400, "ErrCarSv.Ser_Mst_FilePathVideo_Create_InvalidFilePathVideoCode", "FilePathVideoCode không được trống.", null);
        var c = code.Trim().ToUpperInvariant();
        var row = await db.SerMstFilePathVideos.AsNoTracking().FirstOrDefaultAsync(x => x.FilePathVideoCode == c);
        if (row == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_FilePathVideo_CheckDB_FilePathVideNotFound", $"Không tìm thấy video '{c}'.", null);
        return new(true, 200, "0", "OK", Project(row));
    }

    public async Task<SerApiResult<object>> CreateAsync(SerMstFilePathVideoDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Mst_FilePathVideo_Create_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.FilePathVideoCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_FilePathVideo_Update_InvalidFilePathVideoCode", "FilePathVideoCode không được trống.", null);
        if (rq.IdxView.HasValue && rq.IdxView.Value <= 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_FilePathVideo_Update_IdxViewIsEmpty", "IdxView phải lớn hơn 0.", null);
        if (string.IsNullOrWhiteSpace(rq.FilePathVideoName))
            return new(false, 400, "ErrCarSv.Ser_Mst_FilePathVideo_Create_InvalidFilePathVideoName", "FilePathVideoName không được trống.", null);
        if (!rq.IdxView.HasValue || rq.IdxView.Value <= 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_FilePathVideo_Create_IdxViewIsEmpty", "IdxView phải lớn hơn 0.", null);

        var code = rq.FilePathVideoCode.Trim().ToUpperInvariant();
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            if (await db.SerMstFilePathVideos.AnyAsync(x => x.FilePathVideoCode == code))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_Mst_FilePathVideo_Create_FilePathVideoCodeExist", $"Mã video '{code}' đã tồn tại.", null);
            }
            if (await db.SerMstFilePathVideos.AnyAsync(x => x.IdxView == rq.IdxView.Value))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_Mst_FilePathVideo_Create_IdxViewExist", $"Thứ tự hiển thị {rq.IdxView.Value} đã tồn tại.", null);
            }

            var entity = new SerMstFilePathVideo
            {
                FilePathVideoCode = code,
                FilePathVideoName = rq.FilePathVideoName.Trim(),
                Remark = rq.Remark?.Trim(),
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                FilePathVideo = rq.FilePathVideo?.Trim(),
                FilePathAvatar = rq.FilePathAvatar?.Trim(),
                FileFullPathAvatar = rq.FileFullPathAvatar?.Trim() ?? rq.FilePathAvatar?.Trim(),
                IdxView = rq.IdxView.Value,
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            };
            db.SerMstFilePathVideos.Add(entity);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", Project(entity));
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerMstFilePathVideoDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Mst_FilePathVideo_Update_InvalidFilePathVideo", "Dữ liệu đầu vào không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.FilePathVideoCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_FilePathVideo_Update_InvalidFilePathVideoCode", "FilePathVideoCode không được trống.", null);
        if (rq.IdxView.HasValue && rq.IdxView.Value <= 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_FilePathVideo_Update_IdxViewIsEmpty", "IdxView phải lớn hơn 0.", null);

        var code = rq.FilePathVideoCode.Trim().ToUpperInvariant();
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var entity = await db.SerMstFilePathVideos.FirstOrDefaultAsync(x => x.FilePathVideoCode == code);
            if (entity == null)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErrCarSv.Ser_Mst_FilePathVideo_CheckDB_FilePathVideNotFound", $"Không tìm thấy video '{code}'.", null);
            }
            if (rq.IdxView.HasValue && rq.IdxView.Value > 0 && rq.IdxView.Value != entity.IdxView)
            {
                if (await db.SerMstFilePathVideos.AnyAsync(x => x.IdxView == rq.IdxView.Value && x.Id != entity.Id))
                {
                    await tx.RollbackAsync();
                    return new(false, 409, "ErrCarSv.Ser_Mst_FilePathVideo_Update_ExistIdxView", $"Thứ tự hiển thị {rq.IdxView.Value} đã tồn tại.", null);
                }
                entity.IdxView = rq.IdxView.Value;
            }
            if (!string.IsNullOrWhiteSpace(rq.FilePathVideoName)) entity.FilePathVideoName = rq.FilePathVideoName.Trim();
            if (rq.Remark != null) entity.Remark = rq.Remark.Trim();
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
            if (rq.FilePathVideo != null) entity.FilePathVideo = rq.FilePathVideo.Trim();
            if (rq.FilePathAvatar != null) entity.FilePathAvatar = rq.FilePathAvatar.Trim();
            if (rq.FileFullPathAvatar != null) entity.FileFullPathAvatar = rq.FileFullPathAvatar.Trim();
            entity.LogLUDateTime = DateTime.Now;
            entity.LogLUBy = actor;

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", Project(entity));
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> DeleteAsync(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return new(false, 400, "ErrCarSv.Ser_Mst_FilePathVideo_Create_InvalidFilePathVideoCode", "FilePathVideoCode không được trống.", null);
        var c = code.Trim().ToUpperInvariant();
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var entity = await db.SerMstFilePathVideos.FirstOrDefaultAsync(x => x.FilePathVideoCode == c);
            if (entity == null)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErrCarSv.Ser_Mst_FilePathVideo_CheckDB_FilePathVideNotFound", $"Không tìm thấy video '{c}'.", null);
            }
            db.SerMstFilePathVideos.Remove(entity);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { deleted = c });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<byte[]> ExportCsvAsync(string? code, string? name, string? flagActive)
    {
        var rows = await BuildQuery(code, name, flagActive).OrderBy(x => x.IdxView).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("FilePathVideoCode,FilePathVideoName,IdxView,FlagActive,FilePathVideo,FilePathAvatar,Remark");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                SerCustomerCareHelper.CsvCell(r.FilePathVideoCode), SerCustomerCareHelper.CsvCell(r.FilePathVideoName),
                r.IdxView, SerCustomerCareHelper.CsvCell(r.FlagActive), SerCustomerCareHelper.CsvCell(r.FilePathVideo),
                SerCustomerCareHelper.CsvCell(r.FilePathAvatar), SerCustomerCareHelper.CsvCell(r.Remark)));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}

public interface ISerMstModelAudImageService
{
    Task<SerPagedData<object>> SearchAsync(string? receptionFAudType, string? modelCode, int pageIndex, int pageSize);
    Task<List<object>> GetAllActiveAsync();
    Task<SerApiResult<object>> GetDetailAsync(string? receptionFAudType, string? modelCode);
    Task<SerApiResult<object>> CreateAsync(SerMstModelAudImageDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerMstModelAudImageDto? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(string? receptionFAudType, string? modelCode);
    Task<byte[]> ExportCsvAsync(string? receptionFAudType, string? modelCode);
}

public class SerMstModelAudImageService(AppDbContext db) : ISerMstModelAudImageService
{
    private static object Project(SerMstModelAudImage x) => new
    {
        x.Id, x.ReceptionFAudType, x.ModelCode, x.FilePath, x.Remark, x.FlagActive, x.LogLUDateTime, x.LogLUBy
    };

    private IQueryable<SerMstModelAudImage> BuildQuery(string? receptionFAudType, string? modelCode)
    {
        var q = db.SerMstModelAudImages.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(receptionFAudType))
        {
            var t = receptionFAudType.Trim().ToUpperInvariant();
            q = q.Where(x => x.ReceptionFAudType == t);
        }
        if (!string.IsNullOrWhiteSpace(modelCode))
        {
            var m = modelCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.ModelCode == m);
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? receptionFAudType, string? modelCode, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 20;
        if (pageIndex < 0) pageIndex = 0;
        var q = BuildQuery(receptionFAudType, modelCode);
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.ModelCode).ThenBy(x => x.ReceptionFAudType).Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<List<object>> GetAllActiveAsync()
        => (await db.SerMstModelAudImages.AsNoTracking().Where(x => x.FlagActive == "1").OrderBy(x => x.ModelCode).ToListAsync()).Select(Project).ToList();

    public async Task<SerApiResult<object>> GetDetailAsync(string? receptionFAudType, string? modelCode)
    {
        if (string.IsNullOrWhiteSpace(receptionFAudType))
            return new(false, 400, "ErrCarSv.Ser_Mst_ModelAudImage_Create_InvalidReceptionFAudType", "ReceptionFAudType không được trống.", null);
        if (string.IsNullOrWhiteSpace(modelCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_ModelAudImage_Add_InvalidModelCode", "ModelCode không được trống.", null);
        var t = receptionFAudType.Trim().ToUpperInvariant();
        var m = modelCode.Trim().ToUpperInvariant();
        var row = await db.SerMstModelAudImages.AsNoTracking().FirstOrDefaultAsync(x => x.ReceptionFAudType == t && x.ModelCode == m);
        if (row == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_ModelAudImage_CheckDB_ModelAudImageNotFound", $"Không tìm thấy ảnh mẫu {m}/{t}.", null);
        return new(true, 200, "0", "OK", Project(row));
    }

    public async Task<SerApiResult<object>> CreateAsync(SerMstModelAudImageDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Mst_ModelAudImage_Create_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.ReceptionFAudType))
            return new(false, 400, "ErrCarSv.Ser_Mst_ModelAudImage_Create_InvalidReceptionFAudType", "ReceptionFAudType không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.ModelCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_ModelAudImage_Add_InvalidModelCode", "ModelCode không được trống.", null);

        var t = rq.ReceptionFAudType.Trim().ToUpperInvariant();
        var m = rq.ModelCode.Trim().ToUpperInvariant();
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            if (await db.SerMstModelAudImages.AnyAsync(x => x.ReceptionFAudType == t && x.ModelCode == m))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_Mst_ModelAudImage_Create_ReceptionFAudTypeExist", $"Ảnh kiểm tra {m}/{t} đã tồn tại.", null);
            }
            var entity = new SerMstModelAudImage
            {
                ReceptionFAudType = t,
                ModelCode = m,
                FilePath = rq.FilePath?.Trim(),
                Remark = rq.Remark?.Trim(),
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            };
            db.SerMstModelAudImages.Add(entity);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", Project(entity));
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerMstModelAudImageDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Mst_ModelAudImage_Update", "Dữ liệu đầu vào không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.ReceptionFAudType))
            return new(false, 400, "ErrCarSv.Ser_Mst_ModelAudImage_Update_InvalidReceptionFAudType", "ReceptionFAudType không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.ModelCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_ModelAudImage_Update_InvalidModelCode", "ModelCode không được trống.", null);

        var t = rq.ReceptionFAudType.Trim().ToUpperInvariant();
        var m = rq.ModelCode.Trim().ToUpperInvariant();
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var entity = await db.SerMstModelAudImages.FirstOrDefaultAsync(x => x.ReceptionFAudType == t && x.ModelCode == m);
            if (entity == null)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErrCarSv.Ser_Mst_ModelAudImage_CheckDB_ModelAudImageNotFound", $"Không tìm thấy ảnh mẫu {m}/{t}.", null);
            }
            if (rq.FilePath != null) entity.FilePath = rq.FilePath.Trim();
            if (rq.Remark != null) entity.Remark = rq.Remark.Trim();
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
            entity.LogLUDateTime = DateTime.Now;
            entity.LogLUBy = actor;

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", Project(entity));
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> DeleteAsync(string? receptionFAudType, string? modelCode)
    {
        if (string.IsNullOrWhiteSpace(receptionFAudType))
            return new(false, 400, "ErrCarSv.Ser_Mst_ModelAudImage_Delete_InvalidReceptionFAudType", "ReceptionFAudType không được trống.", null);
        if (string.IsNullOrWhiteSpace(modelCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_ModelAudImage_Add_InvalidModelCode", "ModelCode không được trống.", null);

        var t = receptionFAudType.Trim().ToUpperInvariant();
        var m = modelCode.Trim().ToUpperInvariant();
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var entity = await db.SerMstModelAudImages.FirstOrDefaultAsync(x => x.ReceptionFAudType == t && x.ModelCode == m);
            if (entity == null)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErrCarSv.Ser_Mst_ModelAudImage_CheckDB_ModelAudImageNotFound", $"Không tìm thấy ảnh mẫu {m}/{t}.", null);
            }
            db.SerMstModelAudImages.Remove(entity);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { receptionFAudType = t, modelCode = m });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<byte[]> ExportCsvAsync(string? receptionFAudType, string? modelCode)
    {
        var rows = await BuildQuery(receptionFAudType, modelCode).OrderBy(x => x.ModelCode).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("ReceptionFAudType,ModelCode,FilePath,FlagActive,Remark");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                SerCustomerCareHelper.CsvCell(r.ReceptionFAudType), SerCustomerCareHelper.CsvCell(r.ModelCode),
                SerCustomerCareHelper.CsvCell(r.FilePath), SerCustomerCareHelper.CsvCell(r.FlagActive),
                SerCustomerCareHelper.CsvCell(r.Remark)));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}

public interface ISerReceptionFService
{
    Task<SerPagedData<object>> SearchAsync(string? receptionFNo, string? dealerCode, string? plateNo, string? cusName, string? status, bool dealerExact, int pageIndex, int pageSize, DateTime? createdDateTimeFrom = null, DateTime? createdDateTimeTo = null);
    Task<SerApiResult<object>> GetROForCreateDLAsync(string? receptionFNo, string? dealerCode);
    Task<SerApiResult<object>> CreateDLAsync(SerReceptionFCreateDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> DeleteDLAsync(string? receptionFNo, string? dealerCode);
    Task<SerApiResult<object>> PrintAsync(string? receptionFNo, string? dealerCode, bool dealerExact);
    Task<byte[]> ExportCsvAsync(string? receptionFNo, string? dealerCode, string? plateNo, string? cusName, string? status, bool dealerExact, DateTime? createdDateTimeFrom = null, DateTime? createdDateTimeTo = null);
}

public class SerReceptionFService(AppDbContext db) : ISerReceptionFService
{
    private static object Project(SerReceptionF x) => new
    {
        x.Id, x.ReceptionFNo, x.CreatedDateTime, x.CreatedBy, x.Remark, x.ReceptionFStatus, x.ReceptionFStatusName,
        x.CusID, x.CarID, x.Km, x.FuelLevel, x.CusRequest, x.DealerCode, x.DeliveryDateTime, x.DeliveryBy,
        x.AppStatus, x.BackRepairStatus, x.WarrantlyStatus, x.InsuaranceStatus, x.BodyPaintFilePath, x.AppId,
        x.CardNo, x.MemberNo, x.CardType, x.RemarkErrOrther, x.LevelOfInspection, x.PlateNo, x.TradeMarkCode,
        x.TradeMarkName, x.ModelID, x.ModelName, x.ColorCode, x.Frameno, x.EngineNo, x.ProductYear, x.OwnerName,
        x.CusName, x.CusAddress, x.CusTel, x.CusMobile, x.RONo, x.md_DistrictCode, x.md_DistrictName,
        x.mp_ProvinceCode, x.mp_ProvinceName, x.mstd_DealerCode, x.mstd_DealerName
    };

    private IQueryable<SerReceptionF> BuildQuery(string? receptionFNo, string? dealerCode, string? plateNo, string? cusName, string? status, bool dealerExact, DateTime? createdDateTimeFrom, DateTime? createdDateTimeTo)
    {
        var q = db.SerReceptionFs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = dealerExact ? q.Where(x => x.DealerCode == dc) : q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(receptionFNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(receptionFNo);
            q = q.Where(x => EF.Functions.Like(x.ReceptionFNo, pat, "\\"));
        }
        if (createdDateTimeFrom.HasValue)
            q = q.Where(x => x.CreatedDateTime >= createdDateTimeFrom.Value.Date);
        if (createdDateTimeTo.HasValue)
            q = q.Where(x => x.CreatedDateTime <= createdDateTimeTo.Value.Date.AddDays(1).AddTicks(-1));
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(x => x.PlateNo != null && EF.Functions.Like(x.PlateNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = SerDebitPaymentCore.LikePattern(cusName);
            q = q.Where(x => x.CusName != null && EF.Functions.Like(x.CusName, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            q = q.Where(x => x.ReceptionFStatus == st);
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? receptionFNo, string? dealerCode, string? plateNo, string? cusName, string? status, bool dealerExact, int pageIndex, int pageSize, DateTime? createdDateTimeFrom = null, DateTime? createdDateTimeTo = null)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var q = BuildQuery(receptionFNo, dealerCode, plateNo, cusName, status, dealerExact, createdDateTimeFrom, createdDateTimeTo);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<SerApiResult<object>> GetROForCreateDLAsync(string? receptionFNo, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(receptionFNo))
            return new(false, 400, "ErrCarSv.SerReceptionF_GetROForCreateDL_ReceptionFNoEmpty", "Số phiếu tiếp nhận (ReceptionFNo) không được trống.", null);
        var no = receptionFNo.Trim().ToUpperInvariant();
        var q = db.SerReceptionFs.AsNoTracking().Where(x => x.ReceptionFNo == no);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        var row = await q.FirstOrDefaultAsync();
        if (row == null)
            return new(false, 404, "ErrCarSv.SerReceptionF_GetROForCreateDL_ReceptionFNoNotFound", $"Không tìm thấy phiếu tiếp nhận {no}.", null);
        if (!string.Equals(row.ReceptionFStatus, "P", StringComparison.OrdinalIgnoreCase))
            return new(false, 400, "ErrCarSv.SerReceptionF_GetROForCreateDL_InvalidReceptionFStatus", $"Phiếu tiếp nhận {no} không ở trạng thái Tiếp nhận (P).", null);
        if (!string.IsNullOrWhiteSpace(row.RONo))
            return new(false, 409, "ErrCarSv.SerReceptionF_GetROForCreateDL_ReceptionFNoExistRONO", $"Phiếu tiếp nhận {no} đã tạo RO '{row.RONo}'.", null);

        return new(true, 200, "0", "OK", new
        {
            Ser_RO = new
            {
                row.ReceptionFNo,
                IsReRepair = row.BackRepairStatus ?? "0",
                row.CusID,
                row.CarID,
                row.CusRequest,
                row.Km,
                row.MemberNo,
                row.LevelOfInspection,
                row.PlateNo,
                row.CusName
            }
        });
    }

    public async Task<SerApiResult<object>> CreateDLAsync(SerReceptionFCreateDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.ReceptionFNo))
            return new(false, 400, "ErrCarSv.SerReceptionF_GetROForCreateDL_ReceptionFNoEmpty", "ReceptionFNo không được trống.", null);
        var dealer = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        if (string.IsNullOrWhiteSpace(dealer)) dealer = "VNN054";
        var no = rq.ReceptionFNo.Trim().ToUpperInvariant();

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            if (await db.SerReceptionFs.AnyAsync(x => x.DealerCode == dealer && x.ReceptionFNo == no))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_ReceptionF_CheckDB_ReceptionFNoExist", $"Phiếu tiếp nhận {no} đã tồn tại.", null);
            }
            var st = string.IsNullOrWhiteSpace(rq.ReceptionFStatus) ? "P" : rq.ReceptionFStatus.Trim().ToUpperInvariant();
            var entity = new SerReceptionF
            {
                ReceptionFNo = no,
                DealerCode = dealer,
                mstd_DealerCode = dealer,
                ReceptionFStatus = st,
                ReceptionFStatusName = st == "A" ? "Giao xe" : "Tiếp nhận",
                CusID = rq.CusID,
                CarID = rq.CarID,
                Km = rq.Km,
                FuelLevel = rq.FuelLevel?.Trim(),
                CusRequest = rq.CusRequest?.Trim(),
                BackRepairStatus = string.IsNullOrWhiteSpace(rq.BackRepairStatus) ? "0" : rq.BackRepairStatus.Trim(),
                LevelOfInspection = rq.LevelOfInspection?.Trim(),
                PlateNo = rq.PlateNo?.Trim(),
                ModelName = rq.ModelName?.Trim(),
                Frameno = rq.Frameno?.Trim(),
                CusName = rq.CusName?.Trim(),
                CusMobile = rq.CusMobile?.Trim(),
                Remark = rq.Remark?.Trim(),
                RONo = string.IsNullOrWhiteSpace(rq.RONo) ? null : rq.RONo.Trim(),
                CreatedDateTime = DateTime.Now,
                CreatedBy = actor
            };
            db.SerReceptionFs.Add(entity);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", Project(entity));
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> DeleteDLAsync(string? receptionFNo, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(receptionFNo))
            return new(false, 400, "ErrCarSv.SerReceptionFDeleteDL_ReceptionFNoInvalid", "ReceptionFNo không hợp lệ.", null);
        var no = receptionFNo.Trim().ToUpperInvariant();
        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var q = db.SerReceptionFs.Where(x => x.ReceptionFNo == no);
            if (!string.IsNullOrWhiteSpace(dc)) q = q.Where(x => x.DealerCode == dc);
            var row = await q.FirstOrDefaultAsync();
            if (row == null)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErrCarSv.Ser_ReceptionF_CheckDB_ReceptionFNoNotFound", $"Không tìm thấy phiếu tiếp nhận {no}.", null);
            }
            if (!string.IsNullOrWhiteSpace(row.RONo))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErrCarSv.Ser_ReceptionF_DeleteX_ExistRONotDelete", $"Phiếu tiếp nhận {no} đã lập RO '{row.RONo}', không được xóa.", null);
            }
            db.SerReceptionFs.Remove(row);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { deleted = no });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> PrintAsync(string? receptionFNo, string? dealerCode, bool dealerExact)
    {
        if (string.IsNullOrWhiteSpace(receptionFNo))
            return new(false, 400, "ErrCarSv.SerReceptionF_GetROForCreateDL_ReceptionFNoEmpty", "ReceptionFNo không được trống.", null);
        var no = receptionFNo.Trim().ToUpperInvariant();
        var q = db.SerReceptionFs.AsNoTracking()
            .Include(x => x.Details)
            .Include(x => x.AttachFiles)
            .Where(x => x.ReceptionFNo == no);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        var row = await q.FirstOrDefaultAsync();
        if (row == null)
            return new(false, 404, "ErrCarSv.Ser_ReceptionF_CheckDB_ReceptionFNoNotFound", $"Không tìm thấy phiếu tiếp nhận {no}.", null);

        return new(true, 200, "0", "OK", new
        {
            Header = Project(row),
            Lst_Ser_ReceptionFDtl = row.Details.Select(d => new
            {
                d.Id, d.ReceptionFNo, d.ReceptionFAudCode, d.ReceptionFAudType, d.Remark,
                d.ReceptionFStatusDtl, d.ReceptionAudStatus, d.DeliveryAudStatus
            }).ToList(),
            Lst_Ser_ReceptionFAttachFile = row.AttachFiles.Select(a => new
            {
                a.Id, a.FileIndex, a.ReceptionFNo, a.ReceptionFilePath, a.ReceptionFileName, a.ReceptionFileType, a.Remark
            }).ToList()
        });
    }

    public async Task<byte[]> ExportCsvAsync(string? receptionFNo, string? dealerCode, string? plateNo, string? cusName, string? status, bool dealerExact, DateTime? createdDateTimeFrom = null, DateTime? createdDateTimeTo = null)
    {
        var rows = await BuildQuery(receptionFNo, dealerCode, plateNo, cusName, status, dealerExact, createdDateTimeFrom, createdDateTimeTo).OrderByDescending(x => x.Id).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("ReceptionFNo,DealerCode,ReceptionFStatus,PlateNo,CusName,Km,RONo,CreatedDateTime,CusRequest");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                SerCustomerCareHelper.CsvCell(r.ReceptionFNo), SerCustomerCareHelper.CsvCell(r.DealerCode),
                SerCustomerCareHelper.CsvCell(r.ReceptionFStatus), SerCustomerCareHelper.CsvCell(r.PlateNo),
                SerCustomerCareHelper.CsvCell(r.CusName), r.Km, SerCustomerCareHelper.CsvCell(r.RONo),
                r.CreatedDateTime.ToString("yyyy-MM-dd HH:mm"), SerCustomerCareHelper.CsvCell(r.CusRequest)));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}

public interface ISerCarUpdateWarrantyDateService
{
    Task<SerPagedData<object>> SearchAsync(string? frameNo, string? plateNo, string? dealerCode, int pageIndex, int pageSize);
    Task<SerApiResult<object>> UpdateHQAsync(SerCarWarrantyDateBatchDto? rq, string actor, bool isImport = false);
    Task<SerApiResult<object>> UpdateDLAsync(SerCarWarrantyDateBatchDto? rq, string? scopedDealer, string actor);
    byte[] ExportTemplateCsv();
}

public class SerCarUpdateWarrantyDateService(AppDbContext db) : ISerCarUpdateWarrantyDateService
{
    public async Task<SerPagedData<object>> SearchAsync(string? frameNo, string? plateNo, string? dealerCode, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 20;
        if (pageIndex < 0) pageIndex = 0;
        var q = db.Cars.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(frameNo);
            q = q.Where(x => x.Vin != null && EF.Functions.Like(x.Vin, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(x => EF.Functions.Like(x.Plate, pat, "\\"));
        }
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).Select(x => new
        {
            carID = x.Id, x.DealerCode, frameNo = x.Vin, plateNo = x.Plate, modelName = x.Model,
            x.WarrantyRegistrationDate, x.WarrantyExpiresDate, x.CusConfirmedWarrantyDate, x.WarrantyKM,
            x.LogLUDateTime, x.LogLUBy
        }).ToListAsync();
        return new SerPagedData<object>(rows.Cast<object>().ToList(), pageIndex, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<SerApiResult<object>> UpdateHQAsync(SerCarWarrantyDateBatchDto? rq, string actor, bool isImport = false)
    {
        if (rq?.Lst_Ser_Car == null || rq.Lst_Ser_Car.Count == 0)
            return new(false, 400, isImport ? "ErridNCarService.SerCarUpdateWarrantyDate_ImportExcelHQ_InvalidExcelFileEmpty" : "ErridNCarService.SerCarUpdateWarrantyDate_UpdateHQ_InvalidTableDetailNullOrEmpty", "Danh sách xe cập nhật ngày bảo hành không được trống.", null);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var parsed = new List<(string FrameNo, DateTime RegDate, DateTime? ExpDate, DateTime? ConfDate)>();
        foreach (var item in rq.Lst_Ser_Car)
        {
            if (string.IsNullOrWhiteSpace(item.FrameNo))
                return new(false, 400, isImport ? "ErridNCarService.SerCarUpdateWarrantyDate_ImportExcelHQ_InvalidFrameNoNullOrEmpty" : "ErridNCarService.SerCarUpdateWarrantyDate_UpdateHQ_InvalidFrameNoNullOrEmpty", "Số VIN (FrameNo) không được trống.", null);
            var vin = item.FrameNo.Trim().ToUpperInvariant();
            if (!seen.Add(vin))
                return new(false, 400, isImport ? "ErridNCarService.SerCarUpdateWarrantyDate_ImportExcelHQ_InvalidDuplicateFrameNo" : "ErridNCarService.SerCarUpdateWarrantyDate_UpdateHQ_InvalidDuplicateFrameNo", $"Số VIN '{vin}' bị trùng trong danh sách.", null);
            if (string.IsNullOrWhiteSpace(item.WarrantyRegistrationDate))
                return new(false, 400, isImport ? "ErridNCarService.SerCarUpdateWarrantyDate_ImportExcelHQ_InvalidWarrantyRegistrationDateNullOrEmpty" : "ErridNCarService.SerCarUpdateWarrantyDate_UpdateHQ_InvalidWarrantyRegistrationDateNullOrEmpty", "Ngày đăng ký bảo hành không được trống.", null);
            if (!DateTime.TryParse(item.WarrantyRegistrationDate, out var regDt))
                return new(false, 400, isImport ? "ErridNCarService.SerCarUpdateWarrantyDate_ImportExcelHQ_InvalidWarrantyRegistrationDateValue" : "ErridNCarService.SerCarUpdateWarrantyDate_UpdateHQ_InvalidWarrantyRegistrationDateValue", $"Ngày đăng ký bảo hành '{item.WarrantyRegistrationDate}' không hợp lệ.", null);
            if (regDt.Date > DateTime.Today)
                return new(false, 400, isImport ? "ErridNCarService.SerCarUpdateWarrantyDate_ImportExcelHQ_WarrantyRegisDateGreatThanCurrentDate" : "ErridNCarService.SerCarUpdateWarrantyDate_UpdateHQ_InvalidWarrantyRegistrationDateValue", "Ngày đăng ký bảo hành không được lớn hơn ngày hiện tại.", null);

            DateTime? expDt = DateTime.TryParse(item.WarrantyExpiresDate, out var e) ? e : null;
            DateTime? confDt = DateTime.TryParse(item.CusConfirmedWarrantyDate, out var c) ? c : null;
            parsed.Add((vin, regDt.Date, expDt, confDt));
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var updated = new List<object>();
            foreach (var p in parsed)
            {
                var car = await db.Cars.FirstOrDefaultAsync(x => x.Vin == p.FrameNo);
                if (car == null)
                {
                    await tx.RollbackAsync();
                    return new(false, 404, "ErridNCarService.Ser_Car_HTCUpdateWarrantyDate_SerCarNotFound", $"Không tìm thấy xe có số VIN '{p.FrameNo}'.", null);
                }
                if (car.DateBuyCar.HasValue && p.RegDate < car.DateBuyCar.Value.Date)
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErrCarSv.Ser_Car_HTCUpdateWarrantyDate_InvalidWarrantyRegistrationDate", "Ngày đăng ký bảo hành không được nhỏ hơn ngày mua xe.", null);
                }
                car.WarrantyRegistrationDate = p.RegDate;
                car.WarrantyExpiresDate = p.ExpDate ?? p.RegDate.AddYears(3);
                if (p.ConfDate.HasValue) car.CusConfirmedWarrantyDate = p.ConfDate;
                car.LogLUDateTime = DateTime.Now;
                car.LogLUBy = actor;
                updated.Add(new { car.Id, frameNo = car.Vin, car.DealerCode, car.WarrantyRegistrationDate, car.WarrantyExpiresDate, car.CusConfirmedWarrantyDate });
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { updatedCount = updated.Count, items = updated });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> UpdateDLAsync(SerCarWarrantyDateBatchDto? rq, string? scopedDealer, string actor)
    {
        if (rq?.Lst_Ser_Car == null || rq.Lst_Ser_Car.Count == 0)
            return new(false, 400, "ErridNCarService.SerCarUpdateWarrantyDate_UpdateDL_InvalidTableDetailNullOrEmpty", "Danh sách xe cập nhật ngày bảo hành không được trống.", null);

        var dealer = SerDebitPaymentCore.NormalizeDealer(scopedDealer);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var updated = new List<object>();
            foreach (var item in rq.Lst_Ser_Car)
            {
                if (string.IsNullOrWhiteSpace(item.FrameNo))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErridNCarService.SerCarUpdateWarrantyDate_UpdateHQ_InvalidFrameNoNullOrEmpty", "Số VIN (FrameNo) không được trống.", null);
                }
                var vin = item.FrameNo.Trim().ToUpperInvariant();
                var q = db.Cars.Where(x => x.Vin == vin);
                if (!string.IsNullOrWhiteSpace(dealer)) q = q.Where(x => x.DealerCode == dealer);
                var car = await q.FirstOrDefaultAsync();
                if (car == null)
                {
                    await tx.RollbackAsync();
                    return new(false, 404, "ErridNCarService.Ser_Car_HTCUpdateWarrantyDate_SerCarNotFound", $"Không tìm thấy xe có số VIN '{vin}' thuộc đại lý.", null);
                }
                if (!string.IsNullOrWhiteSpace(item.WarrantyRegistrationDate))
                {
                    if (!DateTime.TryParse(item.WarrantyRegistrationDate, out var regDt) || regDt.Date > DateTime.Today)
                    {
                        await tx.RollbackAsync();
                        return new(false, 400, "ErridNCarService.SerCarUpdateWarrantyDate_UpdateHQ_InvalidWarrantyRegistrationDateValue", "Ngày đăng ký bảo hành không hợp lệ.", null);
                    }
                    if (car.DateBuyCar.HasValue && regDt.Date < car.DateBuyCar.Value.Date)
                    {
                        await tx.RollbackAsync();
                        return new(false, 400, "ErrCarSv.Ser_Car_HTCUpdateWarrantyDate_InvalidWarrantyRegistrationDate", "Ngày đăng ký bảo hành không được nhỏ hơn ngày mua xe.", null);
                    }
                    car.WarrantyRegistrationDate = regDt.Date;
                    car.WarrantyExpiresDate = DateTime.TryParse(item.WarrantyExpiresDate, out var e) ? e : regDt.Date.AddYears(3);
                }
                if (DateTime.TryParse(item.CusConfirmedWarrantyDate, out var confDt))
                    car.CusConfirmedWarrantyDate = confDt;
                car.LogLUDateTime = DateTime.Now;
                car.LogLUBy = actor;
                updated.Add(new { car.Id, frameNo = car.Vin, car.DealerCode, car.WarrantyRegistrationDate, car.WarrantyExpiresDate, car.CusConfirmedWarrantyDate });
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { updatedCount = updated.Count, items = updated });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public byte[] ExportTemplateCsv()
        => Encoding.UTF8.GetBytes("FrameNo,WarrantyRegistrationDate,WarrantyExpiresDate,CusConfirmedWarrantyDate\nRLHXXAC0000000001,2026-01-15,2029-01-15,2026-01-15\n");
}
