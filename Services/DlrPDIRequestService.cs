using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public interface IDlrPDIRequestService
{
    Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? dlrPDIReqNo, DateTime? createdDateFrom, DateTime? createdDateTo, string? vin, string? dlrContractNo, string? dlrPDIReqStatus, bool isHq, bool isWh, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByDlrPDIReqNoAsync(string? dlrPDIReqNo, string? dealerCode, bool isHq, bool isWh);
    Task<SerApiResult<object>> GetROForCreateDLAsync(string? dlrPDIReqNo, string? vin, string? dealerCode);
    Task<string> BuildExportCsvAsync(string? dealerCode, string? dlrPDIReqNo, DateTime? createdDateFrom, DateTime? createdDateTo, string? vin, string? dlrContractNo, string? dlrPDIReqStatus, bool isHq, bool isWh);
}

/// <summary>
/// Port 1:1 DlrPDIRequestController.cs (13 actions) &amp; BizCarSv.DMSSales.cs.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\DlrPDIRequestController.cs
/// </summary>
public class DlrPDIRequestService(AppDbContext db) : IDlrPDIRequestService
{
    private IQueryable<DlrPDIRequest> BuildQuery(
        string? dealerCode, string? dlrPDIReqNo, DateTime? createdDateFrom, DateTime? createdDateTo,
        string? vin, string? dlrContractNo, string? dlrPDIReqStatus, bool isHq, bool defaultStatusA = true)
    {
        var q = db.DlrPDIRequests.AsNoTracking().AsQueryable();

        // Scope DL bắt buộc theo DealerCode; HQ cho phép xem tất cả hoặc lọc theo DealerCode truyền vào
        if (!isHq)
        {
            var dc = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        else if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }

        if (!string.IsNullOrWhiteSpace(dlrPDIReqNo))
        {
            var pat = $"%{dlrPDIReqNo.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.DlrPDIReqNo, pat));
        }
        if (createdDateFrom.HasValue) q = q.Where(x => x.CreatedDate >= createdDateFrom.Value.Date);
        if (createdDateTo.HasValue) q = q.Where(x => x.CreatedDate <= createdDateTo.Value.Date.AddDays(1).AddSeconds(-1));

        var status = string.IsNullOrWhiteSpace(dlrPDIReqStatus) ? (defaultStatusA ? "A" : "") : dlrPDIReqStatus.Trim();
        if (!string.IsNullOrEmpty(status))
            q = q.Where(x => x.DlrPDIReqStatus == status);

        if (!string.IsNullOrWhiteSpace(vin))
        {
            var patVin = $"%{vin.Trim()}%";
            q = q.Where(x => x.Details.Any(d => EF.Functions.Like(d.VIN, patVin)));
        }
        if (!string.IsNullOrWhiteSpace(dlrContractNo))
        {
            var patCtr = $"%{dlrContractNo.Trim()}%";
            q = q.Where(x => x.Details.Any(d => EF.Functions.Like(d.DlrContractNo ?? "", patCtr)));
        }

        return q;
    }

