using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniService.Data;
using MiniService.Endpoints;
using MiniService.Models;
using MiniService.Services;
using Serilog;
using Serilog.Sinks.OpenSearch;
using VinaCore.Core;
using VinaCore.Core.Auth;
using VinaCore.Core.Consent;

JwtSecurityTokenHandler.DefaultMapInboundClaims = false;   // giữ claim gốc từ MiniSSO
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

// ---- Logging xuyên suốt: Serilog structured, đẩy Elasticsearch (ELK) khi có ELASTIC_URL, kèm CorrelationId ----
var elasticUrl = Environment.GetEnvironmentVariable("ELASTIC_URL");
var logCfg = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("System", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("app", "miniservice")
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] ({CorrelationId}) {Message:lj}{NewLine}{Exception}");
if (!string.IsNullOrWhiteSpace(elasticUrl))
    logCfg = logCfg.WriteTo.OpenSearch(new OpenSearchSinkOptions(new Uri(elasticUrl))
    {
        AutoRegisterTemplate = false,   // Bonsai chặn PUT template; index tự tạo (tên khớp whitelist *events*)
        IndexFormat = "fleet-events-{0:yyyy.MM.dd}",
        BatchPostingLimit = 20,
        Period = TimeSpan.FromSeconds(3),
        ModifyConnectionSettings = c =>
        {
            var user = Environment.GetEnvironmentVariable("ELASTIC_USER");
            var pass = Environment.GetEnvironmentVariable("ELASTIC_PASS");
            return string.IsNullOrEmpty(user) ? c : c.BasicAuthentication(user, pass);
        }
    });
Log.Logger = logCfg.CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();
builder.WebHost.UseUrls($"http://0.0.0.0:{Environment.GetEnvironmentVariable("PORT") ?? "8080"}");

var conn = Environment.GetEnvironmentVariable("CONNECTION_STRING")
    ?? Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=miniservice.db";
