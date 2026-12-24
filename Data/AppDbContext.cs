using Microsoft.EntityFrameworkCore;
using MiniService.Models;

namespace MiniService.Data;

public partial class AppDbContext : DbContext
{
    private readonly Guid _orgId;
    private readonly ITenantContext _tenant;
    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenant) : base(options) { _tenant = tenant; _orgId = tenant.OrgId; }

    public DbSet<Org> Orgs => Set<Org>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<RepairOrder> ROs => Set<RepairOrder>();
    public DbSet<RepairLine> Lines => Set<RepairLine>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<StockOut> StockOuts => Set<StockOut>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<StockMove> StockMoves => Set<StockMove>();   // sổ kho, chỉ thêm
    public Guid OrgId => _orgId;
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
    // Bảng 1:1 Wave 4 từ SerInvStockIn, SerOrderComplain, SerApp, SerTechnicalLibrary, SerCampaignMarketing
    public DbSet<SerInvStockIn> SerInvStockIns => Set<SerInvStockIn>();
    public DbSet<SerInvStockInDetail> SerInvStockInDetails => Set<SerInvStockInDetail>();
    public DbSet<MstOrderComplainType> MstOrderComplainTypes => Set<MstOrderComplainType>();
    public DbSet<MstOrderComplainImageType> MstOrderComplainImageTypes => Set<MstOrderComplainImageType>();
    public DbSet<SerOrderComplain> SerOrderComplains => Set<SerOrderComplain>();
    public DbSet<SerOrderComplainAttachFile> SerOrderComplainAttachFiles => Set<SerOrderComplainAttachFile>();
    public DbSet<MstSerAppType> MstSerAppTypes => Set<MstSerAppType>();
    public DbSet<SerCavity> SerCavities => Set<SerCavity>();
    public DbSet<SerApp> SerApps => Set<SerApp>();
    public DbSet<SerAppServiceItem> SerAppServiceItems => Set<SerAppServiceItem>();
    public DbSet<SerAppPartItem> SerAppPartItems => Set<SerAppPartItem>();
    public DbSet<SerTechnicalLibrary> SerTechnicalLibraries => Set<SerTechnicalLibrary>();
    public DbSet<SerCampaignMarketing> SerCampaignMarketings => Set<SerCampaignMarketing>();
    public DbSet<SerCampaignMarketingPart> SerCampaignMarketingParts => Set<SerCampaignMarketingPart>();
    public DbSet<SerCampaignMarketingVIN> SerCampaignMarketingVINs => Set<SerCampaignMarketingVIN>();
    public DbSet<SerCampaignMarketingFullVIN> SerCampaignMarketingFullVINs => Set<SerCampaignMarketingFullVIN>();
    public DbSet<SerCampaignMarketingDealer> SerCampaignMarketingDealers => Set<SerCampaignMarketingDealer>();
    public DbSet<SerCampaignMarketingPlateNo> SerCampaignMarketingPlateNos => Set<SerCampaignMarketingPlateNo>();
    // Bảng 1:1 Wave 5 từ SerCampaign, SerMSTService, BtlBulletin, SerSupplierPayment
    public DbSet<SerMstServiceType> SerMstServiceTypes => Set<SerMstServiceType>();
    public DbSet<SerCampaign> SerCampaigns => Set<SerCampaign>();
    public DbSet<SerCamContact> SerCamContacts => Set<SerCamContact>();
    public DbSet<BtlBulletin> BtlBulletins => Set<BtlBulletin>();
    public DbSet<BtlBulletinDtl> BtlBulletinDtls => Set<BtlBulletinDtl>();
    public DbSet<BtlBulletinVIN> BtlBulletinVINs => Set<BtlBulletinVIN>();
    public DbSet<SerSupplierPayment> SerSupplierPayments => Set<SerSupplierPayment>();
    public DbSet<SerSupplierPaymentDtl> SerSupplierPaymentDtls => Set<SerSupplierPaymentDtl>();
    // Bảng 1:1 Wave 6 từ CarWarrantyInformation, DealerHistoryShareMng, DlrPDIRequest, MstBOM, MstCalendar, MstCompartment
    public DbSet<SerMstROWarrantyRenewal> SerMstROWarrantyRenewals => Set<SerMstROWarrantyRenewal>();
    public DbSet<IcicClaimByPlateNo> IcicClaimByPlateNos => Set<IcicClaimByPlateNo>();
    public DbSet<DlrPDIRequest> DlrPDIRequests => Set<DlrPDIRequest>();
    public DbSet<DlrPDIRequestDtl> DlrPDIRequestDtls => Set<DlrPDIRequestDtl>();
    public DbSet<MstBOM> MstBOMs => Set<MstBOM>();
    public DbSet<MstBOMDtl> MstBOMDtls => Set<MstBOMDtl>();
    public DbSet<MstCalendar> MstCalendars => Set<MstCalendar>();
    public DbSet<MstCompartment> MstCompartments => Set<MstCompartment>();
    // Bảng 1:1 Wave 7 từ DlrMstDealerContractFormPrint, FileSvFile, JDPMstJDPowerTerm, MapSGSO, MapSGSU, MstCarModelStd, MstDealerBankAccount, MstDealer
    public DbSet<MstTempPrintType> MstTempPrintTypes => Set<MstTempPrintType>();
    public DbSet<MstTempPrintGroup> MstTempPrintGroups => Set<MstTempPrintGroup>();
    public DbSet<DlrMstDealerContractFormPrint> DlrMstDealerContractFormPrints => Set<DlrMstDealerContractFormPrint>();
    public DbSet<FileSvFile> FileSvFiles => Set<FileSvFile>();
    public DbSet<JdpMstJDPowerTerm> JdpMstJDPowerTerms => Set<JdpMstJDPowerTerm>();
    public DbSet<JdpMstJDPowerTermDtl> JdpMstJDPowerTermDtls => Set<JdpMstJDPowerTermDtl>();
    public DbSet<SysObject> SysObjects => Set<SysObject>();
    public DbSet<MapSGSO> MapSGSOs => Set<MapSGSO>();
    public DbSet<SysGroup> SysGroups => Set<SysGroup>();
    public DbSet<SysUser> SysUsers => Set<SysUser>();
    public DbSet<MapSGSU> MapSGSUs => Set<MapSGSU>();
    public DbSet<MstCarModelStd> MstCarModelStds => Set<MstCarModelStd>();
    public DbSet<MstDealerBankAccount> MstDealerBankAccounts => Set<MstDealerBankAccount>();
    public DbSet<MstDealer> MstDealers => Set<MstDealer>();
    // Bảng 1:1 Wave 8 từ MstDealerTarget, MstDealerTargetType, MstDeliveryLocation, MstDistrict, MstParam, MstPlateColor, MstProvince, MstStaff
    public DbSet<MstDealerTargetType> MstDealerTargetTypes => Set<MstDealerTargetType>();
    public DbSet<MstDealerTarget> MstDealerTargets => Set<MstDealerTarget>();
    public DbSet<MstDealerTargetDetail> MstDealerTargetDetails => Set<MstDealerTargetDetail>();
    public DbSet<MstDeliveryLocation> MstDeliveryLocations => Set<MstDeliveryLocation>();
    public DbSet<MstDistrict> MstDistricts => Set<MstDistrict>();
    public DbSet<MstParam> MstParams => Set<MstParam>();
    public DbSet<MstPlateColor> MstPlateColors => Set<MstPlateColor>();
    public DbSet<MstProvince> MstProvinces => Set<MstProvince>();
    public DbSet<MstStaff> MstStaffs => Set<MstStaff>();
    // Bảng 1:1 Wave 9 từ Mst_DeliveryForm, Mst_VINModelOrginal, OSHCC (Ser_Engineer), ReqPartPrice
    public DbSet<MstDeliveryForm> MstDeliveryForms => Set<MstDeliveryForm>();
    public DbSet<MstVINModelOrginal> MstVINModelOrginals => Set<MstVINModelOrginal>();
    public DbSet<SerEngineer> SerEngineers => Set<SerEngineer>();
    public DbSet<ReqPartPrice> ReqPartPrices => Set<ReqPartPrice>();
    public DbSet<ReqPartPriceDtl> ReqPartPriceDtls => Set<ReqPartPriceDtl>();
    // Bảng 1:1 Wave 10 từ SerGroupRepair, SerMstLocation
    public DbSet<SerGroupRepair> SerGroupRepairs => Set<SerGroupRepair>();
    public DbSet<SerMstLocation> SerMstLocations => Set<SerMstLocation>();
    // Bảng 1:1 Wave 11 từ SerMstTradeMark, SerMstModel, SerMSTCustomerType, SerMstCusServiceFactor, SerMSTROMaintanceSetting, SerMSTROWarrantyPhotoType, SerMSTROWarrantyTypePhotoType, SerMSTROWarrantyWork
    public DbSet<SerMstTradeMark> SerMstTradeMarks => Set<SerMstTradeMark>();
    public DbSet<SerMstModel> SerMstModels => Set<SerMstModel>();
    public DbSet<SerMstCustomerType> SerMstCustomerTypes => Set<SerMstCustomerType>();
    public DbSet<SerMstCusServiceFactor> SerMstCusServiceFactors => Set<SerMstCusServiceFactor>();
    public DbSet<SerMstROMaintanceSetting> SerMstROMaintanceSettings => Set<SerMstROMaintanceSetting>();
    public DbSet<SerMstROWarrantyPhotoType> SerMstROWarrantyPhotoTypes => Set<SerMstROWarrantyPhotoType>();
    public DbSet<SerMstROWarrantyTypePhotoType> SerMstROWarrantyTypePhotoTypes => Set<SerMstROWarrantyTypePhotoType>();
    public DbSet<SerMstROWarrantyWork> SerMstROWarrantyWorks => Set<SerMstROWarrantyWork>();
    // Bảng 1:1 Wave 12 từ SerInvStock, SerInvPartPrice, SerInvStockOutOrder, SerInvStockAdj, SerServicePackage, SerInsuranceContract, SerCustomerGroup, SerAssignmentWork
    public DbSet<SerInvStock> SerInvStocks => Set<SerInvStock>();
    public DbSet<SerInvPartPrice> SerInvPartPrices => Set<SerInvPartPrice>();
    public DbSet<SerInvStockOutOrder> SerInvStockOutOrders => Set<SerInvStockOutOrder>();
    public DbSet<SerInvStockOutOrderDetail> SerInvStockOutOrderDetails => Set<SerInvStockOutOrderDetail>();
    public DbSet<SerInvStockAdj> SerInvStockAdjs => Set<SerInvStockAdj>();
    public DbSet<SerInvStockAdjDetail> SerInvStockAdjDetails => Set<SerInvStockAdjDetail>();
    public DbSet<SerServicePackage> SerServicePackages => Set<SerServicePackage>();
    public DbSet<SerServicePackageServiceItem> SerServicePackageServiceItems => Set<SerServicePackageServiceItem>();
    public DbSet<SerServicePackagePartItem> SerServicePackagePartItems => Set<SerServicePackagePartItem>();
    public DbSet<SerInsuranceContract> SerInsuranceContracts => Set<SerInsuranceContract>();
    public DbSet<SerCustomerGroup> SerCustomerGroups => Set<SerCustomerGroup>();
    public DbSet<SerCustomerGroupCustomer> SerCustomerGroupCustomers => Set<SerCustomerGroupCustomer>();
    public DbSet<SerAssignmentWork> SerAssignmentWorks => Set<SerAssignmentWork>();
    public DbSet<SerAssignmentWorkEngineer> SerAssignmentWorkEngineers => Set<SerAssignmentWorkEngineer>();
    // Bảng 1:1 Wave 13 từ SerCusDebitPayment, SerInsuranceDebitPayment, SerSupplierDebitPayment, SerPayment, TSTMstPartType, TSTMstPartGroup, TSTMstPart, TSTMstExchangeUnit
    public DbSet<SerPayment> SerPayments => Set<SerPayment>();
    public DbSet<SerPaymentDetail> SerPaymentDetails => Set<SerPaymentDetail>();
    public DbSet<TSTMstPartType> TSTMstPartTypes => Set<TSTMstPartType>();
    public DbSet<TSTMstPartGroup> TSTMstPartGroups => Set<TSTMstPartGroup>();
    public DbSet<TSTMstPart> TSTMstParts => Set<TSTMstPart>();
    public DbSet<TSTMstExchangeUnit> TSTMstExchangeUnits => Set<TSTMstExchangeUnit>();
    // Bảng 1:1 Wave 14 từ SerCustomerCare24h/72h/Bth/Mace, SerMstFilePathVideo, SerMstModelAudImage, SerReceptionF, SerPartOO, SerMstPartSP, SPSharePart
    public DbSet<SerCustomerCare24h> SerCustomerCare24hs => Set<SerCustomerCare24h>();
    public DbSet<SerCustomerCare72h> SerCustomerCare72hs => Set<SerCustomerCare72h>();
    public DbSet<SerCustomerCareBth> SerCustomerCareBths => Set<SerCustomerCareBth>();
    public DbSet<SerCustomerCareMace> SerCustomerCareMaces => Set<SerCustomerCareMace>();
    public DbSet<SerMstFilePathVideo> SerMstFilePathVideos => Set<SerMstFilePathVideo>();
    public DbSet<SerMstModelAudImage> SerMstModelAudImages => Set<SerMstModelAudImage>();
    public DbSet<SerReceptionF> SerReceptionFs => Set<SerReceptionF>();
    public DbSet<SerReceptionFDtl> SerReceptionFDtls => Set<SerReceptionFDtl>();
    public DbSet<SerReceptionFAttachFile> SerReceptionFAttachFiles => Set<SerReceptionFAttachFile>();
    public DbSet<SerPartOO> SerPartOOs => Set<SerPartOO>();
    public DbSet<SerMstPartSP> SerMstPartSPs => Set<SerMstPartSP>();
    public DbSet<SPSharePartDetail> SPSharePartDetails => Set<SPSharePartDetail>();
    // Bảng 1:1 Wave 15 từ SerROHistory, SerInvStockOutOrderStockOut, TSTPart (Mst_Product_Lookup*, Shp_ShippingNoteDtl)
    public DbSet<SerROHistory> SerROHistories => Set<SerROHistory>();
    public DbSet<SerInvStockOutOrderStockOut> SerInvStockOutOrderStockOuts => Set<SerInvStockOutOrderStockOut>();
    public DbSet<MstProductLookup> MstProductLookups => Set<MstProductLookup>();
    public DbSet<MstProductLookupPrice> MstProductLookupPrices => Set<MstProductLookupPrice>();
    public DbSet<MstProductLookupInv> MstProductLookupInvs => Set<MstProductLookupInv>();
    public DbSet<ShpShippingNoteDtl> ShpShippingNoteDtls => Set<ShpShippingNoteDtl>();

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
            e.Property(x => x.Status).IsConcurrencyToken();   // hai người cùng đổi trạng thái: người sau bị từ chối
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
        b.Entity<StockMove>(e =>
        {
            foreach (var c in new[] { nameof(StockMove.Delta), nameof(StockMove.Balance), nameof(StockMove.UnitCost), nameof(StockMove.CostBefore) }) e.Property(c).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.PartId });
            e.HasIndex(x => new { x.OrgId, x.ROId });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<Payment>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.ROId });
            e.HasIndex(x => new { x.OrgId, x.ROId, x.SettleNo }).IsUnique();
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
            e.Property(x => x.Cost).HasPrecision(18, 2);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.Property(x => x.Factor).HasPrecision(18, 4);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerROWarrantyReport>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ROId }).IsUnique();
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.Ignore(x => x.WarrantyStatusText);
            // Hai người xử lý cùng lúc: người lưu sau bị DbUpdateConcurrencyException (HTTP 409) thay vì ghi đè.
            e.Property(x => x.WarrantyStatus).IsConcurrencyToken();
            e.Property(x => x.HMCApiStatus).IsConcurrencyToken();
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
        // ===== WAVE 4 =====
        b.Entity<SerInvStockIn>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.StockInNo }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.OrderPartId });
            e.Ignore(x => x.StatusText);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerInvStockInDetail>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.StockInID, x.PartID }).IsUnique();
            e.Property(x => x.Quantity).HasPrecision(18, 2);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.Property(x => x.InStock).HasPrecision(18, 2);
            e.Property(x => x.BeforeTax).HasPrecision(18, 2);
            e.Property(x => x.AfterTax).HasPrecision(18, 2);
            e.HasOne(x => x.StockIn).WithMany(x => x.Details).HasForeignKey(x => x.StockInID).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstOrderComplainType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.OrderComplainType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstOrderComplainImageType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.OrderComplainImageType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerOrderComplain>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.OrderComplainNo }).IsUnique();
            e.Property(x => x.Quantity).HasPrecision(18, 2);
            e.Ignore(x => x.DMSOrderComplainStatusName);
            e.Ignore(x => x.TSTOrderComplainStatusName);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerOrderComplainAttachFile>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.OrderComplainId });
            e.HasOne(x => x.OrderComplain).WithMany(x => x.AttachFiles).HasForeignKey(x => x.OrderComplainId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstSerAppType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.AppTypeCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCavity>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CavityNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerApp>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.AppNo }).IsUnique();
            e.Ignore(x => x.NewAppStatus);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerAppServiceItem>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.AppId, x.SerID });
            e.Property(x => x.StdManHour).HasPrecision(18, 2);
            e.HasOne(x => x.App).WithMany(x => x.ServiceItems).HasForeignKey(x => x.AppId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerAppPartItem>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.AppId, x.PartID });
            e.Property(x => x.InventoryQuantity).HasPrecision(18, 2);
            e.Property(x => x.Quantity).HasPrecision(18, 2);
            e.Property(x => x.Need).HasPrecision(18, 2);
            e.HasOne(x => x.App).WithMany(x => x.PartItems).HasForeignKey(x => x.AppId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerTechnicalLibrary>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TechnicalLibraryCode }).IsUnique();
            e.Ignore(x => x.TypeName);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCampaignMarketing>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CamMarketingNo }).IsUnique();
            e.Ignore(x => x.CamMarketingStatusText);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCampaignMarketingPart>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CampaignMarketingId, x.PartCode }).IsUnique();
            e.Property(x => x.PercentDiscount).HasPrecision(18, 2);
            e.HasOne(x => x.Campaign).WithMany(x => x.Parts).HasForeignKey(x => x.CampaignMarketingId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCampaignMarketingVIN>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CampaignMarketingId, x.VIN }).IsUnique();
            e.HasOne(x => x.Campaign).WithMany(x => x.VINs).HasForeignKey(x => x.CampaignMarketingId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCampaignMarketingFullVIN>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CampaignMarketingId, x.FullVIN }).IsUnique();
            e.HasOne(x => x.Campaign).WithMany(x => x.FullVINs).HasForeignKey(x => x.CampaignMarketingId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCampaignMarketingDealer>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CampaignMarketingId, x.DealerCode }).IsUnique();
            e.HasOne(x => x.Campaign).WithMany(x => x.Dealers).HasForeignKey(x => x.CampaignMarketingId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCampaignMarketingPlateNo>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CampaignMarketingId, x.StartPlateNo }).IsUnique();
            e.HasOne(x => x.Campaign).WithMany(x => x.PlateNos).HasForeignKey(x => x.CampaignMarketingId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // ===== WAVE 5 =====
        b.Entity<SerMstServiceType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TypeID }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCampaign>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CamNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCamContact>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CamId, x.CarID });
            e.HasOne(x => x.Campaign).WithMany(x => x.Contacts).HasForeignKey(x => x.CamId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<BtlBulletin>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.BulletinNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<BtlBulletinDtl>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.BulletinId, x.SerCode, x.PartCode }).IsUnique();
            e.HasOne(x => x.Bulletin).WithMany(x => x.Details).HasForeignKey(x => x.BulletinId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<BtlBulletinVIN>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.BulletinId, x.VinNo }).IsUnique();
            e.HasOne(x => x.Bulletin).WithMany(x => x.VINs).HasForeignKey(x => x.BulletinId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerSupplierPayment>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.SupplierPaymentNo }).IsUnique();
            e.Ignore(x => x.SupplierPaymentStatusName);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerSupplierPaymentDtl>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.SupplierPaymentId, x.StockInID, x.PartID });
            e.Property(x => x.QtyPay).HasPrecision(18, 2);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.Property(x => x.PriceAfterVAT).HasPrecision(18, 2);
            e.Property(x => x.QtyInventory).HasPrecision(18, 2);
            e.HasOne(x => x.Payment).WithMany(x => x.Details).HasForeignKey(x => x.SupplierPaymentId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // ===== WAVE 6 =====
        b.Entity<SerMstROWarrantyRenewal>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.VIN, x.WrtReneCateCode });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<IcicClaimByPlateNo>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ClaimNo }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.PlateNo });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<DlrPDIRequest>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DlrPDIReqNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<DlrPDIRequestDtl>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DlrPDIRequestId, x.VIN }).IsUnique();
            e.HasOne(x => x.Request).WithMany(x => x.Details).HasForeignKey(x => x.DlrPDIRequestId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstBOM>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.BOMCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstBOMDtl>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.BOMId, x.PartCode }).IsUnique();
            e.Property(x => x.QtyMin).HasPrecision(18, 2);
            e.HasOne(x => x.Bom).WithMany(x => x.Details).HasForeignKey(x => x.BOMId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstCalendar>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CalendarType, x.Date }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstCompartment>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CompartmentCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // ===== WAVE 7 =====
        b.Entity<MstTempPrintType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TempPrintType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstTempPrintGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TempPrintType, x.DealerCode });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<DlrMstDealerContractFormPrint>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TempPrint }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.TempPrintType });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<FileSvFile>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.FileId }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.RefNo, x.RefType });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<JdpMstJDPowerTerm>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.JDPTermCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<JdpMstJDPowerTermDtl>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.JdpTermId, x.VIN }).IsUnique();
            e.HasOne(x => x.Term).WithMany(x => x.Details).HasForeignKey(x => x.JdpTermId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SysObject>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ObjectCode, x.PartnerCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MapSGSO>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode, x.ObjectCode, x.DealerCode, x.PartnerCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SysGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode, x.DealerCode, x.PartnerCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SysUser>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode, x.PartnerCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MapSGSU>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode, x.UserCode, x.SUDealerCode, x.PartnerCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstCarModelStd>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ModelCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstDealerBankAccount>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.AccountNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstDealer>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // ===== WAVE 8 =====
        b.Entity<MstDealerTargetType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TargetTypeCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstDealerTarget>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TargetYear }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstDealerTargetDetail>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerTargetId, x.DealerCode, x.TargetMonth, x.TargetTypeCode }).IsUnique();
            e.HasOne(x => x.Target).WithMany(x => x.Details).HasForeignKey(x => x.DealerTargetId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstDeliveryLocation>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.DeliveryLocationCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstDistrict>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProvinceCode, x.DistrictCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstParam>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.ParamType, x.ParamCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstPlateColor>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.PlateColorCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstProvince>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProvinceCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstStaff>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.StaffCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // ===== WAVE 9 =====
        b.Entity<MstDeliveryForm>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DeliveryFormCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstVINModelOrginal>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.VINCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerEngineer>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.EngineerNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ReqPartPrice>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ReqPartPriceNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ReqPartPriceDtl>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ReqPartPriceId, x.DMSPartCode });
            e.Property(x => x.TSTPrice).HasPrecision(18, 2);
            e.HasOne(x => x.ReqPartPrice).WithMany(x => x.Details).HasForeignKey(x => x.ReqPartPriceId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // ===== WAVE 10 =====
        b.Entity<SerGroupRepair>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.GroupRNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstLocation>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.LocationCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // ===== WAVE 11 =====
        b.Entity<SerMstTradeMark>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.TradeMarkCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstModel>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.TradeMarkCode, x.ModelName });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstCustomerType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.CusTypeName }).IsUnique();
            e.Property(x => x.CusFactor).HasPrecision(18, 4);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstCusServiceFactor>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.SerID, x.CusTypeID }).IsUnique();
            e.Property(x => x.Factor).HasPrecision(18, 4);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstROMaintanceSetting>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Km }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstROWarrantyPhotoType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ROWPTCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstROWarrantyTypePhotoType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ROWTID, x.ROWPTCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstROWarrantyWork>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ROWWorkCode }).IsUnique();
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.RatePrice).HasPrecision(18, 2);
            e.Property(x => x.RateHour).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // ===== WAVE 12 =====
        b.Entity<SerInvStock>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.StockNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerInvPartPrice>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.PartID, x.DateEffect });
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerInvStockOutOrder>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.StockOutOrderNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerInvStockOutOrderDetail>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.StockOutOrderID, x.PartID });
            e.Property(x => x.OrderQuantity).HasPrecision(18, 2);
            e.Property(x => x.Quantity).HasPrecision(18, 2);
            e.Property(x => x.SOOQuantity).HasPrecision(18, 2);
            e.Property(x => x.SOQuantity).HasPrecision(18, 2);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.Property(x => x.MSTPrice).HasPrecision(18, 2);
            e.Property(x => x.MSTVAT).HasPrecision(18, 2);
            e.Property(x => x.InstockQuantity).HasPrecision(18, 2);
            e.HasOne(x => x.StockOutOrder).WithMany(x => x.Details).HasForeignKey(x => x.StockOutOrderID).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerInvStockAdj>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.StockAdjNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerInvStockAdjDetail>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.StockAdjId, x.PartID });
            e.Property(x => x.Quantity).HasPrecision(18, 2);
            e.Property(x => x.BalanceQuantity).HasPrecision(18, 2);
            e.HasOne(x => x.StockAdj).WithMany(x => x.Details).HasForeignKey(x => x.StockAdjId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerServicePackage>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.ServicePackageNo }).IsUnique();
            e.Property(x => x.TakingTime).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerServicePackageServiceItem>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ServicePackageID, x.SerID });
            e.Property(x => x.Factor).HasPrecision(18, 4);
            e.Property(x => x.ActManHour).HasPrecision(18, 2);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasOne(x => x.ServicePackage).WithMany(x => x.ServiceItems).HasForeignKey(x => x.ServicePackageID).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerServicePackagePartItem>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ServicePackageID, x.PartID });
            e.Property(x => x.Factor).HasPrecision(18, 4);
            e.Property(x => x.Quantity).HasPrecision(18, 2);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasOne(x => x.ServicePackage).WithMany(x => x.PartItems).HasForeignKey(x => x.ServicePackageID).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerInsuranceContract>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.InContractNo }).IsUnique();
            e.Property(x => x.PaymentLimit).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCustomerGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.GroupNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCustomerGroupCustomer>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CustomerGroupId, x.CusID }).IsUnique();
            e.HasOne(x => x.CustomerGroup).WithMany(x => x.Customers).HasForeignKey(x => x.CustomerGroupId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerAssignmentWork>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.ROID }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerAssignmentWorkEngineer>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.AssignmentWorkId, x.EngineerID, x.WorkType });
            e.HasOne(x => x.AssignmentWork).WithMany(x => x.Engineers).HasForeignKey(x => x.AssignmentWorkId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // Wave 13 entities
        b.Entity<SerPayment>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.PaymentNo }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.PaymentType });
            e.Property(x => x.PaymentAmount).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId && x.CancelledAt == null);
        });
        b.Entity<SerPaymentDetail>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.PaymentID, x.CusDebitID });
            e.Property(x => x.PaymentDetailAmount).HasPrecision(18, 2);
            e.HasOne(x => x.Payment).WithMany(x => x.Details).HasForeignKey(x => x.PaymentID).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<TSTMstPartType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TypeCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<TSTMstPartGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<TSTMstPart>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TSTPartCode }).IsUnique();
            e.Property(x => x.TSTPrice).HasPrecision(18, 2);
            e.Property(x => x.TSTPriceBefore).HasPrecision(18, 2);
            e.Property(x => x.VAT).HasPrecision(18, 2);
            e.Property(x => x.TSTCost).HasPrecision(18, 2);
            e.Property(x => x.TSTWarrantyPrice).HasPrecision(18, 2);
            e.Property(x => x.MinOrderQuantity).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<TSTMstExchangeUnit>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TSTPartCode }).IsUnique();
            e.Property(x => x.ExchangeRate).HasPrecision(18, 4);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // Wave 14 entities
        b.Entity<SerCustomerCare24h>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.Status });
            e.HasIndex(x => new { x.OrgId, x.ROID });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCustomerCare72h>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.Status });
            e.HasIndex(x => new { x.OrgId, x.ROID });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCustomerCareBth>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.Status });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerCustomerCareMace>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.Status });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstFilePathVideo>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.FilePathVideoCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstModelAudImage>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ReceptionFAudType, x.ModelCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerReceptionF>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.ReceptionFNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerReceptionFDtl>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ReceptionFId, x.ReceptionFAudCode });
            e.HasOne(x => x.ReceptionF).WithMany(x => x.Details).HasForeignKey(x => x.ReceptionFId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerReceptionFAttachFile>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ReceptionFId, x.FileIndex });
            e.HasOne(x => x.ReceptionF).WithMany(x => x.AttachFiles).HasForeignKey(x => x.ReceptionFId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerPartOO>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.OOPlateNo, x.PartCode }).IsUnique();
            e.Property(x => x.SoLuongNo).HasPrecision(18, 2);
            e.Property(x => x.SoLuongTra).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerMstPartSP>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.PartID }).IsUnique();
            e.Property(x => x.InStockQuantity).HasPrecision(18, 2);
            e.Property(x => x.MinQuantity).HasPrecision(18, 2);
            e.Property(x => x.SSPDQuantityShare).HasPrecision(18, 2);
            e.Property(x => x.QuantityShare).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SPSharePartDetail>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.PartID });
            e.Property(x => x.QuantityShare).HasPrecision(18, 2);
            e.Property(x => x.SOPrice).HasPrecision(18, 2);
            e.Property(x => x.InStockQuantity).HasPrecision(18, 2);
            e.Property(x => x.MinQuantity).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // Wave 15 entities
        b.Entity<SerROHistory>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.ROID, x.Status });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerInvStockOutOrderStockOut>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.ROID });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstProductLookup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProductCodeUser }).IsUnique();
            e.Property(x => x.QtyOrderMin).HasPrecision(18, 2);
            e.Property(x => x.VATRate).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstProductLookupPrice>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProductCodeUser, x.OrderType });
            e.Property(x => x.PriceBeforeVAT).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstProductLookupInv>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProductCodeUser }).IsUnique();
            e.Property(x => x.QtyDA).HasPrecision(18, 2);
            e.Property(x => x.QtyCM).HasPrecision(18, 2);
            e.Property(x => x.QtyHM).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ShpShippingNoteDtl>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.ShpNoteNo, x.ProductCodeUser });
            e.Property(x => x.VATRate).HasPrecision(18, 2);
            e.Property(x => x.Quantity).HasPrecision(18, 2);
            e.Property(x => x.UPAfterDC).HasPrecision(18, 2);
            e.Property(x => x.TPAfterDC).HasPrecision(18, 2);
            e.Property(x => x.ValVAT).HasPrecision(18, 2);
            e.Property(x => x.TPAfterVAT).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        ApplyDealerScope(b);   // cuối cùng: gộp vào bộ lọc tổ chức đã đặt ở trên
    }

    public override int SaveChanges() { StampOrg(); GuardDealerWrites(); return base.SaveChanges(); }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default) { StampOrg(); GuardDealerWrites(); return base.SaveChangesAsync(ct); }
    private void StampOrg()
    {
        foreach (var e in ChangeTracker.Entries<IOrgOwned>())
            if (e.State == EntityState.Added) e.Entity.OrgId = _orgId;   // không nhận mã tổ chức từ thân yêu cầu
            else if (e.State == EntityState.Modified && e.Property(x => x.OrgId).IsModified) e.Entity.OrgId = e.Property(x => x.OrgId).OriginalValue;
    }
}
