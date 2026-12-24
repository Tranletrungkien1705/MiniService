using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerInvStockDto
{
    public string? StockNo { get; set; }
    public string? DealerCode { get; set; }
    public string? StockName { get; set; }
    public string? Contact { get; set; }
    public string? Address { get; set; }
    public string? Email { get; set; }
    public string? Telephone { get; set; }
    public string? Fax { get; set; }
    public string? Mobi { get; set; }
    public string? Manager { get; set; }
    public string? Description { get; set; }
    public string? IsActive { get; set; }
}

public interface ISerInvStockService
{
    Task<SerPagedData<object>> SearchHQAsync(string? stockNo, string? dealerCode, string? stockName, string? address, string? isActive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(string? stockNo, string? dealerCode, string? stockName, string? address, string? isActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode);
    Task<SerApiResult<object>> GetByStockNoHQAsync(string? stockNo, string? dealerCode);
    Task<SerApiResult<object>> GetByStockNoDLAsync(string? stockNo, string? dealerCode);
    Task<SerApiResult<object>> CreateAsync(SerInvStockDto? rq, string actor, bool isHq = false);
    Task<SerApiResult<object>> UpdateAsync(SerInvStockDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> DeleteAsync(string? stockNo, string? dealerCode, string actor);
    Task<SerApiResult<object>> ImportAsync(List<SerInvStockDto>? rows, string? dealerCode, string actor);
    byte[] ExportTemplateCsv();
    Task<byte[]> ExportCsvAsync(string? stockNo, string? dealerCode, string? stockName, string? address, string? isActive, bool dealerExact);
}

/// <summary>
/// Port 1:1 SerInvStockController.cs (12 actions) &amp; BizCarSv.Inventory.Master.cs — Ser_Inv_Stock (16 cột nghiệp vụ).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerInvStockController.cs
/// </summary>
public class SerInvStockService(AppDbContext db) : ISerInvStockService
{
    private static object Project(SerInvStock x) => new
    {
        x.Id,
        x.StockNo,
        x.DealerCode,
        x.StockName,
        x.Contact,
        x.Address,
        x.Email,
        x.Telephone,
        x.Fax,
        x.Mobi,
        x.Manager,
        x.Description,
        x.IsActive,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private IQueryable<SerInvStock> BuildQuery(string? stockNo, string? dealerCode, bool dealerExact, string? stockName, string? address, string? isActive)
    {
        var q = db.SerInvStocks.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(stockNo))
        {
            var code = stockNo.Trim().ToUpperInvariant();
            q = q.Where(x => x.StockNo == code);
        }
        if (!string.IsNullOrWhiteSpace(stockName))
        {
            var p = SerDebitPaymentCore.LikePattern(stockName);
            q = q.Where(x => EF.Functions.Like(x.StockName, p, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(address))
        {
            var p = SerDebitPaymentCore.LikePattern(address);
            q = q.Where(x => EF.Functions.Like(x.Address, p, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var a = isActive.Trim();
            q = q.Where(x => x.IsActive == a);
        }
        return q;
    }

    private static async Task<SerPagedData<object>> PageAsync(IQueryable<SerInvStock> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.StockNo).ThenBy(x => x.DealerCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public Task<SerPagedData<object>> SearchHQAsync(string? stockNo, string? dealerCode, string? stockName, string? address, string? isActive, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(stockNo, dealerCode, dealerExact: false, stockName, address, isActive), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(string? stockNo, string? dealerCode, string? stockName, string? address, string? isActive, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(stockNo, dealerCode, dealerExact: true, stockName, address, isActive), pageIndex, pageSize);

    public async Task<SerApiResult<object>> GetAllActiveAsync(string? dealerCode)
    {
        var q = db.SerInvStocks.AsNoTracking().Where(x => x.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var rows = await q.OrderBy(x => x.StockNo).AsNoTracking().ToListAsync();
        return new(true, 200, "0", "OK", new { Lst_Ser_Inv_Stock = rows.Select(Project).ToList() });
    }

    public async Task<SerApiResult<object>> GetByStockNoHQAsync(string? stockNo, string? dealerCode)
        => await GetByStockNoCoreAsync(stockNo, dealerCode);

    public async Task<SerApiResult<object>> GetByStockNoDLAsync(string? stockNo, string? dealerCode)
        => await GetByStockNoCoreAsync(stockNo, dealerCode);

    private async Task<SerApiResult<object>> GetByStockNoCoreAsync(string? stockNo, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(stockNo))
            return new(false, 400, "ErrCarSv.Ser_Inv_Stock_StockNoNotFound", "Mã kho không được trống.", null);
        var code = stockNo.Trim().ToUpperInvariant();
        var q = db.SerInvStocks.AsNoTracking().Where(x => x.StockNo == code);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var item = await q.FirstOrDefaultAsync();
        if (item == null)
            return new(false, 404, "ErrCarSv.Ser_Inv_Stock_StockNoNotFound", $"Không tìm thấy kho {code}.", null);
        return new(true, 200, "0", "OK", Project(item));
    }

    public async Task<SerApiResult<object>> CreateAsync(SerInvStockDto? rq, string actor, bool isHq = false)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Create_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.StockNo))
            return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Create_InvalidStockNo", "Mã kho không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.StockName))
            return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Create_InvalidStockName", "Tên kho không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.Address))
            return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Create_InvalidAddress", "Địa chỉ kho (Address) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.DealerCode))
            return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Create_InvalidDealerCode", "Mã đại lý không được trống.", null);

