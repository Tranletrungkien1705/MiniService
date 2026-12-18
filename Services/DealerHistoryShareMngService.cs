using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public interface IDealerHistoryShareMngService
{
    Task<SerApiResult<SerPagedData<object>>> SearchAsync(string? plateNo, string? frameNo, int pageIndex, int pageSize, string scope);
    Task<SerApiResult<object>> GetListClaimByPlateNoHQAsync(string? plateNo);
    Task<SerApiResult<string>> BuildExportCsvAsync(string? plateNo, string? frameNo, string? flagDataWH, string scope);
    Task<string> BuildExportClaimsCsvAsync(string? plateNo);
}

/// <summary>
/// Port 1:1 DealerHistoryShareMngController.cs (8 actions) — DealerHistoryShareMng + Claim_ByPlateNo.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\DealerHistoryShareMngController.cs
/// </summary>
public class DealerHistoryShareMngService(AppDbContext db) : IDealerHistoryShareMngService
{
    private static bool IsValidSearchInput(string? plateNo, string? frameNo)
    {
        var p = plateNo?.Trim() ?? "";
        var f = frameNo?.Trim() ?? "";
        return p.Length >= 4 || f.Length >= 4;
    }

    public async Task<SerApiResult<SerPagedData<object>>> SearchAsync(string? plateNo, string? frameNo, int pageIndex, int pageSize, string scope)
    {
        if (!IsValidSearchInput(plateNo, frameNo))
        {
            var errCode = scope switch
            {
                "WHDL" => "ErrCarSv.DealerHistoryShareMng_SearchWHDL_InvalidInput",
                "HQ" => "ErrCarSv.DealerHistoryShareMng_SearchHQ_InvalidInput",
                "WHHQ" => "ErrCarSv.DealerHistoryShareMng_SearchWHHQ_InvalidInput",
                _ => "ErrCarSv.DealerHistoryShareMng_SearchDL_InvalidInput"
            };
            return new(false, 400, errCode, "Biển số hoặc số VIN phải tối thiểu 4 ký tự.", null);
        }

        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildRoHistoryQuery(plateNo, frameNo);
        var total = await q.CountAsync();
        var ros = await q.OrderBy(r => r.IntakeAt ?? r.CreatedAt)
            .Include(r => r.Car)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var plates = ros.Select(r => r.PlateNo ?? r.Car?.Plate ?? "").Where(s => s != "").Distinct().ToList();
        var claimPlates = plates.Count > 0
            ? (await db.IcicClaimByPlateNos.AsNoTracking().Where(c => plates.Contains(c.PlateNo)).Select(c => c.PlateNo).Distinct().ToListAsync()).ToHashSet()
            : new HashSet<string>();

        var orgName = await db.Orgs.AsNoTracking().Select(o => o.Name).FirstOrDefaultAsync() ?? "Demo Service";

        var items = ros.Select(r =>
        {
            var pl = r.PlateNo ?? r.Car?.Plate ?? "";
            return (object)new
            {
                dealerName = string.IsNullOrWhiteSpace(r.DealerCode) ? orgName : $"{r.DealerCode} - {orgName}",
                plateNo = pl,
                frameNo = r.FrameNo ?? r.Car?.Vin ?? "",
                normalizedRONo = r.Code,
                roID = r.Id,
                normalizedCreator = string.IsNullOrWhiteSpace(r.ServiceAdvisor) ? r.CreatedBy : r.ServiceAdvisor,
                tradeMarkName = r.TradeMarkName ?? r.Car?.TradeMarkName ?? "",
                modelName = r.ModelName ?? r.Car?.Model ?? "",
                colorCode = r.ColorCode ?? r.Car?.Color ?? "",
                checkInDate = r.IntakeAt ?? r.CreatedAt,
                actualDeliveryDate = r.FinishedAt,
                cusRequest = r.CustomerRequest ?? "",
                flagClaim = claimPlates.Contains(pl) ? "1" : "0"
            };
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new(true, 200, "0", "OK", new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount));
    }

    private IQueryable<RepairOrder> BuildRoHistoryQuery(string? plateNo, string? frameNo)
    {
        // Nguồn canonical lọc các RO ở trạng thái Repaired, Paid, Finished
        var q = db.ROs.AsNoTracking()
            .Where(r => r.Status == ROStatus.Repaired || r.Status == ROStatus.Paid || r.Status == ROStatus.Finished);

        var p = plateNo?.Trim() ?? "";
        var f = frameNo?.Trim() ?? "";
        if (!string.IsNullOrEmpty(p))
        {
            var pat = $"%{p}%";
            q = q.Where(r => EF.Functions.Like(r.PlateNo ?? "", pat) || (r.Car != null && EF.Functions.Like(r.Car.Plate, pat)));
        }
        if (!string.IsNullOrEmpty(f))
        {
            var pat = $"%{f}%";
            q = q.Where(r => EF.Functions.Like(r.FrameNo ?? "", pat) || (r.Car != null && EF.Functions.Like(r.Car.Vin ?? "", pat)));
        }
        return q;
    }

    public async Task<SerApiResult<object>> GetListClaimByPlateNoHQAsync(string? plateNo)
    {
        var q = db.IcicClaimByPlateNos.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pl = plateNo.Trim();
            q = q.Where(c => c.PlateNo == pl);
        }
        var list = await q.OrderByDescending(c => c.CreatDate).Take(100).AsNoTracking().ToListAsync();
        var items = list.Select(c => new
        {
            c.ClaimNo,
            c.CreatDate,
            c.ReceiveDate,
            c.DealerCode,
            c.CusRequest,
            c.ProcessDetail,
            c.PlateNo,
            c.FrameNo
        }).ToList();

        return new(true, 200, "0", "OK", new { lst_Claim_ByPlateNo = items });
    }

