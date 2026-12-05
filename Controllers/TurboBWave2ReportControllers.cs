using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

internal static class TurboBWave2ControllerSupport
{
    internal static string? ResolveDealerScope(ControllerBase c, string? queryDealerCode)
    {
        var claimDealer = c.User?.FindFirst("dealerCode")?.Value ?? c.Request?.Headers["X-Dealer-Code"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(claimDealer) && !string.Equals(claimDealer.Trim(), "HTC", StringComparison.OrdinalIgnoreCase))
            return claimDealer.Trim().ToUpperInvariant();
        return string.IsNullOrWhiteSpace(queryDealerCode) ? null : queryDealerCode.Trim().ToUpperInvariant();
    }

    internal static bool IsDealerUser(ControllerBase c) => ResolveDealerScope(c, null) != null;

    internal static IActionResult HqForbidden(ControllerBase c)
        => c.StatusCode(403, new { ok = false, errorCode = "ErrCarSv.Sys_Access_CheckDeny", error = "Người dùng đại lý không có quyền truy cập endpoint HQ." });

    internal static IActionResult ToActionResult<T>(ControllerBase c, SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => c.Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        403 => c.StatusCode(403, new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        404 => c.NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => c.BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    internal static FileContentResult CsvFile(ControllerBase c, string csv, string fileName)
        => c.File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", fileName);
}

/// <summary>1. Port 1:1 RptDMSSerWarrantyMainPartController.cs (2 actions) — Rpt_DMSSer_Warranty_MainPart.</summary>
[ApiController]
[Route("api/v1/rpt-dms-ser-warranty-main-part")]
[Produces("application/json")]
public class TurboBWave2RptDMSSerWarrantyMainPartApiController(ITurboBWave2RptDMSSerWarrantyMainPartService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? partCode, [FromQuery] string? reportDateFrom, [FromQuery] string? reportDateTo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        return TurboBWave2ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(partCode, reportDateFrom, reportDateTo));
    }

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ(
        [FromQuery] string? partCode, [FromQuery] string? reportDateFrom, [FromQuery] string? reportDateTo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        var r = await svc.ExportSearchHQAsync(partCode, reportDateFrom, reportDateTo);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Rpt_DMSSer_Warranty_MainPart_HQ.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>2. Port 1:1 RptDMSSerXeConHanBaoHanhController.cs (2 actions) — Rpt_DMSSer_XeConHanBaoHanh.</summary>
[ApiController]
[Route("api/v1/rpt-dms-ser-xe-con-han-bao-hanh")]
[Produces("application/json")]
public class TurboBWave2RptDMSSerXeConHanBaoHanhApiController(ITurboBWave2RptDMSSerXeConHanBaoHanhService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? orginal, [FromQuery] string? modelCode, [FromQuery] string? vin,
        [FromQuery] string? warrantyDateStartFrom, [FromQuery] string? warrantyDateStartTo,
        [FromQuery] string? warrantyDateEndFrom, [FromQuery] string? warrantyDateEndTo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        return TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.SearchHQAsync(dealerCode, orginal, modelCode, vin, warrantyDateStartFrom, warrantyDateStartTo, warrantyDateEndFrom, warrantyDateEndTo));
    }

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? orginal, [FromQuery] string? modelCode, [FromQuery] string? vin,
        [FromQuery] string? warrantyDateStartFrom, [FromQuery] string? warrantyDateStartTo,
        [FromQuery] string? warrantyDateEndFrom, [FromQuery] string? warrantyDateEndTo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        var r = await svc.ExportSearchHQAsync(dealerCode, orginal, modelCode, vin, warrantyDateStartFrom, warrantyDateStartTo, warrantyDateEndFrom, warrantyDateEndTo);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Rpt_DMSSer_XeConHanBaoHanh_HQ.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>3. Port 1:1 RptDMSSerXeLuuKhoController.cs (2 actions) — Rpt_DMSSer_XeLuuKho.</summary>
[ApiController]
[Route("api/v1/rpt-dms-ser-xe-luu-kho")]
[Produces("application/json")]
public class TurboBWave2RptDMSSerXeLuuKhoApiController(ITurboBWave2RptDMSSerXeLuuKhoService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? orginal, [FromQuery] string? modelCode, [FromQuery] string? vin,
        [FromQuery] string? storeDateFrom, [FromQuery] string? storeDateTo,
        [FromQuery] string? deliveryDateFrom, [FromQuery] string? deliveryDateTo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        return TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.SearchHQAsync(dealerCode, orginal, modelCode, vin, storeDateFrom, storeDateTo, deliveryDateFrom, deliveryDateTo));
    }

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? orginal, [FromQuery] string? modelCode, [FromQuery] string? vin,
        [FromQuery] string? storeDateFrom, [FromQuery] string? storeDateTo,
        [FromQuery] string? deliveryDateFrom, [FromQuery] string? deliveryDateTo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        var r = await svc.ExportSearchHQAsync(dealerCode, orginal, modelCode, vin, storeDateFrom, storeDateTo, deliveryDateFrom, deliveryDateTo);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Rpt_DMSSer_XeLuuKho_HQ.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>4. Port 1:1 RptInventoryBalanceGroupByPartController.cs (3 actions) — Rpt_InventoryBalance_GroupByPart.</summary>
