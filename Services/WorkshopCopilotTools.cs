using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;
using VinaCore.Core;
using VinaCore.Core.Copilot;

namespace MiniService.Services;

public static partial class WorkshopCopilotPlatformExtensions
{
    public const string SessionCookieName = "msv_session";
    private const string SessionPurpose = "MiniService.CopilotSession.v1";

    public static IServiceCollection AddMiniServiceVinaPlatform(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDataProtection();
        services.AddSingleton<IVinaCopilotTool, SearchRoByPlateVinTool>();
        services.AddSingleton<IVinaCopilotTool, CheckPartsStockBalanceTool>();
        services.AddSingleton<IVinaCopilotTool, CreateRoDraftTool>();
        services.AddSingleton<IVinaCopilotTool, PauseOrResumeRoTool>();

        services.AddVinaCorePlatform(opts =>
        {
            opts.ConnectionString = connectionString;
            opts.SystemCode = "MiniService";
            opts.Persona = new VinaCopilotPersona(
                BotName: "WorkshopCopilot",
                SystemCode: "MiniService",
                RoleTitle: "Trợ lý Xưởng Dịch vụ 3S (CVDV · Quản đốc · KTV)",
                WelcomeMessage: "Xin chào! Tôi là WorkshopCopilot. Tôi có thể tra cứu RO theo biển số/VIN, kiểm tra tồn kho phụ tùng, lập nháp RO mới hoặc tạm dừng/tiếp tục RO (luôn có Thẻ Xác Nhận trước khi ghi DB).",
                SuggestedPrompts:
                [
                    "Tra cứu RO biển số 30A-123.45",
                    "Kiểm tra tồn kho phụ tùng lọc dầu",
                    "Lập nháp RO mới cho xe 51G-678.90 bảo dưỡng 40.000km",
                    "Tạm dừng lệnh sửa chữa ROSEED-001"
                ],
                SystemInstruction: "Luôn gọi tool khi người dùng tra cứu lệnh sửa chữa RO, kiểm tra tồn kho phụ tùng SerInvStockBalance, lập nháp RO hoặc tạm dừng/tiếp tục RO.");
            opts.ResolveActor = http => ResolveActor(http);
        });

        return services;
    }

    public static CopilotActorContext ResolveActor(HttpContext http)
    {
        var user = http.User;
        if (user.Identity?.IsAuthenticated == true)
        {
            var uid = user.FindFirstValue("sub")
                ?? user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? user.FindFirstValue("email")
                ?? user.Identity.Name
                ?? "authenticated-user";
            var email = user.FindFirstValue("email") ?? user.FindFirstValue(ClaimTypes.Email);
            var fullName = user.FindFirstValue("name") ?? user.FindFirstValue(ClaimTypes.Name) ?? email ?? uid;
            var roles = user.FindAll(ClaimTypes.Role)
                .Concat(user.FindAll("role"))
                .Concat(user.FindAll("roles"))
                .SelectMany(c => c.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (roles.Count == 0) roles.Add("Cố vấn dịch vụ");

            return new CopilotActorContext(
                UserId: uid,
                Email: email,
                FullName: fullName,
                Roles: roles,
                TenantId: user.FindFirstValue("tenant_id"),
                IpAddress: http.Connection.RemoteIpAddress?.ToString());
        }

        if (http.Request.Cookies.TryGetValue(SessionCookieName, out var token) && !string.IsNullOrWhiteSpace(token))
        {
            try
            {
                var dp = http.RequestServices.GetService<IDataProtectionProvider>()
                    ?? DataProtectionProvider.Create("MiniService");
                var protector = dp.CreateProtector(SessionPurpose);
                var json = protector.Unprotect(token);
                var payload = JsonSerializer.Deserialize<WorkshopSessionCookie>(json);
                if (payload != null && payload.Exp > DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                {
                    return new CopilotActorContext(
                        UserId: payload.UserName,
                        Email: payload.Email,
                        FullName: payload.UserName,
                        // Cookie phiên tự khai KHÔNG BAO GIỜ được cấp Admin (chống tự phong quyền / cookie cũ).
                        Roles: MapAppRole(payload.Role).Where(r => !r.Equals("Admin", StringComparison.OrdinalIgnoreCase)).ToList(),
                        TenantId: TenantContext.DefaultOrgId.ToString(),
                        IpAddress: http.Connection.RemoteIpAddress?.ToString());
                }
            }
            catch (Exception ex)
            {
                Serilog.Log.Debug(ex, "WorkshopCopilotTools: bỏ qua cookie phiên không hợp lệ và chuyển về vai trò Guest.");
            }
        }

        return new CopilotActorContext(
            UserId: "guest",
            Email: null,
            FullName: "Khách truy cập",
            Roles: ["Guest"],
            TenantId: TenantContext.DefaultOrgId.ToString(),
            IpAddress: http.Connection.RemoteIpAddress?.ToString());
    }

    public static string ProtectSessionCookie(IDataProtectionProvider provider, string userName, string? email, string dealerCode, string role)
    {
        var payload = new WorkshopSessionCookie(
            userName,
            email,
            dealerCode,
            role,
            DateTimeOffset.UtcNow.AddHours(12).ToUnixTimeSeconds());
        return provider.CreateProtector(SessionPurpose).Protect(JsonSerializer.Serialize(payload));
    }

    public static IReadOnlyList<string> MapAppRole(string? role) => (role ?? "").Trim().ToLowerInvariant() switch
    {
        "admin" or "hq" => ["Admin", "Cố vấn dịch vụ", "Quản đốc", "KTV"],
        "foreman" or "quandoc" or "quản đốc" => ["Quản đốc", "KTV"],
        "dealer" or "cvdv" or "cố vấn dịch vụ" or "serviceadvisor" => ["Cố vấn dịch vụ"],
        "ktv" or "technician" => ["KTV"],
        _ => ["Guest"]
    };

    private sealed record WorkshopSessionCookie(string UserName, string? Email, string DealerCode, string Role, long Exp);

    internal static string Arg(IReadOnlyDictionary<string, object?> args, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (args.TryGetValue(k, out var val) && val is not null)
            {
                var s = val.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(s)) return s;
            }
        }
        return string.Empty;
    }

