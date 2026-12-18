using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstServiceDto
{
    public string? SerID { get; set; }
    public string? TypeID { get; set; }
    public string? DealerCode { get; set; }
    public string? SerCode { get; set; }
    public string? SerName { get; set; }
    public string? SerTypeID { get; set; }
    public decimal? StdManHour { get; set; }
    public decimal? Cost { get; set; }
    public decimal? Price { get; set; }
    public decimal? VAT { get; set; }
    public string? Model { get; set; }
    public string? Note { get; set; }
    public string? IsActive { get; set; }
    public string? FlagWarranty { get; set; }
    public decimal? Factor { get; set; }
    public string? ROType { get; set; }
}

public interface ISerMstServiceService
{
    Task<object> GetMetaAsync();
    Task<SerPagedData<object>> SearchAsync(string? serCode, string? serName, string? dealerCode, string? roType, string? isActive, string? flagWarranty, int pageIndex, int pageSize);
    Task<List<object>> GetAllActiveAsync(string? dealerCode);
    Task<SerApiResult<object>> CreateAsync(SerMstServiceDto? dto, string actor, bool isCommonDl = false);
    Task<SerApiResult<object>> UpdateAsync(SerMstServiceDto? dto, string actor, bool isCommonDl = false);
    Task<SerApiResult<object>> DeleteAsync(string serId);
    Task<SerApiResult<object>> ImportAsync(List<SerMstServiceDto>? rows, string actor);
    Task<string> BuildExportCsvAsync(string? serCode, string? serName, string? dealerCode, string? roType, string? isActive);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 SerMSTServiceController.cs (13 actions) &amp; BizCarSv.Service.cs — Ser_MST_Service (21 cột) + Ser_Mst_ServiceType.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMSTServiceController.cs
/// </summary>
public class SerMstServiceService(AppDbContext db) : ISerMstServiceService
{
    private static readonly Regex SafeSerCode = new(@"^[A-Za-z0-9._-]+$", RegexOptions.Compiled);
    private static readonly HashSet<string> ValidROTypes = new(StringComparer.Ordinal) { "BDD", "SCC", "SCD", "SCS", "PDI", "SPK" };

    public async Task<object> GetMetaAsync()
    {
        var types = await db.SerMstServiceTypes.AsNoTracking().OrderBy(t => t.TypeID).ToListAsync();
        return new { serviceTypes = types, roTypes = ValidROTypes.OrderBy(x => x).ToArray() };
    }

    private IQueryable<SerMstService> BuildQuery(string? serCode, string? serName, string? dealerCode, string? roType, string? isActive, string? flagWarranty)
    {
        var q = db.SerMstServices.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(serCode)) { var sc = $"%{serCode.Trim()}%"; q = q.Where(x => EF.Functions.Like(x.SerCode, sc)); }
        if (!string.IsNullOrWhiteSpace(serName)) { var kw = $"%{serName.Trim()}%"; q = q.Where(x => EF.Functions.Like(x.SerName, kw)); }
        if (!string.IsNullOrWhiteSpace(dealerCode)) { var dc = dealerCode.Trim(); q = q.Where(x => x.DealerCode == dc); }
        if (!string.IsNullOrWhiteSpace(roType)) { var rt = roType.Trim(); q = q.Where(x => x.ROType == rt); }
        if (!string.IsNullOrWhiteSpace(isActive)) { var ia = isActive.Trim(); q = q.Where(x => x.IsActive == ia); }
        if (!string.IsNullOrWhiteSpace(flagWarranty)) { var fw = flagWarranty.Trim(); q = q.Where(x => x.FlagWarranty == fw); }
        return q;
    }