    public async Task<SerPagedData<object>> SearchAsync(
        string? dealerCode, string? dlrPDIReqNo, DateTime? createdDateFrom, DateTime? createdDateTo,
        string? vin, string? dlrContractNo, string? dlrPDIReqStatus, bool isHq, bool isWh, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(dealerCode, dlrPDIReqNo, createdDateFrom, createdDateTo, vin, dlrContractNo, dlrPDIReqStatus, isHq);
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var items = rows.Select(x => (object)new
        {
            x.Id,
            x.DealerCode,
            x.DlrPDIReqNo,
            x.CreatedDate,
            x.ApprovedDate,
            x.Remark,
            x.DlrPDIReqStatus,
            x.CreatedBy,
            x.FlagAccessory,
            x.VinTotal,
            x.VinFTotal,
            isWh
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByDlrPDIReqNoAsync(string? dlrPDIReqNo, string? dealerCode, bool isHq, bool isWh)
    {
        if (string.IsNullOrWhiteSpace(dlrPDIReqNo))
            return new(false, 400, "ErrCarSv.DlrPDIRequest_GetROForCreateDL_DlrPDIReqNoEmpty", "Số YC PDI không được trống.", null);

        var reqNo = dlrPDIReqNo.Trim();
        var q = db.DlrPDIRequests.AsNoTracking().Include(x => x.Details).Where(x => x.DlrPDIReqNo == reqNo);
        if (!isHq && !string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }

        var req = await q.FirstOrDefaultAsync();
        if (req == null)
            return new(false, 404, "ErrCarSv.DlrPDIRequestDtl_PDIRequestNotFound", $"Không tìm thấy yêu cầu PDI '{reqNo}'.", null);

        return new(true, 200, "0", "OK", new
        {
            Dlr_PDIRequest = new
            {
                req.Id, req.DealerCode, req.DlrPDIReqNo, req.CreatedDate, req.ApprovedDate,
                req.Remark, req.DlrPDIReqStatus, req.CreatedBy, req.FlagAccessory, req.VinTotal, req.VinFTotal, isWh
            },
            Lst_Dlr_PDIRequestDtl = req.Details.Select(d => new
            {
                d.Id, d.DlrPDIReqNo, d.VIN, d.CVModelCode, d.MCMModelName, d.CVSpecCode, d.MCSSpecDescription,
                d.MCCColorNameVn, d.DCDDlvExpectedDate, d.DlrContractNo, d.DDCFullName,
                d.RONo, d.ROCreatedDate, d.ROStatus, d.DlrPDIReqDtlStatus, d.CVSerialNo, d.CVBatteryNo
            }).ToList()
        });
    }

    public async Task<SerApiResult<object>> GetROForCreateDLAsync(string? dlrPDIReqNo, string? vin, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(dlrPDIReqNo))
            return new(false, 400, "ErrCarSv.DlrPDIRequest_GetROForCreateDL_DlrPDIReqNoEmpty", "Số YC PDI (DlrPDIReqNo) không được trống.", null);
        if (string.IsNullOrWhiteSpace(vin))
            return new(false, 400, "ErrCarSv.DlrPDIRequest_GetROForCreateDL_VINEmpty", "Số VIN không được trống.", null);

        var reqNo = dlrPDIReqNo.Trim();
        var vn = vin.Trim().ToUpperInvariant();
        var dc = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim();

        var req = await db.DlrPDIRequests.Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.DlrPDIReqNo == reqNo && x.DealerCode == dc && x.DlrPDIReqStatus == "A");
        if (req == null)
            return new(false, 404, "ErrCarSv.DlrPDIRequest_GetROForCreateDL_DlrPDIReqNoNotFound", $"Không tìm thấy yêu cầu PDI '{reqNo}' đã duyệt cho đại lý '{dc}'.", null);

        var dtl = req.Details.FirstOrDefault(d => d.VIN == vn);
        if (dtl == null)
            return new(false, 404, "ErrCarSv.DlrPDIRequest_GetROForCreateDL_DlrPDIReqNoAndVINNotFound", $"Không tìm thấy VIN '{vn}' trong YC PDI '{reqNo}'.", null);

        if (dtl.DlrPDIReqDtlStatus != "A")
            return new(false, 400, "ErrCarSv.DlrPDIRequest_GetROForCreateDL_InvalidDlrPDIReqDtlStatus", $"Trạng thái chi tiết PDI '{dtl.DlrPDIReqDtlStatus}' phải là 'A'.", null);

        if (!string.IsNullOrWhiteSpace(dtl.RONo))
            return new(false, 400, "ErrCarSv.DlrPDIRequest_GetROForCreateDL_DlrPDIReqNoAndVINExistRONO", $"VIN '{vn}' đã có báo giá/RO '{dtl.RONo}'.", null);

        // Đồng bộ Ser_Customer & Ser_Car từ PDI (SerCustomerCarSync_FromPDIDL)
        var car = await db.Cars.Include(c => c.Customer).FirstOrDefaultAsync(c => c.Vin == vn);
        if (car == null)
        {
            var vnShort = vn.Length >= 6 ? vn[^6..] : vn;
            var cusName = string.IsNullOrWhiteSpace(dtl.DDCFullName) ? $"Khách PDI {vnShort}" : dtl.DDCFullName.Trim();
            var cus = new Customer
            {
                Code = $"KH-PDI-{vnShort}",
                Name = cusName,
                DealerCode = dc,
                IsActive = "1",
                CreatedBy = "pdi-sync"
            };
            db.Customers.Add(cus);
            await db.SaveChangesAsync();

            car = new Car
            {
                Plate = $"PDI-{vnShort}",
                Vin = vn,
                Model = dtl.MCMModelName ?? dtl.CVModelCode ?? "Hyundai PDI",
                ModelID = dtl.CVModelCode,
                ModelCode = dtl.CVModelCode,
                TradeMarkCode = "HYUNDAI",
                TradeMarkName = "Hyundai",
                Color = dtl.MCCColorNameVn,
                SerialNo = dtl.CVSerialNo,
                BatteryNo = dtl.CVBatteryNo,
                DealerCode = dc,
                CustomerId = cus.Id,
                FlagPlateNo = "0",
                IsActive = "1",
                CreatedBy = "pdi-sync"
            };
            db.Cars.Add(car);
            await db.SaveChangesAsync();
        }

        var cusReq = req.FlagAccessory == "1" ? "PDI giao xe + Có lắp phụ kiện" : "PDI giao xe";

        return new(true, 200, "0", "OK", new
        {
            Ser_RO = new
            {
                dlrPDIReqNo = req.DlrPDIReqNo,
                frameNo = vn,
                serialNo = dtl.CVSerialNo ?? "",
                batteryNo = dtl.CVBatteryNo ?? "",
                cusRequest = cusReq,
                cusID = car.CustomerId,
                carID = car.Id,
                plateNo = car.Plate,
                modelName = car.Model
            }
        });
    }

    public async Task<string> BuildExportCsvAsync(
        string? dealerCode, string? dlrPDIReqNo, DateTime? createdDateFrom, DateTime? createdDateTo,
        string? vin, string? dlrContractNo, string? dlrPDIReqStatus, bool isHq, bool isWh)
    {
        var rows = await BuildQuery(dealerCode, dlrPDIReqNo, createdDateFrom, createdDateTo, vin, dlrContractNo, dlrPDIReqStatus, isHq, defaultStatusA: false)
            .Include(x => x.Details)
            .OrderByDescending(x => x.Id)
            .Take(200)
            .AsNoTracking().ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("DealerCode,DlrPDIReqNo,CreatedDate,ApprovedDate,DlrPDIReqStatus,FlagAccessory,VinTotal,VinFTotal,VIN,CVModelCode,MCMModelName,DlrContractNo,DDCFullName,RONo,ROStatus");
        foreach (var r in rows)
        {
            if (r.Details.Count == 0)
            {
                sb.AppendLine($"{Csv(r.DealerCode)},{Csv(r.DlrPDIReqNo)},{Csv(r.CreatedDate.ToString("yyyy-MM-dd"))},{Csv(r.ApprovedDate?.ToString("yyyy-MM-dd"))},{Csv(r.DlrPDIReqStatus)},{Csv(r.FlagAccessory)},{r.VinTotal},{r.VinFTotal},,,,,,,");
            }
            else
            {
                foreach (var d in r.Details)
                    sb.AppendLine($"{Csv(r.DealerCode)},{Csv(r.DlrPDIReqNo)},{Csv(r.CreatedDate.ToString("yyyy-MM-dd"))},{Csv(r.ApprovedDate?.ToString("yyyy-MM-dd"))},{Csv(r.DlrPDIReqStatus)},{Csv(r.FlagAccessory)},{r.VinTotal},{r.VinFTotal},{Csv(d.VIN)},{Csv(d.CVModelCode)},{Csv(d.MCMModelName)},{Csv(d.DlrContractNo)},{Csv(d.DDCFullName)},{Csv(d.RONo)},{Csv(d.ROStatus)}");
            }
        }
        return sb.ToString();
    }

    private static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
}
