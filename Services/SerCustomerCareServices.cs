using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerCustomerCareSurveyDto
{
    public int CusCareID { get; set; }
    public string? DealerCode { get; set; }
    public DateTime? ContactDate { get; set; }
    public string? YourCarProblem24 { get; set; }
    public string? YourSatisfyQSv24 { get; set; }
    public string? FyourCSSH24 { get; set; }
    public string? YourRIWN24 { get; set; }
    public string? WFBasicNeeds24 { get; set; }
    public string? Note24 { get; set; }
    public string? YourHopeOfOur24 { get; set; }
    public string? DanhGiaCuaKH { get; set; }
    public string? YKienCuaKH { get; set; }
}

public class SerCustomerCareBthUpdateDto
{
    public int CareBthId { get; set; }
    public string? DealerCode { get; set; }
    public string? Status { get; set; }
    public DateTime? ContactDate { get; set; }
    public string? Remark { get; set; }
}

public class SerCustomerCareMaceUpdateDto
{
    public int MaceId { get; set; }
    public string? DealerCode { get; set; }
    public string? Status { get; set; }
    public DateTime? ApointDate { get; set; }
    public DateTime? ContactDate { get; set; }
    public string? Remark { get; set; }
}

internal static class SerCustomerCareHelper
{
    internal static string StatusTextOf(string? status) => status switch
    {
        "CINFB" => "Đã liên hệ, chưa phản hồi",
        "CIFB" => "Đã liên hệ, đã phản hồi",
        "REJ" => "Không cần liên hệ, bỏ qua",
        _ => "Chưa liên hệ"
    };

    internal static string MaceStatusTextOf(string? status) => status switch
    {
        "1" => "Đã liên hệ",
        "2" => "Không liên hệ",
        _ => "Chưa liên hệ"
    };

    internal static string CsvCell(object? val)
    {
        var s = Convert.ToString(val) ?? "";
        // Chặn Excel chạy công thức từ chữ người dùng nhập.
        if (s.Length > 0 && s[0] is '=' or '+' or '-' or '@' && !decimal.TryParse(s, out _)) s = "'" + s;
        if (s.Contains(',') || s.Contains('"') || s.Contains('\n') || s.Contains('\r'))
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }
}

public interface ISerCustomerCare24hService
{
    Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByIdAsync(int cusCareId, string? dealerCode, bool isWarehouse);
    Task<SerApiResult<object>> UpdateStatusAsync(SerCustomerCareSurveyDto? rq, string? scopedDealer, string newStatus, string actor);
    Task<byte[]> ExportCsvAsync(string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse);
}

public class SerCustomerCare24hService(AppDbContext db) : ISerCustomerCare24hService
{
    private static object Project(SerCustomerCare24h x) => new
    {
        cusCareID = x.Id, x.Id, x.DealerCode, x.CusID, x.ROID, x.CusName, x.CusSex, x.Address, x.Tel, x.Mobile, x.Email,
        x.RONO, x.CheckInDate, x.ActualDeliveryDate, x.FinishedDate, x.ContName, x.ContAddress, x.ContEmail,
        x.ContMobile, x.ContTel, x.PlateNo, x.FrameNo, x.TradeMarkCode, x.ModelName, x.ProvinceCode, x.DistrictCode,
        x.IDCardNo, x.ContactDate, x.DanhGiaCuaKH, x.YKienCuaKH, x.LoaiDichVu, x.Status, x.StatusText,
        x.YourCarProblem24, x.YourSatisfyQSv24, x.FyourCSSH24, x.YourRIWN24, x.WFBasicNeeds24, x.C24Note, x.YourHopeOfOur24,
        x.CreatedDate, x.CreatedBy, x.LogLUDateTime, x.LogLUBy
    };