    private static object Project(SerMstService s) => new
    {
        s.Id,
        serID = s.SerId,
        s.TypeID,
        s.DealerCode,
        s.SerCode,
        s.SerName,
        s.SerTypeID,
        s.StdManHour,
        s.Cost,
        s.Price,
        s.VAT,
        s.Model,
        s.Note,
        s.IsActive,
        s.FlagWarranty,
        s.FlagActive,
        s.Factor,
        s.ROType,
        s.CreatedDate,
        s.CreatedDTime,
        s.CreatedBy,
        s.LogLUDateTime,
        s.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchAsync(string? serCode, string? serName, string? dealerCode, string? roType, string? isActive, string? flagWarranty, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(serCode, serName, dealerCode, roType, isActive, flagWarranty);
        var total = await q.CountAsync();
        var items = await q.OrderBy(x => x.SerCode).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<List<object>> GetAllActiveAsync(string? dealerCode)
    {
        var items = await BuildQuery(null, null, dealerCode, null, "1", null).AsNoTracking().OrderBy(x => x.SerCode).ToListAsync();
        return items.Select(Project).ToList();
    }

    private SerApiResult<object>? ValidateServiceDto(SerMstServiceDto? dto, bool isUpdate, bool isCommonDl = false)
    {
        var p = isUpdate ? "Ser_MST_Service_Update" : "Ser_MST_Service_Create";
        if (dto == null)
            return new(false, 400, $"ErrCarSv.{p}", "Dữ liệu công việc không hợp lệ.", null);

        if (isUpdate && string.IsNullOrWhiteSpace(dto.SerID))
            return new(false, 400, "ErrCarSv.Ser_Mst_ServiceType_Update_InvalidSerID", "SerID không được trống.", null);

        if (string.IsNullOrWhiteSpace(dto.SerCode))
            return new(false, 400, $"ErrCarSv.{p}_InvalidSerCode", "Mã công việc (SerCode) không được trống.", null);
        if (!SafeSerCode.IsMatch(dto.SerCode.Trim()))
            return new(false, 400, $"ErrCarSv.{p}_SerCodeInvalidCharacters", "Mã công việc không được chứa ký tự đặc biệt.", null);
        if (string.IsNullOrWhiteSpace(dto.SerName))
            return new(false, 400, $"ErrCarSv.{p}_InvalidSerName", "Tên công việc (SerName) không được trống.", null);
        if (!dto.StdManHour.HasValue)
            return new(false, 400, $"ErrCarSv.{p}_InvalidStdManHour", "Giờ định mức (StdManHour) không được trống.", null);
        if (dto.StdManHour.Value < 0)
            return new(false, 400, $"ErrCarSv.{p}_StdManHourNotInteger", "Giờ định mức (StdManHour) không được âm.", null);
        if (!isCommonDl && !dto.Cost.HasValue)
            return new(false, 400, $"ErrCarSv.{p}_InvalidCost", "Giá định mức (Cost) không được trống.", null);
        if (dto.Cost.HasValue && dto.Cost.Value < 0)
            return new(false, 400, $"ErrCarSv.{p}_CostNotInteger", "Giá định mức (Cost) không được âm.", null);
        if (!dto.Price.HasValue)
            return new(false, 400, $"ErrCarSv.{p}_InvalidPrice", "Giá bán (Price) không được trống.", null);
        if (dto.Price.Value < 0)
            return new(false, 400, $"ErrCarSv.{p}_PriceNotInteger", "Giá bán (Price) không được âm.", null);
        if (!dto.VAT.HasValue)
            return new(false, 400, $"ErrCarSv.{p}_InvalidVAT", "Thuế suất VAT không được trống.", null);
        if (dto.VAT.Value < 0 || dto.VAT.Value > 100)
            return new(false, 400, $"ErrCarSv.{p}_VATNotInteger", "Thuế suất VAT phải từ 0 đến 100.", null);
        if (string.IsNullOrWhiteSpace(dto.ROType))
            return new(false, 400, $"ErrCarSv.{p}_ROTypeIsEmpty", "Loại dịch vụ (ROType) không được trống.", null);
        if (!ValidROTypes.Contains(dto.ROType.Trim()))
            return new(false, 400, $"ErrCarSv.{p}_InvalidROType", "Loại dịch vụ (ROType) phải thuộc BDD/SCC/SCD/SCS/PDI/SPK.", null);

        return null;
    }

    public async Task<SerApiResult<object>> CreateAsync(SerMstServiceDto? dto, string actor, bool isCommonDl = false)
    {
        var err = ValidateServiceDto(dto, false, isCommonDl);
        if (err != null) return err;

        var serCode = dto!.SerCode!.Trim();
        var dealerCode = isCommonDl ? "HTC" : (string.IsNullOrWhiteSpace(dto.DealerCode) ? "VNN054" : dto.DealerCode.Trim());
        if (await db.SerMstServices.AnyAsync(x => x.SerCode == serCode))
            return new(false, 400, "ErrCarSv.Ser_MST_Service_Create", $"Mã công việc '{serCode}' đã tồn tại.", null);

        var maxNum = await db.SerMstServices.CountAsync() + 1;
        var serId = string.IsNullOrWhiteSpace(dto.SerID) ? $"SV{maxNum:D3}_{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}" : dto.SerID.Trim();
        var now = DateTime.Now;
        var isAct = string.IsNullOrWhiteSpace(dto.IsActive) ? "1" : dto.IsActive.Trim();

        var entity = new SerMstService
        {
            SerId = serId,
            TypeID = dto.TypeID ?? dto.SerTypeID ?? dto.ROType!.Trim(),
            SerTypeID = dto.SerTypeID ?? dto.TypeID ?? dto.ROType!.Trim(),
            DealerCode = dealerCode,
            SerCode = serCode,
            SerName = dto.SerName!.Trim(),
            StdManHour = dto.StdManHour!.Value,
            Cost = dto.Cost ?? 0m,
            Price = dto.Price!.Value,
            VAT = dto.VAT!.Value,
            Model = dto.Model,
            Note = dto.Note,
            IsActive = isAct,
            FlagActive = isAct,
            FlagWarranty = string.IsNullOrWhiteSpace(dto.FlagWarranty) ? "0" : dto.FlagWarranty.Trim(),
            Factor = dto.Factor ?? 1m,
            ROType = dto.ROType!.Trim(),
            CreatedDate = now,
            CreatedDTime = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor
        };

        db.SerMstServices.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Tạo công việc dịch vụ thành công.", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerMstServiceDto? dto, string actor, bool isCommonDl = false)
    {
        if (dto == null)
            return new(false, 400, "ErrCarSv.Ser_MST_Service_Update", "Dữ liệu công việc không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(dto.SerID))
            return new(false, 400, "ErrCarSv.Ser_Mst_ServiceType_Update_InvalidSerID", "SerID không được trống.", null);

        var sid = dto.SerID.Trim();
        var entity = await db.SerMstServices.FirstOrDefaultAsync(x => x.SerId == sid);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_MST_Service_Update", $"Không tìm thấy công việc SerID={sid}.", null);

        if (entity.FlagWarranty == "1" && !isCommonDl && dto.FlagWarranty == "0")
            return new(false, 400, "ErrCarSv.Ser_MST_Service_Update_SerIsFlagWarranty", "Công việc bảo hành chuẩn HTC không thể bỏ cờ bảo hành.", null);

        // Partial PUT anti-wipe
        var merged = new SerMstServiceDto
        {
            SerID = entity.SerId,
            SerCode = dto.SerCode ?? entity.SerCode,
            SerName = dto.SerName ?? entity.SerName,
            StdManHour = dto.StdManHour ?? entity.StdManHour,
            Cost = dto.Cost ?? entity.Cost,
            Price = dto.Price ?? entity.Price,
            VAT = dto.VAT ?? entity.VAT,
            ROType = dto.ROType ?? entity.ROType ?? "SCC"
        };
        var err = ValidateServiceDto(merged, true, isCommonDl);
        if (err != null) return err;

        var newCode = merged.SerCode!.Trim();
        if (await db.SerMstServices.AnyAsync(x => x.SerCode == newCode && x.Id != entity.Id))
            return new(false, 400, "ErrCarSv.Ser_MST_Service_Update", $"Mã công việc '{newCode}' đã tồn tại.", null);

        entity.SerCode = newCode;
        entity.SerName = merged.SerName!.Trim();
        entity.StdManHour = merged.StdManHour!.Value;
        entity.Cost = merged.Cost!.Value;
        entity.Price = merged.Price!.Value;
        entity.VAT = merged.VAT!.Value;
        entity.ROType = merged.ROType!.Trim();
        if (dto.TypeID != null) entity.TypeID = dto.TypeID;
        if (dto.SerTypeID != null) entity.SerTypeID = dto.SerTypeID;
        if (dto.DealerCode != null) entity.DealerCode = dto.DealerCode.Trim();
        if (dto.Model != null) entity.Model = dto.Model;
        if (dto.Note != null) entity.Note = dto.Note;
        if (dto.IsActive != null) { entity.IsActive = dto.IsActive.Trim(); entity.FlagActive = entity.IsActive; }
        if (dto.FlagWarranty != null) entity.FlagWarranty = dto.FlagWarranty.Trim();
        if (dto.Factor.HasValue) entity.Factor = dto.Factor.Value;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;

        await db.SaveChangesAsync();
        return new(true, 200, "0", "Cập nhật công việc dịch vụ thành công.", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(string serId)
    {
        if (string.IsNullOrWhiteSpace(serId))
            return new(false, 400, "ErrCarSv.Ser_MST_Service_Delete_InvalidSerID", "SerID không được trống.", null);

        var sid = serId.Trim();
        var entity = await db.SerMstServices.FirstOrDefaultAsync(x => x.SerId == sid);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_MST_Service_Delete", $"Không tìm thấy công việc SerID={sid}.", null);
        if (entity.FlagWarranty == "1")
            return new(false, 400, "ErrCarSv.Ser_MST_Service_Delete_SerIsFlagWarranty", "Không thể xóa công việc bảo hành chuẩn HTC.", null);

        var inUse = await db.Lines.AnyAsync(l => l.SerId == sid)
            || await db.SerROWarrantyReportServiceItems.AnyAsync(s => s.SerId == sid)
            || await db.SerAppServiceItems.AnyAsync(a => a.SerID == sid);
        if (inUse)
            return new(false, 400, "ErrCarSv.Ser_MST_Service_Delete", $"Công việc '{entity.SerCode}' đang được sử dụng trong RO/BCBH/Lịch hẹn.", null);

        db.SerMstServices.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", $"Đã xóa công việc {entity.SerCode}.", new { serID = sid, entity.SerCode });
    }

    public async Task<SerApiResult<object>> ImportAsync(List<SerMstServiceDto>? rows, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_MST_Service_Import_InvalidExcelFileEmpty", "Danh sách import công việc rỗng.", null);

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var validRows = new List<SerMstServiceDto>();
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.SerCode) || !SafeSerCode.IsMatch(r.SerCode.Trim()))
                return new(false, 400, "ErrCarSv.Ser_MST_Service_Import_InvalidSerCode", "SerCode không hợp lệ.", null);
            var code = r.SerCode.Trim();
            if (!seen.Add(code))
                return new(false, 400, "ErrCarSv.Ser_MST_Service_Import_InvalidDuplicateSerCode", $"SerCode '{code}' bị trùng lặp trong file.", null);
            if (string.IsNullOrWhiteSpace(r.SerName))
                return new(false, 400, "ErrCarSv.Ser_MST_Service_Import_InvalidSerName", $"SerName của '{code}' không được trống.", null);
            if (!r.StdManHour.HasValue || r.StdManHour.Value < 0)
                return new(false, 400, "ErrCarSv.Ser_MST_Service_Import_InvalidStdManHour", $"StdManHour của '{code}' không hợp lệ.", null);
            if (!r.Cost.HasValue || r.Cost.Value < 0)
                return new(false, 400, "ErrCarSv.Ser_MST_Service_Import_InvalidCost", $"Cost của '{code}' không hợp lệ.", null);
            if (!r.Price.HasValue || r.Price.Value < 0)
                return new(false, 400, "ErrCarSv.Ser_MST_Service_Import_InvalidPrice", $"Price của '{code}' không hợp lệ.", null);
            if (!r.VAT.HasValue || r.VAT.Value < 0 || r.VAT.Value > 100)
                return new(false, 400, "ErrCarSv.Ser_MST_Service_Import_InvalidVAT", $"VAT của '{code}' không hợp lệ.", null);
            if (string.IsNullOrWhiteSpace(r.ROType))
                return new(false, 400, "ErrCarSv.Ser_MST_Service_Import_ROTypeIsEmpty", $"ROType của '{code}' không được trống.", null);
            if (!ValidROTypes.Contains(r.ROType.Trim()))
                return new(false, 400, "ErrCarSv.Ser_MST_Service_Import_InvalidROType", $"ROType của '{code}' không hợp lệ.", null);
            validRows.Add(r);
        }

        int added = 0, updated = 0;
        var now = DateTime.Now;
        foreach (var r in validRows)
        {
            var code = r.SerCode!.Trim();
            var existing = await db.SerMstServices.FirstOrDefaultAsync(x => x.SerCode == code);
            if (existing != null)
            {
                existing.SerName = r.SerName!.Trim();
                existing.StdManHour = r.StdManHour!.Value;
                existing.Cost = r.Cost!.Value;
                existing.Price = r.Price!.Value;
                existing.VAT = r.VAT!.Value;
                existing.ROType = r.ROType!.Trim();
                existing.Model = r.Model ?? existing.Model;
                existing.Note = r.Note ?? existing.Note;
                existing.LogLUDateTime = now;
                existing.LogLUBy = actor;
                updated++;
            }
            else
            {
                db.SerMstServices.Add(new SerMstService
                {
                    SerId = $"SV_{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                    TypeID = r.ROType!.Trim(),
                    SerTypeID = r.ROType!.Trim(),
                    DealerCode = string.IsNullOrWhiteSpace(r.DealerCode) ? "VNN054" : r.DealerCode.Trim(),
                    SerCode = code,
                    SerName = r.SerName!.Trim(),
                    StdManHour = r.StdManHour!.Value,
                    Cost = r.Cost!.Value,
                    Price = r.Price!.Value,
                    VAT = r.VAT!.Value,
                    Model = r.Model,
                    Note = r.Note,
                    ROType = r.ROType!.Trim(),
                    Factor = r.Factor ?? 1m,
                    IsActive = "1",
                    FlagActive = "1",
                    FlagWarranty = "0",
                    CreatedDate = now,
                    CreatedDTime = now,
                    CreatedBy = actor,
                    LogLUDateTime = now,
                    LogLUBy = actor
                });
                added++;
            }
        }
        await db.SaveChangesAsync();
        return new(true, 200, "0", $"Import thành công: thêm {added}, cập nhật {updated}.", new { added, updated, total = validRows.Count });
    }

    public async Task<string> BuildExportCsvAsync(string? serCode, string? serName, string? dealerCode, string? roType, string? isActive)
    {
        var list = await BuildQuery(serCode, serName, dealerCode, roType, isActive, null).OrderBy(x => x.SerCode).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("SerID,SerCode,SerName,DealerCode,ROType,StdManHour,Cost,Price,VAT,Model,FlagWarranty,IsActive,Note");
        foreach (var s in list)
            sb.AppendLine($"{Csv(s.SerId)},{Csv(s.SerCode)},{Csv(s.SerName)},{Csv(s.DealerCode)},{Csv(s.ROType)},{s.StdManHour},{s.Cost},{s.Price},{s.VAT},{Csv(s.Model)},{Csv(s.FlagWarranty)},{Csv(s.IsActive)},{Csv(s.Note)}");
        return sb.ToString();
    }

    public string BuildTemplateCsv()
        => "SerCode,SerName,ROType,StdManHour,Cost,Price,VAT,Model,Note\nBDD30K,Bảo dưỡng cấp 30.000km,BDD,2.0,400000,680000,10,Accent/Tucson,Mẫu import\n";

    private static string Csv(string? v) => $"\"{(v ?? "").Replace("\"", "\"\"")}\"";
}
