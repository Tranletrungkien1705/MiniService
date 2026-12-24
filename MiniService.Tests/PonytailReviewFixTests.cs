using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MiniService.Controllers;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>Regression tests for Ponytail Senior Code Review findings #8, #9, #18.</summary>
public class PonytailReviewFixTests
{
    private sealed class RecordingCache : ICache
    {
        public Dictionary<string, object> Store { get; } = new();
        public List<string> RemovedKeys { get; } = new();
        public List<string> RemovedPrefixes { get; } = new();
        public bool Enabled => true;

        public Task<T?> GetAsync<T>(string key)
            => Task.FromResult(Store.TryGetValue(key, out var val) ? (T?)val : default);

        public Task SetAsync<T>(string key, T value, TimeSpan ttl)
        {
            Store[key] = value!;
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string key)
        {
            RemovedKeys.Add(key);
            Store.Remove(key);
            return Task.CompletedTask;
        }

        public Task RemoveByPrefixAsync(string prefix)
        {
            RemovedPrefixes.Add(prefix);
            return Task.CompletedTask;
        }
    }

    internal sealed class StubRoService : IRoService
    {
        private int _nextId = 1;
        public Func<SvcDash>? DashFactory { get; set; }
        public Task<SvcDash> DashboardAsync() => Task.FromResult(DashFactory?.Invoke() ?? new SvcDash(1, 2, 3, 1000m, 4, []));
        public Task<int> CreateCustomerAsync(Customer c) => Task.FromResult(_nextId++);
        public Task<int> CreateROAsync(RepairOrder ro) => Task.FromResult(_nextId++);
        public Task<(bool ok, string msg)> TransitionAsync(int roId, ROStatus to) => Task.FromResult((true, "OK"));
        public Task<List<Customer>> CustomersAsync(string? q) => Task.FromResult<List<Customer>>([]);
        public Task<List<Car>> CarsAsync(string? q) => Task.FromResult<List<Car>>([]);
        public Task<int> CreateCarAsync(Car car) => Task.FromResult(_nextId++);
        public Task<List<RepairOrder>> ROsAsync(ROStatus? status, string? q) => Task.FromResult<List<RepairOrder>>([]);
        public Task<RepairOrder?> GetROAsync(int id) => Task.FromResult<RepairOrder?>(null);
        public Task AddLineAsync(int roId, LineType type, string name, decimal qty, decimal price) => Task.CompletedTask;
        public Task RemoveLineAsync(int lineId) => Task.CompletedTask;
        public Task<(bool ok, string msg)> IssueEInvoiceAsync(int roId) => Task.FromResult((true, "OK"));
        public Task<(bool ok, string msg)> FileInsuranceClaimAsync(int roId) => Task.FromResult((true, "OK"));
        public Task<(bool ok, string msg)> DeleteROAsync(int roId) => Task.FromResult((true, "OK"));
        public Task<List<Car>> CarsForSelectAsync() => Task.FromResult<List<Car>>([]);
    }

    private sealed class StubIntegration : IIntegrationService
    {
        public Task<EInvoiceResult> PushEInvoiceAsync(RepairOrder ro) => Task.FromResult(new EInvoiceResult(true, "Accepted", "TCT", null));
        public Task NotifyCustomerAsync(RepairOrder ro) => Task.CompletedTask;
        public Task<VehicleStatus> LookupVehicleAsync(string? plate, string? vin) => Task.FromResult(new VehicleStatus(false, false, null, null, null, false, false, null, null, null));
        public Task<ClaimResult> FileInsuranceClaimAsync(string? plate, decimal amount, string? description) => Task.FromResult(new ClaimResult(true, null, null, null));
        public Task<string?> EarnLoyaltyAsync(string? phone, string? name, decimal amount, string? refNo) => Task.FromResult<string?>(null);
    }

    private static AppDbContext NewSqliteDb(out SqliteConnection cn)
    {
        cn = new SqliteConnection("DataSource=:memory:");
        cn.Open();
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(cn).Options;
        var db = new AppDbContext(opts, new TenantContext());
        db.Database.EnsureCreated();
        return db;
    }

    [Fact]
    public async Task Finding8_DashboardCache_IsTenantScoped_AndInvalidatesOnlyOwnKey()
    {
        var cache = new RecordingCache();
        var roSvc = new StubRoService();
        var orgA = Guid.NewGuid();
        var orgB = Guid.NewGuid();

        roSvc.DashFactory = () => new SvcDash(10, 1, 0, 100m, 5, []);
        var ctrlA = new ApiV1Controller(roSvc, cache, new TenantContext { OrgId = orgA }, NullLogger<ApiV1Controller>.Instance, new StubIntegration())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        await ctrlA.Dashboard();

        roSvc.DashFactory = () => new SvcDash(99, 9, 9, 999m, 50, []);
        var ctrlB = new ApiV1Controller(roSvc, cache, new TenantContext { OrgId = orgB }, NullLogger<ApiV1Controller>.Instance, new StubIntegration())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        await ctrlB.Dashboard();

        var keyA = $"svc:dash:{orgA}";
        var keyB = $"svc:dash:{orgB}";
        Assert.True(cache.Store.ContainsKey(keyA));
        Assert.True(cache.Store.ContainsKey(keyB));
        Assert.Equal(10, ((SvcDash)cache.Store[keyA]).OpenRO);
        Assert.Equal(99, ((SvcDash)cache.Store[keyB]).OpenRO);

        // Mutations in tenant A must invalidate only tenant A's key without prefix scans
        await ctrlA.CreateCustomer(new Customer { Name = "KH A" });
        await ctrlA.CreateRO(new CreateRoReq(1, 1000, null, null, null, null, null));
        await ctrlA.Transition(1, new TransitionReq(ROStatus.Printed));

        Assert.Empty(cache.RemovedPrefixes);
        Assert.Equal(3, cache.RemovedKeys.Count);
        Assert.All(cache.RemovedKeys, k => Assert.Equal(keyA, k));
        Assert.False(cache.Store.ContainsKey(keyA));
        Assert.True(cache.Store.ContainsKey(keyB));
    }

