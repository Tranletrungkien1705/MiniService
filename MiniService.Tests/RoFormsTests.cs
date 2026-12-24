using System.Text;
using ClosedXML.Excel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Xunit;

namespace MiniService.Tests;

/// <summary>Phiếu in và tệp xuất dựng từ dữ liệu thật của lệnh.</summary>
public class RoFormsTests
{
    private static async Task<(SqliteConnection cn, AppDbContext db, RepairOrder ro)> SeedAsync(ROStatus status)
    {
        var cn = new SqliteConnection("DataSource=:memory:");
        await cn.OpenAsync();
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(cn).Options, new TenantContext());
        await db.Database.EnsureCreatedAsync();
        db.MstDealers.Add(new MstDealer { DealerCode = "VNN001", DealerName = "Đại lý Hà Đông" });
        var cus = new Customer { Code = "K1", Name = "Nguyễn Văn Thử" };
        var ro = new RepairOrder
        {
            Code = "RO-IN-1", Status = status, DealerCode = "VNN001", Customer = cus, CustomerRequest = "Xe rung; Đèn báo lỗi",
            Car = new Car { Plate = "30A-1", Model = "Tucson", Vin = "RLHXXAC0000000001", Customer = cus }, AmountDiscountOther = 100_000,
            Lines =
            [
                new RepairLine { Type = LineType.Labor, Name = "Thay má phanh rất dài để kiểm tra việc xuống dòng khi in ra khổ giấy A4 đứng của xưởng", ItemCode = "CV1", Quantity = 1, UnitPrice = 1_000_000, VAT = 10, Result = "Đạt" },
                new RepairLine { Type = LineType.Part, Name = "=1+1", ItemCode = "PT1", Unit = "Bộ", Quantity = 2, UnitPrice = 500_000, VAT = 8 },
                new RepairLine { Type = LineType.Part, Name = "Đồ bảo hành", ItemCode = "PT2", Quantity = 1, UnitPrice = 9_000_000, VAT = 10, ExpenseType = "ROWARRANTY" }
            ]
        };
        db.ROs.Add(ro);
        await db.SaveChangesAsync();
        return (cn, db, ro);
    }

    [Fact]
    public async Task Moi_mau_in_ra_pdf_xlsx_doc()
    {
        var (cn, db, ro) = await SeedAsync(ROStatus.Paid);
        await using var _ = cn; await using var __ = db;
        var svc = new ServiceExportService(db);
        // Mọi mẫu in khai ở RepairOrderController đều phải có bản in thật
        foreach (var s in RepairOrderPrintService.Specs.Values) Assert.True(RoForms.Exists(s.TempPrintType), s.TempPrintType);
        foreach (var (key, _) in RoForms.List)
        {
            var pdf = await svc.ExportRoFormAsync(ro.Id, key);
            Assert.True(pdf.Bytes is not null, key + ": " + pdf.Error);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf.Bytes!, 0, 5));
            Assert.Contains("RO-IN-1", Encoding.UTF8.GetString((await svc.ExportRoFormAsync(ro.Id, key, "doc")).Bytes!));
            Assert.Equal(200, (await svc.ExportRoFormAsync(ro.Id, key, "xlsx")).Status);
        }
        Assert.Equal(404, (await svc.ExportRoFormAsync(ro.Id, "KHONG-CO")).Status);
        Assert.Equal(404, (await svc.ExportRoFormAsync(999, "INVOICE")).Status);
    }

    [Fact]
    public async Task Bang_ke_thanh_toan_dung_so_khach_tra_va_khong_chay_cong_thuc()
    {
        var (cn, db, ro) = await SeedAsync(ROStatus.CheckEnd);
        await using var _ = cn; await using var __ = db;
        var svc = new ServiceExportService(db);
        // 1.100.000 + 1.080.000 - 100.000; phụ tùng bảo hành không tính cho khách
        var f = RoForms.Build(ro, null, "INVOICE");
        Assert.Equal("2.080.000 đ", f.Grand!.Value.Value);
        Assert.StartsWith("BẢN NHÁP", f.Subtitle);
        Assert.DoesNotContain(f.Tables[0].Rows, r => r[1] == "Đồ bảo hành");
        Assert.Equal(409, (await svc.ExportRoFormAsync(ro.Id, "EXIT-TICKET")).Status);
        Assert.Equal(409, (await svc.ExportRoFormAsync(ro.Id, "RECEIPT")).Status);

        using var wb = new XLWorkbook(new MemoryStream((await svc.ExportRoFormAsync(ro.Id, "QUOTATION", "xlsx")).Bytes!));
        var cell = wb.Worksheet(1).CellsUsed(c => c.GetString() == "=1+1").Single();
        Assert.False(cell.HasFormula);
        Assert.Contains(wb.Worksheet(1).CellsUsed(), c => c.DataType == XLDataType.Number && c.GetDouble() == 2_080_000);
    }

    [Fact]
    public void Csv_co_bom_va_chan_cong_thuc()
    {
        var s = Encoding.UTF8.GetString(CsvFileFilter.Clean(Encoding.UTF8.GetBytes("Tên,SĐT\n=1+1,-5\n\"@x, =y\",+84901\n")));
        Assert.Equal("\uFEFFTên,SĐT\n'=1+1,-5\n\"'@x, =y\",+84901\n", s);
        Assert.Equal(s, Encoding.UTF8.GetString(CsvFileFilter.Clean(Encoding.UTF8.GetBytes(s))));
    }

    [Fact]
    public async Task Nhap_xe_bao_ro_dong_bi_bo_qua()
    {
        var (cn, db, _) = await SeedAsync(ROStatus.Paid);
        await using var __ = cn; await using var ___ = db;
        ImportCarDto Car(string plate, int year, int km) => new(plate, "i10", year, null, null, null, km, "A", "0900", null);
        var r = await BulkImportService.ImportCarsAsync([Car("30A-2", 2020, 10), Car("30A-3", 2099, 10), Car("30A-4", 2020, -1), Car("30A-1", 2020, 1)], db);
        Assert.Equal((1, 3), (r.Cars, r.Errors.Count));
        Assert.StartsWith("Dòng 2:", r.Errors[0]);
    }
}
