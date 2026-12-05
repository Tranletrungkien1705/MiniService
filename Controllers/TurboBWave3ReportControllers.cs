using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

internal static class TurboBWave3ControllerSupport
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

/// <summary>1. Port 1:1 SerInventoryReportInOutBalanceController.cs (6 actions) — Ser_InventoryReport_InOutBalance.</summary>
[ApiController]
[Route("api/v1/ser-inventory-report-in-out-balance")]
[Produces("application/json")]
public class TurboBWave3SerInventoryReportInOutBalanceApiController(ITurboBWave3SerInventoryReportInOutBalanceService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave3ControllerSupport.IsDealerUser(this)) return TurboBWave3ControllerSupport.HqForbidden(this);
        return TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(dealerCode, fromDate, toDate));
    }

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave3ControllerSupport.IsDealerUser(this)) return TurboBWave3ControllerSupport.HqForbidden(this);
        var r = await svc.ExportSearchHQAsync(dealerCode, fromDate, toDate);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InventoryReport_InOutBalance_HQ.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InventoryReport_InOutBalance_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-hq")]
    public async Task<IActionResult> PrintHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave3ControllerSupport.IsDealerUser(this)) return TurboBWave3ControllerSupport.HqForbidden(this);
        return TurboBWave3ControllerSupport.ToActionResult(this, await svc.PrintHQAsync(dealerCode, fromDate, toDate));
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.PrintDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));
}

/// <summary>2. Port 1:1 SerInvReportBalanceRptController.cs (6 actions) — Ser_InvReportBalanceRpt.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-balance-rpt")]
[Produces("application/json")]
public class TurboBWave3SerInvReportBalanceRptApiController(ITurboBWave3SerInvReportBalanceRptService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dealerCode, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? typeReport, [FromQuery] string? partCode)
    {
        if (TurboBWave3ControllerSupport.IsDealerUser(this)) return TurboBWave3ControllerSupport.HqForbidden(this);
        return TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(dealerCode, toDate, typeReport, partCode));
    }

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? typeReport, [FromQuery] string? partCode)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), toDate, typeReport, partCode));

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ([FromQuery] string? dealerCode, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? typeReport, [FromQuery] string? partCode)
    {
        if (TurboBWave3ControllerSupport.IsDealerUser(this)) return TurboBWave3ControllerSupport.HqForbidden(this);
        var r = await svc.ExportSearchHQAsync(dealerCode, toDate, typeReport, partCode);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportBalanceRpt_HQ.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? typeReport, [FromQuery] string? partCode)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), toDate, typeReport, partCode);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportBalanceRpt_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-hq")]
    public async Task<IActionResult> PrintHQ([FromQuery] string? dealerCode, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? typeReport, [FromQuery] string? partCode)
    {
        if (TurboBWave3ControllerSupport.IsDealerUser(this)) return TurboBWave3ControllerSupport.HqForbidden(this);
        return TurboBWave3ControllerSupport.ToActionResult(this, await svc.PrintHQAsync(dealerCode, toDate, typeReport, partCode));
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL([FromQuery] string? dealerCode, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? typeReport, [FromQuery] string? partCode)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.PrintDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), toDate, typeReport, partCode));
}

/// <summary>3. Port 1:1 SerInvReportCardStockRptController.cs (3 actions) — Ser_InvReportCardStockRpt.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-card-stock-rpt")]
[Produces("application/json")]
public class TurboBWave3SerInvReportCardStockRptApiController(ITurboBWave3SerInvReportCardStockRptService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), partCode, fromDate, toDate));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), partCode, fromDate, toDate);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportCardStockRpt_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL([FromQuery] string? dealerCode, [FromQuery] string? partCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.PrintDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), partCode, fromDate, toDate));
}

/// <summary>4. Port 1:1 SerInvReportInsuranceDebitRptController.cs (3 actions) — Ser_InvReportInsuranceDebitRpt.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-insurance-debit-rpt")]
[Produces("application/json")]
public class TurboBWave3SerInvReportInsuranceDebitRptApiController(ITurboBWave3SerInvReportInsuranceDebitRptService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));

    [HttpGet("export-excel-dl")]
    public async Task<IActionResult> ExportExcelDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportExcelDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportInsuranceDebitRpt_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print")]
    public async Task<IActionResult> Print([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.PrintAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));
}

