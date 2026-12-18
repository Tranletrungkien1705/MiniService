using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerRoCreateUpdateDto
{
    public SerRoHeaderDto? Ser_RO { get; set; }
    public List<SerRoServiceItemDto>? Lst_Ser_ROServiceItems { get; set; }
    public List<SerRoPartItemDto>? Lst_Ser_ROPartItems { get; set; }
}

public class SerRoHeaderDto
{
    public int? ROID { get; set; }
    public string? DealerCode { get; set; }
    public string? RONo { get; set; }
    public string? FlagPause { get; set; }
    public string? Remark { get; set; }
    public string? SRPDDHRemark { get; set; }
    public string? Creator { get; set; }
    public string? Assistant { get; set; }
    public string? Engineer { get; set; }
    public string? QA { get; set; }
    public string? Operator { get; set; }
    public string? QuanDoc { get; set; }
    public int? CusID { get; set; }
    public string? CusName { get; set; }
    public string? CusAddress { get; set; }
    public string? CusTel { get; set; }
    public string? CusMobile { get; set; }
    public string? CusTaxCode { get; set; }
    public string? CusTypeID { get; set; }
    public string? IDCardNo { get; set; }
    public int? CarID { get; set; }
    public string? ModelID { get; set; }
    public string? ModelCode { get; set; }
    public string? ModelName { get; set; }
    public string? PlateNo { get; set; }
    public string? FrameNo { get; set; }
    public string? EngineNo { get; set; }
    public string? ColorCode { get; set; }
    public string? TradeMarkCode { get; set; }
    public string? TradeMarkName { get; set; }
    public string? BatteryNo { get; set; }
    public string? SerialNo { get; set; }
    public int? Km { get; set; }
    public DateTime? CheckInDate { get; set; }
    public DateTime? ScheduleDate { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? FinishedDate { get; set; }
    public DateTime? CheckEndDate { get; set; }
    public DateTime? PlanedDeliveryDate { get; set; }
    public DateTime? ActualDeliveryDate { get; set; }
    public decimal? PlanedDuration { get; set; }
    public decimal? TotalActHours { get; set; }
    public string? CusRequest { get; set; }
    public string? CarStatus { get; set; }
    public string? CusWaiting { get; set; }
    public string? CarWashRequested { get; set; }
    public string? UseSHPart { get; set; }
    public string? PayByCard { get; set; }
    public string? IsReRepair { get; set; }
    public string? IsCusPaymentAll { get; set; }
    public string? FlagOnlyPoint { get; set; }
    public string? FlagBackLSC { get; set; }
    public DateTime? ReminderMaintanceDate { get; set; }
    public int? ReminderMaintanceKm { get; set; }
    public string? WorkDoneSoon { get; set; }
    public string? ROType { get; set; }
    public string? TermsOfRepair { get; set; }
    public string? LevelOfInspection { get; set; }
    public string? InsNo { get; set; }
    public string? InsName { get; set; }
    public string? InsAddress { get; set; }
    public string? InsPhone { get; set; }
    public string? InsTaxCode { get; set; }
    public decimal? InsuranceMienThuong { get; set; }
    public decimal? InsuranceCheTai { get; set; }
    public decimal? InsuranceDeductible { get; set; }
    public string? AdvisoryCode { get; set; }
    public string? AdvisoryPhone { get; set; }
    public string? AppId { get; set; }
    public string? ReceptionFNo { get; set; }
    public string? DlrPDIReqNo { get; set; }
    public decimal? AmountFromMC { get; set; }
    public decimal? AmountDiscountOther { get; set; }
    public string? CardNo { get; set; }
    public string? MemberNo { get; set; }
    public string? CardNoInv { get; set; }
    public string? CardTypeInv { get; set; }
    public string? CardTypeExpectInv { get; set; }
    public decimal? PointTotal { get; set; }
    public decimal? PointEndInv { get; set; }
    public decimal? AmountEndInv { get; set; }
    public decimal? PointRankTotalInv { get; set; }
    public decimal? PointConsumptionPrm { get; set; }
    public decimal? PointVoucher { get; set; }
    public string? TargetStatus { get; set; }
}

public class SerRoServiceItemDto
{
    public int? ItemID { get; set; }
    public string? SerID { get; set; }
    public string? SerCode { get; set; }
    public string? SerName { get; set; }
    public decimal? StdManHour { get; set; }
    public decimal? ActManHour { get; set; }
    public decimal? Factor { get; set; }
    public decimal? Price { get; set; }
    public decimal? VAT { get; set; }
    public string? Note { get; set; }
    public string? ROType { get; set; }
    public string? ExpenseType { get; set; }
    public string? WarrantyStatus { get; set; }
    public decimal? InsurancePrice { get; set; }
    public string? CamID { get; set; }
    public string? CamMarketingNo { get; set; }
    public string? EngineerID { get; set; }
    public string? EngineerName { get; set; }
    public string? GroupRID { get; set; }
    public string? GroupRName { get; set; }
    public string? FlagAccrual { get; set; }
    public string? Remark { get; set; }
    public string? Status { get; set; }
    public string? FlagWarranty { get; set; }
    public string? NguyenNhan { get; set; }
    public string? Result { get; set; }
}

public class SerRoPartItemDto
{
    public int? ItemID { get; set; }
    public int? PartID { get; set; }
    public string? PartCode { get; set; }
    public string? EngName { get; set; }
    public string? VieName { get; set; }
    public string? Unit { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? Need { get; set; }
    public decimal? Price { get; set; }
    public decimal? Factor { get; set; }
    public decimal? VAT { get; set; }
    public string? Note { get; set; }
    public string? ROType { get; set; }
    public string? ExpenseType { get; set; }
    public string? WarrantyStatus { get; set; }
    public decimal? InsurancePrice { get; set; }
    public string? CamMarketingNo { get; set; }
    public decimal? InventoryQuantity { get; set; }
    public string? CamID { get; set; }
    public string? PartPriceID { get; set; }
    public decimal? SIPPPrice { get; set; }
    public string? FlagAccrual { get; set; }
    public string? Remark { get; set; }
    public string? FlagInTST { get; set; }
    public string? FlagAccessory { get; set; }
    public string? TypeName { get; set; }
    public string? FlagPTC { get; set; }
}

public class SerInvoiceDebitDto
{
    public int? CusDebitID { get; set; }
    public int? ROID { get; set; }
    public int? CusID { get; set; }
    public decimal? DebitAmount { get; set; }
    public DateTime? DebitDate { get; set; }
    public string? Note { get; set; }
    public string? InsNo { get; set; }
    public string? DebitType { get; set; }
}

public class SerROAttachmentUploadDto
{
    public int? ROID { get; set; }
    public List<SerROAttachmentItemDto>? Lst_Ser_ROAttachment { get; set; }
}

public class SerROAttachmentItemDto
{
    public string? AttachmentType { get; set; }
    public string? ImagePath { get; set; }
    public string? ImageName { get; set; }
    public string? ROWPTCode { get; set; }
    public string? Remark { get; set; }
    public string? FlagHMC { get; set; }
}

public class SerInsuranceAttachmentCreateDto
{
    public int? ROID { get; set; }
    public List<SerInsuranceAttachmentItemDto>? Lst_Ser_InsuranceAttachment { get; set; }
}

public class SerInsuranceAttachmentItemDto
{
    public string? Code { get; set; }
    public string? Name { get; set; }
    public string? Note { get; set; }
    public string? MstAttachmentID { get; set; }
}

public class SerMemberVoucherSaveDto
{
    public int? ROID { get; set; }
    public string? MemberNo { get; set; }
    public List<SerMemberVoucherItemDto>? Lst_Ser_RO_MemberVoucher { get; set; }
}

public class SerMemberVoucherItemDto
{
    public string? Check { get; set; }
    public string? VoucherNo { get; set; }
    public decimal PointVCTotal { get; set; }
    public decimal PointVCRemain { get; set; }
    public decimal PointVCLimit { get; set; }
    public DateTime? PointExpireDate { get; set; }
    public decimal PointVCUse { get; set; }
    public string? FlagActive { get; set; }
    public string? FlagEdit { get; set; }
}

public interface ISerRoCanonicalService
{
    Task<SerPagedData<object>> SearchForStockOutOrderAsync(string? dealerCode, DateTime? checkInFrom, DateTime? checkInTo, string? plateNo, string? roNo, string? cusName, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByRoIdAsync(int roId, string? callerDealerCode = null);
    Task<SerApiResult<object>> GetByKeyNoAsync(string? searchType, string? keyNo);
    Task<SerApiResult<object>> CopyByRoIdAsync(int roId, string actor);
    Task<SerApiResult<object>> CheckUserEditRoIdAsync(int roId, string actor);
    Task<SerApiResult<object>> CreateAsync(SerRoCreateUpdateDto dto, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerRoCreateUpdateDto dto, string actor);
    Task<SerApiResult<object>> UpdateMaintanceAsync(SerRoHeaderDto dto, string actor);
    Task<SerApiResult<object>> UpdatePlanedDeliveryDateAsync(SerRoHeaderDto dto, string actor);
    Task<SerApiResult<object>> DeleteAsync(int roId);
    Task<SerApiResult<object>> UpdateStatusToRespondingAsync(int roId, string actor);
    Task<SerApiResult<object>> UpdateStatusToWait4PartAsync(int roId, string actor);
    Task<SerApiResult<object>> CreateROAsync(int roId, string actor);
    Task<SerApiResult<object>> UpdateROAsync(SerRoHeaderDto dto, string actor);
    Task<SerApiResult<object>> UpdateServiceItemsStatusAsync(int roId, List<SerRoServiceItemDto> items, string actor);
    Task<SerApiResult<object>> UpdateStatusToCheckEndAsync(int roId, string actor);
    Task<SerApiResult<object>> UpdateStatusToPaidAsync(SerRoHeaderDto dto, string actor);
    Task<SerApiResult<object>> UpdateStatusToFinishedAsync(int roId, string actor);
    Task<SerApiResult<object>> UpdateStatusToRejectROAsync(int roId, DateTime? rejectDate, string? rejectNote, string actor);
    Task<SerApiResult<object>> GetInvoiceByRoIdAsync(int roId);
    Task<SerApiResult<object>> GetInvoiceByKeyNoAsync(string? searchType, string? keyNo);
    Task<SerApiResult<object>> GetCardForInvoiceAsync(int roId);
    Task<SerApiResult<object>> CheckCarExistCardAsync(string? plateNo, string? frameNo);
    Task<SerApiResult<object>> CheckAndGetMoreInforAsync(int? roId, int? cusId, int? carId, string? memberNo);
    Task<SerApiResult<object>> GetMemberVoucherAsync(int roId, string? memberNo);
    Task<SerApiResult<object>> SaveMemberVoucherAsync(SerMemberVoucherSaveDto dto, string actor);
    Task<SerApiResult<object>> GetInvoiceDebitByRoIdAsync(int roId);
    Task<SerApiResult<object>> CreateInvoiceDebitAsync(SerInvoiceDebitDto dto, string actor);
    Task<SerApiResult<object>> UpdateInvoiceDebitAsync(SerInvoiceDebitDto dto, string actor);
    Task<SerApiResult<object>> DeleteInvoiceDebitAsync(int cusDebitId);
    Task<SerApiResult<object>> GetForWarrantyAsync(int roId);
    Task<SerApiResult<object>> GetForSerAppAsync(int roId);
    Task<SerApiResult<object>> GetAttachmentsAsync(int roId);
    Task<SerApiResult<object>> UploadAttachmentsAsync(SerROAttachmentUploadDto dto, string actor);
    Task<SerApiResult<object>> RemoveAttachmentAsync(int fileId);
    Task<SerApiResult<object>> GetInsuranceAttachmentsAsync(int roId);
    Task<SerApiResult<object>> CreateInsuranceAttachmentsAsync(SerInsuranceAttachmentCreateDto dto, string actor);
    Task<SerApiResult<object>> GetOrCreateStockOutOrderAsync(int roId, string actor);
    Task<SerApiResult<object>> BuildPrintDataAsync(int roId, string reportType, string? printType = null, string? accountNo = null);
    Task<SerApiResult<string>> BuildExportCsvAsync(int roId, string reportType);
}

public class SerRoCanonicalService(AppDbContext db, IRoService legacyRoSvc) : ISerRoCanonicalService
{
    private static SerApiResult<object> Fail(int httpStatus, string errCode, string msg)
        => new(false, httpStatus, errCode, msg, null);

    private static SerApiResult<object> Ok(object data, string? msg = null)
        => new(true, 200, "0", msg, data);

    private static decimal RoundVnd(decimal v) => Math.Round(v, 0, MidpointRounding.AwayFromZero);

    private static (decimal serviceBeforeVat, decimal serviceVat, decimal partBeforeVat, decimal partVat, decimal customerPayment, decimal insurancePayment, decimal warrantyPayment, decimal localPayment) ComputeTotals(RepairOrder ro)
    {
        decimal srvBefore = 0, srvVat = 0, prtBefore = 0, prtVat = 0;
        decimal cusPay = 0, insPay = 0, warPay = 0, locPay = 0;

        foreach (var l in ro.Lines)
        {
            var before = l.BeforeVatAmount;
            var vat = l.VatAmount;
            var after = before + vat;
            if (l.Type == LineType.Labor) { srvBefore += before; srvVat += vat; }
            else { prtBefore += before; prtVat += vat; }

            var exp = (l.ExpenseType ?? "ROREPAIR").ToUpperInvariant();
            if (exp == "ROINSURANCE")
            {
                if (l.InsurancePrice > 0)
                {
                    insPay += l.InsurancePrice;
                    cusPay += Math.Max(0, after - l.InsurancePrice);
                }
                else insPay += after;
            }
            else if (exp == "ROWARRANTY") warPay += after;
            else if (exp == "LOCAL") locPay += after;
            else cusPay += after;
        }
        return (RoundVnd(srvBefore), RoundVnd(srvVat), RoundVnd(prtBefore), RoundVnd(prtVat),
            RoundVnd(cusPay), RoundVnd(insPay), RoundVnd(warPay), RoundVnd(locPay));
    }

    private static decimal ComputeDefaultDebitAmount(RepairOrder ro)
    {
        decimal partNoIns = 0, partTaxNoIns = 0, srvNoIns = 0, srvTaxNoIns = 0;
        foreach (var l in ro.Lines)
        {
            var exp = (l.ExpenseType ?? "ROREPAIR").ToUpperInvariant();
            var baseAmt = l.BeforeVatAmount;
            var taxAmt = l.VatAmount;
            if (l.Type == LineType.Part)
            {
                if (exp != "ROINSURANCE")
                {
                    partNoIns += baseAmt;
                    partTaxNoIns += taxAmt;
                }
                else if (l.InsurancePrice > 0)
                {
                    partNoIns += baseAmt;
                    partTaxNoIns += taxAmt - l.InsurancePrice;
                }
            }
            else
            {
                if (exp != "ROINSURANCE")
                {
                    srvNoIns += baseAmt;
                    srvTaxNoIns += taxAmt;
                }
                else if (l.InsurancePrice > 0)
                {
                    srvNoIns += baseAmt;
                    srvTaxNoIns += taxAmt - l.InsurancePrice;
                }
            }
        }
        return RoundVnd(partNoIns) + RoundVnd(partTaxNoIns) + RoundVnd(srvNoIns) + RoundVnd(srvTaxNoIns) - ro.AmountFromMC;
    }

    private static object ProjectRO(RepairOrder r, string? callerDealerCode = null)
    {
        var totals = ComputeTotals(r);
        var defaultDebit = ComputeDefaultDebitAmount(r);
        bool sameDealer = string.IsNullOrWhiteSpace(callerDealerCode)
            || string.Equals(r.DealerCode, callerDealerCode.Trim(), StringComparison.OrdinalIgnoreCase);

