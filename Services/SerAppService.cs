using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerAppHeaderDto
{
    public int AppId { get; set; }
    public string? AppNo { get; set; }
    public string? DealerCode { get; set; }
    public int? ROID { get; set; }
    public int? CusID { get; set; }
    public int? CarID { get; set; }
    public string? CavityID { get; set; }
    public string? AppTypeCode { get; set; }
    public DateTime? AppDateTime { get; set; }
    public string? AppTime { get; set; }
    public DateTime? AppDateTimeFrom { get; set; }
    public string? AppTimeFrom { get; set; }
    public string? CusRequest { get; set; }
    public string? CVDVCode { get; set; }
    public string? EngineerName { get; set; }
    public string? InsNo { get; set; }
    public string? Note { get; set; }
    public string? Source { get; set; }
}

public class SerAppServiceItemDto
{
    public string? SerID { get; set; }
    public string? SerCode { get; set; }
    public string? SerName { get; set; }
    public string? Note { get; set; }
    public decimal? StdManHour { get; set; }
}

public class SerAppPartItemDto
{
    public int PartID { get; set; }
    public string? PartCode { get; set; }
    public decimal? Quantity { get; set; }
    public string? Note { get; set; }
}

public class SerAppRqDto
{
    public SerAppHeaderDto? Ser_App { get; set; }
    public List<SerAppServiceItemDto>? Lst_Ser_AppServiceItems { get; set; }
    public List<SerAppPartItemDto>? Lst_Ser_AppPartItems { get; set; }
}

public interface ISerAppService
{
    Task<object> GetMetaAsync();
    Task<SerPagedData<object>> SearchAsync(
        string? appNo, string? plateNo, string? cusName, string? appTypeCode, string? appStatus,
        string? cavityId, string? dealerCode, DateTime? dateFrom, DateTime? dateTo,
        int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByIdAsync(int appId);
    Task<SerApiResult<object>> GetForCavityAsync(string? cavityId, DateTime? date);
    Task<SerApiResult<object>> GetForCustomerCare72hAsync(string? dealerCode);
    Task<SerApiResult<object>> CreateDLAsync(SerAppRqDto? rq, string actor);
    Task<SerApiResult<object>> UpdateDLAsync(SerAppRqDto? rq, string actor);
    Task<SerApiResult<object>> ConfirmDLAsync(int appId, string actor);
    Task<SerApiResult<object>> CancelDLAsync(int appId, string actor);
    Task<string> BuildExportCsvAsync(string? appNo, string? plateNo, string? appStatus, string? dealerCode);
}

/// <summary>
/// Port 1:1 SerAppController.cs (18 actions) — Ser_App, Ser_AppServiceItems &amp; Ser_AppPartItems.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerAppController.cs
/// </summary>
public class SerAppService(AppDbContext db) : ISerAppService
{
    private static readonly DateTime MinDate = new(2017, 1, 1);

    private static SerApiResult<object> Fail(int status, string errCode, string msg)
        => new(false, status, errCode, msg, null);

    private static SerApiResult<object> Ok(object data, string? msg = null)
        => new(true, 200, "0", msg, data);

    private async Task<string> GenAppNoAsync(string dealerCode)
    {
        var day = DateTime.Now.ToString("yyMMdd", CultureInfo.InvariantCulture);
        var prefix = $"HEN-{dealerCode}-{day}-";
        var existing = await db.SerApps.Where(x => x.AppNo.StartsWith(prefix)).Select(x => x.AppNo).ToListAsync();
        int maxIdx = 0;
        foreach (var no in existing)
        {
            if (no.Length >= prefix.Length + 3 && int.TryParse(no[^3..], out var idx) && idx > maxIdx)
                maxIdx = idx;
        }
        return $"{prefix}{(maxIdx + 1):D3}";
    }

