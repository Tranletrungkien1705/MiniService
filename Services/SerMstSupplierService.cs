using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstSupplierDto
{
    public string? SupplierID { get; set; }
    public string? SupplierCode { get; set; }
    public string? SupplierName { get; set; }
    public string? DealerCode { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Fax { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? IsActive { get; set; }
}

public interface ISerMstSupplierService
{
    Task<SerPagedData<object>> SearchAsync(string? supplierCode, string? supplierName, string? dealerCode, string? isActive, int pageIndex, int pageSize, string? address = null);
    Task<List<object>> GetAllActiveAsync(string? dealerCode);
    Task<List<object>> GetForSerOrderPartDLAsync(string? dealerCode);
    Task<SerApiResult<object>> CreateAsync(SerMstSupplierDto? dto, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerMstSupplierDto? dto, string actor);
    Task<SerApiResult<object>> DeleteAsync(string supplierId, string? supplierCode);
    Task<SerApiResult<object>> ImportAsync(List<SerMstSupplierDto>? rows, string actor);
    Task<string> BuildExportCsvAsync(string? supplierCode, string? supplierName, string? dealerCode, string? isActive, string? address = null);
    string BuildTemplateCsv();
}

/// <summary>
/// Port 1:1 SerMstSupplierController.cs (13 actions) &amp; BizCarSv.Inventory.Master.cs — Ser_Mst_Supplier (14 cột).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerMstSupplierController.cs
/// </summary>
public class SerMstSupplierService(AppDbContext db) : ISerMstSupplierService
{
    private IQueryable<SerMstSupplier> BuildQuery(string? supplierCode, string? supplierName, string? dealerCode, string? isActive, string? address = null)
    {
        var q = db.SerMstSuppliers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(supplierCode)) { var sc = $"%{supplierCode.Trim()}%"; q = q.Where(x => EF.Functions.Like(x.SupplierCode, sc)); }
        if (!string.IsNullOrWhiteSpace(supplierName)) { var kw = $"%{supplierName.Trim()}%"; q = q.Where(x => EF.Functions.Like(x.SupplierName, kw)); }
        if (!string.IsNullOrWhiteSpace(address)) { var addr = $"%{address.Trim()}%"; q = q.Where(x => EF.Functions.Like(x.Address ?? "", addr)); }
        if (!string.IsNullOrWhiteSpace(dealerCode)) { var dc = dealerCode.Trim(); q = q.Where(x => x.DealerCode == dc); }
        if (!string.IsNullOrWhiteSpace(isActive)) { var ia = isActive.Trim(); q = q.Where(x => x.IsActive == ia); }
        return q;
    }

    private static object Project(SerMstSupplier s) => new
    {
        s.Id,
        s.SupplierID,
        s.SupplierCode,
        s.SupplierName,
        s.DealerCode,
        s.Address,
        s.Phone,
        s.Fax,
        s.ContactName,
        s.ContactPhone,
        s.IsActive,
        s.CreatedDate,
        s.CreatedBy,
        s.LogLUDateTime,
        s.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchAsync(string? supplierCode, string? supplierName, string? dealerCode, string? isActive, int pageIndex, int pageSize, string? address = null)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(supplierCode, supplierName, dealerCode, isActive, address);
        var total = await q.CountAsync();
        var items = await q.OrderBy(x => x.SupplierCode).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items.Select(Project).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<List<object>> GetAllActiveAsync(string? dealerCode)
        => (await BuildQuery(null, null, dealerCode, "1").OrderBy(x => x.SupplierCode).ToListAsync()).Select(Project).ToList();

    public async Task<List<object>> GetForSerOrderPartDLAsync(string? dealerCode)
        => (await BuildQuery(null, null, dealerCode, "1").OrderBy(x => x.SupplierCode).ToListAsync()).Select(Project).ToList();

    public Task<SerApiResult<object>> CreateAsync(SerMstSupplierDto? dto, string actor) => StockTx.RunAsync(db, () => CreateCoreAsync(dto, actor), r => r.Ok);

    private async Task<SerApiResult<object>> CreateCoreAsync(SerMstSupplierDto? dto, string actor)
    {
        if (dto == null)
            return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Create", "Dữ liệu nhà cung cấp không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(dto.SupplierCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Create_InvalidSupplierCode", "Mã nhà cung cấp không được trống.", null);
        if (string.IsNullOrWhiteSpace(dto.SupplierName))
            return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Create_InvalidSupplierName", "Tên nhà cung cấp không được trống.", null);
        if (string.IsNullOrWhiteSpace(dto.Address))
            return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Create_InvalidAddress", "Địa chỉ (Address) không được trống.", null);

        var code = dto.SupplierCode.Trim().ToUpperInvariant();
        if (await db.SerMstSuppliers.AnyAsync(x => x.SupplierCode == code))
            return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Exist", $"Mã nhà cung cấp '{code}' đã tồn tại.", null);

        var supId = string.IsNullOrWhiteSpace(dto.SupplierID)
            ? $"SUP_{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}"
            : dto.SupplierID.Trim();
        if (await db.SerMstSuppliers.AnyAsync(x => x.SupplierID == supId))
            return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Exist", $"ID nhà cung cấp '{supId}' đã tồn tại.", null);
        var now = DateTime.Now;

        var entity = new SerMstSupplier
        {
            SupplierID = supId,
            SupplierCode = code,
            SupplierName = dto.SupplierName.Trim(),
            DealerCode = string.IsNullOrWhiteSpace(dto.DealerCode) ? "VNN054" : dto.DealerCode.Trim(),
            Address = dto.Address.Trim(),
            Phone = dto.Phone,
            Fax = dto.Fax,
            ContactName = dto.ContactName,
            ContactPhone = dto.ContactPhone,
            IsActive = string.IsNullOrWhiteSpace(dto.IsActive) ? "1" : dto.IsActive.Trim(),
            CreatedDate = now,
            CreatedBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor
        };

        db.SerMstSuppliers.Add(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Tạo nhà cung cấp thành công.", Project(entity));
    }

    public Task<SerApiResult<object>> UpdateAsync(SerMstSupplierDto? dto, string actor) => StockTx.RunAsync(db, () => UpdateCoreAsync(dto, actor), r => r.Ok);

    private async Task<SerApiResult<object>> UpdateCoreAsync(SerMstSupplierDto? dto, string actor)
    {
        if (dto == null)
            return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Update", "Dữ liệu nhà cung cấp không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(dto.SupplierID))
            return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Update_SupplierIDEmpty", "SupplierID không được trống.", null);

        var sid = dto.SupplierID.Trim();
        var entity = await db.SerMstSuppliers.FirstOrDefaultAsync(x => x.SupplierID == sid);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_Supplier_NotFound", $"Không tìm thấy nhà cung cấp SupplierID={sid}.", null);

        // Partial PUT anti-wipe
        var newCode = (dto.SupplierCode ?? entity.SupplierCode).Trim().ToUpperInvariant();
        var newName = (dto.SupplierName ?? entity.SupplierName).Trim();
        var newAddr = (dto.Address ?? entity.Address ?? "").Trim();

        if (string.IsNullOrWhiteSpace(newCode))
            return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Update_InvalidSupplierCode", "Mã nhà cung cấp không được trống.", null);
        if (string.IsNullOrWhiteSpace(newName))
            return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Update_InvalidSupplierName", "Tên nhà cung cấp không được trống.", null);
        if (string.IsNullOrWhiteSpace(newAddr))
            return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Update_InvalidAddress", "Địa chỉ (Address) không được trống.", null);
        if (await db.SerMstSuppliers.AnyAsync(x => x.SupplierCode == newCode && x.Id != entity.Id))
            return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Exist", $"Mã nhà cung cấp '{newCode}' đã tồn tại.", null);

        entity.SupplierCode = newCode;
        entity.SupplierName = newName;
        entity.Address = newAddr;
        if (dto.DealerCode != null) entity.DealerCode = dto.DealerCode.Trim();
        if (dto.Phone != null) entity.Phone = dto.Phone;
        if (dto.Fax != null) entity.Fax = dto.Fax;
        if (dto.ContactName != null) entity.ContactName = dto.ContactName;
        if (dto.ContactPhone != null) entity.ContactPhone = dto.ContactPhone;
        if (dto.IsActive?.Trim() is "0" or "1") entity.IsActive = dto.IsActive.Trim();
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;

        await db.SaveChangesAsync();
        return new(true, 200, "0", "Cập nhật nhà cung cấp thành công.", Project(entity));
    }

    public async Task<SerApiResult<object>> DeleteAsync(string supplierId, string? supplierCode)
    {
        if (string.IsNullOrWhiteSpace(supplierId))
            return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Delete_SupplierIDEmpty", "SupplierID không được trống.", null);

        var sid = supplierId.Trim();
        var entity = await db.SerMstSuppliers.FirstOrDefaultAsync(x => x.SupplierID == sid);
        if (entity == null)
            return new(false, 404, "ErrCarSv.Ser_Mst_Supplier_NotFound", $"Không tìm thấy nhà cung cấp SupplierID={sid}.", null);

        var inUse = await db.SerInvStockIns.AnyAsync(s => s.SupplierID == sid)
            || await db.SerOrderParts.AnyAsync(o => o.SupplierID == sid)
            || await db.SerSupplierPayments.AnyAsync(p => p.SupplierID == sid);
        if (inUse)
            return new(false, 400, "ErrCarSv.Ser_Inv_StockIn_Exist_NotDelete_Supplier",
                $"Nhà cung cấp '{entity.SupplierCode}' đã phát sinh giao dịch nhập/đặt/trả hàng, không thể xóa.", null);

        db.SerMstSuppliers.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", $"Đã xóa nhà cung cấp {entity.SupplierCode}.", new { supplierID = sid, entity.SupplierCode });
    }

    public async Task<SerApiResult<object>> ImportAsync(List<SerMstSupplierDto>? rows, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Import_InvalidExcelFileEmpty", "Danh sách import nhà cung cấp rỗng.", null);

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.SupplierCode))
                return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Import_InvalidSupplierCode", "SupplierCode không được trống.", null);
            var code = r.SupplierCode.Trim().ToUpperInvariant();
            if (!seen.Add(code))
                return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Import_InvalidDuplicate", $"SupplierCode '{code}' bị trùng lặp trong file.", null);
            if (string.IsNullOrWhiteSpace(r.SupplierName))
                return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Import_InvalidSupplierName", $"SupplierName của '{code}' không được trống.", null);
            if (string.IsNullOrWhiteSpace(r.Address))
                return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Import_InvalidAddress", $"Address của '{code}' không được trống.", null);
            if (await db.SerMstSuppliers.AnyAsync(x => x.SupplierCode == code))
                return new(false, 400, "ErrCarSv.Ser_Mst_Supplier_Import_SupplierCodeExist", $"SupplierCode '{code}' đã tồn tại trong hệ thống.", null);
        }

        var now = DateTime.Now;
        foreach (var r in rows)
        {
            var code = r.SupplierCode!.Trim().ToUpperInvariant();
            db.SerMstSuppliers.Add(new SerMstSupplier
            {
                SupplierID = $"SUP_{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                SupplierCode = code,
                SupplierName = r.SupplierName!.Trim(),
                DealerCode = string.IsNullOrWhiteSpace(r.DealerCode) ? "VNN054" : r.DealerCode.Trim(),
                Address = r.Address!.Trim(),
                Phone = r.Phone,
                Fax = r.Fax,
                ContactName = r.ContactName,
                ContactPhone = r.ContactPhone,
                IsActive = "1",
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLUBy = actor
            });
        }
        await db.SaveChangesAsync();
        return new(true, 200, "0", $"Import thành công {rows.Count} nhà cung cấp.", new { added = rows.Count });
    }

    public async Task<string> BuildExportCsvAsync(string? supplierCode, string? supplierName, string? dealerCode, string? isActive, string? address = null)
    {
        var list = await BuildQuery(supplierCode, supplierName, dealerCode, isActive, address).OrderBy(x => x.SupplierCode).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("SupplierID,SupplierCode,SupplierName,DealerCode,Address,Phone,Fax,ContactName,ContactPhone,IsActive");
        foreach (var s in list)
            sb.AppendLine($"{Csv(s.SupplierID)},{Csv(s.SupplierCode)},{Csv(s.SupplierName)},{Csv(s.DealerCode)},{Csv(s.Address)},{Csv(s.Phone)},{Csv(s.Fax)},{Csv(s.ContactName)},{Csv(s.ContactPhone)},{Csv(s.IsActive)}");
        return sb.ToString();
    }

    public string BuildTemplateCsv()
        => "SupplierCode,SupplierName,Address,Phone,Fax,ContactName,ContactPhone\nNCC_DEMO,Công ty Phụ tùng Demo,123 Giải Phóng Hà Nội,02438889999,,Nguyễn Văn A,0901234567\n";

    private static string Csv(string? v) => $"\"{(v ?? "").Replace("\"", "\"\"")}\"";
}