    internal static string ExtractPlate(string input)
    {
        var m = PlateRegex().Match(input.ToUpperInvariant());
        return m.Success ? m.Value.Trim() : string.Empty;
    }

    internal static string ExtractRoCode(string input)
    {
        var m = RoCodeRegex().Match(input.ToUpperInvariant());
        return m.Success ? m.Value.Trim() : string.Empty;
    }

    [GeneratedRegex(@"\b\d{2}[A-Z]{1,2}[-\s]?\d{3}\.?\d{2}\b")]
    private static partial Regex PlateRegex();

    [GeneratedRegex(@"\bRO[A-Z0-9-]{3,20}\b")]
    private static partial Regex RoCodeRegex();
}

public sealed class SearchRoByPlateVinTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "search_ro_by_plate_vin";
    public string DisplayName => "Tra cứu Lệnh sửa chữa (RO)";
    public string Description => "Tra cứu danh sách lệnh sửa chữa (Repair Order) theo biển số xe, số khung VIN, mã RO hoặc tên khách hàng.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Admin", "Cố vấn dịch vụ", "Quản đốc", "KTV"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("query", "string", "Biển số xe, số VIN, mã RO hoặc tên khách hàng", true)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "tra cuu ro", "tim ro", "xem ro", "kiem tra ro", "bien so", "so khung", "vin", "search ro", "xe dang sua"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        // P0-2: khách vãng lai (Guest) không được tra cứu RO theo biển số/VIN.
        if (actor.UserId == "guest" || actor.Roles is null || actor.Roles.Count == 0
            || actor.Roles.All(r => r.Equals("Guest", StringComparison.OrdinalIgnoreCase)))
        {
            return new CopilotToolResult("Vui lòng đăng nhập để tra cứu lệnh sửa chữa (RO) theo biển số/VIN.");
        }

        var rawQuery = WorkshopCopilotPlatformExtensions.Arg(arguments, "plate", "vin", "code", "query");
        var plateHint = WorkshopCopilotPlatformExtensions.ExtractPlate(rawQuery);
        var roHint = WorkshopCopilotPlatformExtensions.ExtractRoCode(rawQuery);
        var searchTerm = !string.IsNullOrEmpty(plateHint) ? plateHint : (!string.IsNullOrEmpty(roHint) ? roHint : rawQuery);

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var query = db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .OrderByDescending(r => r.CreatedAt)
            .AsQueryable();

        var items = await query.Take(100).AsNoTracking().ToListAsync(ct);
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var tokens = new[] { searchTerm, plateHint, roHint }
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var matched = items.Where(r => tokens.Any(tok =>
                r.Code.Contains(tok, StringComparison.OrdinalIgnoreCase) ||
                (r.Car?.Plate?.Contains(tok, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (r.Car?.Vin?.Contains(tok, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (r.PlateNo?.Contains(tok, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (r.FrameNo?.Contains(tok, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (r.Customer?.Name?.Contains(tok, StringComparison.OrdinalIgnoreCase) ?? false)))
                .ToList();

            if (matched.Count > 0 || !IsGenericRoPrompt(rawQuery))
            {
                items = matched;
            }
        }

        items = items.Take(10).ToList();
        if (items.Count == 0)
        {
            return new CopilotToolResult(
                Summary: $"Không tìm thấy lệnh sửa chữa (RO) nào khớp với '{searchTerm}'.",
                ExportLinks:
                [
                    new("Xuất Excel RO (.xlsx)", "xlsx", "/api/v1/export/ro.xlsx"),
                    new("In báo cáo PDF", "pdf", "/api/v1/export/service.pdf")
                ]);
        }

        var rows = items.Select(r => (IReadOnlyList<string>)new[]
        {
            r.Code,
            r.Car?.Plate ?? r.PlateNo ?? "—",
            $"{r.Car?.Model ?? r.ModelName ?? "—"} ({r.Car?.Vin ?? r.FrameNo ?? "—"})",
            r.Customer?.Name ?? r.CusName ?? "—",
            $"{Ui.Status(r.Status).text}{(r.FlagPause == "1" ? " [Tạm dừng]" : "")}",
            $"{r.Total:N0} đ"
        }).ToList();

        return new CopilotToolResult(
            Summary: $"Tìm thấy {items.Count} lệnh sửa chữa phù hợp{(string.IsNullOrWhiteSpace(searchTerm) ? "" : $" cho '{searchTerm}'")}.",
            Table: new CopilotTableData("Danh sách Lệnh sửa chữa (RO)", ["Mã RO", "Biển số", "Dòng xe / VIN", "Khách hàng", "Trạng thái", "Tổng tiền"], rows),
            ExportLinks:
            [
                new("Xuất Excel RO (.xlsx)", "xlsx", "/api/v1/export/ro.xlsx"),
                new("In báo cáo Xưởng (.pdf)", "pdf", "/api/v1/export/service.pdf")
            ],
            EntityCode: items[0].Code);
    }

    private static bool IsGenericRoPrompt(string q)
    {
        var norm = VinaVietnameseIntentRouter.Normalize(q);
        return norm.Contains("danh sach") || norm.Contains("tat ca") || norm.Contains("gan day") || norm.Contains("hien co");
    }
}

public sealed class CheckPartsStockBalanceTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "check_parts_stock_balance";
    public string DisplayName => "Kiểm tra tồn kho phụ tùng";
    public string Description => "Tra cứu tồn kho thực tế, đang giữ xuất và số lượng khả dụng của phụ tùng từ SerInvStockBalance.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Admin", "Cố vấn dịch vụ", "Quản đốc", "KTV", "Guest"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("keyword", "string", "Mã hoặc tên phụ tùng cần kiểm tra", false),
        new("partCode", "string", "Mã phụ tùng chính xác", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "ton kho", "phu tung", "stock balance", "kha dung", "kiem tra kho", "linh kien", "loc dau", "ma phanh"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        var partCode = WorkshopCopilotPlatformExtensions.Arg(arguments, "partCode", "code");
        var keyword = WorkshopCopilotPlatformExtensions.Arg(arguments, "keyword", "query");
        if (IsGenericStockPrompt(keyword)) keyword = string.Empty;

        using var scope = scopeFactory.CreateScope();
        var stockSvc = scope.ServiceProvider.GetRequiredService<ISerInvStockBalanceService>();
        var res = await stockSvc.SearchDLAsync(null, string.IsNullOrWhiteSpace(partCode) ? null : partCode, null, string.IsNullOrWhiteSpace(keyword) ? null : keyword, 0, 10);

        var items = ExtractStockItems(res.Data);
        if (items.Count == 0 && !string.IsNullOrWhiteSpace(keyword))
        {
            // Retry with broad listing if natural Vietnamese sentence did not match a literal part token
            res = await stockSvc.SearchDLAsync(null, null, null, null, 0, 10);
            items = ExtractStockItems(res.Data);
        }

        if (items.Count == 0)
        {
            return new CopilotToolResult("Hiện chưa có dữ liệu tồn kho phụ tùng trong SerInvStockBalance.");
        }

        var rows = items.Take(10).Select(x => (IReadOnlyList<string>)new[]
        {
            x.PartCode,
            x.VieName,
            x.LocationName,
            $"{x.InStockQuantity:N0}",
            $"{x.StockOutQuantity:N0}",
            $"{x.AvailableQuantity:N0}",
            $"{x.Price:N0} đ"
        }).ToList();

        return new CopilotToolResult(
            Summary: $"Đã kiểm tra tồn kho phụ tùng (SerInvStockBalance): hiển thị {rows.Count} mã phụ tùng.",
            Table: new CopilotTableData("Tồn kho phụ tùng khả dụng", ["Mã PT", "Tên phụ tùng", "Vị trí kho", "Tồn kho", "Đang giữ", "Khả dụng", "Đơn giá"], rows),
            ExportLinks:
            [
                new("Xuất Excel Xưởng (.xlsx)", "xlsx", "/api/v1/export/workshop-bi.xlsx"),
                new("In báo cáo Xưởng (.pdf)", "pdf", "/api/v1/export/service.pdf")
            ],
            EntityCode: items[0].PartCode);
    }

    private static List<SerInvStockBalanceRow> ExtractStockItems(object? data)
    {
        if (data is null) return [];
        var prop = data.GetType().GetProperty("items");
        return prop?.GetValue(data) as List<SerInvStockBalanceRow> ?? [];
    }

    private static bool IsGenericStockPrompt(string q)
    {
        var norm = VinaVietnameseIntentRouter.Normalize(q);
        return string.IsNullOrWhiteSpace(norm)
            || norm.Contains("ton kho")
            || norm.Contains("kiem tra kho")
            || norm.Contains("phu tung");
    }
}

public sealed class CreateRoDraftTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "create_ro_draft";
    public string DisplayName => "Lập nháp Lệnh sửa chữa (RO)";
    public string Description => "Tạo mới một phiếu Lệnh sửa chữa (RO) ở trạng thái nháp/Created cho xe theo biển số.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.Mutating;
    public IReadOnlyList<string> AllowedRoles => ["Admin", "Cố vấn dịch vụ", "Quản đốc"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("plate", "string", "Biển số xe (ví dụ 30A-123.45 hoặc 51G-678.90)", true),
        new("customerRequest", "string", "Yêu cầu sửa chữa / bảo dưỡng của khách hàng", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "lap nhap ro", "tao nhap ro", "lap nhap", "tao ro", "lap ro", "tao lenh sua chua", "lap lenh sua chua", "mo phieu ro", "create ro", "tao phieu"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        var rawQuery = WorkshopCopilotPlatformExtensions.Arg(arguments, "plate", "query");
        var plate = WorkshopCopilotPlatformExtensions.ExtractPlate(rawQuery);
        if (string.IsNullOrWhiteSpace(plate)) plate = WorkshopCopilotPlatformExtensions.Arg(arguments, "plate");
        var cusReq = WorkshopCopilotPlatformExtensions.Arg(arguments, "customerRequest", "query");
        if (string.IsNullOrWhiteSpace(cusReq)) cusReq = "Tiếp nhận bảo dưỡng / sửa chữa theo yêu cầu";

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var roSvc = scope.ServiceProvider.GetRequiredService<IRoService>();

        var cars = await db.Cars.Include(c => c.Customer).OrderBy(c => c.Id).AsNoTracking().ToListAsync(ct);
        var car = !string.IsNullOrWhiteSpace(plate)
            ? cars.FirstOrDefault(c => c.Plate.Equals(plate, StringComparison.OrdinalIgnoreCase)
                || c.Plate.Contains(plate, StringComparison.OrdinalIgnoreCase))
            : cars.FirstOrDefault();

        if (car == null)
        {
            return new CopilotToolResult($"Không tìm thấy xe có biển số '{plate}' trong danh mục xe của xưởng.");
        }

        var ro = new RepairOrder
        {
            CarId = car.Id,
            CustomerId = car.CustomerId,
            DealerCode = car.DealerCode ?? "VNN054",
            Odometer = car.CurrentKm,
            CustomerRequest = cusReq,
            IntakeNote = "Lập nháp qua WorkshopCopilot",
            ServiceAdvisor = actor.FullName ?? actor.UserId,
            CreatedBy = actor.UserId,
            CusName = car.Customer?.Name,
            CusMobile = car.Customer?.Phone ?? car.Customer?.Mobile,
            PlateNo = car.Plate,
            FrameNo = car.Vin,
            ModelName = car.Model
        };

        var id = await roSvc.CreateROAsync(ro);
        var saved = await roSvc.GetROAsync(id);
        var code = saved?.Code ?? ro.Code;

        return new CopilotToolResult(
            Summary: $"Đã lập nháp Lệnh sửa chữa {code} cho xe {car.Plate} ({car.Model}) — Khách hàng: {car.Customer?.Name ?? "N/A"}.",
            Table: new CopilotTableData("Lệnh sửa chữa vừa khởi tạo", ["Mã RO", "Biển số", "Dòng xe", "Khách hàng", "CVDV", "Trạng thái"],
            [[code, car.Plate, car.Model, car.Customer?.Name ?? "—", actor.FullName ?? actor.UserId, Ui.Status(ROStatus.Created).text]]),
            ExportLinks:
            [
                new("In phiếu RO (.pdf)", "pdf", $"/api/v1/export/ro/{id}/slip.pdf"),
                new("Xuất Excel RO (.xlsx)", "xlsx", "/api/v1/export/ro.xlsx")
            ],
            EntityCode: code);
    }
}

public sealed class PauseOrResumeRoTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "pause_or_resume_ro";
    public string DisplayName => "Tạm dừng / Tiếp tục Lệnh sửa chữa";
    public string Description => "Cập nhật cờ tạm dừng (FlagPause) của Lệnh sửa chữa trên Tablet/Xưởng (pause hoặc resume).";
    public CopilotAccessMode AccessMode => CopilotAccessMode.Mutating;
    public IReadOnlyList<string> AllowedRoles => ["Admin", "Cố vấn dịch vụ", "Quản đốc", "KTV"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("roCode", "string", "Mã Lệnh sửa chữa (ví dụ ROSEED-001)", true),
        new("action", "string", "Thao tác: pause (tạm dừng) hoặc resume (tiếp tục)", false, ["pause", "resume"]),
        new("note", "string", "Ghi chú lý do tạm dừng/tiếp tục", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "tam dung", "tiep tuc", "pause", "resume", "dung ro", "chay lai ro"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        var rawQuery = WorkshopCopilotPlatformExtensions.Arg(arguments, "roCode", "code", "query");
        var roCode = WorkshopCopilotPlatformExtensions.ExtractRoCode(rawQuery);
        if (string.IsNullOrWhiteSpace(roCode)) roCode = WorkshopCopilotPlatformExtensions.Arg(arguments, "roCode", "code");

        var actionArg = WorkshopCopilotPlatformExtensions.Arg(arguments, "action").ToLowerInvariant();
        var normQuery = VinaVietnameseIntentRouter.Normalize(WorkshopCopilotPlatformExtensions.Arg(arguments, "query"));
        var wantResume = actionArg == "resume" || normQuery.Contains("tiep tuc") || normQuery.Contains("resume") || normQuery.Contains("chay lai");
        var flagPause = wantResume ? "0" : "1";

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var paritySvc = scope.ServiceProvider.GetRequiredService<IServiceWsParityService>();

        var ro = !string.IsNullOrWhiteSpace(roCode)
            ? await db.ROs.AsNoTracking().FirstOrDefaultAsync(r => r.Code.ToUpper() == roCode.ToUpper(), ct)
            : await db.ROs.AsNoTracking().Where(r => r.Status != ROStatus.Finished && r.Status != ROStatus.Rejected)
                .OrderByDescending(r => r.CreatedAt).FirstOrDefaultAsync(ct);

        if (ro == null)
        {
            return new CopilotToolResult($"Không tìm thấy lệnh sửa chữa '{roCode}' để cập nhật trạng thái tạm dừng.");
        }

        var note = WorkshopCopilotPlatformExtensions.Arg(arguments, "note");
        if (string.IsNullOrWhiteSpace(note))
        {
            note = flagPause == "1" ? "Tạm dừng qua WorkshopCopilot" : "Tiếp tục sửa chữa qua WorkshopCopilot";
        }

        var res = await paritySvc.SerRoUpdateFlagPauseForTabAsync(
            new WsTabUpdatePauseRqDto
            {
                ROID = ro.Id,
                FlagPause = flagPause,
                DealerCode = ro.DealerCode ?? "VNN054",
                Note = note
            },
            "ALL",
            actor.FullName ?? actor.UserId);

        if (!res.Ok)
        {
            return new CopilotToolResult($"Không thể cập nhật RO {ro.Code}: {res.Message}");
        }

        var stateLabel = flagPause == "1" ? "Đã TẠM DỪNG (FlagPause=1)" : "Đã TIẾP TỤC (FlagPause=0)";
        return new CopilotToolResult(
            Summary: $"{stateLabel} cho Lệnh sửa chữa {ro.Code}.",
            Table: new CopilotTableData("Trạng thái Lệnh sửa chữa", ["Mã RO", "Trạng thái tạm dừng", "Người thực hiện", "Ghi chú"],
            [[ro.Code, flagPause == "1" ? "Tạm dừng" : "Đang chạy", actor.FullName ?? actor.UserId, note]]),
            EntityCode: ro.Code);
    }
}