        return new
        {
            ser_RO = new
            {
                roID = r.Id, dealerCode = r.DealerCode, roNo = r.Code,
                roRoNo = "BG-" + r.Code,
                normalizedRONo = sameDealer ? "LS-" + r.Code : "******",
                normalizedCreator = sameDealer ? r.CreatedBy : "******",
                flagPause = r.FlagPause, remark = r.Remark, srpddhRemark = r.SRPDDHRemark,
                creator = r.CreatedBy, createdDate = r.CreatedAt,
                assistant = r.ServiceAdvisor, engineer = r.Technician, qa = r.QA, @operator = r.Operator, quanDoc = r.QuanDoc,
                cusID = r.CustomerId, ownerName = r.Customer?.Name,
                cusName = r.CusName ?? r.Customer?.Name, cusAddress = r.CusAddress ?? r.Customer?.Address,
                cusTel = r.CusTel ?? r.Customer?.Tel, cusMobile = r.CusMobile ?? r.Customer?.Mobile ?? r.Customer?.Phone,
                cusTaxCode = r.CusTaxCode ?? r.Customer?.TaxCode, taxCode = r.CusTaxCode ?? r.Customer?.TaxCode,
                cusTypeID = r.CusTypeID ?? r.Customer?.CusTypeID, idCardNo = r.IDCardNo ?? r.Customer?.IDCardNo,
                scheduleDate = r.ScheduleDate, checkInDate = r.IntakeAt ?? r.CreatedAt,
                startDate = r.StartDate, finishedDate = r.FinishedDate, checkEndDate = r.CheckEndDate,
                planedDeliveryDate = r.ExpectedDelivery, actualDeliveryDate = r.FinishedAt,
                planedDuration = r.PlanedDuration, totalActHours = r.TotalActHours,
                cusRequest = r.CustomerRequest, carStatus = r.IntakeNote,
                cusWaiting = r.CusWaiting, carWashRequested = r.CarWashRequested, useSHPart = r.UseSHPart,
                payByCard = r.PayByCard, isReRepair = r.IsReRepair, isCusPaymentAll = r.IsCusPaymentAll,
                flagOnlyPoint = r.FlagOnlyPoint, flagBackLSC = r.FlagBackLSC,
                km = r.Odometer, status = SerRoStageCode.ToCode(r.Status), statusEnum = (int)r.Status,
                statusName = SerRoStageCode.StatusNameVi(r.Status),
                reminderMaintanceDate = r.ReminderMaintanceDate, reminderMaintanceKm = r.ReminderMaintanceKm,
                workDoneSoon = r.WorkDoneSoon, roType = r.ROType, termsOfRepair = r.TermsOfRepair,
                levelOfInspection = r.LevelOfInspection,
                carID = r.CarId, modelID = r.ModelID ?? r.Car?.ModelID, modelCode = r.ModelCode ?? r.Car?.ModelCode,
                modelName = r.ModelName ?? r.Car?.Model, plateNo = r.PlateNo ?? r.Car?.Plate,
                frameNo = r.FrameNo ?? r.Car?.Vin, engineNo = r.EngineNo ?? r.Car?.EngineNo,
                colorCode = r.ColorCode ?? r.Car?.Color, tradeMarkCode = r.TradeMarkCode ?? r.Car?.TradeMarkCode,
                tradeMarkName = r.TradeMarkName ?? r.Car?.TradeMarkName,
                trademarkNameModel = $"{r.TradeMarkName ?? r.Car?.TradeMarkName} - {r.ModelName ?? r.Car?.Model}".Trim(' ', '-'),
                batteryNo = r.BatteryNo ?? r.Car?.BatteryNo, serialNo = r.SerialNo ?? r.Car?.SerialNo,
                warrantyRegistrationDate = r.Car?.WarrantyRegistrationDate, warrantyExpiresDate = r.Car?.WarrantyExpiresDate,
                warrantyKM = r.Car?.WarrantyKM,
                insNo = r.InsNo ?? r.Car?.InsNo, insName = r.InsName ?? r.Car?.InsName,
                insAddress = r.InsAddress ?? r.Car?.InsAddress, insPhone = r.InsPhone ?? r.Car?.InsPhone,
                insTaxCode = r.InsTaxCode ?? r.Car?.InsTaxCode,
                insuranceMienThuong = r.InsuranceMienThuong, insuranceCheTai = r.InsuranceCheTai,
                insuranceDeductible = r.InsuranceDeductible,
                invoiceBy = r.InvoiceBy, advisoryCode = r.AdvisoryCode, advisoryPhone = r.AdvisoryPhone,
                stockOutOrderID = r.StockOutOrderID, rowid = r.ROWID, appId = r.AppId,
                receptionFNo = r.ReceptionFNo, dlrPDIReqNo = r.DlrPDIReqNo,
                modifyDate = r.ModifyDate, modifyBy = r.ModifyBy, roCreateBy = r.ROCreateBy, roCreateDate = r.ROCreateDate,
                paidCreatedDate = r.PaidCreatedDate, rejectDate = r.RejectDate, rejectNote = r.RejectNote,
                amountFromMC = r.AmountFromMC, amountDiscountOther = r.AmountDiscountOther,
                cardNo = r.CardNo, memberNo = r.MemberNo, cardNoInv = r.CardNoInv,
                cardTypeInv = r.CardTypeInv, cardTypeExpectInv = r.CardTypeExpectInv,
                pointTotal = r.PointTotal, pointEndInv = r.PointEndInv, amountEndInv = r.AmountEndInv,
                pointRankTotalInv = r.PointRankTotalInv, pointConsumptionPrm = r.PointConsumptionPrm, pointVoucher = r.PointVoucher,
                eInvoiceCode = r.EInvoiceCode, eInvoiceStatus = r.EInvoiceStatus, loyaltyInfo = r.LoyaltyInfo
            },
            lst_Ser_ROServiceItems = r.Lines.Where(l => l.Type == LineType.Labor).Select(l => new
            {
                itemID = l.Id, roID = l.ROId, serID = l.SerId, serCode = l.ItemCode, serName = l.Name,
                stdManHour = l.StdManHour, actManHour = l.ActManHour, factor = l.Factor,
                price = l.UnitPrice, vat = l.VAT, note = l.Note, roType = l.ROType,
                expenseType = l.ExpenseType, warrantyStatus = l.WarrantyStatus, insurancePrice = l.InsurancePrice,
                camID = l.CamId, camMarketingNo = l.CamMarketingNo,
                engineerID = l.EngineerId, engineerName = l.EngineerName, groupRID = l.GroupRId, groupRName = l.GroupRName,
                flagAccrual = l.FlagAccrual, remark = l.Remark, status = l.Status,
                flagWarranty = l.FlagWarranty, nguyenNhan = l.NguyenNhan, result = l.Result,
                beforeVat = l.BeforeVatAmount, vatAmount = l.VatAmount, afterVat = l.AfterVatAmount
            }).ToList(),
            lst_Ser_ROPartItems = r.Lines.Where(l => l.Type == LineType.Part).Select(l => new
            {
                itemID = l.Id, roID = l.ROId, partID = l.PartId, partCode = l.ItemCode, engName = l.EngName,
                vieName = l.Name, unit = l.Unit, quantity = l.Quantity, need = l.Need,
                price = l.UnitPrice, factor = l.Factor, vat = l.VAT, note = l.Note, roType = l.ROType,
                expenseType = l.ExpenseType, warrantyStatus = l.WarrantyStatus, insurancePrice = l.InsurancePrice,
                camMarketingNo = l.CamMarketingNo, inventoryQuantity = l.InventoryQuantity, camID = l.CamId,
                partPriceID = l.PartPriceId, sippPrice = l.SIPPPrice, flagAccrual = l.FlagAccrual,
                remark = l.Remark, flagInTST = l.FlagInTST, flagAccessory = l.FlagAccessory,
                typeName = l.TypeName, flagPTC = l.FlagPTC,
                beforeVat = l.BeforeVatAmount, vatAmount = l.VatAmount, afterVat = l.AfterVatAmount
            }).ToList(),
            summary = new
            {
                totals.serviceBeforeVat, totals.serviceVat, totals.partBeforeVat, totals.partVat,
                totalBeforeVat = totals.serviceBeforeVat + totals.partBeforeVat,
                totalVat = totals.serviceVat + totals.partVat,
                totalAfterVat = totals.serviceBeforeVat + totals.serviceVat + totals.partBeforeVat + totals.partVat,
                totals.customerPayment, totals.insurancePayment, totals.warrantyPayment, totals.localPayment,
                defaultDebitAmount = defaultDebit,
                amountFinal = Math.Max(0, totals.customerPayment - r.AmountFromMC - r.AmountDiscountOther)
            }
        };
    }

