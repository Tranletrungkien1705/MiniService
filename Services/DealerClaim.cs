using System.Security.Claims;

namespace MiniService.Services;

/// <summary>Gắn mã đại lý vào phiên từ claim "tenant" do MiniSSO ký, để phạm vi đại lý không phụ thuộc header trình duyệt gửi.</summary>
public static class DealerClaim
{
    public static void AddFromTenant(ClaimsPrincipal? user)
    {
        var tenant = user?.FindFirst("tenant")?.Value?.Trim();
        // "VinaCore" là tổ chức mẹ, không phải đại lý.
        if (string.IsNullOrEmpty(tenant) || tenant.Equals("VinaCore", StringComparison.OrdinalIgnoreCase)) return;
        if (user!.FindFirst("dealerCode") is null) ((ClaimsIdentity)user.Identity!).AddClaim(new Claim("dealerCode", tenant));
    }
}
