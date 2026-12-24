using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>Báo cáo bảo hành: đòi đúng dòng trên lệnh, gửi phải có bằng chứng, mỗi hồ sơ gửi hãng một lần.</summary>
public class WarrantyReportRulesTests
{
    private static AppDbContext Open(SqliteConnection keep) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(keep.ConnectionString).Options, new TenantContext());

    private static async Task<(SqliteConnection keep, int roId)> SeedAsync()
    {
        var keep = new SqliteConnection($"DataSource=file:{Guid.NewGuid():N}?mode=memory&cache=shared");
        await keep.OpenAsync();
        await using var db = Open(keep);
        await Seeder.SeedAsync(db);
        var car = await db.Cars.FirstAsync();
        var ro = new RepairOrder
        {
            Code = "RO-BH-1", CustomerId = car.CustomerId, CarId = car.Id, PlateNo = car.Plate, FrameNo = "RLHFE999888777666",
            Status = ROStatus.Finished, DealerCode = "VNN054",
            Lines =
            [
                new RepairLine { Type = LineType.Labor, Name = "Thay hộp số", SerId = "S-DAT", ItemCode = "S-DAT", Quantity = 1, Factor = 1, UnitPrice = 5_000_000, VAT = 10, ExpenseType = "ROWARRANTY" },
                new RepairLine { Type = LineType.Labor, Name = "Kiểm tra", SerId = "S-RE", ItemCode = "S-RE", Quantity = 1, Factor = 1, UnitPrice = 100_000, VAT = 10, ExpenseType = "ROWARRANTY" }
            ]
        };
        db.ROs.Add(ro);
        await db.SaveChangesAsync();
        return (keep, ro.Id);
    }

    private static SerROWarrantyReportRqDto Rq(int roId, string second, int? rowId = null, string note = "") => new()
    {
        Ser_ROWarrantyReport = new SerROWarrantyReportHeaderDto
        {
            ROWID = rowId, ROID = roId, DealerCode = "VNN001", ROWTypeCode = "XM", ROWTypeDtlCode = "A", ErrorCodePN = "PN01", ErrorCodeCD = "CD01",
            CusRequest = "Hộp số giật", CarStatus = "Hỏng ly hợp" + note, StartDate = DateTime.Now.AddDays(-1), FinishedDate = DateTime.Now.AddMinutes(-5), UserPhone = "0900000001", FlagReadySend = "1"
        },
        Lst_Ser_ROWarrantyReportServiceItems =
        [
            new SerROWarrantyServiceItemDto { SerID = "S-DAT", SerCode = "S-DAT", ROWSerType = "CVC", Factor = 1, Price = 5_000_000, VAT = 10 },
            new SerROWarrantyServiceItemDto { SerID = second, SerCode = second, ROWSerType = "CVPSN", Factor = 1, Price = second == "S-DAT" ? 5_000_000 : 100_000, VAT = 10 }
        ]
    };

    private static JsonElement Header(SerApiResult<object> r) => JsonDocument.Parse(JsonSerializer.Serialize(r.Data!)).RootElement.GetProperty("header");

    [Fact]
    public async Task Khong_khai_trung_dong_va_dai_ly_lay_theo_lenh()
    {
        var (keep, roId) = await SeedAsync();
        await using var _ = keep;
        await using var db = Open(keep);
        var svc = new SerROWarrantyReportDealerService(db);
        Assert.False((await svc.CreateAsync(Rq(roId, "S-DAT"), "cv")).Ok);

        var ok = await svc.CreateAsync(Rq(roId, "S-RE"), "cv");
        Assert.True(ok.Ok, ok.Message);
        var row = await db.SerROWarrantyReports.AsNoTracking().SingleAsync(x => x.Id == Header(ok).GetProperty("rowID").GetInt32());
        Assert.Equal("VNN054", row.DealerCode);
        Assert.Equal(5_610_000m, row.TotalAmount);
    }

    [Fact]
    public async Task Gui_khi_chua_co_anh_bi_chan_va_ho_so_giu_nguyen()
    {
        var (keep, roId) = await SeedAsync();
        await using var _ = keep;
        await using var db = Open(keep);
        var svc = new SerROWarrantyReportDealerService(db);
        var id = Header(await svc.CreateAsync(Rq(roId, "S-RE"), "cv")).GetProperty("rowID").GetInt32();

        var noPhoto = await svc.SentNppAsync(Rq(roId, "S-RE", id, " ghi đè"), "cv");
        Assert.Equal("ErrCarSv.SerROWarrantyReportDealerSentNPPDL_PhotoEmpty", noPhoto.ErrorCode);
        var row = await db.SerROWarrantyReports.AsNoTracking().SingleAsync(x => x.Id == id);
        Assert.Equal(("PEND", "Hỏng ly hợp"), (row.WarrantyStatus, row.CarStatus));

        db.SerROAttachments.Add(new SerROAttachment { ROId = roId, RONo = "RO-BH-1", ImageName = "loi.jpg" });
        await db.SaveChangesAsync();
        var sent = await svc.SentNppAsync(Rq(roId, "S-RE", id), "cv");
        Assert.True(sent.Ok, sent.Message);
        // Không nhập ghi chú vẫn có nhật ký
        Assert.True(await db.SerROWarrantyReportTransactions.AnyAsync(t => t.ROWId == id && t.CurrentStatus == "SENT"));
    }

    [Fact]
    public async Task Anh_trong_kho_anh_moi_du_dieu_kien_gui_ho_so()
    {
        var (keep, roId) = await SeedAsync();
        await using var _ = keep;
        await using var db = Open(keep);
        var svc = new SerROWarrantyReportDealerService(db);
        var ros = new SerRoCanonicalService(db, new PonytailReviewFixTests.StubRoService());
        var id = Header(await svc.CreateAsync(Rq(roId, "S-RE"), "cv")).GetProperty("rowID").GetInt32();
        Task<SerApiResult<object>> Attach(string? path) => ros.UploadAttachmentsAsync(new() { ROID = roId, Lst_Ser_ROAttachment = [new() { ImageName = "loi.png", ImagePath = path, AttachmentType = "WARRANTY_PART" }] }, "cv");

        // Tên tệp không có ảnh thật: không lưu được nên vẫn chưa đủ điều kiện gửi.
        foreach (var fake in new[] { null, "/uploads/ro/1/loi.png", "data:image/svg+xml;base64,AA" }) Assert.False((await Attach(fake)).Ok);
        Assert.Equal("ErrCarSv.SerROWarrantyReportDealerSentNPPDL_PhotoEmpty", (await svc.SentNppAsync(Rq(roId, "S-RE", id), "cv")).ErrorCode);

        var dir = Directory.CreateTempSubdirectory("msv_bh_").FullName;
        try
        {
            Environment.SetEnvironmentVariable("CLOUDFLARE_R2_DISABLED", "1");
            var png = VinaCore.Core.Media.VinaStarterMediaGenerator.GenerateVinaCoreBrandPng(64, 36);
            var dbFile = $"Data Source={Path.Combine(dir, "media.db")}";
            await using (var store = new VinaCore.Core.Media.VinaMediaVaultStore(Path.Combine(dir, "disk1"), "Test", dbFile))
            {
                var saved = await store.SaveUploadAsync("/api/v1/vina-media", "loi.png", null, "image/png", "image", png, "cv", "org1");
                var up = await Attach(saved.Url);
                Assert.True(up.Ok, up.Message);
            }
            var sent = await svc.SentNppAsync(Rq(roId, "S-RE", id), "cv");
            Assert.True(sent.Ok, sent.Message);

            // Máy chủ dựng lại với ổ đĩa trống: ảnh gắn trong hồ sơ vẫn đọc được từ kho ảnh trong DB.
            var path = (await db.SerROAttachments.AsNoTracking().SingleAsync(a => a.ROId == roId)).ImagePath!;
            Assert.StartsWith("/api/v1/vina-media/file/", path);
            await using var after = new VinaCore.Core.Media.VinaMediaVaultStore(Path.Combine(dir, "disk2"), "Test", dbFile);
            var (_, _, file, bytes) = await after.GetFileForStreamingAsync(path[(path.LastIndexOf('/') + 1)..]);
            Assert.Equal(png, bytes ?? await File.ReadAllBytesAsync(file!));
        }
        finally { SqliteConnection.ClearPool(new SqliteConnection($"Data Source={Path.Combine(dir, "media.db")}")); Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task Hai_nguoi_duyet_cung_luc_chi_mot_nguoi_duoc()
    {
        var (keep, roId) = await SeedAsync();
        await using var _ = keep;
        await using var a = Open(keep);
        await using var b = Open(keep);
        var id = Header(await new SerROWarrantyReportDealerService(a).CreateAsync(Rq(roId, "S-RE"), "cv")).GetProperty("rowID").GetInt32();
        var ra = await a.SerROWarrantyReports.SingleAsync(x => x.Id == id);
        var rb = await b.SerROWarrantyReports.SingleAsync(x => x.Id == id);
        ra.WarrantyStatus = "ACCE";
        await a.SaveChangesAsync();
        rb.WarrantyStatus = "REJ";
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => b.SaveChangesAsync());
    }

    [Fact]
    public async Task Bam_gui_hang_hai_lan_chi_gui_mot_ho_so()
    {
        var (keep, roId) = await SeedAsync();
        await using var _ = keep;
        await using var a = Open(keep);
        var id = Header(await new SerROWarrantyReportDealerService(a).CreateAsync(Rq(roId, "S-RE"), "cv")).GetProperty("rowID").GetInt32();
        await a.SerROWarrantyReports.Where(x => x.Id == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.WarrantyStatus, "ACCE"));

        using var hang = new HttpListener();
        var port = 0;
        for (var p = 4560; p < 4600 && port == 0; p++)
            try { hang.Prefixes.Clear(); hang.Prefixes.Add($"http://localhost:{p}/"); hang.Start(); port = p; } catch (HttpListenerException) { }
        var hits = 0;
        var loop = Task.Run(async () =>
        {
            while (hang.IsListening)
            {
                HttpListenerContext c;
                try { c = await hang.GetContextAsync(); } catch (Exception) { return; }
                Interlocked.Increment(ref hits);
                await Task.Delay(300);
                await c.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes("{\"clmRcptNo\":\"CLM-1\"}"));
                c.Response.Close();
            }
        });
        Environment.SetEnvironmentVariable("HMC_API_URL", $"http://localhost:{port}/claim");
        try
        {
            async Task<bool> Send()
            {
                await using var db = Open(keep);
                try { return (await new SerROWarrantyReportNPPService(db).SendHMCHQAsync(new SerROWarrantyNppActionDto { ROWID = id }, "hang")).Ok; }
                catch (DbUpdateConcurrencyException) { return false; }
                catch (DbUpdateException) { return false; }   // SQLite khóa bảng khi hai kết nối cùng ghi
                catch (SqliteException) { return false; }
            }
            var res = await Task.WhenAll(Send(), Send());
            Assert.Equal(1, hits);
            Assert.Single(res, x => x);
            Assert.False(await Send());
            Assert.Equal(1, hits);
        }
        finally { Environment.SetEnvironmentVariable("HMC_API_URL", null); hang.Stop(); await loop; }
        Assert.Equal(("1", "CLM-1"), await a.SerROWarrantyReports.AsNoTracking().Where(x => x.Id == id).Select(x => new ValueTuple<string?, string?>(x.HMCApiStatus, x.ClmRcptNo)).SingleAsync());
    }
}