[ApiController]
[Route("api/v1/rpt-inventory-balance-group-by-part")]
[Produces("application/json")]
public class TurboBWave2RptInventoryBalanceGroupByPartApiController(ITurboBWave2RptInventoryBalanceGroupByPartService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? partCode, [FromQuery] string? dealerCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.SearchDLAsync(partCode, TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), ft_PageIndex, ft_PageSize));

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? partCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        return TurboBWave2ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(partCode, ft_PageIndex, ft_PageSize));
    }

    [HttpGet("export-excel-hq")]
    public async Task<IActionResult> ExportExcelHQ([FromQuery] string? partCode)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        var r = await svc.ExportExcelHQAsync(partCode);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Rpt_InventoryBalance_GroupByPart_HQ.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>5. Port 1:1 RptInventoryBalanceStationInvQtyMinController.cs (2 actions) — Rpt_InventoryBalance_StationInvQtyMin.</summary>
[ApiController]
[Route("api/v1/rpt-inventory-balance-station-inv-qty-min")]
[Produces("application/json")]
public class TurboBWave2RptInventoryBalanceStationInvQtyMinApiController(ITurboBWave2RptInventoryBalanceStationInvQtyMinService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dealerCode, [FromQuery] string? bomCode, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        return TurboBWave2ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(dealerCode, bomCode));
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? dealerCode, [FromQuery] string? bomCode, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        var r = await svc.ExportHQAsync(dealerCode, bomCode);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Rpt_InventoryBalance_StationInvQtyMin_HQ.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>6. Port 1:1 RptSerCamMarketingHTCSummaryController.cs (2 actions) — Rpt_SerCamMarketingHTC_Summary.</summary>
[ApiController]
[Route("api/v1/rpt-ser-cam-marketing-htc-summary")]
[Produces("application/json")]
public class TurboBWave2RptSerCamMarketingHTCSummaryApiController(ITurboBWave2RptSerCamMarketingHTCSummaryService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? checkInDateFrom, [FromQuery] string? checkInDateTo,
        [FromQuery] string? camMarketingNo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        return TurboBWave2ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(dealerCode, checkInDateFrom, checkInDateTo, camMarketingNo));
    }

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? checkInDateFrom, [FromQuery] string? checkInDateTo,
        [FromQuery] string? camMarketingNo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        var r = await svc.ExportSearchHQAsync(dealerCode, checkInDateFrom, checkInDateTo, camMarketingNo);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Rpt_SerCamMarketingHTC_Summary_HQ.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>7. Port 1:1 RptSerRODetailController.cs (4 actions) — Rpt_SerRO_Detail.</summary>