    private IQueryable<SerCustomerCare24h> BuildQuery(string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse)
    {
        var q = db.SerCustomerCare24hs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!isWarehouse && string.IsNullOrWhiteSpace(status))
            q = q.Where(x => x.Status == "PEND" || x.Status == "CINFB");
        else if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            q = q.Where(x => x.Status == st);
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = SerDebitPaymentCore.LikePattern(cusName);
            q = q.Where(x => x.CusName != null && EF.Functions.Like(x.CusName, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(x => x.PlateNo != null && EF.Functions.Like(x.PlateNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(frameNo);
            q = q.Where(x => x.FrameNo != null && EF.Functions.Like(x.FrameNo, pat, "\\"));
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var q = BuildQuery(dealerCode, cusName, plateNo, frameNo, status, isWarehouse);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pages = (int)Math.Ceiling(total / (double)pageSize);
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pages);
    }

    public async Task<SerApiResult<object>> GetByIdAsync(int cusCareId, string? dealerCode, bool isWarehouse)
    {
        if (cusCareId <= 0)
            return new(false, 400, "ErrCarSv.Ser_CustomerCare24h_NotFound", "CusCareID không hợp lệ.", null);
        var q = db.SerCustomerCare24hs.AsNoTracking().Where(x => x.Id == cusCareId);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        var row = await q.FirstOrDefaultAsync();
        if (row == null)
            return new(false, 404, "ErrCarSv.Ser_CustomerCare24h_NotFound", $"Không tìm thấy phiếu CSKH 24h ID {cusCareId}.", null);
        return new(true, 200, "0", "OK", Project(row));
    }

    public async Task<SerApiResult<object>> UpdateStatusAsync(SerCustomerCareSurveyDto? rq, string? scopedDealer, string newStatus, string actor)
    {
        if (rq == null || rq.CusCareID <= 0)
            return new(false, 400, "ErrCarSv.Ser_CustomerCare24h_NotFound", "CusCareID không hợp lệ.", null);

        var dealer = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var q = db.SerCustomerCare24hs.Where(x => x.Id == rq.CusCareID);
            if (!string.IsNullOrWhiteSpace(dealer)) q = q.Where(x => x.DealerCode == dealer);
            var row = await q.FirstOrDefaultAsync();
            if (row == null)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErrCarSv.Ser_CustomerCare24h_NotFound", $"Không tìm thấy phiếu CSKH 24h ID {rq.CusCareID}.", null);
            }

            row.Status = newStatus;
            row.StatusText = SerCustomerCareHelper.StatusTextOf(newStatus);
            row.ContactDate = rq.ContactDate ?? row.ContactDate ?? DateTime.Now;
            if (rq.YourCarProblem24 != null) row.YourCarProblem24 = rq.YourCarProblem24.Trim();
            if (rq.YourSatisfyQSv24 != null) row.YourSatisfyQSv24 = rq.YourSatisfyQSv24.Trim();
            if (rq.FyourCSSH24 != null) row.FyourCSSH24 = rq.FyourCSSH24.Trim();
            if (rq.YourRIWN24 != null) row.YourRIWN24 = rq.YourRIWN24.Trim();
            if (rq.WFBasicNeeds24 != null) row.WFBasicNeeds24 = rq.WFBasicNeeds24.Trim();
            if (rq.Note24 != null) row.C24Note = rq.Note24.Trim();
            if (rq.YourHopeOfOur24 != null) row.YourHopeOfOur24 = rq.YourHopeOfOur24.Trim();
            if (rq.DanhGiaCuaKH != null) row.DanhGiaCuaKH = rq.DanhGiaCuaKH.Trim();
            if (rq.YKienCuaKH != null) row.YKienCuaKH = rq.YKienCuaKH.Trim();
            row.LogLUDateTime = DateTime.Now;
            row.LogLUBy = actor;

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", Project(row));
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<byte[]> ExportCsvAsync(string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse)
    {
        var rows = await BuildQuery(dealerCode, cusName, plateNo, frameNo, status, isWarehouse).OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("CusCareID,DealerCode,RONO,CusName,Mobile,PlateNo,FrameNo,ModelName,Status,StatusText,ContactDate,C24Note");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                r.Id, SerCustomerCareHelper.CsvCell(r.DealerCode), SerCustomerCareHelper.CsvCell(r.RONO),
                SerCustomerCareHelper.CsvCell(r.CusName), SerCustomerCareHelper.CsvCell(r.Mobile),
                SerCustomerCareHelper.CsvCell(r.PlateNo), SerCustomerCareHelper.CsvCell(r.FrameNo),
                SerCustomerCareHelper.CsvCell(r.ModelName), SerCustomerCareHelper.CsvCell(r.Status),
                SerCustomerCareHelper.CsvCell(r.StatusText), r.ContactDate?.ToString("yyyy-MM-dd") ?? "",
                SerCustomerCareHelper.CsvCell(r.C24Note)));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}

public interface ISerCustomerCare72hService
{
    Task<SerPagedData<object>> SearchAsync(
        string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse, int pageIndex, int pageSize,
        string? address = null, DateTime? checkInDateFrom = null, DateTime? checkInDateTo = null,
        DateTime? actualDeliveryDateFrom = null, DateTime? actualDeliveryDateTo = null,
        string? sex = null, string? tradeMarkCode = null, string? modelName = null);
    Task<SerApiResult<object>> GetByIdAsync(int cusCareId, string? dealerCode, bool isWarehouse);
    Task<SerApiResult<object>> UpdateStatusAsync(SerCustomerCareSurveyDto? rq, string? scopedDealer, string newStatus, string actor);
    Task<byte[]> ExportCsvAsync(
        string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse,
        string? address = null, DateTime? checkInDateFrom = null, DateTime? checkInDateTo = null,
        DateTime? actualDeliveryDateFrom = null, DateTime? actualDeliveryDateTo = null,
        string? sex = null, string? tradeMarkCode = null, string? modelName = null);
}

public class SerCustomerCare72hService(AppDbContext db) : ISerCustomerCare72hService
{
    private static object Project(SerCustomerCare72h x) => new
    {
        cusCareID = x.Id, x.Id, x.DealerCode, x.CusID, x.ROID, x.CusName, x.CusSex, x.Sex, x.Address, x.Tel, x.Mobile, x.Email,
        x.RONo, x.CheckInDate, x.ActualDeliveryDate, x.FinishedDate, x.ContName, x.ContAddress, x.ContEmail,
        x.ContMobile, x.ContTel, x.PlateNo, x.FrameNo, x.TradeMarkCode, x.ModelName, x.ProvinceCode, x.DistrictCode,
        x.IDCardNo, x.ContactDate, x.DanhGiaCuaKH, x.YKienCuaKH, x.LoaiDichVu, x.Status, x.StatusText,
        x.YourCarProblem, x.YourSatisfyQSv, x.FyourCSSH, x.YourRIWN, x.WFBasicNeeds, x.YourHopeOfOur,
        x.CreatedDate, x.CreatedBy, x.LogLUDateTime, x.LogLUBy
    };