    public async Task<SerApiResult<string>> BuildExportCsvAsync(string? plateNo, string? frameNo, string? flagDataWH, string scope)
    {
        if (!IsValidSearchInput(plateNo, frameNo))
        {
            var errCode = scope == "HQ"
                ? "ErrCarSv.DealerHistoryShareMng_ExporExcelHQ_InvalidInput"
                : "ErrCarSv.DealerHistoryShareMng_ExporExcelDL_InvalidInput";
            return new(false, 400, errCode, "Biển số hoặc số VIN phải tối thiểu 4 ký tự.", null);
        }

        var ros = await BuildRoHistoryQuery(plateNo, frameNo)
            .Include(r => r.Car)
            .Include(r => r.Lines)
            .OrderBy(r => r.IntakeAt ?? r.CreatedAt)
            .Take(200)
            .AsNoTracking().ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("RONo,DealerCode,PlateNo,FrameNo,ModelName,CheckInDate,ActualDeliveryDate,CusRequest,LineType,ItemCode,ItemName,Qty,UnitPrice");
        foreach (var r in ros)
        {
            var pl = r.PlateNo ?? r.Car?.Plate ?? "";
            var fn = r.FrameNo ?? r.Car?.Vin ?? "";
            var mn = r.ModelName ?? r.Car?.Model ?? "";
            if (r.Lines.Count == 0)
            {
                sb.AppendLine($"{Csv(r.Code)},{Csv(r.DealerCode)},{Csv(pl)},{Csv(fn)},{Csv(mn)},{Csv(r.IntakeAt?.ToString("yyyy-MM-dd HH:mm"))},{Csv(r.FinishedAt?.ToString("yyyy-MM-dd HH:mm"))},{Csv(r.CustomerRequest)},,,,,");
            }
            else
            {
                foreach (var ln in r.Lines)
                    sb.AppendLine($"{Csv(r.Code)},{Csv(r.DealerCode)},{Csv(pl)},{Csv(fn)},{Csv(mn)},{Csv(r.IntakeAt?.ToString("yyyy-MM-dd HH:mm"))},{Csv(r.FinishedAt?.ToString("yyyy-MM-dd HH:mm"))},{Csv(r.CustomerRequest)},{ln.Type},{Csv(ln.ItemCode)},{Csv(ln.Name)},{ln.Quantity},{ln.UnitPrice}");
            }
        }
        return new(true, 200, "0", "OK", sb.ToString());
    }

    public async Task<string> BuildExportClaimsCsvAsync(string? plateNo)
    {
        var q = db.IcicClaimByPlateNos.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pl = plateNo.Trim();
            q = q.Where(c => c.PlateNo == pl);
        }
        var rows = await q.OrderByDescending(c => c.CreatDate).Take(200).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("ClaimNo,PlateNo,CreatDate,ReceiveDate,DealerCode,CusRequest,ProcessDetail");
        foreach (var r in rows)
            sb.AppendLine($"{Csv(r.ClaimNo)},{Csv(r.PlateNo)},{Csv(r.CreatDate.ToString("yyyy-MM-dd"))},{Csv(r.ReceiveDate?.ToString("yyyy-MM-dd"))},{Csv(r.DealerCode)},{Csv(r.CusRequest)},{Csv(r.ProcessDetail)}");
        return sb.ToString();
    }

    private static string Csv(string? v)
        => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
}
