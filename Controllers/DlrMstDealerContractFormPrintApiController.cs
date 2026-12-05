using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 DlrMstDealerContractFormPrintController.cs (4 actions) — Quản lý mẫu in hợp đồng / lệnh sửa chữa theo đại lý.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/DlrMstDealerContractFormPrintController.cs
/// </summary>
[ApiController]
[Route("api/v1/dlr-mst-dealer-contract-form-print")]
[Produces("application/json")]
public class DlrMstDealerContractFormPrintApiController(IDlrMstDealerContractFormPrintService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "htc-admin";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    [HttpGet("print-types")]
    public async Task<IActionResult> GetAllPrintType()
        => Ok(await svc.GetAllPrintTypeAsync());

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? dealerCode, [FromQuery] string? tempPrintType, [FromQuery] string? flagActive,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchAsync(dealerCode, tempPrintType, flagActive, ft_PageIndex, ft_PageSize));

    [HttpGet("temp-print")]
    public async Task<IActionResult> GetTempPrint([FromQuery] string? tempPrintType, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetTempPrintAsync(tempPrintType, dealerCode));

    [HttpPost("save")]
    [HttpPut("save")]
    public async Task<IActionResult> SaveDlrMstDealerContractFormPrint([FromBody] DlrMstDealerContractFormPrintSaveDto? rq)
        => ToActionResult(await svc.SaveAsync(rq, Actor));

    [HttpPost("create-temp-print-group")]
    [HttpPut("create-temp-print-group")]
    public async Task<IActionResult> CreateTempPrintGroup([FromBody] MstTempPrintGroupSaveDto? rq)
        => ToActionResult(await svc.CreateTempPrintGroupAsync(rq, Actor));
}
