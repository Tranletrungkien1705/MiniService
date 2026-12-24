using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

internal static class SerWave15RoQueryHelper
{
    internal static IQueryable<RepairOrder> ApplyStatusFlags(
        IQueryable<RepairOrder> q,
        string? flagChoSua, string? flagDangSua, string? flagRepaired, string? flagCheckEnd,
        string? flagPaid, string? flagFinished, string? flagReject, string? flagKhongDung)
    {
        var anyFlag = flagChoSua == "1" || flagDangSua == "1" || flagRepaired == "1" || flagCheckEnd == "1"
                   || flagPaid == "1" || flagFinished == "1" || flagReject == "1" || flagKhongDung == "1";
        if (!anyFlag) return q;

        var statuses = new List<ROStatus>();
        if (flagChoSua == "1") { statuses.Add(ROStatus.Created); statuses.Add(ROStatus.Printed); statuses.Add(ROStatus.HasRO); }
        if (flagDangSua == "1") statuses.Add(ROStatus.InGarage);
        if (flagRepaired == "1") statuses.Add(ROStatus.Repaired);
        if (flagCheckEnd == "1") statuses.Add(ROStatus.CheckEnd);
        if (flagPaid == "1") statuses.Add(ROStatus.Paid);
        if (flagFinished == "1") statuses.Add(ROStatus.Finished);
        if (flagReject == "1") statuses.Add(ROStatus.Rejected);
        if (flagKhongDung == "1") { statuses.Add(ROStatus.Wait4Part); statuses.Add(ROStatus.HasPart); statuses.Add(ROStatus.NotResponding); }
        return q.Where(r => statuses.Contains(r.Status));
    }

    internal static string BuildTrademarkModel(RepairOrder r)
    {
        var tm = !string.IsNullOrWhiteSpace(r.TradeMarkName) ? r.TradeMarkName : (r.Car?.TradeMarkName ?? r.TradeMarkCode ?? "");
        var md = !string.IsNullOrWhiteSpace(r.ModelName) ? r.ModelName : (r.Car?.Model ?? r.ModelCode ?? "");
        return string.Join(" - ", new[] { tm, md }.Where(s => !string.IsNullOrWhiteSpace(s)));
    }
}

// =========================================================================
// 8. SearchROController -> ISearchROService
// =========================================================================
public interface ISearchROService
{
    Task<SerPagedData<object>> SearchDLAsync(
        string? dealerCode, DateTime? checkInDateFrom, DateTime? checkInDateTo,
        string? plateNo, string? frameNo, string? cusName, string? userName,
        string? flagChoSua, string? flagDangSua, string? flagRepaired, string? flagCheckEnd,
        string? flagPaid, string? flagFinished, string? flagReject, string? flagKhongDung,
        bool isWh, bool isV2, int pageIndex, int pageSize);
}

/// <summary>
/// Port 1:1 SearchROController.cs (SearchDL, SearchDL2, SearchWHDL) — Tra cứu báo giá / lệnh sửa chữa tại đại lý.
/// </summary>
public class SearchROService(AppDbContext db) : ISearchROService
{
    public async Task<SerPagedData<object>> SearchDLAsync(
        string? dealerCode, DateTime? checkInDateFrom, DateTime? checkInDateTo,
        string? plateNo, string? frameNo, string? cusName, string? userName,
        string? flagChoSua, string? flagDangSua, string? flagRepaired, string? flagCheckEnd,
        string? flagPaid, string? flagFinished, string? flagReject, string? flagKhongDung,
        bool isWh, bool isV2, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.ROs.AsNoTracking().Include(r => r.Car).Include(r => r.Customer).AsQueryable();

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(r => r.DealerCode == dc);
        }
        if (checkInDateFrom.HasValue)
        {
            var df = checkInDateFrom.Value.Date;
            q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) >= df);
        }
        if (checkInDateTo.HasValue)
        {
            var dt = checkInDateTo.Value.Date.AddDays(1).AddTicks(-1);
            q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) <= dt);
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(r => (r.PlateNo != null && EF.Functions.Like(r.PlateNo, pat, "\\")) || (r.Car != null && EF.Functions.Like(r.Car.Plate, pat, "\\")));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(frameNo);
            q = q.Where(r => (r.FrameNo != null && EF.Functions.Like(r.FrameNo, pat, "\\")) || (r.Car != null && r.Car.Vin != null && EF.Functions.Like(r.Car.Vin, pat, "\\")));
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = SerDebitPaymentCore.LikePattern(cusName);
            q = q.Where(r => (r.CusName != null && EF.Functions.Like(r.CusName, pat, "\\")) || (r.Customer != null && EF.Functions.Like(r.Customer.Name, pat, "\\")));
        }
        if (!string.IsNullOrWhiteSpace(userName))
        {
            var pat = SerDebitPaymentCore.LikePattern(userName);
            q = q.Where(r => EF.Functions.Like(r.CreatedBy, pat, "\\") || (r.ServiceAdvisor != null && EF.Functions.Like(r.ServiceAdvisor, pat, "\\")));
        }

        q = SerWave15RoQueryHelper.ApplyStatusFlags(q, flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung);

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).ThenByDescending(r => r.Id)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var items = rows.Select(r => (object)new
        {
            CarID = r.CarId,
            RORONo = r.Code,
            RONo = r.Code,
            ROID = r.Id,
            r.DealerCode,
            PlateNo = !string.IsNullOrWhiteSpace(r.PlateNo) ? r.PlateNo : r.Car?.Plate,
            FrameNo = !string.IsNullOrWhiteSpace(r.FrameNo) ? r.FrameNo : r.Car?.Vin,
            CusName = !string.IsNullOrWhiteSpace(r.CusName) ? r.CusName : r.Customer?.Name,
            ColorCode = !string.IsNullOrWhiteSpace(r.ColorCode) ? r.ColorCode : r.Car?.Color,
            TrademarkNameModel = SerWave15RoQueryHelper.BuildTrademarkModel(r),
            Creator = r.CreatedBy,
            CreatorName = !string.IsNullOrWhiteSpace(r.ServiceAdvisor) ? r.ServiceAdvisor : r.CreatedBy,
            CheckInDate = r.IntakeAt ?? r.CreatedAt,
            PlanedDeliveryDate = r.ExpectedDelivery,
            ActualDeliveryDate = r.FinishedAt,
            r.PaidCreatedDate,
            StatusName = SerRoStageCode.StatusNameVi(r.Status),
            Status = SerRoStageCode.ToCode(r.Status),
            CusRequest = r.CustomerRequest,
            IsWh = isWh,
            IsV2 = isV2
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }
}