    private IQueryable<SerCustomerCare72h> BuildQuery(
        string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse,
        string? address, DateTime? checkInDateFrom, DateTime? checkInDateTo,
        DateTime? actualDeliveryDateFrom, DateTime? actualDeliveryDateTo,
        string? sex, string? tradeMarkCode, string? modelName)
    {
        var q = db.SerCustomerCare72hs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!isWarehouse && string.IsNullOrWhiteSpace(status))
            q = q.Where(x => x.Status == "PEND" || x.Status == "CINFB");
        else if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            q = q.Where(x => x.Status == st);
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = SerDebitPaymentCore.LikePattern(cusName);
            q = q.Where(x => x.CusName != null && EF.Functions.Like(x.CusName, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(x => x.PlateNo != null && EF.Functions.Like(x.PlateNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(frameNo);
            q = q.Where(x => x.FrameNo != null && EF.Functions.Like(x.FrameNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(address))
        {
            var pat = SerDebitPaymentCore.LikePattern(address);
            q = q.Where(x => x.Address != null && EF.Functions.Like(x.Address, pat, "\\"));
        }
        if (checkInDateFrom.HasValue)
            q = q.Where(x => x.CheckInDate >= checkInDateFrom.Value.Date);
        if (checkInDateTo.HasValue)
            q = q.Where(x => x.CheckInDate <= checkInDateTo.Value.Date.AddDays(1).AddTicks(-1));
        if (actualDeliveryDateFrom.HasValue)
            q = q.Where(x => x.ActualDeliveryDate >= actualDeliveryDateFrom.Value.Date);
        if (actualDeliveryDateTo.HasValue)
            q = q.Where(x => x.ActualDeliveryDate <= actualDeliveryDateTo.Value.Date.AddDays(1).AddTicks(-1));
        if (!string.IsNullOrWhiteSpace(sex))
        {
            var sx = sex.Trim();
            q = q.Where(x => x.Sex == sx || x.CusSex == sx);
        }
        if (!string.IsNullOrWhiteSpace(tradeMarkCode))
        {
            var tm = tradeMarkCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.TradeMarkCode == tm);
        }
        if (!string.IsNullOrWhiteSpace(modelName))
        {
            var pat = SerDebitPaymentCore.LikePattern(modelName);
            q = q.Where(x => x.ModelName != null && EF.Functions.Like(x.ModelName, pat, "\\"));
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(
        string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse, int pageIndex, int pageSize,
        string? address = null, DateTime? checkInDateFrom = null, DateTime? checkInDateTo = null,
        DateTime? actualDeliveryDateFrom = null, DateTime? actualDeliveryDateTo = null,
        string? sex = null, string? tradeMarkCode = null, string? modelName = null)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var q = BuildQuery(dealerCode, cusName, plateNo, frameNo, status, isWarehouse, address, checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo, sex, tradeMarkCode, modelName);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pages = (int)Math.Ceiling(total / (double)pageSize);
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pages);
    }

    public async Task<SerApiResult<object>> GetByIdAsync(int cusCareId, string? dealerCode, bool isWarehouse)
    {
        if (cusCareId <= 0)
            return new(false, 400, "ErrCarSv.Ser_CustomerCare72h_NotFound", "CusCareID không hợp lệ.", null);
        var q = db.SerCustomerCare72hs.AsNoTracking().Where(x => x.Id == cusCareId);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        var row = await q.FirstOrDefaultAsync();
        if (row == null)
            return new(false, 404, "ErrCarSv.Ser_CustomerCare72h_NotFound", $"Không tìm thấy phiếu CSKH 72h ID {cusCareId}.", null);
        return new(true, 200, "0", "OK", Project(row));
    }

    public async Task<SerApiResult<object>> UpdateStatusAsync(SerCustomerCareSurveyDto? rq, string? scopedDealer, string newStatus, string actor)
    {
        if (rq == null || rq.CusCareID <= 0)
            return new(false, 400, "ErrCarSv.Ser_CustomerCare72h_NotFound", "CusCareID không hợp lệ.", null);

        var dealer = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var q = db.SerCustomerCare72hs.Where(x => x.Id == rq.CusCareID);
            if (!string.IsNullOrWhiteSpace(dealer)) q = q.Where(x => x.DealerCode == dealer);
            var row = await q.FirstOrDefaultAsync();
            if (row == null)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErrCarSv.Ser_CustomerCare72h_NotFound", $"Không tìm thấy phiếu CSKH 72h ID {rq.CusCareID}.", null);
            }

            row.Status = newStatus;
            row.StatusText = SerCustomerCareHelper.StatusTextOf(newStatus);
            row.ContactDate = rq.ContactDate ?? row.ContactDate ?? DateTime.Now;
            if (rq.DanhGiaCuaKH != null) row.DanhGiaCuaKH = rq.DanhGiaCuaKH.Trim();
            if (rq.YKienCuaKH != null) row.YKienCuaKH = rq.YKienCuaKH.Trim();
            if (rq.YourCarProblem24 != null) row.YourCarProblem = rq.YourCarProblem24.Trim();
            if (rq.YourSatisfyQSv24 != null) row.YourSatisfyQSv = rq.YourSatisfyQSv24.Trim();
            if (rq.FyourCSSH24 != null) row.FyourCSSH = rq.FyourCSSH24.Trim();
            if (rq.YourRIWN24 != null) row.YourRIWN = rq.YourRIWN24.Trim();
            if (rq.WFBasicNeeds24 != null) row.WFBasicNeeds = rq.WFBasicNeeds24.Trim();
            if (rq.YourHopeOfOur24 != null) row.YourHopeOfOur = rq.YourHopeOfOur24.Trim();
            row.LogLUDateTime = DateTime.Now;
            row.LogLUBy = actor;

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", Project(row));
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<byte[]> ExportCsvAsync(
        string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse,
        string? address = null, DateTime? checkInDateFrom = null, DateTime? checkInDateTo = null,
        DateTime? actualDeliveryDateFrom = null, DateTime? actualDeliveryDateTo = null,
        string? sex = null, string? tradeMarkCode = null, string? modelName = null)
    {
        var rows = await BuildQuery(dealerCode, cusName, plateNo, frameNo, status, isWarehouse, address, checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo, sex, tradeMarkCode, modelName).OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("CusCareID,DealerCode,RONo,CusName,Mobile,PlateNo,FrameNo,ModelName,Status,StatusText,ContactDate,DanhGiaCuaKH,YKienCuaKH");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                r.Id, SerCustomerCareHelper.CsvCell(r.DealerCode), SerCustomerCareHelper.CsvCell(r.RONo),
                SerCustomerCareHelper.CsvCell(r.CusName), SerCustomerCareHelper.CsvCell(r.Mobile),
                SerCustomerCareHelper.CsvCell(r.PlateNo), SerCustomerCareHelper.CsvCell(r.FrameNo),
                SerCustomerCareHelper.CsvCell(r.ModelName), SerCustomerCareHelper.CsvCell(r.Status),
                SerCustomerCareHelper.CsvCell(r.StatusText), r.ContactDate?.ToString("yyyy-MM-dd") ?? "",
                SerCustomerCareHelper.CsvCell(r.DanhGiaCuaKH), SerCustomerCareHelper.CsvCell(r.YKienCuaKH)));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}

public interface ISerCustomerCareBthService
{
    Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? cusName, string? plateNo, string? status, bool isWarehouse, int pageIndex, int pageSize, DateTime? dobFrom = null, DateTime? dobTo = null, string? frameNo = null);
    Task<SerApiResult<object>> GetByIdAsync(int careBthId, string? dealerCode);
    Task<SerApiResult<object>> UpdateDLAsync(SerCustomerCareBthUpdateDto? rq, string? scopedDealer, string actor);
    Task<byte[]> ExportCsvAsync(string? dealerCode, string? cusName, string? plateNo, string? status, bool isWarehouse, DateTime? dobFrom = null, DateTime? dobTo = null, string? frameNo = null);
}

public class SerCustomerCareBthService(AppDbContext db) : ISerCustomerCareBthService
{
    private static object Project(SerCustomerCareBth x) => new
    {
        careBthId = x.Id, x.Id, x.DealerCode, x.CusName, x.DateBth, x.Tel, x.Mobile, x.Email,
        x.PlateNo, x.FrameNo, x.TradeMarkCode, x.ModelName, x.Status, x.StatusText, x.ContactDate, x.Remark,
        x.CreatedDate, x.CreatedBy, x.LogLUDateTime, x.LogLUBy
    };

