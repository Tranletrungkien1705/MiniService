using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// API v1 (JSON) cho SPA client-side + tích hợp. Mọi màn UI đọc/ghi qua đây → dễ soi API (Swagger).
/// Tenant xác định qua header X-Api-Key (middleware).
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1Controller(IRoService svc, ICache cache, ITenantContext tenant, ILogger<ApiV1Controller> log, IIntegrationService integ) : ControllerBase
{
    private string DashCacheKey => $"svc:dash:{tenant.OrgId}{(tenant.DealerCode is { } d ? ":" + d : "")}";

    // ---- Dashboard ----
    /// <summary>Số liệu tổng quan (headcount RO, doanh thu tháng...). Có cache Redis 15s theo từng tenant.</summary>
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var key = DashCacheKey;
        var cached = await cache.GetAsync<SvcDash>(key);
        if (cached == null)
        {
            cached = await svc.DashboardAsync();
            await cache.SetAsync(key, cached, TimeSpan.FromSeconds(15));
            Response.Headers["X-Cache"] = cache.Enabled ? "MISS" : "OFF";
        }
        else Response.Headers["X-Cache"] = "HIT";
        // ValueTuple không serialize field → project sang object có tên.
        return Ok(new
        {
            cached.OpenRO, cached.InGarage, cached.DoneToday, cached.RevenueMonth, cached.Cars,
            byStatus = cached.ByStatus.Select(s => new { status = (int)s.Status, statusCode = SerRoStageCode.ToCode(s.Status), statusText = Ui.Status(s.Status).text, count = s.Count })
        });
    }

    // ---- Khách hàng ----
    [HttpGet("customers")]
    public async Task<IActionResult> Customers([FromQuery] string? q)
        => Ok((await svc.CustomersAsync(q)).Select(c => new
        {
            c.Id, c.Code, c.Name, c.Phone, c.Mobile, c.Tel, c.Email, c.Address, c.TaxCode, c.DealerCode,
            c.Sex, c.IDCardNo, c.ProvinceCode, c.DistrictCode, c.IsContact, c.ContName, c.ContMobile,
            c.CusPersonType, c.IsActive, c.DOB
        }));

    [HttpPost("customers")]
    public async Task<IActionResult> CreateCustomer([FromBody] Customer c)
    {
        if (string.IsNullOrWhiteSpace(c.Name)) return BadRequest(new { error = "Cần tên khách hàng." });
        (c.Id, c.Cars) = (0, []);   // không nhận khóa và bản ghi con từ thân yêu cầu; tổ chức, đại lý lấy theo phiên
        var id = await svc.CreateCustomerAsync(c);
        await cache.RemoveAsync(DashCacheKey);
        log.LogInformation("Tạo khách hàng {Name} (id={Id})", c.Name, id);
        return Ok(new { id });
    }

    // ---- Xe ----
    [HttpGet("cars")]
    public async Task<IActionResult> Cars([FromQuery] string? q)
        => Ok((await svc.CarsAsync(q)).Select(c => new
        {
            c.Id, c.Plate, c.Model, c.ModelID, c.TradeMarkCode, c.TradeMarkName, c.Year, c.Vin,
            c.EngineNo, c.Color, c.CurrentKm, c.DealerCode, c.FlagPlateNo, c.IsActive,
            c.InsNo, c.InsName, c.WarrantyRegistrationDate, c.WarrantyExpiresDate,
            c.CustomerId, customerName = c.Customer != null ? c.Customer.Name : null
        }));

    [HttpPost("cars")]
    public async Task<IActionResult> CreateCar([FromBody] CreateCarReq req)
    {
        if (string.IsNullOrWhiteSpace(req.Plate)) return BadRequest(new { error = "Cần biển số." });
        if (req.CustomerId <= 0) return BadRequest(new { error = "Cần chủ xe (customerId)." });
        int id;
        try { id = await svc.CreateCarAsync(new Car
        {
            Plate = req.Plate.Trim(), Vin = req.Vin, Model = req.Model ?? "", Year = req.Year,
            EngineNo = req.EngineNo, Color = req.Color, CurrentKm = req.CurrentKm, CustomerId = req.CustomerId,
            ModelID = req.ModelID, TradeMarkCode = req.TradeMarkCode, TradeMarkName = req.TradeMarkName,
            DealerCode = req.DealerCode, FlagPlateNo = string.IsNullOrWhiteSpace(req.FlagPlateNo) ? "1" : req.FlagPlateNo
        }); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        return Ok(new { id });
    }

    // ---- Lệnh sửa chữa (RO) ----
    [HttpGet("ros")]
    public IActionResult ROs([FromQuery] ROStatus? status, [FromQuery] string? q)
    {
        return Ok(Rows());
        async IAsyncEnumerable<object> Rows()
        {
            await foreach (var r in svc.ROsStream(status, q))
                yield return new
                {
                    r.Id, r.Code, r.DealerCode, plate = r.PlateNo ?? r.Car.Plate, model = r.ModelName ?? r.Car.Model,
                    customer = r.CusName ?? r.Customer.Name, status = (int)r.Status,
                    statusCode = SerRoStageCode.ToCode(r.Status), statusText = Ui.Status(r.Status).text,
                    total = r.Total, totalAfterVat = r.TotalAfterVat, r.InsuranceDeductible,
                    eInvoice = r.EInvoiceCode, createdAt = r.CreatedAt
                };
        }
    }

    [HttpGet("ros/{id:int}")]
    public async Task<IActionResult> RO(int id)
    {
        var r = await svc.GetROAsync(id);
        if (r == null) return NotFound();
        // Tra chéo bảo hiểm (MiniInsurance) + bảo hành (MiniStamp) cho chiếc xe này — quyết ai chịu chi phí.
        var vs = await integ.LookupVehicleAsync(r.Car.Plate, r.Car.Vin);
        return Ok(new
        {
            r.Id, r.Code, r.DealerCode, status = (int)r.Status, statusCode = SerRoStageCode.ToCode(r.Status),
            statusText = Ui.Status(r.Status).text,
            r.Odometer, r.Technician, r.QA, r.QuanDoc, r.IntakeNote, r.CustomerRequest, r.ServiceAdvisor,
            r.ExpectedDelivery, r.CheckEndDate, r.PaidCreatedDate, r.CreatedAt,
            r.LevelOfInspection, r.TotalActHours, r.ReminderMaintanceDate, r.ReminderMaintanceKm, r.WorkDoneSoon,
            r.InsuranceMienThuong, r.InsuranceCheTai, r.InsuranceDeductible,
            r.AmountFromMC, r.AmountDiscountOther, r.MemberNo, r.StockOutOrderID, r.RejectDate, r.RejectNote,
            car = new { r.Car.Plate, r.Car.Model, r.Car.ModelID, r.Car.TradeMarkCode, r.Car.Year, r.Car.Vin, r.Car.EngineNo, r.Car.Color, r.Car.CurrentKm },
            customer = new { r.Customer.Name, r.Customer.Phone, r.Customer.Mobile, r.Customer.Address, r.Customer.TaxCode, r.Customer.IDCardNo },
            lines = r.Lines.Select(l => new
            {
                l.Id, type = (int)l.Type, l.ItemCode, l.Name, l.Quantity, l.UnitPrice, l.Factor, l.VAT,
                l.ExpenseType, l.InsurancePrice, l.Status, l.FlagPTC, l.Amount, l.AfterVatAmount
            }),
            r.LaborTotal, r.PartTotal, r.Total, r.TotalAfterVat,
            eInvoice = new { code = r.EInvoiceCode, status = r.EInvoiceStatus, error = r.EInvoiceError, at = r.EInvoiceAt },
            insuranceClaim = new { code = r.InsuranceClaimCode, status = r.InsuranceClaimStatus },
            loyaltyInfo = r.LoyaltyInfo,
            vehicleStatus = new
            {
                insuranceFound = vs.InsuranceFound, insured = vs.Insured, policyCode = vs.PolicyCode,
                insurer = vs.Insurer, insuranceEnd = vs.InsuranceEnd,
                warrantyFound = vs.WarrantyFound, warrantyActive = vs.WarrantyActive,
                warrantyEnd = vs.WarrantyEnd, warrantyDaysLeft = vs.WarrantyDaysLeft, product = vs.Product
            },
            allowedNext = RoService.AllowedNext(r.Status).Select(s => new { value = (int)s, text = Ui.Status(s).text })
        });
    }

    [HttpPost("ros")]
    public async Task<IActionResult> CreateRO([FromBody] CreateRoReq req)
    {
        int id;
        try
        {
            id = await svc.CreateROAsync(new RepairOrder
            {
                CarId = req.CarId, Odometer = req.Odometer, IntakeNote = req.IntakeNote, Technician = req.Technician,
                CustomerRequest = req.CustomerRequest, ServiceAdvisor = req.ServiceAdvisor, ExpectedDelivery = req.ExpectedDelivery
            });
        }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        await cache.RemoveAsync(DashCacheKey);
        return Ok(new { id });
    }

    [HttpPost("ros/{id:int}/lines")]
    public async Task<IActionResult> AddLine(int id, [FromBody] AddLineReq req)
    {
        try { await svc.AddLineAsync(id, req.Type, req.Name, req.Quantity, req.UnitPrice); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        return Ok(new { ok = true });
    }

    [HttpDelete("ros/{id:int}/lines/{lineId:int}")]
    public async Task<IActionResult> RemoveLine(int id, int lineId)
    {
        if ((await svc.GetROAsync(id))?.Lines.Any(l => l.Id == lineId) != true) return NotFound(new { error = "Dòng này không thuộc lệnh sửa chữa đang mở." });
        try { await svc.RemoveLineAsync(lineId); return Ok(new { ok = true }); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpPost("ros/{id:int}/transition")]
    public async Task<IActionResult> Transition(int id, [FromBody] TransitionReq req, [FromServices] ISerRoCanonicalService? roSvc = null)
    {
        var r = roSvc == null ? null : await roSvc.MoveStatusAsync(id, req.To, null, User.Identity?.Name ?? "api");
        var (ok, msg) = r == null ? await svc.TransitionAsync(id, req.To) : (r.Ok, r.Message ?? "");
        await cache.RemoveAsync(DashCacheKey);
        log.LogInformation("RO {Id} chuyển trạng thái → {To}: {Result}", id, req.To, ok ? "OK" : msg);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, msg });
    }

    /// <summary>Xuất HĐĐT thủ công: đẩy hóa đơn sang MiniTVAN (tích hợp thuế).</summary>
    [HttpPost("ros/{id:int}/einvoice")]
    public async Task<IActionResult> IssueEInvoice(int id, [FromQuery] bool confirmResend = false)
    {
        var (ok, msg) = confirmResend ? await svc.ReissueEInvoiceAsync(id) : await svc.IssueEInvoiceAsync(id);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, msg });
    }

    /// <summary>Lập yêu cầu bồi thường bảo hiểm cho RO (xe còn BH sửa sau tai nạn) → MiniInsurance.</summary>
    [HttpPost("ros/{id:int}/file-claim")]
    public async Task<IActionResult> FileClaim(int id)
    {
        var (ok, msg) = await svc.FileInsuranceClaimAsync(id);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, msg });
    }
}

/// <summary>Yêu cầu tạo mới hồ sơ xe cho khách hàng.</summary>
public record CreateCarReq(string Plate, string? Vin, string? Model, int Year, string? EngineNo, string? Color, int CurrentKm, int CustomerId, string? ModelID = null, string? TradeMarkCode = null, string? TradeMarkName = null, string? DealerCode = null, string? FlagPlateNo = null);
/// <summary>Yêu cầu tạo mới Lệnh sửa chữa (RO).</summary>
public record CreateRoReq(int CarId, int Odometer, string? IntakeNote, string? Technician, string? CustomerRequest, string? ServiceAdvisor, DateTime? ExpectedDelivery);
/// <summary>Yêu cầu bổ sung dòng công việc hoặc phụ tùng vào RO.</summary>
public record AddLineReq(LineType Type, string Name, decimal Quantity, decimal UnitPrice);
/// <summary>Yêu cầu chuyển đổi trạng thái RO theo state machine.</summary>
public record TransitionReq(ROStatus To);
