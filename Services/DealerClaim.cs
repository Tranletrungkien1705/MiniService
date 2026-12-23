using System.Security.Claims;
using System.Text.RegularExpressions;

namespace MiniService.Services;

/// <summary>Phạm vi đại lý và quyền Hãng, chỉ suy từ claim MiniSSO đã ký; không nhận header hay tham số từ trình duyệt.</summary>
public static class DealerClaim
{
    // Tổ chức mẫu của MiniSSO ứng với đại lý mẫu ở đây. Đổi bằng biến DEALER_TENANT_MAP, dạng "DongDo=VNN054;Demo=VNN001".
    private static readonly Dictionary<string, string> Map = (Environment.GetEnvironmentVariable("DEALER_TENANT_MAP") ?? "DongDo=VNN054;Demo=VNN001")
        .Split(';', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split('=', 2)).Where(x => x.Length == 2)
        .ToDictionary(x => x[0].Trim(), x => x[1].Trim(), StringComparer.OrdinalIgnoreCase);

    private static readonly Regex HqPath = new(@"(-hq|-htc-auto-approve|htc-approved-for-dealer-auto)(/|$)|/npp/", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static void AddFromTenant(ClaimsPrincipal? user)
    {
        if (user?.Identity is not ClaimsIdentity id || user.FindFirst("dealerCode") is not null) return;
        var tenant = user.FindFirst("tenant")?.Value?.Trim();
        if (string.IsNullOrEmpty(tenant)) return;
        // "VinaCore" là tổ chức mẹ: nhân viên được cấp vai trò là người của Hãng; tài khoản tự đăng ký (chỉ có User) thì không thấy dữ liệu đại lý nào.
        if (tenant.Equals("VinaCore", StringComparison.OrdinalIgnoreCase))
        {
            if (Roles(user).Any(r => !r.Equals("User", StringComparison.OrdinalIgnoreCase))) return;
            id.AddClaim(new Claim("dealerCode", "VinaCore"));
            return;
        }
        id.AddClaim(new Claim("dealerCode", Map.GetValueOrDefault(tenant, tenant)));
    }

    /// <summary>null = Hãng (hoặc không có phiên), thấy mọi đại lý.</summary>
    public static string? Scope(ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated != true || Roles(user).Any(r => r is "Admin" or "SuperAdmin")) return null;
        var code = user.FindFirst("dealerCode")?.Value?.Trim();
        return string.IsNullOrEmpty(code) || code.Equals("HTC", StringComparison.OrdinalIgnoreCase) ? null : code;
    }

    public static bool IsHqOnly(string method, string path) => !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) && HqPath.IsMatch(path);

    private static IEnumerable<string> Roles(ClaimsPrincipal u) =>
        u.Claims.Where(c => c.Type is "role" or "roles" or ClaimTypes.Role).SelectMany(c => c.Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
}
