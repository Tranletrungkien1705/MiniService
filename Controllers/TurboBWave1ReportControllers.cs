using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

internal static class TurboBWave1ControllerSupport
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

/// <summary>1. Port 1:1 DashboardController.cs (1 action) — Dashboard &amp; Dashboard_Month.</summary>
[ApiController]
[Route("api/v1/dashboard")]
[Produces("application/json")]
public class TurboBWave1DashboardApiController(ITurboBWave1DashboardService svc) : ControllerBase
{
    [HttpGet("get-dl")]
    public async Task<IActionResult> GetDL([FromQuery] string? dealerCode)
        => TurboBWave1ControllerSupport.ToActionResult(this,
            await svc.GetDLAsync(TurboBWave1ControllerSupport.ResolveDealerScope(this, dealerCode)));
}

/// <summary>2. Port 1:1 ReportKPIController.cs (4 actions) — Report_KPI.</summary>
[ApiController]
[Route("api/v1/report-kpi")]
[Produces("application/json")]
public class TurboBWave1ReportKPIApiController(ITurboBWave1ReportKPIService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dateReport, [FromQuery] string? dealerCode, [FromQuery] string? flagDataWH)
        => TurboBWave1ControllerSupport.ToActionResult(this,
            await svc.SearchAsync(dateReport, TurboBWave1ControllerSupport.ResolveDealerScope(this, dealerCode), isHq: false));

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dateReport, [FromQuery] string? dealerCode, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        return TurboBWave1ControllerSupport.ToActionResult(this, await svc.SearchAsync(dateReport, dealerCode, isHq: true));
    }

    [HttpGet("export-year-hq")]
    public async Task<IActionResult> ExportYearHQ([FromQuery] string? dateReport, [FromQuery] string? dealerCode)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        var r = await svc.ExportYearCsvAsync(dateReport, dealerCode, isHq: true);
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "Report_KPI_Year_HQ.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-year-dl")]
    public async Task<IActionResult> ExportYearDL([FromQuery] string? dateReport, [FromQuery] string? dealerCode)
    {
        var r = await svc.ExportYearCsvAsync(dateReport, TurboBWave1ControllerSupport.ResolveDealerScope(this, dealerCode), isHq: false);
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "Report_KPI_Year_DL.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>3. Port 1:1 ReportROByDateController.cs (3 actions) — ReportROByDate.</summary>
[ApiController]
[Route("api/v1/report-ro-by-date")]
[Produces("application/json")]
public class TurboBWave1ReportROByDateApiController(ITurboBWave1ReportROByDateService svc) : ControllerBase
{
    private ReportROByDateFilter BuildFilter(
        string? dealerCode, string? fromDate, string? toDate,
        string? isChoSua, string? isDangSua, string? isSuaXong, string? isEnd,
        string? isThanhToanXong, string? isDaGiaoXe, string? isKhongDung, string? isROReject, string? flagDataWH)
        => new(TurboBWave1ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate,
            isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isKhongDung, isROReject, flagDataWH);

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate,
        [FromQuery] string? isChoSua, [FromQuery] string? isDangSua, [FromQuery] string? isSuaXong, [FromQuery] string? isEnd,
        [FromQuery] string? isThanhToanXong, [FromQuery] string? isDaGiaoXe, [FromQuery] string? isKhongDung, [FromQuery] string? isROReject,
        [FromQuery] string? flagDataWH)
        => TurboBWave1ControllerSupport.ToActionResult(this,
            await svc.SearchDLAsync(BuildFilter(dealerCode, fromDate, toDate, isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isKhongDung, isROReject, flagDataWH)));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate,
        [FromQuery] string? isChoSua, [FromQuery] string? isDangSua, [FromQuery] string? isSuaXong, [FromQuery] string? isEnd,
        [FromQuery] string? isThanhToanXong, [FromQuery] string? isDaGiaoXe, [FromQuery] string? isKhongDung, [FromQuery] string? isROReject,
        [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportDLAsync(BuildFilter(dealerCode, fromDate, toDate, isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isKhongDung, isROReject, flagDataWH));
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "ReportROByDate_DL.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL(
        [FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate,
        [FromQuery] string? isChoSua, [FromQuery] string? isDangSua, [FromQuery] string? isSuaXong, [FromQuery] string? isEnd,
        [FromQuery] string? isThanhToanXong, [FromQuery] string? isDaGiaoXe, [FromQuery] string? isKhongDung, [FromQuery] string? isROReject,
        [FromQuery] string? flagDataWH)
        => TurboBWave1ControllerSupport.ToActionResult(this,
            await svc.PrintDLAsync(BuildFilter(dealerCode, fromDate, toDate, isChoSua, isDangSua, isSuaXong, isEnd, isThanhToanXong, isDaGiaoXe, isKhongDung, isROReject, flagDataWH)));
}

/// <summary>4. Port 1:1 RptAbilitySupplyPartsController.cs (4 actions) — Rpt_AbilitySupplyParts.</summary>
[ApiController]
[Route("api/v1/rpt-ability-supply-parts")]
[Produces("application/json")]
public class TurboBWave1RptAbilitySupplyPartsApiController(ITurboBWave1RptAbilitySupplyPartsService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode, [FromQuery] string? periodMonth, [FromQuery] string? partCode,
        [FromQuery] string? vieName, [FromQuery] string? respondType, [FromQuery] string? flagDataWH)
        => TurboBWave1ControllerSupport.ToActionResult(this,
            await svc.SearchAsync(TurboBWave1ControllerSupport.ResolveDealerScope(this, dealerCode), periodMonth, partCode, vieName, respondType, isHq: false));

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? periodMonth, [FromQuery] string? partCode,
        [FromQuery] string? vieName, [FromQuery] string? respondType, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        return TurboBWave1ControllerSupport.ToActionResult(this,
            await svc.SearchAsync(dealerCode, periodMonth, partCode, vieName, respondType, isHq: true));
    }

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL(
        [FromQuery] string? dealerCode, [FromQuery] string? periodMonth, [FromQuery] string? partCode,
        [FromQuery] string? vieName, [FromQuery] string? respondType, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportCsvAsync(TurboBWave1ControllerSupport.ResolveDealerScope(this, dealerCode), periodMonth, partCode, vieName, respondType, isHq: false);
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "Rpt_AbilitySupplyParts_DL.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? periodMonth, [FromQuery] string? partCode,
        [FromQuery] string? vieName, [FromQuery] string? respondType, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        var r = await svc.ExportCsvAsync(dealerCode, periodMonth, partCode, vieName, respondType, isHq: true);
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "Rpt_AbilitySupplyParts_HQ.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>5. Port 1:1 RptCorrectRepairRateController.cs (4 actions) — Rpt_Correct_Repair_Rate.</summary>
[ApiController]
[Route("api/v1/rpt-correct-repair-rate")]
[Produces("application/json")]
public class TurboBWave1RptCorrectRepairRateApiController(ITurboBWave1RptCorrectRepairRateService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave1ControllerSupport.ToActionResult(this,
            await svc.SearchAsync(TurboBWave1ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, isHq: false));

    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        return TurboBWave1ControllerSupport.ToActionResult(this, await svc.SearchAsync(dealerCode, fromDate, toDate, isHq: true));
    }

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportCsvAsync(TurboBWave1ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, isHq: false);
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "Rpt_Correct_Repair_Rate_DL.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        var r = await svc.ExportCsvAsync(dealerCode, fromDate, toDate, isHq: true);
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "Rpt_Correct_Repair_Rate_HQ.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>6. Port 1:1 RptDMSSerChartThongKeBaoHanhByAreaController.cs (2 actions).</summary>
[ApiController]
[Route("api/v1/rpt-chart-bao-hanh-area")]
[Produces("application/json")]
public class TurboBWave1RptChartBaoHanhByAreaApiController(ITurboBWave1RptChartBaoHanhByAreaService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        return TurboBWave1ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(fromDate, toDate));
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        var r = await svc.ExportHQAsync(fromDate, toDate);
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "Rpt_ThongKeBaoHanh_ByArea_HQ.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>7. Port 1:1 RptDMSSerChartThongKeBaoHanhByDealerController.cs (2 actions).</summary>
[ApiController]
[Route("api/v1/rpt-chart-bao-hanh-dealer")]
[Produces("application/json")]
public class TurboBWave1RptChartBaoHanhByDealerApiController(ITurboBWave1RptChartBaoHanhByDealerService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        return TurboBWave1ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(fromDate, toDate));
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        var r = await svc.ExportHQAsync(fromDate, toDate);
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "Rpt_ThongKeBaoHanh_ByDealer_HQ.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>8. Port 1:1 RptDMSSerChartThongKeBaoHanhByModelBController.cs (2 actions).</summary>
[ApiController]
[Route("api/v1/rpt-chart-bao-hanh-model")]
[Produces("application/json")]
public class TurboBWave1RptChartBaoHanhByModelBApiController(ITurboBWave1RptChartBaoHanhByModelBService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        return TurboBWave1ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(fromDate, toDate));
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        var r = await svc.ExportHQAsync(fromDate, toDate);
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "Rpt_ThongKeBaoHanh_ByModel_HQ.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>9. Port 1:1 RptDMSSerChartThongKeBaoHanhByMonthController.cs (2 actions).</summary>
[ApiController]
[Route("api/v1/rpt-chart-bao-hanh-month")]
[Produces("application/json")]
public class TurboBWave1RptChartBaoHanhByMonthApiController(ITurboBWave1RptChartBaoHanhByMonthService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        return TurboBWave1ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(fromDate, toDate));
    }

    [HttpGet("export-hq")]
    public async Task<IActionResult> ExportHQ([FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        var r = await svc.ExportHQAsync(fromDate, toDate);
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "Rpt_ThongKeBaoHanh_ByMonth_HQ.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>10. Port 1:1 RptDMSSerChiTieuDaiLyController.cs (3 actions).</summary>
[ApiController]
[Route("api/v1/rpt-chi-tieu-dai-ly")]
[Produces("application/json")]
public class TurboBWave1RptChiTieuDaiLyApiController(ITurboBWave1RptChiTieuDaiLyService svc) : ControllerBase
{
    [HttpGet("search-by-month-hq")]
    public async Task<IActionResult> SearchByMonthHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? reportType, [FromQuery] string? targetTypeCode,
        [FromQuery] string? fromMonth, [FromQuery] string? toMonth)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        return TurboBWave1ControllerSupport.ToActionResult(this,
            await svc.SearchByMonthHQAsync(dealerCode, reportType, targetTypeCode, fromMonth, toMonth));
    }

    [HttpGet("search-by-quarter-hq")]
    public async Task<IActionResult> SearchByQuarterHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? reportType, [FromQuery] string? targetTypeCode,
        [FromQuery] string? fromMonth, [FromQuery] string? toMonth)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        return TurboBWave1ControllerSupport.ToActionResult(this,
            await svc.SearchByQuarterHQAsync(dealerCode, reportType, targetTypeCode, fromMonth, toMonth));
    }

    [HttpGet("search-by-year-hq")]
    public async Task<IActionResult> SearchByYearHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? reportType,
        [FromQuery] string? fromMonth, [FromQuery] string? toMonth)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        return TurboBWave1ControllerSupport.ToActionResult(this,
            await svc.SearchByYearHQAsync(dealerCode, reportType, fromMonth, toMonth));
    }
}