var usePostgres = DbUtil.IsPostgres(conn);
builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (usePostgres) o.UseNpgsql(DbUtil.ToNpgsql(conn));
    else o.UseSqlite(conn);
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddScoped<IServiceExportService, ServiceExportService>();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<ICache, RedisCache>();          // Redis cache (mềm, fallback no-op)
builder.Services.AddScoped<IIntegrationService, IntegrationService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IRoService, RoService>();
builder.Services.AddScoped<ISerCustomerCarService, SerCustomerCarService>();
builder.Services.AddScoped<ISerRoCanonicalService, SerRoCanonicalService>();
builder.Services.AddScoped<ISerMstPartService, SerMstPartService>();
builder.Services.AddScoped<ISerInvQuoteService, SerInvQuoteService>();
builder.Services.AddScoped<ISerInvStockOutService, SerInvStockOutService>();
builder.Services.AddScoped<ISerInsuranceService, SerInsuranceService>();
builder.Services.AddScoped<ISerOrderPartService, SerOrderPartService>();
builder.Services.AddScoped<ISerROWarrantyReportDealerService, SerROWarrantyReportDealerService>();
builder.Services.AddScoped<ISerInvStockInService, SerInvStockInService>();
builder.Services.AddScoped<ISerOrderComplainService, SerOrderComplainService>();
builder.Services.AddScoped<ISerAppService, SerAppService>();
builder.Services.AddScoped<ISerTechnicalLibraryService, SerTechnicalLibraryService>();
builder.Services.AddScoped<ISerCampaignMarketingService, SerCampaignMarketingService>();
builder.Services.AddScoped<ISerROWarrantyReportNPPService, SerROWarrantyReportNPPService>();
builder.Services.AddScoped<ISerCampaignService, SerCampaignService>();
builder.Services.AddScoped<ISerMstServiceService, SerMstServiceService>();
builder.Services.AddScoped<ISerMstSupplierService, SerMstSupplierService>();
builder.Services.AddScoped<IBtlBulletinService, BtlBulletinService>();
builder.Services.AddScoped<ISerSupplierPaymentService, SerSupplierPaymentService>();
// Wave 6 services
builder.Services.AddScoped<IBtlBulletinDealerService, BtlBulletinDealerService>();
builder.Services.AddScoped<ICarWarrantyInformationService, CarWarrantyInformationService>();
builder.Services.AddScoped<IDealerHistoryShareMngService, DealerHistoryShareMngService>();
builder.Services.AddScoped<IDlrPDIRequestService, DlrPDIRequestService>();
builder.Services.AddScoped<IMstBOMService, MstBOMService>();
builder.Services.AddScoped<IMstCalendarService, MstCalendarService>();
builder.Services.AddScoped<IMstCompartmentService, MstCompartmentService>();
builder.Services.AddScoped<IROSearchInfoService, ROSearchInfoService>();
// Wave 7 services
builder.Services.AddScoped<IDlrMstDealerContractFormPrintService, DlrMstDealerContractFormPrintService>();
builder.Services.AddScoped<IFileSvFileService, FileSvFileService>();
builder.Services.AddScoped<IJDPMstJDPowerTermService, JDPMstJDPowerTermService>();
builder.Services.AddScoped<IMapSGSOService, MapSGSOService>();
builder.Services.AddScoped<IMapSGSUService, MapSGSUService>();
builder.Services.AddScoped<IMstCarModelStdService, MstCarModelStdService>();
builder.Services.AddScoped<IMstDealerBankAccountService, MstDealerBankAccountService>();
builder.Services.AddScoped<IMstDealerService, MstDealerService>();
// Wave 8 services
builder.Services.AddScoped<IMstDealerTargetTypeService, MstDealerTargetTypeService>();
builder.Services.AddScoped<IMstDealerTargetService, MstDealerTargetService>();
builder.Services.AddScoped<IMstDeliveryLocationService, MstDeliveryLocationService>();
builder.Services.AddScoped<IMstDistrictService, MstDistrictService>();
builder.Services.AddScoped<IMstParamService, MstParamService>();
builder.Services.AddScoped<IMstPlateColorService, MstPlateColorService>();
builder.Services.AddScoped<IMstProvinceService, MstProvinceService>();
builder.Services.AddScoped<IMstStaffService, MstStaffService>();
// Wave 9 services
builder.Services.AddScoped<IMstDeliveryFormService, MstDeliveryFormService>();
builder.Services.AddScoped<IMstOrderComplainImageTypeService, MstOrderComplainImageTypeService>();
builder.Services.AddScoped<IMstOrderComplainTypeService, MstOrderComplainTypeService>();
builder.Services.AddScoped<IMstVINModelOrginalService, MstVINModelOrginalService>();
builder.Services.AddScoped<IMstSerAppTypeService, MstSerAppTypeService>();
builder.Services.AddScoped<INPPSearchCarService, NPPSearchCarService>();
builder.Services.AddScoped<IOSHCCService, OSHCCService>();
builder.Services.AddScoped<IReqPartPriceService, ReqPartPriceService>();
// Wave 10 services
builder.Services.AddScoped<ISerCavityService, SerCavityService>();
builder.Services.AddScoped<ISerEngineerService, SerEngineerService>();
builder.Services.AddScoped<ISerGroupRepairService, SerGroupRepairService>();
builder.Services.AddScoped<ISerMstServiceTypeService, SerMstServiceTypeService>();
builder.Services.AddScoped<ISerMstPartGroupService, SerMstPartGroupService>();
builder.Services.AddScoped<ISerMstPartTypeService, SerMstPartTypeService>();
builder.Services.AddScoped<ISerMstROComplaintDiagnosticErrorService, SerMstROComplaintDiagnosticErrorService>();
builder.Services.AddScoped<ISerMstLocationService, SerMstLocationService>();
// Wave 11 services
builder.Services.AddScoped<ISerMstTradeMarkService, SerMstTradeMarkService>();
builder.Services.AddScoped<ISerMstModelService, SerMstModelService>();
builder.Services.AddScoped<ISerMstCustomerTypeService, SerMstCustomerTypeService>();
builder.Services.AddScoped<ISerMstCusServiceFactorService, SerMstCusServiceFactorService>();
builder.Services.AddScoped<ISerMstROMaintanceSettingService, SerMstROMaintanceSettingService>();
builder.Services.AddScoped<ISerMstROWarrantyTypeService, SerMstROWarrantyTypeService>();
builder.Services.AddScoped<ISerMstROWarrantyPhotoTypeService, SerMstROWarrantyPhotoTypeService>();
builder.Services.AddScoped<ISerMstROWarrantyWorkService, SerMstROWarrantyWorkService>();
// Wave 12 services
builder.Services.AddScoped<ISerInvStockService, SerInvStockService>();
builder.Services.AddScoped<ISerInvPartPriceService, SerInvPartPriceService>();
builder.Services.AddScoped<ISerInvStockOutOrderService, SerInvStockOutOrderService>();
builder.Services.AddScoped<ISerInvStockAdjService, SerInvStockAdjService>();
builder.Services.AddScoped<ISerServicePackageService, SerServicePackageService>();
builder.Services.AddScoped<ISerInsuranceContractService, SerInsuranceContractService>();
builder.Services.AddScoped<ISerCustomerGroupService, SerCustomerGroupService>();
builder.Services.AddScoped<ISerAssignmentWorkService, SerAssignmentWorkService>();
// Wave 13 services
builder.Services.AddScoped<ISerCusDebitPaymentService, SerCusDebitPaymentService>();
builder.Services.AddScoped<ISerInsuranceDebitPaymentService, SerInsuranceDebitPaymentService>();
builder.Services.AddScoped<ISerSupplierDebitPaymentService, SerSupplierDebitPaymentService>();
builder.Services.AddScoped<ISerPaymentService, SerPaymentService>();
builder.Services.AddScoped<ITSTMstPartTypeService, TSTMstPartTypeService>();
builder.Services.AddScoped<ITSTMstPartGroupService, TSTMstPartGroupService>();
builder.Services.AddScoped<ITSTMstPartService, TSTMstPartService>();
builder.Services.AddScoped<ITSTMstExchangeUnitService, TSTMstExchangeUnitService>();
// Wave 14 services
builder.Services.AddScoped<ISerCustomerCare24hService, SerCustomerCare24hService>();
builder.Services.AddScoped<ISerCustomerCare72hService, SerCustomerCare72hService>();
builder.Services.AddScoped<ISerCustomerCareBthService, SerCustomerCareBthService>();
builder.Services.AddScoped<ISerCustomerCareMaceService, SerCustomerCareMaceService>();
builder.Services.AddScoped<ISerMstFilePathVideoService, SerMstFilePathVideoService>();
builder.Services.AddScoped<ISerMstModelAudImageService, SerMstModelAudImageService>();
builder.Services.AddScoped<ISerReceptionFService, SerReceptionFService>();
builder.Services.AddScoped<ISerCarUpdateWarrantyDateService, SerCarUpdateWarrantyDateService>();
builder.Services.AddScoped<ISerPartOOService, SerPartOOService>();
builder.Services.AddScoped<ISerMstPartSPService, SerMstPartSPService>();
builder.Services.AddScoped<ISPSharePartService, SPSharePartService>();
builder.Services.AddScoped<ISerMSTROWarrantyTypePhotoTypeService, SerMSTROWarrantyTypePhotoTypeService>();
// Wave 15 services
builder.Services.AddScoped<IDashboardCanonicalService, DashboardCanonicalService>();
builder.Services.AddScoped<ISearchROService, SearchROService>();
builder.Services.AddScoped<ISearchRONPPService, SearchRONPPService>();
builder.Services.AddScoped<IServiceStatusService, ServiceStatusService>();
builder.Services.AddScoped<IStatusServiceAdminService, StatusServiceAdminService>();
builder.Services.AddScoped<ISerROHistoryService, SerROHistoryService>();
builder.Services.AddScoped<ISerInvStockOutOrderServiceService, SerInvStockOutOrderServiceService>();
builder.Services.AddScoped<ISerInvStockOutOrderStockOutService, SerInvStockOutOrderStockOutService>();
builder.Services.AddScoped<ISupportDealerService, SupportDealerService>();
builder.Services.AddScoped<ISupportNPPService, SupportNPPService>();
builder.Services.AddScoped<ITSTPartService, TSTPartService>();
builder.Services.AddScoped<ISerCustomerCarCanonicalService, SerCustomerCarCanonicalService>();
// Wave 16 services (FINAL-A: RepairOrder + SerROWarrantyReportHTCRLU / HTCRLUU / HTMV)
builder.Services.AddScoped<IRepairOrderPrintService, RepairOrderPrintService>();
builder.Services.AddScoped<ISerROWarrantyReportHTCRLUService, SerROWarrantyReportHTCRLUService>();
builder.Services.AddScoped<ISerROWarrantyReportHTCRLUUService, SerROWarrantyReportHTCRLUUService>();
builder.Services.AddScoped<ISerROWarrantyReportHTMVService, SerROWarrantyReportHTMVService>();
// Turbo-B Report waves 1..4
builder.Services.AddTurboBWave1Reports();
builder.Services.AddTurboBWave2Reports();
builder.Services.AddTurboBWave3Reports();
builder.Services.AddTurboBWave4Reports();
builder.Services.AddScoped<IWorkshopBiService, WorkshopBiService>();
builder.Services.AddScoped<ISerInvStockBalanceService, SerInvStockBalanceService>();
builder.Services.AddScoped<IServiceWsParityService, ServiceWsParityService>();
builder.Services.AddMiniServiceVinaPlatform(conn);
// SSO chung: tin token MiniSSO (OIDC RS256).
var ssoAuthority = Environment.GetEnvironmentVariable("SSO_AUTHORITY")
    ?? throw new InvalidOperationException("Missing required environment variable SSO_AUTHORITY (MiniSSO base URL).");
