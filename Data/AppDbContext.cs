using Microsoft.EntityFrameworkCore;
using MiniService.Models;

namespace MiniService.Data;

public class AppDbContext : DbContext
{
    private readonly Guid _orgId;
    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenant) : base(options) => _orgId = tenant.OrgId;

    public DbSet<Org> Orgs => Set<Org>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<RepairOrder> ROs => Set<RepairOrder>();
    public DbSet<RepairLine> Lines => Set<RepairLine>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<StockOut> StockOuts => Set<StockOut>();
    public DbSet<Payment> Payments => Set<Payment>();
    // Bảng con 1:1 từ SerROController.cs & SerCustomerController.cs
    public DbSet<SerROAttachment> SerROAttachments => Set<SerROAttachment>();
    public DbSet<SerInsuranceAttachment> SerInsuranceAttachments => Set<SerInsuranceAttachment>();
    public DbSet<SerROMemberVoucher> SerROMemberVouchers => Set<SerROMemberVoucher>();
    public DbSet<SerCusDebit> SerCusDebits => Set<SerCusDebit>();
    public DbSet<SerStockOutOrder> SerStockOutOrders => Set<SerStockOutOrder>();
    public DbSet<SerROServiceItemEngineer> SerROServiceItemEngineers => Set<SerROServiceItemEngineer>();
    // Bảng 1:1 Wave 2 từ SerMSTPartController.cs, SerInvQuoteController.cs, SerInvStockOutController.cs
    public DbSet<SerMstPartGroup> SerMstPartGroups => Set<SerMstPartGroup>();
    public DbSet<SerMstPartType> SerMstPartTypes => Set<SerMstPartType>();
    public DbSet<SerInvQuote> SerInvQuotes => Set<SerInvQuote>();
    public DbSet<SerInvQuotePartItem> SerInvQuotePartItems => Set<SerInvQuotePartItem>();
    public DbSet<SerInvStockOut> SerInvStockOuts => Set<SerInvStockOut>();
    public DbSet<SerInvStockOutDetail> SerInvStockOutDetails => Set<SerInvStockOutDetail>();
    // Bảng 1:1 Wave 3 từ SerInsuranceController.cs, SerOrderPartController.cs, SerROWarrantyReportDealerController.cs
    public DbSet<SerInsurance> SerInsurances => Set<SerInsurance>();
    public DbSet<SerMstSupplier> SerMstSuppliers => Set<SerMstSupplier>();
    public DbSet<SerOrderPart> SerOrderParts => Set<SerOrderPart>();
    public DbSet<SerOrderPartDtl> SerOrderPartDtls => Set<SerOrderPartDtl>();
    public DbSet<SerMstROWarrantyType> SerMstROWarrantyTypes => Set<SerMstROWarrantyType>();
    public DbSet<SerMstROComplaintDiagnosticError> SerMstROComplaintDiagnosticErrors => Set<SerMstROComplaintDiagnosticError>();
    public DbSet<SerMstService> SerMstServices => Set<SerMstService>();
    public DbSet<SerROWarrantyReport> SerROWarrantyReports => Set<SerROWarrantyReport>();
    public DbSet<SerROWarrantyReportServiceItem> SerROWarrantyReportServiceItems => Set<SerROWarrantyReportServiceItem>();
    public DbSet<SerROWarrantyReportPartItem> SerROWarrantyReportPartItems => Set<SerROWarrantyReportPartItem>();
    public DbSet<SerROWarrantyReportTransaction> SerROWarrantyReportTransactions => Set<SerROWarrantyReportTransaction>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        if (Database.IsNpgsql()) b.HasDefaultSchema("miniservice");
        b.Entity<Org>().HasIndex(x => x.ApiKey).IsUnique();
        b.Entity<Customer>(e => { e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<Car>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Plate }).IsUnique();
            e.HasOne(x => x.Customer).WithMany(x => x.Cars).HasForeignKey(x => x.CustomerId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<RepairOrder>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();
            e.Ignore(x => x.Total); e.Ignore(x => x.LaborTotal); e.Ignore(x => x.PartTotal); e.Ignore(x => x.TotalAfterVat);
            e.Property(x => x.PlanedDuration).HasPrecision(18, 2);
            e.Property(x => x.TotalActHours).HasPrecision(18, 2);
            e.Property(x => x.InsuranceMienThuong).HasPrecision(18, 2);
            e.Property(x => x.InsuranceCheTai).HasPrecision(18, 2);
            e.Property(x => x.InsuranceDeductible).HasPrecision(18, 2);
            e.Property(x => x.AmountFromMC).HasPrecision(18, 2);
            e.Property(x => x.AmountDiscountOther).HasPrecision(18, 2);
            e.Property(x => x.PointTotal).HasPrecision(18, 2);
            e.Property(x => x.PointEndInv).HasPrecision(18, 2);
            e.Property(x => x.AmountEndInv).HasPrecision(18, 2);
            e.Property(x => x.PointRankTotalInv).HasPrecision(18, 2);
            e.Property(x => x.PointConsumptionPrm).HasPrecision(18, 2);
            e.Property(x => x.PointVoucher).HasPrecision(18, 2);
            e.HasOne(x => x.Car).WithMany().HasForeignKey(x => x.CarId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<RepairLine>(e =>
        {
            e.Ignore(x => x.Amount); e.Ignore(x => x.BeforeVatAmount); e.Ignore(x => x.VatAmount); e.Ignore(x => x.AfterVatAmount);
            e.Property(x => x.Quantity).HasPrecision(18, 2);
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.StdManHour).HasPrecision(18, 2);
            e.Property(x => x.ActManHour).HasPrecision(18, 2);
            e.Property(x => x.Factor).HasPrecision(18, 4);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.Property(x => x.Need).HasPrecision(18, 2);
            e.Property(x => x.InsurancePrice).HasPrecision(18, 2);
            e.Property(x => x.SIPPPrice).HasPrecision(18, 2);
            e.Property(x => x.InventoryQuantity).HasPrecision(18, 2);
            e.HasOne(x => x.RO).WithMany(x => x.Lines).HasForeignKey(x => x.ROId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<Part>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.Property(x => x.Quantity).HasPrecision(18, 2);
            e.Property(x => x.MinQuantity).HasPrecision(18, 2);
            e.Property(x => x.Cost).HasPrecision(18, 2);
            e.Property(x => x.Factor).HasPrecision(18, 4);
            e.Property(x => x.InStockQuantity).HasPrecision(18, 2);
            e.Property(x => x.InShipmentQuantity).HasPrecision(18, 2);
            e.Property(x => x.CouldUseQuantity).HasPrecision(18, 2);
            e.Property(x => x.InventoryQuantity).HasPrecision(18, 2);
            e.Property(x => x.PriceEffect).HasPrecision(18, 2);
            e.Property(x => x.PriceEffectTmp).HasPrecision(18, 2);
            e.Property(x => x.TSTPrice).HasPrecision(18, 2);
            e.Property(x => x.TSTPriceBefore).HasPrecision(18, 2);
            e.Ignore(x => x.LowStock); e.Ignore(x => x.StockValue);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<StockOut>(e =>
        {
            e.Ignore(x => x.Amount);
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.PartId });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<Payment>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.ROId });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerROAttachment>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ROId });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerInsuranceAttachment>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ROId });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerROMemberVoucher>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ROId });
            e.Property(x => x.PointVCTotal).HasPrecision(18, 2);
            e.Property(x => x.PointVCRemain).HasPrecision(18, 2);
            e.Property(x => x.PointVCLimit).HasPrecision(18, 2);
            e.Property(x => x.PointVCUse).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCusDebit>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CusId });
            e.HasIndex(x => new { x.OrgId, x.ROId });
            e.Property(x => x.DebitAmount).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerStockOutOrder>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ROId }).IsUnique().HasFilter("\"ROId\" > 0");
            e.HasIndex(x => new { x.OrgId, x.QuoteId });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerROServiceItemEngineer>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ROId, x.ItemId });
            e.Property(x => x.ActManHour).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstPartGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.PartGroupID }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstPartType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.PartTypeID }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerInvQuote>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.QuoteNo }).IsUnique();
            e.Property(x => x.TotalBeforeVat).HasPrecision(18, 2);
            e.Property(x => x.TotalVat).HasPrecision(18, 2);
            e.Property(x => x.SumAmount).HasPrecision(18, 2);
            e.Ignore(x => x.StatusValue); e.Ignore(x => x.StatusText);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerInvQuotePartItem>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.QuoteId, x.PartId }).IsUnique();
            e.Property(x => x.Quantity).HasPrecision(18, 2);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.Factor).HasPrecision(18, 4);
            e.Property(x => x.DiscountRate).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.InventoryQuantity).HasPrecision(18, 2);
            e.HasOne(x => x.Quote).WithMany(x => x.Items).HasForeignKey(x => x.QuoteId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerInvStockOut>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.StockOutNo }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.StockOutOrderID });
            e.HasIndex(x => new { x.OrgId, x.ROId });
            e.HasIndex(x => new { x.OrgId, x.QuoteId });
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.Ignore(x => x.StatusText); e.Ignore(x => x.StockOutTypeText);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerInvStockOutDetail>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.StockOutId, x.PartId });
            e.Property(x => x.Quantity).HasPrecision(18, 2);
            e.Property(x => x.OrderQuantity).HasPrecision(18, 2);
            e.Property(x => x.InStockQuantity).HasPrecision(18, 2);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.PartPrice).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.Property(x => x.PartVAT).HasPrecision(18, 2);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasOne(x => x.StockOut).WithMany(x => x.Details).HasForeignKey(x => x.StockOutId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerInsurance>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InsNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstSupplier>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.SupplierID }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerOrderPart>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.OrderPartNo }).IsUnique();
            e.Property(x => x.TotalValOrderBeforeDc).HasPrecision(18, 2);
            e.Property(x => x.TotalValOrderAfterDc).HasPrecision(18, 2);
            e.Property(x => x.TotalValOrderAfterVAT).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerOrderPartDtl>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.OrderPartId, x.PartId }).IsUnique();
            e.Property(x => x.QtyOrd).HasPrecision(18, 2);
            e.Property(x => x.QtyAppr).HasPrecision(18, 2);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.UPBeforeDc).HasPrecision(18, 2);
            e.Property(x => x.TPBeforeDc).HasPrecision(18, 2);
            e.Property(x => x.DiscountRate).HasPrecision(18, 2);
            e.Property(x => x.UPAfterDc).HasPrecision(18, 2);
            e.Property(x => x.TPAfterDc).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.Property(x => x.ValVAT).HasPrecision(18, 2);
            e.Property(x => x.TPAfterVAT).HasPrecision(18, 2);
            e.Property(x => x.TotalQuantityIn).HasPrecision(18, 2);
            e.Property(x => x.ExchangeRate).HasPrecision(18, 4);
            e.HasOne(x => x.OrderPart).WithMany(x => x.Details).HasForeignKey(x => x.OrderPartId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstROWarrantyType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ROWTID }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstROComplaintDiagnosticError>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ErrorTypeCode, x.ErrorCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstService>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.SerId }).IsUnique();
            e.Property(x => x.StdManHour).HasPrecision(18, 2);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerROWarrantyReport>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ROId }).IsUnique();
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.Ignore(x => x.WarrantyStatusText);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerROWarrantyReportServiceItem>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ROWId });
            e.Property(x => x.StdManHour).HasPrecision(18, 2);
            e.Property(x => x.ActManHour).HasPrecision(18, 2);
            e.Property(x => x.Factor).HasPrecision(18, 4);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasOne(x => x.Report).WithMany(x => x.ServiceItems).HasForeignKey(x => x.ROWId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerROWarrantyReportPartItem>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ROWId });
            e.Property(x => x.Quantity).HasPrecision(18, 2);
            e.Property(x => x.Need).HasPrecision(18, 2);
            e.Property(x => x.Factor).HasPrecision(18, 4);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasOne(x => x.Report).WithMany(x => x.PartItems).HasForeignKey(x => x.ROWId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerROWarrantyReportTransaction>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ROWId });
            e.HasOne(x => x.Report).WithMany(x => x.Transactions).HasForeignKey(x => x.ROWId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }

    public override int SaveChanges() { StampOrg(); return base.SaveChanges(); }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default) { StampOrg(); return base.SaveChangesAsync(ct); }
    private void StampOrg()
    {
        foreach (var e in ChangeTracker.Entries<IOrgOwned>())
            if (e.State == EntityState.Added && e.Entity.OrgId == Guid.Empty) e.Entity.OrgId = _orgId;
    }
}
