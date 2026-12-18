using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstDealerBankAccountDto
{
    public string? DealerCode { get; set; }
    public string? AccountNo { get; set; }
    public int? Idx { get; set; }
    public string? AccountName { get; set; }
    public string? AccountBankName { get; set; }
    public string? AccountBankBin { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
}

public interface IMstDealerBankAccountService
{
    Task<SerPagedData<object>> GetAllActiveAsync(string? dealerCode);
    Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? accountNo, string? bankName, string? flagActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByAccountAsync(string? dealerCode, string? accountNo);
    Task<SerApiResult<object>> CreateAsync(MstDealerBankAccountDto? rq, string actor);
    Task<SerApiResult<object>> UpdateAsync(MstDealerBankAccountDto? rq, string actor);
    Task<SerApiResult<object>> DeleteAsync(string? dealerCode, string? accountNo);
}

/// <summary>
/// Port 1:1 MstDealerBankAccountController.cs &amp; BizCarSv.Master.cs — Mst_DealerBankAccount.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstDealerBankAccountController.cs
/// </summary>
public class MstDealerBankAccountService(AppDbContext db) : IMstDealerBankAccountService
{
    private static object Project(MstDealerBankAccount a) => new
    {
        a.Id,
        a.DealerCode,
        a.AccountNo,
        a.Idx,
        a.AccountName,
        a.AccountBankName,
        a.AccountBankBin,
        a.FlagActive,
        a.Remark,
        a.LogLUDateTime,
        a.LogLUBy
    };

    public async Task<SerPagedData<object>> GetAllActiveAsync(string? dealerCode)
    {
        var q = db.MstDealerBankAccounts.AsNoTracking().Where(x => x.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }

        var rows = await q.OrderBy(x => x.Idx).ThenBy(x => x.AccountNo).AsNoTracking().ToListAsync();
        var items = rows.Select(Project).ToList();
        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? accountNo, string? bankName, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.MstDealerBankAccounts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(accountNo))
        {
            var pat = $"%{accountNo.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.AccountNo, pat));
        }
        if (!string.IsNullOrWhiteSpace(bankName))
        {
            var pat = $"%{bankName.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.AccountBankName, pat));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.Idx).ThenBy(x => x.AccountNo)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var items = rows.Select(Project).ToList();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByAccountAsync(string? dealerCode, string? accountNo)
    {
        if (string.IsNullOrWhiteSpace(dealerCode) || string.IsNullOrWhiteSpace(accountNo))
            return new(false, 400, "ErrHTC.Mst_DealerBankAccount_Get", "Mã đại lý và Số tài khoản không được trống.", null);

        var dc = dealerCode.Trim();
        var acc = accountNo.Trim();
        var item = await db.MstDealerBankAccounts.AsNoTracking()
            .FirstOrDefaultAsync(x => x.DealerCode == dc && x.AccountNo == acc);
        if (item == null)
            return new(false, 404, "ErrHTC.Mst_DealerBankAccount_IsNotFound", $"Không tìm thấy tài khoản '{acc}' của đại lý '{dc}'.", null);

        return new(true, 200, "0", "OK", Project(item));
    }

    public async Task<SerApiResult<object>> CreateAsync(MstDealerBankAccountDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.DealerCode) || string.IsNullOrWhiteSpace(rq.AccountNo)
            || string.IsNullOrWhiteSpace(rq.AccountName) || string.IsNullOrWhiteSpace(rq.AccountBankName))
            return new(false, 400, "ErrHTC.Mst_DealerBankAccount_Get", "Thiếu thông tin bắt buộc (DealerCode, AccountNo, AccountName, AccountBankName).", null);

        var dc = rq.DealerCode.Trim();
        var acc = rq.AccountNo.Trim();
        if (await db.MstDealerBankAccounts.AnyAsync(x => x.DealerCode == dc && x.AccountNo == acc))
            return new(false, 400, "ErrHTC.Mst_DealerBankAccount_Get", $"Tài khoản '{acc}' của đại lý '{dc}' đã tồn tại.", null);

        var nextIdx = rq.Idx ?? ((await db.MstDealerBankAccounts.Where(x => x.DealerCode == dc).Select(x => (int?)x.Idx).MaxAsync()) ?? 0) + 1;
        var entity = new MstDealerBankAccount
        {
            DealerCode = dc,
            AccountNo = acc,
            Idx = nextIdx,
            AccountName = rq.AccountName.Trim(),
            AccountBankName = rq.AccountBankName.Trim(),
            AccountBankBin = rq.AccountBankBin?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
            Remark = rq.Remark,
            LogLUDateTime = DateTime.Now,
            LogLUBy = actor
        };
        db.MstDealerBankAccounts.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(MstDealerBankAccountDto? rq, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.DealerCode) || string.IsNullOrWhiteSpace(rq.AccountNo))
            return new(false, 400, "ErrHTC.Mst_DealerBankAccount_Get", "Thiếu DealerCode hoặc AccountNo.", null);

        var dc = rq.DealerCode.Trim();
        var acc = rq.AccountNo.Trim();
        var entity = await db.MstDealerBankAccounts.FirstOrDefaultAsync(x => x.DealerCode == dc && x.AccountNo == acc);
        if (entity == null)
            return new(false, 404, "ErrHTC.Mst_DealerBankAccount_IsNotFound", $"Không tìm thấy tài khoản '{acc}' của đại lý '{dc}'.", null);

        // Partial PUT anti-wipe
        if (rq.Idx.HasValue) entity.Idx = rq.Idx.Value;
        if (!string.IsNullOrWhiteSpace(rq.AccountName)) entity.AccountName = rq.AccountName.Trim();
        if (!string.IsNullOrWhiteSpace(rq.AccountBankName)) entity.AccountBankName = rq.AccountBankName.Trim();
        if (rq.AccountBankBin != null) entity.AccountBankBin = rq.AccountBankBin.Trim();
        if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
        if (rq.Remark != null) entity.Remark = rq.Remark;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(string? dealerCode, string? accountNo)
    {
        if (string.IsNullOrWhiteSpace(dealerCode) || string.IsNullOrWhiteSpace(accountNo))
            return new(false, 400, "ErrHTC.Mst_DealerBankAccount_Get", "Thiếu DealerCode hoặc AccountNo.", null);

        var dc = dealerCode.Trim();
        var acc = accountNo.Trim();
        var entity = await db.MstDealerBankAccounts.FirstOrDefaultAsync(x => x.DealerCode == dc && x.AccountNo == acc);
        if (entity == null)
            return new(false, 404, "ErrHTC.Mst_DealerBankAccount_IsNotFound", $"Không tìm thấy tài khoản '{acc}' của đại lý '{dc}'.", null);

        db.MstDealerBankAccounts.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", $"Đã xóa tài khoản '{acc}'.", new { dealerCode = dc, accountNo = acc });
    }
}