var ssoClientSecret = Environment.GetEnvironmentVariable("SSO_CLIENT_SECRET");
if (string.IsNullOrWhiteSpace(ssoClientSecret))
{
    // Không còn secret cứng: thiếu SSO_CLIENT_SECRET thì dùng secret ngẫu nhiên theo tiến trình (luồng password-legacy sẽ không khớp).
    ssoClientSecret = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
    Log.Warning("SSO_CLIENT_SECRET chưa được cấu hình — dùng secret ngẫu nhiên tạm thời.");
}
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.Authority = ssoAuthority;
    o.RequireHttpsMetadata = ssoAuthority.StartsWith("https");
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = ssoAuthority,
        ValidateAudience = false, ValidateLifetime = true, NameClaimType = "name", RoleClaimType = "role"
    };
    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            if (string.IsNullOrEmpty(ctx.Token) && ctx.Request.Cookies.TryGetValue("vc_access_token", out var cookieToken))
                ctx.Token = cookieToken;
            return Task.CompletedTask;
        },
        OnTokenValidated = ctx =>
        {
            MiniService.Services.DealerClaim.AddFromTenant(ctx.Principal);
            return Task.CompletedTask;
        }
    };
});
// P0-1: mặc định KHÓA mọi endpoint (controller + minimal API + platform). Chỉ mở: health, /api/v1/auth/*, /api/auth/*,
// và mọi đường dẫn ngoài /api (static files / SPA fallback). Endpoint có [AllowAnonymous] vẫn được tôn trọng.
static bool IsPublicPath(PathString p) =>
    !p.StartsWithSegments("/api")
    || p.StartsWithSegments("/api/v1/auth") || p.StartsWithSegments("/api/auth")
    || p.StartsWithSegments("/health") || p.StartsWithSegments("/healthz");
var lockedPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
    .RequireAssertion(ctx =>
    {
        var http = ctx.Resource switch
        {
            HttpContext h => h,
            Microsoft.AspNetCore.Mvc.Filters.AuthorizationFilterContext f => f.HttpContext,
            _ => null
        };
        if (http != null && IsPublicPath(http.Request.Path)) return true;
        return ctx.User.Identity?.IsAuthenticated == true;
    })
    .Build();
builder.Services.AddAuthorization(o =>
{
    o.FallbackPolicy = lockedPolicy;
});
builder.Services.AddControllers(o =>
{
    o.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter(lockedPolicy));
    o.Filters.Add(new CsvFileFilter());
});
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
});
builder.Services.AddEndpointsApiExplorer();                  // Swagger/OpenAPI
builder.Services.AddSwaggerGen(c => c.SwaggerDoc("v1", new() { Title = "MiniService API", Version = "v1", Description = "Car Service (RO) — API-first cho SPA + tích hợp HĐĐT" }));

var app = builder.Build();

static async Task InitializeDatabaseAsync(IServiceProvider services, Microsoft.Extensions.Logging.ILogger logger, string conn)
{
    await using var startupLock = await VinaCore.Core.Data.VinaSafeMigrator.LockStartupAsync(conn, "miniservice");
    using var scope = services.CreateScope();
    await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    logger.LogInformation("Khởi tạo cơ sở dữ liệu MiniService hoàn tất.");
}

