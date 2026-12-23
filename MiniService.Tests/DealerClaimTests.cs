using System.Security.Claims;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

public class DealerClaimTests
{
    [Theory]
    [InlineData("DongDo", null, "VNN054")]
    [InlineData("DaiLyMoi", null, "DaiLyMoi")]
    [InlineData("DongDo", "VNN001", "VNN001")]
    [InlineData("VinaCore", null, "VinaCore")]
    [InlineData(null, null, null)]
    public void DealerCode_ComesFromSignedTenant(string? tenant, string? existing, string? expected)
    {
        var id = new ClaimsIdentity("test");
        if (tenant is not null) id.AddClaim(new Claim("tenant", tenant));
        if (existing is not null) id.AddClaim(new Claim("dealerCode", existing));
        var user = new ClaimsPrincipal(id);

        DealerClaim.AddFromTenant(user);

        Assert.Equal(expected, user.FindFirst("dealerCode")?.Value);
    }
}
