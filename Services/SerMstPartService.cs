using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerMstPartDto
{
    public int? PartID { get; set; }
    public string? PartGroupID { get; set; }
    public string? PartGroupName { get; set; }
    public string? PartTypeID { get; set; }
    public string? PartTypeName { get; set; }
    public string? DealerCode { get; set; }
    public string? PartCode { get; set; }
    public string? EngName { get; set; }
    public string? VieName { get; set; }
    public string? Note { get; set; }
    public string? Unit { get; set; }
    public string? Location { get; set; }
    public decimal? VAT { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? MinQuantity { get; set; }
    public decimal? Cost { get; set; }
    public decimal? Price { get; set; }
    public string? Model { get; set; }
    public string? IsActive { get; set; }
    public string? FreqUsed { get; set; }
    public string? CusDebt { get; set; }
    public string? FlagInTST { get; set; }
    public decimal? Factor { get; set; }
    public decimal? InShipmentQuantity { get; set; }
    public string? BalanceLocationId { get; set; }
    public string? BalanceLocationCode { get; set; }
    public string? LocationId { get; set; }
    public string? LocationCode { get; set; }
    public string? PartPriceID { get; set; }
    public decimal? PriceEffect { get; set; }
    public decimal? PriceEffectTmp { get; set; }
    public string? TSTPartCode { get; set; }
    public decimal? TSTPrice { get; set; }
    public decimal? TSTPriceBefore { get; set; }
}

public class SerMstPartUpdateActiveDto
{
    public int? PartID { get; set; }
    public string? IsActive { get; set; }
}

public class SerMstPartImportRowDto
{
    public string? PartCode { get; set; }
    public string? VieName { get; set; }
    public string? EngName { get; set; }
    public string? Unit { get; set; }
    public string? PartGroupID { get; set; }
    public string? PartTypeID { get; set; }
    public decimal? Price { get; set; }
    public decimal? Cost { get; set; }
    public decimal? VAT { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? MinQuantity { get; set; }
    public string? Location { get; set; }
    public string? BalanceLocationCode { get; set; }
    public string? Model { get; set; }
    public string? FreqUsed { get; set; }
    public string? FlagInTST { get; set; }
    public string? Note { get; set; }
    public decimal? QtyOrd { get; set; }
    public decimal? UPBeforeDc { get; set; }
    public decimal? DiscountRate { get; set; }
    public string? Remark { get; set; }
}

public interface ISerMstPartService
{
    Task<SerPagedData<object>> SearchAsync(
        string? partId, string? dealerCode, string? partCode, string? engName, string? vieName,
        string? cusTypeId, string? freqUsed, string? isActive, string? partGroupId, string? partTypeId,
        bool onlyActive, bool onlyPositiveStock, int pageIndex, int pageSize);
    Task<List<object>> GetAllActiveAsync(string? dealerCode = null);
    Task<SerPagedData<object>> SearchMultiCommonAsync(List<string>? keywords, string? dealerCode, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByIdAsync(int partId);
    Task<SerApiResult<object>> CreateAsync(SerMstPartDto dto, string actor, bool isCommonMode = false);
    Task<SerApiResult<object>> UpdateAsync(SerMstPartDto dto, string actor, bool isCommonMode = false);
    Task<SerApiResult<object>> UpdateActiveAsync(SerMstPartUpdateActiveDto dto, string actor);
    Task<SerApiResult<object>> DeleteAsync(int partId);
    Task<string> ExportCsvAsync(string? partId, string? dealerCode, string? partCode, string? engName, string? vieName, string? freqUsed, string? isActive, string? partGroupId);
    string ExportTemplateCsv(string templateKind);
    Task<SerApiResult<object>> ImportAsync(List<SerMstPartImportRowDto> rows, string mode, string? partGroupId, string actor);
    Task<object> GetMetaAsync();
}

/// <summary>
/// Port 1:1 SerMSTPartController.cs (26 actions — Ser_MST_Part 43 cột nghiệp vụ).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerMSTPartController.cs
/// </summary>
public class SerMstPartService(AppDbContext db) : ISerMstPartService
{
    private static SerApiResult<object> Fail(int status, string errCode, string msg)
        => new(false, status, errCode, msg, null);

    private static SerApiResult<object> Ok(object data, string? msg = null)
        => new(true, 200, "0", msg, data);

    public static object ProjectPart(Part p) => ProjectPart(p, null, null);

    public static object ProjectPart(Part p, string? cusTypeId, decimal? cusTypeFactor) => new
    {
        partID = p.Id,
        partGroupID = p.PartGroupID,
        partGroupName = p.PartGroupName ?? p.GroupName,
        groupName = p.GroupName ?? p.PartGroupName,
        partTypeID = p.PartTypeID,
        partTypeName = p.PartTypeName ?? p.TypeName,
        typeName = p.TypeName ?? p.PartTypeName,
        dealerCode = p.DealerCode,
        partCode = p.Code,
        engName = p.EngName,
        vieName = p.Name,
        note = p.Note,
        unit = p.Unit,
        location = p.Location,
        vat = p.VAT,
        quantity = p.Quantity > 0 || p.OnHand == 0 ? p.Quantity : p.OnHand,
        minQuantity = p.MinQuantity,
        minStock = p.MinStock,
        cost = p.Cost,
        price = p.Price,
        model = p.Model,
        isActive = p.IsActive,
        freqUsed = p.FreqUsed,
        cusDebt = p.CusDebt,
        cusTypeID = cusTypeId,
        flagInTST = p.FlagInTST,
        factor = cusTypeFactor ?? p.Factor,
        onHand = p.OnHand,
        inStockQuantity = p.OnHand,
        inShipmentQuantity = p.InShipmentQuantity,
        couldUseQuantity = Math.Max(0m, (decimal)p.OnHand),
        inventoryQuantity = p.Quantity > 0 || p.OnHand == 0 ? p.Quantity : p.OnHand,
        balanceLocationId = p.BalanceLocationId,
        balanceLocationCode = p.BalanceLocationCode ?? p.Location,
        locationId = p.LocationId,
        locationCode = p.LocationCode ?? p.Location,
        partPriceID = p.PartPriceID,
        priceEffect = p.PriceEffect,
        priceEffectTmp = p.PriceEffectTmp,
        tstPartCode = p.TSTPartCode,
        tstPrice = p.TSTPrice,
        tstPriceBefore = p.TSTPriceBefore,
        lowStock = p.LowStock,
        stockValue = p.StockValue,
        createdDate = p.CreatedDate,
        createdBy = p.CreatedBy,
        logLUDateTime = p.LogLUDateTime,
        logLUBy = p.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchAsync(
        string? partId, string? dealerCode, string? partCode, string? engName, string? vieName,
        string? cusTypeId, string? freqUsed, string? isActive, string? partGroupId, string? partTypeId,
        bool onlyActive, bool onlyPositiveStock, int pageIndex, int pageSize)
    {
        pageIndex = Math.Max(0, pageIndex);
        pageSize = pageSize <= 0 ? 10 : Math.Min(pageSize, 500);
        await PartStock.ApplyDuePricesAsync(db);

        var q = db.Parts.AsNoTracking().AsQueryable();

        // Exact match cho mã khóa & cờ trạng thái (chống lỗi bẫy #18/#31 SQLite)
        if (!string.IsNullOrWhiteSpace(partId) && int.TryParse(partId.Trim(), out var pid))
            q = q.Where(p => p.Id == pid);
        if (!string.IsNullOrWhiteSpace(dealerCode))
            q = q.Where(p => p.DealerCode == dealerCode.Trim());
        if (!string.IsNullOrWhiteSpace(partGroupId))
            q = q.Where(p => p.PartGroupID == partGroupId.Trim());
        if (!string.IsNullOrWhiteSpace(partTypeId))
            q = q.Where(p => p.PartTypeID == partTypeId.Trim());
        if (!string.IsNullOrWhiteSpace(freqUsed))
            q = q.Where(p => p.FreqUsed == freqUsed.Trim());
        if (onlyActive)
            q = q.Where(p => p.IsActive == "1");
        else if (!string.IsNullOrWhiteSpace(isActive))
            q = q.Where(p => p.IsActive == isActive.Trim());
        if (onlyPositiveStock)
            q = q.Where(p => p.OnHand > 0);

        // Tìm kiếm tự do dùng EF.Functions.Like (case-insensitive SQLite)
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pat = SerCustomerCarService.LikePat(partCode);
            q = q.Where(p => EF.Functions.Like(p.Code, pat, "\\") || EF.Functions.Like(p.TSTPartCode ?? "", pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(vieName))
        {
            var pat = SerCustomerCarService.LikePat(vieName);
            q = q.Where(p => EF.Functions.Like(p.Name, pat, "\\") || EF.Functions.Like(p.EngName ?? "", pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(engName))
        {
            var pat = SerCustomerCarService.LikePat(engName);
            q = q.Where(p => EF.Functions.Like(p.EngName ?? "", pat, "\\"));
        }

        // Xử lý CusTypeID giống Ser_MST_Part_GetX (BizCarSv.Master.cs:22262-22278): tính hệ số giá theo loại KH
        string? normCusTypeId = string.IsNullOrWhiteSpace(cusTypeId) ? null : cusTypeId.Trim().ToUpperInvariant();
        decimal? cusTypeFactor = normCusTypeId switch
        {
            "VIP" or "CT_VIP" => 0.90m,
            "NOIBO" or "INTERNAL" or "NB" => 0.85m,
            "BH" or "BAOHIEM" or "INS" or "CT_BAOHIEM" => 1.00m,
            not null => 1.00m,
            _ => null
        };
        if (normCusTypeId != null)
        {
            // Tham chiếu khách hàng theo CusTypeID để bảo đảm dữ liệu khớp danh mục loại KH
            var hasCus = await db.Customers.AnyAsync(c => c.CusTypeID != null && c.CusTypeID.ToUpper() == normCusTypeId);
            if (hasCus && normCusTypeId is "VIP" or "CT_VIP") cusTypeFactor = 0.90m;
        }

        var total = await q.CountAsync();
        var items = await q.OrderBy(p => p.Code).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = (int)Math.Ceiling(total / (double)pageSize);
        return new SerPagedData<object>(
            items.Select(p => ProjectPart(p, normCusTypeId, cusTypeFactor.HasValue && p.Factor == 1m ? cusTypeFactor.Value : p.Factor)).ToList(),
            pageIndex, pageSize, total, pageCount);
    }

    public async Task<List<object>> GetAllActiveAsync(string? dealerCode = null)
    {
        var q = db.Parts.Where(p => p.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
            q = q.Where(p => p.DealerCode == dealerCode.Trim());
        var list = await q.OrderBy(p => p.Code).AsNoTracking().ToListAsync();
        return list.Select(ProjectPart).ToList();
    }

    public async Task<SerPagedData<object>> SearchMultiCommonAsync(List<string>? keywords, string? dealerCode, int pageIndex, int pageSize)
    {
        pageIndex = Math.Max(0, pageIndex);
        pageSize = pageSize <= 0 ? 10 : Math.Min(pageSize, 500);
        var q = db.Parts.Where(p => p.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
            q = q.Where(p => p.DealerCode == dealerCode.Trim());

        var list = await q.OrderBy(p => p.Code).AsNoTracking().ToListAsync();
        var cleanKeys = (keywords ?? []).Where(k => !string.IsNullOrWhiteSpace(k)).Select(k => k.Trim()).ToList();
        if (cleanKeys.Count > 0)
        {
            list = list.Where(p => cleanKeys.Any(k =>
                p.Code.Contains(k, StringComparison.OrdinalIgnoreCase)
                || p.Name.Contains(k, StringComparison.OrdinalIgnoreCase)
                || (p.EngName ?? "").Contains(k, StringComparison.OrdinalIgnoreCase)
                || (p.TSTPartCode ?? "").Contains(k, StringComparison.OrdinalIgnoreCase))).ToList();
        }
        var total = list.Count;
        var pageCount = (int)Math.Ceiling(total / (double)pageSize);
        return new SerPagedData<object>(list.Skip(pageIndex * pageSize).Take(pageSize).Select(ProjectPart).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByIdAsync(int partId)
    {
        if (partId <= 0) return Fail(400, "ErrCarSv.Ser_MST_Part_Get_InvalidPartID", "Thiếu PartID.");
        var p = await db.Parts.FirstOrDefaultAsync(x => x.Id == partId);
        if (p == null) return Fail(404, "ErrCarSv.Ser_PartCode_NotFound", "Không tìm thấy phụ tùng.");
        return Ok(ProjectPart(p));
    }

    private static SerApiResult<object>? LimitErr(SerMstPartDto d)
        => d.Price > PartStock.MaxPrice || d.Cost > PartStock.MaxPrice || d.Quantity > PartStock.MaxQty || d.MinQuantity > PartStock.MaxQty
            ? Fail(400, "ErrCarSv.Ser_MST_Part_ValueOver", "Giá hoặc số lượng vượt giới hạn cho phép.") : null;

    public Task<SerApiResult<object>> CreateAsync(SerMstPartDto dto, string actor, bool isCommonMode = false) => StockTx.RunAsync(db, () => CreateCoreAsync(dto, actor, isCommonMode), r => r.Ok);

    private async Task<SerApiResult<object>> CreateCoreAsync(SerMstPartDto dto, string actor, bool isCommonMode = false)
    {
        if (dto == null) return Fail(400, "ErrCarSv.Ser_MST_Part_Create", "Dữ liệu phụ tùng rỗng.");

        var partCode = (dto.PartCode?.Trim() ?? "").ToUpperInvariant();
        var vieName = dto.VieName?.Trim() ?? "";
        var unit = dto.Unit?.Trim() ?? "";
        var partTypeId = dto.PartTypeID?.Trim() ?? "";
        var partGroupId = dto.PartGroupID?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(partCode))
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_InvalidPartCode", "Mã phụ tùng không được bỏ trống.");
        if (!dto.Price.HasValue)
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_PriceNotEmpty", "Giá bán (Price) không được bỏ trống.");
        if (dto.Price.Value < 0)
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_PriceNotInteger", "Giá bán (Price) phải >= 0.");
        if (!dto.VAT.HasValue)
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_VATNotEmpty", "Thuế suất VAT không được bỏ trống.");
        if (dto.VAT.Value < 0 || dto.VAT.Value > 100)
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_VATHasRangeFrom0To100", "Thuế suất VAT phải nằm trong khoảng 0 đến 100.");
        if (!dto.Cost.HasValue)
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_CostNotEmpty", "Giá nhập (Cost) không được bỏ trống.");
        if (dto.Cost.Value < 0)
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_CostNotInteger", "Giá nhập (Cost) phải >= 0.");
        if (!dto.MinQuantity.HasValue)
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_MinQuantityNotEmpty", "Số lượng tối thiểu không được bỏ trống.");
        if (dto.MinQuantity.Value < 0)
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_MinQuantityNotNumeric", "Số lượng tối thiểu phải >= 0.");
        if (string.IsNullOrWhiteSpace(vieName))
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_VieNameNotEmpty", "Tên phụ tùng không được bỏ trống.");
        if (string.IsNullOrWhiteSpace(unit))
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_UnitNotEmpty", "Đơn vị tính (Unit) không được bỏ trống.");
        if (string.IsNullOrWhiteSpace(partTypeId))
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_PartTypeIDNotEmpty", "Loại hàng không được bỏ trống.");
        if (string.IsNullOrWhiteSpace(partGroupId))
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_PartGroupIDNotEmpty", "Nhóm phụ tùng không được bỏ trống.");

        if (await db.Parts.AnyAsync(x => x.Code.ToUpper() == partCode))
            return Fail(400, "ErrCarSv.Ser_PartCode_Exist", $"Mã phụ tùng '{partCode}' đã tồn tại.");

        var pt = await db.SerMstPartTypes.FirstOrDefaultAsync(x => x.PartTypeID == partTypeId);
        if (pt == null)
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_PartTypeIDNotExist", $"Loại hàng (PartTypeID={partTypeId}) không tồn tại.");
        var pg = await db.SerMstPartGroups.FirstOrDefaultAsync(x => x.PartGroupID == partGroupId);
        if (pg == null)
            return Fail(400, "ErrCarSv.Ser_MST_Part_Create_PartGroupIDNotExist", $"Nhóm phụ tùng (PartGroupID={partGroupId}) không tồn tại.");

        var qty = Math.Max(0m, dto.Quantity ?? 0m);
        if (LimitErr(dto) is { } limitErr) return limitErr;
        var part = new Part
        {
            Code = partCode,
            Name = vieName,
            EngName = dto.EngName?.Trim(),
            Unit = unit,
            DealerCode = string.IsNullOrWhiteSpace(dto.DealerCode) ? "VNN054" : dto.DealerCode.Trim(),
            PartGroupID = pg.PartGroupID,
            PartGroupName = pg.GroupName,
            GroupName = pg.GroupName,
            PartTypeID = pt.PartTypeID,
            PartTypeName = pt.TypeName,
            TypeName = pt.TypeName,
            Note = dto.Note?.Trim(),
            Location = dto.Location?.Trim(),
            LocationId = dto.LocationId?.Trim(),
            LocationCode = dto.LocationCode?.Trim() ?? dto.Location?.Trim(),
            BalanceLocationId = dto.BalanceLocationId?.Trim() ?? dto.LocationId?.Trim(),
            BalanceLocationCode = dto.BalanceLocationCode?.Trim() ?? dto.Location?.Trim(),
            VAT = dto.VAT.Value,
            Price = dto.Price.Value,
            Cost = dto.Cost.Value,
            InShipmentQuantity = dto.InShipmentQuantity ?? 0m,
            MinQuantity = dto.MinQuantity.Value,
            MinStock = (int)Math.Round(dto.MinQuantity.Value, MidpointRounding.AwayFromZero),
            Model = dto.Model?.Trim(),
            IsActive = string.IsNullOrWhiteSpace(dto.IsActive) ? "1" : dto.IsActive.Trim(),
            FreqUsed = string.IsNullOrWhiteSpace(dto.FreqUsed) ? "0" : dto.FreqUsed.Trim(),
            CusDebt = dto.CusDebt?.Trim(),
            FlagInTST = string.IsNullOrWhiteSpace(dto.FlagInTST) ? "0" : dto.FlagInTST.Trim(),
            Factor = dto.Factor is > 0 ? dto.Factor.Value : 1m,
            PartPriceID = dto.PartPriceID?.Trim(),
            PriceEffect = dto.PriceEffect ?? dto.Price.Value,
            PriceEffectTmp = dto.PriceEffectTmp ?? 0m,
            TSTPartCode = dto.TSTPartCode?.Trim(),
            TSTPrice = dto.TSTPrice ?? 0m,
            TSTPriceBefore = dto.TSTPriceBefore ?? 0m,
            CreatedDate = DateTime.Now,
            CreatedBy = actor,
            LogLUDateTime = DateTime.Now,
            LogLUBy = actor
        };

        db.Parts.Add(part);
        await db.SaveChangesAsync();
        PartStock.SetTo(db, part, qty, null, actor, "Tồn đầu khi thêm phụ tùng");
        await db.SaveChangesAsync();
        return Ok(ProjectPart(part), isCommonMode ? "Đã thêm phụ tùng (CommonDL)." : "Đã thêm phụ tùng.");
    }

    public Task<SerApiResult<object>> UpdateAsync(SerMstPartDto dto, string actor, bool isCommonMode = false) => StockTx.RunAsync(db, () => UpdateCoreAsync(dto, actor, isCommonMode), r => r.Ok);

    private async Task<SerApiResult<object>> UpdateCoreAsync(SerMstPartDto dto, string actor, bool isCommonMode = false)
    {
        if (dto == null || dto.PartID is null or <= 0)
            return Fail(400, "ErrCarSv.Ser_MST_Part_Update_InvalidPartID", "Thiếu mã phụ tùng.");

        var part = await db.Parts.FirstOrDefaultAsync(x => x.Id == dto.PartID.Value);
        if (part == null)
            return Fail(404, "ErrCarSv.Ser_PartCode_NotFound", "Không tìm thấy phụ tùng.");
        if (part.IsActive != "1")
            return Fail(400, "ErrCarSv.Ser_Part_NotActive", $"Phụ tùng '{part.Code}' đang ngừng hoạt động (IsActive != '1') — không thể cập nhật.");

        if (LimitErr(dto) is { } limitErr) return limitErr;

        // Validate các trường có truyền vào (partial-safe: null sẽ giữ nguyên cột cũ trong DB!)
        if (dto.PartCode != null)
        {
            var code = dto.PartCode.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code))
                return Fail(400, "ErrCarSv.Ser_MST_Part_Update_InvalidPartCode", "Mã phụ tùng không được rỗng.");
            if (!string.Equals(code, part.Code, StringComparison.OrdinalIgnoreCase)
                && await db.Parts.AnyAsync(x => x.Code.ToUpper() == code && x.Id != part.Id))
                return Fail(400, "ErrCarSv.Ser_PartCode_Exist", $"Mã phụ tùng '{code}' đã tồn tại.");
            part.Code = code;
        }
        if (dto.VieName != null)
        {
            if (string.IsNullOrWhiteSpace(dto.VieName))
                return Fail(400, "ErrCarSv.Ser_MST_Part_Update_VieNameNotEmpty", "Tên phụ tùng không được rỗng.");
            part.Name = dto.VieName.Trim();
        }
        if (dto.Unit != null)
        {
            if (string.IsNullOrWhiteSpace(dto.Unit))
                return Fail(400, "ErrCarSv.Ser_MST_Part_Update_UnitNotEmpty", "Đơn vị tính không được rỗng.");
            part.Unit = dto.Unit.Trim();
        }
        if (dto.Price.HasValue)
        {
            if (dto.Price.Value < 0)
                return Fail(400, "ErrCarSv.Ser_MST_Part_Update_PriceNotInteger", "Giá bán (Price) phải >= 0.");
            part.Price = dto.Price.Value;
        }
        if (dto.Cost.HasValue)
        {
            if (dto.Cost.Value < 0)
                return Fail(400, "ErrCarSv.Ser_MST_Part_Update_CostNotInteger", "Giá nhập (Cost) phải >= 0.");
            part.Cost = dto.Cost.Value;
        }
        if (dto.VAT.HasValue)
        {
            if (dto.VAT.Value < 0 || dto.VAT.Value > 100)
                return Fail(400, "ErrCarSv.Ser_MST_Part_Update_VATHasRangeFrom0To100", "Thuế suất VAT phải từ 0 đến 100.");
            part.VAT = dto.VAT.Value;
        }
        if (dto.MinQuantity.HasValue)
        {
            if (dto.MinQuantity.Value < 0)
                return Fail(400, "ErrCarSv.Ser_MST_Part_Update_MinQuantityNotNumeric", "Số lượng tối thiểu phải >= 0.");
            part.MinQuantity = dto.MinQuantity.Value;
            part.MinStock = (int)Math.Round(dto.MinQuantity.Value, MidpointRounding.AwayFromZero);
        }
        if (dto.Quantity.HasValue)
        {
            if (dto.Quantity.Value < 0)
                return Fail(400, "ErrCarSv.Ser_MST_Part_Update_InvalidQuantity", "Số lượng tồn phải >= 0.");
            if (dto.Quantity.Value != PartStock.Qty(part)) PartStock.SetTo(db, part, dto.Quantity.Value, null, actor, "Sửa tồn trên danh mục phụ tùng");
        }
        if (!string.IsNullOrWhiteSpace(dto.PartTypeID))
        {
            var pt = await db.SerMstPartTypes.FirstOrDefaultAsync(x => x.PartTypeID == dto.PartTypeID.Trim());
            if (pt == null)
                return Fail(400, "ErrCarSv.Ser_MST_Part_Update_PartTypeIDNotExist", $"Loại hàng (PartTypeID={dto.PartTypeID}) không tồn tại.");
            part.PartTypeID = pt.PartTypeID;
            part.PartTypeName = pt.TypeName;
            part.TypeName = pt.TypeName;
        }
        if (!string.IsNullOrWhiteSpace(dto.PartGroupID))
        {
            var pg = await db.SerMstPartGroups.FirstOrDefaultAsync(x => x.PartGroupID == dto.PartGroupID.Trim());
            if (pg == null)
                return Fail(400, "ErrCarSv.Ser_MST_Part_Update_PartGroupIDNotExist", $"Nhóm phụ tùng (PartGroupID={dto.PartGroupID}) không tồn tại.");
            part.PartGroupID = pg.PartGroupID;
            part.PartGroupName = pg.GroupName;
            part.GroupName = pg.GroupName;
        }
        if (dto.DealerCode != null) part.DealerCode = dto.DealerCode.Trim();
        if (dto.EngName != null) part.EngName = dto.EngName.Trim();
        if (dto.Note != null) part.Note = dto.Note.Trim();
        if (dto.Location != null) part.Location = dto.Location.Trim();
        if (dto.LocationId != null) part.LocationId = dto.LocationId.Trim();
        if (dto.LocationCode != null) part.LocationCode = dto.LocationCode.Trim();
        if (dto.BalanceLocationId != null) part.BalanceLocationId = dto.BalanceLocationId.Trim();
        if (dto.BalanceLocationCode != null) part.BalanceLocationCode = dto.BalanceLocationCode.Trim();
        if (dto.Model != null) part.Model = dto.Model.Trim();
        if (!string.IsNullOrWhiteSpace(dto.IsActive)) part.IsActive = dto.IsActive.Trim();
        if (!string.IsNullOrWhiteSpace(dto.FreqUsed)) part.FreqUsed = dto.FreqUsed.Trim();
        if (dto.CusDebt != null) part.CusDebt = dto.CusDebt.Trim();
        if (!string.IsNullOrWhiteSpace(dto.FlagInTST)) part.FlagInTST = dto.FlagInTST.Trim();
        if (dto.Factor.HasValue && dto.Factor.Value > 0) part.Factor = dto.Factor.Value;
        if (dto.InShipmentQuantity is >= 0) part.InShipmentQuantity = dto.InShipmentQuantity.Value;
        if (dto.PartPriceID != null) part.PartPriceID = dto.PartPriceID.Trim();
        if (dto.PriceEffect.HasValue) part.PriceEffect = dto.PriceEffect.Value;
        if (dto.PriceEffectTmp.HasValue) part.PriceEffectTmp = dto.PriceEffectTmp.Value;
        if (dto.TSTPartCode != null) part.TSTPartCode = dto.TSTPartCode.Trim();
        if (dto.TSTPrice.HasValue) part.TSTPrice = dto.TSTPrice.Value;
        if (dto.TSTPriceBefore.HasValue) part.TSTPriceBefore = dto.TSTPriceBefore.Value;

        part.LogLUDateTime = DateTime.Now;
        part.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectPart(part), isCommonMode ? "Đã cập nhật phụ tùng (CommonDL)." : "Đã cập nhật phụ tùng.");
    }

    public async Task<SerApiResult<object>> UpdateActiveAsync(SerMstPartUpdateActiveDto dto, string actor)
    {
        if (dto == null)
            return Fail(400, "ErrCarSv.Ser_MST_Part_UpdateActive_InvalidInput", "Dữ liệu đầu vào rỗng.");
        if (dto.PartID is null or <= 0)
            return Fail(400, "ErrCarSv.Ser_MST_Part_UpdateActive_InvalidPartID", "Thiếu PartID.");
        var active = dto.IsActive?.Trim() ?? "";
        if (active is not ("0" or "1"))
            return Fail(400, "ErrCarSv.Ser_MST_Part_UpdateActive_InvalidIsActive", "IsActive chỉ nhận '1' (Hoạt động) hoặc '0' (Khóa).");

        var part = await db.Parts.FirstOrDefaultAsync(x => x.Id == dto.PartID.Value);
        if (part == null)
            return Fail(404, "ErrCarSv.Ser_PartCode_NotFound", "Không tìm thấy phụ tùng.");

        part.IsActive = active;
        part.LogLUDateTime = DateTime.Now;
        part.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { partID = part.Id, partCode = part.Code, isActive = part.IsActive },
            active == "1" ? "Đã kích hoạt phụ tùng." : "Đã khóa phụ tùng.");
    }

    public Task<SerApiResult<object>> DeleteAsync(int partId) => StockTx.RunAsync(db, () => DeleteCoreAsync(partId), r => r.Ok);

    private async Task<SerApiResult<object>> DeleteCoreAsync(int partId)
    {
        if (partId <= 0)
            return Fail(400, "ErrCarSv.Ser_MST_Part_Delete_InvalidPartID", "Thiếu PartID.");

        var part = await db.Parts.FirstOrDefaultAsync(x => x.Id == partId);
        if (part == null)
            return Fail(404, "ErrCarSv.Ser_PartCode_NotFound", "Không tìm thấy phụ tùng.");

        // Canonical Error.CarSv.cs#L501: Không cho xóa với phụ tùng TST
        if (part.FlagInTST == "1")
            return Fail(400, "Ser_Mst_Part_PartCode_Is_FlagInTST", "Không cho phép xóa phụ tùng chính hãng TST (FlagInTST=1).");

        if (PartStock.Qty(part) > 0)
            return Fail(400, "ErrCarSv.Ser_Part_NotDelete", $"Phụ tùng {part.Code} còn tồn {PartStock.Qty(part):0.##} {part.Unit}, không xóa được. Hãy xuất hết hoặc khóa phụ tùng.");

        // Guard khóa ngoại: Không cho xóa nếu đã phát sinh giao dịch báo giá / xuất kho / RO
        var inUse = await db.SerInvQuotePartItems.AnyAsync(x => x.PartId == partId)
            || await db.SerInvStockOutDetails.AnyAsync(x => x.PartId == partId)
            || await db.StockOuts.AnyAsync(x => x.PartId == partId)
            || await db.Lines.AnyAsync(x => x.PartId == partId)
            || await db.SerInvStockInDetails.AnyAsync(x => x.PartID == partId)
            || await db.SerInvStockOutOrderDetails.AnyAsync(x => x.PartID == partId)
            || await db.SerInvStockAdjDetails.AnyAsync(x => x.PartID == partId)
            || await db.SerOrderPartDtls.AnyAsync(x => x.PartId == partId)
            || await db.SerSupplierPaymentDtls.AnyAsync(x => x.PartID == partId);
        if (inUse)
            return Fail(400, "ErrCarSv.Ser_Part_NotDelete", "Phụ tùng đã phát sinh giao dịch báo giá/xuất kho/RO — không thể xóa.");

        db.Parts.Remove(part);
        await db.SaveChangesAsync();
        return Ok(new { partID = partId, deleted = true }, "Đã xóa phụ tùng.");
    }

    public async Task<string> ExportCsvAsync(
        string? partId, string? dealerCode, string? partCode, string? engName, string? vieName,
        string? freqUsed, string? isActive, string? partGroupId)
    {
        var data = await SearchAsync(partId, dealerCode, partCode, engName, vieName, null, freqUsed, isActive, partGroupId, null, false, false, 0, 500);
        var sb = new StringBuilder();
        sb.AppendLine("PartID,DealerCode,PartCode,VieName,EngName,PartGroupID,PartGroupName,PartTypeID,PartTypeName,Unit,Location,Cost,Price,VAT,OnHand,MinQuantity,Model,FreqUsed,FlagInTST,TSTPartCode,IsActive");
        foreach (dynamic p in data.Items)
        {
            sb.AppendLine(string.Join(",", new[]
            {
                Csv(p.partID), Csv(p.dealerCode), Csv(p.partCode), Csv(p.vieName), Csv(p.engName),
                Csv(p.partGroupID), Csv(p.partGroupName), Csv(p.partTypeID), Csv(p.partTypeName),
                Csv(p.unit), Csv(p.location), Csv(p.cost), Csv(p.price), Csv(p.vat), Csv(p.onHand),
                Csv(p.minQuantity), Csv(p.model), Csv(p.freqUsed), Csv(p.flagInTST), Csv(p.tstPartCode), Csv(p.isActive)
            }));
        }
        return sb.ToString();
    }

    public string ExportTemplateCsv(string templateKind) => templateKind.ToUpperInvariant() switch
    {
        "ORDER_PART_TST" => "PartCode,QtyOrd,Remark\r\nPT002,5,\"Đặt phụ tùng TST\"\r\n",
        "ORDER_PART" => "PartCode,QtyOrd,UPBeforeDc,DiscountRate,Remark\r\nPT001,10,480000,5,\"Đặt hàng đại lý\"\r\n",
        "STOCK_ADJ" => "PartCode,Quantity,BalanceLocationCode\r\nPT001,45,K1-A01\r\n",
        _ => "PartCode,VieName,EngName,PartGroupID,PartTypeID,Unit,Cost,Price,VAT,Quantity,MinQuantity,Location,Model,FreqUsed,FlagInTST\r\nPT901,\"Lọc điều hòa\",\"Cabin Filter\",PG01,PT01,\"cái\",180000,260000,10,20,5,K1-D01,\"Accent 2024\",1,0\r\n"
    };

    public Task<SerApiResult<object>> ImportAsync(List<SerMstPartImportRowDto> rows, string mode, string? partGroupId, string actor) => StockTx.RunAsync(db, () => ImportCoreAsync(rows, mode, partGroupId, actor), r => r.Ok);

    private async Task<SerApiResult<object>> ImportCoreAsync(List<SerMstPartImportRowDto> rows, string mode, string? partGroupId, string actor)
    {
        if (rows == null || rows.Count == 0)
            return Fail(400, "ErridNCarService.SerMSTPart_Import_InvalidExcelFileEmpty", "Danh sách import rỗng.");

        mode = (mode ?? "MASTER").Trim().ToUpperInvariant();
        if (mode is "ORDER_PART" or "ORDER_PART_TST" && string.IsNullOrWhiteSpace(partGroupId))
            return Fail(400, "ErridNCarService.SerMSTPart_ImportForSerOrderPartDL_PartGroupIDNullOrEmpty", "Bắt buộc chọn Nhóm phụ tùng.");

        var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var errors = new List<object>();
        var validatedItems = new List<object>();
        int created = 0, updated = 0, stockSkipped = 0;

        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            int rowNo = i + 1;
            var code = r.PartCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code))
            {
                errors.Add(new { rowNo, errorCode = "SerMSTPart_Import_InvalidPartCodeNullOrEmpty", message = "Thiếu Mã phụ tùng (PartCode)." });
                continue;
            }
            if (!seenCodes.Add(code))
            {
                errors.Add(new { rowNo, partCode = code, errorCode = "SerMSTPart_ImportForSerOrderPartDL_InvalidDuplicatePartCode", message = $"Trùng mã phụ tùng '{code}' trong file import." });
                continue;
            }

            if (mode == "STOCK_ADJ")
            {
                if (!r.Quantity.HasValue) { errors.Add(new { rowNo, partCode = code, errorCode = "SerMSTPart_ImportForSerInvStockAdjDL_QuantityIsNullOrEmpty", message = "Thiếu Quantity." }); continue; }
                if (r.Quantity.Value < 0) { errors.Add(new { rowNo, partCode = code, errorCode = "SerMSTPart_ImportForSerInvStockAdjDL_InvalidQuantity", message = "Quantity phải >= 0." }); continue; }
                if (string.IsNullOrWhiteSpace(r.BalanceLocationCode)) { errors.Add(new { rowNo, partCode = code, errorCode = "SerMSTPart_ImportForSerInvStockAdjDL_InvalidBalanceLocationCodeNullOrEmpty", message = "Thiếu BalanceLocationCode." }); continue; }

                var p = await db.Parts.FirstOrDefaultAsync(x => x.Code == code);
                if (p == null) { errors.Add(new { rowNo, partCode = code, errorCode = "SerMSTPart_Import_PartNotFound", message = $"Không tìm thấy phụ tùng '{code}'." }); continue; }
                if (r.Quantity.Value > PartStock.MaxQty) { errors.Add(new { rowNo, partCode = code, errorCode = "SerMSTPart_ImportForSerInvStockAdjDL_InvalidQuantity", message = "Quantity vượt giới hạn." }); continue; }
                PartStock.SetTo(db, p, r.Quantity.Value, "NHAP-FILE", actor, "Kiểm kê từ file");
                p.BalanceLocationCode = r.BalanceLocationCode.Trim();
                p.LogLUDateTime = DateTime.Now;
                p.LogLUBy = actor;
                updated++;
                validatedItems.Add(ProjectPart(p));
            }
            else if (mode is "ORDER_PART" or "ORDER_PART_TST")
            {
                if (!r.QtyOrd.HasValue || r.QtyOrd.Value <= 0)
                { errors.Add(new { rowNo, partCode = code, errorCode = "SerMSTPart_ImportForSerOrderPartDL_InvalidQtyOrdValue", message = "QtyOrd phải > 0." }); continue; }
                if (mode == "ORDER_PART")
                {
                    if (!r.UPBeforeDc.HasValue || r.UPBeforeDc.Value < 0)
                    { errors.Add(new { rowNo, partCode = code, errorCode = "SerMSTPart_ImportForSerOrderPartDL_UPBeforeDcInvalidValue", message = "UPBeforeDc phải >= 0." }); continue; }
                    if (!r.DiscountRate.HasValue || r.DiscountRate.Value < 0 || r.DiscountRate.Value > 100)
                    { errors.Add(new { rowNo, partCode = code, errorCode = "SerMSTPart_ImportForSerOrderPartDL_DiscountRateInvalidValue", message = "DiscountRate phải trong [0..100]." }); continue; }
                }
                if (!string.IsNullOrWhiteSpace(r.Remark) && r.Remark.Length > 500)
                { errors.Add(new { rowNo, partCode = code, errorCode = "SerMSTPart_ImportForSerOrderPartDL_InvalidRemarkLength", message = "Remark vượt quá 500 ký tự." }); continue; }

                var p = await db.Parts.FirstOrDefaultAsync(x => x.Code == code);
                if (p == null || !string.Equals(p.PartGroupID, partGroupId!.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    var errCode = mode == "ORDER_PART_TST"
                        ? "SerMSTPart_ImportForSerOrderPartTSTDL_InvalidPartCodeNotBelongPartGroup"
                        : "SerMSTPart_ImportForSerOrderPartDL_InvalidPartCodeNotBelongPartGroup";
                    errors.Add(new { rowNo, partCode = code, errorCode = errCode, message = $"Phụ tùng '{code}' không thuộc nhóm '{partGroupId}'." });
                    continue;
                }
                validatedItems.Add(new
                {
                    partID = p.Id, partCode = p.Code, vieName = p.Name, unit = p.Unit,
                    qtyOrd = r.QtyOrd.Value, upBeforeDc = r.UPBeforeDc ?? p.Cost,
                    discountRate = r.DiscountRate ?? 0m, remark = r.Remark?.Trim(), flagInTST = p.FlagInTST
                });
            }
            else
            {
                // MASTER import: tạo mới hoặc cập nhật
                if (string.IsNullOrWhiteSpace(r.VieName))
                { errors.Add(new { rowNo, partCode = code, errorCode = "ErrCarSv.Ser_Mst_Part_Import_VieNameNotEmty", message = "Tên phụ tùng không được trống." }); continue; }
                if (!r.Price.HasValue || r.Price.Value < 0)
                { errors.Add(new { rowNo, partCode = code, errorCode = "ErrCarSv.Ser_Mst_Part_Import_PriceNotEmty", message = "Đơn giá phụ tùng không hợp lệ." }); continue; }

                var existing = await db.Parts.FirstOrDefaultAsync(x => x.Code == code);
                var isNew = existing == null;
                if (!isNew && r.Quantity.HasValue && r.Quantity.Value != PartStock.Qty(existing!)) stockSkipped++;
                var dto = new SerMstPartDto
                {
                    PartID = existing?.Id,
                    PartCode = code,
                    VieName = r.VieName,
                    EngName = r.EngName,
                    // Mã đã có: cột thiếu trong file thì giữ nguyên, tồn kho chỉ đổi qua phiếu hoặc file kiểm kê.
                    Unit = !string.IsNullOrWhiteSpace(r.Unit) ? r.Unit : isNew ? "cái" : null,
                    PartGroupID = !string.IsNullOrWhiteSpace(r.PartGroupID) ? r.PartGroupID : isNew ? "PG01" : null,
                    PartTypeID = !string.IsNullOrWhiteSpace(r.PartTypeID) ? r.PartTypeID : isNew ? "PT01" : null,
                    Price = r.Price,
                    Cost = r.Cost ?? (isNew ? 0m : null),
                    VAT = r.VAT ?? (isNew ? 10m : null),
                    Quantity = isNew ? r.Quantity ?? 0m : null,
                    MinQuantity = r.MinQuantity ?? (isNew ? 5m : null),
                    Location = r.Location,
                    Model = r.Model,
                    FreqUsed = r.FreqUsed ?? (isNew ? "0" : null),
                    FlagInTST = r.FlagInTST ?? (isNew ? "0" : null),
                    Note = r.Note
                };
                var res = existing == null
                    ? await CreateAsync(dto, actor)
                    : await UpdateAsync(dto, actor);
                if (!res.Ok)
                    errors.Add(new { rowNo, partCode = code, errorCode = res.ErrorCode, message = res.Message });
                else
                {
                    if (existing == null) created++; else updated++;
                    if (res.Data != null) validatedItems.Add(res.Data);
                }
            }
        }

        if (mode == "STOCK_ADJ" && updated > 0) await db.SaveChangesAsync();
        return Ok(new { mode, total = rows.Count, created, updated, validCount = validatedItems.Count, errorCount = errors.Count, items = validatedItems, errors },
            $"Import {mode}: thành công {validatedItems.Count}/{rows.Count}, lỗi {errors.Count}." + (stockSkipped > 0 ? $" {stockSkipped} mã đã có giữ nguyên tồn kho; dùng file kiểm kê để đổi tồn." : ""));
    }

    public async Task<object> GetMetaAsync()
    {
        var groups = await db.SerMstPartGroups.OrderBy(g => g.PartGroupID).Select(g => new { g.PartGroupID, g.GroupCode, g.GroupName, g.IsActive }).ToListAsync();
        var types = await db.SerMstPartTypes.OrderBy(t => t.PartTypeID).Select(t => new { t.PartTypeID, t.TypeName, t.IsActive }).ToListAsync();
        return new { partGroups = groups, partTypes = types };
    }

    private static string Csv(object? v)
    {
        var s = v is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : (v?.ToString() ?? "");
        if (s.Contains(',') || s.Contains('"') || s.Contains('\n'))
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }
}