    private IQueryable<SerCustomerCareBth> BuildQuery(string? dealerCode, string? cusName, string? plateNo, string? status, bool isWarehouse, DateTime? dobFrom, DateTime? dobTo, string? frameNo)
    {
        var q = db.SerCustomerCareBths.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!isWarehouse && string.IsNullOrWhiteSpace(status))
            q = q.Where(x => x.Status == "0");
        else if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            q = q.Where(x => x.Status == st);
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = SerDebitPaymentCore.LikePattern(cusName);
            q = q.Where(x => x.CusName != null && EF.Functions.Like(x.CusName, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(x => x.PlateNo != null && EF.Functions.Like(x.PlateNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var fn = frameNo.Trim().ToUpperInvariant();
            q = q.Where(x => x.FrameNo == fn);
        }
        if (dobFrom.HasValue)
            q = q.Where(x => x.DateBth >= dobFrom.Value.Date);
        if (dobTo.HasValue)
            q = q.Where(x => x.DateBth <= dobTo.Value.Date.AddDays(1).AddTicks(-1));
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? cusName, string? plateNo, string? status, bool isWarehouse, int pageIndex, int pageSize, DateTime? dobFrom = null, DateTime? dobTo = null, string? frameNo = null)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var q = BuildQuery(dealerCode, cusName, plateNo, status, isWarehouse, dobFrom, dobTo, frameNo);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pages = (int)Math.Ceiling(total / (double)pageSize);
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pages);
    }