    [Fact]
    public async Task Finding9_SettleAsync_RespectsFactorAndVat_UniqueStockOutCodes_AndUpdatesRoStatus()
    {
        using var db = NewSqliteDb(out var cn);
        using var _ = cn;
        var inv = new InventoryService(db, NullLogger<InventoryService>.Instance, new StubRoService());

        var p1 = new Part { Code = "PT-01", Name = "Lọc dầu", OnHand = 10, Price = 100_000m };
        var p2 = new Part { Code = "PT-02", Name = "Bugi", OnHand = 10, Price = 50_000m };
        db.Parts.AddRange(p1, p2);
        var cus = new Customer { Code = "K1", Name = "KH" };
        db.Customers.Add(cus);
        var car = new Car { Plate = "30A-999.99", Customer = cus };
        db.Cars.Add(car);
        await db.SaveChangesAsync();

        var ro = new RepairOrder
        {
            Code = "RO-VAT-01",
            CarId = car.Id,
            CustomerId = cus.Id,
            Status = ROStatus.CheckEnd,
            Lines =
            {
                // 2 * 100k * 0.9 = 180k + 10% VAT = 198,000
                new RepairLine { Type = LineType.Part, Name = "Lọc dầu", PartId = p1.Id, Quantity = 2, UnitPrice = 100_000m, Factor = 0.9m, VAT = 10m },
                // 3 * 50k * 1.0 = 150k + 8% VAT = 162,000
                new RepairLine { Type = LineType.Part, Name = "Bugi", PartId = p2.Id, Quantity = 3, UnitPrice = 50_000m, Factor = 1.0m, VAT = 8m },
                // Labor: 200k * 1.5 = 300k + 10% VAT = 330,000
                new RepairLine { Type = LineType.Labor, Name = "Công", Quantity = 1, UnitPrice = 200_000m, Factor = 1.5m, VAT = 10m }
            }
        };
        db.ROs.Add(ro);
        await db.SaveChangesAsync();

        var (ok, _, total, issued) = await inv.SettleAsync(ro.Id, PayMethod.Transfer, "CK");
        Assert.True(ok);
        Assert.Equal(690_000m, total);
        Assert.Equal(2, issued);

        var updatedRo = await db.ROs.FirstAsync(r => r.Id == ro.Id);
        Assert.Equal(ROStatus.Paid, updatedRo.Status);
        Assert.NotNull(updatedRo.PaidCreatedDate);

        var payment = await db.Payments.SingleAsync(p => p.ROId == ro.Id);
        Assert.Equal(690_000m, payment.Amount);

        var stockOuts = await db.StockOuts.Where(s => s.ROId == ro.Id).ToListAsync();
        Assert.Equal(2, stockOuts.Count);
        Assert.Equal(2, stockOuts.Select(s => s.Code).Distinct().Count());
        Assert.All(stockOuts, s => Assert.StartsWith("XK", s.Code));
        Assert.Equal(8, (await db.Parts.FirstAsync(p => p.Id == p1.Id)).OnHand);
        Assert.Equal(7, (await db.Parts.FirstAsync(p => p.Id == p2.Id)).OnHand);
    }

    [Fact]
    public async Task Finding18_ImportCars_WithDuplicateCustomerPhones_DoesNotCrash()
    {
        using var db = NewSqliteDb(out var cn);
        using var _ = cn;

        db.Customers.AddRange(
            new Customer { Code = "KH-DUP-1", Name = "Khách A1", Phone = "0909123456" },
            new Customer { Code = "KH-DUP-2", Name = "Khách A2", Phone = "0909123456" }
        );
        await db.SaveChangesAsync();

        var firstId = await db.Customers.Where(c => c.Phone == "0909123456").OrderBy(c => c.Id).Select(c => c.Id).FirstAsync();

        var items = new List<ImportCarDto>
        {
            new("30A-111.11", "Accent", 2023, null, null, null, 1000, "Khách A", "0909123456", null),
            new("30A-222.22", "Tucson", 2024, null, null, null, 500, "Khách A", "0909123456", null),
            new("30A-333.33", "SantaFe", 2025, null, null, null, 100, "Khách Mới", "0911222333", null)
        };

        var res = await BulkImportService.ImportCarsAsync(items, db);

        Assert.Equal(3, res.Cars);
        Assert.Equal(1, res.CustomersAdded);
        Assert.Equal(0, res.Skipped);
        Assert.Equal(3, res.Total);

        var importedCars = await db.Cars.Where(c => c.Plate == "30A-111.11" || c.Plate == "30A-222.22").ToListAsync();
        Assert.All(importedCars, c => Assert.Equal(firstId, c.CustomerId));
    }
}
