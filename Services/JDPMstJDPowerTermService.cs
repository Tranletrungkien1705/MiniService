using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class JdpTermHeaderDto
{
    public string? JDPTermCode { get; set; }
    public string? JDPTermName { get; set; }
    public DateTime? JDPStartDate { get; set; }
    public DateTime? JPDEndDate { get; set; }
    public string? FlagActive { get; set; }
}

public class JdpTermDtlDto
{
    public string? VIN { get; set; }
}

public class JdpTermRqDto
{
    public JdpTermHeaderDto? JDP_Mst_JDPowerTerm { get; set; }
    public List<JdpTermDtlDto>? Lst_JDP_Mst_JDPowerTermDtl { get; set; }
}

public interface IJDPMstJDPowerTermService
{
    Task<SerPagedData<object>> SearchAsync(string? jdpTermCode, string? flagActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByJDPTermCodeAsync(string? jdpTermCode);
    Task<SerApiResult<object>> CreateHQAsync(JdpTermRqDto? rq, string actor);
    Task<SerApiResult<object>> UpdateHQAsync(JdpTermRqDto? rq, string actor);
    Task<SerApiResult<object>> DeleteHQAsync(string? jdpTermCode);
    SerApiResult<object> ValidateImport(List<JdpTermDtlDto>? rows);
    Task<string> BuildExportCsvAsync(string? jdpTermCode, string? flagActive);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 JDPMstJDPowerTermController.cs (10 actions) &amp; BizCarSv.Master.cs — JDP_Mst_JDPowerTerm + JDP_Mst_JDPowerTermDtl.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\JDPMstJDPowerTermController.cs
/// </summary>
public class JDPMstJDPowerTermService(AppDbContext db) : IJDPMstJDPowerTermService
{
    private IQueryable<JdpMstJDPowerTerm> BuildQuery(string? jdpTermCode, string? flagActive)
    {
        var q = db.JdpMstJDPowerTerms.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(jdpTermCode))
        {
            var pat = $"%{jdpTermCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.JDPTermCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? jdpTermCode, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(jdpTermCode, flagActive);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.CreatedDate)
            .ThenBy(x => x.JDPTermCode)
            .Include(x => x.Details)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var items = rows.Select(t => (object)new
        {
            t.Id,
            t.JDPTermCode,
            t.JDPTermName,
            t.JDPStartDate,
            t.JPDEndDate,
            t.FlagActive,
            t.CreatedDate,
            t.CreatedBy,
            t.LogLUDateTime,
            t.LogLUBy,
            vinCount = t.Details.Count
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByJDPTermCodeAsync(string? jdpTermCode)
    {
        if (string.IsNullOrWhiteSpace(jdpTermCode))
            return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_CheckDB_JDPTermCodeNotFound", "Mã kỳ khảo sát (JDPTermCode) không được trống.", null);

        var code = jdpTermCode.Trim().ToUpperInvariant();
        var t = await db.JdpMstJDPowerTerms.AsNoTracking().Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.JDPTermCode == code);
        if (t == null)
            return new(false, 404, "ErrCarSv.JDP_Mst_JDPowerTerm_CheckDB_JDPTermCodeNotFound", $"Không tìm thấy kỳ khảo sát '{code}'.", null);

        return new(true, 200, "0", "OK", new
        {
            JDP_Mst_JDPowerTerm = new
            {
                t.Id,
                t.JDPTermCode,
                t.JDPTermName,
                t.JDPStartDate,
                t.JPDEndDate,
                t.FlagActive,
                t.CreatedDate,
                t.CreatedBy,
                t.LogLUDateTime,
                t.LogLUBy
            },
            Lst_JDP_Mst_JDPowerTermDtl = t.Details.OrderBy(d => d.Id).Select(d => new
            {
                d.Id,
                d.JDPTermCode,
                d.VIN,
                d.LogLUDateTime,
                d.LogLUBy
            }).ToList()
        });
    }

    public async Task<SerApiResult<object>> CreateHQAsync(JdpTermRqDto? rq, string actor)
    {
        if (rq?.JDP_Mst_JDPowerTerm == null)
            return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Create", "Dữ liệu tạo kỳ khảo sát J.D. Power không hợp lệ.", null);

        var h = rq.JDP_Mst_JDPowerTerm;
        var code = (h.JDPTermCode ?? "").Trim().ToUpperInvariant();
        var name = (h.JDPTermName ?? "").Trim();

        if (code.Length < 4 || code.Length > 25)
            return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Create_InvalidJDPTermCodeLength", "Mã kỳ khảo sát (JDPTermCode) phải từ 4 đến 25 ký tự.", null);

        if (name.Length < 4 || name.Length > 25)
            return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Create_InvalidJDPTermNameLength", "Nội dung kỳ khảo sát (JDPTermName) phải từ 4 đến 25 ký tự.", null);

        if (!h.JDPStartDate.HasValue || !h.JPDEndDate.HasValue || h.JDPStartDate.Value > h.JPDEndDate.Value)
            return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Create_InvalidDate", "Ngày bắt đầu không được lớn hơn ngày kết thúc.", null);

        if (await db.JdpMstJDPowerTerms.AnyAsync(x => x.JDPTermCode == code))
            return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_CheckDB_JDPTermCodeExist", $"Mã kỳ khảo sát '{code}' đã tồn tại.", null);

        if (rq.Lst_JDP_Mst_JDPowerTermDtl == null)
            return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Create_Input_VINTblNotFound", "Không tìm thấy danh sách VIN khảo sát.", null);

        var seenVin = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var dtlEntities = new List<JdpMstJDPowerTermDtl>();
        var now = DateTime.Now;
        foreach (var d in rq.Lst_JDP_Mst_JDPowerTermDtl)
        {
            var vin = (d.VIN ?? "").Trim().ToUpperInvariant();
            if (vin.Length != 17)
                return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Create_Input_VIN_InvalidVINLength", $"Số khung '{vin}' phải đúng 17 ký tự.", null);
            if (!seenVin.Add(vin))
                return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Create_Input_VINDuplicate", $"Trùng số khung '{vin}' trong danh sách.", null);
            dtlEntities.Add(new JdpMstJDPowerTermDtl
            {
                JDPTermCode = code,
                VIN = vin,
                LogLUDateTime = now,
                LogLUBy = actor
            });
        }

        // Biz LIVE L84939-84976: tắt FlagActive các kỳ cũ khi tạo kỳ mới
        var activeTerms = await db.JdpMstJDPowerTerms.Where(x => x.FlagActive == "1").ToListAsync();
        foreach (var old in activeTerms)
        {
            old.FlagActive = "0";
            old.LogLUDateTime = now;
            old.LogLUBy = actor;
        }

        var entity = new JdpMstJDPowerTerm
        {
            JDPTermCode = code,
            JDPTermName = name,
            JDPStartDate = h.JDPStartDate.Value,
            JPDEndDate = h.JPDEndDate.Value,
            FlagActive = "1",
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor,
            Details = dtlEntities
        };

        db.JdpMstJDPowerTerms.Add(entity);
        await db.SaveChangesAsync();
        return await GetByJDPTermCodeAsync(code);
    }

    public async Task<SerApiResult<object>> UpdateHQAsync(JdpTermRqDto? rq, string actor)
    {
        if (rq?.JDP_Mst_JDPowerTerm == null || string.IsNullOrWhiteSpace(rq.JDP_Mst_JDPowerTerm.JDPTermCode))
            return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Update", "Dữ liệu cập nhật kỳ khảo sát không hợp lệ.", null);

        var h = rq.JDP_Mst_JDPowerTerm;
        var code = h.JDPTermCode!.Trim().ToUpperInvariant();
        var entity = await db.JdpMstJDPowerTerms.Include(x => x.Details).FirstOrDefaultAsync(x => x.JDPTermCode == code);
        if (entity == null)
            return new(false, 404, "ErrCarSv.JDP_Mst_JDPowerTerm_CheckDB_JDPTermCodeNotFound", $"Không tìm thấy kỳ khảo sát '{code}'.", null);

        if (h.JDPTermName != null)
        {
            var name = h.JDPTermName.Trim();
            if (name.Length < 4 || name.Length > 25)
                return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Update_InvalidJDPTermNameLength", "Nội dung kỳ khảo sát (JDPTermName) phải từ 4 đến 25 ký tự.", null);
            entity.JDPTermName = name;
        }

        var nextFlagActive = string.IsNullOrWhiteSpace(h.FlagActive) ? entity.FlagActive : h.FlagActive.Trim();
        if (nextFlagActive == "1")
        {
            var otherActive = await db.JdpMstJDPowerTerms.AsNoTracking()
                .AnyAsync(x => x.JDPTermCode != code && x.FlagActive == "1");
            if (otherActive)
                return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Update_ExistJDPActive", "Đã tồn tại kỳ khảo sát J.D. Power khác đang kích hoạt.", null);
        }

        if (h.JDPStartDate.HasValue) entity.JDPStartDate = h.JDPStartDate.Value;
        if (h.JPDEndDate.HasValue) entity.JPDEndDate = h.JPDEndDate.Value;
        if (entity.JDPStartDate > entity.JPDEndDate)
            return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Create_InvalidDate", "Ngày bắt đầu không được lớn hơn ngày kết thúc.", null);

        var now = DateTime.Now;
        // Partial PUT anti-wipe: nếu Lst_JDP_Mst_JDPowerTermDtl == null giữ nguyên VIN cũ
        if (rq.Lst_JDP_Mst_JDPowerTermDtl != null)
        {
            var seenVin = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var newDtls = new List<JdpMstJDPowerTermDtl>();
            foreach (var d in rq.Lst_JDP_Mst_JDPowerTermDtl)
            {
                var vin = (d.VIN ?? "").Trim().ToUpperInvariant();
                if (vin.Length != 17)
                    return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Create_Input_VIN_InvalidVINLength", $"Số khung '{vin}' phải đúng 17 ký tự.", null);
                if (!seenVin.Add(vin))
                    return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Create_Input_VINDuplicate", $"Trùng số khung '{vin}' trong danh sách.", null);
                newDtls.Add(new JdpMstJDPowerTermDtl
                {
                    JdpTermId = entity.Id,
                    JDPTermCode = code,
                    VIN = vin,
                    LogLUDateTime = now,
                    LogLUBy = actor
                });
            }
            db.JdpMstJDPowerTermDtls.RemoveRange(entity.Details);
            entity.Details = newDtls;
        }

        entity.FlagActive = nextFlagActive;
        entity.LogLUDateTime = now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return await GetByJDPTermCodeAsync(code);
    }

    public async Task<SerApiResult<object>> DeleteHQAsync(string? jdpTermCode)
    {
        if (string.IsNullOrWhiteSpace(jdpTermCode))
            return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_CheckDB_JDPTermCodeNotFound", "Mã kỳ khảo sát không được trống.", null);

        var code = jdpTermCode.Trim().ToUpperInvariant();
        var entity = await db.JdpMstJDPowerTerms.Include(x => x.Details).FirstOrDefaultAsync(x => x.JDPTermCode == code);
        if (entity == null)
            return new(false, 404, "ErrCarSv.JDP_Mst_JDPowerTerm_CheckDB_JDPTermCodeNotFound", $"Không tìm thấy kỳ khảo sát '{code}'.", null);

        db.JdpMstJDPowerTerms.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", $"Đã xóa kỳ khảo sát '{code}'.", new { jdpTermCode = code });
    }

    public SerApiResult<object> ValidateImport(List<JdpTermDtlDto>? rows)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Import_InvalidExcelFileEmpty", "File excel import không có dữ liệu.", null);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalized = new List<object>();
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.VIN))
                return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Import_VINEmpty", "Mã VIN không được trống.", null);
            var vin = r.VIN.Trim().ToUpperInvariant();
            if (vin.Length != 17)
                return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Import_InvalidVIN", $"Mã VIN '{vin}' không hợp lệ (phải đủ 17 ký tự).", null);
            if (!seen.Add(vin))
                return new(false, 400, "ErrCarSv.JDP_Mst_JDPowerTerm_Import_InvalidDuplicate", $"Mã VIN '{vin}' bị lặp trong file excel.", null);
            normalized.Add(new { VIN = vin });
        }
        return new(true, 200, "0", "OK", normalized);
    }