    public async Task<SerApiResult<object>> GetByIdAsync(int careBthId, string? dealerCode)
    {
        if (careBthId <= 0)
            return new(false, 400, "ErridNCarService.SerCustomerCareBth_UpdateDL_CareBthIdNotFound", "CareBthId không hợp lệ.", null);
        var q = db.SerCustomerCareBths.AsNoTracking().Where(x => x.Id == careBthId);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        var row = await q.FirstOrDefaultAsync();
        if (row == null)
            return new(false, 404, "ErrCarSv.Ser_CustomerCareBth_NotFound", $"Không tìm thấy phiếu nhắc sinh nhật ID {careBthId}.", null);
        return new(true, 200, "0", "OK", Project(row));
    }

    public async Task<SerApiResult<object>> UpdateDLAsync(SerCustomerCareBthUpdateDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || rq.CareBthId <= 0)
            return new(false, 400, "ErridNCarService.SerCustomerCareBth_UpdateDL_CareBthIdNotFound", "CareBthId không hợp lệ.", null);
        var targetStatus = string.IsNullOrWhiteSpace(rq.Status) ? "1" : rq.Status.Trim();
        if (targetStatus is not ("0" or "1" or "2"))
            return new(false, 400, "ErridNCarService.SerCustomerCareBth_UpdateDL_InvalidStatus", $"Trạng thái '{rq.Status}' không hợp lệ.", null);
        if (targetStatus == "1" && !rq.ContactDate.HasValue)
            return new(false, 400, "ErridNCarService.SerCustomerCareBth_UpdateDL_InvalidContactDateNullOrEmpty", "Ngày liên hệ không được trống khi đã liên hệ.", null);

