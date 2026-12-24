using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerPartOODto
{
    public string? DealerCode { get; set; }
    public string? PartCode { get; set; }
    public string? VieName { get; set; }
    public decimal? SoLuongNo { get; set; }
    public decimal? SoLuongTra { get; set; }
    public string? CVDV { get; set; }
    public string? OOPlateNo { get; set; }
    public string? LoaiXe { get; set; }
    public DateTime? NgayDatHang { get; set; }
    public DateTime? NgayVeDuKien { get; set; }
    public DateTime? NgayHenTra { get; set; }
    public string? GhiChu { get; set; }
}

public class SerMstPartSPShareItemDto
{
    public int PartID { get; set; }
    public decimal QuantityShare { get; set; }
    public string? Remark { get; set; }
}

public class SerMstPartSPCreateDto
{
    public string? DealerCode { get; set; }
    public List<SerMstPartSPShareItemDto>? Lst_SP_SharePart_Detail { get; set; }
}

public interface ISerPartOOService
{
    Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? partCode, string? plateNo, string? cvdv, bool isWarehouse, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByKeyAsync(string? dealerCode, string? plateNo, string? partCode);
    Task<SerApiResult<object>> CreateDLAsync(SerPartOODto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> UpdateDLAsync(SerPartOODto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> ImportDLAsync(List<SerPartOODto>? rows, string? scopedDealer, string actor);
    Task<byte[]> ExportCsvAsync(string? dealerCode, string? partCode, string? plateNo, string? cvdv, bool isWarehouse);
    byte[] ExportTemplateCsv();
}

public class SerPartOOService(AppDbContext db) : ISerPartOOService
{
    private static object Project(SerPartOO x) => new
    {
        x.Id, x.DealerCode, x.PartID, x.PartCode, x.VieName, x.SoLuongNo, x.SoLuongTra, x.CVDV,
        x.OOPlateNo, x.LoaiXe, x.NgayDatHang, x.NgayVeDuKien, x.NgayHenTra, x.GhiChu,
        x.CreatedDate, x.CreatedBy, x.LogLUDateTime, x.LogLUBy
    };

    private IQueryable<SerPartOO> BuildQuery(string? dealerCode, string? partCode, string? plateNo, string? cvdv, bool isWarehouse)
    {
        var q = db.SerPartOOs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!isWarehouse)
            q = q.Where(x => x.SoLuongNo > x.SoLuongTra);
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pat = SerDebitPaymentCore.LikePattern(partCode);
            q = q.Where(x => EF.Functions.Like(x.PartCode, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(x => EF.Functions.Like(x.OOPlateNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(cvdv))
        {
            var pat = SerDebitPaymentCore.LikePattern(cvdv);
            q = q.Where(x => x.CVDV != null && EF.Functions.Like(x.CVDV, pat, "\\"));
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? partCode, string? plateNo, string? cvdv, bool isWarehouse, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var q = BuildQuery(dealerCode, partCode, plateNo, cvdv, isWarehouse);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<SerApiResult<object>> GetByKeyAsync(string? dealerCode, string? plateNo, string? partCode)
    {
        if (string.IsNullOrWhiteSpace(plateNo))
            return new(false, 400, "ErridNCarService.SerPartOO_CreateDL_InvalidOOPlateNoNullOrEmpty", "Biển số xe không được trống.", null);
        if (string.IsNullOrWhiteSpace(partCode))
            return new(false, 400, "ErridNCarService.SerPartOO_CreateDL_InvalidPartCodeNullOrEmpty", "Mã phụ tùng không được trống.", null);

        var pl = plateNo.Trim().ToUpperInvariant();
        var pc = partCode.Trim().ToUpperInvariant();
        var q = db.SerPartOOs.AsNoTracking().Where(x => x.OOPlateNo == pl && x.PartCode == pc);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        var row = await q.FirstOrDefaultAsync();
        if (row == null)
            return new(false, 404, "ErridNCarService.SerPartOO_ImportDL_PartCodeNotFound", $"Không tìm thấy phụ tùng nợ '{pc}' cho xe '{pl}'.", null);
        return new(true, 200, "0", "OK", Project(row));
    }

    private static readonly Regex PlateRegex = new(@"^(?:([1-9]{1}[0-9]{0,1}[A-Z]{1,2}[-]{1}(?:[0-9]{4,5}|[0-9]{3}[.][0-9]{2}))|([A-Z]{2}[-]{1}(?:[0-9]{4,5}|[0-9]{3}[.][0-9]{2})))$", RegexOptions.Compiled);

    private static SerApiResult<object>? ValidateQuantities(SerPartOODto rq, bool isUpdate, bool isImport = false)
    {
        if (string.IsNullOrWhiteSpace(rq.OOPlateNo))
            return new(false, 400, isImport ? "ErridNCarService.SerPartOO_ImportDL_InvalidOOPlateNoNullOrEmpty" : (isUpdate ? "ErridNCarService.SerPartOO_UpdateDL_InvalidOOPlateNoNullOrEmpty" : "ErridNCarService.SerPartOO_CreateDL_InvalidOOPlateNoNullOrEmpty"), "Biển số xe không được trống.", null);
        if (!PlateRegex.IsMatch(rq.OOPlateNo.Trim().ToUpperInvariant()))
            return new(false, 400, isImport ? "ErridNCarService.SerPartOO_ImportDL_InvalidOOPlateNoValue" : (isUpdate ? "ErridNCarService.SerPartOO_UpdateDL_InvalidOOPlateNoValue" : "ErridNCarService.SerPartOO_CreateDL_InvalidOOPlateNoValue"), "Biển số xe không đúng định dạng.", null);
        if (string.IsNullOrWhiteSpace(rq.PartCode))
            return new(false, 400, isImport ? "ErridNCarService.SerPartOO_ImportDL_InvalidPartCodeNullOrEmpty" : "ErridNCarService.SerPartOO_CreateDL_InvalidPartCodeNullOrEmpty", "Mã phụ tùng không được trống.", null);
        if (!isUpdate && !rq.SoLuongNo.HasValue)
            return new(false, 400, isImport ? "ErridNCarService.SerPartOO_ImportDL_InvalidSoLuongNoNullOrEmpty" : "ErridNCarService.SerPartOO_CreateDL_InvalidSoLuongNoNullOrEmpty", "Số lượng nợ không được trống.", null);
        if (rq.SoLuongNo.HasValue && rq.SoLuongNo.Value <= 0)
            return new(false, 400, isUpdate ? "ErridNCarService.Ser_Part_OO_Update_Invalid_SoLuongNo" : "ErridNCarService.Ser_Part_OO_Create_Invalid_SoLuongNo01", "Số lượng nợ phải > 0.", null);
        if (rq.SoLuongTra.HasValue && rq.SoLuongTra.Value < 0)
            return new(false, 400, isImport ? "ErridNCarService.SerPartOO_ImportDL_SoLuongTraValueSmallerThanZero" : (isUpdate ? "ErridNCarService.SerPartOO_UpdateDL_SoLuongTraValueSmallerThanZero" : "ErridNCarService.SerPartOO_CreateDL_SoLuongTraValueSmallerThanZero"), "Số lượng trả phải >= 0.", null);
        if (rq.SoLuongNo.HasValue && rq.SoLuongTra.HasValue && rq.SoLuongTra.Value > rq.SoLuongNo.Value)
            return new(false, 400, isImport ? "ErridNCarService.SerPartOO_ImportDL_SoLuongTraSmallerThanSoLuongNo" : (isUpdate ? "ErridNCarService.SerPartOO_UpdateDL_SoLuongTraSmallerThanSoLuongNo" : "ErridNCarService.SerPartOO_CreateDL_SoLuongTraSmallerThanSoLuongNo"), "Số lượng trả không được lớn hơn số lượng nợ.", null);
        return null;
    }

    public async Task<SerApiResult<object>> CreateDLAsync(SerPartOODto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErridNCarService.SerPartOO_CreateDL_InvalidOOPlateNoNullOrEmpty", "Dữ liệu đầu vào không hợp lệ.", null);
        var err = ValidateQuantities(rq, isUpdate: false);
        if (err != null) return err;

        var dealer = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        if (string.IsNullOrWhiteSpace(dealer)) dealer = "VNN054";
        var pl = rq.OOPlateNo!.Trim().ToUpperInvariant();
        var pc = rq.PartCode!.Trim().ToUpperInvariant();

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            if (await db.SerPartOOs.AnyAsync(x => x.DealerCode == dealer && x.OOPlateNo == pl && x.PartCode == pc))
            {
                await tx.RollbackAsync();
                return new(false, 409, "ErridNCarService.SerPartOO_ImportDL_DuplicateData", $"Bản ghi nợ phụ tùng {pl}/{pc} đã tồn tại.", null);
            }
            var part = await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Code == pc);
            var entity = new SerPartOO
            {
                DealerCode = dealer,
                PartID = part?.Id ?? 0,
                PartCode = pc,
                VieName = rq.VieName?.Trim() ?? part?.Name ?? pc,
                SoLuongNo = rq.SoLuongNo ?? 0m,
                SoLuongTra = rq.SoLuongTra ?? 0m,
                CVDV = rq.CVDV?.Trim(),
                OOPlateNo = pl,
                LoaiXe = rq.LoaiXe?.Trim(),
                NgayDatHang = rq.NgayDatHang,
                NgayVeDuKien = rq.NgayVeDuKien,
                NgayHenTra = rq.NgayHenTra,
                GhiChu = rq.GhiChu?.Trim(),
                CreatedDate = DateTime.Now,
                CreatedBy = actor,
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            };
            db.SerPartOOs.Add(entity);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", Project(entity));
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> UpdateDLAsync(SerPartOODto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErridNCarService.SerPartOO_UpdateDL_InvalidOOPlateNoNullOrEmpty", "Dữ liệu đầu vào không hợp lệ.", null);
        var err = ValidateQuantities(rq, isUpdate: true);
        if (err != null) return err;

        var dealer = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        var pl = rq.OOPlateNo!.Trim().ToUpperInvariant();
        var pc = rq.PartCode!.Trim().ToUpperInvariant();

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var q = db.SerPartOOs.Where(x => x.OOPlateNo == pl && x.PartCode == pc);
            if (!string.IsNullOrWhiteSpace(dealer)) q = q.Where(x => x.DealerCode == dealer);
            var row = await q.FirstOrDefaultAsync();
            if (row == null)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErridNCarService.SerPartOO_ImportDL_PartCodeNotFound", $"Không tìm thấy phụ tùng nợ {pl}/{pc}.", null);
            }
            var newNo = rq.SoLuongNo ?? row.SoLuongNo;
            var newTra = rq.SoLuongTra ?? row.SoLuongTra;
            if (newTra > newNo)
            {
                await tx.RollbackAsync();
                return new(false, 400, "ErridNCarService.SerPartOO_UpdateDL_SoLuongTraSmallerThanSoLuongNo", "Số lượng trả không được lớn hơn số lượng nợ.", null);
            }
            row.SoLuongNo = newNo;
            row.SoLuongTra = newTra;
            if (rq.VieName != null) row.VieName = rq.VieName.Trim();
            if (rq.CVDV != null) row.CVDV = rq.CVDV.Trim();
            if (rq.LoaiXe != null) row.LoaiXe = rq.LoaiXe.Trim();
            if (rq.NgayDatHang.HasValue) row.NgayDatHang = rq.NgayDatHang;
            if (rq.NgayVeDuKien.HasValue) row.NgayVeDuKien = rq.NgayVeDuKien;
            if (rq.NgayHenTra.HasValue) row.NgayHenTra = rq.NgayHenTra;
            if (rq.GhiChu != null) row.GhiChu = rq.GhiChu.Trim();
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

    public async Task<SerApiResult<object>> ImportDLAsync(List<SerPartOODto>? rows, string? scopedDealer, string actor)
    {
        if (rows == null || rows.Count == 0)
            return new(false, 400, "ErridNCarService.SerPartOO_ImportDL_InvalidExcelFileEmpty", "Danh sách import phụ tùng nợ trống.", null);

        var dealer = SerDebitPaymentCore.NormalizeDealer(scopedDealer);
        if (string.IsNullOrWhiteSpace(dealer)) dealer = "VNN054";
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var imported = 0;
            foreach (var r in rows)
            {
                var err = ValidateQuantities(r, isUpdate: false, isImport: true);
                if (err != null) { await tx.RollbackAsync(); return err; }

                var pl = r.OOPlateNo!.Trim().ToUpperInvariant();
                var pc = r.PartCode!.Trim().ToUpperInvariant();
                if (!seen.Add($"{pl}|{pc}"))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErridNCarService.SerPartOO_ImportDL_DuplicateData", $"Trùng lặp {pl}/{pc} trong file import.", null);
                }
                var part = await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Code == pc);
                if (part == null)
                {
                    await tx.RollbackAsync();
                    return new(false, 404, "ErridNCarService.SerPartOO_ImportDL_PartCodeNotFound", $"Mã phụ tùng '{pc}' không tồn tại trong danh mục.", null);
                }
                var existing = await db.SerPartOOs.FirstOrDefaultAsync(x => x.DealerCode == dealer && x.OOPlateNo == pl && x.PartCode == pc);
                if (existing != null)
                {
                    await tx.RollbackAsync();
                    return new(false, 409, "ErridNCarService.SerPartOO_ImportDL_DuplicateData", $"Dữ liệu {pl}/{pc} đã tồn tại.", null);
                }
                db.SerPartOOs.Add(new SerPartOO
                {
                    DealerCode = dealer,
                    PartID = part.Id,
                    PartCode = pc,
                    VieName = r.VieName?.Trim() ?? part.Name,
                    SoLuongNo = r.SoLuongNo ?? 0m,
                    SoLuongTra = r.SoLuongTra ?? 0m,
                    CVDV = r.CVDV?.Trim(),
                    OOPlateNo = pl,
                    LoaiXe = r.LoaiXe?.Trim(),
                    NgayDatHang = r.NgayDatHang,
                    NgayVeDuKien = r.NgayVeDuKien,
                    NgayHenTra = r.NgayHenTra,
                    GhiChu = r.GhiChu?.Trim(),
                    CreatedDate = DateTime.Now,
                    CreatedBy = actor,
                    LogLUDateTime = DateTime.Now,
                    LogLUBy = actor
                });
                imported++;
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { importedCount = imported });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<byte[]> ExportCsvAsync(string? dealerCode, string? partCode, string? plateNo, string? cvdv, bool isWarehouse)
    {
        var rows = await BuildQuery(dealerCode, partCode, plateNo, cvdv, isWarehouse).OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("DealerCode,OOPlateNo,PartCode,VieName,SoLuongNo,SoLuongTra,CVDV,LoaiXe,NgayDatHang,NgayVeDuKien,NgayHenTra,GhiChu");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                SerCustomerCareHelper.CsvCell(r.DealerCode), SerCustomerCareHelper.CsvCell(r.OOPlateNo),
                SerCustomerCareHelper.CsvCell(r.PartCode), SerCustomerCareHelper.CsvCell(r.VieName),
                r.SoLuongNo, r.SoLuongTra, SerCustomerCareHelper.CsvCell(r.CVDV), SerCustomerCareHelper.CsvCell(r.LoaiXe),
                r.NgayDatHang?.ToString("yyyy-MM-dd") ?? "", r.NgayVeDuKien?.ToString("yyyy-MM-dd") ?? "",
                r.NgayHenTra?.ToString("yyyy-MM-dd") ?? "", SerCustomerCareHelper.CsvCell(r.GhiChu)));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public byte[] ExportTemplateCsv()
        => Encoding.UTF8.GetBytes("OOPlateNo,PartCode,SoLuongNo,SoLuongTra,CVDV,LoaiXe,NgayDatHang,NgayVeDuKien,NgayHenTra,GhiChu\n30A-12345,PT001,2,0,Nguyễn Hoàng Nam,Accent,2026-12-01,2026-12-06,2026-12-07,Mẫu import\n");
}

public interface ISerMstPartSPService
{
    Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? partCode, string? vieName, int? notRotateFrom, bool isWarehouse, int pageIndex, int pageSize, int? notRotateTo = null);
    Task<SerApiResult<object>> CreateDLAsync(SerMstPartSPCreateDto? rq, string? scopedDealer, string actor);
    Task<byte[]> ExportCsvAsync(string? dealerCode, string? partCode, string? vieName, int? notRotateFrom, bool isWarehouse, int? notRotateTo = null);
}

public class SerMstPartSPService(AppDbContext db) : ISerMstPartSPService
{
    private static object Project(SerMstPartSP x) => new
    {
        x.Id, x.DealerCode, x.PartID, x.PartCode, x.VieName, x.InStockQuantity, x.MinQuantity,
        x.KLuanChuyen, x.MaxStockInDate, x.MaxStockOutDate, x.SSPDQuantityShare, x.QuantityShare,
        x.Unit, x.Remark, x.CreatedDate, x.CreatedBy, x.LogLUDateTime, x.LogLUBy
    };

    // Tồn ở bảng chậm luân chuyển là bản chép; lấy lại số thật trước khi lọc hoặc chia sẻ.
    private Task<int> SyncStockAsync()
        => db.SerMstPartSPs.Where(x => db.Parts.Any(p => p.Id == x.PartID && p.Quantity != x.InStockQuantity))
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.InStockQuantity, x => db.Parts.Where(p => p.Id == x.PartID).Select(p => p.Quantity).FirstOrDefault()));

    private IQueryable<SerMstPartSP> BuildQuery(string? dealerCode, string? partCode, string? vieName, int? notRotateFrom, bool isWarehouse, int? notRotateTo)
    {
        var q = db.SerMstPartSPs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!isWarehouse)
            q = q.Where(x => x.InStockQuantity > x.MinQuantity);
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pat = SerDebitPaymentCore.LikePattern(partCode);
            q = q.Where(x => EF.Functions.Like(x.PartCode, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(vieName))
        {
            var pat = SerDebitPaymentCore.LikePattern(vieName);
            q = q.Where(x => x.VieName != null && EF.Functions.Like(x.VieName, pat, "\\"));
        }
        if (notRotateFrom.HasValue && notRotateFrom.Value > 0)
            q = q.Where(x => x.KLuanChuyen >= notRotateFrom.Value);
        if (notRotateTo.HasValue && notRotateTo.Value > 0)
            q = q.Where(x => x.KLuanChuyen <= notRotateTo.Value);
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? partCode, string? vieName, int? notRotateFrom, bool isWarehouse, int pageIndex, int pageSize, int? notRotateTo = null)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        await SyncStockAsync();
        var q = BuildQuery(dealerCode, partCode, vieName, notRotateFrom, isWarehouse, notRotateTo);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.KLuanChuyen).ThenBy(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<SerApiResult<object>> CreateDLAsync(SerMstPartSPCreateDto? rq, string? scopedDealer, string actor)
    {
        if (rq?.Lst_SP_SharePart_Detail == null || rq.Lst_SP_SharePart_Detail.Count == 0)
            return new(false, 400, "ErridNCarService.SerMstPartSP_CreateDL_InvalidInput", "Danh sách phụ tùng chia sẻ không được trống.", null);

        var dealer = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        if (string.IsNullOrWhiteSpace(dealer)) dealer = "VNN054";
        await SyncStockAsync();
        var seenParts = new HashSet<int>();
        foreach (var item in rq.Lst_SP_SharePart_Detail)
        {
            if (item.PartID <= 0)
                return new(false, 400, "ErridNCarService.SerMstPartSP_CreateDL_InvalidPartIDNullOrEmpty", "Phụ tùng không hợp lệ.", null);
            if (!seenParts.Add(item.PartID))
                return new(false, 400, "ErridNCarService.SP_SharePart_Create_DuplicateKeyDetail", $"PartID {item.PartID} bị trùng trong danh sách chia sẻ.", null);
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var partIds = rq.Lst_SP_SharePart_Detail.Select(x => x.PartID).Distinct().ToList();
            var candidates = await db.SerMstPartSPs.Where(x => x.DealerCode == dealer && partIds.Contains(x.PartID)).ToListAsync();
            if (candidates.Count == 0)
            {
                await tx.RollbackAsync();
                return new(false, 404, "ErridNCarService.SerMstPartSP_CreateDL_AllPartIDNotFound", "Không tìm thấy phụ tùng chậm luân chuyển nào của đại lý.", null);
            }

            var dealerEntity = await db.MstDealers.AsNoTracking().FirstOrDefaultAsync(d => d.DealerCode == dealer);
            var createdDetails = new List<object>();
            var shareBatchId = (await db.SPSharePartDetails.Select(x => (int?)x.SharePartID).MaxAsync() ?? 0) + 1;

            foreach (var item in rq.Lst_SP_SharePart_Detail)
            {
                var sp = candidates.FirstOrDefault(c => c.PartID == item.PartID);
                if (sp == null)
                {
                    await tx.RollbackAsync();
                    return new(false, 404, "ErridNCarService.SerMstPartSP_CreateDL_PartIDNotFound", $"Không tìm thấy PartID {item.PartID} thuộc đại lý {dealer}.", null);
                }
                if (item.QuantityShare < 0 || (item.QuantityShare != 0 && item.QuantityShare > sp.InStockQuantity - sp.MinQuantity))
                {
                    await tx.RollbackAsync();
                    return new(false, 400, "ErridNCarService.SerMstPartSP_CreateDL_InvalidQuantityShare", $"Số lượng chia sẻ ({item.QuantityShare}) phải <= Tồn kho ({sp.InStockQuantity}) - Tồn tối thiểu ({sp.MinQuantity}).", null);
                }

                sp.QuantityShare = item.QuantityShare;
                sp.SSPDQuantityShare = item.QuantityShare;
                if (item.Remark != null) sp.Remark = item.Remark.Trim();
                sp.LogLUDateTime = DateTime.Now;
                sp.LogLUBy = actor;

                var existingDtl = await db.SPSharePartDetails.FirstOrDefaultAsync(d => d.DealerCode == dealer && d.PartID == sp.PartID);
                if (existingDtl == null)
                {
                    existingDtl = new SPSharePartDetail
                    {
                        SharePartID = shareBatchId,
                        PartID = sp.PartID,
                        PartCode = sp.PartCode,
                        VieName = sp.VieName,
                        Unit = sp.Unit,
                        QuantityShare = item.QuantityShare,
                        DealerCode = dealer,
                        DealerName = dealerEntity?.DealerName ?? dealer,
                        Remark = item.Remark?.Trim() ?? sp.Remark,
                        InStockQuantity = sp.InStockQuantity,
                        MinQuantity = sp.MinQuantity,
                        CreatedDate = DateTime.Now,
                        CreatedBy = actor,
                        LogLUDateTime = DateTime.Now,
                        LogLUBy = actor
                    };
                    db.SPSharePartDetails.Add(existingDtl);
                }
                else
                {
                    existingDtl.QuantityShare = item.QuantityShare;
                    existingDtl.InStockQuantity = sp.InStockQuantity;
                    existingDtl.MinQuantity = sp.MinQuantity;
                    if (item.Remark != null) existingDtl.Remark = item.Remark.Trim();
                    existingDtl.LogLUDateTime = DateTime.Now;
                    existingDtl.LogLUBy = actor;
                }
                createdDetails.Add(new { existingDtl.SharePartID, existingDtl.PartID, existingDtl.PartCode, existingDtl.QuantityShare, existingDtl.DealerCode });
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "OK", new { sharedCount = createdDetails.Count, items = createdDetails });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<byte[]> ExportCsvAsync(string? dealerCode, string? partCode, string? vieName, int? notRotateFrom, bool isWarehouse, int? notRotateTo = null)
    {
        var rows = await BuildQuery(dealerCode, partCode, vieName, notRotateFrom, isWarehouse, notRotateTo).OrderByDescending(x => x.KLuanChuyen).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("DealerCode,PartID,PartCode,VieName,InStockQuantity,MinQuantity,KLuanChuyen,SSPDQuantityShare,QuantityShare,Unit,Remark");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                SerCustomerCareHelper.CsvCell(r.DealerCode), r.PartID, SerCustomerCareHelper.CsvCell(r.PartCode),
                SerCustomerCareHelper.CsvCell(r.VieName), r.InStockQuantity, r.MinQuantity, r.KLuanChuyen,
                r.SSPDQuantityShare, r.QuantityShare, SerCustomerCareHelper.CsvCell(r.Unit), SerCustomerCareHelper.CsvCell(r.Remark)));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}

public interface ISPSharePartService
{
    Task<SerPagedData<object>> SearchAsync(string? partCode, string? partName, string? dealerCode, bool isWarehouse, int pageIndex, int pageSize);
    Task<List<object>> GetDealerAsync();
    Task<byte[]> ExportCsvAsync(string? partCode, string? partName, string? dealerCode, bool isWarehouse);
}

public class SPSharePartService(AppDbContext db) : ISPSharePartService
{
    private static object Project(SPSharePartDetail x) => new
    {
        sharePartIDDtl = x.Id, x.Id, x.SharePartID, x.PartID, x.PartCode, x.VieName, x.Unit,
        x.QuantityShare, x.DealerCode, x.DealerName, x.Remark, x.SOPrice, x.InStockQuantity, x.MinQuantity,
        x.CreatedDate, x.CreatedBy, x.LogLUDateTime, x.LogLUBy
    };

    private IQueryable<SPSharePartDetail> BuildQuery(string? partCode, string? partName, string? dealerCode, bool isWarehouse)
    {
        var q = db.SPSharePartDetails.AsNoTracking().AsQueryable();
        if (!isWarehouse)
            q = q.Where(x => x.QuantityShare > 0);
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pat = SerDebitPaymentCore.LikePattern(partCode);
            q = q.Where(x => EF.Functions.Like(x.PartCode, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(partName))
        {
            var pat = SerDebitPaymentCore.LikePattern(partName);
            q = q.Where(x => x.VieName != null && EF.Functions.Like(x.VieName, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(x => x.DealerCode == dc);
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(string? partCode, string? partName, string? dealerCode, bool isWarehouse, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 20;
        if (pageIndex < 0) pageIndex = 0;
        var q = BuildQuery(partCode, partName, dealerCode, isWarehouse);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return new SerPagedData<object>(rows.Select(Project).ToList(), pageIndex, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<List<object>> GetDealerAsync()
    {
        var codes = await db.SPSharePartDetails.AsNoTracking().Where(x => x.QuantityShare > 0).Select(x => x.DealerCode).Distinct().ToListAsync();
        var dealers = await db.MstDealers.AsNoTracking().Where(d => codes.Contains(d.DealerCode) && d.FlagActive == "1").OrderBy(d => d.DealerCode).ToListAsync();
        return dealers.Select(d => (object)new { d.DealerCode, d.DealerName, d.ProvinceCode, d.PhoneNo }).ToList();
    }

    public async Task<byte[]> ExportCsvAsync(string? partCode, string? partName, string? dealerCode, bool isWarehouse)
    {
        var rows = await BuildQuery(partCode, partName, dealerCode, isWarehouse).AsNoTracking().OrderByDescending(x => x.Id).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("SharePartIDDtl,SharePartID,DealerCode,DealerName,PartCode,VieName,Unit,QuantityShare,InStockQuantity,MinQuantity,SOPrice,Remark");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                r.Id, r.SharePartID, SerCustomerCareHelper.CsvCell(r.DealerCode), SerCustomerCareHelper.CsvCell(r.DealerName),
                SerCustomerCareHelper.CsvCell(r.PartCode), SerCustomerCareHelper.CsvCell(r.VieName), SerCustomerCareHelper.CsvCell(r.Unit),
                r.QuantityShare, r.InStockQuantity, r.MinQuantity, r.SOPrice, SerCustomerCareHelper.CsvCell(r.Remark)));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}

public interface ISerMSTROWarrantyTypePhotoTypeService
{
    Task<SerApiResult<object>> GetByROWTIDAsync(string? rowtId, string? rowTypeCode, string? rowTypeDtlCode);
    Task<List<object>> ListWarrantyTypesAsync();
}

public class SerMSTROWarrantyTypePhotoTypeService(AppDbContext db) : ISerMSTROWarrantyTypePhotoTypeService
{
    public async Task<SerApiResult<object>> GetByROWTIDAsync(string? rowtId, string? rowTypeCode, string? rowTypeDtlCode)
    {
        var resolvedId = rowtId?.Trim();
        if (!string.IsNullOrWhiteSpace(rowTypeCode))
        {
            var tc = rowTypeCode.Trim().ToUpperInvariant();
            var dtl = rowTypeDtlCode?.Trim().ToUpperInvariant() ?? "";
            var q = db.SerMstROWarrantyTypes.AsNoTracking().Where(x => x.ROWTypeCode == tc && x.FlagActive == "1");
            if (!string.IsNullOrEmpty(dtl)) q = q.Where(x => x.ROWTypeDtlCode == dtl);
            var wt = await q.FirstOrDefaultAsync();
            if (wt != null) resolvedId = wt.ROWTID;
        }

        if (string.IsNullOrWhiteSpace(resolvedId))
            return new(false, 400, "ErrCarSv.SerMSTROWarrantyTypePhotoTypeGetByROWTID_ROWTIDInvalid", "Chưa chọn loại bảo hành (ROWTID)!", null);

        var items = await db.SerMstROWarrantyTypePhotoTypes.AsNoTracking()
            .Where(x => x.ROWTID == resolvedId)
            .OrderBy(x => x.ROWPTCode)
            .Select(x => new { x.Id, x.ROWTID, x.ROWPTCode, x.ROWPTName })
            .ToListAsync();

        return new(true, 200, "0", "OK", new { rowtId = resolvedId, dataList = items, itemCount = items.Count });
    }

    public async Task<List<object>> ListWarrantyTypesAsync()
        => (await db.SerMstROWarrantyTypes.AsNoTracking().Where(x => x.FlagActive == "1").OrderBy(x => x.Id).ToListAsync())
            .Select(x => (object)new { x.ROWTID, x.ROWTypeCode, x.ROWTypeName, x.ROWTypeDtlCode, x.ROWTypeDtlName }).ToList();
}