if (usePostgres && !app.Environment.IsEnvironment("Testing"))
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        _ = Task.Run(async () =>
        {
            for (var attempt = 1; attempt <= 2; attempt++)
            {
                try
                {
                    await InitializeDatabaseAsync(app.Services, app.Logger, conn);
                    return;
                }
                catch (Exception ex)
                {
                    app.Logger.LogError(ex, "Lỗi khi seed dữ liệu PostgreSQL trên nền (lần {Attempt}/2).", attempt);
                    if (attempt < 2)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(3));
                    }
                }
            }
        });
    });
}
else
{
    await InitializeDatabaseAsync(app.Services, app.Logger, conn);
}

app.UseForwardedHeaders();
app.UseMiddleware<CorrelationMiddleware>();   // gán/đọc X-Correlation-Id trước tiên
app.UseSerilogRequestLogging(o => o.GetLevel = (ctx, _, ex) =>   // bỏ log /healthz (Render health-check spam Bonsai)
    ex != null || ctx.Response.StatusCode >= 500 ? Serilog.Events.LogEventLevel.Error
    : ctx.Request.Path.StartsWithSegments("/healthz") ? Serilog.Events.LogEventLevel.Verbose
    : Serilog.Events.LogEventLevel.Information);

app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.Equals("/index.html", StringComparison.OrdinalIgnoreCase))
    {
        ctx.Response.Redirect("/" + ctx.Request.QueryString.Value, permanent: true);
        return;
    }
    await next();
});
app.UseDefaultFiles();   // wwwroot/index.html = SPA client-side là trang chính "/"
app.UseStaticFiles();

app.UseSwagger();
app.UseSwaggerUI(c => { c.SwaggerEndpoint("/swagger/v1/swagger.json", "MiniService API v1"); c.RoutePrefix = "swagger"; });

app.UseVinaSsoSilentRefresh();
app.UseAuthentication();
app.UseAuthorization();
app.Use(MiniService.Services.AccountGate.InvokeAsync);
app.Use((ctx, next) =>
{
    // Một trang tối đa 5000 dòng (mức xuất file), để một lần gọi không kéo cả bảng.
    if (int.TryParse(ctx.Request.Query["ft_PageSize"], out var size) && size > 5000)
        ctx.Request.Query = new QueryCollection(new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>(ctx.Request.Query, StringComparer.OrdinalIgnoreCase) { ["ft_PageSize"] = "5000" });
    return next(ctx);
});
app.Use(async (ctx, next) =>
{
    if (DealerClaim.Scope(ctx.User) != null && DealerClaim.IsHqOnly(ctx.Request.Method, ctx.Request.Path.Value ?? ""))
    {
        ctx.Response.StatusCode = 403;
        await ctx.Response.WriteAsJsonAsync(new { ok = false, errorCode = "HQ_ONLY", error = "Chức năng này chỉ dành cho Hãng.", message = "Chức năng này chỉ dành cho Hãng." });
        return;
    }
    try { await next(); }
    catch (DealerScopeException ex) when (!ctx.Response.HasStarted)
    {
        ctx.Response.Clear();
        ctx.Response.StatusCode = 403;
        await ctx.Response.WriteAsJsonAsync(new { ok = false, error = "DEALER_FORBIDDEN", message = ex.Message });
    }
    catch (DbUpdateConcurrencyException) when (!ctx.Response.HasStarted)
    {
        const string msg = "Dữ liệu vừa được người khác cập nhật, vui lòng tải lại rồi thao tác tiếp.";
        ctx.Response.Clear();
        ctx.Response.StatusCode = 409;
        await ctx.Response.WriteAsJsonAsync(new { ok = false, errorCode = "CONFLICT", error = msg, message = msg });
    }
});

