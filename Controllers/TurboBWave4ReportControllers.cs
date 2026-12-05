using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

internal static class TurboBWave4ControllerSupport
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

/// <summary>1. Port 1:1 SerReportCustomerNotBackController.cs (4 actions) — Ser_ReportCustomerNotBack.</summary>
[ApiController]
[Route("api/v1/ser-report-customer-not-back")]
[Produces("application/json")]
public class TurboBWave4SerReportCustomerNotBackApiController(ITurboBWave4SerReportCustomerNotBackService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? dateCount, [FromQuery] string? flagDataWH)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), dateCount));

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dealerCode, [FromQuery] string? dateCount, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        return TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(dealerCode, dateCount));
    }

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? dealerCode, [FromQuery] string? dateCount, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), dateCount);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "Ser_ReportCustomerNotBack_DL.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? dealerCode, [FromQuery] string? dateCount, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        var r = await svc.ExportHQAsync(dealerCode, dateCount);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "Ser_ReportCustomerNotBack_HQ.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>2. Port 1:1 SerReportHistoryCostController.cs (3 actions) — Ser_ReportHistoryCost.</summary>
[ApiController]
[Route("api/v1/ser-report-history-cost")]
[Produces("application/json")]
public class TurboBWave4SerReportHistoryCostApiController(ITurboBWave4SerReportHistoryCostService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? partCode)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, partCode));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? partCode)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, partCode);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "Ser_ReportHistoryCost_DL.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? partCode)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.PrintDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, partCode));
}

/// <summary>3. Port 1:1 SerReportReceivableDebitRptController.cs (3 actions) — Ser_ReportReceivableDebitRpt.</summary>
[ApiController]
[Route("api/v1/ser-report-receivable-debit-rpt")]
[Produces("application/json")]
public class TurboBWave4SerReportReceivableDebitRptApiController(ITurboBWave4SerReportReceivableDebitRptService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), toDate));

    [HttpGet("export-excel-dl")]
    public async Task<IActionResult> ExportExcelDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportExcelDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), toDate);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "Ser_ReportReceivableDebitRpt_DL.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print")]
    public async Task<IActionResult> Print([FromQuery] string? dealerCode, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.PrintAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), toDate));
}

/// <summary>4. Port 1:1 SerReportRoVarianceCostController.cs (4 actions) — Ser_ReportRoVarianceCost.</summary>
[ApiController]
[Route("api/v1/ser-report-ro-variance-cost")]
[Produces("application/json")]
public class TurboBWave4SerReportRoVarianceCostApiController(ITurboBWave4SerReportRoVarianceCostService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? plateNo, [FromQuery] string? roNo, [FromQuery] string? flagStockOut)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, plateNo, roNo, flagStockOut));

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? plateNo, [FromQuery] string? roNo, [FromQuery] string? flagStockOut)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        return TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(dealerCode, fromDate, toDate, plateNo, roNo, flagStockOut));
    }

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? plateNo, [FromQuery] string? roNo, [FromQuery] string? flagStockOut)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, plateNo, roNo, flagStockOut);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "Ser_ReportRoVarianceCost_DL.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? plateNo, [FromQuery] string? roNo, [FromQuery] string? flagStockOut)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        var r = await svc.ExportSearchHQAsync(dealerCode, fromDate, toDate, plateNo, roNo, flagStockOut);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "Ser_ReportRoVarianceCost_HQ.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>5. Port 1:1 SerROReportResultRevenueController.cs (3 actions) — Ser_RO_ReportResult_Revenue.</summary>
[ApiController]
[Route("api/v1/ser-ro-report-result-revenue")]
[Produces("application/json")]
public class TurboBWave4SerROReportResultRevenueApiController(ITurboBWave4SerROReportResultRevenueService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDatePaid, [FromQuery] string? toDatePaid, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDatePaid, toDatePaid, fromDate, toDate));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDatePaid, [FromQuery] string? toDatePaid, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDatePaid, toDatePaid, fromDate, toDate);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "Ser_RO_ReportResult_Revenue_DL.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL([FromQuery] string? dealerCode, [FromQuery] string? fromDatePaid, [FromQuery] string? toDatePaid, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.PrintDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDatePaid, toDatePaid, fromDate, toDate));
}