[ApiController]
[Route("api/v1/rpt-ser-ro-detail")]
[Produces("application/json")]
public class TurboBWave2RptSerRODetailApiController(ITurboBWave2RptSerRODetailService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? checkInDateFrom, [FromQuery] string? checkInDateTo,
        [FromQuery] string? actualDeliveryDateFrom, [FromQuery] string? actualDeliveryDateTo, [FromQuery] string? flagDataWH)
        => TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.SearchAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo, isHq: false));

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? checkInDateFrom, [FromQuery] string? checkInDateTo,
        [FromQuery] string? actualDeliveryDateFrom, [FromQuery] string? actualDeliveryDateTo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        return TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.SearchAsync(dealerCode, checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo, isHq: true));
    }

    [HttpGet("export-excel-dl")]
    public async Task<IActionResult> ExportExcelDL(
        [FromQuery] string? dealerCode, [FromQuery] string? checkInDateFrom, [FromQuery] string? checkInDateTo,
        [FromQuery] string? actualDeliveryDateFrom, [FromQuery] string? actualDeliveryDateTo, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportCsvAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo, isHq: false);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Rpt_SerRO_Detail_DL.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-excel-hq")]
    public async Task<IActionResult> ExportExcelHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? checkInDateFrom, [FromQuery] string? checkInDateTo,
        [FromQuery] string? actualDeliveryDateFrom, [FromQuery] string? actualDeliveryDateTo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        var r = await svc.ExportCsvAsync(dealerCode, checkInDateFrom, checkInDateTo, actualDeliveryDateFrom, actualDeliveryDateTo, isHq: true);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Rpt_SerRO_Detail_HQ.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>8. Port 1:1 RptSlowRotationPartsController.cs (4 actions) — Rpt_SlowRotationParts.</summary>
[ApiController]
[Route("api/v1/rpt-slow-rotation-parts")]
[Produces("application/json")]
public class TurboBWave2RptSlowRotationPartsApiController(ITurboBWave2RptSlowRotationPartsService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? vieName,
        [FromQuery] string? rotationTimeValueFrom, [FromQuery] string? rotationTimeValueTo,
        [FromQuery] string? tradingDateFrom, [FromQuery] string? tradingDateTo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        return TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.SearchAsync(dealerCode, partCode, vieName, rotationTimeValueFrom, rotationTimeValueTo, tradingDateFrom, tradingDateTo, isHq: true));
    }

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? vieName,
        [FromQuery] string? rotationTimeValueFrom, [FromQuery] string? rotationTimeValueTo,
        [FromQuery] string? tradingDateFrom, [FromQuery] string? tradingDateTo, [FromQuery] string? flagDataWH)
        => TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.SearchAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), partCode, vieName, rotationTimeValueFrom, rotationTimeValueTo, tradingDateFrom, tradingDateTo, isHq: false));

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? vieName,
        [FromQuery] string? rotationTimeValueFrom, [FromQuery] string? rotationTimeValueTo,
        [FromQuery] string? tradingDateFrom, [FromQuery] string? tradingDateTo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        var r = await svc.ExportCsvAsync(dealerCode, partCode, vieName, rotationTimeValueFrom, rotationTimeValueTo, tradingDateFrom, tradingDateTo, isHq: true);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Rpt_SlowRotationParts_HQ.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? vieName,
        [FromQuery] string? rotationTimeValueFrom, [FromQuery] string? rotationTimeValueTo,
        [FromQuery] string? tradingDateFrom, [FromQuery] string? tradingDateTo, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportCsvAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), partCode, vieName, rotationTimeValueFrom, rotationTimeValueTo, tradingDateFrom, tradingDateTo, isHq: false);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Rpt_SlowRotationParts_DL.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>9. Port 1:1 RptVehicleServiceFrequencyController.cs (4 actions) — Rpt_Vehicle_Service_Frequency.</summary>
[ApiController]
[Route("api/v1/rpt-vehicle-service-frequency")]
[Produces("application/json")]
public class TurboBWave2RptVehicleServiceFrequencyApiController(ITurboBWave2RptVehicleServiceFrequencyService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.SearchAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, isHq: false));

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        return TurboBWave2ControllerSupport.ToActionResult(this, await svc.SearchAsync(dealerCode, fromDate, toDate, isHq: true));
    }

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportCsvAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, isHq: false);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Rpt_Vehicle_Service_Frequency_DL.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        var r = await svc.ExportCsvAsync(dealerCode, fromDate, toDate, isHq: true);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Rpt_Vehicle_Service_Frequency_HQ.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>10. Port 1:1 Ser_InvReportCusDebitRptController.cs (3 actions) — Ser_InvReportCusDebitRpt.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-cus-debit-rpt")]
[Produces("application/json")]
public class TurboBWave2SerInvReportCusDebitRptApiController(ITurboBWave2SerInvReportCusDebitRptService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.SearchDLAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportCusDebitRpt_DL.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.PrintDLAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));
}

