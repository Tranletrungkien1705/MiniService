using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

public sealed class RevenueMonthBoundaryTests
{
    private static string Iso(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static JsonElement Json(object? data) => JsonSerializer.SerializeToElement(data, new JsonSerializerOptions(JsonSerializerDefaults.Web));

    [Fact]
    public async Task RevenueMonth_excludes_next_month_and_matches_native_paid_date_reports()
    {
        // One local calendar month, matching all three native dashboards. Actual service clock is not mocked.
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var nextMonth = monthStart.AddMonths(1);
        var prevMonth = monthStart.AddMonths(-1);
        var last = nextMonth.AddTicks(-10); // One microsecond before next month (representable on PostgreSQL too).
        var priorLast = monthStart.AddTicks(-10);
        const string dealer = "ZZBOUNDARY";
        await using var cn = new SqliteConnection("DataSource=:memory:");
        await cn.OpenAsync();
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(cn).Options, new TenantContext());
        await db.Database.EnsureCreatedAsync();
        db.MstDealers.Add(new MstDealer { DealerCode = dealer, DealerName = "Synthetic boundary dealer" });
        var customer = new Customer { Code = "ZZ-BOUNDARY", Name = "Synthetic boundary customer", DealerCode = dealer };
        RepairOrder Make(string code, ROStatus status, decimal amount, DateTime created, DateTime? paid, DateTime? finished) => new()
        {
            Code = code, DealerCode = dealer, Status = status, Customer = customer,
            Car = new Car { Plate = code, Model = "Synthetic model", Customer = customer, DealerCode = dealer },
            CreatedAt = created, PaidCreatedDate = paid, FinishedAt = finished,
            AmountDiscountOther = 0,
            Lines = [new RepairLine { Type = LineType.Labor, Name = "Synthetic service", Quantity = 1, Factor = 1, UnitPrice = amount, VAT = 0, ExpenseType = "ROREPAIR" }]
        };
        // Current month: exact start, exact upper-adjacent timestamp, and both legacy fallback dates.
        db.ROs.AddRange(
            Make("ZZ-A-START", ROStatus.Paid, 100m, priorLast, monthStart, null),
            Make("ZZ-B-END", ROStatus.Finished, 200m, monthStart, last, nextMonth),
            Make("ZZ-C-FINISH", ROStatus.Finished, 300m, priorLast, null, monthStart.AddHours(1)),
            Make("ZZ-D-CREATED", ROStatus.Paid, 400m, monthStart.AddHours(2), null, null),
            Make("ZZ-E-PRIOR", ROStatus.Finished, 800m, prevMonth, priorLast, monthStart),
            Make("ZZ-F-NEXT", ROStatus.Paid, 1600m, monthStart, nextMonth, null),
            Make("ZZ-G-UNPAID", ROStatus.CheckEnd, 3200m, monthStart, monthStart, null));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        Assert.Equal(7, await db.ROs.CountAsync());
        // Verify reads cannot mutate even the synthetic in-memory database after its seed.
        using (var guard = cn.CreateCommand())
        {
            guard.CommandText = "PRAGMA query_only = ON";
            await guard.ExecuteNonQueryAsync();
            guard.CommandText = "PRAGMA query_only";
            Assert.Equal(1L, Convert.ToInt64(await guard.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
        }

        // Independent report identities and literal money expectations, not the dashboard's own computation.
        var report = new TurboBWave3SerInvReportRevenueRptService(db);
        async Task<(string Code, decimal Amount)[]> Report(DateTime from, DateTime to)
        {
            var result = await report.SearchDLAsync(dealer, Iso(from), Iso(to), null);
            Assert.True(result.Ok, $"Revenue report returned {result.HttpStatus}");
            var rows = Json(result.Data).GetProperty("lst_Ser_InvReportRevenueRpt").EnumerateArray().ToArray();
            Assert.All(rows, row => Assert.Equal(0m, row.GetProperty("revenueCash").GetDecimal()));
            return rows.Select(row => (Code: row.GetProperty("roNo").GetString()!, Amount: row.GetProperty("sumAmount").GetDecimal()))
                .OrderBy(row => row.Code, StringComparer.Ordinal).ToArray();
        }
        var monthRows = await Report(monthStart, nextMonth.AddDays(-1));
        Assert.Equal(new[] { ("ZZ-A-START", 100m), ("ZZ-B-END", 200m), ("ZZ-C-FINISH", 300m), ("ZZ-D-CREATED", 400m) }, monthRows);
        Assert.Equal(1000m, monthRows.Sum(row => row.Amount));
        Assert.Equal(new[] { ("ZZ-E-PRIOR", 800m) }, await Report(prevMonth, monthStart.AddDays(-1)));
        Assert.Equal(new[] { ("ZZ-F-NEXT", 1600m) }, await Report(nextMonth, nextMonth));

        foreach (var result in new[] { await new DashboardCanonicalService(db).GetDLAsync(dealer), await new TurboBWave1DashboardService(db).GetDLAsync(dealer) })
        {
            Assert.True(result.Ok, $"Native dashboard returned {result.HttpStatus}");
            var month = Json(result.Data).GetProperty("list_Dashboard").EnumerateArray().Single(row => row.GetProperty("type").GetString() == "MONTH");
            Assert.Equal(1000m, month.GetProperty("totalAmount").GetDecimal());
            Assert.Equal(1000m, month.GetProperty("totalAmountServiceVAT").GetDecimal());
            Assert.Equal(0m, month.GetProperty("totalAmountPartVAT").GetDecimal());
        }
        var actual = await new RoService(db, null!).DashboardAsync();
        Assert.Equal(7, await db.ROs.CountAsync());
        Assert.False(db.ChangeTracker.HasChanges());
        // A month rollover during this one test would not establish the intended fixed-month comparison.
        Assert.True(DateTime.Today >= monthStart && DateTime.Today < nextMonth, "Calendar month changed during test");
        Assert.Equal(1000m, actual.RevenueMonth); // Native legacy dashboard currently includes next-month 1600m.
    }
}