    public async Task<SerPagedData<object>> SearchForStockOutOrderAsync(
        string? dealerCode, DateTime? checkInFrom, DateTime? checkInTo, string? plateNo, string? roNo, string? cusName,
        int pageIndex, int pageSize)
    {
        pageIndex = Math.Max(0, pageIndex);
        pageSize = pageSize <= 0 ? 10 : Math.Min(pageSize, 500);

        var q = db.ROs.AsNoTracking().Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines).AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode)) q = q.Where(r => r.DealerCode == dealerCode.Trim());
        if (checkInFrom.HasValue) q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) >= checkInFrom.Value.Date);
        if (checkInTo.HasValue) q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) < checkInTo.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(roNo))
        {
            var clean = roNo.Trim();
            if (clean.StartsWith("BG-", StringComparison.OrdinalIgnoreCase) || clean.StartsWith("LS-", StringComparison.OrdinalIgnoreCase))
                clean = clean[3..];
            q = q.Where(r => r.Code == clean);
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var exactCus = cusName.Trim();
            q = q.Where(r => (r.CusName ?? r.Customer.Name) == exactCus);
        }

        var list = await q.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).AsNoTracking().ToListAsync();
        var normPlate = SerCustomerCarService.NormPlate(plateNo);
        if (!string.IsNullOrWhiteSpace(normPlate))
            list = list.Where(r => string.Equals(SerCustomerCarService.NormPlate(r.PlateNo ?? r.Car.Plate), normPlate, StringComparison.OrdinalIgnoreCase)).ToList();

        var total = list.Count;
        var pageCount = (int)Math.Ceiling(total / (double)pageSize);
        var items = list.Skip(pageIndex * pageSize).Take(pageSize).Select(r => (object)new
        {
            roID = r.Id, roNo = r.Code, roRoNo = "BG-" + r.Code, dealerCode = r.DealerCode,
            plateNo = r.PlateNo ?? r.Car.Plate, frameNo = r.FrameNo ?? r.Car.Vin,
            cusID = r.CustomerId, cusName = r.CusName ?? r.Customer.Name,
            checkInDate = r.IntakeAt ?? r.CreatedAt, planedDeliveryDate = r.ExpectedDelivery,
            status = SerRoStageCode.ToCode(r.Status), statusName = SerRoStageCode.StatusNameVi(r.Status),
            stockOutOrderID = r.StockOutOrderID,
            partCount = r.Lines.Count(l => l.Type == LineType.Part),
            serviceCount = r.Lines.Count(l => l.Type == LineType.Labor),
            totalAfterVat = r.TotalAfterVat
        }).ToList();

        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByRoIdAsync(int roId, string? callerDealerCode = null)
    {
        if (roId <= 0) return Fail(400, "SerRO_GetByROIDDL_ROIDEmpty", "Thiếu mã báo giá/lệnh SC (ROID).");
        var ro = await db.ROs.AsNoTracking().Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_ROIDNotFound", "Không tìm thấy RO.");
        // Chặn đọc chéo đại lý: caller có DealerCode khác RO → coi như không tồn tại (không lộ dữ liệu).
        if (!string.IsNullOrWhiteSpace(callerDealerCode)
            && !string.Equals(ro.DealerCode?.Trim(), callerDealerCode.Trim(), StringComparison.OrdinalIgnoreCase))
            return Fail(403, "SerRO_GetByROIDDL_DealerForbidden", "Không có quyền truy cập RO của đại lý khác.");
        return Ok(ProjectRO(ro, callerDealerCode));
    }

    public async Task<SerApiResult<object>> GetByKeyNoAsync(string? searchType, string? keyNo)
    {
        if (string.IsNullOrWhiteSpace(searchType))
            return Fail(400, "SerRO_GetByKeyNoDL_SearchTypeEmpty", "Thiếu loại tìm kiếm (SearchType).");
        if (string.IsNullOrWhiteSpace(keyNo))
            return Fail(400, "SerRO_GetByKeyNoDL_KeyNoEmpty", "Thiếu giá trị tìm kiếm (KeyNo).");

        var st = searchType.Trim().ToUpperInvariant();
        var k = keyNo.Trim();
        var q = db.ROs.AsNoTracking().Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines).AsQueryable();

        RepairOrder? ro = st switch
        {
            "RO" or "RONO" or "BG" or "LS" or "QUOTATION" => await q.FirstOrDefaultAsync(r => r.Code == (k.StartsWith("BG-") || k.StartsWith("LS-") ? k.Substring(3) : k)),
            "PLATENO" or "PLATE" => (await q.OrderByDescending(r => r.Id).ToListAsync()).FirstOrDefault(r => SerCustomerCarService.NormPlate(r.PlateNo ?? r.Car.Plate) == SerCustomerCarService.NormPlate(k)),
            "FRAMENO" or "VIN" => await q.OrderByDescending(r => r.Id).FirstOrDefaultAsync(r => r.FrameNo == k || r.Car.Vin == k),
            "ROID" when int.TryParse(k, out var id) => await q.FirstOrDefaultAsync(r => r.Id == id),
            _ => null
        };
        if (st is not ("RO" or "RONO" or "BG" or "LS" or "QUOTATION" or "PLATENO" or "PLATE" or "FRAMENO" or "VIN" or "ROID"))
            return Fail(400, "SerRO_GetByKeyNoDL_InvalidSearchType", "SearchType không hợp lệ (RO/BG/LS/PlateNo/FrameNo/ROID).");
        if (ro == null) return Fail(404, "SerRO_GetByKeyNoDL_NotFound", "Không tìm thấy RO theo khóa tra cứu.");
        return Ok(ProjectRO(ro));
    }

    public async Task<SerApiResult<object>> CopyByRoIdAsync(int roId, string actor)
    {
        if (roId <= 0) return Fail(400, "SerRO_CopyByROIDDL_ROIDEmpty", "Thiếu ROID.");
        var src = await db.ROs.Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == roId);
        if (src == null) return Fail(404, "SerRO_CopyByROIDDL_ROIDNotFound", "Không tìm thấy RO nguồn.");

        var copy = new RepairOrder
        {
            Code = await RoService.NextRoCodeAsync(db, src.DealerCode),
            DealerCode = src.DealerCode, CarId = src.CarId, CustomerId = src.CustomerId,
            Status = ROStatus.Created, Odometer = src.Odometer,
            IntakeNote = src.IntakeNote, CustomerRequest = src.CustomerRequest,
            ServiceAdvisor = actor, Technician = src.Technician, CreatedBy = actor,
            CreatedAt = DateTime.Now, IntakeAt = DateTime.Now,
            ExpectedDelivery = DateTime.Now.AddHours(4),
            CusName = src.CusName, CusAddress = src.CusAddress, CusTel = src.CusTel, CusMobile = src.CusMobile,
            CusTaxCode = src.CusTaxCode, CusTypeID = src.CusTypeID, IDCardNo = src.IDCardNo,
            PlateNo = src.PlateNo, FrameNo = src.FrameNo, EngineNo = src.EngineNo, ColorCode = src.ColorCode,
            TradeMarkCode = src.TradeMarkCode, TradeMarkName = src.TradeMarkName,
            ModelID = src.ModelID, ModelCode = src.ModelCode, ModelName = src.ModelName,
            ROType = src.ROType, InsNo = src.InsNo, InsName = src.InsName,
            Lines = src.Lines.Select(l => new RepairLine
            {
                Type = l.Type, Name = l.Name, Quantity = l.Quantity, Need = l.Need, UnitPrice = l.UnitPrice,
                PartId = l.PartId, ItemCode = l.ItemCode, EngName = l.EngName, Unit = l.Unit, SerId = l.SerId,
                StdManHour = l.StdManHour, ActManHour = l.ActManHour, Factor = l.Factor, VAT = l.VAT,
                Note = l.Note, Remark = l.Remark, ROType = l.ROType, ExpenseType = l.ExpenseType,
                InsurancePrice = l.InsurancePrice, FlagAccessory = l.FlagAccessory, FlagPTC = l.FlagPTC,
                Status = "0"
            }).ToList()
        };
        db.ROs.Add(copy);
        await db.SaveChangesAsync();
        copy = await db.ROs.Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines).FirstAsync(r => r.Id == copy.Id);
        return Ok(ProjectRO(copy), "Đã sao chép báo giá thành công.");
    }

    public async Task<SerApiResult<object>> CheckUserEditRoIdAsync(int roId, string actor)
    {
        if (roId <= 0) return Fail(400, "Ser_RO_CheckUserEditROID_ROIDEmpty", "Thiếu ROID.");
        var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_ROIDNotFound", "Không tìm thấy RO.");
        bool editableStatus = ro.Status is not (ROStatus.Paid or ROStatus.Finished or ROStatus.Rejected);
        return Ok(new { roID = ro.Id, status = SerRoStageCode.ToCode(ro.Status), creator = ro.CreatedBy, canEdit = editableStatus, actor });
    }

    public async Task<SerApiResult<object>> CreateAsync(SerRoCreateUpdateDto dto, string actor)
    {
        var err = ValidateCreateOrUpdate(dto, isUpdate: false, out var h, out var svcs, out var parts);
        if (err != null) return err;

        var car = await db.Cars.Include(c => c.Customer).FirstOrDefaultAsync(c => c.Id == h.CarID!.Value);
        if (car == null) return Fail(404, "SerRO_Create_CarNotFound", "Không tìm thấy xe.");
        if (car.CustomerId != h.CusID!.Value)
            return Fail(400, "SerRO_Create_CarIDNotMatchCusID", "Xe (CarID) không thuộc khách hàng (CusID) đã chọn.");

        var insWarErr = ValidateInsuranceAndWarranty(h, car, svcs, parts, isUpdate: false, existingRo: null);
        if (insWarErr != null) return insWarErr;

        var ro = new RepairOrder
        {
            Code = string.IsNullOrWhiteSpace(h.RONo) ? await RoService.NextRoCodeAsync(db, h.DealerCode) : h.RONo.Trim(),
            Status = ROStatus.Created,
            CreatedAt = DateTime.Now,
            CreatedBy = string.IsNullOrWhiteSpace(h.Creator) ? actor : h.Creator.Trim()
        };
        ApplyRoHeader(ro, h, car, actor, isUpdate: false);
        ApplyRoLines(ro, svcs, parts);

        db.ROs.Add(ro);
        await db.SaveChangesAsync();
        await SyncServiceEngineersAsync(ro, actor);
        ro = await db.ROs.Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines).FirstAsync(r => r.Id == ro.Id);
        return Ok(ProjectRO(ro), "Đã tạo báo giá / lệnh sửa chữa.");
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerRoCreateUpdateDto dto, string actor)
    {
        var err = ValidateCreateOrUpdate(dto, isUpdate: true, out var h, out var svcs, out var parts);
        if (err != null) return err;

        var ro = await db.ROs.Include(r => r.Lines).Include(r => r.Car).Include(r => r.Customer)
            .FirstOrDefaultAsync(r => r.Id == h.ROID!.Value);
        if (ro == null) return Fail(404, "SerRO_Update_ROIDNotFound", "Không tìm thấy RO.");
        if (ro.Status is ROStatus.Paid or ROStatus.Finished or ROStatus.Rejected)
            return Fail(400, "SerRO_Update_ROStatusNotMatched", $"Không thể sửa RO ở trạng thái {SerRoStageCode.ToCode(ro.Status)}.");

        var car = await db.Cars.Include(c => c.Customer).FirstOrDefaultAsync(c => c.Id == h.CarID!.Value);
        if (car == null) return Fail(404, "SerRO_Update_CarNotFound", "Không tìm thấy xe.");
        if (car.CustomerId != h.CusID!.Value)
            return Fail(400, "SerRO_Update_CarIDNotMatchCusID", "Xe (CarID) không thuộc khách hàng (CusID) đã chọn.");

        var insWarErr = ValidateInsuranceAndWarranty(h, car, svcs, parts, isUpdate: true, existingRo: ro);
        if (insWarErr != null) return insWarErr;

        ApplyRoHeader(ro, h, car, actor, isUpdate: true);
        UpsertRoLines(ro, svcs, parts);

        await db.SaveChangesAsync();
        await SyncServiceEngineersAsync(ro, actor);
        ro = await db.ROs.Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines).FirstAsync(r => r.Id == ro.Id);
        return Ok(ProjectRO(ro), "Đã cập nhật báo giá / lệnh sửa chữa.");
    }

    public async Task<SerApiResult<object>> UpdateMaintanceAsync(SerRoHeaderDto dto, string actor)
    {
        if (dto == null || dto.ROID is null or <= 0)
            return Fail(400, "SerRO_UpdateMaintanceDL_InvalidROID", "Thiếu ROID.");
        if (dto.ReminderMaintanceKm is < 0)
            return Fail(400, "SerRO_UpdateMaintanceDL_InvalidReminderMaintanceKm", "Số KM nhắc bảo dưỡng không được âm.");
        var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == dto.ROID.Value);
        if (ro == null) return Fail(404, "SerRO_UpdateMaintanceDL_ROIDNotFound", "Không tìm thấy RO.");
        if (ro.Status is ROStatus.Finished or ROStatus.Rejected)
            return Fail(400, "SerRO_UpdateMaintanceDL_ROStatusNotMatched", "Không thể cập nhật nhắc bảo dưỡng cho RO đã kết thúc/hủy.");

        ro.ReminderMaintanceDate = dto.ReminderMaintanceDate;
        ro.ReminderMaintanceKm = dto.ReminderMaintanceKm;
        ro.WorkDoneSoon = dto.WorkDoneSoon?.Trim();
        ro.ModifyDate = DateTime.Now;
        ro.ModifyBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { roID = ro.Id, ro.ReminderMaintanceDate, ro.ReminderMaintanceKm, ro.WorkDoneSoon }, "Đã cập nhật nhắc bảo dưỡng.");
    }

    public async Task<SerApiResult<object>> UpdatePlanedDeliveryDateAsync(SerRoHeaderDto dto, string actor)
    {
        if (dto == null || dto.ROID is null or <= 0)
            return Fail(400, "SerRO_UpdatePlanedDeliveryDateDL_InvalidROID", "Thiếu ROID.");
        if (!dto.PlanedDeliveryDate.HasValue)
            return Fail(400, "SerRO_UpdatePlanedDeliveryDateDL_InvalidPlanedDeliveryDate", "Thiếu ngày giao xe dự kiến.");
        if (string.IsNullOrWhiteSpace(dto.SRPDDHRemark))
            return Fail(400, "SerRO_UpdatePlanedDeliveryDateDL_InvalidRemark", "Bắt buộc nhập ghi chú lý do đổi ngày dự kiến giao xe (SRPDDHRemark).");

        var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == dto.ROID.Value);
        if (ro == null) return Fail(404, "SerRO_UpdatePlanedDeliveryDateDL_ROIDNotFound", "Không tìm thấy RO.");
        var checkIn = ro.IntakeAt ?? ro.CreatedAt;
        if (dto.PlanedDeliveryDate.Value < checkIn)
            return Fail(400, "SerRO_UpdatePlanedDeliveryDateDL_InvalidPlanedDeliveryDateAfterCheckInDate", "Ngày giao xe dự kiến phải sau ngày vào xưởng (CheckInDate).");
        if (ro.ExpectedDelivery.HasValue && ro.ExpectedDelivery.Value == dto.PlanedDeliveryDate.Value)
            return Fail(400, "SerRO_UpdatePlanedDeliveryDateDL_PlanedDeliveryDateNotChange", "Ngày giao xe dự kiến mới trùng với ngày cũ.");

        ro.ExpectedDelivery = dto.PlanedDeliveryDate.Value;
        ro.SRPDDHRemark = dto.SRPDDHRemark.Trim();
        ro.ModifyDate = DateTime.Now;
        ro.ModifyBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { roID = ro.Id, planedDeliveryDate = ro.ExpectedDelivery, srpddhRemark = ro.SRPDDHRemark }, "Đã cập nhật ngày dự kiến giao xe.");
    }

    public async Task<SerApiResult<object>> DeleteAsync(int roId)
    {
        if (roId <= 0) return Fail(400, "SerRO_DeleteDL_InvalidROID", "Thiếu ROID.");
        var ro = await db.ROs.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_DeleteDL_ROIDNotFound", "Không tìm thấy RO.");

        var hasStockOut = await db.SerStockOutOrders.AnyAsync(x => x.ROId == roId)
            || await db.SerInvStockOuts.AnyAsync(x => x.ROId == roId && x.Status != SerInvStockOutStatusCode.Reject)
            || await db.StockOuts.AnyAsync(x => x.ROId == roId);
        if (hasStockOut)
            return Fail(400, "Ser_RO_Delete_ExistStockOut", "RO đã phát sinh phiếu yêu cầu/phiếu xuất kho — không thể xóa.");

        var (ok, msg) = await legacyRoSvc.DeleteROAsync(roId);
        return ok ? Ok(new { roID = roId, deleted = true }, msg) : Fail(400, "Ser_RO_Not_Delete", msg);
    }

    public async Task<SerApiResult<object>> UpdateStatusToRespondingAsync(int roId, string actor)
    {
        if (roId <= 0) return Fail(400, "UpdateStatusToRespondingDL_InvalidROID", "Thiếu ROID.");
        var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_UpdateStatusToRespondingDL_ROIDNotFound", "Không tìm thấy RO.");
        if (ro.Status is ROStatus.Paid or ROStatus.Finished or ROStatus.Rejected)
            return Fail(400, "SerRO_UpdateStatusToRespondingDL_ROStatusNotMatched", "Không thể chuyển sang Không liên lạc được từ trạng thái này.");
        ro.Status = ROStatus.NotResponding;
        ro.ModifyDate = DateTime.Now; ro.ModifyBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { roID = ro.Id, status = SerRoStageCode.NotResponding, statusName = SerRoStageCode.StatusNameVi(ro.Status) }, "Đã chuyển sang Không liên lạc được (NORE).");
    }

    public async Task<SerApiResult<object>> UpdateStatusToWait4PartAsync(int roId, string actor)
    {
        if (roId <= 0) return Fail(400, "SerRO_UpdateStatusToWait4PartDL_InvalidROID", "Thiếu ROID.");
        var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_UpdateStatusToWait4PartDL_ROIDNotFound", "Không tìm thấy RO.");
        if (ro.Status is ROStatus.Paid or ROStatus.Finished or ROStatus.Rejected)
            return Fail(400, "SerRO_UpdateStatusToWait4PartDL_ROStatusNotMatched", "Không thể chuyển sang Đợi phụ tùng từ trạng thái này.");
        ro.Status = ROStatus.Wait4Part;
        ro.ModifyDate = DateTime.Now; ro.ModifyBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { roID = ro.Id, status = SerRoStageCode.Wait4Part, statusName = SerRoStageCode.StatusNameVi(ro.Status) }, "Đã chuyển sang Đợi phụ tùng (W4P).");
    }

    public async Task<SerApiResult<object>> CreateROAsync(int roId, string actor)
    {
        if (roId <= 0) return Fail(400, "SerRO_CreateRODL_InvalidROID", "Thiếu ROID.");
        var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_CreateRODL_ROIDNotFound", "Không tìm thấy RO.");
        // Canonical SerROController L13963: chỉ cho phép từ CRE, PRT, NORE, W4P, HPA
        if (ro.Status is not (ROStatus.Created or ROStatus.Printed or ROStatus.NotResponding or ROStatus.Wait4Part or ROStatus.HasPart))
            return Fail(400, "SerRO_CreateRODL_ROStatusNotMatched", $"Không thể lập lệnh SC từ trạng thái {SerRoStageCode.ToCode(ro.Status)}.");
        ro.Status = ROStatus.HasRO;
        ro.ROCreateBy = actor;
        ro.ROCreateDate = DateTime.Now;
        ro.ModifyDate = DateTime.Now; ro.ModifyBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { roID = ro.Id, status = SerRoStageCode.HasRO, roCreateBy = ro.ROCreateBy, roCreateDate = ro.ROCreateDate }, "Đã lập lệnh sửa chữa (HRO).");
    }

    public async Task<SerApiResult<object>> UpdateROAsync(SerRoHeaderDto dto, string actor)
    {
        if (dto == null || dto.ROID is null or <= 0) return Fail(400, "SerRO_UpdateRODL_InvalidROID", "Thiếu ROID.");
        if (string.IsNullOrWhiteSpace(dto.LevelOfInspection))
            return Fail(400, "SerRO_UpdateRODL_InvalidLevelOfInspection", "Bắt buộc chọn phân cấp kiểm tra (LevelOfInspection).");

        var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == dto.ROID.Value);
        if (ro == null) return Fail(404, "SerRO_UpdateRODL_ROIDNotFound", "Không tìm thấy RO.");
        if (ro.Status is ROStatus.Paid or ROStatus.Finished or ROStatus.Rejected)
            return Fail(400, "SerRO_UpdateRODL_ROStatusNotMatched", $"Không thể cập nhật tiến độ RO ở trạng thái {SerRoStageCode.ToCode(ro.Status)}.");

        var level = dto.LevelOfInspection.Trim();
        var receptionFNo = dto.ReceptionFNo?.Trim() ?? ro.ReceptionFNo;
        if (!string.IsNullOrWhiteSpace(receptionFNo) && level is not ("1" or "2" or "3"))
            return Fail(400, "SerRO_UpdateRODL_InvalidLevelOfInspection", "Khi có phiếu tiếp nhận (ReceptionFNo), phân cấp kiểm tra (LevelOfInspection) chỉ nhận '1', '2' hoặc '3'.");

        var nextHours = dto.TotalActHours ?? ro.TotalActHours;
        // Canonical: KHÔNG cho nhảy TargetStatus tự do; chỉ tiến tuần tự HRO -> INGA (StartDate) -> RPRD (FinishedDate)
        var targetStatus = ro.Status;
        if (ro.Status == ROStatus.HasRO && dto.StartDate.HasValue)
            targetStatus = ROStatus.InGarage;
        if ((ro.Status == ROStatus.InGarage || targetStatus == ROStatus.InGarage) && dto.FinishedDate.HasValue)
            targetStatus = ROStatus.Repaired;

        if (!string.IsNullOrWhiteSpace(dto.TargetStatus))
        {
            var requested = SerRoStageCode.FromCode(dto.TargetStatus);
            if (!requested.HasValue)
                return Fail(400, "SerRO_UpdateRODL_ROStatusNotMatched", "Mã trạng thái đích không hợp lệ.");
            bool validStep = requested.Value == ro.Status
                || (ro.Status == ROStatus.HasRO && requested.Value == ROStatus.InGarage)
                || (ro.Status == ROStatus.InGarage && requested.Value == ROStatus.Repaired);
            if (!validStep)
                return Fail(400, "SerRO_UpdateRODL_ROStatusNotMatched", $"Không được phép nhảy trạng thái từ {SerRoStageCode.ToCode(ro.Status)} sang {SerRoStageCode.ToCode(requested.Value)} qua UpdateRODL.");
            targetStatus = requested.Value;
        }

        // Canonical SerROController L14336: nếu RPRD/PAID/FNS thì TotalActHours phải > 0 và <= 999.99
        if (targetStatus is ROStatus.Repaired or ROStatus.Paid or ROStatus.Finished)
        {
            if (!nextHours.HasValue || nextHours.Value <= 0 || nextHours.Value > 999.99m)
                return Fail(400, "SerRO_UpdateRODL_InvalidTotalActHours", "Tổng giờ công thực tế (TotalActHours) phải > 0 và <= 999.99.");
        }

        ro.LevelOfInspection = level;
        if (dto.StartDate.HasValue) { ro.StartDate = dto.StartDate; ro.IntakeAt ??= dto.StartDate; }
        if (dto.FinishedDate.HasValue) ro.FinishedDate = dto.FinishedDate;
        if (nextHours.HasValue) ro.TotalActHours = nextHours;
        if (!string.IsNullOrWhiteSpace(dto.Engineer)) ro.Technician = dto.Engineer.Trim();
        if (!string.IsNullOrWhiteSpace(dto.QA)) ro.QA = dto.QA.Trim();
        if (!string.IsNullOrWhiteSpace(dto.Operator)) ro.Operator = dto.Operator.Trim();
        if (!string.IsNullOrWhiteSpace(dto.QuanDoc)) ro.QuanDoc = dto.QuanDoc.Trim();
        if (!string.IsNullOrWhiteSpace(dto.FlagPause)) ro.FlagPause = dto.FlagPause.Trim();
        ro.Status = targetStatus;
        ro.ModifyDate = DateTime.Now; ro.ModifyBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { roID = ro.Id, status = SerRoStageCode.ToCode(ro.Status), ro.LevelOfInspection, ro.StartDate, ro.FinishedDate, ro.TotalActHours }, "Đã cập nhật tiến độ lệnh sửa chữa.");
    }

    public async Task<SerApiResult<object>> UpdateServiceItemsStatusAsync(int roId, List<SerRoServiceItemDto> items, string actor)
    {
        if (roId <= 0) return Fail(400, "SerRO_Update_ServiceItemsStatusRODL_InvalidROID", "Thiếu ROID.");
        if (items == null || items.Count == 0)
            return Fail(400, "SerRO_Update_ServiceItemsStatusRODL_InvalidSer_ROServiceItems", "Danh sách công việc cập nhật rỗng.");

        var ro = await db.ROs.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_Update_ServiceItemsStatusRODL_ROIDNotFound", "Không tìm thấy RO.");
        if (ro.Status is not (ROStatus.HasRO or ROStatus.InGarage or ROStatus.Repaired))
            return Fail(400, "SerRO_Update_ServiceItemsStatusRODL_ROStatusNotMatched", $"Không thể cập nhật trạng thái công việc khi RO ở trạng thái {SerRoStageCode.ToCode(ro.Status)}.");

        var svcLines = ro.Lines.Where(l => l.Type == LineType.Labor).ToDictionary(l => l.Id);
        // Canonical guard: RO đã RPRD và toàn bộ công việc đã hoàn thành (Status='1') thì chặn sửa trạng thái công việc
        if (ro.Status == ROStatus.Repaired && svcLines.Count > 0 && svcLines.Values.All(x => x.Status == "1"))
            return Fail(400, "SerRO_Update_ServiceItemsStatusRODL_ServiceStatusNotMatched", "RO đã ở trạng thái RPRD và toàn bộ công việc đã hoàn thành (Status='1').");
        foreach (var it in items)
        {
            if (it.ItemID is null or <= 0)
                return Fail(400, "SerRO_Update_ServiceItemsStatusRODL_Dtl_InvalidItemID", "Thiếu ItemID công việc.");
            if (it.Status is not ("0" or "1"))
                return Fail(400, "SerRO_Update_ServiceItemsStatusRODL_Dtl_InvalidStatus", "Trạng thái công việc chỉ nhận '0' hoặc '1'.");
            if (!svcLines.TryGetValue(it.ItemID.Value, out var line))
                return Fail(404, "SerRO_Update_ServiceItemsStatusRODL_Dtl_ItemIDNotFound", $"Không tìm thấy công việc ItemID={it.ItemID}.");
            line.Status = it.Status;
            if (!string.IsNullOrWhiteSpace(it.NguyenNhan)) line.NguyenNhan = it.NguyenNhan.Trim();
            if (!string.IsNullOrWhiteSpace(it.Result)) line.Result = it.Result.Trim();
        }

        if (svcLines.Count > 0 && svcLines.Values.All(x => x.Status == "1") && ro.Status is ROStatus.HasRO or ROStatus.InGarage)
        {
            ro.Status = ROStatus.Repaired;
            ro.FinishedDate ??= DateTime.Now;
            ro.TotalActHours ??= Math.Max(0.5m, svcLines.Values.Sum(x => x.ActManHour));
        }
        ro.ModifyDate = DateTime.Now; ro.ModifyBy = actor;
        await db.SaveChangesAsync();
        return Ok(new
        {
            roID = ro.Id,
            status = SerRoStageCode.ToCode(ro.Status),
            allServicesOk = svcLines.Values.All(x => x.Status == "1")
        }, "Đã cập nhật trạng thái công việc.");
    }

    public async Task<SerApiResult<object>> UpdateStatusToCheckEndAsync(int roId, string actor)
    {
        if (roId <= 0) return Fail(400, "SerRO_UpdateStatusToCheckEndDL_InvalidROID", "Thiếu ROID.");
        var ro = await db.ROs.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_Update_ServiceItemsStatusRODL_ROIDNotFound", "Không tìm thấy RO.");

        var svcLines = ro.Lines.Where(l => l.Type == LineType.Labor).ToList();
        if (svcLines.Count == 0)
            return Fail(400, "SerRO_Update_ServiceItemsStatusRODL_ServiceItemsEmpty", "RO chưa có hạng mục công việc.");
        if (ro.Status != ROStatus.Repaired)
            return Fail(400, "SerRO_UpdateStatusToCheckEndDL_ROStatusNotMatched", "RO phải ở trạng thái Sửa xong (RPRD) mới được Kiểm tra cuối cùng.");
        if (!svcLines.All(x => x.Status == "1"))
            return Fail(400, "SerRO_UpdateStatusToCheckEndDL_ServiceStatusNotMatched", "Tất cả hạng mục công việc phải có Status='1' (OK) trước khi kiểm tra cuối cùng.");

        ro.Status = ROStatus.CheckEnd;
        ro.CheckEndDate = DateTime.Now;
        ro.ModifyDate = DateTime.Now; ro.ModifyBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { roID = ro.Id, status = SerRoStageCode.CheckEnd, checkEndDate = ro.CheckEndDate }, "Đã hoàn tất Kiểm tra cuối cùng (CEND).");
    }

    public async Task<SerApiResult<object>> UpdateStatusToPaidAsync(SerRoHeaderDto dto, string actor)
    {
        if (dto == null) return Fail(400, "SerRO_UpdateStatusToPaidDL_InvalidInput", "Dữ liệu quyết toán rỗng.");
        if (dto.ROID is null or <= 0) return Fail(400, "SerRO_UpdateStatusToPaidDL_InvalidROID", "Thiếu ROID.");
        if (!string.IsNullOrWhiteSpace(dto.MemberNo) && string.IsNullOrWhiteSpace(dto.CardTypeExpectInv))
            return Fail(400, "SerRO_UpdateStatusToPaidDL_InvalidCardTypeExpectInv", "Khi có mã hội viên (MemberNo) bắt buộc truyền hạng thẻ dự kiến (CardTypeExpectInv).");

        if (dto.AmountDiscountOther is < 0) return Fail(400, "SerRO_UpdateStatusToPaidDL_InvalidAmountDiscountOther", "Giảm giá khác không được âm.");
        if (dto.AmountFromMC is < 0) return Fail(400, "SerRO_UpdateStatusToPaidDL_InvalidAmountFromMC", "Tiền dùng từ thẻ không được âm.");
        if (dto.InsuranceMienThuong is < 0) return Fail(400, "SerRO_UpdateStatusToPaidDL_InvalidInsuranceMienThuong", "Miễn thường không được âm.");
        if (dto.InsuranceCheTai is < 0) return Fail(400, "SerRO_UpdateStatusToPaidDL_InvalidInsuranceCheTai", "Chế tài không được âm.");

        var ro = await db.ROs.Include(r => r.Lines).Include(r => r.Car).Include(r => r.Customer)
            .FirstOrDefaultAsync(r => r.Id == dto.ROID.Value);
        if (ro == null) return Fail(404, "SerRO_UpdateStatusToPaidDL_ROIDNotFound", "Không tìm thấy RO.");
        if (ro.Status != ROStatus.CheckEnd)
            return Fail(400, "SerRO_UpdateStatusToPaidDL_ROStatusNotMatched", "RO phải ở trạng thái Kiểm tra cuối cùng (CEND) mới được quyết toán (PAID).");

        // Canonical SerROController L12622: Chưa nhập nhắc bảo dưỡng thì không được thanh toán
        if (!ro.ReminderMaintanceDate.HasValue || !ro.ReminderMaintanceKm.HasValue || string.IsNullOrWhiteSpace(ro.WorkDoneSoon))
            return Fail(400, "SerRO_UpdateStatusToPaidDL_InvalidReminderMaintance", "Chưa nhập đầy đủ thông tin nhắc bảo dưỡng (ReminderMaintanceDate, ReminderMaintanceKm, WorkDoneSoon)!");

        // Partial-safe: giữ nguyên giá trị cũ trên RO nếu DTO không truyền (chống wipe về 0)
        var discOther = dto.AmountDiscountOther ?? ro.AmountDiscountOther;
        var amtMc = dto.AmountFromMC ?? ro.AmountFromMC;
        var mienThuong = dto.InsuranceMienThuong ?? ro.InsuranceMienThuong;
        var cheTai = dto.InsuranceCheTai ?? ro.InsuranceCheTai;
        var deductible = mienThuong + cheTai;

        var totals = ComputeTotals(ro);
        if (totals.insurancePayment > 0)
        {
            if (mienThuong > totals.insurancePayment)
                return Fail(400, "SerRO_UpdateStatusToPaidDL_InvalidInsuranceMienThuong", "Miễn thường vượt quá tổng tiền bảo hiểm.");
            if (cheTai > totals.insurancePayment)
                return Fail(400, "SerRO_UpdateStatusToPaidDL_InvalidInsuranceCheTai", "Chế tài vượt quá tổng tiền bảo hiểm.");
            if (deductible > totals.insurancePayment)
                return Fail(400, "SerRO_UpdateStatusToPaidDL_InvalidInsuranceDeductible", "Tổng miễn thường + chế tài vượt quá tổng tiền bảo hiểm.");
        }

        // Canonical SerROController.cs:13084: SumAfterAmountRoRepair + InsuranceDeductible
        var totalCusPayWithDeductible = totals.customerPayment + deductible;
        if (discOther > totalCusPayWithDeductible)
            return Fail(400, "SerRO_UpdateStatusToPaidDL_AmountDiscountOtherOverCusPayment", "Giảm giá khác vượt quá tổng tiền khách hàng phải thanh toán (gồm miễn thường + chế tài).");
        var amountFinal = RoundVnd(totalCusPayWithDeductible - amtMc - discOther);
        if (amountFinal < 0)
            return Fail(400, "SerRO_UpdateStatusToPaidDL_InvalidAmountFinal", "Tổng tiền thanh toán cuối cùng không hợp lệ (< 0).");

        ro.AmountDiscountOther = discOther;
        ro.AmountFromMC = amtMc;
        ro.InsuranceMienThuong = mienThuong;
        ro.InsuranceCheTai = cheTai;
        ro.InsuranceDeductible = deductible;
        ro.MemberNo = dto.MemberNo?.Trim() ?? ro.MemberNo;
        ro.CardNoInv = dto.CardNoInv?.Trim() ?? ro.CardNoInv;
        ro.CardTypeExpectInv = dto.CardTypeExpectInv?.Trim() ?? ro.CardTypeExpectInv;
        if (!string.IsNullOrWhiteSpace(dto.IsCusPaymentAll)) ro.IsCusPaymentAll = dto.IsCusPaymentAll.Trim();
        if (dto.PointTotal.HasValue) ro.PointTotal = dto.PointTotal.Value;
        if (dto.PointRankTotalInv.HasValue) ro.PointRankTotalInv = dto.PointRankTotalInv.Value;
        ro.InvoiceBy = actor;
        ro.PaidCreatedDate = DateTime.Now;
        ro.AmountEndInv = amountFinal;
        ro.ModifyDate = DateTime.Now; ro.ModifyBy = actor;

        // Giao dịch quyết toán trọn gói: lưu tiền + chuyển PAID (+ HĐĐT/tích điểm) cùng commit, lỗi thì rollback.
        await using var tx = await db.Database.BeginTransactionAsync();
        string msg;
        try
        {
            await db.SaveChangesAsync();
            // Gọi luồng quyết toán sẵn có để đồng bộ HĐĐT (MiniTVAN) & Tích điểm (MiniLoyalty)
            var (ok, tmsg) = await legacyRoSvc.TransitionAsync(ro.Id, ROStatus.Paid);
            if (!ok)
            {
                await tx.RollbackAsync();
                return Fail(400, "SerRO_UpdateStatusToPaidDL_TransitionFailed", tmsg);
            }
            msg = tmsg;
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }

        return Ok(new
        {
            roID = ro.Id, status = SerRoStageCode.Paid, paidCreatedDate = ro.PaidCreatedDate,
            insuranceDeductible = ro.InsuranceDeductible, amountDiscountOther = ro.AmountDiscountOther,
            amountFromMC = ro.AmountFromMC, amountFinal, message = msg
        }, msg);
    }

    public async Task<SerApiResult<object>> UpdateStatusToFinishedAsync(int roId, string actor)
    {
        if (roId <= 0) return Fail(400, "SerRO_UpdateStatusToFinishedDL_InvalidROID", "Thiếu ROID.");
        var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_UpdateStatusToFinishedDL_ROIDNotFound", "Không tìm thấy RO.");
        if (ro.Status != ROStatus.Paid)
            return Fail(400, "SerRO_UpdateStatusToFinishedDL_ROStatusNotMatched", "RO phải ở trạng thái Đã thanh toán (PAID) mới được giao xe (FNS).");
        if (ro.CheckEndDate.HasValue && DateTime.Now < ro.CheckEndDate.Value)
            return Fail(400, "SerRO_UpdateStatusToFinishedDL_InvalidCheckEndDate", "Thời điểm giao xe không được nhỏ hơn thời điểm kiểm tra cuối cùng (CheckEndDate).");

        ro.Status = ROStatus.Finished;
        ro.FinishedAt = DateTime.Now;
        ro.ModifyDate = DateTime.Now; ro.ModifyBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { roID = ro.Id, status = SerRoStageCode.Finished, actualDeliveryDate = ro.FinishedAt }, "Đã giao xe & hoàn tất RO (FNS).");
    }

    public async Task<SerApiResult<object>> UpdateStatusToRejectROAsync(int roId, DateTime? rejectDate, string? rejectNote, string actor)
    {
        if (roId <= 0) return Fail(400, "SerRO_UpdateStatusToRejectRODL_InvalidROID", "Thiếu ROID.");
        if (!rejectDate.HasValue) return Fail(400, "SerRO_UpdateStatusToRejectRODL_InvalidRejectDate", "Thiếu ngày hủy lệnh (RejectDate).");
        if (string.IsNullOrWhiteSpace(rejectNote)) return Fail(400, "SerRO_UpdateStatusToRejectRODL_InvalidRejectNote", "Thiếu lý do hủy lệnh (RejectNote).");

        var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_UpdateStatusToRejectRODL_ROIDNotFound", "Không tìm thấy RO.");
        // Canonical SerROController L15222: cấm hủy khi RPRD, PAID, FNS, CEND
        if (ro.Status is ROStatus.Repaired or ROStatus.Paid or ROStatus.Finished or ROStatus.CheckEnd)
            return Fail(400, "SerRO_UpdateStatusToRejectRODL_ServiceStatusNotReject", $"Không thể hủy RO ở trạng thái {SerRoStageCode.ToCode(ro.Status)}.");

        ro.Status = ROStatus.Rejected;
        ro.RejectDate = rejectDate.Value;
        ro.RejectNote = rejectNote.Trim();
        ro.ModifyDate = DateTime.Now; ro.ModifyBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { roID = ro.Id, status = SerRoStageCode.Reject, rejectDate = ro.RejectDate, rejectNote = ro.RejectNote }, "Đã hủy lệnh sửa chữa (REJ).");
    }

    public Task<SerApiResult<object>> GetInvoiceByRoIdAsync(int roId) => GetByRoIdAsync(roId);

    public Task<SerApiResult<object>> GetInvoiceByKeyNoAsync(string? searchType, string? keyNo) => GetByKeyNoAsync(searchType, keyNo);

    public async Task<SerApiResult<object>> GetCardForInvoiceAsync(int roId)
    {
        if (roId <= 0) return Fail(400, "SerRO_GetCardForInvoice_InvalidROID", "Thiếu ROID.");
        var ro = await db.ROs.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_ROIDNotFound", "Không tìm thấy RO.");
        var totals = ComputeTotals(ro);
        var earnedPoints = Math.Floor(totals.customerPayment / 10000m);
        return Ok(new
        {
            roID = ro.Id, memberNo = ro.MemberNo, cardNoInv = ro.CardNoInv ?? ro.CardNo,
            cardTypeInv = ro.CardTypeInv ?? "STANDARD", cardTypeExpectInv = ro.CardTypeExpectInv ?? "SILVER",
            pointTotal = ro.PointTotal > 0 ? ro.PointTotal : earnedPoints,
            pointEndInv = ro.PointEndInv, amountEndInv = ro.AmountEndInv,
            pointRankTotalInv = ro.PointRankTotalInv > 0 ? ro.PointRankTotalInv : earnedPoints,
            amountFromMC = ro.AmountFromMC, pointVoucher = ro.PointVoucher
        });
    }

    public async Task<SerApiResult<object>> CheckCarExistCardAsync(string? plateNo, string? frameNo)
    {
        if (string.IsNullOrWhiteSpace(plateNo) && string.IsNullOrWhiteSpace(frameNo))
            return Fail(400, "SerRO_CheckCarExistCard_InvalidInput", "Cần truyền biển số (PlateNo) hoặc số khung (FrameNo).");
        var cars = await db.Cars.Include(c => c.Customer).AsNoTracking().ToListAsync();
        var np = SerCustomerCarService.NormPlate(plateNo);
        var car = cars.FirstOrDefault(c =>
            (!string.IsNullOrWhiteSpace(np) && SerCustomerCarService.NormPlate(c.Plate) == np)
            || (!string.IsNullOrWhiteSpace(frameNo) && string.Equals(c.Vin, frameNo.Trim(), StringComparison.OrdinalIgnoreCase)));
        return Ok(new
        {
            exists = car != null && !string.IsNullOrWhiteSpace(car.MemberCarID),
            carFound = car != null,
            carID = car?.Id, plateNo = car?.Plate, frameNo = car?.Vin, memberCarID = car?.MemberCarID,
            cusName = car?.Customer?.Name
        });
    }

    public async Task<SerApiResult<object>> CheckAndGetMoreInforAsync(int? roId, int? cusId, int? carId, string? memberNo)
    {
        Car? car = carId is > 0 ? await db.Cars.Include(c => c.Customer).FirstOrDefaultAsync(c => c.Id == carId.Value) : null;
        RepairOrder? ro = roId is > 0 ? await db.ROs.FirstOrDefaultAsync(r => r.Id == roId.Value) : null;
        return Ok(new
        {
            jdpTermName = "",
            jpdcd = "0",
            receptionFNo = ro?.ReceptionFNo,
            km = ro?.Odometer ?? car?.CurrentKm ?? 0,
            cusRequest = ro?.CustomerRequest,
            flag_MapQueryDealer = string.IsNullOrWhiteSpace(memberNo) ? "0" : "1",
            plateNoMember = car?.Plate,
            frameNoMember = car?.Vin
        });
    }

    public async Task<SerApiResult<object>> GetMemberVoucherAsync(int roId, string? memberNo)
    {
        if (roId <= 0) return Fail(400, "SerRO_GetMemberVoucher_ROIDIsEmpty", "Thiếu ROID.");
        if (string.IsNullOrWhiteSpace(memberNo)) return Fail(400, "SerRO_GetMemberVoucher_MemberNoIsEmpty", "Thiếu mã hội viên (MemberNo).");
        if (!await db.ROs.AnyAsync(r => r.Id == roId))
            return Fail(404, "SerRO_GetMemberVoucher_ROIDNotFound", "Không tìm thấy RO.");

        var list = await db.SerROMemberVouchers
            .Where(v => v.ROId == roId && v.MemberNo == memberNo.Trim())
            .OrderBy(v => v.Id).AsNoTracking().ToListAsync();
        return Ok(list.Select(v => new
        {
            v.Id, check = v.Check, roID = v.ROId, memberNo = v.MemberNo, voucherNo = v.VoucherNo,
            pointVCTotal = v.PointVCTotal, pointVCRemain = v.PointVCRemain, pointVCLimit = v.PointVCLimit,
            pointExpireDate = v.PointExpireDate, pointVCUse = v.PointVCUse, flagActive = v.FlagActive, flagEdit = v.FlagEdit
        }).ToList());
    }

    public async Task<SerApiResult<object>> SaveMemberVoucherAsync(SerMemberVoucherSaveDto dto, string actor)
    {
        if (dto == null) return Fail(400, "SerRO_CreateDL_InvalidInput", "Dữ liệu đầu vào rỗng.");
        if (dto.ROID is null or <= 0) return Fail(400, "SerRO_SaveMemberVoucher_ROIDIsEmpty", "Thiếu ROID.");
        if (string.IsNullOrWhiteSpace(dto.MemberNo)) return Fail(400, "SerRO_SaveMemberVoucher_MemberNoIsEmpty", "Thiếu mã hội viên (MemberNo).");
        var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == dto.ROID.Value);
        if (ro == null) return Fail(404, "SerRO_GetMemberVoucher_ROIDNotFound", "Không tìm thấy RO.");

        var old = await db.SerROMemberVouchers.Where(v => v.ROId == ro.Id).ToListAsync();
        db.SerROMemberVouchers.RemoveRange(old);

        decimal totalVoucherPoints = 0;
        foreach (var item in dto.Lst_Ser_RO_MemberVoucher ?? [])
        {
            var entity = new SerROMemberVoucher
            {
                ROId = ro.Id,
                MemberNo = dto.MemberNo.Trim(),
                Check = string.IsNullOrWhiteSpace(item.Check) ? "0" : item.Check.Trim(),
                VoucherNo = item.VoucherNo?.Trim() ?? "",
                PointVCTotal = item.PointVCTotal,
                PointVCRemain = item.PointVCRemain,
                PointVCLimit = item.PointVCLimit,
                PointExpireDate = item.PointExpireDate,
                PointVCUse = item.PointVCUse,
                FlagActive = string.IsNullOrWhiteSpace(item.FlagActive) ? "1" : item.FlagActive.Trim(),
                FlagEdit = string.IsNullOrWhiteSpace(item.FlagEdit) ? "1" : item.FlagEdit.Trim()
            };
            if (entity.Check == "1") totalVoucherPoints += entity.PointVCUse;
            db.SerROMemberVouchers.Add(entity);
        }
        ro.MemberNo = dto.MemberNo.Trim();
        ro.PointVoucher = totalVoucherPoints;
        ro.ModifyDate = DateTime.Now; ro.ModifyBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { roID = ro.Id, memberNo = ro.MemberNo, pointVoucher = ro.PointVoucher, saved = (dto.Lst_Ser_RO_MemberVoucher ?? []).Count });
    }

    public async Task<SerApiResult<object>> GetInvoiceDebitByRoIdAsync(int roId)
    {
        if (roId <= 0) return Fail(400, "SerRO_GetInvoiceDebitByROIDDL_ROIDEmpty", "Thiếu ROID.");
        var ro = await db.ROs.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_GetInvoiceDebitByROIDDL_ROIDNotFound", "Không tìm thấy RO.");
        if (ro.Status is not (ROStatus.CheckEnd or ROStatus.Paid or ROStatus.Finished))
            return Fail(400, "SerRO_GetInvoiceDebitByROIDDL_ROStatusNotMatched", "RO phải ở trạng thái CEND/PAID/FNS để xem công nợ.");

        var debits = await db.SerCusDebits.Where(d => d.ROId == roId).OrderByDescending(d => d.Id).AsNoTracking().ToListAsync();
        return Ok(new
        {
            roID = ro.Id, roNo = ro.Code, cusID = ro.CustomerId,
            defaultDebitAmount = ComputeDefaultDebitAmount(ro),
            debits = debits.Select(d => new
            {
                cusDebitID = d.Id, dealerCode = d.DealerCode, cusID = d.CusId, roID = d.ROId,
                debitAmount = d.DebitAmount, debitDate = d.DebitDate, note = d.Note,
                insNo = d.InsNo, debitType = d.DebitType, roNo = d.RONo, plateNo = d.PlateNo
            }).ToList()
        });
    }

    public async Task<SerApiResult<object>> CreateInvoiceDebitAsync(SerInvoiceDebitDto dto, string actor)
    {
        if (dto == null) return Fail(400, "SerRO_CreateInvoiceDebitDL_InvalidInput", "Dữ liệu công nợ rỗng.");
        if (dto.ROID is null or <= 0) return Fail(400, "SerRO_CreateInvoiceDebitDL_InvalidROID", "Thiếu ROID.");
        if (dto.CusID is null or <= 0) return Fail(400, "SerRO_CreateInvoiceDebitDL_InvalidCusID", "Thiếu CusID.");
        if (dto.DebitAmount is null or <= 0) return Fail(400, "SerRO_CreateInvoiceDebitDL_InvalidDebitAmount", "Số tiền công nợ phải > 0.");
        if (!dto.DebitDate.HasValue) return Fail(400, "SerRO_CreateInvoiceDebitDL_InvalidDebitDate", "Thiếu ngày công nợ.");
        if (!string.IsNullOrWhiteSpace(dto.Note) && dto.Note.Length > 500)
            return Fail(400, "SerRO_CreateInvoiceDebitDL_NoteIsMaxLength", "Ghi chú công nợ vượt quá 500 ký tự.");

        var ro = await db.ROs.Include(r => r.Lines).Include(r => r.Car).FirstOrDefaultAsync(r => r.Id == dto.ROID.Value);
        if (ro == null) return Fail(404, "SerRO_CreateInvoiceDebitDL_ROIDNotFound", "Không tìm thấy RO.");
        if (ro.Status is not (ROStatus.CheckEnd or ROStatus.Paid or ROStatus.Finished))
            return Fail(400, "SerRO_CreateInvoiceDebitDL_ROStatusNotMatched", "RO phải ở trạng thái CEND/PAID/FNS mới được tạo công nợ.");
        if (ro.CustomerId != dto.CusID.Value)
            return Fail(400, "SerRO_CreateInvoiceDebitDL_InvalidCusID", "CusID không khớp với khách hàng trên RO.");

        var defaultDebit = ComputeDefaultDebitAmount(ro);
        if (dto.DebitAmount.Value > defaultDebit)
            return Fail(400, "SerRO_CreateInvoiceDebitDL_DebitAmountOver", $"Số tiền công nợ ({dto.DebitAmount:N0}) vượt quá số tiền sửa chữa cho phép ({defaultDebit:N0}).");

        if (await db.SerCusDebits.AnyAsync(d => d.ROId == ro.Id))
            return Fail(400, "SerRO_CreateInvoiceDebitDL_ROExistCusDebit", "Báo giá/RO này đã tạo công nợ.");

        var entity = new SerCusDebit
        {
            DealerCode = ro.DealerCode ?? "VNN054",
            CusId = ro.CustomerId,
            ROId = ro.Id,
            DebitAmount = dto.DebitAmount.Value,
            DebitDate = dto.DebitDate.Value,
            Note = dto.Note?.Trim(),
            InsNo = dto.InsNo?.Trim(),
            DebitType = string.IsNullOrWhiteSpace(dto.DebitType) ? "1" : dto.DebitType.Trim(),
            RONo = ro.Code,
            PlateNo = ro.PlateNo ?? ro.Car?.Plate,
            CreatedDate = DateTime.Now,
            CreatedBy = actor,
            LogLUDateTime = DateTime.Now,
            LogLUBy = actor
        };
        db.SerCusDebits.Add(entity);
        await db.SaveChangesAsync();
        return Ok(new { cusDebitID = entity.Id, roID = ro.Id, debitAmount = entity.DebitAmount, defaultDebitAmount = defaultDebit }, "Đã tạo công nợ khách hàng.");
    }

    public async Task<SerApiResult<object>> UpdateInvoiceDebitAsync(SerInvoiceDebitDto dto, string actor)
    {
        if (dto == null) return Fail(400, "SerRO_UpdateInvoiceDebitDL_InvalidInput", "Dữ liệu rỗng.");
        if (dto.CusDebitID is null or <= 0) return Fail(400, "SerRO_UpdateInvoiceDebitDL_InvalidCusDebitID", "Thiếu CusDebitID.");
        if (dto.ROID is null or <= 0) return Fail(400, "SerRO_UpdateInvoiceDebitDL_InvalidROID", "Thiếu ROID.");
        if (dto.CusID is null or <= 0) return Fail(400, "SerRO_UpdateInvoiceDebitDL_InvalidCusID", "Thiếu CusID.");
        if (dto.DebitAmount is null or <= 0) return Fail(400, "SerRO_UpdateInvoiceDebitDL_InvalidDebitAmount", "Số tiền công nợ phải > 0.");
        if (!dto.DebitDate.HasValue) return Fail(400, "SerRO_UpdateInvoiceDebitDL_InvalidDebitDate", "Thiếu ngày công nợ.");

        var ro = await db.ROs.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == dto.ROID.Value);
        if (ro == null) return Fail(404, "SerRO_UpdateInvoiceDebitDL_ROIDNotFound", "Không tìm thấy RO.");
        if (ro.Status is not (ROStatus.CheckEnd or ROStatus.Paid or ROStatus.Finished))
            return Fail(400, "SerRO_UpdateInvoiceDebitDL_ROStatusNotMatched", "RO phải ở trạng thái CEND/PAID/FNS.");
        if (ro.CustomerId != dto.CusID.Value)
            return Fail(400, "SerRO_UpdateInvoiceDebitDL_InvalidCusID", "CusID không khớp với RO.");

        var defaultDebit = ComputeDefaultDebitAmount(ro);
        if (dto.DebitAmount.Value > defaultDebit)
            return Fail(400, "SerRO_UpdateInvoiceDebitDL_InvalidDebitAmount", $"Số tiền công nợ vượt quá {defaultDebit:N0}.");

        var entity = await db.SerCusDebits.FirstOrDefaultAsync(d => d.Id == dto.CusDebitID.Value && d.ROId == ro.Id);
        if (entity == null) return Fail(404, "SerRO_UpdateInvoiceDebitDL_RONotExistCusDebit", "Không tìm thấy bản ghi công nợ của RO.");

        entity.DebitAmount = dto.DebitAmount.Value;
        entity.DebitDate = dto.DebitDate.Value;
        entity.Note = dto.Note?.Trim();
        entity.LogLUDateTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { cusDebitID = entity.Id, roID = ro.Id, debitAmount = entity.DebitAmount }, "Đã cập nhật công nợ.");
    }

    public async Task<SerApiResult<object>> DeleteInvoiceDebitAsync(int cusDebitId)
    {
        if (cusDebitId <= 0) return Fail(400, "SerRO_DeleteInvoiceDebitDL_InvalidCusDebitID", "Thiếu CusDebitID.");
        var entity = await db.SerCusDebits.FirstOrDefaultAsync(d => d.Id == cusDebitId);
        if (entity == null) return Fail(404, "SerRO_DeleteInvoiceDebitDL_NotFound", "Không tìm thấy công nợ.");
        db.SerCusDebits.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { cusDebitID = cusDebitId, deleted = true }, "Đã xóa công nợ.");
    }

    public async Task<SerApiResult<object>> GetForWarrantyAsync(int roId)
    {
        if (roId <= 0) return Fail(400, "SerROGetForWarrantyDL_InvalidROID", "Thiếu ROID.");
        var ro = await db.ROs.Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerROGetForWarrantyDL_ROIDNotFound", "Không tìm thấy RO.");
        if (ro.Status is ROStatus.Created or ROStatus.Printed or ROStatus.Rejected)
            return Fail(400, "SerROGetForWarrantyDL_InvalidROStatus", "Trạng thái RO chưa đủ điều kiện lập báo cáo bảo hành.");
        var warServices = ro.Lines.Where(l => l.Type == LineType.Labor && string.Equals(l.ExpenseType, "ROWARRANTY", StringComparison.OrdinalIgnoreCase)).ToList();
        var warParts = ro.Lines.Where(l => l.Type == LineType.Part && string.Equals(l.ExpenseType, "ROWARRANTY", StringComparison.OrdinalIgnoreCase)).ToList();
        if (warServices.Count == 0)
            return Fail(400, "SerROGetForWarrantyDL_TblSerROServiceItemsReturnWarrantyInvalid", "RO không có hạng mục công việc bảo hành (ROWARRANTY).");
        return Ok(new { ro = ProjectRO(ro), warrantyServiceCount = warServices.Count, warrantyPartCount = warParts.Count });
    }

    public async Task<SerApiResult<object>> GetForSerAppAsync(int roId)
    {
        if (roId <= 0) return Fail(400, "SerRO_GetForSerAppDL_ROIDEmpty", "Thiếu ROID.");
        var ro = await db.ROs.Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_GetForSerAppDL_ROIDNotFound", "Không tìm thấy RO.");
        return Ok(ProjectRO(ro));
    }

    public async Task<SerApiResult<object>> GetAttachmentsAsync(int roId)
    {
        if (roId <= 0) return Fail(400, "SerRO_GetAttachmentByROIDDL_ROIDEmpty", "Thiếu ROID.");
        var list = await db.SerROAttachments.Where(a => a.ROId == roId).OrderByDescending(a => a.Id).AsNoTracking().ToListAsync();
        return Ok(list.Select(a => new
        {
            id = a.Id, roID = a.ROId, roNo = a.RONo, attachmentType = a.AttachmentType,
            imagePath = a.ImagePath, imageName = a.ImageName, rowptCode = a.ROWPTCode,
            remark = a.Remark, flagHMC = a.FlagHMC, createdDate = a.CreatedDate, createdBy = a.CreatedBy
        }).ToList());
    }

    public async Task<SerApiResult<object>> UploadAttachmentsAsync(SerROAttachmentUploadDto dto, string actor)
    {
        if (dto == null) return Fail(400, "SerRO_UpdateDL_InvalidInput", "Dữ liệu rỗng.");
        if (dto.ROID is null or <= 0) return Fail(400, "SerRO_AttachmentUploadDL_InvalidROID", "Thiếu ROID.");
        if (dto.Lst_Ser_ROAttachment == null || dto.Lst_Ser_ROAttachment.Count == 0)
            return Fail(400, "SerRO_AttachmentUploadDL_InvalidSer_ROAttachment", "Danh sách tệp đính kèm rỗng.");

        var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == dto.ROID.Value);
        if (ro == null) return Fail(404, "SerRO_ROIDNotFound", "Không tìm thấy RO.");

        var added = new List<SerROAttachment>();
        foreach (var item in dto.Lst_Ser_ROAttachment)
        {
            if (string.IsNullOrWhiteSpace(item.ImageName))
                return Fail(400, "SerRO_AttachmentUploadDL_InvalidImageName", "Tên tệp đính kèm (ImageName) bắt buộc.");
            var att = new SerROAttachment
            {
                ROId = ro.Id, RONo = ro.Code,
                AttachmentType = item.AttachmentType?.Trim() ?? "RO",
                ImagePath = item.ImagePath?.Trim() ?? $"/uploads/ro/{ro.Id}/{item.ImageName.Trim()}",
                ImageName = item.ImageName.Trim(),
                ROWPTCode = item.ROWPTCode?.Trim(),
                Remark = item.Remark?.Trim(),
                FlagHMC = string.IsNullOrWhiteSpace(item.FlagHMC) ? "0" : item.FlagHMC.Trim(),
                CreatedBy = actor
            };
            db.SerROAttachments.Add(att);
            added.Add(att);
        }
        await db.SaveChangesAsync();
        return Ok(added.Select(a => new { id = a.Id, roID = a.ROId, a.ImageName, a.ImagePath, a.AttachmentType, a.FlagHMC }).ToList(), "Đã tải tệp đính kèm.");
    }

    public async Task<SerApiResult<object>> RemoveAttachmentAsync(int fileId)
    {
        if (fileId <= 0) return Fail(400, "SerRO_SerROAttachmentRemoveDL_InvalidFileID", "Thiếu FileID.");
        var att = await db.SerROAttachments.FirstOrDefaultAsync(a => a.Id == fileId);
        if (att == null) return Fail(404, "SerRO_AttachmentNotFound", "Không tìm thấy tệp đính kèm.");
        db.SerROAttachments.Remove(att);
        await db.SaveChangesAsync();
        return Ok(new { fileID = fileId, deleted = true }, "Đã xóa tệp đính kèm.");
    }

    public async Task<SerApiResult<object>> GetInsuranceAttachmentsAsync(int roId)
    {
        if (roId <= 0) return Fail(400, "SerRO_GetInsuranceAttachmentByROIDDL_ROIDEmpty", "Thiếu ROID.");
        var ro = await db.ROs.Include(r => r.Car).FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_GetInsuranceAttachmentByROIDDL_ROIDNotFound", "Không tìm thấy RO.");
        var list = await db.SerInsuranceAttachments.Where(a => a.ROId == roId).OrderByDescending(a => a.Id).AsNoTracking().ToListAsync();
        return Ok(new
        {
            roID = ro.Id, insNo = ro.InsNo ?? ro.Car?.InsNo, insName = ro.InsName ?? ro.Car?.InsName,
            items = list.Select(a => new
            {
                insuranceAttachmentID = a.Id, a.DealerCode, a.Code, a.Name, a.Note,
                mstAttachmentID = a.MstAttachmentID, roID = a.ROId, a.CreatedDate, a.CreatedBy
            }).ToList()
        });
    }

    public async Task<SerApiResult<object>> CreateInsuranceAttachmentsAsync(SerInsuranceAttachmentCreateDto dto, string actor)
    {
        if (dto == null) return Fail(400, "SerRO_InsuranceAttachmentCreateDL_InvalidInput", "Dữ liệu rỗng.");
        if (dto.ROID is null or <= 0) return Fail(400, "SerRO_InsuranceAttachmentCreateDL_InvalidROID", "Thiếu ROID.");
        if (dto.Lst_Ser_InsuranceAttachment == null || dto.Lst_Ser_InsuranceAttachment.Count == 0)
            return Fail(400, "SerRO_InsuranceAttachmentCreateDL_InvalidSer_InsuranceAttachment", "Danh sách hồ sơ bảo hiểm rỗng.");

        var ro = await db.ROs.FirstOrDefaultAsync(r => r.Id == dto.ROID.Value);
        if (ro == null) return Fail(404, "SerRO_ROIDNotFound", "Không tìm thấy RO.");

        var added = new List<SerInsuranceAttachment>();
        foreach (var it in dto.Lst_Ser_InsuranceAttachment)
        {
            if (string.IsNullOrWhiteSpace(it.Code))
                return Fail(400, "SerRO_InsuranceAttachmentCreateDL_InvalidCode", "Thiếu mã tài liệu bảo hiểm (Code).");
            if (string.IsNullOrWhiteSpace(it.MstAttachmentID))
                return Fail(400, "SerRO_InsuranceAttachmentCreateDL_InvalidMstAttachmentID", "Thiếu MstAttachmentID.");
            var entity = new SerInsuranceAttachment
            {
                ROId = ro.Id, DealerCode = ro.DealerCode ?? "VNN054",
                Code = it.Code.Trim(), Name = it.Name?.Trim(), Note = it.Note?.Trim(),
                MstAttachmentID = it.MstAttachmentID.Trim(), CreatedBy = actor
            };
            db.SerInsuranceAttachments.Add(entity);
            added.Add(entity);
        }
        await db.SaveChangesAsync();
        return Ok(added.Select(a => new { insuranceAttachmentID = a.Id, a.Code, a.Name, a.MstAttachmentID, roID = a.ROId }).ToList(), "Đã lưu hồ sơ tài liệu bảo hiểm.");
    }

    public async Task<SerApiResult<object>> GetOrCreateStockOutOrderAsync(int roId, string actor)
    {
        if (roId <= 0) return Fail(400, "SerRO_GetOrCreateStockOutOrderDL_InvalidROID", "Thiếu ROID.");
        var ro = await db.ROs.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_GetOrCreateStockOutOrderDL_ROIDNotFound", "Không tìm thấy RO.");
        if (ro.Status is ROStatus.Rejected or ROStatus.NotResponding)
            return Fail(400, "SerRO_GetOrCreateStockOutOrderDL_ROStatusNotMatched", "RO đã hủy/không liên lạc — không thể tạo phiếu yêu cầu xuất kho.");
        var parts = ro.Lines.Where(l => l.Type == LineType.Part).ToList();
        if (parts.Count == 0)
            return Fail(400, "SerRO_GetOrCreateStockOutOrderDL_SerPartEmpty", "RO chưa có hạng mục phụ tùng — không thể tạo phiếu xuất kho.");

        var existing = await db.SerStockOutOrders.FirstOrDefaultAsync(x => x.ROId == ro.Id);
        if (existing == null)
        {
            existing = new SerStockOutOrder
            {
                OrderNo = "PX-" + ro.Code, DealerCode = ro.DealerCode ?? "VNN054",
                ROId = ro.Id, RONo = ro.Code, Status = "CRE", CreatedBy = actor
            };
            db.SerStockOutOrders.Add(existing);
            await db.SaveChangesAsync();
            ro.StockOutOrderID = existing.Id.ToString();
            // Không tự nhảy CRE/PRT → HRO: phải qua bước khách đồng ý báo giá (CreateROAsync).
            await db.SaveChangesAsync();
        }
        return Ok(new
        {
            stockOutOrderID = existing.Id, orderNo = existing.OrderNo, roID = ro.Id, roNo = ro.Code,
            status = existing.Status, createdDate = existing.CreatedDate,
            parts = parts.Select(p => new { p.Id, p.PartId, p.ItemCode, p.Name, p.Unit, p.Quantity, p.Need, p.UnitPrice }).ToList()
        });
    }

    public async Task<SerApiResult<object>> BuildPrintDataAsync(int roId, string reportType, string? printType = null, string? accountNo = null)
    {
        if (roId <= 0) return Fail(400, "SerRO_Print_InvalidROID", "Thiếu ROID.");
        var ro = await db.ROs.Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return Fail(404, "SerRO_Print_ROIDNotFound", "Không tìm thấy RO.");

        var watermark = ro.Status is ROStatus.Paid or ROStatus.Finished ? "" : "BẢN NHÁP / CHƯA QUYẾT TOÁN";
        return Ok(new
        {
            reportType, printType = printType ?? "GENERAL", accountNo, watermark,
            printedAt = DateTime.Now,
            data = ProjectRO(ro)
        });
    }

    public async Task<SerApiResult<string>> BuildExportCsvAsync(int roId, string reportType)
    {
        if (roId <= 0) return new(false, 400, "SerRO_ExportDL_ROIDEmpty", "Thiếu ROID.", null);
        var ro = await db.ROs.Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == roId);
        if (ro == null) return new(false, 404, "SerRO_ExportDL_ROIDNotFound", "Không tìm thấy RO.", null);

        var sb = new StringBuilder();
        sb.AppendLine($"ReportType,{reportType},RONo,{ro.Code},PlateNo,{ro.PlateNo ?? ro.Car.Plate},CusName,\"{ro.CusName ?? ro.Customer.Name}\",Status,{SerRoStageCode.ToCode(ro.Status)}");
        sb.AppendLine("LineType,ItemCode,Name,Quantity,UnitPrice,Factor,VAT,ExpenseType,InsurancePrice,BeforeVat,AfterVat");
        foreach (var l in ro.Lines)
        {
            sb.AppendLine($"{l.Type},{l.ItemCode},\"{l.Name.Replace("\"", "\"\"")}\",{l.Quantity},{l.UnitPrice},{l.Factor},{l.VAT},{l.ExpenseType},{l.InsurancePrice},{l.BeforeVatAmount},{l.AfterVatAmount}");
        }
        return new(true, 200, "0", null, sb.ToString());
    }

    private SerApiResult<object>? ValidateCreateOrUpdate(
        SerRoCreateUpdateDto dto, bool isUpdate,
        out SerRoHeaderDto h, out List<SerRoServiceItemDto> svcs, out List<SerRoPartItemDto> parts)
    {
        h = dto?.Ser_RO ?? new SerRoHeaderDto();
        svcs = dto?.Lst_Ser_ROServiceItems ?? [];
        parts = dto?.Lst_Ser_ROPartItems ?? [];
        string pfx = isUpdate ? "SerRO_Update" : "SerRO_Create";

        if (dto?.Ser_RO == null) return Fail(400, $"{pfx}DL_InvalidInput", "Thiếu đối tượng Ser_RO.");
        if (isUpdate && (h.ROID is null or <= 0)) return Fail(400, "SerRO_Update_InvalidROID", "Thiếu ROID.");
        if (h.CarID is null or <= 0) return Fail(400, $"{pfx}_InvalidCarID", "Thiếu CarID.");
        if (h.CusID is null or <= 0) return Fail(400, $"{pfx}_InvalidCusID", "Thiếu CusID.");
        if (string.IsNullOrWhiteSpace(h.CusName)) return Fail(400, $"{pfx}_InvalidCusName", "Thiếu tên khách hàng (CusName).");
        if (h.ReminderMaintanceKm is < 0) return Fail(400, $"{pfx}_InvalidReminderMaintanceKm", "Số KM nhắc bảo dưỡng không được âm.");
        if (string.IsNullOrWhiteSpace(h.FrameNo)) return Fail(400, $"{pfx}_InvalidFrameNo", "Thiếu số khung (FrameNo).");
        if (string.IsNullOrWhiteSpace(h.PlateNo)) return Fail(400, $"{pfx}_InvalidPlateNo", "Thiếu biển số (PlateNo).");
        if (string.IsNullOrWhiteSpace(h.ModelID)) return Fail(400, $"{pfx}_InvalidModelID", "Thiếu ModelID.");
        if (h.Km is null or < 0) return Fail(400, $"{pfx}_InvalidKm", "Số Km phải >= 0.");
        if (!h.CheckInDate.HasValue) return Fail(400, $"{pfx}_InvalidCheckInDate", "Thiếu ngày vào xưởng (CheckInDate).");
        if (!h.PlanedDeliveryDate.HasValue) return Fail(400, $"{pfx}_InvalidPlanedDeliveryDate", "Thiếu ngày hẹn giao xe (PlanedDeliveryDate).");
        if (h.CheckInDate.Value > h.PlanedDeliveryDate.Value)
            return Fail(400, $"{pfx}_InvalidPlanedDeliveryDate_CheckInDate", "Ngày hẹn giao xe phải >= ngày vào xưởng.");
        if (!string.IsNullOrWhiteSpace(h.ROType) && !string.Equals(h.ROType.Trim(), "PDI", StringComparison.OrdinalIgnoreCase))
            return Fail(400, $"{pfx}_InvalidROType", "ROType chỉ chấp nhận rỗng hoặc 'PDI'.");
        if (h.InsuranceMienThuong is < 0) return Fail(400, $"{pfx}_InvalidInsuranceMienThuong", "Miễn thường phải >= 0.");
        if (h.InsuranceCheTai is < 0) return Fail(400, $"{pfx}_InvalidInsuranceCheTai", "Chế tài phải >= 0.");
        if (!string.IsNullOrWhiteSpace(h.CusRequest) && h.CusRequest.Length > 2000)
            return Fail(400, $"{pfx}_CusRequest_IsMaxLength", "Yêu cầu khách hàng vượt quá 2000 ký tự.");
        if (!string.IsNullOrWhiteSpace(h.CarStatus) && h.CarStatus.Length > 2000)
            return Fail(400, $"{pfx}_CarStatus_IsMaxLength", "Tình trạng xe vượt quá 2000 ký tự.");

        if (svcs.Count == 0)
            return Fail(400, $"{pfx}_InvalidSer_ROServiceItems", "Báo giá phải có ít nhất 1 hạng mục công việc.");

        bool hasSpk = false;
        foreach (var s in svcs)
        {
            if (s.Price is null or < 0) return Fail(400, $"{pfx}_InvalidSerPrice", "Đơn giá công việc phải >= 0.");
            if (s.VAT is null or < 0) return Fail(400, $"{pfx}_InvalidSerVAT", "VAT công việc phải >= 0.");
            if (s.Factor is null or < 0) return Fail(400, $"{pfx}_InvalidSerFactor", "Hệ số công việc phải >= 0.");
            if (s.InsurancePrice is < 0) return Fail(400, $"{pfx}_InvalidSerInsurancePrice", "Giá bảo hiểm công việc phải >= 0.");
            if (s.InsurancePrice is > 0)
            {
                var afterVat = (s.Price.Value * s.Factor.Value) * (1m + s.VAT.Value / 100m);
                if (afterVat < s.InsurancePrice.Value)
                    return Fail(400, $"{pfx}_SerInsurancePriceNotMatch", "Giá bảo hiểm công việc vượt quá thành tiền sau VAT.");
            }
            if (string.Equals(s.ROType?.Trim(), "SPK", StringComparison.OrdinalIgnoreCase)) hasSpk = true;
        }

        foreach (var p in parts)
        {
            if (p.Price is null or < 0) return Fail(400, $"{pfx}_InvalidPartPrice", "Đơn giá phụ tùng phải >= 0.");
            if (p.VAT is null or < 0) return Fail(400, $"{pfx}_InvalidPartVAT", "VAT phụ tùng phải >= 0.");
            if (p.Quantity is null or <= 0) return Fail(400, $"{pfx}_InvalidPartQuantity", "Số lượng phụ tùng phải > 0.");
            if (p.Factor is null or < 0) return Fail(400, $"{pfx}_InvalidPartFactor", "Hệ số phụ tùng phải >= 0.");
            if (p.InsurancePrice is < 0) return Fail(400, $"{pfx}_InvalidPartInsurancePrice", "Giá bảo hiểm phụ tùng phải >= 0.");
            if (p.InsurancePrice is > 0)
            {
                var afterVat = (p.Price.Value * p.Quantity.Value * p.Factor.Value) * (1m + p.VAT.Value / 100m);
                if (afterVat <= p.InsurancePrice.Value)
                    return Fail(400, $"{pfx}_PartInsurancePriceNotMatch", "Giá bảo hiểm phụ tùng phải nhỏ hơn thành tiền sau VAT.");
            }
            if (!hasSpk) p.FlagAccessory = "0";
        }

        // Canonical 20260112: Nếu có công việc/phụ tùng là ROWARRANTY thì tất cả phải là ROWARRANTY + đúng 1 FlagPTC='1'
        int warSvcs = svcs.Count(s => string.Equals(s.ExpenseType?.Trim(), "ROWARRANTY", StringComparison.OrdinalIgnoreCase));
        if (warSvcs > 0 && warSvcs != svcs.Count)
            return Fail(400, $"{pfx}_ServiceExpenseTypeNotMatchROWarranty", "Đã chọn công việc Bảo hành (ROWARRANTY) thì mọi công việc phải là Bảo hành.");

        if (parts.Count > 0)
        {
            int warParts = parts.Count(p => string.Equals(p.ExpenseType?.Trim(), "ROWARRANTY", StringComparison.OrdinalIgnoreCase));
            if (warParts > 0 && warParts != parts.Count)
                return Fail(400, $"{pfx}_PartExpenseTypeNotMatchROWarranty", "Đã chọn phụ tùng Bảo hành (ROWARRANTY) thì mọi phụ tùng phải là Bảo hành.");
            if (warParts > 0)
            {
                int ptcCount = parts.Count(p => (p.FlagPTC ?? "0").Trim() == "1");
                if (ptcCount <= 0) return Fail(400, $"{pfx}_FlagPTCNotFound", "Báo giá Bảo hành bắt buộc chọn 1 phụ tùng chính (FlagPTC='1').");
                if (ptcCount > 1) return Fail(400, $"{pfx}_FlagPTCNotOnly", "Báo giá Bảo hành chỉ được chọn duy nhất 1 phụ tùng chính (FlagPTC='1').");
            }
            else
            {
                foreach (var p in parts) p.FlagPTC = "0";
            }
        }
        return null;
    }

    private SerApiResult<object>? ValidateInsuranceAndWarranty(
        SerRoHeaderDto h, Car car, List<SerRoServiceItemDto> svcs, List<SerRoPartItemDto> parts,
        bool isUpdate, RepairOrder? existingRo)
    {
        string pfx = isUpdate ? "SerRO_Update" : "SerRO_Create";

        decimal sumAfterIns = 0;
        bool hasInsLine = false;
        foreach (var s in svcs)
        {
            if (string.Equals(s.ExpenseType?.Trim(), "ROINSURANCE", StringComparison.OrdinalIgnoreCase))
            {
                hasInsLine = true;
                var after = ((s.Price ?? 0) * (s.Factor ?? 1)) * (1m + (s.VAT ?? 0) / 100m);
                sumAfterIns += (s.InsurancePrice is > 0) ? s.InsurancePrice.Value : after;
            }
        }
        foreach (var p in parts)
        {
            if (string.Equals(p.ExpenseType?.Trim(), "ROINSURANCE", StringComparison.OrdinalIgnoreCase))
            {
                hasInsLine = true;
                var after = ((p.Price ?? 0) * (p.Quantity ?? 1) * (p.Factor ?? 1)) * (1m + (p.VAT ?? 0) / 100m);
                sumAfterIns += (p.InsurancePrice is > 0) ? p.InsurancePrice.Value : after;
            }
        }

        if (hasInsLine)
        {
            var insNo = h.InsNo?.Trim() ?? existingRo?.InsNo ?? car.InsNo;
            if (string.IsNullOrWhiteSpace(insNo))
                return Fail(400, $"{pfx}_CarIDNotInforIns", "Xe chưa có thông tin hãng bảo hiểm (InsNo) để lập hạng mục ROINSURANCE.");
            if (car.InsFinishedDate.HasValue && car.InsFinishedDate.Value.Date < DateTime.Today)
                return Fail(400, $"{pfx}_InsNoIsExpired", "Hợp đồng bảo hiểm của xe đã hết hạn (InsFinishedDate < hôm nay).");

            var mt = h.InsuranceMienThuong ?? (isUpdate ? existingRo?.InsuranceMienThuong ?? 0 : 0);
            var ct = h.InsuranceCheTai ?? (isUpdate ? existingRo?.InsuranceCheTai ?? 0 : 0);
            if (mt > sumAfterIns)
                return Fail(400, $"{pfx}_InvalidInsuranceMienThuong", "Miễn thường vượt quá tổng tiền bảo hiểm.");
            if (ct > sumAfterIns)
                return Fail(400, $"{pfx}_InvalidInsuranceCheTai", "Chế tài vượt quá tổng tiền bảo hiểm.");
            if (mt + ct > sumAfterIns)
                return Fail(400, $"{pfx}_InvalidInsuranceDeductible", "Tổng miễn thường + chế tài vượt quá tổng tiền bảo hiểm.");
        }

        bool hasWarSvc = svcs.Any(s => string.Equals(s.ExpenseType?.Trim(), "ROWARRANTY", StringComparison.OrdinalIgnoreCase));
        bool hasWarPart = parts.Any(p => string.Equals(p.ExpenseType?.Trim(), "ROWARRANTY", StringComparison.OrdinalIgnoreCase));
        if (hasWarPart && !hasWarSvc)
            return Fail(400, $"{pfx}_InvalidServiceROWarranty", "Báo giá Bảo hành có phụ tùng ROWARRANTY bắt buộc phải có công việc ROWARRANTY.");

        if (isUpdate && existingRo != null)
        {
            var hasLockedWarranty = existingRo.Lines.Any(l =>
                string.Equals(l.ExpenseType, "ROWARRANTY", StringComparison.OrdinalIgnoreCase)
                && (string.Equals(l.WarrantyStatus, "APPROVED", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(l.WarrantyStatus, "2", StringComparison.OrdinalIgnoreCase)));
            if (hasLockedWarranty)
                return Fail(400, "SerRO_Update_WarrantyStatusNotMatched", "RO có hạng mục bảo hành đã được phê duyệt — không thể cập nhật.");
        }
        return null;
    }

    private static void ApplyRoHeader(RepairOrder ro, SerRoHeaderDto h, Car car, string actor, bool isUpdate)
    {
        ro.DealerCode = h.DealerCode?.Trim() ?? (isUpdate ? ro.DealerCode : null) ?? car.DealerCode ?? "VNN054";
        ro.CarId = car.Id;
        ro.CustomerId = car.CustomerId;
        ro.Odometer = h.Km ?? (isUpdate ? ro.Odometer : 0);
        ro.IntakeAt = h.CheckInDate ?? ro.IntakeAt;
        ro.ExpectedDelivery = h.PlanedDeliveryDate ?? ro.ExpectedDelivery;
        ro.ScheduleDate = h.ScheduleDate ?? (isUpdate ? ro.ScheduleDate : null);
        ro.PlanedDuration = h.PlanedDuration ?? (isUpdate ? ro.PlanedDuration : null);
        ro.CustomerRequest = h.CusRequest != null ? h.CusRequest.Trim() : (isUpdate ? ro.CustomerRequest : null);
        ro.IntakeNote = h.CarStatus != null ? h.CarStatus.Trim() : (isUpdate ? ro.IntakeNote : null);
        ro.ServiceAdvisor = !string.IsNullOrWhiteSpace(h.Assistant) ? h.Assistant.Trim() : (isUpdate ? ro.ServiceAdvisor : actor);
        ro.Technician = h.Engineer != null ? h.Engineer.Trim() : (isUpdate ? ro.Technician : null);
        ro.QA = h.QA != null ? h.QA.Trim() : (isUpdate ? ro.QA : null);
        ro.Operator = h.Operator != null ? h.Operator.Trim() : (isUpdate ? ro.Operator : null);
        ro.QuanDoc = h.QuanDoc != null ? h.QuanDoc.Trim() : (isUpdate ? ro.QuanDoc : null);
        ro.Remark = h.Remark != null ? h.Remark.Trim() : (isUpdate ? ro.Remark : null);
        ro.SRPDDHRemark = h.SRPDDHRemark != null ? h.SRPDDHRemark.Trim() : (isUpdate ? ro.SRPDDHRemark : null);
        ro.FlagPause = !string.IsNullOrWhiteSpace(h.FlagPause) ? h.FlagPause.Trim() : (isUpdate ? ro.FlagPause : "0");
        ro.CusName = h.CusName?.Trim() ?? (isUpdate ? ro.CusName : null) ?? car.Customer?.Name;
        ro.CusAddress = h.CusAddress != null ? h.CusAddress.Trim() : (isUpdate ? ro.CusAddress : car.Customer?.Address);
        ro.CusTel = h.CusTel != null ? h.CusTel.Trim() : (isUpdate ? ro.CusTel : (car.Customer?.Tel ?? ""));
        ro.CusMobile = h.CusMobile != null ? h.CusMobile.Trim() : (isUpdate ? ro.CusMobile : (car.Customer?.Mobile ?? car.Customer?.Phone ?? ""));
        ro.CusTaxCode = h.CusTaxCode != null ? h.CusTaxCode.Trim() : (isUpdate ? ro.CusTaxCode : car.Customer?.TaxCode);
        ro.CusTypeID = h.CusTypeID != null ? h.CusTypeID.Trim() : (isUpdate ? ro.CusTypeID : car.Customer?.CusTypeID);
        ro.IDCardNo = h.IDCardNo != null ? h.IDCardNo.Trim() : (isUpdate ? ro.IDCardNo : car.Customer?.IDCardNo);
        ro.PlateNo = h.PlateNo?.Trim() ?? (isUpdate ? ro.PlateNo : null) ?? car.Plate;
        ro.FrameNo = h.FrameNo?.Trim() ?? (isUpdate ? ro.FrameNo : null) ?? car.Vin;
        ro.EngineNo = h.EngineNo != null ? h.EngineNo.Trim() : (isUpdate ? ro.EngineNo : car.EngineNo);
        ro.ColorCode = h.ColorCode != null ? h.ColorCode.Trim() : (isUpdate ? ro.ColorCode : car.Color);
        ro.TradeMarkCode = h.TradeMarkCode != null ? h.TradeMarkCode.Trim() : (isUpdate ? ro.TradeMarkCode : car.TradeMarkCode);
        ro.TradeMarkName = h.TradeMarkName != null ? h.TradeMarkName.Trim() : (isUpdate ? ro.TradeMarkName : car.TradeMarkName);
        ro.ModelID = h.ModelID?.Trim() ?? (isUpdate ? ro.ModelID : null) ?? car.ModelID;
        ro.ModelCode = h.ModelCode != null ? h.ModelCode.Trim() : (isUpdate ? ro.ModelCode : car.ModelCode);
        ro.ModelName = h.ModelName != null ? h.ModelName.Trim() : (isUpdate ? ro.ModelName : car.Model);
        ro.BatteryNo = h.BatteryNo != null ? h.BatteryNo.Trim() : (isUpdate ? ro.BatteryNo : car.BatteryNo);
        ro.SerialNo = h.SerialNo != null ? h.SerialNo.Trim() : (isUpdate ? ro.SerialNo : car.SerialNo);
        ro.CusWaiting = !string.IsNullOrWhiteSpace(h.CusWaiting) ? h.CusWaiting.Trim() : (isUpdate ? ro.CusWaiting : "0");
        ro.CarWashRequested = !string.IsNullOrWhiteSpace(h.CarWashRequested) ? h.CarWashRequested.Trim() : (isUpdate ? ro.CarWashRequested : "0");
        ro.UseSHPart = !string.IsNullOrWhiteSpace(h.UseSHPart) ? h.UseSHPart.Trim() : (isUpdate ? ro.UseSHPart : "0");
        ro.PayByCard = !string.IsNullOrWhiteSpace(h.PayByCard) ? h.PayByCard.Trim() : (isUpdate ? ro.PayByCard : "0");
        ro.IsReRepair = !string.IsNullOrWhiteSpace(h.IsReRepair) ? h.IsReRepair.Trim() : (isUpdate ? ro.IsReRepair : "0");
        ro.IsCusPaymentAll = !string.IsNullOrWhiteSpace(h.IsCusPaymentAll) ? h.IsCusPaymentAll.Trim() : (isUpdate ? ro.IsCusPaymentAll : "0");
        ro.FlagOnlyPoint = !string.IsNullOrWhiteSpace(h.FlagOnlyPoint) ? h.FlagOnlyPoint.Trim() : (isUpdate ? ro.FlagOnlyPoint : "0");
        ro.FlagBackLSC = !string.IsNullOrWhiteSpace(h.FlagBackLSC) ? h.FlagBackLSC.Trim() : (isUpdate ? ro.FlagBackLSC : "0");
        ro.ReminderMaintanceDate = h.ReminderMaintanceDate ?? (isUpdate ? ro.ReminderMaintanceDate : null);
        ro.ReminderMaintanceKm = h.ReminderMaintanceKm ?? (isUpdate ? ro.ReminderMaintanceKm : null);
        ro.WorkDoneSoon = h.WorkDoneSoon != null ? h.WorkDoneSoon.Trim() : (isUpdate ? ro.WorkDoneSoon : null);
        ro.ROType = h.ROType != null ? (string.IsNullOrWhiteSpace(h.ROType) ? null : h.ROType.Trim().ToUpperInvariant()) : (isUpdate ? ro.ROType : null);
        ro.TermsOfRepair = h.TermsOfRepair != null ? h.TermsOfRepair.Trim() : (isUpdate ? ro.TermsOfRepair : null);
        ro.LevelOfInspection = h.LevelOfInspection?.Trim() ?? ro.LevelOfInspection;
        ro.InsNo = h.InsNo != null ? h.InsNo.Trim() : (isUpdate ? ro.InsNo : car.InsNo);
        ro.InsName = h.InsName != null ? h.InsName.Trim() : (isUpdate ? ro.InsName : car.InsName);
        ro.InsAddress = h.InsAddress != null ? h.InsAddress.Trim() : (isUpdate ? ro.InsAddress : car.InsAddress);
        ro.InsPhone = h.InsPhone != null ? h.InsPhone.Trim() : (isUpdate ? ro.InsPhone : car.InsPhone);
        ro.InsTaxCode = h.InsTaxCode != null ? h.InsTaxCode.Trim() : (isUpdate ? ro.InsTaxCode : car.InsTaxCode);
        ro.InsuranceMienThuong = h.InsuranceMienThuong ?? (isUpdate ? ro.InsuranceMienThuong : 0);
        ro.InsuranceCheTai = h.InsuranceCheTai ?? (isUpdate ? ro.InsuranceCheTai : 0);
        ro.InsuranceDeductible = ro.InsuranceMienThuong + ro.InsuranceCheTai;
        ro.AdvisoryCode = h.AdvisoryCode != null ? h.AdvisoryCode.Trim() : (isUpdate ? ro.AdvisoryCode : null);
        ro.AdvisoryPhone = h.AdvisoryPhone != null ? h.AdvisoryPhone.Trim() : (isUpdate ? ro.AdvisoryPhone : null);
        ro.AppId = h.AppId != null ? h.AppId.Trim() : (isUpdate ? ro.AppId : null);
        ro.ReceptionFNo = h.ReceptionFNo != null ? h.ReceptionFNo.Trim() : (isUpdate ? ro.ReceptionFNo : null);
        ro.DlrPDIReqNo = h.DlrPDIReqNo != null ? h.DlrPDIReqNo.Trim() : (isUpdate ? ro.DlrPDIReqNo : null);
        ro.CardNo = h.CardNo != null ? h.CardNo.Trim() : (isUpdate ? ro.CardNo : null);
        ro.MemberNo = h.MemberNo != null ? h.MemberNo.Trim() : (isUpdate ? ro.MemberNo : null);
        if (isUpdate) { ro.ModifyDate = DateTime.Now; ro.ModifyBy = actor; }
    }

    private void UpsertRoLines(RepairOrder ro, List<SerRoServiceItemDto> svcs, List<SerRoPartItemDto> parts)
    {
        var existingById = ro.Lines.ToDictionary(l => l.Id);
        var keepIds = new HashSet<int>();

        foreach (var s in svcs)
        {
            if (s.ItemID is > 0 && existingById.TryGetValue(s.ItemID.Value, out var ex) && ex.Type == LineType.Labor)
            {
                keepIds.Add(ex.Id);
                ex.SerId = s.SerID?.Trim() ?? ex.SerId;
                ex.ItemCode = s.SerCode?.Trim() ?? ex.ItemCode;
                ex.Name = !string.IsNullOrWhiteSpace(s.SerName) ? s.SerName.Trim() : ex.Name;
                ex.StdManHour = s.StdManHour ?? ex.StdManHour;
                ex.ActManHour = s.ActManHour ?? ex.ActManHour;
                ex.Factor = s.Factor ?? ex.Factor;
                ex.UnitPrice = s.Price ?? ex.UnitPrice;
                ex.VAT = s.VAT ?? ex.VAT;
                ex.Note = s.Note != null ? s.Note.Trim() : ex.Note;
                ex.Remark = s.Remark != null ? s.Remark.Trim() : ex.Remark;
                ex.ROType = s.ROType?.Trim() ?? ex.ROType;
                ex.ExpenseType = !string.IsNullOrWhiteSpace(s.ExpenseType) ? s.ExpenseType.Trim().ToUpperInvariant() : ex.ExpenseType;
                ex.WarrantyStatus = s.WarrantyStatus != null ? s.WarrantyStatus.Trim() : ex.WarrantyStatus;
                ex.InsurancePrice = s.InsurancePrice ?? ex.InsurancePrice;
                ex.CamId = s.CamID != null ? s.CamID.Trim() : ex.CamId;
                ex.CamMarketingNo = s.CamMarketingNo != null ? s.CamMarketingNo.Trim() : ex.CamMarketingNo;
                ex.EngineerId = s.EngineerID != null ? s.EngineerID.Trim() : ex.EngineerId;
                ex.EngineerName = s.EngineerName != null ? s.EngineerName.Trim() : ex.EngineerName;
                ex.GroupRId = s.GroupRID != null ? s.GroupRID.Trim() : ex.GroupRId;
                ex.GroupRName = s.GroupRName != null ? s.GroupRName.Trim() : ex.GroupRName;
                ex.FlagAccrual = !string.IsNullOrWhiteSpace(s.FlagAccrual) ? s.FlagAccrual.Trim() : ex.FlagAccrual;
                // Giữ nguyên Status='1' nếu dòng công việc đã xong và DTO không gửi status mới
                if (!string.IsNullOrWhiteSpace(s.Status) && ex.Status != "1") ex.Status = s.Status.Trim();
                ex.FlagWarranty = !string.IsNullOrWhiteSpace(s.FlagWarranty) ? s.FlagWarranty.Trim() : ex.FlagWarranty;
                ex.NguyenNhan = s.NguyenNhan != null ? s.NguyenNhan.Trim() : ex.NguyenNhan;
                ex.Result = s.Result != null ? s.Result.Trim() : ex.Result;
            }
            else
            {
                ro.Lines.Add(new RepairLine
                {
                    Type = LineType.Labor,
                    SerId = s.SerID?.Trim(),
                    ItemCode = s.SerCode?.Trim(),
                    Name = string.IsNullOrWhiteSpace(s.SerName) ? (s.SerCode?.Trim() ?? "Công dịch vụ") : s.SerName.Trim(),
                    Quantity = 1,
                    StdManHour = s.StdManHour ?? 1,
                    ActManHour = s.ActManHour ?? 1,
                    Factor = s.Factor ?? 1,
                    UnitPrice = s.Price ?? 0,
                    VAT = s.VAT ?? 0,
                    Note = s.Note?.Trim(),
                    Remark = s.Remark?.Trim(),
                    ROType = s.ROType?.Trim() ?? "SCC",
                    ExpenseType = string.IsNullOrWhiteSpace(s.ExpenseType) ? "ROREPAIR" : s.ExpenseType.Trim().ToUpperInvariant(),
                    WarrantyStatus = s.WarrantyStatus?.Trim(),
                    InsurancePrice = s.InsurancePrice ?? 0,
                    CamId = s.CamID?.Trim(),
                    CamMarketingNo = s.CamMarketingNo?.Trim(),
                    EngineerId = s.EngineerID?.Trim(),
                    EngineerName = s.EngineerName?.Trim(),
                    GroupRId = s.GroupRID?.Trim(),
                    GroupRName = s.GroupRName?.Trim(),
                    FlagAccrual = string.IsNullOrWhiteSpace(s.FlagAccrual) ? "0" : s.FlagAccrual.Trim(),
                    Status = string.IsNullOrWhiteSpace(s.Status) ? "0" : s.Status.Trim(),
                    FlagWarranty = string.IsNullOrWhiteSpace(s.FlagWarranty) ? "0" : s.FlagWarranty.Trim(),
                    NguyenNhan = s.NguyenNhan?.Trim(),
                    Result = s.Result?.Trim()
                });
            }
        }

        foreach (var p in parts)
        {
            var qty = p.Quantity ?? 1;
            if (p.ItemID is > 0 && existingById.TryGetValue(p.ItemID.Value, out var ex) && ex.Type == LineType.Part)
            {
                keepIds.Add(ex.Id);
                ex.PartId = p.PartID ?? ex.PartId;
                ex.ItemCode = p.PartCode?.Trim() ?? ex.ItemCode;
                ex.EngName = p.EngName != null ? p.EngName.Trim() : ex.EngName;
                ex.Name = !string.IsNullOrWhiteSpace(p.VieName) ? p.VieName.Trim() : ex.Name;
                ex.Unit = p.Unit?.Trim() ?? ex.Unit;
                ex.Quantity = qty;
                ex.Need = p.Need ?? qty;
                ex.UnitPrice = p.Price ?? ex.UnitPrice;
                ex.Factor = p.Factor ?? ex.Factor;
                ex.VAT = p.VAT ?? ex.VAT;
                ex.Note = p.Note != null ? p.Note.Trim() : ex.Note;
                ex.Remark = p.Remark != null ? p.Remark.Trim() : ex.Remark;
                ex.ROType = p.ROType != null ? p.ROType.Trim() : ex.ROType;
                ex.ExpenseType = !string.IsNullOrWhiteSpace(p.ExpenseType) ? p.ExpenseType.Trim().ToUpperInvariant() : ex.ExpenseType;
                ex.WarrantyStatus = p.WarrantyStatus != null ? p.WarrantyStatus.Trim() : ex.WarrantyStatus;
                ex.InsurancePrice = p.InsurancePrice ?? ex.InsurancePrice;
                ex.CamMarketingNo = p.CamMarketingNo != null ? p.CamMarketingNo.Trim() : ex.CamMarketingNo;
                ex.InventoryQuantity = p.InventoryQuantity ?? ex.InventoryQuantity;
                ex.CamId = p.CamID != null ? p.CamID.Trim() : ex.CamId;
                ex.PartPriceId = p.PartPriceID != null ? p.PartPriceID.Trim() : ex.PartPriceId;
                ex.SIPPPrice = p.SIPPPrice ?? ex.SIPPPrice;
                ex.FlagAccrual = !string.IsNullOrWhiteSpace(p.FlagAccrual) ? p.FlagAccrual.Trim() : ex.FlagAccrual;
                ex.FlagInTST = !string.IsNullOrWhiteSpace(p.FlagInTST) ? p.FlagInTST.Trim() : ex.FlagInTST;
                ex.FlagAccessory = !string.IsNullOrWhiteSpace(p.FlagAccessory) ? p.FlagAccessory.Trim() : ex.FlagAccessory;
                ex.TypeName = p.TypeName != null ? p.TypeName.Trim() : ex.TypeName;
                ex.FlagPTC = !string.IsNullOrWhiteSpace(p.FlagPTC) ? p.FlagPTC.Trim() : ex.FlagPTC;
            }
            else
            {
                ro.Lines.Add(new RepairLine
                {
                    Type = LineType.Part,
                    PartId = p.PartID,
                    ItemCode = p.PartCode?.Trim(),
                    EngName = p.EngName?.Trim(),
                    Name = string.IsNullOrWhiteSpace(p.VieName) ? (p.PartCode?.Trim() ?? "Phụ tùng") : p.VieName.Trim(),
                    Unit = p.Unit?.Trim() ?? "cái",
                    Quantity = qty,
                    Need = p.Need ?? qty,
                    UnitPrice = p.Price ?? 0,
                    Factor = p.Factor ?? 1,
                    VAT = p.VAT ?? 0,
                    Note = p.Note?.Trim(),
                    Remark = p.Remark?.Trim(),
                    ROType = p.ROType?.Trim(),
                    ExpenseType = string.IsNullOrWhiteSpace(p.ExpenseType) ? "ROREPAIR" : p.ExpenseType.Trim().ToUpperInvariant(),
                    WarrantyStatus = p.WarrantyStatus?.Trim(),
                    InsurancePrice = p.InsurancePrice ?? 0,
                    CamMarketingNo = p.CamMarketingNo?.Trim(),
                    InventoryQuantity = p.InventoryQuantity ?? 0,
                    CamId = p.CamID?.Trim(),
                    PartPriceId = p.PartPriceID?.Trim(),
                    SIPPPrice = p.SIPPPrice ?? 0,
                    FlagAccrual = string.IsNullOrWhiteSpace(p.FlagAccrual) ? "0" : p.FlagAccrual.Trim(),
                    FlagInTST = string.IsNullOrWhiteSpace(p.FlagInTST) ? "0" : p.FlagInTST.Trim(),
                    FlagAccessory = string.IsNullOrWhiteSpace(p.FlagAccessory) ? "0" : p.FlagAccessory.Trim(),
                    TypeName = p.TypeName?.Trim(),
                    FlagPTC = string.IsNullOrWhiteSpace(p.FlagPTC) ? "0" : p.FlagPTC.Trim()
                });
            }
        }

        // Xóa các dòng cũ không còn trong danh sách gửi lên
        var toRemove = existingById.Values.Where(x => !keepIds.Contains(x.Id)).ToList();
        if (toRemove.Count > 0)
        {
            foreach (var r in toRemove) ro.Lines.Remove(r);
            db.Lines.RemoveRange(toRemove);
        }
    }

    private async Task SyncServiceEngineersAsync(RepairOrder ro, string actor)
    {
        var existingEngs = await db.SerROServiceItemEngineers.Where(x => x.ROId == ro.Id).ToListAsync();
        if (existingEngs.Count > 0) db.SerROServiceItemEngineers.RemoveRange(existingEngs);
        foreach (var l in ro.Lines.Where(x => x.Type == LineType.Labor && !string.IsNullOrWhiteSpace(x.EngineerId)))
        {
            db.SerROServiceItemEngineers.Add(new SerROServiceItemEngineer
            {
                ROId = ro.Id, ItemId = l.Id, DealerCode = ro.DealerCode,
                EngineerId = l.EngineerId!, EngineerName = l.EngineerName,
                GroupRId = l.GroupRId, GroupRName = l.GroupRName,
                ActManHour = l.ActManHour, Status = l.Status, CreatedBy = actor
            });
        }
        await db.SaveChangesAsync();
    }

    private static void ApplyRoLines(RepairOrder ro, List<SerRoServiceItemDto> svcs, List<SerRoPartItemDto> parts)
    {
        foreach (var s in svcs)
        {
            ro.Lines.Add(new RepairLine
            {
                Type = LineType.Labor,
                SerId = s.SerID?.Trim(),
                ItemCode = s.SerCode?.Trim(),
                Name = string.IsNullOrWhiteSpace(s.SerName) ? (s.SerCode?.Trim() ?? "Công dịch vụ") : s.SerName.Trim(),
                Quantity = 1,
                StdManHour = s.StdManHour ?? 1,
                ActManHour = s.ActManHour ?? 1,
                Factor = s.Factor ?? 1,
                UnitPrice = s.Price ?? 0,
                VAT = s.VAT ?? 0,
                Note = s.Note?.Trim(),
                Remark = s.Remark?.Trim(),
                ROType = s.ROType?.Trim() ?? "SCC",
                ExpenseType = string.IsNullOrWhiteSpace(s.ExpenseType) ? "ROREPAIR" : s.ExpenseType.Trim().ToUpperInvariant(),
                WarrantyStatus = s.WarrantyStatus?.Trim(),
                InsurancePrice = s.InsurancePrice ?? 0,
                CamId = s.CamID?.Trim(),
                CamMarketingNo = s.CamMarketingNo?.Trim(),
                EngineerId = s.EngineerID?.Trim(),
                EngineerName = s.EngineerName?.Trim(),
                GroupRId = s.GroupRID?.Trim(),
                GroupRName = s.GroupRName?.Trim(),
                FlagAccrual = string.IsNullOrWhiteSpace(s.FlagAccrual) ? "0" : s.FlagAccrual.Trim(),
                Status = string.IsNullOrWhiteSpace(s.Status) ? "0" : s.Status.Trim(),
                FlagWarranty = string.IsNullOrWhiteSpace(s.FlagWarranty) ? "0" : s.FlagWarranty.Trim(),
                NguyenNhan = s.NguyenNhan?.Trim(),
                Result = s.Result?.Trim()
            });
        }
        foreach (var p in parts)
        {
            var qty = p.Quantity ?? 1;
            ro.Lines.Add(new RepairLine
            {
                Type = LineType.Part,
                PartId = p.PartID,
                ItemCode = p.PartCode?.Trim(),
                EngName = p.EngName?.Trim(),
                Name = string.IsNullOrWhiteSpace(p.VieName) ? (p.PartCode?.Trim() ?? "Phụ tùng") : p.VieName.Trim(),
                Unit = p.Unit?.Trim() ?? "cái",
                Quantity = qty,
                Need = p.Need ?? qty,
                UnitPrice = p.Price ?? 0,
                Factor = p.Factor ?? 1,
                VAT = p.VAT ?? 0,
                Note = p.Note?.Trim(),
                Remark = p.Remark?.Trim(),
                ROType = p.ROType?.Trim(),
                ExpenseType = string.IsNullOrWhiteSpace(p.ExpenseType) ? "ROREPAIR" : p.ExpenseType.Trim().ToUpperInvariant(),
                WarrantyStatus = p.WarrantyStatus?.Trim(),
                InsurancePrice = p.InsurancePrice ?? 0,
                CamMarketingNo = p.CamMarketingNo?.Trim(),
                InventoryQuantity = p.InventoryQuantity ?? 0,
                CamId = p.CamID?.Trim(),
                PartPriceId = p.PartPriceID?.Trim(),
                SIPPPrice = p.SIPPPrice ?? 0,
                FlagAccrual = string.IsNullOrWhiteSpace(p.FlagAccrual) ? "0" : p.FlagAccrual.Trim(),
                FlagInTST = string.IsNullOrWhiteSpace(p.FlagInTST) ? "0" : p.FlagInTST.Trim(),
                FlagAccessory = string.IsNullOrWhiteSpace(p.FlagAccessory) ? "0" : p.FlagAccessory.Trim(),
                TypeName = p.TypeName?.Trim(),
                FlagPTC = string.IsNullOrWhiteSpace(p.FlagPTC) ? "0" : p.FlagPTC.Trim()
            });
        }
    }
}