    /// <summary>Chặn trùng lịch khoang (Bay) theo khung giờ [from, to) với các cuộc hẹn chưa hủy.</summary>
    private async Task<SerApiResult<object>?> CheckCavityConflictAsync(
        string cavityId, string? cavityLabel, DateTime from, DateTime to, int excludeAppId, string errPrefix)
    {
        var fromDate = from.Date;
        var toDate = to.Date;
        var candidates = await db.SerApps.AsNoTracking()
            .Where(x => x.CavityID == cavityId
                        && x.AppStatus != SerAppStatusCode.Cancel
                        && x.Id != excludeAppId
                        && x.AppDateTimeFrom <= toDate
                        && x.AppDateTime >= fromDate)
            .AsNoTracking().ToListAsync();

        foreach (var o in candidates)
        {
            if (!TimeSpan.TryParse(o.AppTimeFrom, CultureInfo.InvariantCulture, out var oFromTs)) continue;
            if (!TimeSpan.TryParse(o.AppTime, CultureInfo.InvariantCulture, out var oToTs)) continue;
            var oFrom = o.AppDateTimeFrom.Date.Add(oFromTs);
            var oTo = o.AppDateTime.Date.Add(oToTs);
            if (from < oTo && to > oFrom)
                return Fail(400, $"ErrCarSv.{errPrefix}_CavityBusy",
                    $"Khoang '{cavityLabel ?? cavityId}' đã có lịch hẹn {o.AppNo} từ {oFrom:dd/MM/yyyy HH:mm} đến {oTo:dd/MM/yyyy HH:mm}, trùng khung giờ yêu cầu.");
        }
        return null;
    }

    public async Task<object> GetMetaAsync()
    {
        var appTypes = await db.MstSerAppTypes.AsNoTracking().OrderBy(x => x.AppTypeCode).ToListAsync();
        var cavities = await db.SerCavities.AsNoTracking().Where(x => x.IsActive == "1").OrderBy(x => x.CavityNo).ToListAsync();
        var services = await db.SerMstServices.AsNoTracking().Where(x => x.FlagActive == "1").OrderBy(x => x.SerCode).ToListAsync();
        return new { appTypes, cavities, services };
    }

    public async Task<SerPagedData<object>> SearchAsync(
        string? appNo, string? plateNo, string? cusName, string? appTypeCode, string? appStatus,
        string? cavityId, string? dealerCode, DateTime? dateFrom, DateTime? dateTo,
        int pageIndex, int pageSize)
    {
        if (pageIndex < 0) pageIndex = 0;
        if (pageSize <= 0) pageSize = 10;

        var q = db.SerApps.AsNoTracking().Include(x => x.ServiceItems).Include(x => x.PartItems).AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var d = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == d);
        }
        if (!string.IsNullOrWhiteSpace(appNo))
        {
            var no = appNo.Trim();
            q = q.Where(x => x.AppNo == no || EF.Functions.Like(x.AppNo, $"%{no}%"));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pl = "%" + OrgUnique.PlateKey(plateNo).Replace("-", "") + "%";
            q = q.Where(x => x.PlateNo != null && EF.Functions.Like(x.PlateNo.ToUpper().Replace("-", "").Replace(".", "").Replace(" ", ""), pl));
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var cn = cusName.Trim();
            q = q.Where(x => x.CusName != null && EF.Functions.Like(x.CusName, $"%{cn}%"));
        }
        if (!string.IsNullOrWhiteSpace(appTypeCode))
        {
            var tp = appTypeCode.Trim();
            q = q.Where(x => x.AppTypeCode == tp);
        }
        if (!string.IsNullOrWhiteSpace(appStatus))
        {
            var st = appStatus.Trim();
            q = q.Where(x => x.AppStatus == st);
        }
        if (!string.IsNullOrWhiteSpace(cavityId))
        {
            var cv = cavityId.Trim();
            q = q.Where(x => x.CavityID == cv);
        }
        if (dateFrom.HasValue) q = q.Where(x => x.AppDateTimeFrom >= dateFrom.Value.Date);
        if (dateTo.HasValue) q = q.Where(x => x.AppDateTimeFrom <= dateTo.Value.Date.AddDays(1).AddSeconds(-1));

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items.Select(x => ProjectApp(x, false)).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByIdAsync(int appId)
    {
        var app = await db.SerApps.AsNoTracking().Include(x => x.ServiceItems).Include(x => x.PartItems).FirstOrDefaultAsync(x => x.Id == appId);
        if (app == null) return Fail(404, "ErrCarSv.Ser_App_CheckDB_AppIdNotFound", "Không tìm thấy cuộc hẹn dịch vụ.");
        return Ok(new
        {
            ser_App = ProjectApp(app, true),
            lst_Ser_AppServiceItems = app.ServiceItems.Select(ProjectSvcItem).ToList(),
            lst_Ser_AppPartItems = app.PartItems.Select(ProjectPartItem).ToList()
        });
    }

