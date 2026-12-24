using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using MiniService.Services;
using VinaCore.Core;
using VinaCore.Core.Media;
using Xunit;

namespace MiniService.Tests;

/// <summary>Kho ảnh dùng chung: ảnh phải còn sau khi container dựng lại, và mọi lỗi phải nói rõ cho người dùng.</summary>
public sealed class MediaVaultTests : IDisposable
{
    private const string Prefix = "/api/v1/vina-media";
    private static readonly byte[] Png = VinaStarterMediaGenerator.GenerateVinaCoreBrandPng(64, 36);
    private readonly string _root = Directory.CreateTempSubdirectory("msv_media_").FullName;
    private string Db => $"Data Source={Path.Combine(_root, "app.db")}";

    static MediaVaultTests() => Environment.SetEnvironmentVariable("CLOUDFLARE_R2_DISABLED", "1");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_root, recursive: true);
    }

    private VinaMediaVaultStore Store(string disk) => new(Path.Combine(_root, disk), "Test", Db);

    [Fact]
    public async Task Anh_con_nguyen_khi_container_dung_lai_voi_o_dia_trong()
    {
        await using var before = Store("disk1");
        var saved = await before.SaveUploadAsync(Prefix, "xe.png", null, "image/png", "image", Png, "a@x.vn", "org1");

        await using var after = Store("disk2");
        Assert.Contains(await after.ListAsync(Prefix, orgId: "org1"), i => i.Id == saved.Id);
        var (_, _, path, bytes) = await after.GetFileForStreamingAsync(saved.Id);
        Assert.Equal(Png, bytes ?? await File.ReadAllBytesAsync(path!));
    }

    [Fact]
    public async Task R2_tat_thi_tep_qua_2MB_bao_loi_ro_va_khong_ghi_so()
    {
        await using var store = Store("disk");
        var ex = await Assert.ThrowsAsync<VinaMediaStorageException>(() =>
            store.SaveUploadAsync(Prefix, "to.png", null, "image/png", "image", new byte[3 * 1024 * 1024], "a@x.vn", "org1"));
        Assert.Contains("2 MB", ex.Message);
        Assert.DoesNotContain(await store.ListAsync(Prefix, orgId: "org1"), i => i.FileName == "to.png");
    }

    [Theory]
    [InlineData("""{"seeded":true,"items":[{"id":"vm-cu","title":"Ảnh cũ","fileName":"cu.png","contentType":"image/png","mediaType":"image","sizeBytes":9,"url":"","uploadedBy":"a@x.vn","createdAtUtc":"2026-01-02T03:04:05+00:00","source":"local","storageFileName":"vm-cu.png"}]}""")]
    [InlineData("""{"seeded":true,"items":[{"id":"vm-cu","tit""")] // sổ bị cắt giữa chừng
    public async Task So_tep_cu_duoc_chuyen_vao_co_so_du_lieu_ke_ca_khi_hong(string manifest)
    {
        var disk = Path.Combine(_root, "disk");
        Directory.CreateDirectory(Path.Combine(disk, "files"));
        await File.WriteAllBytesAsync(Path.Combine(disk, "files", "vm-cu.png"), Png);
        await File.WriteAllTextAsync(Path.Combine(disk, "manifest.json"), manifest);
        await using (var store = Store("disk")) Assert.Contains(await store.ListAsync(Prefix, orgId: "org1"), i => i.Id == "vm-cu");

        await using var fresh = Store("disk-moi");
        var (_, _, path, _) = await fresh.GetFileForStreamingAsync("vm-cu");
        Assert.Equal(Png, await File.ReadAllBytesAsync(path!));
    }

    [Fact]
    public async Task Xoa_het_roi_khoi_dong_lai_thi_tep_mau_khong_song_lai()
    {
        await using (var store = Store("disk"))
            foreach (var i in await store.ListAsync(Prefix)) await store.DeleteAsync(i.Id, "x", isAdmin: true);
        await using var again = Store("disk");
        Assert.Empty(await again.ListAsync(Prefix));
    }

    [Fact]
    public async Task O_dia_khong_ghi_duoc_thi_dung_thu_muc_tam()
    {
        var file = Path.Combine(_root, "la-tep");
        await File.WriteAllTextAsync(file, "x");
        await using var store = new VinaMediaVaultStore(Path.Combine(file, "con"), "Test", Db);
        Assert.StartsWith(Path.GetTempPath(), store.StorageDirectory);
        var saved = await store.SaveUploadAsync(Prefix, "a.png", null, "image/png", "image", Png, "a@x.vn", "org1");
        Assert.NotNull((await store.GetFileForStreamingAsync(saved.Id)).LocalFilePath);
    }

    public static TheoryData<string, byte[], bool> Uploads => new()
    {
        { "a.png", Png, true },
        { "a.jpg", Png, true },
        { "a.svg", "<svg xmlns='http://www.w3.org/2000/svg'><rect/></svg>"u8.ToArray(), true },
        { "a.png", "chữ thường đổi đuôi"u8.ToArray(), false },
        { "a.pdf", Png, false },
        { "a.exe", Png, false },
        { "a.svg", "<svg><rect onclick='x()'/></svg>"u8.ToArray(), false },
        { "a.svg", "<svg onload ='x()'/>"u8.ToArray(), false },
        { "a.svg", "<svg><a href='java&#115;cript:x()'/></svg>"u8.ToArray(), false },
        { "a.svg", "<svg><foreignObject><iframe/></foreignObject></svg>"u8.ToArray(), false },
    };

    [Theory, MemberData(nameof(Uploads))]
    public void Noi_dung_tep_quyet_dinh_nhan_hay_khong(string name, byte[] bytes, bool ok) =>
        Assert.Equal(ok, VinaMediaVaultStore.ValidateUpload(name, null, bytes).Valid);

    [Fact]
    public void Anh_heic_bao_cach_xu_ly() =>
        Assert.Contains("JPG", VinaMediaVaultStore.ValidateUpload("a.heic", null, [0, 0, 0, 24, .. "ftypheic"u8, 0, 0, 0, 0]).Error);

    [Fact]
    public async Task Qua_http_ten_tieng_Viet_mo_duoc_va_to_chuc_khac_khong_thay()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton(new VinaCoreOptions
        {
            ConnectionString = Db, SystemCode = "Test", MediaStorageDir = Path.Combine(_root, "disk"), RequireLoginForMediaFiles = true,
            CanAccessMediaBundle = (http, _, write) => !write || http.User.IsInRole("Hang")
        });
        await using var app = builder.Build();
        app.Use((ctx, next) =>
        {
            if (ctx.Request.Headers["X-Test-Org"].FirstOrDefault() is { } org)
                ctx.User = new ClaimsPrincipal(new ClaimsIdentity([new("tenant", org), new("email", org + "@x.vn"), new(ClaimTypes.Role, org == "a" ? "Hang" : "DaiLy")], "test"));
            return next();
        });
        app.MapVinaMediaVault();
        await app.StartAsync();
        var http = new HttpClient { BaseAddress = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First()) };

        async Task<HttpResponseMessage> Send(HttpMethod m, string url, string? org, HttpContent? body = null)
        {
            var req = new HttpRequestMessage(m, url) { Content = body };
            if (org is not null) req.Headers.Add("X-Test-Org", org);
            return await http.SendAsync(req);
        }
        static MultipartFormDataContent File(string name, byte[] bytes) => new() { { new ByteArrayContent(bytes), "file", name } };

        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(HttpMethod.Post, Prefix + "/upload", null, File("a.png", Png))).StatusCode);
        var up = await Send(HttpMethod.Post, Prefix + "/upload", "a", File("Ảnh xe hỏng.png", Png));
        Assert.Equal(HttpStatusCode.Created, up.StatusCode);
        var url = (await up.Content.ReadFromJsonAsync<VinaMediaItem>())!.Url;

        var open = await Send(HttpMethod.Get, url, "a");
        Assert.Equal(HttpStatusCode.OK, open.StatusCode);
        Assert.Equal("Ảnh xe hỏng.png", open.Content.Headers.ContentDisposition!.FileNameStar);
        Assert.Contains("sandbox", open.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, url, "b")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(HttpMethod.Get, url, null)).StatusCode);
        Assert.DoesNotContain(url, await (await Send(HttpMethod.Get, Prefix, "b")).Content.ReadAsStringAsync());
        Assert.DoesNotContain(url, await (await Send(HttpMethod.Get, Prefix, null)).Content.ReadAsStringAsync());

        var big = await Send(HttpMethod.Post, Prefix + "/upload", "a", File("to.pdf", [.. "%PDF-1.7"u8, .. new byte[3_000_000]]));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, big.StatusCode);
        Assert.Contains("MEDIA_STORAGE_LIMIT", await big.Content.ReadAsStringAsync());

        var bundle = JsonContent.Create(new VinaMediaBundle(url, null, null));
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, Prefix + "/bundles?key=part:PT-1", "a", bundle)).StatusCode);
        Assert.Contains(url, await (await Send(HttpMethod.Get, Prefix + "/bundles?prefix=part:", "a")).Content.ReadAsStringAsync());
        Assert.DoesNotContain(url, await (await Send(HttpMethod.Get, Prefix + "/bundles?prefix=part:", "b")).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Put, Prefix + "/bundles?key=part:PT-1", "b", JsonContent.Create(new VinaMediaBundle(url, null, null)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Put, Prefix + "/bundles?key=part:PT-1", "a", JsonContent.Create(new VinaMediaBundle("data:image/png;base64,AA", null, null)))).StatusCode);
    }
}

