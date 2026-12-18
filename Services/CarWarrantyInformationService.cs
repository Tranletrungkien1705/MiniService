using Microsoft.EntityFrameworkCore;
using MiniService.Data;

namespace MiniService.Services;

public interface ICarWarrantyInformationService
{
    Task<SerApiResult<object>> GetByPlateNoVINAsync(string? dealerCode, string? plateNo, string? vin, bool isWh = false);
}

/// <summary>
/// Port 1:1 CarWarrantyInformationController.cs (2 actions: GetByPlateNoVIN, GetWHByPlateNoVIN)
/// &amp; BizCarSv.Report.Special.Warranty.cs + BizCarSv.AssignmentOfWork.cs (Ser_MST_ROWarrantyRenewal_Get).
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\CarWarrantyInformationController.cs
/// </summary>
public class CarWarrantyInformationService(AppDbContext db) : ICarWarrantyInformationService
{
    public async Task<SerApiResult<object>> GetByPlateNoVINAsync(string? dealerCode, string? plateNo, string? vin, bool isWh = false)
    {
        var p = plateNo?.Trim() ?? "";
        var v = vin?.Trim() ?? "";

        var carQuery = db.Cars.AsNoTracking().Include(c => c.Customer).AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            carQuery = carQuery.Where(c => c.DealerCode == dc);
        }
        if (!string.IsNullOrEmpty(p))
        {
            var pUp = p.ToUpperInvariant();
            carQuery = carQuery.Where(c => c.Plate == p || c.Plate == pUp);
        }
        if (!string.IsNullOrEmpty(v))
        {
            var vUp = v.ToUpperInvariant();
            carQuery = carQuery.Where(c => c.Vin == v || c.Vin == vUp);
        }

        var cars = await carQuery.OrderBy(c => c.Id).Take(50).AsNoTracking().ToListAsync();

        var lstInfo = cars.Select(c => new
        {
            fullName = c.Customer?.Name ?? "",
            phoneNo = c.Customer?.Mobile ?? c.Customer?.Phone ?? c.Customer?.Tel ?? "",
            idCardNo = c.Customer?.IDCardNo ?? "",
            provinceName = c.Customer?.ProvinceName ?? "",
            districtName = c.Customer?.DistrictName ?? "",
            address = c.Customer?.Address ?? "",
            plateNo = c.Plate,
            vin = c.Vin ?? "",
            engineNo = c.EngineNo ?? "",
            tradeMarkCode = c.TradeMarkCode ?? "",
            modelName = c.Model,
            colorName = c.Color ?? "",
            batteryNo = c.BatteryNo ?? "",
            serialNo = c.SerialNo ?? "",
            deliveryDate = c.WarrantyRegistrationDate ?? c.DateBuyCar,
            warrantyExpiresDate = c.WarrantyExpiresDate,
            cusConfirmedWarrantyDate = c.CusConfirmedWarrantyDate,
            warrantyKM = c.WarrantyKM,
            modelCode = c.ModelCode ?? c.ModelID ?? "",
            isWh
        }).ToList();

        // Gia hạn bảo hành (Ser_MST_ROWarrantyRenewal) — khớp Like %VIN% theo nguồn canonical
        var renewalQuery = db.SerMstROWarrantyRenewals.AsNoTracking().Where(r => r.IsActive == "1");
        if (!string.IsNullOrEmpty(v))
        {
            var pattern = $"%{v}%";
            renewalQuery = renewalQuery.Where(r => EF.Functions.Like(r.VIN, pattern));
        }
        else if (cars.Count > 0)
        {
            var carVins = cars.Where(c => !string.IsNullOrWhiteSpace(c.Vin)).Select(c => c.Vin!).Distinct().ToList();
            if (carVins.Count > 0)
                renewalQuery = renewalQuery.Where(r => carVins.Contains(r.VIN));
            else
                renewalQuery = renewalQuery.Where(_ => false);
        }

        var renewals = await renewalQuery.OrderByDescending(r => r.WrtReneDate).Take(50).AsNoTracking().ToListAsync();
        var lstDtl = renewals.Select(r => new
        {
            r.VIN,
            r.WrtReneCateCode,
            r.WrtReneCateName,
            r.WrtReneDate,
            r.Remark,
            r.LogLUDateTime
        }).ToList();

        return new(true, 200, "0", "OK", new
        {
            lst_Car_Warranty_Information = lstInfo,
            lst_Car_Warranty_InformationDtl = lstDtl
        });
    }
}
