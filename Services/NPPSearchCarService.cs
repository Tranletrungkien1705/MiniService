using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;

namespace MiniService.Services;

public interface INPPSearchCarService
{
    Task<SerPagedData<object>> SearchHQAsync(string? dealerCode, string? plateNo, string? frameNo, string? isHyundai, int pageIndex, int pageSize, bool isWh = false);
    Task<string> BuildExportCsvAsync(string? dealerCode, string? plateNo, string? frameNo, string? isHyundai, bool isWh = false);
}

/// <summary>
/// Port 1:1 NPPSearchCarController.cs (4 actions: SearchHQ, SearchWHHQ, ExportHQ, ExportWHHQ) &amp; BizCarSv.Car.cs.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\NPPSearchCarController.cs
/// </summary>
public class NPPSearchCarService(AppDbContext db) : INPPSearchCarService
{
    private IQueryable<Models.Car> BuildQuery(string? dealerCode, string? plateNo, string? frameNo, string? isHyundai)
    {
        // NPPSearchCarController.cs L159-162 + BizCarSv.Master.cs L9276,9281:
        // DealerCode ==, PlateNo LIKE, FrameNo LIKE, IsHyundai=="1" => TradeMarkCode == "Hyundai" (LIKE), IsActive=="1"
        var q = db.Cars.AsNoTracking().Include(c => c.Customer)
            .Where(c => c.IsActive == "1" && c.Customer.IsActive == "1")
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(c => c.DealerCode == dc);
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
        if (string.Equals(isHyundai?.Trim(), "1", StringComparison.Ordinal))
        {
            q = q.Where(c => c.TradeMarkCode != null && EF.Functions.Like(c.TradeMarkCode, "%Hyundai%"));
        }
        return q;
    }

    public async Task<SerPagedData<object>> SearchHQAsync(string? dealerCode, string? plateNo, string? frameNo, string? isHyundai, int pageIndex, int pageSize, bool isWh = false)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = BuildQuery(dealerCode, plateNo, frameNo, isHyundai);
        var total = await q.CountAsync();
        var cars = await q.OrderBy(c => c.Id)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var dealers = await db.MstDealers.AsNoTracking()
            .ToDictionaryAsync(d => d.DealerCode, d => d.DealerName);

        var items = cars.Select(c => (object)new
        {
            dealerCode = c.DealerCode ?? "",
            dealerName = !string.IsNullOrWhiteSpace(c.DealerCode) && dealers.TryGetValue(c.DealerCode, out var dn) ? dn : "",
            plateNo = c.Plate,
            frameNo = c.Vin ?? "",
            engineNo = c.EngineNo ?? "",
            tradeMarkCode = c.TradeMarkCode ?? "",
            modelName = c.Model,
            productYear = c.Year,
            colorCode = c.Color ?? "",
            warrantyRegistrationDate = c.WarrantyRegistrationDate,
            dateBuyCar = c.DateBuyCar,
            logLUDateTime = c.LogLUDateTime,
            provinceCode = c.Customer?.ProvinceCode ?? "",
            districtCode = c.Customer?.DistrictCode ?? "",
            idCardNo = c.Customer?.IDCardNo ?? "",
            createdDate = c.CreatedDate,
            createdBy = c.CreatedBy ?? "",
            memberCarID = c.MemberCarID ?? "",
            warrantyExpiresDate = c.WarrantyExpiresDate,
            cusConfirmedWarrantyDate = c.CusConfirmedWarrantyDate,
            warrantyKM = c.WarrantyKM,
            serialNo = c.SerialNo ?? "",
            batteryNo = c.BatteryNo ?? "",
            plateColorCode = c.PlateColorCode ?? "",
            insName = c.InsName ?? "",
            insPhone = c.InsPhone ?? "",
            insAddress = c.InsAddress ?? "",
            insTaxCode = c.InsTaxCode ?? "",
            provinceName = c.Customer?.ProvinceName ?? "",
            districtName = c.Customer?.DistrictName ?? "",
            isWh
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<string> BuildExportCsvAsync(string? dealerCode, string? plateNo, string? frameNo, string? isHyundai, bool isWh = false)
    {
        var cars = await BuildQuery(dealerCode, plateNo, frameNo, isHyundai)
            .OrderBy(c => c.Id).Take(5000).AsNoTracking().ToListAsync();
        var dealers = await db.MstDealers.AsNoTracking()
            .ToDictionaryAsync(d => d.DealerCode, d => d.DealerName);

        var sb = new StringBuilder();
        sb.AppendLine("DealerCode,DealerName,PlateNo,FrameNo,EngineNo,TradeMarkCode,ModelName,ProductYear,ColorCode,WarrantyRegistrationDate,DateBuyCar,LogLUDateTime,ProvinceCode,DistrictCode,IDCardNo,CreatedDate,CreatedBy,MemberCarID,WarrantyExpiresDate,CusConfirmedWarrantyDate,WarrantyKM,SerialNo,BatteryNo,PlateColorCode,InsName,InsPhone,InsAddress,InsTaxCode,ProvinceName,DistrictName");
        foreach (var c in cars)
        {
            var dn = !string.IsNullOrWhiteSpace(c.DealerCode) && dealers.TryGetValue(c.DealerCode, out var name) ? name : "";
            sb.AppendLine(string.Join(",",
                Csv(c.DealerCode), Csv(dn), Csv(c.Plate), Csv(c.Vin), Csv(c.EngineNo),
                Csv(c.TradeMarkCode), Csv(c.Model), Csv(c.Year.ToString()), Csv(c.Color),
                Csv(c.WarrantyRegistrationDate?.ToString("yyyy-MM-dd")), Csv(c.DateBuyCar?.ToString("yyyy-MM-dd")),
                Csv(c.LogLUDateTime?.ToString("yyyy-MM-dd HH:mm:ss")),
                Csv(c.Customer?.ProvinceCode), Csv(c.Customer?.DistrictCode), Csv(c.Customer?.IDCardNo),
                Csv(c.CreatedDate.ToString("yyyy-MM-dd HH:mm:ss")), Csv(c.CreatedBy), Csv(c.MemberCarID),
                Csv(c.WarrantyExpiresDate?.ToString("yyyy-MM-dd")), Csv(c.CusConfirmedWarrantyDate?.ToString("yyyy-MM-dd")),
                Csv(c.WarrantyKM?.ToString()), Csv(c.SerialNo), Csv(c.BatteryNo), Csv(c.PlateColorCode),
                Csv(c.InsName), Csv(c.InsPhone), Csv(c.InsAddress), Csv(c.InsTaxCode),
                Csv(c.Customer?.ProvinceName), Csv(c.Customer?.DistrictName)));
        }
        return sb.ToString();
    }

    private static string Csv(string? s)
    {
        s ??= "";
        return s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
    }
}