    public async Task<SerApiResult<object>> GetForCavityAsync(string? cavityId, DateTime? date)
    {
        var q = db.SerApps.AsNoTracking().Where(x => x.AppStatus != SerAppStatusCode.Cancel);
        if (!string.IsNullOrWhiteSpace(cavityId)) q = q.Where(x => x.CavityID == cavityId.Trim());
        if (date.HasValue)
        {
            var d = date.Value.Date;
            q = q.Where(x => x.AppDateTimeFrom < d.AddDays(1) && x.AppDateTime >= d);
        }
        var items = await q.OrderBy(x => x.AppDateTimeFrom).ThenBy(x => x.AppTimeFrom).AsNoTracking().ToListAsync();
        return Ok(new { items = items.Select(x => ProjectApp(x, false)).ToList() });
    }

    public async Task<SerApiResult<object>> GetForCustomerCare72hAsync(string? dealerCode)
    {
        var q = db.SerApps.AsNoTracking().Where(x => x.AppStatus == SerAppStatusCode.Confirm || x.AppStatus == SerAppStatusCode.Approve);
        if (!string.IsNullOrWhiteSpace(dealerCode)) q = q.Where(x => x.DealerCode == dealerCode.Trim());
        var items = await q.OrderByDescending(x => x.AppDateTimeFrom).Take(50).ToListAsync();
        return Ok(new { items = items.Select(x => ProjectApp(x, false)).ToList() });
    }

    public async Task<SerApiResult<object>> CreateDLAsync(SerAppRqDto? rq, string actor)
    {
        var dto = rq?.Ser_App;
        if (dto == null) return Fail(400, "ErrCarSv.SerAppCreateDL_InvalidInput", "Dữ liệu cuộc hẹn không hợp lệ.");

        RepairOrder? ro = null;
        if (dto.ROID.HasValue && dto.ROID.Value > 0)
        {
            ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == dto.ROID.Value);
            if (ro == null) return Fail(400, "ErrCarSv.SerAppCreateDL_InvalidROID", "Không tìm thấy báo giá/RO liên kết.");
            if (!string.IsNullOrWhiteSpace(ro.AppId))
                return Fail(400, "ErrCarSv.SerAppCreateDL_ROExistAppId", "RO này đã được gắn cuộc hẹn trước đó.");
        }

        if (!dto.CusID.HasValue || dto.CusID.Value <= 0)
            return Fail(400, "ErrCarSv.SerAppCreateDL_CusIDNotEmpty", "Khách hàng chưa được chọn.");
        if (!dto.CarID.HasValue || dto.CarID.Value <= 0)
            return Fail(400, "ErrCarSv.SerAppCreateDL_CarIDNotEmpty", "Xe chưa được chọn.");
        if (string.IsNullOrWhiteSpace(dto.CavityID))
            return Fail(400, "ErrCarSv.SerAppCreateDL_CavityIDNotEmpty", "Khoang sửa chữa chưa được chọn.");
        if (string.IsNullOrWhiteSpace(dto.AppTypeCode))
            return Fail(400, "ErrCarSv.SerAppCreateDL_AppTypeCodeNotEmpty", "Loại cuộc hẹn chưa được chọn.");
        if (!dto.AppDateTime.HasValue)
            return Fail(400, "ErrCarSv.SerAppCreateDL_AppDateTimeNotEmpty", "Ngày dự kiến giao xe không được trống.");
        if (dto.AppDateTime.Value < MinDate)
            return Fail(400, "ErrCarSv.SerAppCreateDL_AppDateTime_IsOutOfRange", "Ngày dự kiến giao xe nằm ngoài phạm vi hợp lệ.");
        if (!dto.AppDateTimeFrom.HasValue)
            return Fail(400, "ErrCarSv.SerAppCreateDL_AppDateTimeFromNotEmpty", "Ngày hẹn không được trống.");
        if (dto.AppDateTimeFrom.Value < MinDate)
            return Fail(400, "ErrCarSv.SerAppCreateDL_AppDateTimeFrom_IsOutOfRange", "Ngày hẹn nằm ngoài phạm vi hợp lệ.");
        if (string.IsNullOrWhiteSpace(dto.AppTime))
            return Fail(400, "ErrCarSv.SerAppCreateDL_AppTimeNotEmpty", "Giờ dự kiến giao xe không được trống.");
        if (!TimeSpan.TryParse(dto.AppTime.Trim(), CultureInfo.InvariantCulture, out var tsTo))
            return Fail(400, "ErrCarSv.SerAppCreateDL_InvalidAppTime", "Giờ dự kiến giao xe không hợp lệ.");
        if (string.IsNullOrWhiteSpace(dto.AppTimeFrom))
            return Fail(400, "ErrCarSv.SerAppCreateDL_AppTimeFromNotEmpty", "Giờ hẹn không được trống.");
        if (!TimeSpan.TryParse(dto.AppTimeFrom.Trim(), CultureInfo.InvariantCulture, out var tsFrom))
            return Fail(400, "ErrCarSv.SerAppCreateDL_InvalidAppTimeFrom", "Giờ hẹn không hợp lệ.");