        var dealer = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var q = db.SerCustomerCareBths.Where(x => x.Id == rq.CareBthId);
            if (!string.IsNullOrWhiteSpace(dealer)) q = q.Where(x => x.DealerCode == dealer);
            var row = await q.FirstOrDefaultAsync();
            if (row == null)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErridNCarService.SerCustomerCareBth_UpdateDL_CareBthIdNotFound", $"Không tìm thấy phiếu nhắc sinh nhật ID {rq.CareBthId}.", null);
            }

            if (!string.IsNullOrWhiteSpace(rq.Status))
            {
                row.Status = targetStatus;
                row.StatusText = SerCustomerCareHelper.MaceStatusTextOf(row.Status);
            }
            if (rq.ContactDate.HasValue) row.ContactDate = rq.ContactDate;
            if (rq.Remark != null) row.Remark = rq.Remark.Trim();
            row.LogLUDateTime = DateTime.Now;
            row.LogLUBy = actor;

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", Project(row));
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<byte[]> ExportCsvAsync(string? dealerCode, string? cusName, string? plateNo, string? status, bool isWarehouse, DateTime? dobFrom = null, DateTime? dobTo = null, string? frameNo = null)
    {
        var rows = await BuildQuery(dealerCode, cusName, plateNo, status, isWarehouse, dobFrom, dobTo, frameNo).OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("CareBthId,DealerCode,CusName,DateBth,Mobile,PlateNo,ModelName,Status,StatusText,ContactDate,Remark");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                r.Id, SerCustomerCareHelper.CsvCell(r.DealerCode), SerCustomerCareHelper.CsvCell(r.CusName),
                r.DateBth?.ToString("yyyy-MM-dd") ?? "", SerCustomerCareHelper.CsvCell(r.Mobile),
                SerCustomerCareHelper.CsvCell(r.PlateNo), SerCustomerCareHelper.CsvCell(r.ModelName),
                SerCustomerCareHelper.CsvCell(r.Status), SerCustomerCareHelper.CsvCell(r.StatusText),
                r.ContactDate?.ToString("yyyy-MM-dd") ?? "", SerCustomerCareHelper.CsvCell(r.Remark)));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}

