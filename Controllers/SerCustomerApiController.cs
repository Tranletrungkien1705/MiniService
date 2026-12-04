using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniService.Services;

namespace MiniService.Controllers;

/// <summary>
/// Port 1:1 SerCustomerController.cs (29 actions) — Ser_CustomerCar / Ser_Customer / Ser_Car.
/// Nguồn canonical: 2023.H.CarServices/13.ClientGate/V10/idn.CarSv/idn.CarService.WebAPI/Controllers/SerCustomerController.cs
/// </summary>
[ApiController]
[Route("api/v1/ser-customer")]
[Produces("application/json")]
public class SerCustomerApiController(ISerCustomerCarService svc) : ControllerBase
{
    private string Actor => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult ToActionResult<T>(SerApiResult<T> r) => r.HttpStatus switch
    {
        200 => Ok(new { ok = true, errorCode = r.ErrorCode, message = r.Message, data = r.Data }),
        404 => NotFound(new { ok = false, errorCode = r.ErrorCode, error = r.Message }),
        _ => BadRequest(new { ok = false, errorCode = r.ErrorCode, error = r.Message })
    };

    // 1. SerCustomerCarSearchHQ
    [HttpGet("customer-car/search-hq")]
    public async Task<IActionResult> SerCustomerCarSearchHQ(
        [FromQuery] string? cusID, [FromQuery] string? cusName, [FromQuery] string? dealerCode,
        [FromQuery] string? address, [FromQuery] string? phone, [FromQuery] string? plateNo,
        [FromQuery] string? frameNo, [FromQuery] string? engineNo, [FromQuery] string? tradeMarkCode,
        [FromQuery] string? modelId, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchCustomerCarAsync(cusID, cusName, dealerCode, address, phone, plateNo, frameNo, engineNo, tradeMarkCode, modelId, null, null, null, false, ft_PageIndex, ft_PageSize));

    // 2. SerCustomerCarSearchDL
    [HttpGet("customer-car/search-dl")]
    public async Task<IActionResult> SerCustomerCarSearchDL(
        [FromQuery] string? cusID, [FromQuery] string? cusName, [FromQuery] string? dealerCode,
        [FromQuery] string? address, [FromQuery] string? phone, [FromQuery] string? plateNo,
        [FromQuery] string? frameNo, [FromQuery] string? engineNo, [FromQuery] string? tradeMarkCode,
        [FromQuery] string? modelId, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchCustomerCarAsync(cusID, cusName, dealerCode, address, phone, plateNo, frameNo, engineNo, tradeMarkCode, modelId, null, null, null, false, ft_PageIndex, ft_PageSize));

    // 3. SerCustomerCarAllSearchDL
    [HttpGet("customer-car/search-all-dl")]
    public async Task<IActionResult> SerCustomerCarAllSearchDL(
        [FromQuery] string? cusID, [FromQuery] string? cusName, [FromQuery] string? dealerCode,
        [FromQuery] string? address, [FromQuery] string? phone, [FromQuery] string? plateNo,
        [FromQuery] string? frameNo, [FromQuery] string? engineNo, [FromQuery] string? tradeMarkCode,
        [FromQuery] string? modelId, [FromQuery] string? idCardNo, [FromQuery] string? taxCode,
        [FromQuery] string? isActive, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchCustomerCarAsync(cusID, cusName, dealerCode, address, phone, plateNo, frameNo, engineNo, tradeMarkCode, modelId, idCardNo, taxCode, isActive, true, ft_PageIndex, ft_PageSize));

    // 4. SerCustomerSearchHQ
    [HttpGet("search-hq")]
    public async Task<IActionResult> SerCustomerSearchHQ(
        [FromQuery] string? cusID, [FromQuery] string? cusName, [FromQuery] string? dealerCode,
        [FromQuery] string? address, [FromQuery] string? phone, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchCustomerAsync(cusID, cusName, dealerCode, address, phone, false, ft_PageIndex, ft_PageSize));

    // 5. SerCustomerSearchDL
    [HttpGet("search-dl")]
    public async Task<IActionResult> SerCustomerSearchDL(
        [FromQuery] string? cusID, [FromQuery] string? cusName, [FromQuery] string? dealerCode,
        [FromQuery] string? address, [FromQuery] string? phone, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchCustomerAsync(cusID, cusName, dealerCode, address, phone, false, ft_PageIndex, ft_PageSize));

    // 6. SerCustomerSearchAllDL
    [HttpGet("search-all-dl")]
    public async Task<IActionResult> SerCustomerSearchAllDL(
        [FromQuery] string? cusID, [FromQuery] string? cusName, [FromQuery] string? dealerCode,
        [FromQuery] string? address, [FromQuery] string? phone, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchCustomerAsync(cusID, cusName, dealerCode, address, phone, true, ft_PageIndex, ft_PageSize));