        var dtFrom = dto.AppDateTimeFrom.Value.Date.Add(tsFrom);
        var dtTo = dto.AppDateTime.Value.Date.Add(tsTo);
        if (dtFrom < DateTime.Now.AddMinutes(-5))
            return Fail(400, "ErrCarSv.SerAppCreateDL_InvaliddtDateTimeFrom", "Thời gian hẹn bắt đầu phải >= thời điểm hiện tại.");
        if (dtFrom >= dtTo)
            return Fail(400, "ErrCarSv.SerAppCreateDL_InvaliddtDateTimeTo", "Thời gian hẹn bắt đầu phải trước thời gian dự kiến giao xe.");
        if (dtFrom > DateTime.Now.AddYears(1))
            return Fail(400, "ErrCarSv.SerAppCreateDL_AppDateTimeFrom_IsOutOfRange", "Chỉ đặt lịch trong vòng một năm.");

        var cus = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == dto.CusID.Value);
        if (cus == null) return Fail(400, "ErrCarSv.SerAppCreateDL_CusIDNotEmpty", "Không tìm thấy khách hàng.");
        if (cus.IsActive == "0") return Fail(400, "ErrCarSv.SerAppCreateDL_CusInactive", "Khách hàng đang bị khóa.");
        var car = await db.Cars.AsNoTracking().FirstOrDefaultAsync(c => c.Id == dto.CarID.Value);
        if (car == null) return Fail(400, "ErrCarSv.SerAppCreateDL_CarIDNotEmpty", "Không tìm thấy xe.");
        if (car.CustomerId != cus.Id) return Fail(400, "ErrCarSv.SerAppCreateDL_CarIDNotMatchCusID", "Xe không thuộc khách hàng đã chọn.");
        var type = dto.AppTypeCode.Trim();
        if (!await db.MstSerAppTypes.AnyAsync(x => x.AppTypeCode == type))
            return Fail(400, "ErrCarSv.SerAppCreateDL_AppTypeCodeNotFound", $"Loại cuộc hẹn '{type}' không có trong danh mục.");
        var badPart = await CheckPartItemsAsync(rq?.Lst_Ser_AppPartItems, "SerAppCreateDL");
        if (badPart != null) return badPart;
        var cav = await db.SerCavities.AsNoTracking().FirstOrDefaultAsync(c => c.Id.ToString() == dto.CavityID.Trim() || c.CavityNo == dto.CavityID.Trim());
        if (cav == null)
            return Fail(400, "ErrCarSv.SerAppCreateDL_CavityNotFound", $"Khoang sửa chữa '{dto.CavityID.Trim()}' không tồn tại.");
        if (cav.IsActive != "1")
            return Fail(400, "ErrCarSv.SerAppCreateDL_CavityInactive", $"Khoang sửa chữa '{cav.CavityNo}' đã ngưng hoạt động.");
        await using var tx = await db.Database.BeginTransactionAsync();
        if (db.Database.IsNpgsql()) await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({"app-cavity:" + cav.Id}))");
        var conflictCreate = await CheckCavityConflictAsync(cav.Id.ToString(), cav.CavityNo, dtFrom, dtTo, 0, "SerAppCreateDL");
        if (conflictCreate != null) return conflictCreate;

        var dlr = string.IsNullOrWhiteSpace(dto.DealerCode) ? (cus.DealerCode ?? "VNN054") : dto.DealerCode.Trim();
        var appNo = string.IsNullOrWhiteSpace(dto.AppNo) ? await GenAppNoAsync(dlr) : dto.AppNo.Trim().ToUpperInvariant();
        if (await db.SerApps.AnyAsync(x => x.AppNo == appNo))
            return Fail(400, "ErrCarSv.Ser_App_Exist", $"Số cuộc hẹn '{appNo}' đã tồn tại.");

        var svcItems = await BuildServiceItemsAsync(rq?.Lst_Ser_AppServiceItems);
        var partItems = await BuildPartItemsAsync(rq?.Lst_Ser_AppPartItems);

        var entity = new SerApp
        {
            AppNo = appNo,
            DealerCode = dlr,
            CusID = cus.Id,
            CusName = cus.Name,
            CusTel = cus.Tel ?? cus.Phone,
            CusMobile = cus.Mobile ?? cus.Phone,
            CusAddress = cus.Address,
            OwnerName = cus.Name,
            TaxCode = cus.TaxCode,
            ProvinceCode = cus.ProvinceCode,
            ProvinceName = cus.ProvinceName,
            DistrictCode = cus.DistrictCode,
            DistrictName = cus.DistrictName,
            CarID = car.Id,
            PlateNo = car.Plate,
            FrameNo = car.Vin,
            EngineNo = car.EngineNo,
            ColorCode = car.Color,
            ProductYear = car.Year > 0 ? car.Year.ToString() : null,
            MemberCarID = car.MemberCarID,
            TradeMarkCode = car.TradeMarkCode,
            TradeMarkName = car.TradeMarkName,
            ModelID = car.ModelID,
            ModelName = car.Model,
            TrademarkNameModel = string.IsNullOrWhiteSpace(car.TradeMarkName) ? car.Model : $"{car.TradeMarkName} - {car.Model}",
            Creator = actor,
            UserName = actor,
            Source = string.IsNullOrWhiteSpace(dto.Source) ? "DMS" : dto.Source.Trim(),
            CVDVCode = dto.CVDVCode,
            EngineerName = dto.EngineerName,
            CavityID = cav?.Id.ToString() ?? dto.CavityID.Trim(),
            CavityName = cav?.CavityName ?? dto.CavityID.Trim(),
            sc_CavityNo = cav?.CavityNo,
            sc_CavityName = cav?.CavityName,
            AppDateTimeFrom = dto.AppDateTimeFrom.Value.Date,
            AppTimeFrom = tsFrom.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture),
            AppDateTime = dto.AppDateTime.Value.Date,
            AppTime = tsTo.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture),
            AppStatus = SerAppStatusCode.Pending,
            CusRequest = dto.CusRequest,
            AppTypeCode = dto.AppTypeCode.Trim(),
            ROID = ro?.Id,
            RONo = ro?.Code,
            InsNo = dto.InsNo ?? car.InsNo,
            Note = dto.Note,
            CreatedDate = DateTime.Now,
            LogLUDateTime = DateTime.Now,
            LogLUBy = actor,
            ServiceItems = svcItems,
            PartItems = partItems
        };

        db.SerApps.Add(entity);
        await db.SaveChangesAsync();

        if (ro != null)
        {
            ro.AppId = entity.Id.ToString();
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        return Ok(ProjectApp(entity, true), "Tạo cuộc hẹn dịch vụ thành công.");
    }

    public async Task<SerApiResult<object>> UpdateDLAsync(SerAppRqDto? rq, string actor)
    {
        var dto = rq?.Ser_App;
        if (dto == null || dto.AppId <= 0)
            return Fail(400, "ErrCarSv.SerAppUpdateDL_InvalidInput", "Thiếu AppId.");

        var entity = await db.SerApps.Include(x => x.ServiceItems).Include(x => x.PartItems).FirstOrDefaultAsync(x => x.Id == dto.AppId);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_App_CheckDB_AppIdNotFound", "Không tìm thấy cuộc hẹn.");
        if (entity.AppStatus == SerAppStatusCode.Approve || entity.AppStatus == SerAppStatusCode.Cancel)
            return Fail(400, "ErrCarSv.Ser_App_CheckDB_AppStatusNotMatched", "Cuộc hẹn đã tiếp nhận hoặc đã hủy không được sửa.");

        if (!string.IsNullOrWhiteSpace(dto.CavityID))
        {
            var cav = await db.SerCavities.AsNoTracking().FirstOrDefaultAsync(c => c.Id.ToString() == dto.CavityID.Trim() || c.CavityNo == dto.CavityID.Trim());
            if (cav == null)
                return Fail(400, "ErrCarSv.SerAppUpdateDL_CavityNotFound", $"Khoang sửa chữa '{dto.CavityID.Trim()}' không tồn tại.");
            if (cav.IsActive != "1")
                return Fail(400, "ErrCarSv.SerAppUpdateDL_CavityInactive", $"Khoang sửa chữa '{cav.CavityNo}' đã ngưng hoạt động.");
            entity.CavityID = cav.Id.ToString();
            entity.CavityName = cav.CavityName; entity.sc_CavityNo = cav.CavityNo; entity.sc_CavityName = cav.CavityName;
        }
        foreach (var t in new[] { dto.AppTimeFrom, dto.AppTime })
            if (!string.IsNullOrWhiteSpace(t) && !TimeSpan.TryParse(t.Trim(), CultureInfo.InvariantCulture, out _))
                return Fail(400, "ErrCarSv.SerAppUpdateDL_InvalidAppTime", $"Giờ '{t}' không hợp lệ.");
        var badPart = await CheckPartItemsAsync(rq?.Lst_Ser_AppPartItems, "SerAppUpdateDL");
        if (badPart != null) return badPart;
        var oldFrom = (entity.AppDateTimeFrom.Date, entity.AppTimeFrom);
        if (!string.IsNullOrWhiteSpace(dto.AppTypeCode)) entity.AppTypeCode = dto.AppTypeCode.Trim();
        if (dto.AppDateTimeFrom.HasValue) entity.AppDateTimeFrom = dto.AppDateTimeFrom.Value.Date;
        if (dto.AppDateTime.HasValue) entity.AppDateTime = dto.AppDateTime.Value.Date;
        if (!string.IsNullOrWhiteSpace(dto.AppTimeFrom) && TimeSpan.TryParse(dto.AppTimeFrom.Trim(), CultureInfo.InvariantCulture, out var tf))
            entity.AppTimeFrom = tf.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);
        if (!string.IsNullOrWhiteSpace(dto.AppTime) && TimeSpan.TryParse(dto.AppTime.Trim(), CultureInfo.InvariantCulture, out var tt))
            entity.AppTime = tt.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);

        if (TimeSpan.TryParse(entity.AppTimeFrom, out var fTs) && TimeSpan.TryParse(entity.AppTime, out var tTs))
        {
            if (entity.AppDateTimeFrom.Date.Add(fTs) >= entity.AppDateTime.Date.Add(tTs))
                return Fail(400, "ErrCarSv.SerAppUpdateDL_InvaliddtDateTimeTo", "Thời gian hẹn bắt đầu phải trước thời gian dự kiến giao xe.");
            if (oldFrom != (entity.AppDateTimeFrom.Date, entity.AppTimeFrom) && entity.AppDateTimeFrom.Date.Add(fTs) < DateTime.Now.AddMinutes(-5))
                return Fail(400, "ErrCarSv.SerAppUpdateDL_InvaliddtDateTimeFrom", "Không dời lịch hẹn về quá khứ.");

            if (!string.IsNullOrWhiteSpace(entity.CavityID))
            {
                var conflictUpd = await CheckCavityConflictAsync(entity.CavityID, entity.sc_CavityNo ?? entity.CavityName,
                    entity.AppDateTimeFrom.Date.Add(fTs), entity.AppDateTime.Date.Add(tTs), entity.Id, "SerAppUpdateDL");
                if (conflictUpd != null) return conflictUpd;
            }
        }

        if (dto.CusRequest != null) entity.CusRequest = dto.CusRequest;
        if (dto.CVDVCode != null) entity.CVDVCode = dto.CVDVCode;
        if (dto.EngineerName != null) entity.EngineerName = dto.EngineerName;
        if (dto.Note != null) entity.Note = dto.Note;

        if (rq?.Lst_Ser_AppServiceItems != null)
        {
            db.SerAppServiceItems.RemoveRange(entity.ServiceItems);
            entity.ServiceItems = await BuildServiceItemsAsync(rq.Lst_Ser_AppServiceItems);
        }
        if (rq?.Lst_Ser_AppPartItems != null)
        {
            db.SerAppPartItems.RemoveRange(entity.PartItems);
            entity.PartItems = await BuildPartItemsAsync(rq.Lst_Ser_AppPartItems);
        }

        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectApp(entity, true), "Cập nhật cuộc hẹn thành công.");
    }

    public async Task<SerApiResult<object>> ConfirmDLAsync(int appId, string actor)
    {
        if (appId <= 0) return Fail(400, "ErrCarSv.SerAppConfirmDL_AppIdInvalid", "AppId không hợp lệ.");
        var entity = await db.SerApps.Include(x => x.ServiceItems).Include(x => x.PartItems).FirstOrDefaultAsync(x => x.Id == appId);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_App_CheckDB_AppIdNotFound", "Không tìm thấy cuộc hẹn.");
        if (entity.AppStatus != SerAppStatusCode.Pending && entity.AppStatus != SerAppStatusCode.Contacted)
            return Fail(400, "ErrCarSv.Ser_App_CheckDB_AppStatusNotMatched", "Chỉ xác nhận được cuộc hẹn Mới tạo hoặc Đã liên hệ.");

        entity.AppStatus = SerAppStatusCode.Confirm;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectApp(entity, true), "Đã xác nhận cuộc hẹn dịch vụ.");
    }

    public async Task<SerApiResult<object>> CancelDLAsync(int appId, string actor)
    {
        if (appId <= 0) return Fail(400, "ErrCarSv.SerAppCancelDL_AppIdInvalid", "AppId không hợp lệ.");
        var entity = await db.SerApps.Include(x => x.ServiceItems).Include(x => x.PartItems).FirstOrDefaultAsync(x => x.Id == appId);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_App_CheckDB_AppIdNotFound", "Không tìm thấy cuộc hẹn.");
        if (entity.AppStatus == SerAppStatusCode.Approve)
            return Fail(400, "ErrCarSv.Ser_AppX_UpdateStatus_StatusReceptionNotCancel", "Cuộc hẹn đã tiếp nhận thành RO không thể hủy.");
        if (entity.AppStatus == SerAppStatusCode.Cancel)
            return Fail(400, "ErrCarSv.Ser_App_CheckDB_AppStatusNotMatched", "Cuộc hẹn đã hủy trước đó.");

        entity.AppStatus = SerAppStatusCode.Cancel;
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        if (entity.ROID.HasValue)
        {
            var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == entity.ROID.Value);
            if (ro != null && ro.AppId == entity.Id.ToString()) ro.AppId = null;
        }
        await db.SaveChangesAsync();
        return Ok(ProjectApp(entity, true), "Đã hủy cuộc hẹn dịch vụ.");
    }

    public async Task<string> BuildExportCsvAsync(string? appNo, string? plateNo, string? appStatus, string? dealerCode)
    {
        var paged = await SearchAsync(appNo, plateNo, null, null, appStatus, null, dealerCode, null, null, 0, 5000);
        var sb = new StringBuilder();
        sb.AppendLine("AppId,AppNo,PlateNo,CusName,CusTel,TrademarkNameModel,CavityName,AppDateTimeFrom,AppTimeFrom,AppDateTime,AppTime,NewAppStatus,CusRequest");
        foreach (dynamic item in paged.Items)
            sb.AppendLine($"{item.appId},\"{item.appNo}\",\"{item.plateNo}\",\"{item.cusName}\",\"{item.cusTel}\",\"{item.trademarkNameModel}\",\"{item.cavityName}\",{item.appDateTimeFrom:yyyy-MM-dd},\"{item.appTimeFrom}\",{item.appDateTime:yyyy-MM-dd},\"{item.appTime}\",\"{item.newAppStatus}\",\"{item.cusRequest}\"");
        return sb.ToString();
    }

    private async Task<List<SerAppServiceItem>> BuildServiceItemsAsync(List<SerAppServiceItemDto>? items)
    {
        var result = new List<SerAppServiceItem>();
        if (items == null || items.Count == 0) return result;
        var masters = await db.SerMstServices.AsNoTracking().ToListAsync();
        foreach (var it in items)
        {
            if (string.IsNullOrWhiteSpace(it.SerID) && string.IsNullOrWhiteSpace(it.SerCode)) continue;
            var m = masters.FirstOrDefault(s => s.SerId == it.SerID?.Trim() || s.SerCode == it.SerCode?.Trim());
            result.Add(new SerAppServiceItem
            {
                SerID = m?.SerId ?? it.SerID ?? "",
                SerCode = m?.SerCode ?? it.SerCode,
                SerName = m?.SerName ?? it.SerName,
                Note = it.Note,
                StdManHour = it.StdManHour ?? m?.StdManHour ?? 1
            });
        }
        return result;
    }

    private async Task<SerApiResult<object>?> CheckPartItemsAsync(List<SerAppPartItemDto>? items, string pfx)
    {
        foreach (var it in items ?? [])
        {
            var code = it.PartCode?.Trim().ToUpper();
            if (!await db.Parts.AnyAsync(x => x.Id == it.PartID || (code != null && x.Code.ToUpper() == code)))
                return Fail(400, $"ErrCarSv.{pfx}_PartNotFound", $"Không tìm thấy phụ tùng '{it.PartCode ?? it.PartID.ToString()}'.");
            if (it.Quantity is <= 0) return Fail(400, $"ErrCarSv.{pfx}_InvalidQuantity", "Số lượng phụ tùng phải lớn hơn 0.");
        }
        return null;
    }

    private async Task<List<SerAppPartItem>> BuildPartItemsAsync(List<SerAppPartItemDto>? items)
    {
        var result = new List<SerAppPartItem>();
        if (items == null || items.Count == 0) return result;
        var parts = await db.Parts.AsNoTracking().ToListAsync();
        foreach (var it in items)
        {
            var p = parts.FirstOrDefault(x => x.Id == it.PartID || (!string.IsNullOrWhiteSpace(it.PartCode) && string.Equals(x.Code, it.PartCode.Trim(), StringComparison.OrdinalIgnoreCase)));
            if (p == null) continue;
            var qty = it.Quantity ?? 1;
            result.Add(new SerAppPartItem
            {
                PartID = p.Id,
                PartCode = p.Code,
                VieName = p.Name,
                EngName = p.EngName,
                Unit = p.Unit,
                InventoryQuantity = p.Quantity,
                Quantity = qty,
                Need = qty,
                Note = it.Note
            });
        }
        return result;
    }

    private static object ProjectApp(SerApp x, bool includeChildren) => new
    {
        appId = x.Id,
        appNo = x.AppNo,
        receptionFNo = x.ReceptionFNo,
        dealerCode = x.DealerCode,
        cusID = x.CusID,
        cusName = x.CusName,
        cusTel = x.CusTel,
        cusMobile = x.CusMobile,
        cusAddress = x.CusAddress,
        ownerName = x.OwnerName,
        taxCode = x.TaxCode,
        provinceCode = x.ProvinceCode,
        provinceName = x.ProvinceName,
        districtCode = x.DistrictCode,
        districtName = x.DistrictName,
        carID = x.CarID,
        plateNo = x.PlateNo,
        frameNo = x.FrameNo,
        engineNo = x.EngineNo,
        colorCode = x.ColorCode,
        productionCode = x.ProductionCode,
        productYear = x.ProductYear,
        memberCarID = x.MemberCarID,
        tradeMarkCode = x.TradeMarkCode,
        tradeMarkName = x.TradeMarkName,
        modelID = x.ModelID,
        modelName = x.ModelName,
        trademarkNameModel = x.TrademarkNameModel,
        userName = x.UserName,
        creator = x.Creator,
        source = x.Source,
        engineerName = x.EngineerName,
        cvdvCode = x.CVDVCode,
        cavityID = x.CavityID,
        cavityName = x.CavityName,
        sc_CavityNo = x.sc_CavityNo,
        sc_CavityName = x.sc_CavityName,
        se_EngineerNo = x.se_EngineerNo,
        se_EngineerId = x.se_EngineerId,
        se_EngineerName = x.se_EngineerName,
        srf_ReceptionFNo = x.srf_ReceptionFNo,
        appDateTimeFrom = x.AppDateTimeFrom,
        appTimeFrom = x.AppTimeFrom,
        appDateTime = x.AppDateTime,
        appTime = x.AppTime,
        appStatus = x.AppStatus,
        newAppStatus = x.NewAppStatus,
        cusRequest = x.CusRequest,
        appTypeCode = x.AppTypeCode,
        roID = x.ROID,
        roNo = x.RONo,
        insNo = x.InsNo,
        note = x.Note,
        createdDate = x.CreatedDate,
        serviceItems = includeChildren ? x.ServiceItems.Select(ProjectSvcItem).ToList() : null,
        partItems = includeChildren ? x.PartItems.Select(ProjectPartItem).ToList() : null
    };

    private static object ProjectSvcItem(SerAppServiceItem s) => new
    {
        itemID = s.Id,
        appId = s.AppId,
        serID = s.SerID,
        serCode = s.SerCode,
        serName = s.SerName,
        note = s.Note,
        stdManHour = s.StdManHour
    };

    private static object ProjectPartItem(SerAppPartItem p) => new
    {
        id = p.Id,
        appId = p.AppId,
        partID = p.PartID,
        partCode = p.PartCode,
        vieName = p.VieName,
        engName = p.EngName,
        unit = p.Unit,
        inventoryQuantity = p.InventoryQuantity,
        quantity = p.Quantity,
        need = p.Need,
        note = p.Note
    };
}