public interface ISerCustomerCareMaceService
{
    Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse, int pageIndex, int pageSize, DateTime? maceRecomentDateFrom = null, DateTime? maceRecomentDateTo = null);
    Task<SerApiResult<object>> GetByIdAsync(int maceId, string? dealerCode);
    Task<SerApiResult<object>> UpdateDLAsync(SerCustomerCareMaceUpdateDto? rq, string? scopedDealer, string actor);
    Task<byte[]> ExportCsvAsync(string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse, DateTime? maceRecomentDateFrom = null, DateTime? maceRecomentDateTo = null);
}

public class SerCustomerCareMaceService(AppDbContext db) : ISerCustomerCareMaceService
{
    private static object Project(SerCustomerCareMace x) => new
    {
        maceId = x.Id, x.Id, x.DealerCode, x.MaceType, x.MaceTypeText, x.Km, x.MaceRecomentDate, x.ApointDate, x.Remark,
        x.CarID, x.CusID, x.ROID, x.CusCareID, x.CusName, x.CusSex, x.Sex, x.Address, x.Tel, x.Mobile, x.Email,
        x.ContName, x.ContAddress, x.ContTel, x.ContMobile, x.ContEmail, x.RONo, x.CheckInDate, x.ActualDeliveryDate,
        x.PlateNo, x.FrameNo, x.TradeMarkCode, x.ModelName, x.ContactDate, x.Status, x.StatusText,
        x.C72Note, x.YourCarProblem, x.YourSatisfyQSv, x.FyourCSSH, x.YourRIWN, x.WFBasicNeeds,
        x.CreatedDate, x.CreatedBy, x.LogLUDateTime, x.LogLUBy
    };

    private IQueryable<SerCustomerCareMace> BuildQuery(string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse, DateTime? maceRecomentDateFrom, DateTime? maceRecomentDateTo)
    {
        var q = db.SerCustomerCareMaces.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!isWarehouse && string.IsNullOrWhiteSpace(status))
            q = q.Where(x => x.Status == "0");
        else if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            q = q.Where(x => x.Status == st);
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = SerDebitPaymentCore.LikePattern(cusName);
            q = q.Where(x => x.CusName != null && EF.Functions.Like(x.CusName, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(x => x.PlateNo != null && EF.Functions.Like(x.PlateNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var fn = frameNo.Trim().ToUpperInvariant();
            q = q.Where(x => x.FrameNo == fn);
        }
        if (maceRecomentDateFrom.HasValue)
            q = q.Where(x => x.MaceRecomentDate >= maceRecomentDateFrom.Value.Date);
        if (maceRecomentDateTo.HasValue)
            q = q.Where(x => x.MaceRecomentDate <= maceRecomentDateTo.Value.Date.AddDays(1).AddTicks(-1));
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse, int pageIndex, int pageSize, DateTime? maceRecomentDateFrom = null, DateTime? maceRecomentDateTo = null)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var q = BuildQuery(dealerCode, cusName, plateNo, frameNo, status, isWarehouse, maceRecomentDateFrom, maceRecomentDateTo);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pages = (int)Math.Ceiling(total / (double)pageSize);
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pages);
    }

