using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class TSTMstPartDto
{
    public string? TSTPartCode { get; set; }
    public string? VieName { get; set; }
    public string? VieNameHTC { get; set; }
    public string? EngName { get; set; }
    public string? Unit { get; set; }
    public string? TSTUnit { get; set; }
    public decimal? TSTPrice { get; set; }
    public decimal? TSTPriceBefore { get; set; }
    public decimal? TSTCost { get; set; }
    public decimal? TSTWarrantyPrice { get; set; }
    public decimal? VAT { get; set; }
    public decimal? MinOrderQuantity { get; set; }
    public DateTime? DateEffect { get; set; }
    public string? TypeCode { get; set; }
    public string? GroupCode { get; set; }
    public string? Remark { get; set; }
}

public class TSTMstPartUpdateRequest
{
    public List<TSTMstPartDto>? Lst_TST_Mst_Part { get; set; }
}

public class TSTMstPartDealerItemDto
{
    public int? PartID { get; set; }
    public string? PartCode { get; set; }
    public string? VieName { get; set; }
    public string? DealerCode { get; set; }
}

public class TSTMstPartHtvUpdateRequest
{
    public List<TSTMstPartDealerItemDto>? Lst_TST_Mst_Part_UpdatePartDealer { get; set; }
}

public interface ITSTMstPartService
{
    Task<SerPagedData<object>> SearchAsync(string? tstPartCode, string? tstPartName, string? groupCode, string? typeCode, int pageIndex, int pageSize);
    Task<SerApiResult<object>> UpdateAsync(TSTMstPartUpdateRequest? rq, string actor);
    Task<SerApiResult<object>> HTVUpdateForDealerOnlyPartNameAsync(TSTMstPartHtvUpdateRequest? rq, string actor);
    Task<SerApiResult<object>> ImportAsync(List<TSTMstPartDto>? rows, string actor);
    byte[] ExportTemplateCsv();
    Task<byte[]> ExportCsvAsync(string? tstPartCode, string? tstPartName, string? groupCode, string? typeCode);
}

/// <summary>
/// Port 1:1 TSTMstPartController.cs (7 actions) — Quản lý phụ tùng chính hãng TST (TST_Mst_Part).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/TSTMstPartController.cs
/// </summary>
public class TSTMstPartService(AppDbContext db) : ITSTMstPartService
{
    private static object Project(TSTMstPart x) => new
    {
        x.Id,
        x.TSTPartCode,
        x.TSTPrice,
        x.TSTPriceBefore,
        x.LUDTime,
        x.LUBy,
        x.VieName,
        x.VAT,
        x.Unit,
        x.DateEffect,
        x.TSTCost,
        x.VieNameHTC,
        x.TSTWarrantyPrice,
        x.TypeCode,
        x.TypeName,
        x.GroupCode,
        x.GroupName,
        x.UpdateDateTime,
        x.UpdateBy,
        x.MinOrderQuantity,
        x.Remark,
        x.EngName,
        x.TSTUnit
    };