/// <summary>5. Port 1:1 SerInvReportPartController.cs (2 actions) — Ser_InvReportPart.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-part")]
[Produces("application/json")]
public class TurboBWave3SerInvReportPartApiController(ITurboBWave3SerInvReportPartService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL(
        [FromQuery] string? dealerCode,
        [FromQuery] double chukiDH = 26, [FromQuery] double thoigianDP = 13,
        [FromQuery] double tgveA = 5, [FromQuery] double tgveB = 7, [FromQuery] double tgveC = 10, [FromQuery] double tgveD = 14,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(
            TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), chukiDH, thoigianDP, tgveA, tgveB, tgveC, tgveD, ft_PageIndex, ft_PageSize));

    [HttpGet("export-dl")]
    public async Task<IActionResult> ExportDL(
        [FromQuery] string? dealerCode,
        [FromQuery] double chukiDH = 26, [FromQuery] double thoigianDP = 13,
        [FromQuery] double tgveA = 5, [FromQuery] double tgveB = 7, [FromQuery] double tgveC = 10, [FromQuery] double tgveD = 14)
    {
        var r = await svc.ExportDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), chukiDH, thoigianDP, tgveA, tgveB, tgveC, tgveD);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportPart_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>6. Port 1:1 SerInvReportPartMinQuantityController.cs (2 actions) — Ser_InvReportPartMinQuantity.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-part-min-quantity")]
[Produces("application/json")]
public class TurboBWave3SerInvReportPartMinQuantityApiController(ITurboBWave3SerInvReportPartMinQuantityService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), toDate));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), toDate);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportPartMinQuantity_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>7. Port 1:1 SerInvReportPartTopProfitController.cs (2 actions) — Ser_InvReportPartTopProfit.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-part-top-profit")]
[Produces("application/json")]
public class TurboBWave3SerInvReportPartTopProfitApiController(ITurboBWave3SerInvReportPartTopProfitService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? top)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, top));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? top)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, top);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportPartTopProfit_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>8. Port 1:1 SerInvReportPartTopRevenueController.cs (2 actions) — Ser_InvReportPartTopRevenue.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-part-top-revenue")]
[Produces("application/json")]
public class TurboBWave3SerInvReportPartTopRevenueApiController(ITurboBWave3SerInvReportPartTopRevenueService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? top)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, top));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? top)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, top);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportPartTopRevenue_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>9. Port 1:1 SerInvReportPartTopRotateController.cs (2 actions) — Ser_InvReportPartTopRotate.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-part-top-rotate")]
[Produces("application/json")]
public class TurboBWave3SerInvReportPartTopRotateApiController(ITurboBWave3SerInvReportPartTopRotateService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? top)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, top));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH, [FromQuery] string? top)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, top);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportPartTopRotate_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>10. Port 1:1 SerInvReportPartTopVariationPriceController.cs (2 actions) — Ser_InvReportPartTopVariationPrice.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-part-top-variation-price")]
[Produces("application/json")]
public class TurboBWave3SerInvReportPartTopVariationPriceApiController(ITurboBWave3SerInvReportPartTopVariationPriceService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? top, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, top));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? top, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, top);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportPartTopVariationPrice_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }
}

/// <summary>11. Port 1:1 SerInvReportRevenueRptController.cs (3 actions) — Ser_InvReportRevenueRpt.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-revenue-rpt")]
[Produces("application/json")]
public class TurboBWave3SerInvReportRevenueRptApiController(ITurboBWave3SerInvReportRevenueRptService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? userCode, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, userCode));

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? userCode, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, userCode);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportRevenueRpt_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? userCode, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.PrintDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate, userCode));
}