public sealed class SharedPlatformTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("/uploads/ro/1/a.jpg", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("/api/v1/vina-media/file/abc", true)]
    [InlineData("https://a.vn/x.jpg", true)]
    [InlineData("data:image/png;base64,AA", true)]
    public void Ho_so_RO_chi_nhan_anh_that(string? path, bool ok) =>
        Assert.Equal(ok, MiniService.Services.SerRoCanonicalService.IsStoredImage(path));

    [Theory]
    [InlineData(null, "ser-mst-part:VNN001:PT-1", true, true)]
    [InlineData("VNN054", "ser-mst-part:VNN054:PT-1", true, true)]
    [InlineData("VNN054", "ser-mst-part:VNN001:PT-1", false, false)]
    [InlineData("VNN054", "ser-mst-part:PT-1", false, true)]
    [InlineData("VNN054", "ser-mst-part:PT-1", true, false)]
    public void Dai_ly_chi_doi_anh_cua_minh(string? dealer, string key, bool write, bool ok) =>
        Assert.Equal(ok, WorkshopCopilotPlatformExtensions.CanAccessMediaBundle(dealer, key, write));

    [Fact]
    public async Task Luu_bo_loc_trung_ten_la_cap_nhat()
    {
        await using var store = new VinaCore.Core.SavedViews.VinaSavedViewStore("Data Source=:memory:", "Test");
        var first = await store.SaveAsync("a", new(null, "ro", "Xe trễ", "{\"x\":1}", IsPinned: true));
        var again = await store.SaveAsync("a", new(null, "ro", "Xe trễ", "{\"x\":2}"));
        Assert.Equal(first.Id, again.Id);
        var only = Assert.Single(await store.ListAsync("a", null, "ro"));
        Assert.Equal("{\"x\":2}", only.FiltersJson);
        Assert.True(only.IsPinned);
    }

    [Fact]
    public async Task Them_cot_hai_lan_khong_loi_va_khong_mat_du_lieu()
    {
        await using var conn = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        await VinaCore.Core.Data.VinaSafeMigrator.ExecuteDdlAsync(conn, "CREATE TABLE \"T\" (\"Id\" TEXT); INSERT INTO \"T\" VALUES ('1');");
        for (var i = 0; i < 2; i++) await VinaCore.Core.Data.VinaSafeMigrator.EnsureColumnAsync(conn, "T", "OrgId", "TEXT NULL", false);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(\"Id\") FROM \"T\" WHERE \"OrgId\" IS NULL";
        Assert.Equal(1L, await cmd.ExecuteScalarAsync());
        Assert.Null(await VinaCore.Core.Data.VinaSafeMigrator.LockStartupAsync("Data Source=:memory:", "test"));
    }

    [Fact]
    public void Khong_ky_su_kien_bang_khoa_cong_khai_khi_thieu_cau_hinh()
    {
        if (Environment.GetEnvironmentVariable(VinaCore.Core.Mesh.VinaEventMeshHeaders.SecretEnvVar) is not null) return;
        Assert.NotEqual(VinaCore.Core.Mesh.VinaEventMeshHeaders.DefaultDevSecret, VinaCore.Core.Mesh.VinaEventMeshCrypto.ResolveSigningSecret());
    }
}
