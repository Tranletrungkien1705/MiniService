using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerInsuranceContractDto
{
    public int? InContractID { get; set; }
    public string? DealerCode { get; set; }
    public string? InContractNo { get; set; }
    public string? InContractCode { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? FinishDate { get; set; }
    public string? TypePayment { get; set; }
    public string? InsNo { get; set; }
    public string? InsVieName { get; set; }
    public decimal? PaymentLimit { get; set; }
    public string? IsActive { get; set; }
}

public interface ISerInsuranceContractService
{
    Task<SerPagedData<object>> SearchHQAsync(string? inContractNo, string? insNo, string? insVieName, string? dealerCode, string? isActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(string? inContractNo, string? insNo, string? insVieName, string? dealerCode, string? isActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByInsNoForRODLAsync(string? insNo, int? cusId, int? carId, decimal? insuranceAmount, string? dealerCode);
    Task<SerApiResult<object>> CreateDLAsync(SerInsuranceContractDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> UpdateDLAsync(SerInsuranceContractDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> DeleteDLAsync(int inContractId, string? scopedDealer, string actor);
    Task<SerApiResult<object>> ImportAsync(List<SerInsuranceContractDto>? rows, string? scopedDealer, string actor);
    byte[] ExportTemplateCsv();
    Task<byte[]> ExportCsvAsync(string? inContractNo, string? insNo, string? dealerCode, string? isActive, bool dealerExact);
}

/// <summary>
/// Port 1:1 SerInsuranceContractController.cs (9 actions) &amp; BizCarSv.Master.cs — Ser_InsuranceContract (14 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerInsuranceContractController.cs
/// </summary>
public class SerInsuranceContractService(AppDbContext db) : ISerInsuranceContractService
{
    private static object Project(SerInsuranceContract x) => new
    {
        InContractID = x.Id,
        x.Id,
        x.DealerCode,
        x.InContractNo,
        x.InContractCode,
        x.StartDate,
        x.FinishDate,
        x.TypePayment,
        x.InsNo,
        x.InsVieName,
        x.PaymentLimit,
        x.IsActive,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private IQueryable<SerInsuranceContract> BuildQuery(string? inContractNo, string? insNo, string? insVieName, string? dealerCode, bool dealerExact, string? isActive)
    {
        var q = db.SerInsuranceContracts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(inContractNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(inContractNo);
            q = q.Where(x => EF.Functions.Like(x.InContractNo, pat, "\\") || EF.Functions.Like(x.InContractCode, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(insNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(insNo);
            q = q.Where(x => EF.Functions.Like(x.InsNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(insVieName))
        {
            var pat = SerDebitPaymentCore.LikePattern(insVieName);
            q = q.Where(x => x.InsVieName != null && EF.Functions.Like(x.InsVieName, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var a = isActive.Trim();
            q = q.Where(x => x.IsActive == a);
        }
        return q;
    }

    private static async Task<SerPagedData<object>> PageAsync(IQueryable<SerInsuranceContract> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.StartDate).ThenByDescending(x => x.FinishDate)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public Task<SerPagedData<object>> SearchHQAsync(string? inContractNo, string? insNo, string? insVieName, string? dealerCode, string? isActive, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(inContractNo, insNo, insVieName, dealerCode, dealerExact: false, isActive), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(string? inContractNo, string? insNo, string? insVieName, string? dealerCode, string? isActive, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(inContractNo, insNo, insVieName, dealerCode, dealerExact: true, isActive), pageIndex, pageSize);

    public async Task<SerApiResult<object>> GetByInsNoForRODLAsync(string? insNo, int? cusId, int? carId, decimal? insuranceAmount, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(insNo))
            return new(false, 400, "ErrCarSv.SerInsuranceContract_GetByInsNoDL_InsNoEmpty", "Mã hãng bảo hiểm (InsNo) không được trống.", null);
        if (!cusId.HasValue || cusId.Value <= 0)
            return new(false, 400, "ErrCarSv.SerInsuranceContract_GetByInsNoForRODL_CusIDEmpty", "CusID không được trống.", null);
        if (!carId.HasValue || carId.Value <= 0)
            return new(false, 400, "ErrCarSv.SerInsuranceContract_GetByInsNoForRODL_CarIDEmpty", "CarID không được trống.", null);
        if (!insuranceAmount.HasValue)
            return new(false, 400, "ErrCarSv.SerInsuranceContract_GetByInsNoForRODL_InsuranceAmountEmpty", "InsuranceAmount không được trống.", null);
        if (insuranceAmount.Value < 0)
            return new(false, 400, "ErrCarSv.SerInsuranceContract_GetByInsNoForRODL_InvalidInsuranceAmount", "InsuranceAmount không hợp lệ.", null);

        var code = insNo.Trim().ToUpperInvariant();
        var today = DateTime.Today;
        var dc = string.IsNullOrWhiteSpace(dealerCode) ? "" : dealerCode.Trim().ToUpperInvariant();
        var q = db.SerInsuranceContracts.AsNoTracking()
            .Where(x => x.IsActive == "1" && x.InsNo == code);
        if (!string.IsNullOrWhiteSpace(dc))
            q = q.Where(x => x.DealerCode == dc);
        var allForIns = await q.OrderByDescending(x => x.FinishDate).ToListAsync();
        var validContracts = allForIns.Where(x => x.StartDate <= today && x.FinishDate >= today).ToList();

        // Tính công nợ hiện tại của hãng bảo hiểm (tránh SumAsync trên decimal)
        var debitAmts = await db.SerCusDebits.AsNoTracking()
            .Where(d => d.DebitType == "2" && d.InsNo == code && (string.IsNullOrWhiteSpace(dc) || d.DealerCode == dc))
            .Select(d => d.DebitAmount).ToListAsync();
        var payAmts = await db.SerPayments.AsNoTracking()
            .Where(p => p.PaymentType == "2" && p.InsNo == code && (string.IsNullOrWhiteSpace(dc) || p.DealerCode == dc))
            .Select(p => p.PaymentAmount).ToListAsync();
        var currentDebt = debitAmts.Sum() - payAmts.Sum();

        var isExpired = validContracts.Count == 0;
        var activeContract = validContracts.FirstOrDefault() ?? allForIns.FirstOrDefault();
        var isOverPaymentLimit = activeContract != null && (currentDebt + insuranceAmount.Value) > activeContract.PaymentLimit;
        var insEntity = await db.SerInsurances.AsNoTracking().FirstOrDefaultAsync(i => i.InsNo == code && (string.IsNullOrWhiteSpace(dc) || i.DealerCode == dc));

        return new(true, 200, "0", "OK", new
        {
            InsNo = code,
            InsName = activeContract?.InsVieName ?? insEntity?.InsVieName ?? code,
            IsExpired = isExpired ? "1" : "0",
            IsOverPaymentLimit = isOverPaymentLimit ? "1" : "0",
            CurrentDebt = currentDebt,
            Lst_Ser_InsuranceContract = validContracts.Where(x => x.PaymentLimit >= insuranceAmount.Value).Select(Project).ToList()
        });
    }

    public async Task<SerApiResult<object>> CreateDLAsync(SerInsuranceContractDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_Create_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.InContractCode))
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_CreateDL_InvalidInContractCode", "Mã hợp đồng bảo hiểm (InContractCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.InContractNo))
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_CreateDL_InvalidInContractNo", "Số hợp đồng bảo hiểm (InContractNo) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.InsNo))
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_CreateDL_InvalidInsNo", "Mã hãng bảo hiểm (InsNo) không được trống.", null);
        if (!rq.StartDate.HasValue)
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_CreateDL_InvalidStartDate", "Ngày bắt đầu không được trống.", null);
        if (!rq.FinishDate.HasValue)
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_CreateDL_InvalidFinishDate", "Ngày kết thúc không được trống.", null);
        if (rq.FinishDate.Value.Date < rq.StartDate.Value.Date)
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_CreateDL_FinishDateSmallthanStartDate", "Ngày kết thúc phải >= ngày bắt đầu.", null);
        if (string.IsNullOrWhiteSpace(rq.TypePayment))
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_CreateDL_InvalidTypePayment", "Phương thức thanh toán không được trống.", null);
        if (!rq.PaymentLimit.HasValue)
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_CreateDL_InvalidPaymentLimit", "Hạn mức thanh toán không được trống.", null);
        if (rq.PaymentLimit.Value < 0)
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_CreateDL_PaymentLimitSmallthanZero", "Hạn mức thanh toán phải >= 0.", null);

        var dealer = !string.IsNullOrWhiteSpace(scopedDealer) ? scopedDealer.Trim().ToUpperInvariant() : (rq.DealerCode?.Trim().ToUpperInvariant() ?? "VNN054");
        var contractNo = rq.InContractNo.Trim().ToUpperInvariant();
        var insNo = rq.InsNo.Trim().ToUpperInvariant();

        if (await db.SerInsuranceContracts.AnyAsync(x => x.DealerCode == dealer && x.InContractNo == contractNo))
            return new(false, 409, "ErrCarSv.Ser_InsuranceContract_CreateDL_InContractNo_Exist", $"Số hợp đồng {contractNo} đã tồn tại tại đại lý {dealer}.", null);

        var startD = rq.StartDate.Value.Date;
        var finishD = rq.FinishDate.Value.Date;
        if (await db.SerInsuranceContracts.AnyAsync(x => x.DealerCode == dealer && x.InsNo == insNo && x.IsActive == "1" && x.StartDate <= finishD && x.FinishDate >= startD))
            return new(false, 400, "ErrCarSv.Ser_InsContractCheckTime", $"Hãng bảo hiểm {insNo} đã có hợp đồng hiệu lực trùng khoảng thời gian.", null);

        var ins = await db.SerInsurances.AsNoTracking().FirstOrDefaultAsync(x => x.InsNo == insNo);
        var now = DateTime.Now;
        var entity = new SerInsuranceContract
        {
            DealerCode = dealer,
            InContractNo = contractNo,
            InContractCode = rq.InContractCode.Trim().ToUpperInvariant(),
            StartDate = rq.StartDate.Value.Date,
            FinishDate = rq.FinishDate.Value.Date,
            TypePayment = rq.TypePayment.Trim(),
            InsNo = insNo,
            InsVieName = !string.IsNullOrWhiteSpace(rq.InsVieName) ? rq.InsVieName.Trim() : ins?.InsVieName,
            PaymentLimit = rq.PaymentLimit.Value,
            IsActive = string.IsNullOrWhiteSpace(rq.IsActive) ? "1" : rq.IsActive.Trim(),
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor
        };
        db.SerInsuranceContracts.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Created", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateDLAsync(SerInsuranceContractDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || !rq.InContractID.HasValue || rq.InContractID.Value <= 0)
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_Update_InvalidInput", "InContractID không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.InContractCode))
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_UpdateDL_InvalidInContractCode", "Mã hợp đồng bảo hiểm không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.InContractNo))
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_UpdateDL_InvalidInContractNo", "Số hợp đồng bảo hiểm không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.InsNo))
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_UpdateDL_InvalidInsNo", "Mã hãng bảo hiểm không được trống.", null);

        var q = db.SerInsuranceContracts.Where(x => x.Id == rq.InContractID.Value);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var dc = scopedDealer.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_InsuranceContract_Update_InvalidInput", $"Không tìm thấy hợp đồng ID {rq.InContractID.Value}.", null);

        var newStart = rq.StartDate?.Date ?? entity.StartDate;
        var newFinish = rq.FinishDate?.Date ?? entity.FinishDate;
        if (newFinish < newStart)
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_UpdateDL_FinishDateSmallthanStartDate", "Ngày kết thúc phải >= ngày bắt đầu.", null);
        if (rq.PaymentLimit.HasValue && rq.PaymentLimit.Value < 0)
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_UpdateDL_PaymentLimitSmallthanZero", "Hạn mức thanh toán phải >= 0.", null);

        var contractNo = rq.InContractNo.Trim().ToUpperInvariant();
        var insNoUpd = rq.InsNo.Trim().ToUpperInvariant();
        if (await db.SerInsuranceContracts.AnyAsync(x => x.Id != entity.Id && x.DealerCode == entity.DealerCode && x.InContractNo == contractNo && x.InsNo == insNoUpd && x.IsActive == "1"))
            return new(false, 409, "ErrCarSv.Ser_InsuranceContract_UpdateDL_InContractNo_Exist", $"Số hợp đồng {contractNo} đã tồn tại.", null);

        entity.InContractNo = contractNo;
        entity.InContractCode = rq.InContractCode.Trim().ToUpperInvariant();
        entity.InsNo = insNoUpd;
        entity.StartDate = newStart;
        entity.FinishDate = newFinish;
        if (!string.IsNullOrWhiteSpace(rq.TypePayment)) entity.TypePayment = rq.TypePayment.Trim();
        if (rq.PaymentLimit.HasValue) entity.PaymentLimit = rq.PaymentLimit.Value;
        if (rq.InsVieName != null) entity.InsVieName = rq.InsVieName.Trim();
        if (!string.IsNullOrWhiteSpace(rq.IsActive)) entity.IsActive = rq.IsActive.Trim();
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Updated", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteDLAsync(int inContractId, string? scopedDealer, string actor)
    {
        if (inContractId <= 0)
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_Delete_InvalidInput", "InContractID không hợp lệ.", null);

        var q = db.SerInsuranceContracts.Where(x => x.Id == inContractId);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var dc = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_InsuranceContract_Delete_InvalidInput", $"Không tìm thấy hợp đồng ID {inContractId}.", null);

        entity.IsActive = "0";
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Deleted", new { InContractID = inContractId, IsActive = "0", DeletedBy = actor });
    }

    public async Task<SerApiResult<object>> ImportAsync(List<SerInsuranceContractDto>? rows, string? scopedDealer, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_InsuranceContract_Create_InvalidInput", "Danh sách import hợp đồng bảo hiểm trống.", null);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var imported = new List<object>();
            foreach (var r in rows)
            {
                var res = await CreateDLAsync(r, scopedDealer, actor);
                if (!res.Ok)
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return res;
                }
                if (res.Data != null) imported.Add(res.Data);
            }
            await tx.CommitAsync();
            return new(true, 200, "0", $"Imported {imported.Count} hợp đồng.", imported);
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public byte[] ExportTemplateCsv()
        => Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("InContractNo,InContractCode,InsNo,InsVieName,StartDate,FinishDate,TypePayment,PaymentLimit,DealerCode,IsActive\r\nHD-BV-2026-02,BV-2026-02,BAOVIET,Bảo Việt,2026-01-01,2026-12-31,1,200000000,VNN054,1\r\n")).ToArray();

    public async Task<byte[]> ExportCsvAsync(string? inContractNo, string? insNo, string? dealerCode, string? isActive, bool dealerExact)
    {
        var list = await BuildQuery(inContractNo, insNo, null, dealerCode, dealerExact, isActive)
            .OrderByDescending(x => x.StartDate).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("InContractID,DealerCode,InContractNo,InContractCode,InsNo,InsVieName,StartDate,FinishDate,TypePayment,PaymentLimit,IsActive");
        foreach (var x in list)
            sb.AppendLine(string.Join(",", x.Id, Csv(x.DealerCode), Csv(x.InContractNo), Csv(x.InContractCode), Csv(x.InsNo), Csv(x.InsVieName), x.StartDate.ToString("yyyy-MM-dd"), x.FinishDate.ToString("yyyy-MM-dd"), Csv(x.TypePayment), x.PaymentLimit, Csv(x.IsActive)));
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private static string Csv(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
}
