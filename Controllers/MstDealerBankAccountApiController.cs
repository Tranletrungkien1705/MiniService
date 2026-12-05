using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 MstDealerBankAccountController.cs — Tài khoản ngân hàng đại lý (Mst_DealerBankAccount).
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/MstDealerBankAccountController.cs
/// </summary>
[ApiController]
[Route("api/v1/mst-dealer-bank-account")]
[Produces("application/json")]
public class MstDealerBankAccountApiController(IMstDealerBankAccountService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("active")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? dealerCode)
        => Ok(await svc.GetAllActiveAsync(dealerCode));

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? dealerCode, [FromQuery] string? accountNo, [FromQuery] string? bankName, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(dealerCode, accountNo, bankName, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("by-account")]
    public async Task<IActionResult> GetByAccount([FromQuery] string? dealerCode, [FromQuery] string? accountNo)
        => ToActionResult(await svc.GetByAccountAsync(dealerCode, accountNo));

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] MstDealerBankAccountDto? rq)
        => ToActionResult(await svc.CreateAsync(rq, Actor));

    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] MstDealerBankAccountDto? rq)
        => ToActionResult(await svc.UpdateAsync(rq, Actor));

    [HttpDelete("delete")]
    public async Task<IActionResult> Delete([FromQuery] string? dealerCode, [FromQuery] string? accountNo)
        => ToActionResult(await svc.DeleteAsync(dealerCode, accountNo));
}
