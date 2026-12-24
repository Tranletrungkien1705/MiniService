using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniService.Models;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>API tồn kho / xuất kho / quyết toán (JSON) — module bổ sung để đồng bộ với hệ CarService thật.</summary>
[Authorize]
[ApiController]
[Route("api/v1/inventory")]
[Produces("application/json")]
public class InventoryApiController(IInventoryService inv) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard() => Ok(await inv.DashboardAsync());

    /// <summary>Danh sách phụ tùng + tồn kho (đủ cột chuẩn Ser_MST_Part).</summary>
    [HttpGet("parts")]
    public async Task<IActionResult> Parts([FromQuery] string? q)
        => Ok((await inv.PartsAsync(q)).Select(p => new
        {
            p.Id, p.Code, p.Name, p.EngName, p.Unit, p.Price, p.Cost, p.VAT,
            p.OnHand, p.Quantity, p.MinStock, p.MinQuantity, p.DealerCode,
            p.PartGroupID, p.PartGroupName, p.PartTypeID, p.PartTypeName,
            p.Location, p.Model, p.FreqUsed, p.FlagInTST, p.IsActive,
            lowStock = p.LowStock, stockValue = p.StockValue
        }));

    [HttpPost("parts")]
    public async Task<IActionResult> CreatePart([FromBody] PartReq r)
    {
        var (ok, msg, id) = await inv.CreatePartAsync(new Part
        {
            Code = r.Code?.Trim() ?? "", Name = r.Name?.Trim() ?? "", EngName = r.EngName, Unit = string.IsNullOrWhiteSpace(r.Unit) ? "cái" : r.Unit.Trim(),
            Price = r.Price, Cost = r.Cost, VAT = Math.Clamp(r.VAT ?? 10m, 0m, 100m), Quantity = r.Quantity ?? r.OnHand,
            MinStock = Math.Max(0, r.MinStock ?? 5), MinQuantity = Math.Max(0, r.MinStock ?? 5), DealerCode = r.DealerCode,
            PartGroupID = r.PartGroupID, PartTypeID = r.PartTypeID, Location = r.Location, Model = r.Model, CreatedBy = User.Identity?.Name
        });
        return ok ? Ok(new { id, msg }) : BadRequest(new { error = msg });
    }

    /// <summary>Nhập kho.</summary>
    [HttpPost("parts/{id:int}/receive")]
    public async Task<IActionResult> Receive(int id, [FromBody] QtyReq req)
    {
        var (ok, msg) = await inv.ReceiveAsync(id, req.Qty);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, msg });
    }

    /// <summary>Xuất kho (không cho âm tồn).</summary>
    [HttpPost("issue")]
    public async Task<IActionResult> Issue([FromBody] IssueReq req)
    {
        var (ok, msg) = await inv.IssueStockAsync(req.PartId, req.Qty, req.RoId, req.Reason);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, msg });
    }

    [HttpGet("stockouts")]
    public async Task<IActionResult> StockOuts([FromQuery] int? roId)
        => Ok((await inv.StockOutsAsync(roId)).Select(s => new { s.Id, s.Code, s.PartName, s.Quantity, s.UnitPrice, amount = s.Amount, roCode = s.ROCode, s.Reason, s.CreatedAt }));

    /// <summary>Quyết toán RO: ghi thanh toán + tự xuất kho phụ tùng.</summary>
    [HttpPost("settle")]
    public async Task<IActionResult> Settle([FromBody] SettleReq req)
    {
        var (ok, msg, total, issued) = await inv.SettleAsync(req.RoId, req.Method, req.Note);
        return ok ? Ok(new { ok, msg, total, issued }) : BadRequest(new { ok, msg });
    }
}

/// <summary>Chỉ các trường người dùng được nhập; tổ chức lấy từ phiên.</summary>
public record PartReq(string? Code, string? Name, string? EngName, string? Unit, decimal Price, decimal Cost, decimal? VAT, int OnHand, decimal? Quantity,
    int? MinStock, string? DealerCode, string? PartGroupID, string? PartTypeID, string? Location, string? Model);
public record QtyReq(int Qty);
public record IssueReq(int PartId, int Qty, int? RoId, string? Reason);
public record SettleReq(int RoId, PayMethod Method, string? Note);