app.MapVinaSsoAuthEndpoints(o =>
{
    o.Authority = ssoAuthority;
    o.LegacyPasswordClientSecret = ssoClientSecret;
});

_ = ReportLicenseAsync(ssoAuthority, "miniservice");

// SSO chung: endpoint xác thực bằng token MiniSSO.
app.MapGet("/api/whoami", (ClaimsPrincipal u) => Results.Ok(new
{
    app = "miniservice",
    sub = u.FindFirst("sub")?.Value, name = u.Identity?.Name ?? u.FindFirst("name")?.Value,
    email = u.FindFirst("email")?.Value, tenant = u.FindFirst("tenant")?.Value,
    roles = u.FindAll("role").Select(c => c.Value)
})).RequireAuthorization();

app.Use(async (ctx, next) =>
{
    if (!ctx.Request.Path.StartsWithSegments("/healthz"))
    {
        var key = ctx.Request.Headers["X-Api-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) ctx.Request.Cookies.TryGetValue(TenantContext.CookieName, out key);
        if (!string.IsNullOrWhiteSpace(key))
        {
            using var lookup = app.Services.CreateScope();
            var ldb = lookup.ServiceProvider.GetRequiredService<AppDbContext>();
            var org = await ldb.Orgs.AsNoTracking().FirstOrDefaultAsync(o => o.ApiKey == key);
            if (org == null)
            {
                ctx.Response.StatusCode = 401;
                await ctx.Response.WriteAsJsonAsync(new { error = "INVALID_API_KEY", message = "Khóa tổ chức không hợp lệ." });
                return;
            }
            ctx.RequestServices.GetRequiredService<ITenantContext>().OrgId = org.Id;
        }
    }
    await next();
});

app.MapGet("/healthz", () => "ok").AllowAnonymous();
app.MapGet("/health", () => "ok").AllowAnonymous();

// API tra cứu trạng thái RO (KH/đại lý tra qua biển số)
app.MapGet("/api/ro", async (string? plate, IRoService svc) =>
{
    var ros = await svc.ROsAsync(null, plate);
    return Results.Ok(ros.Select(r => new
    {
        r.Code, plate = r.Car.Plate, model = r.Car.Model, status = Ui.Status(r.Status).text,
        statusCode = Ui.Status(r.Status).code, total = r.Total, technician = r.Technician, createdAt = r.CreatedAt
    }));
}).RequireAuthorization();

// Nhập KH thật từ DB dự án chính (CarService.Ser_Customer). Cần X-Api-Key (tenant).
app.MapPost("/api/import/customers", async (List<ImportCustomerDto> items, AppDbContext db) =>
{
    if (items == null || items.Count == 0) return Results.BadRequest(new { error = "Danh sách rỗng." });
    int added = 0, skipped = 0;
    var next = int.Parse((await OrgUnique.NextCustomerCodeAsync(db))[2..]);
    var codes = (await db.Customers.IgnoreQueryFilters().Where(c => c.OrgId == db.CurrentOrgId).Select(c => c.Code).ToListAsync()).ToHashSet();
    var existing = await db.Customers.AsNoTracking().Select(c => c.Phone).ToListAsync();
    var seen = new HashSet<string>(existing.Where(p => p != null)!);
    var errors = new List<string>();
    var row = 0;
    foreach (var it in items)
    {
        row++;
        void Skip(string why) { skipped++; errors.Add($"Dòng {row}: {why}"); }
        if (string.IsNullOrWhiteSpace(it.Name)) { Skip("thiếu tên khách hàng."); continue; }
        if (!string.IsNullOrWhiteSpace(it.Phone) && !seen.Add(it.Phone)) { Skip($"số điện thoại {it.Phone} đã có."); continue; }
        var dealer = db.ScopeDealer ?? it.DealerCode?.Trim();
        var code = $"{dealer}-{it.Phone}";
        if (string.IsNullOrWhiteSpace(dealer) || string.IsNullOrWhiteSpace(it.Phone) || !codes.Add(code)) code = $"KH{next++:D5}";
        db.Customers.Add(new Customer
        {
            Code = code,
            Name = it.Name.Trim(), Phone = it.Phone, Email = it.Email,
            Address = it.Address, TaxCode = it.TaxCode, DealerCode = dealer
        });
        added++;
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { added, skipped, total = items.Count, errors });
}).RequireAuthorization();

// Nhập xe + chủ xe thật từ CarService.Ser_Car (kèm tạo/khớp khách theo SĐT).
app.MapPost("/api/import/cars", async (List<ImportCarDto> items, AppDbContext db) =>
{
    if (items == null || items.Count == 0) return Results.BadRequest(new { error = "Danh sách rỗng." });
    var res = await BulkImportService.ImportCarsAsync(items, db);
    return Results.Ok(new { cars = res.Cars, customersAdded = res.CustomersAdded, skipped = res.Skipped, total = res.Total, errors = res.Errors });
}).RequireAuthorization();

// Nhập RO thật từ Ser_RO (khớp/ tạo xe+khách theo biển số; 1 dòng tổng chi phí; trạng thái = Đã giao).
app.MapPost("/api/import/ros", async (List<ImportRoDto> items, AppDbContext db) =>
{
    if (items == null || items.Count == 0) return Results.BadRequest(new { error = "Danh sách rỗng." });
    int ros = 0, skipped = 0;
    var carByPlate = await db.Cars.AsNoTracking().ToDictionaryAsync(c => c.Plate, c => c);
    var custByPhone = (await db.Customers.AsNoTracking().Where(c => c.Phone != null).ToListAsync()).GroupBy(c => c.Phone!).ToDictionary(g => g.Key, g => g.First().Id);
    var existingCodes = (await db.ROs.IgnoreQueryFilters().AsNoTracking().Select(r => r.Code).ToListAsync()).ToHashSet();
    var errors = new List<string>();
    var row = 0;
    foreach (var it in items)
    {
        row++;
        void Skip(string why) { skipped++; errors.Add($"Dòng {row}: {why}"); }
        if (string.IsNullOrWhiteSpace(it.RoNo) || string.IsNullOrWhiteSpace(it.Plate)) { Skip("thiếu số lệnh hoặc biển số."); continue; }
        if (it.Total < 0) { Skip($"lệnh {it.RoNo} có số tiền âm."); continue; }
        if (it.CreatedAt != default && (it.CreatedAt > DateTime.Now.AddDays(1) || it.CreatedAt.Year < 1990)) { Skip($"lệnh {it.RoNo} có ngày không hợp lệ ({it.CreatedAt:dd/MM/yyyy})."); continue; }
        if (!existingCodes.Add(it.RoNo.Trim())) { Skip($"số lệnh {it.RoNo} đã có."); continue; }
        // khách
        int custId;
        if (!string.IsNullOrWhiteSpace(it.OwnerPhone) && custByPhone.TryGetValue(it.OwnerPhone, out var cid)) custId = cid;
        else { var cus = new Customer { Code = "KH-" + (it.OwnerPhone ?? Guid.NewGuid().ToString("N")[..6]), Name = it.OwnerName ?? "Khách", Phone = it.OwnerPhone, DealerCode = it.DealerCode }; db.Customers.Add(cus); await db.SaveChangesAsync(); custId = cus.Id; if (it.OwnerPhone != null) custByPhone[it.OwnerPhone] = custId; }
        // xe
        if (!carByPlate.TryGetValue(it.Plate.Trim(), out var car))
        { car = new Car { Plate = it.Plate.Trim(), Model = it.Model ?? "", CustomerId = custId }; db.Cars.Add(car); await db.SaveChangesAsync(); carByPlate[car.Plate] = car; }
        var ro = new RepairOrder
        {
            Code = it.RoNo.Trim(), CarId = car.Id, CustomerId = car.CustomerId, Status = ROStatus.Finished,
            DealerCode = it.DealerCode, CreatedBy = "import", CreatedAt = it.CreatedAt == default ? DateTime.Now : it.CreatedAt, FinishedAt = it.CreatedAt == default ? DateTime.Now : it.CreatedAt,
            Lines = it.Total > 0 ? new() { new RepairLine { Type = LineType.Labor, Name = "Chi phí dịch vụ (nhập từ CarService)", Quantity = 1, UnitPrice = it.Total } } : new()
        };
        db.ROs.Add(ro); ros++;
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { ros, skipped, total = items.Count, errors });
}).RequireAuthorization();

app.MapPost("/api/orgs/register", async (RegisterOrgDto dto, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Name)) return Results.BadRequest(new { error = "Cần Name." });
    var org = new Org { Name = dto.Name.Trim(), ApiKey = "svc_" + Guid.NewGuid().ToString("N") };
    db.Orgs.Add(org); await db.SaveChangesAsync();
    return Results.Ok(new { orgId = org.Id, apiKey = org.ApiKey });
}).RequireAuthorization(p => p.RequireRole("Admin", "SuperAdmin"));

