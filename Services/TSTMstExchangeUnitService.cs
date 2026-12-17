using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class TSTMstExchangeUnitDto
{
    public string? TSTPartCode { get; set; }
    public string? VieName { get; set; }
    public string? TSTUnit { get; set; }
    public string? DMSUnit { get; set; }
    public decimal? ExchangeRate { get; set; }
}

public interface ITSTMstExchangeUnitService
{
    Task<SerPagedData<object>> SearchAsync(string? tstPartCode, string? vieName, int pageIndex, int pageSize);
    Task<SerApiResult<object>> CreateAsync(TSTMstExchangeUnitDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(TSTMstExchangeUnitDto? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(TSTMstExchangeUnitDto? rq);
    Task<SerApiResult<object>> DeleteMultipleAsync(List<TSTMstExchangeUnitDto>? rows);
    Task<SerApiResult<object>> ImportAsync(List<TSTMstExchangeUnitDto>? rows, string actor);
    Task<SerApiResult<object>> UpdateByExcelAsync(List<TSTMstExchangeUnitDto>? rows, string actor);
    byte[] ExportTemplateCsv();
    Task<byte[]> ExportCsvAsync(string? tstPartCode, string? vieName);
}

/// <summary>
/// Port 1:1 TSTMstExchangeUnitController.cs (9 actions) — Quy đổi đơn vị tính phụ tùng TST (TST_Mst_Exchange_Unit).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/TSTMstExchangeUnitController.cs
/// </summary>
public class TSTMstExchangeUnitService(AppDbContext db) : ITSTMstExchangeUnitService
{
    private static object Project(TSTMstExchangeUnit x) => new
    {
        x.Id,
        x.TSTPartCode,
        x.VieName,
        x.TSTUnit,
        x.DMSUnit,
        x.ExchangeRate,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private IQueryable<TSTMstExchangeUnit> BuildQuery(string? tstPartCode, string? vieName)
    {
        var q = db.TSTMstExchangeUnits.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(tstPartCode))
        {
            var code = tstPartCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.TSTPartCode == code);
        }
        if (!string.IsNullOrWhiteSpace(vieName))
        {
            var pat = SerDebitPaymentCore.LikePattern(vieName);
            q = q.Where(x => EF.Functions.Like(x.VieName, pat, "\\"));
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? tstPartCode, string? vieName, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(tstPartCode, vieName);
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.TSTPartCode).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> CreateAsync(TSTMstExchangeUnitDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Create_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.TSTPartCode))
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Create_TSTPartCodeEmpty", "Mã phụ tùng TST không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.VieName))
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Create_VieNameEmpty", "Tên phụ tùng không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.TSTUnit))
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Create_TSTUnitEmpty", "Đơn vị tính TST không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.DMSUnit))
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Create_DMSUnitEmpty", "Đơn vị tính Đại lý (DMS) không được trống.", null);
        if (rq.ExchangeRate == null)
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Create_ExchangeRateEmpty", "Tỷ lệ quy đổi không được trống.", null);
        if (rq.ExchangeRate.Value <= 0)
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Create_ExchangeRateLessThan0", "Tỷ lệ quy đổi phải lớn hơn 0.", null);
        if (rq.ExchangeRate.Value > 100)
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Create_InvalidExchangeRateMustBeRange0To100", "Tỷ lệ quy đổi phải nằm trong khoảng (0..100].", null);

        var code = rq.TSTPartCode.Trim().ToUpperInvariant();
        if (await db.TSTMstExchangeUnits.AnyAsync(x => x.TSTPartCode == code))
            return new(false, 409, "ErrCarSv.TST_Mst_Exchange_CheckDB_TSTPartCodeExist", $"Mã phụ tùng {code} đã tồn tại quy đổi đơn vị.", null);

        var entity = new TSTMstExchangeUnit
        {
            TSTPartCode = code,
            VieName = rq.VieName.Trim().Replace("'", ""),
            TSTUnit = rq.TSTUnit.Trim(),
            DMSUnit = rq.DMSUnit.Trim(),
            ExchangeRate = rq.ExchangeRate.Value,
            LogLUDateTime = DateTime.Now,
            LogLUBy = actor
        };
        db.TSTMstExchangeUnits.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(TSTMstExchangeUnitDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Update_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.TSTPartCode))
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Update_InvalidTSTPartCode", "Mã phụ tùng TST không được trống.", null);
        if (rq.ExchangeRate != null && rq.ExchangeRate.Value <= 0)
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Update_ExchangeRateLessThan0", "Tỷ lệ quy đổi phải lớn hơn 0.", null);
        if (rq.ExchangeRate != null && rq.ExchangeRate.Value > 100)
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Check_InvalidExchangeRateMustBeRange0To100", "Tỷ lệ quy đổi phải nằm trong khoảng (0..100].", null);

        var code = rq.TSTPartCode.Trim().ToUpperInvariant();
        var entity = await db.TSTMstExchangeUnits.FirstOrDefaultAsync(x => x.TSTPartCode == code);
        if (entity == null)
            return new(false, 404, "ErrCarSv.TST_Mst_Exchange_CheckDB_TSTPartCodeNotFound", $"Không tìm thấy quy đổi đơn vị cho {code}.", null);

        // Partial PUT anti-wipe
        if (rq.VieName != null)
        {
            if (string.IsNullOrWhiteSpace(rq.VieName))
                return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Update_VieNameEmpty", "Tên phụ tùng không được trống.", null);
            entity.VieName = rq.VieName.Trim().Replace("'", "");
        }
        if (rq.TSTUnit != null)
        {
            if (string.IsNullOrWhiteSpace(rq.TSTUnit))
                return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Update_TSTUnitEmpty", "Đơn vị tính TST không được trống.", null);
            entity.TSTUnit = rq.TSTUnit.Trim();
        }
        if (rq.DMSUnit != null)
        {
            if (string.IsNullOrWhiteSpace(rq.DMSUnit))
                return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Update_DMSUnitEmpty", "Đơn vị tính DMS không được trống.", null);
            entity.DMSUnit = rq.DMSUnit.Trim();
        }
        if (rq.ExchangeRate != null)
            entity.ExchangeRate = rq.ExchangeRate.Value;

        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(TSTMstExchangeUnitDto? rq)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Delete_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.TSTPartCode))
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Delete_InvalidTSTPartCode", "Mã phụ tùng TST không được trống.", null);

        var code = rq.TSTPartCode.Trim().ToUpperInvariant();
        var entity = await db.TSTMstExchangeUnits.FirstOrDefaultAsync(x => x.TSTPartCode == code);
        if (entity == null)
            return new(false, 404, "ErrCarSv.TST_Mst_Exchange_CheckDB_TSTPartCodeNotFound", $"Không tìm thấy quy đổi đơn vị cho {code}.", null);

        db.TSTMstExchangeUnits.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { deletedTSTPartCode = code });
    }

    public async Task<SerApiResult<object>> DeleteMultipleAsync(List<TSTMstExchangeUnitDto>? rows)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_DeleteMultiple_InvalidInput", "Danh sách cần xóa trống.", null);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var deleted = new List<string>();
            foreach (var r in rows)
            {
                if (string.IsNullOrWhiteSpace(r.TSTPartCode))
                    throw new ExchangeBizException(400, "ErrCarSv.TST_Mst_Exchange_Unit_DeleteMultiple_TSTPartCodeEmpty", "Mã phụ tùng TST không được trống.");
                var code = r.TSTPartCode.Trim().ToUpperInvariant();
                var entity = await db.TSTMstExchangeUnits.FirstOrDefaultAsync(x => x.TSTPartCode == code);
                if (entity == null)
                    throw new ExchangeBizException(404, "ErrCarSv.TST_Mst_Exchange_CheckDB_TSTPartCodeNotFound", $"Không tìm thấy {code}.");
                db.TSTMstExchangeUnits.Remove(entity);
                deleted.Add(code);
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { deletedCount = deleted.Count, deletedCodes = deleted });
        }
        catch (ExchangeBizException ex)
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            return new(false, ex.HttpStatus, ex.ErrorCode, ex.Message, null);
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public Task<SerApiResult<object>> ImportAsync(List<TSTMstExchangeUnitDto>? rows, string actor)
        => BatchUpsertAsync(rows, actor, updateExistingOnly: false);

    public Task<SerApiResult<object>> UpdateByExcelAsync(List<TSTMstExchangeUnitDto>? rows, string actor)
        => BatchUpsertAsync(rows, actor, updateExistingOnly: true);

    private async Task<SerApiResult<object>> BatchUpsertAsync(List<TSTMstExchangeUnitDto>? rows, string actor, bool updateExistingOnly)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.TST_Mst_Exchange_Unit_Import_InvalidExcelFileEmpty", "Danh sách import trống.", null);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var results = new List<object>();
            var now = DateTime.Now;

            foreach (var r in rows)
            {
                if (string.IsNullOrWhiteSpace(r.TSTPartCode))
                    throw new ExchangeBizException(400, "ErrCarSv.TST_Mst_Exchange_Unit_Import_TSTPartCodeEmpty", "TSTPartCode trống.");
                if (string.IsNullOrWhiteSpace(r.VieName))
                    throw new ExchangeBizException(400, "ErrCarSv.TST_Mst_Exchange_Unit_Import_VieNameEmpty", "VieName trống.");
                if (string.IsNullOrWhiteSpace(r.TSTUnit))
                    throw new ExchangeBizException(400, "ErrCarSv.TST_Mst_Exchange_Unit_Import_TSTUnitEmpty", "TSTUnit trống.");
                if (string.IsNullOrWhiteSpace(r.DMSUnit))
                    throw new ExchangeBizException(400, "ErrCarSv.TST_Mst_Exchange_Unit_Import_DMSUnitEmpty", "DMSUnit trống.");
                if (r.ExchangeRate == null)
                    throw new ExchangeBizException(400, "ErrCarSv.TST_Mst_Exchange_Unit_Import_ExchangeRateEmpty", "ExchangeRate trống.");
                if (r.ExchangeRate.Value <= 0)
                    throw new ExchangeBizException(400, "ErrCarSv.TST_Mst_Exchange_Unit_Import_ExchangeRateLessThan0", "ExchangeRate phải > 0.");
                if (r.ExchangeRate.Value > 100)
                    throw new ExchangeBizException(400, "ErrCarSv.TST_Mst_Exchange_Unit_Import_InvalidExchangeRateMustBeRange0To100", "ExchangeRate phải <= 100.");

                var code = r.TSTPartCode.Trim().ToUpperInvariant();
                if (!seen.Add(code))
                    throw new ExchangeBizException(400, "ErrCarSv.TST_Mst_Exchange_Unit_Import_InvalidDuplicate", $"Mã {code} bị trùng trong danh sách import.");

                var existing = await db.TSTMstExchangeUnits.FirstOrDefaultAsync(x => x.TSTPartCode == code);
                if (updateExistingOnly)
                {
                    if (existing == null)
                        throw new ExchangeBizException(404, "ErrCarSv.TST_Mst_Exchange_CheckDB_TSTPartCodeNotFound", $"Không tìm thấy {code} để cập nhật.");
                    existing.VieName = r.VieName.Trim().Replace("'", "");
                    existing.TSTUnit = r.TSTUnit.Trim();
                    existing.DMSUnit = r.DMSUnit.Trim();
                    existing.ExchangeRate = r.ExchangeRate.Value;
                    existing.LogLUDateTime = now;
                    existing.LogLUBy = actor;
                }
                else
                {
                    if (existing != null)
                        throw new ExchangeBizException(409, "ErrCarSv.TST_Mst_Exchange_CheckDB_TSTPartCodeExist", $"Mã {code} đã tồn tại.");
                    existing = new TSTMstExchangeUnit
                    {
                        TSTPartCode = code,
                        VieName = r.VieName.Trim().Replace("'", ""),
                        TSTUnit = r.TSTUnit.Trim(),
                        DMSUnit = r.DMSUnit.Trim(),
                        ExchangeRate = r.ExchangeRate.Value,
                        LogLUDateTime = now,
                        LogLUBy = actor
                    };
                    db.TSTMstExchangeUnits.Add(existing);
                }
                results.Add(Project(existing));
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { count = results.Count, items = results });
        }
        catch (ExchangeBizException ex)
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            return new(false, ex.HttpStatus, ex.ErrorCode, ex.Message, null);
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public byte[] ExportTemplateCsv()
    {
        var csv = "TSTPartCode,VieName,TSTUnit,DMSUnit,ExchangeRate\r\n" +
                  "28113-H8100,Loc gio dong co Accent,Hop,Cai,10\r\n";
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
    }

    public async Task<byte[]> ExportCsvAsync(string? tstPartCode, string? vieName)
    {
        var rows = await BuildQuery(tstPartCode, vieName).OrderBy(x => x.TSTPartCode).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("TSTPartCode,VieName,TSTUnit,DMSUnit,ExchangeRate,LogLUDateTime,LogLUBy");
        foreach (var r in rows)
        {
            var vn = r.VieName.Replace("\"", "\"\"");
            sb.AppendLine($"\"{r.TSTPartCode}\",\"{vn}\",\"{r.TSTUnit}\",\"{r.DMSUnit}\",{r.ExchangeRate},\"{r.LogLUDateTime:yyyy-MM-dd HH:mm:ss}\",\"{r.LogLUBy}\"");
        }
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private sealed class ExchangeBizException(int httpStatus, string errorCode, string message) : Exception(message)
    {
        public int HttpStatus { get; } = httpStatus;
        public string ErrorCode { get; } = errorCode;
    }
}