    // 7. SerCarSearchDL
    [HttpGet("cars/search-dl")]
    public async Task<IActionResult> SerCarSearchDL(
        [FromQuery] string? carID, [FromQuery] string? cusID, [FromQuery] string? plateNo,
        [FromQuery] string? frameNo, [FromQuery] string? engineNo, [FromQuery] string? modelId,
        [FromQuery] string? tradeMarkCode, [FromQuery] string? dealerCode, [FromQuery] string? salesCarID,
        [FromQuery] string? insNo, [FromQuery] string? isActive, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchCarAsync(carID, cusID, plateNo, frameNo, engineNo, modelId, tradeMarkCode, dealerCode, salesCarID, insNo, isActive, ft_PageIndex, ft_PageSize));

    // 8. SearchForCusInforDL
    [HttpGet("search-info-dl")]
    public async Task<IActionResult> SearchForCusInforDL(
        [FromQuery] string? dealerCode, [FromQuery] string? cusName,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.SearchCustomerAsync(null, cusName, dealerCode, null, null, false, ft_PageIndex, ft_PageSize));

    // 9. GetByCusIDDL
    [HttpGet("{cusId:int}")]
    public async Task<IActionResult> GetByCusIDDL(int cusId, [FromQuery] string? dealerCode)
        => ToActionResult(await svc.GetByCusIdAsync(dealerCode, cusId));

    // 10. SaveForCusNormal
    [HttpPost("save-normal")]
    public async Task<IActionResult> SaveForCusNormal([FromBody] SerCustomerDto dto)
        => ToActionResult(await svc.SaveForCusNormalAsync(dto, Actor));

    // 11. SerCustomerCreate
    [HttpPost("create")]
    public async Task<IActionResult> SerCustomerCreate([FromBody] SerCustomerDto dto)
        => ToActionResult(await svc.CreateCustomerAsync(dto, Actor));

    // 12. SerCustomerUpdate
    [HttpPut("update")]
    [HttpPost("update")]
    public async Task<IActionResult> SerCustomerUpdate([FromBody] SerCustomerDto dto)
        => ToActionResult(await svc.UpdateCustomerAsync(dto, Actor));

    // 13. Active
    [HttpPost("{cusId:int}/active")]
    public async Task<IActionResult> Active(int cusId)
        => ToActionResult(await svc.SetCustomerActiveAsync(cusId, "1", Actor));

    // 14. Delete (soft inactive)
    [HttpDelete("{cusId:int}")]
    [HttpPost("{cusId:int}/delete")]
    public async Task<IActionResult> Delete(int cusId)
        => ToActionResult(await svc.SetCustomerActiveAsync(cusId, "0", Actor));