    public async Task<string> BuildExportCsvAsync(string? jdpTermCode, string? flagActive)
    {
        var rows = await BuildQuery(jdpTermCode, flagActive)
            .Include(x => x.Details)
            .OrderByDescending(x => x.CreatedDate)
            .AsNoTracking().ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("JDPTermCode,JDPTermName,JDPStartDate,JPDEndDate,FlagActive,VIN");
        foreach (var t in rows)
        {
            if (t.Details.Count == 0)
            {
                sb.AppendLine($"{CsvEsc(t.JDPTermCode)},{CsvEsc(t.JDPTermName)},{t.JDPStartDate:yyyy-MM-dd},{t.JPDEndDate:yyyy-MM-dd},{CsvEsc(t.FlagActive)},");
            }
            else
            {
                foreach (var d in t.Details)
                    sb.AppendLine($"{CsvEsc(t.JDPTermCode)},{CsvEsc(t.JDPTermName)},{t.JDPStartDate:yyyy-MM-dd},{t.JPDEndDate:yyyy-MM-dd},{CsvEsc(t.FlagActive)},{CsvEsc(d.VIN)}");
            }
        }
        return sb.ToString();
    }

    public string BuildTemplateCsv() => "VIN\nRLHXXAC0000000001\n";

    private static string CsvEsc(string? s)
    {
        var v = s ?? "";
        return v.Contains(',') || v.Contains('"') || v.Contains('\n') ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
    }
}