/// <summary>12. Port 1:1 SerInvReportTotalStockInDetailRptController.cs (6 actions) — Ser_InvReportTotalStockInDetailRpt.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-total-stock-in-detail-rpt")]
[Produces("application/json")]
public class TurboBWave3SerInvReportTotalStockInDetailRptApiController(ITurboBWave3SerInvReportTotalStockInDetailRptService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave3ControllerSupport.IsDealerUser(this)) return TurboBWave3ControllerSupport.HqForbidden(this);
        return TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(dealerCode, fromDate, toDate));
    }

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave3ControllerSupport.IsDealerUser(this)) return TurboBWave3ControllerSupport.HqForbidden(this);
        var r = await svc.ExportSearchHQAsync(dealerCode, fromDate, toDate);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportTotalStockInDetailRpt_HQ.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportTotalStockInDetailRpt_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-hq")]
    public async Task<IActionResult> PrintHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave3ControllerSupport.IsDealerUser(this)) return TurboBWave3ControllerSupport.HqForbidden(this);
        return TurboBWave3ControllerSupport.ToActionResult(this, await svc.PrintHQAsync(dealerCode, fromDate, toDate));
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.PrintDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));
}

/// <summary>13. Port 1:1 SerInvReportTotalStockInRptController.cs (3 actions) — Ser_InvReportTotalStockInRpt.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-total-stock-in-rpt")]
[Produces("application/json")]
public class TurboBWave3SerInvReportTotalStockInRptApiController(ITurboBWave3SerInvReportTotalStockInRptService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));

    [HttpGet("export-excel-dl")]
    public async Task<IActionResult> ExportExcelDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportExcelDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportTotalStockInRpt_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print")]
    public async Task<IActionResult> Print([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.PrintAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));
}

/// <summary>14. Port 1:1 SerInvReportTotalStockOutDetailRptController.cs (6 actions) — Ser_InvReportTotalStockOutDetailRpt.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-total-stock-out-detail-rpt")]
[Produces("application/json")]
public class TurboBWave3SerInvReportTotalStockOutDetailRptApiController(ITurboBWave3SerInvReportTotalStockOutDetailRptService svc) : ControllerBase
{
    [HttpGet("search-hq")]
    public async Task<IActionResult> SearchHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave3ControllerSupport.IsDealerUser(this)) return TurboBWave3ControllerSupport.HqForbidden(this);
        return TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchHQAsync(dealerCode, fromDate, toDate));
    }

    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));

    [HttpGet("export-search-hq")]
    public async Task<IActionResult> ExportSearchHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave3ControllerSupport.IsDealerUser(this)) return TurboBWave3ControllerSupport.HqForbidden(this);
        var r = await svc.ExportSearchHQAsync(dealerCode, fromDate, toDate);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportTotalStockOutDetailRpt_HQ.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("export-search-dl")]
    public async Task<IActionResult> ExportSearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportSearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportTotalStockOutDetailRpt_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print-hq")]
    public async Task<IActionResult> PrintHQ([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        if (TurboBWave3ControllerSupport.IsDealerUser(this)) return TurboBWave3ControllerSupport.HqForbidden(this);
        return TurboBWave3ControllerSupport.ToActionResult(this, await svc.PrintHQAsync(dealerCode, fromDate, toDate));
    }

    [HttpGet("print-dl")]
    public async Task<IActionResult> PrintDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.PrintDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));
}

/// <summary>15. Port 1:1 SerInvReportTotalStockOutRptController.cs (3 actions) — Ser_InvReportTotalStockOutRpt.</summary>
[ApiController]
[Route("api/v1/ser-inv-report-total-stock-out-rpt")]
[Produces("application/json")]
public class TurboBWave3SerInvReportTotalStockOutRptApiController(ITurboBWave3SerInvReportTotalStockOutRptService svc) : ControllerBase
{
    [HttpGet("search-dl")]
    public async Task<IActionResult> SearchDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.SearchDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));

    [HttpGet("export-excel-dl")]
    public async Task<IActionResult> ExportExcelDL([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
    {
        var r = await svc.ExportExcelDLAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate);
        return r.Ok ? TurboBWave3ControllerSupport.CsvFile(this, r.Data!, "Ser_InvReportTotalStockOutRpt_DL.csv") : TurboBWave3ControllerSupport.ToActionResult(this, r);
    }

    [HttpGet("print")]
    public async Task<IActionResult> Print([FromQuery] string? dealerCode, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? flagDataWH)
        => TurboBWave3ControllerSupport.ToActionResult(this, await svc.PrintAsync(TurboBWave3ControllerSupport.ResolveDealerScope(this, dealerCode), fromDate, toDate));
}