    public async Task<SerApiResult<object>> GetByIdAsync(int maceId, string? dealerCode)
    {
        if (maceId <= 0)
            return new(false, 400, "ErrCarSv.Ser_CustomerCare_NotFound", "MaceId không hợp lệ.", null);
        var q = db.SerCustomerCareMaces.AsNoTracking().Where(x => x.Id == maceId);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        var row = await q.FirstOrDefaultAsync();
        if (row == null)
            return new(false, 404, "ErrCarSv.Ser_CustomerCare_NotFound", $"Không tìm thấy phiếu nhắc bảo dưỡng ID {maceId}.", null);
        return new(true, 200, "0", "OK", Project(row));
    }

    public async Task<SerApiResult<object>> UpdateDLAsync(SerCustomerCareMaceUpdateDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || rq.MaceId <= 0)
            return new(false, 400, "ErrCarSv.Ser_CustomerCare_NotFound", "MaceId không hợp lệ.", null);

        var dealer = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var q = db.SerCustomerCareMaces.Where(x => x.Id == rq.MaceId);
            if (!string.IsNullOrWhiteSpace(dealer)) q = q.Where(x => x.DealerCode == dealer);
            var row = await q.FirstOrDefaultAsync();
            if (row == null)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErrCarSv.Ser_CustomerCare_NotFound", $"Không tìm thấy phiếu nhắc bảo dưỡng ID {rq.MaceId}.", null);
            }

            if (!string.IsNullOrWhiteSpace(rq.Status))
            {
                if (rq.Status.Trim() is not ("0" or "1" or "2"))
                    return new(false, 400, "ErrCarSv.Ser_CustomerCare_InvalidStatus", $"Trạng thái '{rq.Status}' không hợp lệ.", null);
                row.Status = rq.Status.Trim().ToUpperInvariant();
                row.StatusText = SerCustomerCareHelper.MaceStatusTextOf(row.Status);
            }
            if (rq.ApointDate.HasValue) row.ApointDate = rq.ApointDate;
            if (rq.ContactDate.HasValue) row.ContactDate = rq.ContactDate;
            if (rq.Remark != null) row.Remark = rq.Remark.Trim();
            row.LogLUDateTime = DateTime.Now;
            row.LogLUBy = actor;

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", Project(row));
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<byte[]> ExportCsvAsync(string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? status, bool isWarehouse, DateTime? maceRecomentDateFrom = null, DateTime? maceRecomentDateTo = null)
    {
        var rows = await BuildQuery(dealerCode, cusName, plateNo, frameNo, status, isWarehouse, maceRecomentDateFrom, maceRecomentDateTo).OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("MaceId,DealerCode,MaceType,MaceTypeText,Km,MaceRecomentDate,ApointDate,CusName,Mobile,PlateNo,Status,ContactDate,Remark");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                r.Id, SerCustomerCareHelper.CsvCell(r.DealerCode), SerCustomerCareHelper.CsvCell(r.MaceType),
                SerCustomerCareHelper.CsvCell(r.MaceTypeText), r.Km,
                r.MaceRecomentDate?.ToString("yyyy-MM-dd") ?? "", r.ApointDate?.ToString("yyyy-MM-dd") ?? "",
                SerCustomerCareHelper.CsvCell(r.CusName), SerCustomerCareHelper.CsvCell(r.Mobile),
                SerCustomerCareHelper.CsvCell(r.PlateNo), SerCustomerCareHelper.CsvCell(r.Status),
                r.ContactDate?.ToString("yyyy-MM-dd") ?? "", SerCustomerCareHelper.CsvCell(r.Remark)));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}