/// <summary>11. Port 1:1 RptDMSSerDealerNetPricePartController.cs (1 action).</summary>
[ApiController]
[Route("api/v1/rpt-dealer-net-price-part")]
[Produces("application/json")]
public class TurboBWave1RptDealerNetPricePartApiController(ITurboBWave1RptDealerNetPricePartService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        return TurboBWave1ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(fromDate, toDate));
    }
}

/// <summary>12. Port 1:1 RptDMSSerPartsOrderDetailController.cs (2 actions).</summary>
[ApiController]
[Route("api/v1/rpt-parts-order-detail")]
[Produces("application/json")]
public class TurboBWave1RptPartsOrderDetailApiController(ITurboBWave1RptPartsOrderDetailService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? fromDate, [FromQuery] string? toDate)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        return TurboBWave1ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(fromDate, toDate));
    }

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ([FromQuery] string? fromDate, [FromQuery] string? toDate)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        var r = await svc.ExportSearchHQAsync(fromDate, toDate);
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "Rpt_DMSSer_PartsOrderDetail_Part_HQ.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>13. Port 1:1 RptDMSSerRptDMSClaimController.cs (2 actions).</summary>
[ApiController]
[Route("api/v1/rpt-dms-claim")]
[Produces("application/json")]
public class TurboBWave1RptDMSClaimApiController(ITurboBWave1RptDMSClaimService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? tDate_From, [FromQuery] string? tDate_To, [FromQuery] string? dealerCode, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        return TurboBWave1ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(tDate_From, tDate_To, dealerCode));
    }

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ(
        [FromQuery] string? tDate_From, [FromQuery] string? tDate_To, [FromQuery] string? dealerCode, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        var r = await svc.ExportSearchHQAsync(tDate_From, tDate_To, dealerCode);
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "Rpt_DMSSer_Rpt_DMSClaim_HQ.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>14. Port 1:1 RptDMSSerThongKeBaoHanhTheoModelController.cs (3 actions).</summary>
[ApiController]
[Route("api/v1/rpt-thong-ke-bao-hanh-theo-model")]
[Produces("application/json")]
public class TurboBWave1RptThongKeBaoHanhTheoModelApiController(ITurboBWave1RptThongKeBaoHanhTheoModelService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? modelCode,
        [FromQuery] string? deliveryDateFrom, [FromQuery] string? deliveryDateTo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        return TurboBWave1ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(dealerCode, modelCode, deliveryDateFrom, deliveryDateTo));
    }

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? modelCode,
        [FromQuery] string? deliveryDateFrom, [FromQuery] string? deliveryDateTo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        var r = await svc.ExportSearchHQAsync(dealerCode, modelCode, deliveryDateFrom, deliveryDateTo);
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "Rpt_DMSSer_ThongKeBaoHanhTheoModel_HQ.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-detail-search-hq")]
    public async Task<IActionResult> ExportDetailSearchHQ(
        [FromQuery] string? dealerCode, [FromQuery] string? modelCode,
        [FromQuery] string? deliveryDateFrom, [FromQuery] string? deliveryDateTo, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave1ControllerSupport.IsDealerUser(this)) return TurboBWave1ControllerSupport.HqForbidden(this);
        var r = await svc.ExportDetailSearchHQAsync(dealerCode, modelCode, deliveryDateFrom, deliveryDateTo);
        return r.Ok ? TurboBWave1ControllerSupport.CsvFile(this, r.Data!, "Rpt_DMSSer_ThongKeBaoHanhTheoModel_Detail_HQ.csv") : TurboBWave1ControllerSupport.ToActionResult(this, r);
    }
}
