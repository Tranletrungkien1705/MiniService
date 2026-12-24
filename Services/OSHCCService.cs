using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class OSHCCSerAppDto
{
    public string? AppNo { get; set; }
    public string? DealerCode { get; set; }
    public string? AppDateTimeFrom { get; set; }
    public string? AppTimeFrom { get; set; }
    public string? AppDateTime { get; set; }
    public string? AppTime { get; set; }
    public string? AppTypeCode { get; set; }
    public string? Source { get; set; }
    public string? CVDVCode { get; set; }
    public string? CusRequest { get; set; }
    public string? CreatedDate { get; set; }
    public string? Creator { get; set; }
    public string? PlateNo { get; set; }
    public string? FrameNo { get; set; }
    public string? CusName { get; set; }
    public string? Address { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? ContName { get; set; }
    public string? ContAddress { get; set; }
    public string? ContMobile { get; set; }
    public string? ContEmail { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? AppStatus { get; set; }
}

public class OSHCCSerCarInputDto
{
    public string? PlateNo { get; set; }
    public string? FrameNo { get; set; }
    public string? ModelName { get; set; }
    public string? TradeMarkCode { get; set; }
}

public class OSHCCSerAppRqDto
{
    public OSHCCSerAppDto? Ser_App { get; set; }
    public List<OSHCCSerCarInputDto>? Lst_Ser_Car { get; set; }
}

public interface IOSHCCService
{
    Task<SerApiResult<object>> SearchROHistoryListAsync(string? dealerCode, string? frameNo, string? plateNo);
    Task<SerApiResult<object>> SearchRODetailHistoryAsync(int? roId);
    Task<SerApiResult<object>> SearchCustomerCarAsync(string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? mobile, int start, int count);
    Task<SerApiResult<object>> SearchCarAsync(string? dealerCode, string? mobile, int start, int count);
    Task<SerApiResult<object>> SearhCVDVAsync(string? dealerCode, string? isEngineer, string? isActive);
    Task<SerApiResult<object>> SerAppCreateAsync(OSHCCSerAppRqDto? rq, string actor);
    Task<SerApiResult<object>> SerAppUpdAppStatusAsync(OSHCCSerAppRqDto? rq, string actor);
    Task<SerApiResult<object>> RptVehicleServiceFrequencyAsync(string? dealerCode, DateTime? checkInFrom, DateTime? checkInTo, string? plateNo, string? frameNo, int? qtyFrom, int? qtyTo);
    Task<SerApiResult<object>> RptVehicleServiceFrequencyDtlAsync(string? dealerCode, DateTime? checkInFrom, DateTime? checkInTo, string? plateNo, string? frameNo);
}

/// <summary>
/// Port 1:1 OSHCCController.cs (9 actions) &amp; BizCarSv.HCC.cs.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\OSHCCController.cs
/// </summary>
public class OSHCCService(AppDbContext db) : IOSHCCService
{
    public async Task<SerApiResult<object>> SearchROHistoryListAsync(string? dealerCode, string? frameNo, string? plateNo)
    {
        // OSHCCController.cs L137-156: Status in {RPRD, PAID, FNS}, DealerCode ==, FrameNo LIKE, PlateNo LIKE
        var q = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Where(r => r.Status == ROStatus.Repaired || r.Status == ROStatus.Paid || r.Status == ROStatus.Finished);

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(r => r.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = $"%{frameNo.Trim()}%";
            q = q.Where(r => (r.FrameNo != null && EF.Functions.Like(r.FrameNo, pat)) || (r.Car.Vin != null && EF.Functions.Like(r.Car.Vin, pat)));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = $"%{plateNo.Trim()}%";
            q = q.Where(r => (r.PlateNo != null && EF.Functions.Like(r.PlateNo, pat)) || EF.Functions.Like(r.Car.Plate, pat));
        }

        var ros = await q.OrderByDescending(r => r.Id).Take(100).AsNoTracking().ToListAsync();
        var dealers = await db.MstDealers.AsNoTracking().ToDictionaryAsync(d => d.DealerCode, d => d.DealerName);

        var list = ros.Select(r => new
        {
            dealerCode = r.DealerCode ?? "",
            dealerName = !string.IsNullOrWhiteSpace(r.DealerCode) && dealers.TryGetValue(r.DealerCode, out var dn) ? dn : "",
            plateNo = r.PlateNo ?? r.Car.Plate,
            frameNo = r.FrameNo ?? r.Car.Vin ?? "",
            roId = r.Id,
            roNo = r.Code,
            creator = r.ServiceAdvisor ?? r.CreatedBy,
            tradeMarkCode = r.TradeMarkCode ?? r.Car.TradeMarkCode ?? "",
            modelID = r.ModelID ?? r.Car.ModelID ?? "",
            modelName = r.ModelName ?? r.Car.Model,
            colorCode = r.ColorCode ?? r.Car.Color ?? "",
            checkInDate = r.IntakeAt ?? r.CreatedAt,
            actualDeliveryDate = r.FinishedAt,
            cusRequest = r.CustomerRequest ?? ""
        }).ToList();

        return new(true, 200, "0", "OK", new { lst_Ser_RO_History = list });
    }

    public async Task<SerApiResult<object>> SearchRODetailHistoryAsync(int? roId)
    {
        if (!roId.HasValue || roId.Value <= 0)
            return new(false, 400, "ErrCarSv.OSHCC_Ser_RO_GetDetailStatusHistory", "ROID không hợp lệ.", null);

        var ro = await db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == roId.Value);

        if (ro == null)
            return new(false, 404, "ErrCarSv.Ser_RO_NotFound", $"Không tìm thấy RO #{roId.Value}.", null);

        var roList = new[]
        {
            new
            {
                roId = ro.Id,
                roNo = ro.Code,
                checkInDate = ro.IntakeAt ?? ro.CreatedAt,
                actualDeliveryDate = ro.FinishedAt,
                plateNo = ro.PlateNo ?? ro.Car.Plate,
                tradeMarkCode = ro.TradeMarkCode ?? ro.Car.TradeMarkCode ?? "",
                tradeMarkName = ro.TradeMarkName ?? ro.Car.TradeMarkName ?? "",
                engineNo = ro.EngineNo ?? ro.Car.EngineNo ?? "",
                frameNo = ro.FrameNo ?? ro.Car.Vin ?? "",
                modelID = ro.ModelID ?? ro.Car.ModelID ?? "",
                modelName = ro.ModelName ?? ro.Car.Model,
                colorCode = ro.ColorCode ?? ro.Car.Color ?? "",
                km = ro.Odometer
            }
        };

        var services = ro.Lines.Where(l => l.Type == LineType.Labor).Select(l => new
        {
            serCode = l.ItemCode ?? "",
            serName = l.Name,
            stdManHour = l.StdManHour,
            actManHour = l.ActManHour,
            price = l.UnitPrice,
            factor = l.Factor,
            vat = l.VAT,
            amount = l.AfterVatAmount
        }).ToList();

        var parts = ro.Lines.Where(l => l.Type == LineType.Part).Select(l => new
        {
            partCode = l.ItemCode ?? "",
            vieName = l.Name,
            unit = l.Unit ?? "cái",
            quantity = l.Quantity,
            price = l.UnitPrice,
            factor = l.Factor,
            vat = l.VAT,
            amount = l.AfterVatAmount
        }).ToList();

        return new(true, 200, "0", "OK", new { lst_Ser_RO = roList, lst_Ser_Service = services, lst_Ser_Part = parts });
    }

    public async Task<SerApiResult<object>> SearchCustomerCarAsync(string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? mobile, int start, int count)
    {
        if (start < 0) start = 0;
        if (count <= 0) count = 20;

        // OSHCCController.cs L569-590 + BizCarSv.HCC.cs L1030,1035: IsActive=="1", DealerCode ==, CusName/PlateNo/FrameNo/Mobile LIKE
        var q = db.Cars.AsNoTracking().Include(c => c.Customer)
            .Where(c => c.IsActive == "1" && c.Customer.IsActive == "1")
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(c => c.DealerCode == dc || c.Customer.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = $"%{cusName.Trim()}%";
            q = q.Where(c => EF.Functions.Like(c.Customer.Name, pat));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = $"%{plateNo.Trim()}%";
            q = q.Where(c => EF.Functions.Like(c.Plate, pat));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = $"%{frameNo.Trim()}%";
            q = q.Where(c => c.Vin != null && EF.Functions.Like(c.Vin, pat));
        }
        if (!string.IsNullOrWhiteSpace(mobile))
        {
            var pat = $"%{mobile.Trim()}%";
            q = q.Where(c => (c.Customer.Mobile != null && EF.Functions.Like(c.Customer.Mobile, pat))
                || (c.Customer.Phone != null && EF.Functions.Like(c.Customer.Phone, pat))
                || (c.Customer.Tel != null && EF.Functions.Like(c.Customer.Tel, pat)));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(c => c.Id).Skip(start).Take(count).AsNoTracking().ToListAsync();

        var list = rows.Select(c => new
        {
            cusID = c.CustomerId,
            carID = c.Id,
            cusName = c.Customer.Name,
            cusMobile = c.Customer.Mobile ?? c.Customer.Phone ?? "",
            cusTel = c.Customer.Tel ?? "",
            dob = c.Customer.DOB,
            dealerCode = c.DealerCode ?? c.Customer.DealerCode ?? "",
            sex = c.Customer.Sex ?? "",
            sexText = c.Customer.Sex == "1" ? "Nam" : c.Customer.Sex == "0" ? "Nữ" : "",
            email = c.Customer.Email ?? "",
            cusAddress = c.Customer.Address ?? "",
            plateNo = c.Plate,
            frameNo = c.Vin ?? "",
            isActive = c.IsActive,
            tradeMarkCode = c.TradeMarkCode ?? "",
            modelID = c.ModelID ?? "",
            modelName = c.Model,
            colorCode = c.Color ?? "",
            warrantyRegistrationDate = c.WarrantyRegistrationDate,
            currentKm = c.CurrentKm,
            provinceCode = c.Customer.ProvinceCode ?? "",
            provinceName = c.Customer.ProvinceName ?? "",
            districtCode = c.Customer.DistrictCode ?? "",
            districtName = c.Customer.DistrictName ?? "",
            taxCode = c.Customer.TaxCode ?? "",
            idCardNo = c.Customer.IDCardNo ?? "",
            contName = c.Customer.ContName ?? "",
            contAddress = c.Customer.ContAddress ?? "",
            contEmail = c.Customer.ContEmail ?? "",
            contMobile = c.Customer.ContMobile ?? ""
        }).ToList();

        return new(true, 200, "0", "OK", new
        {
            lst_Service_Ser_Customer_Summary = new[] { new { myCount = total } },
            lst_Service_Ser_CustomerCar_Service = list
        });
    }

    public async Task<SerApiResult<object>> SearchCarAsync(string? dealerCode, string? mobile, int start, int count)
    {
        if (start < 0) start = 0;
        if (count <= 0) count = 20;

        var q = db.Cars.AsNoTracking().Include(c => c.Customer)
            .Where(c => c.IsActive == "1")
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(c => c.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(mobile))
        {
            var m = mobile.Trim();
            q = q.Where(c => c.Customer.Mobile == m || c.Customer.Phone == m || c.Customer.Tel == m);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(c => c.Id).Skip(start).Take(count).AsNoTracking().ToListAsync();
        var dealers = await db.MstDealers.AsNoTracking().ToDictionaryAsync(d => d.DealerCode, d => d.DealerName);

        var list = rows.Select(c => new
        {
            plateNo = c.Plate,
            frameNo = c.Vin ?? "",
            tradeMarkCode = c.TradeMarkCode ?? "",
            tradeMarkName = c.TradeMarkName ?? "",
            modelID = c.ModelID ?? "",
            modelCode = c.ModelCode ?? "",
            modelName = c.Model,
            colorCode = c.Color ?? "",
            engineNo = c.EngineNo ?? "",
            currentKm = c.CurrentKm,
            warrantyRegistrationDate = c.WarrantyRegistrationDate,
            warrantyKM = c.WarrantyKM,
            warrantyExpiresDate = c.WarrantyExpiresDate,
            dealerCode = c.DealerCode ?? "",
            dealerName = !string.IsNullOrWhiteSpace(c.DealerCode) && dealers.TryGetValue(c.DealerCode, out var dn) ? dn : ""
        }).ToList();

        return new(true, 200, "0", "OK", new
        {
            lst_Ser_Car_Summary = new[] { new { myCount = total } },
            lst_OSHCC_Ser_Car = list
        });
    }

    public async Task<SerApiResult<object>> SearhCVDVAsync(string? dealerCode, string? isEngineer, string? isActive)
    {
        // BizCarSv.HCC.cs L4776-4778: DealerCode ==, IsEngineer ==, IsActive ==
        var q = db.SerEngineers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(isEngineer))
        {
            var ie = isEngineer.Trim();
            q = q.Where(x => x.IsEngineer == ie);
        }
        if (!string.IsNullOrWhiteSpace(isActive))
        {
            var ia = isActive.Trim();
            q = q.Where(x => x.IsActive == ia);
        }

        var rows = await q.OrderBy(x => x.GroupRID).ThenBy(x => x.EngineerNo).AsNoTracking().ToListAsync();
        var list = rows.Select(x => new
        {
            x.Id,
            x.DealerCode,
            x.EngineerNo,
            x.EngineerName,
            x.IsEngineer,
            x.IsActive,
            x.GroupRName,
            x.TypeEngineer
        }).ToList();

        return new(true, 200, "0", "OK", new { lst_Ser_Engineer = list });
    }

    public async Task<SerApiResult<object>> SerAppCreateAsync(OSHCCSerAppRqDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.OSHCCSerAppCreate_InvalidInput", "Dữ liệu tạo lịch hẹn OSHCC không hợp lệ.", null);
        if (rq.Ser_App == null)
            return new(false, 400, "ErrCarSv.OSHCCSerAppCreate_InvalidInputSerApp", "Thông tin Ser_App không được trống.", null);

        var s = rq.Ser_App;
        var dc = string.IsNullOrWhiteSpace(s.DealerCode) ? "VNN054" : s.DealerCode.Trim().ToUpperInvariant();
        var plate = (s.PlateNo ?? rq.Lst_Ser_Car?.FirstOrDefault()?.PlateNo ?? "").Trim().ToUpperInvariant();
        var frame = (s.FrameNo ?? rq.Lst_Ser_Car?.FirstOrDefault()?.FrameNo ?? "").Trim().ToUpperInvariant();
        var mobile = (s.Mobile ?? "").Trim();

        if (string.IsNullOrWhiteSpace(mobile))
            return new(false, 400, "ErrCarSv.OSHCCSerAppCreate_MobileNotEmpty", "Thiếu số di động của khách.", null);
        if (string.IsNullOrWhiteSpace(plate) && string.IsNullOrWhiteSpace(frame))
            return new(false, 400, "ErrCarSv.OSHCCSerAppCreate_PlateNoOrFrameNoNotEmpty", "Thiếu biển số hoặc số khung.", null);
        if (!DateTime.TryParse(s.AppDateTimeFrom, CultureInfo.InvariantCulture, DateTimeStyles.None, out var appFrom))
        {
            if (!string.IsNullOrWhiteSpace(s.AppDateTimeFrom))
                return new(false, 400, "ErrCarSv.OSHCCSerAppCreate_InvalidAppDateTimeFrom", "Ngày hẹn không hợp lệ.", null);
            appFrom = DateTime.Now.Date.AddDays(1);
        }
        if (!DateTime.TryParse(s.AppDateTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out var appTo))
        {
            if (!string.IsNullOrWhiteSpace(s.AppDateTime))
                return new(false, 400, "ErrCarSv.OSHCCSerAppCreate_InvalidAppDateTime", "Ngày dự kiến giao xe không hợp lệ.", null);
            appTo = appFrom;
        }
        if (appFrom.Date < DateTime.Now.Date || appTo.Date < appFrom.Date)
            return new(false, 400, "ErrCarSv.OSHCCSerAppCreate_InvalidAppDateTime", "Ngày hẹn phải từ hôm nay và không sau ngày giao xe.", null);

        await using var tx = await db.Database.BeginTransactionAsync();

        var cus = !string.IsNullOrWhiteSpace(mobile)
            ? await db.Customers.FirstOrDefaultAsync(c => c.Mobile == mobile || c.Phone == mobile)
            : null;
        if (cus == null)
        {
            cus = new Customer
            {
                Code = "KH-OSHCC-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(),
                Name = string.IsNullOrWhiteSpace(s.CusName) ? "Khách đặt hẹn OSHCC" : s.CusName.Trim(),
                Phone = mobile,
                Mobile = mobile,
                Email = s.Email?.Trim(),
                Address = s.Address?.Trim(),
                DealerCode = dc,
                ProvinceCode = s.ProvinceCode?.Trim(),
                DistrictCode = s.DistrictCode?.Trim(),
                ContName = s.ContName?.Trim(),
                ContAddress = s.ContAddress?.Trim(),
                ContMobile = s.ContMobile?.Trim(),
                ContEmail = s.ContEmail?.Trim(),
                CreatedBy = actor
            };
            db.Customers.Add(cus);
            await db.SaveChangesAsync();
        }

        Car? car = null;
        if (!string.IsNullOrWhiteSpace(plate))
            car = await db.Cars.FirstOrDefaultAsync(c => c.Plate == plate);
        if (car == null && !string.IsNullOrWhiteSpace(frame))
            car = await db.Cars.FirstOrDefaultAsync(c => c.Vin == frame);
        if (car == null)
        {
            car = new Car
            {
                Plate = string.IsNullOrWhiteSpace(plate) ? "TEMP-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant() : plate,
                Vin = string.IsNullOrWhiteSpace(frame) ? null : frame,
                Model = rq.Lst_Ser_Car?.FirstOrDefault()?.ModelName ?? "Hyundai",
                TradeMarkCode = rq.Lst_Ser_Car?.FirstOrDefault()?.TradeMarkCode ?? "HYUNDAI",
                CustomerId = cus.Id,
                DealerCode = dc,
                CreatedBy = actor
            };
            db.Cars.Add(car);
            await db.SaveChangesAsync();
        }

        if (await db.SerApps.AnyAsync(x => x.CarID == car.Id && x.AppDateTimeFrom.Date == appFrom.Date
                && (x.AppStatus == SerAppStatusCode.Pending || x.AppStatus == SerAppStatusCode.Confirm || x.AppStatus == SerAppStatusCode.Contacted)))
            return new(false, 400, "ErrCarSv.OSHCCSerAppCreate_Duplicate", $"Xe {car.Plate} đã có lịch hẹn chưa xử lý trong ngày {appFrom:dd/MM/yyyy}.", null);

        var allApps = db.SerApps.IgnoreQueryFilters().Where(x => x.OrgId == db.CurrentOrgId);
        var seq = await allApps.CountAsync() + 1;
        var appNo = string.IsNullOrWhiteSpace(s.AppNo) ? $"HEN-{dc}-{DateTime.Now:yyMMdd}-{seq:D3}" : s.AppNo.Trim().ToUpperInvariant();
        while (await allApps.AnyAsync(x => x.AppNo == appNo))
        {
            if (!string.IsNullOrWhiteSpace(s.AppNo))
                return new(false, 400, "ErrCarSv.Ser_App_Exist", $"Số cuộc hẹn '{appNo}' đã tồn tại.", null);
            appNo = $"HEN-{dc}-{DateTime.Now:yyMMdd}-{++seq:D3}";
        }

        var app = new SerApp
        {
            AppNo = appNo,
            DealerCode = dc,
            CusID = cus.Id,
            CusName = cus.Name,
            CusMobile = cus.Mobile,
            CusAddress = cus.Address,
            ProvinceCode = s.ProvinceCode?.Trim() ?? cus.ProvinceCode,
            DistrictCode = s.DistrictCode?.Trim() ?? cus.DistrictCode,
            CarID = car.Id,
            PlateNo = car.Plate,
            FrameNo = car.Vin,
            TradeMarkCode = car.TradeMarkCode,
            ModelName = car.Model,
            Source = string.IsNullOrWhiteSpace(s.Source) ? "OSHCC" : s.Source.Trim(),
            CVDVCode = s.CVDVCode?.Trim(),
            CavityID = "",   // tổng đài không biết khoang trống; quản đốc xếp sau
            AppTypeCode = string.IsNullOrWhiteSpace(s.AppTypeCode) ? "BDD" : s.AppTypeCode.Trim(),
            AppDateTimeFrom = appFrom,
            AppTimeFrom = string.IsNullOrWhiteSpace(s.AppTimeFrom) ? "08:00:00" : s.AppTimeFrom.Trim(),
            AppDateTime = appTo,
            AppTime = string.IsNullOrWhiteSpace(s.AppTime) ? "17:00:00" : s.AppTime.Trim(),
            AppStatus = SerAppStatusCode.Pending,
            CusRequest = s.CusRequest?.Trim(),
            Creator = string.IsNullOrWhiteSpace(s.Creator) ? actor : s.Creator.Trim(),
            CreatedDate = DateTime.Now,
            LogLUDateTime = DateTime.Now,
            LogLUBy = actor
        };
        db.SerApps.Add(app);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return new(true, 200, "0", "OK", new { app.Id, app.AppNo, app.DealerCode, app.AppStatus, app.PlateNo, app.CusName });
    }

    public async Task<SerApiResult<object>> SerAppUpdAppStatusAsync(OSHCCSerAppRqDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.OSHCCSerAppCreate_InvalidInput", "Dữ liệu cập nhật lịch hẹn OSHCC không hợp lệ.", null);
        if (rq.Ser_App == null || string.IsNullOrWhiteSpace(rq.Ser_App.AppNo))
            return new(false, 400, "ErrCarSv.OSHCCSerAppCreate_InvalidInputSerApp", "AppNo không được trống.", null);

        var s = rq.Ser_App;
        var appNo = s.AppNo.Trim().ToUpperInvariant();
        var app = await db.SerApps.FirstOrDefaultAsync(x => x.AppNo == appNo);
        if (app == null)
            return new(false, 404, "ErrCarSv.OSHCC_Ser_App_UpdAppStatusX_AppNoNotFound", $"Không tìm thấy lịch hẹn '{appNo}'.", null);

        var next = s.AppStatus?.Trim();
        if (!string.IsNullOrEmpty(next) && next != app.AppStatus)
        {
            // "3" (tiếp nhận) chỉ do lập lệnh sửa chữa đặt.
            if (next is not (SerAppStatusCode.Pending or SerAppStatusCode.Confirm or SerAppStatusCode.Cancel or SerAppStatusCode.Contacted))
                return new(false, 400, "ErrCarSv.OSHCC_Ser_App_UpdAppStatusX_InvalidAppStatus", $"Trạng thái lịch hẹn '{next}' không hợp lệ.", null);
            if (app.AppStatus is SerAppStatusCode.Approve or SerAppStatusCode.Cancel)
                return new(false, 400, "ErrCarSv.OSHCC_Ser_App_UpdAppStatusX_AppClosed", $"Lịch hẹn đã {SerAppStatusCode.ToTextVi(app.AppStatus).ToLowerInvariant()}, không đổi trạng thái được.", null);
            app.AppStatus = next;
        }
        // Partial PUT anti-wipe
        if (DateTime.TryParse(s.AppDateTimeFrom, CultureInfo.InvariantCulture, DateTimeStyles.None, out var af)) app.AppDateTimeFrom = af;
        if (!string.IsNullOrWhiteSpace(s.AppTimeFrom)) app.AppTimeFrom = s.AppTimeFrom.Trim();
        if (DateTime.TryParse(s.AppDateTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out var at)) app.AppDateTime = at;
        if (!string.IsNullOrWhiteSpace(s.AppTime)) app.AppTime = s.AppTime.Trim();
        if (!string.IsNullOrWhiteSpace(s.AppTypeCode)) app.AppTypeCode = s.AppTypeCode.Trim();
        if (!string.IsNullOrWhiteSpace(s.Source)) app.Source = s.Source.Trim();
        if (s.CVDVCode != null) app.CVDVCode = s.CVDVCode.Trim();
        if (s.CusRequest != null) app.CusRequest = s.CusRequest.Trim();
        app.LogLUDateTime = DateTime.Now;
        app.LogLUBy = actor;

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new { app.Id, app.AppNo, app.AppStatus, app.CusRequest, app.LogLUBy });
    }

    private IQueryable<RepairOrder> BuildFinishedRoQuery(string? dealerCode, DateTime? checkInFrom, DateTime? checkInTo, string? plateNo, string? frameNo)
    {
        var q = db.ROs.AsNoTracking()
            .Include(r => r.Car).ThenInclude(c => c.Customer)
            .Where(r => r.Status == ROStatus.Finished);

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(r => r.DealerCode == dc);
        }
        if (checkInFrom.HasValue)
            q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) >= checkInFrom.Value.Date);
        if (checkInTo.HasValue)
            q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) <= checkInTo.Value.Date.AddDays(1).AddSeconds(-1));
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var p = plateNo.Trim();
            q = q.Where(r => r.PlateNo == p || r.Car.Plate == p);
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var f = frameNo.Trim();
            q = q.Where(r => r.FrameNo == f || r.Car.Vin == f);
        }
        return q;
    }

    public async Task<SerApiResult<object>> RptVehicleServiceFrequencyAsync(string? dealerCode, DateTime? checkInFrom, DateTime? checkInTo, string? plateNo, string? frameNo, int? qtyFrom, int? qtyTo)
    {
        var ros = await BuildFinishedRoQuery(dealerCode, checkInFrom, checkInTo, plateNo, frameNo)
            .OrderByDescending(r => r.Id)
            .AsNoTracking().ToListAsync();

        var dealers = await db.MstDealers.AsNoTracking().ToDictionaryAsync(d => d.DealerCode, d => d.DealerName);
        var plateColors = await db.MstPlateColors.AsNoTracking().ToDictionaryAsync(p => p.PlateColorCode, p => p.PlateColorName);

        // BizCarSv.HCC.cs L4267,4312: t.QtyService >= 2 (không cho hạ ngưỡng dưới 2)
        var minQty = Math.Max(2, qtyFrom ?? 2);
        var grouped = ros
            .GroupBy(r => r.PlateNo ?? r.Car.Plate)
            .Select(g => new { Plate = g.Key, Qty = g.Count(), Latest = g.OrderByDescending(x => x.Id).First() })
            .Where(g => g.Qty >= minQty && (!qtyTo.HasValue || g.Qty <= qtyTo.Value))
            .Select(g =>
            {
                var r = g.Latest;
                var pc = r.Car.PlateColorCode ?? "";
                return new
                {
                    dealerCode = r.DealerCode ?? "",
                    dealerName = !string.IsNullOrWhiteSpace(r.DealerCode) && dealers.TryGetValue(r.DealerCode, out var dn) ? dn : "",
                    plateNo = g.Plate,
                    frameNo = r.FrameNo ?? r.Car.Vin ?? "",
                    tradeMarkCode = r.TradeMarkCode ?? r.Car.TradeMarkCode ?? "",
                    tradeMarkName = r.TradeMarkName ?? r.Car.TradeMarkName ?? "",
                    modelCode = r.ModelCode ?? r.Car.ModelCode ?? "",
                    modelName = r.ModelName ?? r.Car.Model,
                    dateBuyCar = r.Car.DateBuyCar,
                    plateColorCode = pc,
                    plateColorName = !string.IsNullOrWhiteSpace(pc) && plateColors.TryGetValue(pc, out var pcn) ? pcn : "",
                    cusName = r.CusName ?? r.Car.Customer.Name,
                    cusAddress = r.CusAddress ?? r.Car.Customer.Address ?? "",
                    cusMobile = r.CusMobile ?? r.Car.Customer.Mobile ?? "",
                    yearDOB = r.Car.Customer.DOB?.Year.ToString(),
                    qtyService = g.Qty
                };
            })
            .ToList();

        return new(true, 200, "0", "OK", new { lst_Rpt_Vehicle_Service_Frequency = grouped });
    }

    public async Task<SerApiResult<object>> RptVehicleServiceFrequencyDtlAsync(string? dealerCode, DateTime? checkInFrom, DateTime? checkInTo, string? plateNo, string? frameNo)
    {
        var ros = await BuildFinishedRoQuery(dealerCode, checkInFrom, checkInTo, plateNo, frameNo)
            .OrderByDescending(r => r.Id)
            .AsNoTracking().ToListAsync();

        var dealers = await db.MstDealers.AsNoTracking().ToDictionaryAsync(d => d.DealerCode, d => d.DealerName);
        var list = ros.Select(r => new
        {
            dealerCode = r.DealerCode ?? "",
            dealerName = !string.IsNullOrWhiteSpace(r.DealerCode) && dealers.TryGetValue(r.DealerCode, out var dn) ? dn : "",
            roNo = r.Code,
            cusName = r.CusName ?? r.Car.Customer.Name,
            plateNo = r.PlateNo ?? r.Car.Plate,
            frameNo = r.FrameNo ?? r.Car.Vin ?? "",
            modelCode = r.ModelCode ?? r.Car.ModelCode ?? "",
            modelName = r.ModelName ?? r.Car.Model,
            km = r.Odometer,
            creator = r.ServiceAdvisor ?? r.CreatedBy,
            checkInDate = r.IntakeAt ?? r.CreatedAt,
            actualDeliveryDate = r.FinishedAt,
            cusRequest = r.CustomerRequest ?? ""
        }).ToList();

        return new(true, 200, "0", "OK", new { lst_Rpt_Vehicle_Service_FrequencyDtl = list });
    }
}