/// <summary>6. Port 1:1 SerROStatisticServiceByGroupController.cs (3 actions) — Ser_RO_Statistic_Service_ByGroup.</summary>
[ApiController]
[Route("api/v1/ser-ro-statistic-service-by-group")]
[Produces("application/json")]
public class TurboBWave4SerROStatisticServiceByGroupApiController(ITurboBWave4SerROStatisticServiceByGroupService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate,
        [FromQuery] string? isChoSua, [FromQuery] string? isDangSua, [FromQuery] string? isSuaXong, [FromQuery] string? isEnd,
        [FromQuery] string? isThanhToanXong, [FromQuery] string? isDaGiaoXe, [FromQuery] string? isKhongDung, [FromQuery] string? isROReject,
        [FromQuery] string? flagDataWH)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(
            TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate,
            isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isKhongDung, isROReject));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate,
        [FromQuery] string? isChoSua, [FromQuery] string? isDangSua, [FromQuery] string? isSuaXong, [FromQuery] string? isEnd,
        [FromQuery] string? isThanhToanXong, [FromQuery] string? isDaGiaoXe, [FromQuery] string? isKhongDung, [FromQuery] string? isROReject,
        [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportSearchDLAsync(
            TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate,
            isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isKhongDung, isROReject);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "Ser_RO_Statistic_Service_ByGroup_DL.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL(
        [FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate,
        [FromQuery] string? isChoSua, [FromQuery] string? isDangSua, [FromQuery] string? isSuaXong, [FromQuery] string? isEnd,
        [FromQuery] string? isThanhToanXong, [FromQuery] string? isDaGiaoXe, [FromQuery] string? isKhongDung, [FromQuery] string? isROReject,
        [FromQuery] string? flagDataWH)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.PrintDLAsync(
            TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate,
            isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isKhongDung, isROReject));
}

/// <summary>7. Port 1:1 SerROStatisticServiceController.cs (3 actions) — Ser_RO_Statistic_Service.</summary>
[ApiController]
[Route("api/v1/ser-ro-statistic-service")]
[Produces("application/json")]
public class TurboBWave4SerROStatisticServiceApiController(ITurboBWave4SerROStatisticServiceService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate,
        [FromQuery] string? isChoSua, [FromQuery] string? isDangSua, [FromQuery] string? isSuaXong, [FromQuery] string? isEnd,
        [FromQuery] string? isThanhToanXong, [FromQuery] string? isDaGiaoXe, [FromQuery] string? isROReject, [FromQuery] string? isKhongDung,
        [FromQuery] string? flagDataWH)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(
            TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate,
            isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isROReject, isKhongDung));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate,
        [FromQuery] string? isChoSua, [FromQuery] string? isDangSua, [FromQuery] string? isSuaXong, [FromQuery] string? isEnd,
        [FromQuery] string? isThanhToanXong, [FromQuery] string? isDaGiaoXe, [FromQuery] string? isROReject, [FromQuery] string? isKhongDung,
        [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportSearchDLAsync(
            TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate,
            isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isROReject, isKhongDung);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "Ser_RO_Statistic_Service_DL.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL(
        [FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate,
        [FromQuery] string? isChoSua, [FromQuery] string? isDangSua, [FromQuery] string? isSuaXong, [FromQuery] string? isEnd,
        [FromQuery] string? isThanhToanXong, [FromQuery] string? isDaGiaoXe, [FromQuery] string? isROReject, [FromQuery] string? isKhongDung,
        [FromQuery] string? flagDataWH)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.PrintDLAsync(
            TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate,
            isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isROReject, isKhongDung));
}

