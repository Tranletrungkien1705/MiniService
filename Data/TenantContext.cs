namespace MiniService.Data;

public interface ITenantContext
{
    Guid OrgId { get; set; }
    /// <summary>Mã đại lý của phiên; null = Hãng hoặc tác vụ nền, thấy mọi đại lý.</summary>
    string? DealerCode => null;
}

/// <summary>Đọc từ yêu cầu HTTP hiện tại, nên scope DI tạo thêm trong cùng yêu cầu (Copilot...) vẫn giữ đúng tổ chức và đại lý.</summary>
public sealed class TenantContext(IHttpContextAccessor? http = null) : ITenantContext
{
    public static readonly Guid DefaultOrgId = new("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public const string DefaultApiKey = "demo-service";
    public const string CookieName = "org_key";
    private const string OrgItem = "MiniService.OrgId";
    private Guid? _orgId;

    public Guid OrgId
    {
        get => _orgId ?? http?.HttpContext?.Items[OrgItem] as Guid? ?? DefaultOrgId;
        set { _orgId = value; if (http?.HttpContext is { } c) c.Items[OrgItem] = value; }
    }

    public string? DealerCode => Services.DealerClaim.Scope(http?.HttpContext?.User);
}
