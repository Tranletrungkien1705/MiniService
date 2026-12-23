using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

public class DealerScopeTests
{
    private static AppDbContext Open(SqliteConnection cn, string? tenant, string role = "Dealer")
    {
        var http = new DefaultHttpContext();
        if (tenant != null)
        {
            http.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("tenant", tenant), new Claim("role", role)], "Test"));
            DealerClaim.AddFromTenant(http.User);
        }
        return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(cn).Options, new TenantContext(new HttpContextAccessor { HttpContext = http }));
    }

    private static async Task<SqliteConnection> SeedAsync()
    {
        var cn = new SqliteConnection("DataSource=:memory:");
        await cn.OpenAsync();
        await using var db = Open(cn, null);
        await db.Database.EnsureCreatedAsync();
        db.Customers.AddRange(new Customer { Code = "A", Name = "Khách 054", DealerCode = "VNN054" }, new Customer { Code = "B", Name = "Khách 001", DealerCode = "VNN001" });
        await db.SaveChangesAsync();
        return cn;
    }

    [Fact]
    public async Task Dai_ly_chi_thay_khach_cua_minh_con_hang_thay_het()
    {
        await using var cn = await SeedAsync();
        Assert.Equal(["VNN054"], await Open(cn, "DongDo").Customers.Select(x => x.DealerCode).ToListAsync());
        Assert.Equal(["VNN001"], await Open(cn, "Demo", "Sales").Customers.Select(x => x.DealerCode).ToListAsync());
        Assert.Equal(2, await Open(cn, "VinaCore", "Manager").Customers.CountAsync());
        Assert.Empty(await Open(cn, "VinaCore", "User").Customers.ToListAsync());   // tự đăng ký, chưa được cấp vai trò
    }

    [Fact]
    public async Task Dai_ly_khong_sua_duoc_dong_cua_dai_ly_khac()
    {
        await using var cn = await SeedAsync();
        await using var db = Open(cn, "DongDo");
        var other = await db.Customers.IgnoreQueryFilters().SingleAsync(x => x.DealerCode == "VNN001");
        other.Name = "đổi";
        await Assert.ThrowsAsync<DealerScopeException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Ma_to_chuc_va_ma_dai_ly_tu_khai_bi_bo_qua()
    {
        await using var cn = await SeedAsync();
        await using var db = Open(cn, "DongDo");
        db.Customers.Add(new Customer { Code = "C", Name = "Mới", OrgId = Guid.NewGuid(), DealerCode = "VNN001" });
        await db.SaveChangesAsync();
        var saved = await db.Customers.SingleAsync(x => x.Code == "C");
        Assert.Equal((TenantContext.DefaultOrgId, "VNN054"), (saved.OrgId, saved.DealerCode));
    }

    [Theory]
    [InlineData("POST", "/api/v1/claims/5/approve-hq", true)]
    [InlineData("POST", "/api/v1/npp/bulletins", true)]
    [InlineData("GET", "/api/v1/npp/bulletins", false)]
    [InlineData("POST", "/api/v1/ser-ro-warranty-report/7/sent-npp", false)]
    public void Lenh_ghi_cua_Hang_bi_chan_voi_dai_ly(string method, string path, bool blocked) => Assert.Equal(blocked, DealerClaim.IsHqOnly(method, path));
}