/// <summary>8. Port 1:1 SerROWarrantyReportHTCRLUController.cs (2 actions) — Ser_ROWarrantyReport.</summary>
[ApiController]
[Route("api/v1/ser-ro-warranty-report-htc-rlu")]
[Produces("application/json")]
public class TurboBWave4SerROWarrantyReportHTCRLUApiController(ITurboBWave4SerROWarrantyReportHTCRLUService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dealerCode, [FromQuery] string? frameNo, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        return TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(dealerCode, frameNo, fromDate, toDate));
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? dealerCode, [FromQuery] string? frameNo, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        var r = await svc.ExportHQAsync(dealerCode, frameNo, fromDate, toDate);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "Ser_ROWarrantyReportHTCRLU_HQ.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>9. Port 1:1 SerROWarrantyReportHTCRLUUController.cs (2 actions) — Ser_ROWarrantyReport.</summary>
[ApiController]
[Route("api/v1/ser-ro-warranty-report-htc-rluu")]
[Produces("application/json")]
public class TurboBWave4SerROWarrantyReportHTCRLUUApiController(ITurboBWave4SerROWarrantyReportHTCRLUUService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dealerCode, [FromQuery] int? rowId, [FromQuery] int? roId, [FromQuery] string? flagDataWH, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? status, [FromQuery] string? frameNo, [FromQuery] string? plateNo, [FromQuery] string? isGetDetail)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        return TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(dealerCode, rowId, roId, fromDate, toDate, status, frameNo, plateNo, isGetDetail));
    }

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ([FromQuery] string? dealerCode, [FromQuery] int? rowId, [FromQuery] int? roId, [FromQuery] string? flagDataWH, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? status, [FromQuery] string? frameNo, [FromQuery] string? plateNo, [FromQuery] string? isGetDetail)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        var r = await svc.ExportSearchHQAsync(dealerCode, rowId, roId, fromDate, toDate, status, frameNo, plateNo, isGetDetail);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "Ser_ROWarrantyReportHTCRLUU_HQ.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>10. Port 1:1 SerROWarrantyReportHTMVController.cs (2 actions) — Ser_ROWarrantyReport.</summary>
[ApiController]
[Route("api/v1/ser-ro-warranty-report-htmv")]
[Produces("application/json")]
public class TurboBWave4SerROWarrantyReportHTMVApiController(ITurboBWave4SerROWarrantyReportHTMVService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dealerCode, [FromQuery] string? frameNo, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        return TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(dealerCode, frameNo, fromDate, toDate));
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? dealerCode, [FromQuery] string? frameNo, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        var r = await svc.ExportHQAsync(dealerCode, frameNo, fromDate, toDate);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "Ser_ROWarrantyReportHTMV_HQ.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>11. Port 1:1 ServiceStatusController.cs (2 actions) — ServiceStatus.</summary>
[ApiController]
[Route("api/v1/service-status")]
[Produces("application/json")]
public class TurboBWave4ServiceStatusApiController(ITurboBWave4ServiceStatusService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode,
        [FromQuery] string? flagChoSua, [FromQuery] string? flagDangSua, [FromQuery] string? flagRepaired, [FromQuery] string? flagCheckEnd,
        [FromQuery] string? flagPaid, [FromQuery] string? flagFinished, [FromQuery] string? flagReject, [FromQuery] string? flagKhongDung,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchAsync(
            TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode),
            flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung,
            ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL(
        [FromQuery] string? dealerCode,
        [FromQuery] string? flagChoSua, [FromQuery] string? flagDangSua, [FromQuery] string? flagRepaired, [FromQuery] string? flagCheckEnd,
        [FromQuery] string? flagPaid, [FromQuery] string? flagFinished, [FromQuery] string? flagReject, [FromQuery] string? flagKhongDung,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchAsync(
            TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode),
            flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagPaid, flagFinished, flagReject, flagKhongDung,
            ft_PageIndex, ft_PageSize));
}

