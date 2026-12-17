using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerCampaignHeaderDto
{
    public int? CamID { get; set; }
    public string? CamNo { get; set; }
    public string? CamName { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? FinishedDate { get; set; }
    public string? Note { get; set; }
    public string? DealerCode { get; set; }
    public string? IsActive { get; set; }
}

public class SerCamContactDto
{
    public int? CusID { get; set; }
    public int CarID { get; set; }
    public string? CusName { get; set; }
    public string? Tel { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? ContName { get; set; }
    public string? ContTel { get; set; }
    public string? ContMobile { get; set; }
    public string? ContEmail { get; set; }
    public string? PlateNo { get; set; }
    public string? TradeMarkCode { get; set; }
    public string? ModelName { get; set; }
    public DateTime? ContactDate { get; set; }
    public string? Status { get; set; }
    public string? NewStatus { get; set; }
    public string? Remark { get; set; }
}

public class SerCampaignRqDto
{
    public SerCampaignHeaderDto? Ser_Campaign { get; set; }
    public List<SerCamContactDto>? Lst_Ser_CamContact { get; set; }
}

public interface ISerCampaignService
{
    Task<SerPagedData<object>> SearchAsync(string? camNo, string? camName, string? dealerCode, string? isActive, int pageIndex, int pageSize);
    Task<List<object>> GetAllActiveAsync(string? dealerCode);
    Task<SerApiResult<object>> GetByCamIDAsync(int camId);
    Task<SerPagedData<object>> SearchForDealerRptHQAsync(string? camNo, string? camName, string? dealerCode, int pageIndex, int pageSize);
    Task<SerApiResult<object>> CreateAsync(SerCampaignRqDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerCampaignRqDto? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(int camId);
    Task<string> BuildExportCsvAsync(string? camNo, string? camName, string? dealerCode, string? isActive);
    Task<string> BuildExportCustomerCsvAsync(int camId);
}

/// <summary>
/// Port 1:1 SerCampaignController.cs (14 actions) &amp; BizCarSv.Service.cs — Ser_Campaign + Ser_CamContact.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerCampaignController.cs
/// </summary>
public class SerCampaignService(AppDbContext db) : ISerCampaignService
{
    private static readonly Regex SafeCamNo = new(@"^[A-Za-z0-9._-]+$", RegexOptions.Compiled);

    private IQueryable<SerCampaign> BuildQuery(string? camNo, string? camName, string? dealerCode, string? isActive)
    {
        var q = db.SerCampaigns.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(camNo)) { var cn = $"%{camNo.Trim()}%"; q = q.Where(x => EF.Functions.Like(x.CamNo, cn)); }
        if (!string.IsNullOrWhiteSpace(camName)) { var kw = $"%{camName.Trim()}%"; q = q.Where(x => EF.Functions.Like(x.CamName, kw)); }
        if (!string.IsNullOrWhiteSpace(dealerCode)) { var dc = dealerCode.Trim(); q = q.Where(x => x.DealerCode == dc); }
        if (!string.IsNullOrWhiteSpace(isActive)) { var act = isActive.Trim(); q = q.Where(x => x.IsActive == act); }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? camNo, string? camName, string? dealerCode, string? isActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(camNo, camName, dealerCode, isActive);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var ids = rows.Select(x => x.Id).ToList();
        var counts = await db.SerCamContacts.AsNoTracking()
            .Where(c => ids.Contains(c.CamId))
            .GroupBy(c => c.CamId)
            .Select(g => new { CamId = g.Key, Total = g.Count(), Contacted = g.Count(z => z.Status == "1") })
            .ToDictionaryAsync(k => k.CamId);

        var dataList = rows.Select(c =>
        {
            counts.TryGetValue(c.Id, out var ct);
            return (object)new
            {
                camID = c.Id,
                c.CamNo,
                c.CamName,
                c.StartDate,
                c.FinishedDate,
                c.Note,
                c.DealerCode,
                c.IsActive,
                totalContacts = ct?.Total ?? 0,
                contactedCount = ct?.Contacted ?? 0,
                c.CreatedDate,
                c.CreatedBy,
                c.LogLUDateTime,
                c.LogLUBy
            };
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(dataList, pageIndex, pageSize, total, pageCount);
    }

    public async Task<List<object>> GetAllActiveAsync(string? dealerCode)
    {
        var q = BuildQuery(null, null, dealerCode, "1");
        return await q.OrderByDescending(x => x.Id)
            .Select(c => (object)new
            {
                camID = c.Id, c.CamNo, c.CamName, c.StartDate, c.FinishedDate, c.Note, c.DealerCode, c.IsActive
            }).ToListAsync();
    }

    public async Task<SerApiResult<object>> GetByCamIDAsync(int camId)
    {
        var c = await db.SerCampaigns.AsNoTracking()
            .Include(x => x.Contacts)
            .FirstOrDefaultAsync(x => x.Id == camId);
        if (c == null)
            return new(false, 404, "ErrCarSv.Ser_Campaign_Get_HQ", $"Không tìm thấy chiến dịch CamID={camId}.", null);

        return new(true, 200, "0", "OK", new
        {
            Ser_Campaign = new
            {
                camID = c.Id, c.CamNo, c.CamName, c.StartDate, c.FinishedDate, c.Note, c.DealerCode, c.IsActive,
                c.CreatedDate, c.CreatedBy, c.LogLUDateTime, c.LogLUBy
            },
            Lst_Ser_CamContact = c.Contacts.Select(x => new
            {
                x.Id, camID = x.CamId, x.CusID, x.CarID, x.CusName, x.Tel, x.Mobile, x.Email, x.Address,
                x.ContName, x.ContTel, x.ContMobile, x.ContEmail, x.PlateNo, x.TradeMarkCode, x.ModelName,
                x.ContactDate, x.Status, x.NewStatus, x.Remark
            }).ToList()
        });
    }

    public async Task<SerPagedData<object>> SearchForDealerRptHQAsync(string? camNo, string? camName, string? dealerCode, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(camNo, camName, dealerCode, null);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var ids = rows.Select(x => x.Id).ToList();
        var contacts = await db.SerCamContacts.AsNoTracking().Where(c => ids.Contains(c.CamId)).ToListAsync();

        var dataList = rows.Select(c =>
        {
            var lst = contacts.Where(k => k.CamId == c.Id).ToList();
            var contacted = lst.Count(k => k.Status == "1");
            return (object)new
            {
                camID = c.Id, c.CamNo, c.CamName, c.DealerCode, c.StartDate, c.FinishedDate, c.IsActive,
                totalCustomer = lst.Count, contactedCustomer = contacted, uncontactedCustomer = lst.Count - contacted
            };
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(dataList, pageIndex, pageSize, total, pageCount);
    }

    private SerApiResult<object>? ValidateCampaignInput(SerCampaignRqDto? rq, bool isUpdate)
    {
        var p = isUpdate ? "Ser_Campaign_Update" : "Ser_Campaign_Create";
        if (rq?.Ser_Campaign == null)
            return new(false, 400, $"ErrCarSv.{p}_InvalidInput", "Dữ liệu chiến dịch không hợp lệ.", null);

        var h = rq.Ser_Campaign;
        if (isUpdate && (!h.CamID.HasValue || h.CamID.Value <= 0))
            return new(false, 400, "ErrCarSv.Ser_Campaign_Update_CamIDEmpty", "CamID không được trống.", null);

        if (string.IsNullOrWhiteSpace(h.CamNo))
            return new(false, 400, $"ErrCarSv.{p}_CamNoEmty", "Mã chiến dịch (CamNo) không được trống.", null);
        var camNo = h.CamNo.Trim();
        if (!SafeCamNo.IsMatch(camNo))
            return new(false, 400, $"ErrCarSv.{p}_InvalidCamNo", "Mã chiến dịch không được chứa ký tự đặc biệt.", null);
        if (camNo.Length > 20)
            return new(false, 400, $"ErrCarSv.{p}_InvalidCamNoLength", "Mã chiến dịch tối đa 20 ký tự.", null);
        if (string.IsNullOrWhiteSpace(h.CamName))
            return new(false, 400, $"ErrCarSv.{p}_InvalidCamName", "Tên chiến dịch (CamName) không được trống.", null);
        if (!h.StartDate.HasValue)
            return new(false, 400, $"ErrCarSv.{p}_InvalidStartDate", "Ngày bắt đầu (StartDate) không hợp lệ.", null);
        if (!h.FinishedDate.HasValue)
            return new(false, 400, $"ErrCarSv.{p}_InvalidFinishedDate", "Ngày kết thúc (FinishedDate) không hợp lệ.", null);
        if (h.FinishedDate.Value.Date < h.StartDate.Value.Date)
            return new(false, 400, $"ErrCarSv.{p}_FinishDateSmallthanStartDate", "Ngày kết thúc không được nhỏ hơn ngày bắt đầu.", null);
        if (!string.IsNullOrEmpty(h.Note) && h.Note.Length > 500)
            return new(false, 400, $"ErrCarSv.{p}_InvalidNoteLength", "Ghi chú (Note) tối đa 500 ký tự.", null);

        if (rq.Lst_Ser_CamContact != null)
        {
            foreach (var ct in rq.Lst_Ser_CamContact)
            {
                if (ct.CarID <= 0)
                    return new(false, 400, $"ErrCarSv.{p}_CarIDIsNotEmpty", "CarID trong danh sách liên hệ không được trống.", null);
                if (ct.Status == "1" && !ct.ContactDate.HasValue)
                    return new(false, 400, $"ErrCarSv.{p}_InvalidContactDate", "Ngày liên hệ (ContactDate) bắt buộc khi Status = 1.", null);
            }
        }
        return null;
    }

    public async Task<SerApiResult<object>> CreateAsync(SerCampaignRqDto? rq, string actor)
    {
        var err = ValidateCampaignInput(rq, false);
        if (err != null) return err;

        var h = rq!.Ser_Campaign!;
        var camNo = h.CamNo!.Trim().ToUpperInvariant();
        if (await db.SerCampaigns.AnyAsync(x => x.CamNo == camNo))
            return new(false, 400, "ErrCarSv.Ser_Campaign_Create_CamNoExist", $"Mã chiến dịch '{camNo}' đã tồn tại.", null);

        var entity = new SerCampaign
        {
            CamNo = camNo,
            CamName = h.CamName!.Trim(),
            StartDate = h.StartDate!.Value,
            FinishedDate = h.FinishedDate!.Value,
            Note = h.Note,
            DealerCode = string.IsNullOrWhiteSpace(h.DealerCode) ? "VNN054" : h.DealerCode.Trim(),
            IsActive = string.IsNullOrWhiteSpace(h.IsActive) ? "1" : h.IsActive.Trim(),
            CreatedBy = actor,
            LogLUBy = actor,
            LogLUDateTime = DateTime.Now
        };

        if (rq.Lst_Ser_CamContact != null)
        {
            foreach (var ct in rq.Lst_Ser_CamContact)
            {
                entity.Contacts.Add(new SerCamContact
                {
                    CusID = ct.CusID, CarID = ct.CarID, CusName = ct.CusName,
                    Tel = ct.Tel, Mobile = ct.Mobile, Email = ct.Email, Address = ct.Address,
                    ContName = ct.ContName, ContTel = ct.ContTel, ContMobile = ct.ContMobile, ContEmail = ct.ContEmail,
                    PlateNo = ct.PlateNo, TradeMarkCode = ct.TradeMarkCode, ModelName = ct.ModelName,
                    ContactDate = ct.ContactDate, Status = string.IsNullOrWhiteSpace(ct.Status) ? "0" : ct.Status.Trim(),
                    NewStatus = ct.NewStatus, Remark = ct.Remark
                });
            }
        }

        db.SerCampaigns.Add(entity);
        await db.SaveChangesAsync();
        return await GetByCamIDAsync(entity.Id);
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerCampaignRqDto? rq, string actor)
    {
        if (rq?.Ser_Campaign == null)
            return new(false, 400, "ErrCarSv.Ser_Campaign_Update_InvalidInput", "Dữ liệu chiến dịch không hợp lệ.", null);

        var h = rq.Ser_Campaign;
        if (!h.CamID.HasValue || h.CamID.Value <= 0)
            return new(false, 400, "ErrCarSv.Ser_Campaign_Update_CamIDEmpty", "CamID không được trống.", null);

        var entity = await db.SerCampaigns.Include(x => x.Contacts).FirstOrDefaultAsync(x => x.Id == h.CamID.Value);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Campaign_Update", $"Không tìm thấy chiến dịch CamID={h.CamID.Value}.", null);

        // Partial PUT anti-wipe: gộp giá trị mới nếu có, giữ nguyên giá trị cũ nếu omit
        var merged = new SerCampaignRqDto
        {
            Ser_Campaign = new SerCampaignHeaderDto
            {
                CamID = entity.Id,
                CamNo = h.CamNo ?? entity.CamNo,
                CamName = h.CamName ?? entity.CamName,
                StartDate = h.StartDate ?? entity.StartDate,
                FinishedDate = h.FinishedDate ?? entity.FinishedDate,
                Note = h.Note ?? entity.Note,
                DealerCode = h.DealerCode ?? entity.DealerCode,
                IsActive = h.IsActive ?? entity.IsActive
            },
            Lst_Ser_CamContact = rq.Lst_Ser_CamContact
        };
        var err = ValidateCampaignInput(merged, true);
        if (err != null) return err;

        var newCamNo = merged.Ser_Campaign.CamNo!.Trim().ToUpperInvariant();
        if (await db.SerCampaigns.AnyAsync(x => x.CamNo == newCamNo && x.Id != entity.Id))
            return new(false, 400, "ErrCarSv.Ser_Campaign_Update_CamNoExist", $"Mã chiến dịch '{newCamNo}' đã tồn tại.", null);

        entity.CamNo = newCamNo;
        entity.CamName = merged.Ser_Campaign.CamName!.Trim();
        entity.StartDate = merged.Ser_Campaign.StartDate!.Value;
        entity.FinishedDate = merged.Ser_Campaign.FinishedDate!.Value;
        if (h.Note != null) entity.Note = h.Note;
        if (h.DealerCode != null) entity.DealerCode = h.DealerCode.Trim();
        if (h.IsActive != null) entity.IsActive = h.IsActive.Trim();
        entity.LogLUBy = actor;
        entity.LogLUDateTime = DateTime.Now;

        if (rq.Lst_Ser_CamContact != null)
        {
            db.SerCamContacts.RemoveRange(entity.Contacts);
            foreach (var ct in rq.Lst_Ser_CamContact)
            {
                entity.Contacts.Add(new SerCamContact
                {
                    CamId = entity.Id, CusID = ct.CusID, CarID = ct.CarID, CusName = ct.CusName,
                    Tel = ct.Tel, Mobile = ct.Mobile, Email = ct.Email, Address = ct.Address,
                    ContName = ct.ContName, ContTel = ct.ContTel, ContMobile = ct.ContMobile, ContEmail = ct.ContEmail,
                    PlateNo = ct.PlateNo, TradeMarkCode = ct.TradeMarkCode, ModelName = ct.ModelName,
                    ContactDate = ct.ContactDate, Status = string.IsNullOrWhiteSpace(ct.Status) ? "0" : ct.Status.Trim(),
                    NewStatus = ct.NewStatus, Remark = ct.Remark
                });
            }
        }

        await db.SaveChangesAsync();
        return await GetByCamIDAsync(entity.Id);
    }

    public async Task<SerApiResult<object>> DeleteAsync(int camId)
    {
        if (camId <= 0)
            return new(false, 400, "ErrCarSv.SerCampaign_Delete_CamIDEmpty", "CamID không được trống.", null);

        var entity = await db.SerCampaigns.Include(x => x.Contacts).FirstOrDefaultAsync(x => x.Id == camId);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Campaign_Delete", $"Không tìm thấy chiến dịch CamID={camId}.", null);

        if (entity.Contacts.Any(c => c.Status == "1"))
            return new(false, 400, "ErrCarSv.Ser_Campaign_Delete_CamIDHasListOfCampaignContact",
                "Chiến dịch đã có khách hàng liên hệ, không thể xóa.", null);

        db.SerCamContacts.RemoveRange(entity.Contacts);
        db.SerCampaigns.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", $"Đã xóa chiến dịch {entity.CamNo}.", new { camID = camId, entity.CamNo });
    }

    public async Task<string> BuildExportCsvAsync(string? camNo, string? camName, string? dealerCode, string? isActive)
    {
        var list = await BuildQuery(camNo, camName, dealerCode, isActive).OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("CamID,CamNo,CamName,StartDate,FinishedDate,DealerCode,IsActive,Note");
        foreach (var c in list)
            sb.AppendLine($"{c.Id},{Csv(c.CamNo)},{Csv(c.CamName)},{c.StartDate:yyyy-MM-dd},{c.FinishedDate:yyyy-MM-dd},{Csv(c.DealerCode)},{Csv(c.IsActive)},{Csv(c.Note)}");
        return sb.ToString();
    }

    public async Task<string> BuildExportCustomerCsvAsync(int camId)
    {
        var list = await db.SerCamContacts.AsNoTracking().Where(c => c.CamId == camId).OrderBy(c => c.Id).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("CamID,CusID,CarID,CusName,Mobile,PlateNo,TradeMarkCode,ModelName,ContactDate,Status,Remark");
        foreach (var c in list)
            sb.AppendLine($"{c.CamId},{c.CusID},{c.CarID},{Csv(c.CusName)},{Csv(c.Mobile)},{Csv(c.PlateNo)},{Csv(c.TradeMarkCode)},{Csv(c.ModelName)},{c.ContactDate:yyyy-MM-dd},{Csv(c.Status)},{Csv(c.Remark)}");
        return sb.ToString();
    }

    private static string Csv(string? v) => $"\"{(v ?? "").Replace("\"", "\"\"")}\"";
}
