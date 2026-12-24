using Microsoft.EntityFrameworkCore;
using MiniService.Data;

namespace MiniService.Services;

/// <summary>Mã khách và biển số là duy nhất trong cả tổ chức, nên phải tra vượt bộ lọc đại lý.</summary>
public static class OrgUnique
{
    public static async Task<string> NextCustomerCodeAsync(AppDbContext db)
    {
        var last = await db.Customers.IgnoreQueryFilters()
            .Where(x => x.OrgId == db.CurrentOrgId && x.Code.StartsWith("KH") && !x.Code.StartsWith("KH-"))
            .OrderByDescending(x => x.Code.Length).ThenByDescending(x => x.Code).Select(x => x.Code).Take(50).ToListAsync();
        var max = last.Select(c => int.TryParse(c.AsSpan(2), out var n) ? n : 0).DefaultIfEmpty(0).Max();
        return $"KH{max + 1:D5}";
    }

    public static string PlateKey(string? plate) => (plate ?? "").Replace(".", "").Replace(" ", "").Trim().ToUpperInvariant();

    public static Task<bool> PlateTakenAsync(AppDbContext db, string plate, int exceptCarId = 0)
    {
        var key = PlateKey(plate);
        return db.Cars.IgnoreQueryFilters().AnyAsync(x => x.OrgId == db.CurrentOrgId && x.Id != exceptCarId
            && x.Plate.Replace(".", "").Replace(" ", "").ToUpper() == key);
    }

    public static Task<bool> VinTakenAsync(AppDbContext db, string vin, int exceptCarId = 0)
    {
        var key = vin.Trim().ToUpperInvariant();
        return db.Cars.IgnoreQueryFilters().AnyAsync(x => x.OrgId == db.CurrentOrgId && x.Id != exceptCarId && x.Vin != null && x.Vin.ToUpper() == key);
    }
}