app.MapControllers();   // API v1 ([ApiController]) cho SPA — khóa bởi FallbackPolicy + AuthorizeFilter
app.MapExportEndpoints();
app.MapRecallCampaignEndpoints();
app.MapBayGanttWarrantyEndpoints();
app.UseVinaCorePlatform();
app.Map("/api/{**rest}", () => Results.Json(new { ok = false, error = "NOT_FOUND", message = "Không có đường dẫn API này." }, statusCode: 404)).AllowAnonymous();
app.MapFallbackToFile("index.html").AllowAnonymous();   // SPA shell công khai

// Bản quyền: tự báo cáo về MiniSSO khi khởi động (công khai, fire-and-forget, không chặn app nếu MiniSSO offline).
async Task ReportLicenseAsync(string ssoAuthority, string appSlug)
{
    try
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        var licenseKey = Environment.GetEnvironmentVariable("LICENSE_KEY") ?? "FLEET-DEFAULT-2026";
        var instanceHost = Environment.GetEnvironmentVariable("RENDER_EXTERNAL_HOSTNAME") ?? Environment.MachineName;
        var payload = JsonSerializer.Serialize(new { licenseKey, appSlug, instanceHost });
        using var resp = await http.PostAsync($"{ssoAuthority}/api/v1/license/check", new StringContent(payload, System.Text.Encoding.UTF8, "application/json"));
        var body = await resp.Content.ReadAsStringAsync();
        Log.Information("License check {App}: {Body}", appSlug, body);
    }
    catch (Exception ex) { Log.Warning("License check {App} thất bại (bỏ qua, không chặn app): {Msg}", appSlug, ex.Message); }
}

try { Log.Information("MiniService khởi động (Redis={Redis}, Elastic={Elastic})", !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("REDIS_URL")), !string.IsNullOrEmpty(elasticUrl)); app.Run(); }
finally { Log.CloseAndFlush(); }

record RegisterOrgDto(string Name);
record ImportCustomerDto(string? Name, string? Phone, string? Email, string? Address, string? TaxCode, string? DealerCode);
record ImportRoDto(string? RoNo, string? Plate, string? Model, string? OwnerName, string? OwnerPhone, decimal Total, DateTime CreatedAt, string? DealerCode = null);

public partial class Program { }