// =========================================================================
// 9. SearchRONPPController -> ISearchRONPPService
// =========================================================================
public interface ISearchRONPPService
{
    Task<SerPagedData<object>> SearchHQAsync(
        string? dealerCode, DateTime? checkInDateFrom, DateTime? checkInDateTo,
        DateTime? actualDeliveryDateFrom, DateTime? actualDeliveryDateTo,
        string? plateNo, string? frameNo,
        string? flagChoSua, string? flagDangSua, string? flagRepaired, string? flagCheckEnd,
        string? flagPaid, string? flagFinished, string? flagReject, string? flagKhongDung,
        bool isWh, int pageIndex, int pageSize);

    Task<byte[]> ExportHQAsync(
        string? dealerCode, DateTime? checkInDateFrom, DateTime? checkInDateTo,
        DateTime? actualDeliveryDateFrom, DateTime? actualDeliveryDateTo,
        string? plateNo, string? frameNo,
        string? flagChoSua, string? flagDangSua, string? flagRepaired, string? flagCheckEnd,
        string? flagPaid, string? flagFinished, string? flagReject, string? flagKhongDung,
        bool isWh);
}

/// <summary>
/// Port 1:1 SearchRONPPController.cs (SearchHQ, SearchWHHQ, ExportHQ, ExportWHHQ) — Tra cứu &amp; xuất Excel RO toàn mạng lưới (HQ).
/// </summary>
public class SearchRONPPService(AppDbContext db) : ISearchRONPPService
{
    private IQueryable<RepairOrder> BuildQuery(
        string? dealerCode, DateTime? checkInDateFrom, DateTime? checkInDateTo,
        DateTime? actualDeliveryDateFrom, DateTime? actualDeliveryDateTo,
        string? plateNo, string? frameNo,
        string? flagChoSua, string? flagDangSua, string? flagRepaired, string? flagCheckEnd,
        string? flagPaid, string? flagFinished, string? flagReject, string? flagKhongDung)
    {
        var q = db.ROs.AsNoTracking().Include(r => r.Car).Include(r => r.Customer).AsQueryable();

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(r => r.DealerCode == dc);
        }
        if (checkInDateFrom.HasValue)
        {
            var df = checkInDateFrom.Value.Date;
            q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) >= df);
        }
        if (checkInDateTo.HasValue)
        {
            var dt = checkInDateTo.Value.Date.AddDays(1).AddTicks(-1);
            q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) <= dt);
        }
        if (actualDeliveryDateFrom.HasValue)
        {
            var df = actualDeliveryDateFrom.Value.Date;
            q = q.Where(r => r.FinishedAt >= df);
        }
        if (actualDeliveryDateTo.HasValue)
        {
            var dt = actualDeliveryDateTo.Value.Date.AddDays(1).AddTicks(-1);
            q = q.Where(r => r.FinishedAt <= dt);
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(r => (r.PlateNo != null && EF.Functions.Like(r.PlateNo, pat, "\\")) || (r.Car != null && EF.Functions.Like(r.Car.Plate, pat, "\\")));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(frameNo);
            q = q.Where(r => (r.FrameNo != null && EF.Functions.Like(r.FrameNo, pat, "\\")) || (r.Car != null && r.Car.Vin != null && EF.Functions.Like(r.Car.Vin, pat, "\\")));
        }

        return SerWave15RoQueryHelper.ApplyStatusFlags(q, flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung);
    }

    public async Task<SerPagedData<object>> SearchHQAsync(
        string? dealerCode, DateTime? checkInDateFrom, DateTime? checkInDateTo,
        DateTime? actualDeliveryDateFrom, DateTime? actualDeliveryDateTo,
        string? plateNo, string? frameNo,
        string? flagChoSua, string? flagDangSua, string? flagRepaired, string? flagCheckEnd,
        string? flagPaid, string? flagFinished, string? flagReject, string? flagKhongDung,
        bool isWh, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(dealerCode, checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo,
            plateNo, frameNo, flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung);

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).ThenByDescending(r => r.Id)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var items = rows.Select(r => (object)new
        {
            CarID = r.CarId,
            RORONo = r.Code,
            RONo = r.Code,
            ROID = r.Id,
            r.DealerCode,
            PlateNo = !string.IsNullOrWhiteSpace(r.PlateNo) ? r.PlateNo : r.Car?.Plate,
            FrameNo = !string.IsNullOrWhiteSpace(r.FrameNo) ? r.FrameNo : r.Car?.Vin,
            CusName = !string.IsNullOrWhiteSpace(r.CusName) ? r.CusName : r.Customer?.Name,
            ColorCode = !string.IsNullOrWhiteSpace(r.ColorCode) ? r.ColorCode : r.Car?.Color,
            TrademarkNameModel = SerWave15RoQueryHelper.BuildTrademarkModel(r),
            Creator = r.CreatedBy,
            CheckInDate = r.IntakeAt ?? r.CreatedAt,
            PlanedDeliveryDate = r.ExpectedDelivery,
            ActualDeliveryDate = r.FinishedAt,
            r.PaidCreatedDate,
            StatusName = SerRoStageCode.StatusNameVi(r.Status),
            Status = SerRoStageCode.ToCode(r.Status),
            CusRequest = r.CustomerRequest,
            IsWh = isWh
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<byte[]> ExportHQAsync(
        string? dealerCode, DateTime? checkInDateFrom, DateTime? checkInDateTo,
        DateTime? actualDeliveryDateFrom, DateTime? actualDeliveryDateTo,
        string? plateNo, string? frameNo,
        string? flagChoSua, string? flagDangSua, string? flagRepaired, string? flagCheckEnd,
        string? flagPaid, string? flagFinished, string? flagReject, string? flagKhongDung,
        bool isWh)
    {
        var rows = await BuildQuery(dealerCode, checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo,
            plateNo, frameNo, flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung)
            .OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).ThenByDescending(r => r.Id).AsNoTracking().ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("ROID,RONo,DealerCode,PlateNo,FrameNo,CusName,TrademarkNameModel,Creator,CheckInDate,PlanedDeliveryDate,ActualDeliveryDate,Status,StatusName,CusRequest");
        foreach (var r in rows)
        {
            static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
            var plate = !string.IsNullOrWhiteSpace(r.PlateNo) ? r.PlateNo : r.Car?.Plate;
            var frame = !string.IsNullOrWhiteSpace(r.FrameNo) ? r.FrameNo : r.Car?.Vin;
            var cus = !string.IsNullOrWhiteSpace(r.CusName) ? r.CusName : r.Customer?.Name;
            sb.AppendLine(string.Join(",",
                r.Id, Csv(r.Code), Csv(r.DealerCode), Csv(plate), Csv(frame), Csv(cus),
                Csv(SerWave15RoQueryHelper.BuildTrademarkModel(r)), Csv(r.CreatedBy),
                Csv((r.IntakeAt ?? r.CreatedAt).ToString("yyyy-MM-dd HH:mm:ss")),
                Csv(r.ExpectedDelivery?.ToString("yyyy-MM-dd HH:mm:ss")),
                Csv(r.FinishedAt?.ToString("yyyy-MM-dd HH:mm:ss")),
                Csv(SerRoStageCode.ToCode(r.Status)), Csv(SerRoStageCode.StatusNameVi(r.Status)), Csv(r.CustomerRequest)));
        }
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }
}