        var stockNo = rq.StockNo.Trim().ToUpperInvariant();
        var dealer = rq.DealerCode.Trim().ToUpperInvariant();

        if (await db.SerInvStocks.AnyAsync(x => x.DealerCode == dealer && x.StockNo == stockNo))
            return new(false, 409, "ErrCarSv.Ser_Inv_Stock_Create_StockNoExist", $"Mã kho {stockNo} đã tồn tại tại đại lý {dealer}.", null);

        var now = DateTime.Now;
        var entity = new SerInvStock
        {
            StockNo = stockNo,
            DealerCode = dealer,
            StockName = rq.StockName.Trim(),
            Contact = rq.Contact?.Trim(),
            Address = rq.Address.Trim(),
            Email = rq.Email?.Trim(),
            Telephone = rq.Telephone?.Trim(),
            Fax = rq.Fax?.Trim(),
            Mobi = rq.Mobi?.Trim(),
            Manager = rq.Manager?.Trim(),
            Description = rq.Description?.Trim(),
            IsActive = string.IsNullOrWhiteSpace(rq.IsActive) ? "1" : rq.IsActive.Trim(),
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor
        };
        db.SerInvStocks.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", isHq ? "CreatedHQ" : "Created", Project(entity));
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerInvStockDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Update_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.StockNo))
            return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Update_InvalidStockNo", "Mã kho không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.StockName))
            return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Update_InvalidStockName", "Tên kho không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.Address))
            return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Update_InvalidAddress", "Địa chỉ kho (Address) không được trống.", null);
        var dealer = (!string.IsNullOrWhiteSpace(scopedDealer) ? scopedDealer.Trim() : rq.DealerCode?.Trim())?.ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(dealer))
            return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Update_InvalidDealerCode", "Mã đại lý không được trống.", null);

        var stockNo = rq.StockNo.Trim().ToUpperInvariant();
        // Bắt buộc lọc DealerCode ngay trong query để chặn thao tác chéo đại lý
        var entity = await db.SerInvStocks.FirstOrDefaultAsync(x => x.StockNo == stockNo && x.DealerCode == dealer);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Inv_Stock_NotExist", $"Không tìm thấy kho {stockNo} thuộc đại lý {dealer}.", null);

        entity.StockName = rq.StockName.Trim();
        entity.Address = rq.Address.Trim();
        if (rq.Contact != null) entity.Contact = rq.Contact.Trim();
        if (rq.Email != null) entity.Email = rq.Email.Trim();
        if (rq.Telephone != null) entity.Telephone = rq.Telephone.Trim();
        if (rq.Fax != null) entity.Fax = rq.Fax.Trim();
        if (rq.Mobi != null) entity.Mobi = rq.Mobi.Trim();
        if (rq.Manager != null) entity.Manager = rq.Manager.Trim();
        if (rq.Description != null) entity.Description = rq.Description.Trim();
        if (!string.IsNullOrWhiteSpace(rq.IsActive))
        {
            var active = rq.IsActive.Trim();
            if (active is not ("0" or "1"))
                return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Update_InvalidIsActive", "Trạng thái chỉ nhận 1 (đang dùng) hoặc 0 (ngừng).", null);
            if (active == "0" && await StopErrAsync(entity) is { } stopErr)
            {
                db.ChangeTracker.Clear();
                return stopErr;
            }
            entity.IsActive = active;
        }
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Updated", Project(entity));
    }

    /// <summary>Lý do không được xóa hoặc ngừng kho; null là được.</summary>
    private async Task<SerApiResult<object>?> StopErrAsync(SerInvStock entity)
    {
        // BizCarSv.Inventory.Master.cs:1174-1197 — không được xóa kho duy nhất còn hoạt động & không xóa khi có vị trí kho đang hoạt động
        var activeCount = await db.SerInvStocks.CountAsync(x => x.DealerCode == entity.DealerCode && x.IsActive == "1");
        if (activeCount <= 1 && entity.IsActive == "1")
            return new(false, 400, "ErrCarSv.Ser_Inv_Stock_NotDeleteOnlyOneStock", "Không thể xóa hoặc ngừng kho duy nhất của đại lý.", null);

        if (await db.SerMstLocations.AnyAsync(x => x.StockNo == entity.StockNo && x.DealerCode == entity.DealerCode && x.IsActive == "1"))
            return new(false, 400, "ErrCarSv.Ser_Inv_StockNoInLocation_Exist", $"Kho {entity.StockNo} đang có vị trí lưu kho hoạt động, không thể xóa hoặc ngừng.", null);
        return null;
    }

    public async Task<SerApiResult<object>> DeleteAsync(string? stockNo, string? dealerCode, string actor)
    {
        if (string.IsNullOrWhiteSpace(stockNo))
            return new(false, 400, "ErrCarSv.Ser_Inv_Stock_StockNoNotFound", "Mã kho không được trống.", null);
        var code = stockNo.Trim().ToUpperInvariant();

        var q = db.SerInvStocks.Where(x => x.StockNo == code);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Inv_Stock_NotExist", $"Không tìm thấy kho {code}.", null);

        if (await StopErrAsync(entity) is { } stopErr) return stopErr;

        db.SerInvStocks.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Deleted", new { StockNo = code, DealerCode = entity.DealerCode, DeletedBy = actor });
    }

    public async Task<SerApiResult<object>> ImportAsync(List<SerInvStockDto>? rows, string? dealerCode, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Import_InvalidExcelFileEmpty", "Danh sách import trống.", null);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var imported = new List<object>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var r in rows)
            {
                var dc = !string.IsNullOrWhiteSpace(dealerCode) ? dealerCode.Trim().ToUpperInvariant() : r.DealerCode?.Trim().ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(dc))
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Import_InvalidDealerCode", "Thiếu mã đại lý.", null);
                }
                if (string.IsNullOrWhiteSpace(r.StockNo))
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Import_InvalidStockNo", "Thiếu mã kho.", null);
                }
                if (string.IsNullOrWhiteSpace(r.StockName))
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Import_InvalidStockName", "Thiếu tên kho.", null);
                }
                if (string.IsNullOrWhiteSpace(r.Address))
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Import_InvalidAddress", "Thiếu địa chỉ kho (Address).", null);
                }

                var stockNo = r.StockNo.Trim().ToUpperInvariant();
                var key = $"{dc}::{stockNo}";
                if (!seen.Add(key))
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 400, "ErrCarSv.Ser_Inv_Stock_Import_InvalidDuplicate", $"Trùng mã kho {stockNo} trong file import.", null);
                }
                if (await db.SerInvStocks.AnyAsync(x => x.DealerCode == dc && x.StockNo == stockNo))
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new(false, 409, "ErrCarSv.Ser_Inv_Stock_Import_StockNoExist", $"Mã kho {stockNo} đã tồn tại tại đại lý {dc}.", null);
                }

                var now = DateTime.Now;
                var e = new SerInvStock
                {
                    StockNo = stockNo,
                    DealerCode = dc,
                    StockName = r.StockName.Trim(),
                    Contact = r.Contact?.Trim(),
                    Address = r.Address.Trim(),
                    Email = r.Email?.Trim(),
                    Telephone = r.Telephone?.Trim(),
                    Fax = r.Fax?.Trim(),
                    Mobi = r.Mobi?.Trim(),
                    Manager = r.Manager?.Trim(),
                    Description = r.Description?.Trim(),
                    IsActive = string.IsNullOrWhiteSpace(r.IsActive) ? "1" : r.IsActive.Trim(),
                    CreatedDate = now,
                    CreatedBy = actor,
                    LogLUDateTime = now,
                    LogLUBy = actor
                };
                db.SerInvStocks.Add(e);
                imported.Add(Project(e));
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", $"Imported {imported.Count} kho.", imported);
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public byte[] ExportTemplateCsv()
        => Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("StockNo,DealerCode,StockName,Address,Contact,Telephone,Mobi,Email,Manager,Description,IsActive\r\nKHO03,VNN054,Kho phụ tùng 3,Hà Nội,Nguyễn A,0243111222,0904000111,kho@dealer.vn,Quản lý A,Mô tả,1\r\n")).ToArray();

    public async Task<byte[]> ExportCsvAsync(string? stockNo, string? dealerCode, string? stockName, string? address, string? isActive, bool dealerExact)
    {
        var list = await BuildQuery(stockNo, dealerCode, dealerExact, stockName, address, isActive)
            .OrderBy(x => x.StockNo).ThenBy(x => x.DealerCode).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("StockNo,DealerCode,StockName,Address,Contact,Telephone,Mobi,Email,Manager,IsActive");
        foreach (var x in list)
            sb.AppendLine(string.Join(",", Csv(x.StockNo), Csv(x.DealerCode), Csv(x.StockName), Csv(x.Address), Csv(x.Contact), Csv(x.Telephone), Csv(x.Mobi), Csv(x.Email), Csv(x.Manager), Csv(x.IsActive)));
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private static string Csv(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
}