    // 15. SerCustomerCarExportHQ
    [HttpGet("customer-car/export-hq")]
    public async Task<IActionResult> SerCustomerCarExportHQ(
        [FromQuery] string? cusID, [FromQuery] string? cusName, [FromQuery] string? dealerCode,
        [FromQuery] string? address, [FromQuery] string? phone, [FromQuery] string? plateNo,
        [FromQuery] string? frameNo, [FromQuery] string? engineNo, [FromQuery] string? tradeMarkCode, [FromQuery] string? modelId)
    {
        var csv = await svc.ExportCustomerCarCsvAsync(cusID, cusName, dealerCode, address, phone, plateNo, frameNo, engineNo, tradeMarkCode, modelId);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "SerCustomerCar_HQ.csv");
    }

    // 16. SerCustomerCarExportDL
    [HttpGet("customer-car/export-dl")]
    public async Task<IActionResult> SerCustomerCarExportDL(
        [FromQuery] string? cusID, [FromQuery] string? cusName, [FromQuery] string? dealerCode,
        [FromQuery] string? address, [FromQuery] string? phone, [FromQuery] string? plateNo,
        [FromQuery] string? frameNo, [FromQuery] string? engineNo, [FromQuery] string? tradeMarkCode, [FromQuery] string? modelId)
    {
        var csv = await svc.ExportCustomerCarCsvAsync(cusID, cusName, dealerCode, address, phone, plateNo, frameNo, engineNo, tradeMarkCode, modelId);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "SerCustomerCar_DL.csv");
    }

    // 17. SerCustomerCarExportTemplate
    [HttpGet("customer-car/export-template")]
    public IActionResult SerCustomerCarExportTemplate()
    {
        var csv = svc.ExportTemplateCsv();
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", "SerCustomerCar_Template.csv");
    }

    // 18. SerCustomerImport
    [HttpPost("import")]
    public async Task<IActionResult> SerCustomerImport([FromBody] List<SerCustomerImportRowDto> rows)
        => ToActionResult(await svc.ImportCustomersAsync(rows, Actor));

    // 19. SerCarCreate
    [HttpPost("cars/create")]
    public async Task<IActionResult> SerCarCreate([FromBody] SerCarDto dto)
        => ToActionResult(await svc.CreateCarAsync(dto, Actor));

    // 20. SerCarUpdate
    [HttpPut("cars/update")]
    [HttpPost("cars/update")]
    public async Task<IActionResult> SerCarUpdate([FromBody] SerCarDto dto)
        => ToActionResult(await svc.UpdateCarAsync(dto, Actor));

    // 21. SerCarDelete
    [HttpDelete("cars/{carId:int}")]
    [HttpPost("cars/delete")]
    public async Task<IActionResult> SerCarDelete(int carId, [FromQuery] int? cusID)
        => ToActionResult(await svc.DeleteCarAsync(carId, cusID, Actor));

    // 22-25. SerROGetStatusList02GetClaimHQ / WHHQ / DL / WHDL
    [HttpGet("ro-claim/hq")]
    public async Task<IActionResult> SerROGetStatusList02GetClaimHQ(
        [FromQuery] string? callerDealerCode, [FromQuery] string? checkInDate, [FromQuery] string? dealerCode,
        [FromQuery] string? status, [FromQuery] string? frameNo, [FromQuery] string? plateNo,
        [FromQuery] string? quotationNo, [FromQuery] string? cusName,
        [FromQuery] string? isGet_Ser_ROPartItems, [FromQuery] string? isGet_Ser_ROServiceItems,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => Ok(await svc.GetRoClaimHistoryAsync(callerDealerCode, checkInDate, dealerCode, status, frameNo, plateNo, quotationNo, cusName, isGet_Ser_ROPartItems == "1", isGet_Ser_ROServiceItems == "1", ft_PageIndex, ft_PageSize));

    [HttpGet("ro-claim/wh-hq")]
    public Task<IActionResult> SerROGetStatusList02GetClaimWHHQ(
        [FromQuery] string? callerDealerCode, [FromQuery] string? checkInDate, [FromQuery] string? dealerCode,
        [FromQuery] string? status, [FromQuery] string? frameNo, [FromQuery] string? plateNo,
        [FromQuery] string? quotationNo, [FromQuery] string? cusName,
        [FromQuery] string? isGet_Ser_ROPartItems, [FromQuery] string? isGet_Ser_ROServiceItems,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SerROGetStatusList02GetClaimHQ(callerDealerCode, checkInDate, dealerCode, status, frameNo, plateNo, quotationNo, cusName, isGet_Ser_ROPartItems, isGet_Ser_ROServiceItems, ft_PageIndex, ft_PageSize);

    [HttpGet("ro-claim/dl")]
    public Task<IActionResult> SerROGetStatusList02GetClaimDL(
        [FromQuery] string? callerDealerCode, [FromQuery] string? checkInDate, [FromQuery] string? dealerCode,
        [FromQuery] string? status, [FromQuery] string? frameNo, [FromQuery] string? plateNo,
        [FromQuery] string? quotationNo, [FromQuery] string? cusName,
        [FromQuery] string? isGet_Ser_ROPartItems, [FromQuery] string? isGet_Ser_ROServiceItems,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SerROGetStatusList02GetClaimHQ(callerDealerCode, checkInDate, dealerCode, status, frameNo, plateNo, quotationNo, cusName, isGet_Ser_ROPartItems, isGet_Ser_ROServiceItems, ft_PageIndex, ft_PageSize);

    [HttpGet("ro-claim/wh-dl")]
    public Task<IActionResult> SerROGetStatusList02GetClaimWHDL(
        [FromQuery] string? callerDealerCode, [FromQuery] string? checkInDate, [FromQuery] string? dealerCode,
        [FromQuery] string? status, [FromQuery] string? frameNo, [FromQuery] string? plateNo,
        [FromQuery] string? quotationNo, [FromQuery] string? cusName,
        [FromQuery] string? isGet_Ser_ROPartItems, [FromQuery] string? isGet_Ser_ROServiceItems,
        [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SerROGetStatusList02GetClaimHQ(callerDealerCode, checkInDate, dealerCode, status, frameNo, plateNo, quotationNo, cusName, isGet_Ser_ROPartItems, isGet_Ser_ROServiceItems, ft_PageIndex, ft_PageSize);

    // 26-29. SerCusDebitDetailGetHQ / WHHQ / DL / WHDL
    [HttpGet("{cusId:int}/debit/hq")]
    public async Task<IActionResult> SerCusDebitDetailGetHQ(int cusId, [FromQuery] string? dealerCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => ToActionResult(await svc.GetCusDebitDetailAsync(dealerCode, cusId, ft_PageIndex, ft_PageSize));

    [HttpGet("{cusId:int}/debit/wh-hq")]
    public Task<IActionResult> SerCusDebitDetailGetWHHQ(int cusId, [FromQuery] string? dealerCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SerCusDebitDetailGetHQ(cusId, dealerCode, ft_PageIndex, ft_PageSize);

    [HttpGet("{cusId:int}/debit/dl")]
    public Task<IActionResult> SerCusDebitDetailGetDL(int cusId, [FromQuery] string? dealerCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SerCusDebitDetailGetHQ(cusId, dealerCode, ft_PageIndex, ft_PageSize);

    [HttpGet("{cusId:int}/debit/wh-dl")]
    public Task<IActionResult> SerCusDebitDetailGetWHDL(int cusId, [FromQuery] string? dealerCode, [FromQuery] int ft_PageIndex = 0, [FromQuery] int ft_PageSize = 10)
        => SerCusDebitDetailGetHQ(cusId, dealerCode, ft_PageIndex, ft_PageSize);
}