    private IQueryable<TSTMstPart> BuildQuery(string? tstPartCode, string? tstPartName, string? groupCode, string? typeCode)
    {
        var q = db.TSTMstParts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(tstPartCode))
        {
            var code = tstPartCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.TSTPartCode == code);
        }
        if (!string.IsNullOrWhiteSpace(tstPartName))
        {
            var pat = SerDebitPaymentCore.LikePattern(tstPartName);
            q = q.Where(x => EF.Functions.Like(x.VieName, pat, "\\")
                || (x.VieNameHTC != null && EF.Functions.Like(x.VieNameHTC, pat, "\\"))
                || (x.EngName != null && EF.Functions.Like(x.EngName, pat, "\\")));
        }
        if (!string.IsNullOrWhiteSpace(groupCode))
        {
            var gc = groupCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.GroupCode == gc);
        }
        if (!string.IsNullOrWhiteSpace(typeCode))
        {
            var tc = typeCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.TypeCode == tc);
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? tstPartCode, string? tstPartName, string? groupCode, string? typeCode, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(tstPartCode, tstPartName, groupCode, typeCode);
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.TSTPartCode).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var typeMap = await db.TSTMstPartTypes.AsNoTracking().ToDictionaryAsync(t => t.TypeCode, t => t.TypeName, StringComparer.OrdinalIgnoreCase);
        var groupMap = await db.TSTMstPartGroups.AsNoTracking().ToDictionaryAsync(g => g.GroupCode, g => g.GroupName, StringComparer.OrdinalIgnoreCase);
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.TypeName) && !string.IsNullOrWhiteSpace(r.TypeCode) && typeMap.TryGetValue(r.TypeCode, out var tn))
                r.TypeName = tn;
            if (string.IsNullOrWhiteSpace(r.GroupName) && !string.IsNullOrWhiteSpace(r.GroupCode) && groupMap.TryGetValue(r.GroupCode, out var gn))
                r.GroupName = gn;
        }
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> UpdateAsync(TSTMstPartUpdateRequest? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.TSTMstPart_Update_InvalidInput", "Input không hợp lệ.", null);
        if (rq.Lst_TST_Mst_Part == null || rq.Lst_TST_Mst_Part.Count == 0)
            return new(false, 400, "ErrCarSv.TSTMstPart_Update_InvalidListInput", "Danh sách phụ tùng TST cần cập nhật không được trống.", null);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var updated = new List<object>();
            var now = DateTime.Now;
            foreach (var dto in rq.Lst_TST_Mst_Part)
            {
                if (string.IsNullOrWhiteSpace(dto.TSTPartCode))
                    throw new SerBizException(400, "ErrCarSv.TST_Mst_Part_HTVUpdate_TSTPartCodeEmpty", "Mã phụ tùng TST không được trống.");
                var code = dto.TSTPartCode.Trim().ToUpperInvariant();
                var entity = await db.TSTMstParts.FirstOrDefaultAsync(x => x.TSTPartCode == code);
                if (entity == null)
                    throw new SerBizException(404, "ErrHTC.CommonAppData_TSTPartCode_NotFound", $"Không tìm thấy phụ tùng TST {code}.");
                if (string.IsNullOrWhiteSpace(dto.VieName))
                    throw new SerBizException(400, "ErrCarSv.TST_Mst_Part_HTVUpdate_VieNameHTCEmpty", "Tên phụ tùng TST không được trống.");

                var newName = dto.VieName.Trim();
                entity.VieName = newName;
                entity.VieNameHTC = !string.IsNullOrWhiteSpace(dto.VieNameHTC) ? dto.VieNameHTC.Trim() : newName;
                if (dto.EngName != null) entity.EngName = dto.EngName.Trim();
                if (dto.Unit != null) entity.Unit = dto.Unit.Trim();
                if (dto.TSTUnit != null) entity.TSTUnit = dto.TSTUnit.Trim();
                if (dto.TSTPrice != null)
                {
                    entity.TSTPriceBefore = entity.TSTPrice;
                    entity.TSTPrice = dto.TSTPrice.Value;
                }
                if (dto.TSTCost != null) entity.TSTCost = dto.TSTCost.Value;
                if (dto.TSTWarrantyPrice != null) entity.TSTWarrantyPrice = dto.TSTWarrantyPrice.Value;
                if (dto.VAT != null) entity.VAT = dto.VAT.Value;
                if (dto.MinOrderQuantity != null) entity.MinOrderQuantity = dto.MinOrderQuantity.Value;
                if (dto.DateEffect != null) entity.DateEffect = dto.DateEffect.Value;
                if (dto.TypeCode != null)
                {
                    entity.TypeCode = dto.TypeCode.Trim().ToUpperInvariant();
                    entity.TypeName = await db.TSTMstPartTypes.AsNoTracking().Where(t => t.TypeCode == entity.TypeCode).Select(t => t.TypeName).FirstOrDefaultAsync() ?? entity.TypeName;
                }
                if (dto.GroupCode != null)
                {
                    entity.GroupCode = dto.GroupCode.Trim().ToUpperInvariant();
                    entity.GroupName = await db.TSTMstPartGroups.AsNoTracking().Where(g => g.GroupCode == entity.GroupCode).Select(g => g.GroupName).FirstOrDefaultAsync() ?? entity.GroupName;
                }
                if (dto.Remark != null) entity.Remark = dto.Remark.Trim();
                entity.LUDTime = now;
                entity.LUBy = actor;
                entity.UpdateDateTime = now;
                entity.UpdateBy = actor;

                // Đồng bộ tên tiếng Việt sang Ser_MST_Part nếu có chênh lệch (theo BizCarSv.Master.cs:58711)
                var dealerParts = await db.Parts.Where(p => p.Code == code && p.Name != newName).ToListAsync();
                foreach (var dp in dealerParts)
                {
                    dp.Name = newName;
                }

                updated.Add(Project(entity));
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { updatedCount = updated.Count, items = updated });
        }
        catch (SerBizException ex)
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

    public async Task<SerApiResult<object>> HTVUpdateForDealerOnlyPartNameAsync(TSTMstPartHtvUpdateRequest? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.TSTMstPart_HTVUpdate_InvalidInput", "Input không hợp lệ.", null);
        if (rq.Lst_TST_Mst_Part_UpdatePartDealer == null || rq.Lst_TST_Mst_Part_UpdatePartDealer.Count == 0)
            return new(false, 400, "ErrCarSv.TSTMstPart_HTVUpdate_InvalidListInput", "Danh sách phụ tùng đại lý cần cập nhật trống.", null);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var count = 0;
            foreach (var row in rq.Lst_TST_Mst_Part_UpdatePartDealer)
            {
                if (row.PartID == null || row.PartID <= 0)
                    throw new SerBizException(400, "ErrCarSv.TST_Mst_Part_HTVUpdateForDealerOnlyPartName_PartIDEmpty", "PartID không được trống.");
                var p = await db.Parts.FirstOrDefaultAsync(x => x.Id == row.PartID.Value);
                if (p == null)
                    throw new SerBizException(404, "ErrCarSv.TST_Mst_Part_HTVUpdateForDealerOnlyPartName_InvalidPartID", $"Không tìm thấy PartID {row.PartID}.");
                if (!string.IsNullOrWhiteSpace(row.VieName))
                {
                    p.Name = row.VieName.Trim();
                    count++;
                }
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { updatedCount = count, updatedBy = actor });
        }
        catch (SerBizException ex)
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

    public async Task<SerApiResult<object>> ImportAsync(List<TSTMstPartDto>? rows, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.TSTMstPartImport_InvalidExcelFileEmpty", "Danh sách import phụ tùng TST trống.", null);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var now = DateTime.Now;
            var imported = new List<object>();

            foreach (var dto in rows)
            {
                if (string.IsNullOrWhiteSpace(dto.TSTPartCode))
                    throw new SerBizException(400, "ErrCarSv.TSTMstPart_Import_TSTPartCodeEmpty", "TSTPartCode không được để trống.");
                if (string.IsNullOrWhiteSpace(dto.VieName))
                    throw new SerBizException(400, "ErrCarSv.TSTMstPart_Import_VieNameEmpty", "VieName không được để trống.");

                var code = dto.TSTPartCode.Trim().ToUpperInvariant();
                if (!seen.Add(code))
                    throw new SerBizException(400, "ErrCarSv.TSTMstPartImport_InvalidDuplicate", $"Mã phụ tùng TST {code} bị trùng trong dữ liệu import.");

                var existing = await db.TSTMstParts.FirstOrDefaultAsync(x => x.TSTPartCode == code);
                if (existing == null)
                {
                    existing = new TSTMstPart
                    {
                        TSTPartCode = code,
                        VieName = dto.VieName.Trim(),
                        VieNameHTC = !string.IsNullOrWhiteSpace(dto.VieNameHTC) ? dto.VieNameHTC.Trim() : dto.VieName.Trim(),
                        EngName = dto.EngName?.Trim(),
                        Unit = dto.Unit?.Trim(),
                        TSTUnit = dto.TSTUnit?.Trim(),
                        TSTPrice = dto.TSTPrice ?? 0m,
                        TSTPriceBefore = dto.TSTPriceBefore ?? 0m,
                        TSTCost = dto.TSTCost ?? 0m,
                        TSTWarrantyPrice = dto.TSTWarrantyPrice ?? 0m,
                        VAT = dto.VAT ?? 10m,
                        MinOrderQuantity = dto.MinOrderQuantity ?? 1m,
                        DateEffect = dto.DateEffect ?? DateTime.Today,
                        TypeCode = dto.TypeCode?.Trim().ToUpperInvariant(),
                        TypeName = !string.IsNullOrWhiteSpace(dto.TypeCode)
                            ? await db.TSTMstPartTypes.AsNoTracking().Where(t => t.TypeCode == dto.TypeCode.Trim().ToUpperInvariant()).Select(t => t.TypeName).FirstOrDefaultAsync()
                            : null,
                        GroupCode = dto.GroupCode?.Trim().ToUpperInvariant(),
                        GroupName = !string.IsNullOrWhiteSpace(dto.GroupCode)
                            ? await db.TSTMstPartGroups.AsNoTracking().Where(g => g.GroupCode == dto.GroupCode.Trim().ToUpperInvariant()).Select(g => g.GroupName).FirstOrDefaultAsync()
                            : null,
                        Remark = dto.Remark?.Trim(),
                        LUDTime = now,
                        LUBy = actor,
                        UpdateDateTime = now,
                        UpdateBy = actor
                    };
                    db.TSTMstParts.Add(existing);
                }
                else
                {
                    existing.VieName = dto.VieName.Trim();
                    if (!string.IsNullOrWhiteSpace(dto.VieNameHTC)) existing.VieNameHTC = dto.VieNameHTC.Trim();
                    if (dto.TSTPrice.HasValue) { existing.TSTPriceBefore = existing.TSTPrice; existing.TSTPrice = dto.TSTPrice.Value; }
                    if (dto.TSTCost.HasValue) existing.TSTCost = dto.TSTCost.Value;
                    if (dto.VAT.HasValue) existing.VAT = dto.VAT.Value;
                    if (dto.TypeCode != null)
                    {
                        existing.TypeCode = dto.TypeCode.Trim().ToUpperInvariant();
                        existing.TypeName = await db.TSTMstPartTypes.AsNoTracking().Where(t => t.TypeCode == existing.TypeCode).Select(t => t.TypeName).FirstOrDefaultAsync() ?? existing.TypeName;
                    }
                    if (dto.GroupCode != null)
                    {
                        existing.GroupCode = dto.GroupCode.Trim().ToUpperInvariant();
                        existing.GroupName = await db.TSTMstPartGroups.AsNoTracking().Where(g => g.GroupCode == existing.GroupCode).Select(g => g.GroupName).FirstOrDefaultAsync() ?? existing.GroupName;
                    }
                    existing.UpdateDateTime = now;
                    existing.UpdateBy = actor;
                }
                imported.Add(Project(existing));
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { importedCount = imported.Count, items = imported });
        }
        catch (SerBizException ex)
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
        var csv = "TSTPartCode,VieName,VieNameHTC,EngName,Unit,TSTUnit,TSTPrice,TSTCost,TSTWarrantyPrice,VAT,TypeCode,GroupCode,MinOrderQuantity,Remark\r\n" +
                  "26300-35505,Loc dau dong co,Loc dau dong co,Oil Filter,Cai,Cai,180000,135000,160000,10,PT_CH,DC,1,Mau\r\n";
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
    }

    public async Task<byte[]> ExportCsvAsync(string? tstPartCode, string? tstPartName, string? groupCode, string? typeCode)
    {
        var rows = await BuildQuery(tstPartCode, tstPartName, groupCode, typeCode).OrderBy(x => x.TSTPartCode).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("TSTPartCode,VieName,VieNameHTC,EngName,Unit,TSTUnit,TSTPrice,TSTPriceBefore,TSTCost,TSTWarrantyPrice,VAT,TypeCode,GroupCode,MinOrderQuantity,Remark");
        foreach (var r in rows)
        {
            var vn = r.VieName.Replace("\"", "\"\"");
            var vnh = (r.VieNameHTC ?? "").Replace("\"", "\"\"");
            var eng = (r.EngName ?? "").Replace("\"", "\"\"");
            var rm = (r.Remark ?? "").Replace("\"", "\"\"");
            sb.AppendLine($"\"{r.TSTPartCode}\",\"{vn}\",\"{vnh}\",\"{eng}\",\"{r.Unit}\",\"{r.TSTUnit}\",{r.TSTPrice},{r.TSTPriceBefore},{r.TSTCost},{r.TSTWarrantyPrice},{r.VAT},\"{r.TypeCode}\",\"{r.GroupCode}\",{r.MinOrderQuantity},\"{rm}\"");
        }
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private sealed class SerBizException(int httpStatus, string errorCode, string message) : Exception(message)
    {
        public int HttpStatus { get; } = httpStatus;
        public string ErrorCode { get; } = errorCode;
    }
}