/// <summary>11. Port 1:1 SerCampaignDealerRptController.cs (4 actions) — Ser_CampaignDealerRpt.</summary>
[ApiController]
[Route("api/v1/ser-campaign-dealer-rpt")]
[Produces("application/json")]
public class TurboBWave2SerCampaignDealerRptApiController(ITurboBWave2SerCampaignDealerRptService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dealerCode, [FromQuery] string? camID, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        return TurboBWave2ControllerSupport.ToActionResult(this, await svc.SearchAsync(dealerCode, camID, isHq: true));
    }

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? camID, [FromQuery] string? flagDataWH)
        => TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.SearchAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), camID, isHq: false));

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? dealerCode, [FromQuery] string? camID, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        var r = await svc.ExportCsvAsync(dealerCode, camID, isHq: true);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Ser_CampaignDealerRpt_HQ.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? dealerCode, [FromQuery] string? camID, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportCsvAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), camID, isHq: false);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Ser_CampaignDealerRpt_DL.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>12. Port 1:1 SerCountCustomerController.cs (3 actions) — Ser_Count_Customer.</summary>
[ApiController]
[Route("api/v1/ser-count-customer")]
[Produces("application/json")]
public class TurboBWave2SerCountCustomerApiController(ITurboBWave2SerCountCustomerService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? tradeMarkCode)
        => TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.SearchDLAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, tradeMarkCode));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? tradeMarkCode)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, tradeMarkCode);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Ser_Count_Customer_DL.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? tradeMarkCode)
        => TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.PrintDLAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, tradeMarkCode));
}

/// <summary>13. Port 1:1 SerCountCustomerOnlyHTCController.cs (3 actions) — Ser_Count_Customer_OnlyHTC.</summary>
[ApiController]
[Route("api/v1/ser-count-customer-only-htc")]
[Produces("application/json")]
public class TurboBWave2SerCountCustomerOnlyHTCApiController(ITurboBWave2SerCountCustomerOnlyHTCService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate,
        [FromQuery] string? vin, [FromQuery] string? plateNo, [FromQuery] string? model, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        return TurboBWave2ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(dealerCode, fromDate, toDate, vin, plateNo, model));
    }

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate,
        [FromQuery] string? vin, [FromQuery] string? plateNo, [FromQuery] string? model, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        var r = await svc.ExportSearchHQAsync(dealerCode, fromDate, toDate, vin, plateNo, model);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Ser_Count_Customer_OnlyHTC_HQ.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-hq")]
    public async Task<IActionResult> PrintHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate,
        [FromQuery] string? vin, [FromQuery] string? plateNo, [FromQuery] string? model, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave2ControllerSupport.IsDealerUser(this)) return TurboBWave2ControllerSupport.HqForbidden(this);
        return TurboBWave2ControllerSupport.ToActionResult(this, await svc.PrintHQAsync(dealerCode, fromDate, toDate, vin, plateNo, model));
    }
}

/// <summary>14. Port 1:1 SerCountCustomerToHTCController.cs (3 actions) — Ser_Count_Customer_ToHTC.</summary>
[ApiController]
[Route("api/v1/ser-count-customer-to-htc")]
[Produces("application/json")]
public class TurboBWave2SerCountCustomerToHTCApiController(ITurboBWave2SerCountCustomerToHTCService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? tradeMarkCode)
        => TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.SearchDLAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, tradeMarkCode));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? tradeMarkCode)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, tradeMarkCode);
        return r.Ok ? TurboBWave2ControllerSupport.CsvFile(this, r.Data!, "Ser_Count_Customer_ToHTC_DL.csv") : TurboBWave2ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? tradeMarkCode)
        => TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.PrintDLAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, tradeMarkCode));
}

/// <summary>15. Port 1:1 SerCustomerCareRptController.cs (1 action) — Ser_CustomerCareRpt.</summary>
[ApiController]
[Route("api/v1/ser-customer-care-rpt")]
[Produces("application/json")]
public class TurboBWave2SerCustomerCareRptApiController(ITurboBWave2SerCustomerCareRptService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave2ControllerSupport.ToActionResult(this,
            await svc.SearchDLAsync(TurboBWave2ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));
}