// =========================================================================
// 10. ServiceStatusController -> IServiceStatusService
// =========================================================================
public interface IServiceStatusService
{
    Task<SerPagedData<object>> SearchDLAsync(
        string? dealerCode,
        string? flagChoSua, string? flagDangSua, string? flagRepaired, string? flagCheckEnd,
        string? flagPaid, string? flagFinished, string? flagReject, string? flagKhongDung,
        bool isWh, int pageIndex, int pageSize);
}

/// <summary>
/// Port 1:1 ServiceStatusController.cs (SearchDL, SearchWHDL) — Theo dõi trạng thái xe sửa chữa tại xưởng (ServiceStatus).
/// </summary>
public class ServiceStatusService(AppDbContext db) : IServiceStatusService
{
    public async Task<SerPagedData<object>> SearchDLAsync(
        string? dealerCode,
        string? flagChoSua, string? flagDangSua, string? flagRepaired, string? flagCheckEnd,
        string? flagPaid, string? flagFinished, string? flagReject, string? flagKhongDung,
        bool isWh, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.ROs.AsNoTracking().Include(r => r.Car).Include(r => r.Customer).AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(r => r.DealerCode == dc);
        }

        q = SerWave15RoQueryHelper.ApplyStatusFlags(q, flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung);

        var total = await q.CountAsync();
        var rows = await q.OrderBy(r => r.IntakeAt ?? r.CreatedAt).ThenBy(r => r.Id)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var items = rows.Select(r => (object)new
        {
            RORONo = r.Code,
            RONo = r.Code,
            ROID = r.Id,
            r.DealerCode,
            PlateNo = !string.IsNullOrWhiteSpace(r.PlateNo) ? r.PlateNo : r.Car?.Plate,
            CusName = !string.IsNullOrWhiteSpace(r.CusName) ? r.CusName : r.Customer?.Name,
            ColorCode = !string.IsNullOrWhiteSpace(r.ColorCode) ? r.ColorCode : r.Car?.Color,
            TrademarkNameModel = SerWave15RoQueryHelper.BuildTrademarkModel(r),
            Creator = r.CreatedBy,
            CreatorName = !string.IsNullOrWhiteSpace(r.ServiceAdvisor) ? r.ServiceAdvisor : r.CreatedBy,
            CheckInDate = r.IntakeAt ?? r.CreatedAt,
            PlanedDeliveryDate = r.ExpectedDelivery,
            r.PaidCreatedDate,
            r.CheckEndDate,
            Status = SerRoStageCode.ToCode(r.Status),
            StatusName = SerRoStageCode.StatusNameVi(r.Status),
            CusRequest = r.CustomerRequest,
            IsWh = isWh
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }
}

// =========================================================================
// 11. StatusServiceAdminController -> IStatusServiceAdminService
// =========================================================================
public interface IStatusServiceAdminService
{
    Task<SerPagedData<object>> SearchDLAsync(string? dealerCode, int pageIndex, int pageSize);
}

/// <summary>
/// Port 1:1 StatusServiceAdminController.cs (SearchDL) — Bảng hiển thị trạng thái dịch vụ Realtime cho KH (Đang sửa chữa / Chờ giao xe / Tạm dừng).
/// </summary>
public class StatusServiceAdminService(AppDbContext db) : IStatusServiceAdminService
{
    public async Task<SerPagedData<object>> SearchDLAsync(string? dealerCode, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var activeStages = new[] { ROStatus.InGarage, ROStatus.Repaired, ROStatus.CheckEnd, ROStatus.Paid };
        var q = db.ROs.AsNoTracking().Include(r => r.Car)
            .Where(r => activeStages.Contains(r.Status));

        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(r => r.DealerCode == dc);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(r => r.ExpectedDelivery ?? r.CreatedAt).ThenBy(r => r.Id)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var items = rows.Select(r =>
        {
            var statusNew = r.FlagPause == "1" ? "Tạm dừng" : r.Status == ROStatus.InGarage ? "Đang sửa chữa" : "Chờ giao xe";
            return (object)new
            {
                ROID = r.Id,
                RONo = r.Code,
                r.DealerCode,
                TrademarkNameModel = SerWave15RoQueryHelper.BuildTrademarkModel(r),
                PlateNo = !string.IsNullOrWhiteSpace(r.PlateNo) ? r.PlateNo : r.Car?.Plate,
                StatusNew = statusNew,
                PlanedDeliveryDate = r.ExpectedDelivery,
                r.FlagPause
            };
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }
}

// =========================================================================
// 12. SerCustomerCarController -> ISerCustomerCarCanonicalService
// =========================================================================
public class SerCustomerCarSaveDto
{
    public string? DealerCode { get; set; }
    public int? CusID { get; set; }
    public string? CusName { get; set; }
    public string? Sex { get; set; }
    public string? Address { get; set; }
    public string? Tel { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? TaxCode { get; set; }
    public string? IDCardNo { get; set; }
    public string? ContName { get; set; }
    public string? ContTel { get; set; }
    public string? ContMobile { get; set; }
    public string? ContAddress { get; set; }
    public string? ContEmail { get; set; }
    public string? CusTypeID { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public DateTime? DOB { get; set; }
    // Car fields
    public int? CarID { get; set; }
    public string? PlateNo { get; set; }
    public string? FrameNo { get; set; }
    public string? EngineNo { get; set; }
    public string? ModelID { get; set; }
    public string? ModelCode { get; set; }
    public string? ModelName { get; set; }
    public string? TradeMarkCode { get; set; }
    public string? TradeMarkName { get; set; }
    public string? ColorCode { get; set; }
    public int? ProductYear { get; set; }
    public int? CurrentKm { get; set; }
    public string? BatteryNo { get; set; }
    public string? SerialNo { get; set; }
    public string? FlagPlateNo { get; set; }
    public string? PlateColorCode { get; set; }
    public DateTime? DateBuyCar { get; set; }
    public DateTime? WarrantyRegistrationDate { get; set; }
    public DateTime? WarrantyExpiresDate { get; set; }
    public DateTime? CusConfirmedWarrantyDate { get; set; }
    public int? WarrantyKM { get; set; }
    public string? InsNo { get; set; }
    public string? InsName { get; set; }
    public string? InsAddress { get; set; }
    public string? InsPhone { get; set; }
    public string? InsTaxCode { get; set; }
    public DateTime? InsStartDate { get; set; }
    public DateTime? InsFinishedDate { get; set; }
    public string? InsContractNo { get; set; }
}

public interface ISerCustomerCarCanonicalService
{
    Task<SerPagedData<object>> SearchDLAsync(string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? phone, bool includeInactive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByCusIdDLAsync(int? cusId, string? dealerCode);
    Task<SerApiResult<object>> SearchPublicAsync(string? plateNo, string? frameNo, bool allStatus, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetRepairHistoryDLAsync(string? plateNo, string? frameNo, string? dealerCode, bool isWh, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetDLAsync(int? cusId, string? dealerCode);
    Task<SerApiResult<object>> CheckTruyVanDLAsync(string? plateNo, string? frameNo, string? dealerCode);
    Task<SerPagedData<object>> SearchForCampDLAsync(string? dealerCode, string? cusName, string? cusAddress, string? plateNo, string? tradeMarkCode, string? modelId, int pageIndex, int pageSize);
    Task<SerApiResult<byte[]>> ExportRepairHistoryDLAsync(string? plateNo, string? frameNo, string? dealerCode);
    Task<SerApiResult<object>> SaveDLAsync(SerCustomerCarSaveDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> DeleteDLAsync(int? cusId, string? scopedDealer);
}

/// <summary>
/// Port 1:1 SerCustomerCarController.cs (13 actions) — Quản lý Khách hàng &amp; Xe, tra cứu công khai, lịch sử sửa chữa, truy vấn hội viên &amp; chiến dịch.
/// </summary>
public class SerCustomerCarCanonicalService(AppDbContext db) : ISerCustomerCarCanonicalService
{
    private static readonly Regex FrameNoRegex = new(@"^[A-Za-z0-9]{17}$", RegexOptions.Compiled);
    private static readonly Regex CarPlateRegex = new(@"^(?:[0-9]{1}[0-9]{0,1}[A-Z]{1,2}[-]{1}[0-9]{4,5}|[A-Z]{2}[-]{1}[0-9]{4,5})$", RegexOptions.Compiled);

    private static object ProjectCustomerCar(Car car) => new
    {
        CusID = car.CustomerId,
        CarID = car.Id,
        DealerCode = !string.IsNullOrWhiteSpace(car.DealerCode) ? car.DealerCode : car.Customer.DealerCode,
        CusName = car.Customer.Name,
        car.Customer.Sex,
        car.Customer.Address,
        car.Customer.Tel,
        Mobile = !string.IsNullOrWhiteSpace(car.Customer.Mobile) ? car.Customer.Mobile : car.Customer.Phone,
        car.Customer.Email,
        car.Customer.TaxCode,
        car.Customer.IDCardNo,
        car.Customer.DOB,
        car.Customer.ContName,
        car.Customer.ContTel,
        car.Customer.ContMobile,
        car.Customer.ContAddress,
        car.Customer.ContEmail,
        car.Customer.CusTypeID,
        car.Customer.ProvinceCode,
        car.Customer.DistrictCode,
        PlateNo = car.Plate,
        FrameNo = car.Vin,
        car.EngineNo,
        car.ModelID,
        car.ModelCode,
        ModelName = car.Model,
        car.TradeMarkCode,
        car.TradeMarkName,
        ColorCode = car.Color,
        ProductYear = car.Year,
        car.CurrentKm,
        car.BatteryNo,
        car.SerialNo,
        car.FlagPlateNo,
        car.PlateColorCode,
        car.DateBuyCar,
        car.WarrantyRegistrationDate,
        car.WarrantyExpiresDate,
        car.CusConfirmedWarrantyDate,
        car.WarrantyKM,
        car.InsNo,
        car.InsName,
        car.InsAddress,
        car.InsPhone,
        car.InsTaxCode,
        car.InsStartDate,
        car.InsFinishedDate,
        car.InsContractNo,
        car.IsActive
    };

    public async Task<SerPagedData<object>> SearchDLAsync(
        string? dealerCode, string? cusName, string? plateNo, string? frameNo, string? phone,
        bool includeInactive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.Cars.AsNoTracking().Include(c => c.Customer).AsQueryable();
        if (!includeInactive) q = q.Where(c => c.IsActive == "1" && c.Customer.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(c => c.DealerCode == dc || c.Customer.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = SerDebitPaymentCore.LikePattern(cusName);
            q = q.Where(c => EF.Functions.Like(c.Customer.Name, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(c => EF.Functions.Like(c.Plate, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(frameNo);
            q = q.Where(c => c.Vin != null && EF.Functions.Like(c.Vin, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(phone))
        {
            var pat = SerDebitPaymentCore.LikePattern(phone);
            q = q.Where(c => (c.Customer.Mobile != null && EF.Functions.Like(c.Customer.Mobile, pat, "\\"))
                          || (c.Customer.Tel != null && EF.Functions.Like(c.Customer.Tel, pat, "\\"))
                          || (c.Customer.Phone != null && EF.Functions.Like(c.Customer.Phone, pat, "\\")));
        }

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(c => c.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items.Select(ProjectCustomerCar).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByCusIdDLAsync(int? cusId, string? dealerCode)
    {
        if (!cusId.HasValue || cusId.Value <= 0)
            return new(false, 400, "ErrCarSv.SerCustomerCar_GetByCusIDDL_CusIDEmpty", "CusID không được bỏ trống.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        var cusQ = db.Customers.AsNoTracking().Include(c => c.Cars).Where(c => c.Id == cusId.Value);
        if (!string.IsNullOrWhiteSpace(dc)) cusQ = cusQ.Where(c => c.DealerCode == dc);
        var cus = await cusQ.FirstOrDefaultAsync();
        if (cus == null)
            return new(false, 404, "ErrCarSv.Ser_Customer_CheckDB_CusIDNotFound", $"Không tìm thấy khách hàng CusID={cusId.Value}.", null);

        return new(true, 200, "0", null, new { Lst_Ser_CustomerCar = cus.Cars.Select(ProjectCustomerCar).ToList() });
    }

    public async Task<SerApiResult<object>> SearchPublicAsync(string? plateNo, string? frameNo, bool allStatus, int pageIndex, int pageSize)
    {
        if (string.IsNullOrWhiteSpace(plateNo) && string.IsNullOrWhiteSpace(frameNo))
        {
            var err = allStatus
                ? "ErrCarSv.SerCustomerCarSearchPublicAllDL_PlateNoAndFrameNoInvalid"
                : "ErrCarSv.SerCustomerCarSearchPublicDL_PlateNoAndFrameNoInvalid";
            return new(false, 400, err, "Vui lòng nhập Biển số hoặc Số khung.", null);
        }

        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.Cars.AsNoTracking().Include(c => c.Customer).AsQueryable();
        if (!allStatus) q = q.Where(c => c.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(c => EF.Functions.Like(c.Plate, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(frameNo);
            q = q.Where(c => c.Vin != null && EF.Functions.Like(c.Vin, pat, "\\"));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(c => c.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new(true, 200, "0", null, new SerPagedData<object>(rows.Select(ProjectCustomerCar).ToList(), pageIndex, pageSize, total, pageCount));
    }

    public async Task<SerApiResult<object>> GetRepairHistoryDLAsync(string? plateNo, string? frameNo, string? dealerCode, bool isWh, int pageIndex, int pageSize)
    {
        if (string.IsNullOrWhiteSpace(plateNo) && string.IsNullOrWhiteSpace(frameNo))
        {
            var err = isWh
                ? "ErridNCarService.SerCustomerCar_GetRepairHistoryWHDL_FrameNoOrPlateNoNotEmpty"
                : "ErridNCarService.SerCustomerCar_GetRepairHistoryDL_FrameNoOrPlateNoNotEmpty";
            return new(false, 400, err, "Biển số hoặc Số khung không được bỏ trống.", null);
        }

        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.ROs.AsNoTracking().Include(r => r.Car).Include(r => r.Lines)
            .Where(r => r.Status == ROStatus.Repaired || r.Status == ROStatus.Paid || r.Status == ROStatus.Finished);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(r => r.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(r => (r.PlateNo != null && EF.Functions.Like(r.PlateNo, pat, "\\"))
                          || (r.Car != null && EF.Functions.Like(r.Car.Plate, pat, "\\")));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(frameNo);
            q = q.Where(r => (r.FrameNo != null && EF.Functions.Like(r.FrameNo, pat, "\\"))
                          || (r.Car != null && r.Car.Vin != null && EF.Functions.Like(r.Car.Vin, pat, "\\")));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var items = rows.Select(r => (object)new
        {
            ROID = r.Id,
            RONo = r.Code,
            r.DealerCode,
            r.CusName,
            PlateNo = !string.IsNullOrWhiteSpace(r.PlateNo) ? r.PlateNo : r.Car?.Plate,
            FrameNo = !string.IsNullOrWhiteSpace(r.FrameNo) ? r.FrameNo : r.Car?.Vin,
            CheckInDate = r.IntakeAt ?? r.CreatedAt,
            ActualDeliveryDate = r.FinishedAt,
            Km = r.Odometer,
            Status = SerRoStageCode.ToCode(r.Status),
            StatusName = SerRoStageCode.StatusNameVi(r.Status),
            CusRequest = r.CustomerRequest,
            ServiceItems = r.Lines.Where(l => l.Type == LineType.Labor).Select(l => new { l.Id, l.ItemCode, Description = l.Name, l.Quantity, l.UnitPrice, l.VAT }).ToList(),
            PartItems = r.Lines.Where(l => l.Type == LineType.Part).Select(l => new { l.Id, l.ItemCode, Description = l.Name, l.Quantity, l.UnitPrice, l.VAT }).ToList()
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new(true, 200, "0", null, new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount));
    }

    public async Task<SerApiResult<object>> GetDLAsync(int? cusId, string? dealerCode)
    {
        if (!cusId.HasValue || cusId.Value <= 0)
            return new(false, 400, "ErridNCarService.SerCustomerCarGetDL_CusIDInvalid", "CusID không hợp lệ.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
        var q = db.Customers.AsNoTracking().Include(c => c.Cars).Where(c => c.Id == cusId.Value);
        if (!string.IsNullOrWhiteSpace(dc)) q = q.Where(c => c.DealerCode == dc);
        var cus = await q.FirstOrDefaultAsync();
        if (cus == null)
            return new(false, 404, "ErrCarSv.Ser_Customer_CheckDB_CusIDNotFound", $"Không tìm thấy khách hàng CusID={cusId.Value}.", null);

        return new(true, 200, "0", null, new
        {
            Ser_Customer = new
            {
                CusID = cus.Id,
                cus.Code,
                CusName = cus.Name,
                cus.DealerCode,
                cus.Sex,
                cus.Address,
                cus.Tel,
                cus.Mobile,
                cus.Email,
                cus.TaxCode,
                cus.IDCardNo,
                cus.CusTypeID,
                cus.ProvinceCode,
                cus.DistrictCode,
                cus.IsActive
            },
            Lst_Ser_Car = cus.Cars.Select(ProjectCustomerCar).ToList()
        });
    }

    public async Task<SerApiResult<object>> CheckTruyVanDLAsync(string? plateNo, string? frameNo, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(plateNo) && string.IsNullOrWhiteSpace(frameNo))
            return new(false, 400, "ErrCarSv.SerCustomerCarCheckTruyVanDL_InputEmpty", "Vui lòng nhập Biển số hoặc Số khung để truy vấn.", null);

        var q = db.Cars.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(c => c.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(c => EF.Functions.Like(c.Plate, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(frameNo);
            q = q.Where(c => c.Vin != null && EF.Functions.Like(c.Vin, pat, "\\"));
        }

        var car = await q.FirstOrDefaultAsync();
        var flag = car != null && !string.IsNullOrWhiteSpace(car.MemberCarID) ? "1" : "0";
        return new(true, 200, "0", null, new
        {
            FlagTruyVan = flag,
            CardNo = car?.MemberCarID ?? "",
            MemberNo = car?.MemberCarID ?? "",
            VIN = car?.Vin ?? ""
        });
    }

    public async Task<SerPagedData<object>> SearchForCampDLAsync(
        string? dealerCode, string? cusName, string? cusAddress, string? plateNo,
        string? tradeMarkCode, string? modelId, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.Cars.AsNoTracking().Include(c => c.Customer).Where(c => c.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(c => c.DealerCode == dc || c.Customer.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = SerDebitPaymentCore.LikePattern(cusName);
            q = q.Where(c => EF.Functions.Like(c.Customer.Name, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(cusAddress))
        {
            var pat = SerDebitPaymentCore.LikePattern(cusAddress);
            q = q.Where(c => c.Customer.Address != null && EF.Functions.Like(c.Customer.Address, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(c => EF.Functions.Like(c.Plate, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(tradeMarkCode))
        {
            var tm = tradeMarkCode.Trim();
            q = q.Where(c => c.TradeMarkCode == tm);
        }
        if (!string.IsNullOrWhiteSpace(modelId))
        {
            var mid = modelId.Trim();
            q = q.Where(c => c.ModelID == mid || c.ModelCode == mid);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(c => c.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(ProjectCustomerCar).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<byte[]>> ExportRepairHistoryDLAsync(string? plateNo, string? frameNo, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(plateNo) && string.IsNullOrWhiteSpace(frameNo))
            return new(false, 400, "ErridNCarService.SerCustomerCar_ExportRepairHistoryDL_FrameNoOrPlateNoNotEmpty", "Biển số hoặc Số khung không được bỏ trống.", null);

        var q = db.ROs.AsNoTracking().Include(r => r.Car).AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = SerDebitPaymentCore.NormalizeDealer(dealerCode);
            q = q.Where(r => r.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var p = plateNo.Trim();
            q = q.Where(r => r.PlateNo == p || (r.Car != null && r.Car.Plate == p));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var f = frameNo.Trim();
            q = q.Where(r => r.FrameNo == f || (r.Car != null && r.Car.Vin == f));
        }

        var rows = await q.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("ROID,RONo,DealerCode,CusName,PlateNo,FrameNo,CheckInDate,ActualDeliveryDate,Km,StatusName,CusRequest");
        foreach (var r in rows)
        {
            static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
            sb.AppendLine(string.Join(",",
                r.Id, Csv(r.Code), Csv(r.DealerCode), Csv(r.CusName),
                Csv(!string.IsNullOrWhiteSpace(r.PlateNo) ? r.PlateNo : r.Car?.Plate),
                Csv(!string.IsNullOrWhiteSpace(r.FrameNo) ? r.FrameNo : r.Car?.Vin),
                Csv((r.IntakeAt ?? r.CreatedAt).ToString("yyyy-MM-dd HH:mm:ss")),
                Csv(r.FinishedAt?.ToString("yyyy-MM-dd HH:mm:ss")),
                r.Odometer, Csv(SerRoStageCode.StatusNameVi(r.Status)), Csv(r.CustomerRequest)));
        }
        return new(true, 200, "0", null, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray());
    }

    public async Task<SerApiResult<object>> SaveDLAsync(SerCustomerCarSaveDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null || string.IsNullOrWhiteSpace(rq.CusName))
            return new(false, 400, "ErrCarSv.SerCustomerCarSaveDL_InvalidInput", "Thông tin khách hàng không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.FrameNo))
            return new(false, 400, "ErrCarSv.SerCustomerCar_SaveDL_FrameNoNotEmpty", "Số khung không được bỏ trống.", null);
        var frameTrim = rq.FrameNo.Trim();
        if (frameTrim.Length != 17)
            return new(false, 400, "ErrCarSv.SerCustomerCar_SaveDL_InvalidFrameNoLength", "Số khung phải đủ 17 ký tự.", null);
        if (!FrameNoRegex.IsMatch(frameTrim))
            return new(false, 400, "ErrCarSv.SerCustomerCar_SaveDL_InvalidFrameNo", "Số khung không hợp lệ.", null);
        if ((rq.FlagPlateNo ?? "1") == "1")
        {
            if (string.IsNullOrWhiteSpace(rq.PlateNo) || !CarPlateRegex.IsMatch(OrgUnique.PlateKey(rq.PlateNo)))
                return new(false, 400, "ErridNCarService.SerCustomerCarSaveDL_InvalidPlateNo", "Biển số xe không hợp lệ.", null);
        }
        if (rq.WarrantyRegistrationDate.HasValue && rq.DateBuyCar.HasValue && rq.WarrantyRegistrationDate.Value.Date < rq.DateBuyCar.Value.Date)
            return new(false, 400, "ErrCarSv.SerCustomerCar_SaveDL_InvalidWarrantyRegistrationDateOrDateBuyCar", "Ngày đăng ký bảo hành phải >= ngày mua xe.", null);
        if (rq.WarrantyRegistrationDate.HasValue && rq.WarrantyExpiresDate.HasValue && rq.WarrantyRegistrationDate.Value.Date > rq.WarrantyExpiresDate.Value.Date)
            return new(false, 400, "ErrCarSv.SerCustomerCar_SaveDL_InvalidWarrantyRegistrationDateOrWarrantyExpiresDate", "Ngày đăng ký bảo hành phải <= ngày hết hạn bảo hành.", null);
        if (rq.WarrantyRegistrationDate.HasValue && rq.CusConfirmedWarrantyDate.HasValue && rq.WarrantyRegistrationDate.Value.Date > rq.CusConfirmedWarrantyDate.Value.Date)
            return new(false, 400, "ErrCarSv.SerCustomerCar_SaveDL_InvalidWarrantyRegistrationDateOrCusConfirmedWarrantyDate", "Ngày đăng ký bảo hành phải <= ngày KH xác nhận bảo hành.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer ?? rq.DealerCode);
        if (string.IsNullOrWhiteSpace(dc)) dc = "VNN054";

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            Customer? cus = null;
            if (rq.CusID.HasValue && rq.CusID.Value > 0)
            {
                cus = await db.Customers.FirstOrDefaultAsync(c => c.Id == rq.CusID.Value && c.DealerCode == dc);
                if (cus == null)
                    return new(false, 404, "ErrCarSv.Ser_Customer_CheckDB_CusIDNotFound", $"Không tìm thấy khách hàng CusID={rq.CusID.Value} thuộc đại lý {dc}.", null);
            }

            if (cus == null)
            {
                cus = new Customer
                {
                    Code = $"CUS-{dc}-{DateTime.Now:yyyyMMddHHmmssfff}",
                    DealerCode = dc,
                    Name = rq.CusName.Trim(),
                    Sex = rq.Sex,
                    Address = rq.Address,
                    Tel = rq.Tel,
                    Mobile = rq.Mobile,
                    Phone = !string.IsNullOrWhiteSpace(rq.Mobile) ? rq.Mobile : rq.Tel,
                    Email = rq.Email,
                    TaxCode = rq.TaxCode,
                    IDCardNo = rq.IDCardNo,
                    ContName = rq.ContName,
                    ContTel = rq.ContTel,
                    ContMobile = rq.ContMobile,
                    ContAddress = rq.ContAddress,
                    ContEmail = rq.ContEmail,
                    CusTypeID = rq.CusTypeID,
                    ProvinceCode = rq.ProvinceCode,
                    DistrictCode = rq.DistrictCode,
                    DOB = rq.DOB,
                    IsActive = "1",
                    CreatedBy = actor,
                    CreatedDate = DateTime.Now,
                    LogLUBy = actor,
                    LogLUDateTime = DateTime.Now
                };
                db.Customers.Add(cus);
                await db.SaveChangesAsync();
            }
            else
            {
                cus.Name = rq.CusName.Trim();
                if (rq.Sex != null) cus.Sex = rq.Sex;
                if (rq.Address != null) cus.Address = rq.Address;
                if (rq.Tel != null) cus.Tel = rq.Tel;
                if (rq.Mobile != null) { cus.Mobile = rq.Mobile; cus.Phone = rq.Mobile; }
                if (rq.Email != null) cus.Email = rq.Email;
                if (rq.TaxCode != null) cus.TaxCode = rq.TaxCode;
                if (rq.IDCardNo != null) cus.IDCardNo = rq.IDCardNo;
                if (rq.ContName != null) cus.ContName = rq.ContName;
                if (rq.ContTel != null) cus.ContTel = rq.ContTel;
                if (rq.ContMobile != null) cus.ContMobile = rq.ContMobile;
                if (rq.ContAddress != null) cus.ContAddress = rq.ContAddress;
                if (rq.ContEmail != null) cus.ContEmail = rq.ContEmail;
                if (rq.CusTypeID != null) cus.CusTypeID = rq.CusTypeID;
                if (rq.ProvinceCode != null) cus.ProvinceCode = rq.ProvinceCode;
                if (rq.DistrictCode != null) cus.DistrictCode = rq.DistrictCode;
                if (rq.DOB.HasValue) cus.DOB = rq.DOB;
                cus.LogLUBy = actor;
                cus.LogLUDateTime = DateTime.Now;
            }

            Car? car = null;
            if (rq.CarID.HasValue && rq.CarID.Value > 0)
            {
                car = await db.Cars.FirstOrDefaultAsync(c => c.Id == rq.CarID.Value && c.DealerCode == dc);
                if (car != null && car.CustomerId != cus.Id)
                    return new(false, 400, "ErrCarSv.SerCustomerCarSaveDL_CarNotOfCustomer", "Xe đang chọn thuộc khách hàng khác, không sửa được ở đây.", null);
                if (car == null)
                    return new(false, 404, "ErrCarSv.SerCustomerCarSaveDL_TblSer_CarInvalid", $"Không tìm thấy xe CarID={rq.CarID.Value} thuộc đại lý {dc}.", null);
            }

            var plate = (rq.FlagPlateNo ?? "1") == "0"
                ? $"{dc}{frameTrim}"
                : (rq.PlateNo?.Trim().ToUpperInvariant() ?? frameTrim);
            if (await OrgUnique.PlateTakenAsync(db, plate, car?.Id ?? 0))
                return new(false, 400, "ErrCarSv.SerCustomerCarSaveDL_DuplicatePlateNo", $"Biển số {plate} đã thuộc xe khác.", null);
            if (!string.Equals(car?.Vin, frameTrim, StringComparison.OrdinalIgnoreCase) && await OrgUnique.VinTakenAsync(db, frameTrim, car?.Id ?? 0))
                return new(false, 400, "ErrCarSv.SerCustomerCarSaveDL_DuplicateFrameNo", $"Số khung {frameTrim} đã thuộc xe khác.", null);
            if (car == null)
            {
                car = new Car
                {
                    CustomerId = cus.Id,
                    DealerCode = dc,
                    Plate = plate,
                    Vin = frameTrim,
                    EngineNo = rq.EngineNo,
                    ModelID = rq.ModelID,
                    ModelCode = rq.ModelCode,
                    Model = rq.ModelName ?? rq.ModelCode ?? "",
                    TradeMarkCode = rq.TradeMarkCode ?? "HYUNDAI",
                    TradeMarkName = rq.TradeMarkName ?? "Hyundai",
                    Color = rq.ColorCode,
                    Year = rq.ProductYear ?? DateTime.Now.Year,
                    CurrentKm = rq.CurrentKm ?? 0,
                    BatteryNo = rq.BatteryNo,
                    SerialNo = rq.SerialNo,
                    FlagPlateNo = rq.FlagPlateNo ?? "1",
                    PlateColorCode = rq.PlateColorCode,
                    DateBuyCar = rq.DateBuyCar,
                    WarrantyRegistrationDate = rq.WarrantyRegistrationDate,
                    WarrantyExpiresDate = rq.WarrantyExpiresDate,
                    CusConfirmedWarrantyDate = rq.CusConfirmedWarrantyDate,
                    WarrantyKM = rq.WarrantyKM,
                    InsNo = rq.InsNo,
                    InsName = rq.InsName,
                    InsAddress = rq.InsAddress,
                    InsPhone = rq.InsPhone,
                    InsTaxCode = rq.InsTaxCode,
                    InsStartDate = rq.InsStartDate,
                    InsFinishedDate = rq.InsFinishedDate,
                    InsContractNo = rq.InsContractNo,
                    IsActive = "1",
                    CreatedBy = actor,
                    CreatedDate = DateTime.Now,
                    LogLUBy = actor,
                    LogLUDateTime = DateTime.Now
                };
                db.Cars.Add(car);
            }
            else
            {
                car.Plate = plate;
                car.Vin = frameTrim;
                if (rq.EngineNo != null) car.EngineNo = rq.EngineNo;
                if (rq.ModelID != null) car.ModelID = rq.ModelID;
                if (rq.ModelCode != null) car.ModelCode = rq.ModelCode;
                if (rq.ModelName != null) car.Model = rq.ModelName;
                if (rq.TradeMarkCode != null) car.TradeMarkCode = rq.TradeMarkCode;
                if (rq.TradeMarkName != null) car.TradeMarkName = rq.TradeMarkName;
                if (rq.ColorCode != null) car.Color = rq.ColorCode;
                if (rq.ProductYear.HasValue) car.Year = rq.ProductYear.Value;
                if (rq.CurrentKm.HasValue) car.CurrentKm = rq.CurrentKm.Value;
                if (rq.BatteryNo != null) car.BatteryNo = rq.BatteryNo;
                if (rq.SerialNo != null) car.SerialNo = rq.SerialNo;
                if (rq.FlagPlateNo != null) car.FlagPlateNo = rq.FlagPlateNo;
                if (rq.PlateColorCode != null) car.PlateColorCode = rq.PlateColorCode;
                if (rq.DateBuyCar.HasValue) car.DateBuyCar = rq.DateBuyCar;
                if (rq.WarrantyRegistrationDate.HasValue) car.WarrantyRegistrationDate = rq.WarrantyRegistrationDate;
                if (rq.WarrantyExpiresDate.HasValue) car.WarrantyExpiresDate = rq.WarrantyExpiresDate;
                if (rq.CusConfirmedWarrantyDate.HasValue) car.CusConfirmedWarrantyDate = rq.CusConfirmedWarrantyDate;
                if (rq.WarrantyKM.HasValue) car.WarrantyKM = rq.WarrantyKM;
                if (rq.InsNo != null) car.InsNo = rq.InsNo;
                if (rq.InsName != null) car.InsName = rq.InsName;
                if (rq.InsAddress != null) car.InsAddress = rq.InsAddress;
                if (rq.InsPhone != null) car.InsPhone = rq.InsPhone;
                if (rq.InsTaxCode != null) car.InsTaxCode = rq.InsTaxCode;
                if (rq.InsStartDate.HasValue) car.InsStartDate = rq.InsStartDate;
                if (rq.InsFinishedDate.HasValue) car.InsFinishedDate = rq.InsFinishedDate;
                if (rq.InsContractNo != null) car.InsContractNo = rq.InsContractNo;
                car.LogLUBy = actor;
                car.LogLUDateTime = DateTime.Now;
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return new(true, 200, "0", "Đã lưu thông tin Khách hàng & Xe.", new
            {
                CusID = cus.Id,
                CarID = car.Id,
                DealerCode = dc,
                CusName = cus.Name,
                PlateNo = car.Plate,
                FrameNo = car.Vin
            });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> DeleteDLAsync(int? cusId, string? scopedDealer)
    {
        if (!cusId.HasValue || cusId.Value <= 0)
            return new(false, 400, "ErridNCarService.SerCustomerCarDeleteDL_InvalidCusID", "CusID không hợp lệ.", null);

        var dc = SerDebitPaymentCore.NormalizeDealer(scopedDealer);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var q = db.Customers.Include(c => c.Cars).Where(c => c.Id == cusId.Value);
            if (!string.IsNullOrWhiteSpace(dc)) q = q.Where(c => c.DealerCode == dc);
            var cus = await q.FirstOrDefaultAsync();
            if (cus == null)
                return new(false, 404, "ErrCarSv.Ser_Customer_CheckDB_CusIDNotFound", $"Không tìm thấy khách hàng CusID={cusId.Value}.", null);

            cus.IsActive = "0";
            cus.LogLUDateTime = DateTime.Now;
            foreach (var c in cus.Cars)
            {
                c.IsActive = "0";
                c.LogLUDateTime = DateTime.Now;
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", $"Đã vô hiệu hóa khách hàng CusID={cus.Id}.", new { CusID = cus.Id, cus.DealerCode, cus.IsActive });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }
}