/// <summary>12. Port 1:1 SerWarrantyAcceptRptController.cs (8 actions) — SerWarrantyAcceptRpt.</summary>
[ApiController]
[Route("api/v1/ser-warranty-accept-rpt")]
[Produces("application/json")]
public class TurboBWave4SerWarrantyAcceptRptApiController(ITurboBWave4SerWarrantyAcceptRptService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        return TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(dealerCode, fromDate, toDate));
    }

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "SerWarrantyAcceptRpt_DL.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        var r = await svc.ExportHQAsync(dealerCode, fromDate, toDate);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "SerWarrantyAcceptRpt_HQ.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-all-detail-dl")]
    public async Task<IActionResult> ExportAllDetailDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportAllDetailDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "SerWarrantyAcceptRpt_Detail_DL.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-all-detail-hq")]
    public async Task<IActionResult> ExportAllDetailHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        var r = await svc.ExportAllDetailHQAsync(dealerCode, fromDate, toDate);
        return r.Ok ? TurboBWave4ControllerSupport.CsvFile(this, r.Data!, "SerWarrantyAcceptRpt_Detail_HQ.csv") : TurboBWave4ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-hq")]
    public async Task<IActionResult> PrintHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        return TurboBWave4ControllerSupport.ToActionResult(this, await svc.PrintHQAsync(dealerCode, fromDate, toDate));
    }

    [HttpGet("print-dtl-hq")]
    public async Task<IActionResult> PrintDtlHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave4ControllerSupport.IsDealerUser(this)) return TurboBWave4ControllerSupport.HqForbidden(this);
        return TurboBWave4ControllerSupport.ToActionResult(this, await svc.PrintDtlHQAsync(dealerCode, fromDate, toDate));
    }
}

/// <summary>13. Port 1:1 StatusServiceAdminController.cs (1 action) — StatusServiceAdmin.</summary>
[ApiController]
[Route("api/v1/status-service-admin")]
[Produces("application/json")]
public class TurboBWave4StatusServiceAdminApiController(ITurboBWave4StatusServiceAdminService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), ft_PageIndex, ft_PageSize));
}

/// <summary>14. Port 1:1 TotalStockRepairOrderController.cs (4 actions) — Total_Stock_Repair_Order.</summary>
[ApiController]
[Route("api/v1/total-stock-repair-order")]
[Produces("application/json")]
public class TurboBWave4TotalStockRepairOrderApiController(ITurboBWave4TotalStockRepairOrderService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? checkInDateFrom, [FromQuery] string? checkInDateTo,
        [FromQuery] string? flagChoSua, [FromQuery] string? flagDangSua, [FromQuery] string? flagRepaired,
        [FromQuery] string? flagCheckEnd, [FromQuery] string? flagFinished, [FromQuery] string? flagReject,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchAsync(
            TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), checkInDateFrom, checkInDateTo,
            flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagFinished, flagReject, ft_PageIndex, ft_PageSize));

    [HttpGet("search-wh-dl")]
    public async Task<IActionResult> SearchWHDL(
        [FromQuery] string? dealerCode, [FromQuery] string? checkInDateFrom, [FromQuery] string? checkInDateTo,
        [FromQuery] string? flagChoSua, [FromQuery] string? flagDangSua, [FromQuery] string? flagRepaired,
        [FromQuery] string? flagCheckEnd, [FromQuery] string? flagFinished, [FromQuery] string? flagReject,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.SearchAsync(
            TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), checkInDateFrom, checkInDateTo,
            flagChoSua, flagDangSua, flagRepaired, flagCheckEnd, flagFinished, flagReject, ft_PageIndex, ft_PageSize));

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL([FromQuery] string? dealerCode, [FromQuery] string? roId)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.PrintAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), roId, "PrintDL"));

    [HttpGet("print-wh-dl")]
    public async Task<IActionResult> PrintWHDL([FromQuery] string? dealerCode, [FromQuery] string? roId)
        => TurboBWave4ControllerSupport.ToActionResult(this, await svc.PrintAsync(TurboBWave4ControllerSupport.ResolveDealerScope(this, dealerCode), roId, "PrintWHDL"));
}
