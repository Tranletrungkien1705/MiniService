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

public record ImportCarsResult(int Cars, int CustomersAdded, int Skipped, int Total, List<string> Errors);

public static class BulkImportService
{
    public static async Task<ImportCarsResult> ImportCarsAsync(List<ImportCarDto> items, AppDbContext db)
    {
        int cars = 0, custAdded = 0, skipped = 0;
        var custByPhone = (await db.Customers.AsNoTracking().Where(c => c.Phone != null).ToListAsync())
            .GroupBy(c => c.Phone!)
            .ToDictionary(g => g.Key, g => g.First().Id);
        var existingPlates = (await db.Cars.AsNoTracking().Select(c => c.Plate).ToListAsync()).ToHashSet();
        var errors = new List<string>();
        var row = 0;
        foreach (var it in items)
        {
            row++;
            void Skip(string why) { skipped++; errors.Add($"Dòng {row}: {why}"); }
            if (string.IsNullOrWhiteSpace(it.Plate)) { Skip("thiếu biển số."); continue; }
            var plate = it.Plate.Trim();
            if (it.CurrentKm < 0) { Skip($"xe {plate} có số km âm."); continue; }
            if (it.Year != 0 && (it.Year < 1950 || it.Year > DateTime.Today.Year + 1)) { Skip($"xe {plate} có năm sản xuất không hợp lệ ({it.Year})."); continue; }
            if (!existingPlates.Add(plate)) { Skip($"biển số {plate} đã có."); continue; }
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
        return new ImportCarsResult(cars, custAdded, skipped, items.Count, errors);
    }
}
