using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerInsuranceDto
{
    public string? InsNo { get; set; }
    public string? DealerCode { get; set; }
    public string? InsVieName { get; set; }
    public string? InsEngName { get; set; }
    public string? Address { get; set; }
    public string? TelePhone { get; set; }
    public string? Fax { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? TaxCode { get; set; }
    public string? IsActive { get; set; }
    public string? Description { get; set; }
}

public class SerInsuranceRqDto
{
    public SerInsuranceDto? Ser_Insurance { get; set; }
}

public interface ISerInsuranceService
{
    Task<SerPagedData<object>> SearchAsync(string? insNo, string? insVieName, string? address, string? dealerCode, bool scopeDealer, int pageIndex, int pageSize);
    Task<SerPagedData<object>> GetAllActiveAsync(string? dealerCode);
    Task<SerApiResult<object>> GetByInsNoAsync(string insNo);
    Task<SerApiResult<object>> CreateAsync(SerInsuranceDto? dto, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerInsuranceDto? dto, string actor);
    Task<SerApiResult<object>> DeleteAsync(string insNo);
    Task<string> BuildExportCsvAsync(string? insNo, string? insVieName, string? address, string? dealerCode, bool scopeDealer);
}

/// <summary>
/// Port 1:1 SerInsuranceController.cs &amp; BizCarSv.Master.cs (Ser_Insurance — 16 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerInsuranceController.cs
/// </summary>
public class SerInsuranceService(AppDbContext db) : ISerInsuranceService
{
    private static SerApiResult<object> Fail(int status, string errCode, string msg)
        => new(false, status, errCode, msg, null);

    private static SerApiResult<object> Ok(object data, string? msg = null)
        => new(true, 200, "0", msg, data);

    private static string EscCsv(string? v)
    {
        var s = v ?? "";
        return (s.Contains(',') || s.Contains('"') || s.Contains('\n'))
            ? "\"" + s.Replace("\"", "\"\"") + "\""
            : s;
    }

    public static object ProjectInsurance(SerInsurance x) => new
    {
        id = x.Id,
        insNo = x.InsNo,
        dealerCode = x.DealerCode,
        insVieName = x.InsVieName,
        insEngName = x.InsEngName,
        address = x.Address,
        telePhone = x.TelePhone,
        fax = x.Fax,
        email = x.Email,
        website = x.Website,
        taxCode = x.TaxCode,
        isActive = x.IsActive,
        description = x.Description,
        createdDate = x.CreatedDate,
        createdBy = x.CreatedBy,
        logLUDateTime = x.LogLUDateTime,
        logLUBy = x.LogLUBy
    };

    private IQueryable<SerInsurance> BuildQuery(string? insNo, string? insVieName, string? address, string? dealerCode, bool scopeDealer)
    {
        var q = db.SerInsurances.AsNoTracking().AsQueryable();

        // Exact == cho InsNo & DealerCode (theo GenEqualCondition2 trong SerInsuranceController.cs:149,152,378,381)
        if (!string.IsNullOrWhiteSpace(insNo))
        {
            var code = insNo.Trim().ToUpperInvariant();
            q = q.Where(x => x.InsNo == code);
        }
        var effectiveDealer = !string.IsNullOrWhiteSpace(dealerCode) ? dealerCode.Trim() : (scopeDealer ? "VNN054" : null);
        if (!string.IsNullOrWhiteSpace(effectiveDealer))
        {
            q = q.Where(x => x.DealerCode == effectiveDealer);
        }

        // EF.Functions.Like cho InsVieName & Address (theo GenLikeCondition2Percent trong SerInsuranceController.cs:150,151)
        if (!string.IsNullOrWhiteSpace(insVieName))
        {
            var pat = $"%{insVieName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.InsVieName, pat));
        }
        if (!string.IsNullOrWhiteSpace(address))
        {
            var pat = $"%{address.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.Address, pat));
        }

        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(
        string? insNo, string? insVieName, string? address, string? dealerCode,
        bool scopeDealer, int pageIndex, int pageSize)
    {
        if (pageIndex < 0) pageIndex = 0;
        if (pageSize <= 0) pageSize = 10;

        var q = BuildQuery(insNo, insVieName, address, dealerCode, scopeDealer);
        var count = await q.CountAsync();
        var items = await q.OrderBy(x => x.InsNo).ThenBy(x => x.DealerCode)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var pageCount = count == 0 ? 0 : (count % pageSize == 0 ? count / pageSize : count / pageSize + 1);
        return new SerPagedData<object>(items.Select(ProjectInsurance).ToList(), pageIndex, pageSize, count, pageCount);
    }

    public async Task<SerPagedData<object>> GetAllActiveAsync(string? dealerCode)
    {
        var q = db.SerInsurances.AsNoTracking().Where(x => x.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var d = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == d);
        }
        var items = await q.OrderBy(x => x.InsNo).AsNoTracking().ToListAsync();
        return new SerPagedData<object>(items.Select(ProjectInsurance).ToList(), 0, items.Count == 0 ? 10 : items.Count, items.Count, items.Count == 0 ? 0 : 1);
    }

    public async Task<SerApiResult<object>> GetByInsNoAsync(string insNo)
    {
        if (string.IsNullOrWhiteSpace(insNo))
            return Fail(400, "ErrCarSv.Ser_Insurance_GetByInsNo_InvalidInsNo", "Mã hãng bảo hiểm không được trống.");
        var code = insNo.Trim().ToUpperInvariant();
        var entity = await db.SerInsurances.AsNoTracking().FirstOrDefaultAsync(x => x.InsNo == code);
        if (entity == null)
            return Fail(404, "ErrCarSv.Ser_Insurance_NotExist", $"Không tìm thấy hãng bảo hiểm {code}.");
        return Ok(ProjectInsurance(entity));
    }

    public async Task<SerApiResult<object>> CreateAsync(SerInsuranceDto? dto, string actor)
    {
        if (dto == null)
            return Fail(400, "ErrCarSv.Ser_Insurance_Create_InvalidInput", "Dữ liệu đầu vào không hợp lệ.");
        if (string.IsNullOrWhiteSpace(dto.InsNo))
            return Fail(400, "ErrCarSv.Ser_Insurance_Create_InvalidInsNo", "Mã hãng bảo hiểm không được để trống.");
        if (string.IsNullOrWhiteSpace(dto.InsVieName))
            return Fail(400, "ErrCarSv.Ser_Insurance_Create_InvalidInsVieName", "Tên hãng bảo hiểm không được để trống.");
        if (string.IsNullOrWhiteSpace(dto.Address))
            return Fail(400, "ErrCarSv.Ser_Insurance_Create_InvalidAddress", "Địa chỉ không được để trống.");

        var insNo = dto.InsNo.Trim().ToUpperInvariant();
        var dealerCode = string.IsNullOrWhiteSpace(dto.DealerCode) ? "VNN054" : dto.DealerCode.Trim();

        // Check InsNo exist (SerInsuranceController.cs:1095-1105)
        var exists = await db.SerInsurances.AnyAsync(x => x.InsNo == insNo && x.DealerCode == dealerCode && x.IsActive == "1");
        if (!exists) exists = await db.SerInsurances.AnyAsync(x => x.InsNo == insNo);
        if (exists)
            return Fail(400, "ErrCarSv.Ser_Insurance_Create_InsNoExist", $"Mã hãng bảo hiểm {insNo} đã tồn tại.");

        var now = DateTime.Now;
        var entity = new SerInsurance
        {
            InsNo = insNo,
            DealerCode = dealerCode,
            InsVieName = dto.InsVieName.Trim(),
            InsEngName = dto.InsEngName?.Trim(),
            Address = dto.Address.Trim(),
            TelePhone = dto.TelePhone?.Trim(),
            Fax = dto.Fax?.Trim(),
            Email = dto.Email?.Trim(),
            Website = dto.Website?.Trim(),
            TaxCode = dto.TaxCode?.Trim(),
            IsActive = string.IsNullOrWhiteSpace(dto.IsActive) ? "1" : dto.IsActive.Trim(),
            Description = dto.Description?.Trim(),
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor
        };

        db.SerInsurances.Add(entity);
        await db.SaveChangesAsync();
        return Ok(ProjectInsurance(entity), "Tạo hãng bảo hiểm thành công.");
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerInsuranceDto? dto, string actor)
    {
        if (dto == null)
            return Fail(400, "ErrCarSv.Ser_Insurance_Update_InvalidInput", "Dữ liệu đầu vào không hợp lệ.");
        if (string.IsNullOrWhiteSpace(dto.InsNo))
            return Fail(400, "ErrCarSv.Ser_Insurance_Update_InvalidInsNo", "Mã hãng bảo hiểm không được để trống.");
        if (!string.IsNullOrWhiteSpace(dto.TaxCode) && dto.TaxCode.Trim().Length > 20)
            return Fail(400, "ErrCarSv.Ser_Insurance_Update_TaxCode_IsMaxLength", "Mã số thuế tối đa 20 ký tự.");
        if (string.IsNullOrWhiteSpace(dto.InsVieName))
            return Fail(400, "ErrCarSv.Ser_Insurance_Update_InvalidInsVieName", "Tên hãng bảo hiểm không được để trống.");
        if (string.IsNullOrWhiteSpace(dto.Address))
            return Fail(400, "ErrCarSv.Ser_Insurance_Update_InvalidAddress", "Địa chỉ không được để trống.");

        var insNo = dto.InsNo.Trim().ToUpperInvariant();
        var entity = await db.SerInsurances.FirstOrDefaultAsync(x => x.InsNo == insNo && x.IsActive == "1");
        if (entity == null)
            return Fail(404, "ErrCarSv.Ser_Insurance_NotExist", $"Không tìm thấy hãng bảo hiểm đang hoạt động {insNo}.");

        // Anti-wipe: giữ nguyên giá trị cũ nếu các trường optional không truyền (null)
        entity.InsVieName = dto.InsVieName.Trim();
        entity.Address = dto.Address.Trim();
        if (dto.DealerCode != null) entity.DealerCode = dto.DealerCode.Trim();
        if (dto.InsEngName != null) entity.InsEngName = dto.InsEngName.Trim();
        if (dto.TelePhone != null) entity.TelePhone = dto.TelePhone.Trim();
        if (dto.Fax != null) entity.Fax = dto.Fax.Trim();
        if (dto.Email != null) entity.Email = dto.Email.Trim();
        if (dto.Website != null) entity.Website = dto.Website.Trim();
        if (dto.TaxCode != null) entity.TaxCode = dto.TaxCode.Trim();
        if (dto.IsActive != null) entity.IsActive = dto.IsActive.Trim();
        if (dto.Description != null) entity.Description = dto.Description.Trim();
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;

        await db.SaveChangesAsync();
        return Ok(ProjectInsurance(entity), "Cập nhật hãng bảo hiểm thành công.");
    }

    public async Task<SerApiResult<object>> DeleteAsync(string insNo)
    {
        if (string.IsNullOrWhiteSpace(insNo))
            return Fail(400, "ErrCarSv.Ser_Insurance_Delete_InvalidInsNo", "Mã hãng bảo hiểm không được để trống.");

        var code = insNo.Trim().ToUpperInvariant();
        var entity = await db.SerInsurances.FirstOrDefaultAsync(x => x.InsNo == code);
        if (entity == null)
            return Fail(404, "ErrCarSv.Ser_Insurance_NotExist", $"Không tìm thấy hãng bảo hiểm {code}.");

        db.SerInsurances.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { insNo = code }, "Đã xóa hãng bảo hiểm.");
    }

    public async Task<string> BuildExportCsvAsync(string? insNo, string? insVieName, string? address, string? dealerCode, bool scopeDealer)
    {
        var items = await BuildQuery(insNo, insVieName, address, dealerCode, scopeDealer)
            .OrderBy(x => x.InsNo).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Mã hãng bảo hiểm (*),Tên tiếng Việt,Tên tiếng Anh,Địa chỉ,Điện thoại,Fax,Email,Trang web,Mã số thuế,Mô tả");
        foreach (var x in items)
        {
            sb.AppendLine(string.Join(",",
                EscCsv(x.InsNo), EscCsv(x.InsVieName), EscCsv(x.InsEngName),
                EscCsv(x.Address), EscCsv(x.TelePhone), EscCsv(x.Fax),
                EscCsv(x.Email), EscCsv(x.Website), EscCsv(x.TaxCode), EscCsv(x.Description)));
        }
        return sb.ToString();
    }
}
