using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public record ImportCarDto(
    string? Plate,
    string? Model,
    int Year,
    string? Vin,
    string? EngineNo,
    string? Color,
    int CurrentKm,
    string? OwnerName,
    string? OwnerPhone,
    string? DealerCode);

public record ImportCarsResult(int Cars, int CustomersAdded, int Skipped, int Total);

public static class BulkImportService
{
    public static async Task<ImportCarsResult> ImportCarsAsync(List<ImportCarDto> items, AppDbContext db)
    {
        int cars = 0, custAdded = 0, skipped = 0;
        var custByPhone = (await db.Customers.AsNoTracking().Where(c => c.Phone != null).ToListAsync())
            .GroupBy(c => c.Phone!)
            .ToDictionary(g => g.Key, g => g.First().Id);
        var existingPlates = (await db.Cars.AsNoTracking().Select(c => c.Plate).ToListAsync()).ToHashSet();
        foreach (var it in items)
        {
            if (string.IsNullOrWhiteSpace(it.Plate)) { skipped++; continue; }
            var plate = it.Plate.Trim();
            if (!existingPlates.Add(plate)) { skipped++; continue; }
            int custId;
            if (!string.IsNullOrWhiteSpace(it.OwnerPhone) && custByPhone.TryGetValue(it.OwnerPhone, out var cid)) custId = cid;
            else
            {
                var cus = new Customer
                {
                    Code = "KH-" + (it.OwnerPhone ?? Guid.NewGuid().ToString("N")[..6]),
                    Name = it.OwnerName ?? "Khách",
                    Phone = it.OwnerPhone,
                    DealerCode = it.DealerCode
                };
                db.Customers.Add(cus);
                await db.SaveChangesAsync();
                custId = cus.Id;
                custAdded++;
                if (!string.IsNullOrWhiteSpace(it.OwnerPhone)) custByPhone[it.OwnerPhone] = custId;
            }
            db.Cars.Add(new Car
            {
                Plate = plate,
                Model = it.Model ?? "",
                Year = it.Year,
                Vin = it.Vin,
                EngineNo = it.EngineNo,
                Color = it.Color,
                CurrentKm = it.CurrentKm,
                CustomerId = custId
            });
            cars++;
        }
        await db.SaveChangesAsync();
        return new ImportCarsResult(cars, custAdded, skipped, items.Count);
    }
}
