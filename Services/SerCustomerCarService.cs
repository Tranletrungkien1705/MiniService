using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public record SerApiResult<T>(bool Ok, int HttpStatus, string ErrorCode, string? Message, T? Data);

public record SerPagedData<T>(List<T> Items, int PageIndex, int PageSize, int ItemCount, int PageCount);

public class SerCustomerDto
{
    public int? CusID { get; set; }
    public string? DealerCode { get; set; }
    public string? CusName { get; set; }
    public string? Sex { get; set; }
    public string? Address { get; set; }
    public string? Tel { get; set; }
    public string? Mobile { get; set; }
    public string? Fax { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? Bank { get; set; }
    public string? BankAccountNo { get; set; }
    public string? TaxCode { get; set; }
    public string? IsContact { get; set; }
    public string? Note { get; set; }
    public string? ContName { get; set; }
    public string? ContSex { get; set; }
    public string? ContAddress { get; set; }
    public string? ContTel { get; set; }
    public string? ContMobile { get; set; }
    public string? ContFax { get; set; }
    public string? ContEmail { get; set; }
    public string? CusTypeID { get; set; }
    public string? CusTypeName { get; set; }
    public string? OrgTypeID { get; set; }
    public string? CusPersonType { get; set; }
    public string? IsActive { get; set; }
    public DateTime? DOB { get; set; }
    public string? SalesCusID { get; set; }
    public string? ProvinceCode { get; set; }
    public string? ProvinceName { get; set; }
    public string? DistrictCode { get; set; }
    public string? DistrictName { get; set; }
    public string? IDCardNo { get; set; }
    public string? IsNormal { get; set; }
    public string? CreatedBy { get; set; }
}

public class SerCarDto
{
    public int? CarID { get; set; }
    public int? CusID { get; set; }
    public string? DealerCode { get; set; }
    public string? Note { get; set; }
    public string? ModelID { get; set; }
    public string? ModelCode { get; set; }
    public string? ModelName { get; set; }
    public string? PlateNo { get; set; }
    public string? FrameNo { get; set; }
    public string? EngineNo { get; set; }
    public int? ProductYear { get; set; }
    public string? ColorCode { get; set; }
    public int? CurrentKm { get; set; }
    public string? TradeMarkCode { get; set; }
    public string? TradeMarkName { get; set; }
    public DateTime? WarrantyRegistrationDate { get; set; }
    public DateTime? WarrantyExpiresDate { get; set; }
    public DateTime? CusConfirmedWarrantyDate { get; set; }
    public int? WarrantyKM { get; set; }
    public DateTime? DateBuyCar { get; set; }
    public string? SalesCarID { get; set; }
    public string? InsNo { get; set; }
    public string? InsName { get; set; }
    public string? InsAddress { get; set; }
    public string? InsPhone { get; set; }
    public string? InsTaxCode { get; set; }
    public DateTime? InsStartDate { get; set; }
    public DateTime? InsFinishedDate { get; set; }
    public string? InsContractNo { get; set; }
    public string? IsActive { get; set; }
    public string? MemberCarID { get; set; }
    public string? BatteryNo { get; set; }
    public string? SerialNo { get; set; }
    public DateTime? CurrentServiceDate { get; set; }
    public string? PlateColorCode { get; set; }
    public string? FlagPlateNo { get; set; }
    public string? CreatedBy { get; set; }
}

public class SerCustomerImportRowDto
{
    public string? CusName { get; set; }
    public string? Sex { get; set; }
    public string? IsContact { get; set; }
    public string? ContName { get; set; }
    public string? ContSex { get; set; }
    public string? ContAddress { get; set; }
    public string? ContTel { get; set; }
    public string? ContMobile { get; set; }
    public string? Address { get; set; }
    public string? Tel { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? TaxCode { get; set; }
    public string? IDCardNo { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? CusTypeName { get; set; }
    public string? DealerCode { get; set; }
    public string? TradeMarkCode { get; set; }
    public string? ModelName { get; set; }
    public string? ModelID { get; set; }
    public string? PlateNo { get; set; }
    public string? FrameNo { get; set; }
    public string? EngineNo { get; set; }
    public int? ProductYear { get; set; }
    public string? ColorCode { get; set; }
}

public interface ISerCustomerCarService
{
    Task<SerPagedData<object>> SearchCustomerCarAsync(string? cusId, string? cusName, string? dealerCode, string? address, string? phone, string? plateNo, string? frameNo, string? engineNo, string? tradeMarkCode, string? modelId, string? idCardNo, string? taxCode, string? isActive, bool includeInactive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchCustomerAsync(string? cusId, string? cusName, string? dealerCode, string? address, string? phone, bool includeInactive, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchCarAsync(string? carId, string? cusId, string? plateNo, string? frameNo, string? engineNo, string? modelId, string? tradeMarkCode, string? dealerCode, string? salesCarId, string? insNo, string? isActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByCusIdAsync(string? dealerCode, int cusId);
    Task<SerApiResult<object>> SaveForCusNormalAsync(SerCustomerDto dto, string actor);
    Task<SerApiResult<object>> CreateCustomerAsync(SerCustomerDto dto, string actor);
    Task<SerApiResult<object>> UpdateCustomerAsync(SerCustomerDto dto, string actor);
    Task<SerApiResult<object>> SetCustomerActiveAsync(int cusId, string isActive, string actor);
    Task<SerApiResult<object>> CreateCarAsync(SerCarDto dto, string actor);
    Task<SerApiResult<object>> UpdateCarAsync(SerCarDto dto, string actor);
    Task<SerApiResult<object>> DeleteCarAsync(int carId, int? cusId, string actor);
    Task<string> ExportCustomerCarCsvAsync(string? cusId, string? cusName, string? dealerCode, string? address, string? phone, string? plateNo, string? frameNo, string? engineNo, string? tradeMarkCode, string? modelId);
    string ExportTemplateCsv();
    Task<SerApiResult<object>> ImportCustomersAsync(List<SerCustomerImportRowDto> rows, string actor);
    Task<SerPagedData<object>> GetRoClaimHistoryAsync(string? callerDealerCode, string? checkInDate, string? dealerCode, string? status, string? frameNo, string? plateNo, string? quotationNo, string? cusName, bool includeParts, bool includeServices, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetCusDebitDetailAsync(string? dealerCode, int cusId, int pageIndex, int pageSize);
}

public class SerCustomerCarService(AppDbContext db) : ISerCustomerCarService
{
    internal static string LikePat(string q)
        => "%" + q.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

    internal static string NormPlate(string? p)
        => (p ?? "").Replace(" ", "").Replace(".", "").Replace("-", "").Replace("_", "").Trim().ToUpperInvariant();

    private static SerApiResult<object> Fail(int httpStatus, string errCode, string msg)
        => new(false, httpStatus, errCode, msg, null);

    private static SerApiResult<object> Ok(object data, string? msg = null)
        => new(true, 200, "0", msg, data);

    private static object ProjectCustomer(Customer c) => new
    {
        cusID = c.Id, code = c.Code, dealerCode = c.DealerCode, cusName = c.Name,
        sex = c.Sex, sexText = c.Sex == "1" ? "Nam" : c.Sex == "0" ? "Nữ" : "",
        address = c.Address, tel = c.Tel, mobile = c.Mobile ?? c.Phone, phone = c.Phone ?? c.Mobile ?? c.Tel,
        fax = c.Fax, email = c.Email, website = c.Website, bank = c.Bank, bankAccountNo = c.BankAccountNo,
        taxCode = c.TaxCode, isContact = c.IsContact, note = c.Note,
        contName = c.ContName, contSex = c.ContSex, contAddress = c.ContAddress,
        contTel = c.ContTel, contMobile = c.ContMobile, contFax = c.ContFax, contEmail = c.ContEmail,
        cusTypeID = c.CusTypeID, cusTypeName = c.CusTypeName, orgTypeID = c.OrgTypeID,
        cusPersonType = c.CusPersonType, isActive = c.IsActive, dob = c.DOB,
        salesCusID = c.SalesCusID, provinceCode = c.ProvinceCode, provinceName = c.ProvinceName,
        districtCode = c.DistrictCode, districtName = c.DistrictName, idCardNo = c.IDCardNo,
        isNormal = c.IsNormal, createdDate = c.CreatedDate, createdBy = c.CreatedBy,
        logLUDateTime = c.LogLUDateTime, logLUBy = c.LogLUBy,
        cars = c.Cars.Where(x => x.IsActive != "0").Select(ProjectCar).ToList()
    };

    private static object ProjectCar(Car x)
    {
        var flagPlateNo = !string.IsNullOrWhiteSpace(x.FlagPlateNo)
            ? x.FlagPlateNo
            : (string.IsNullOrWhiteSpace(x.Plate) || (!string.IsNullOrWhiteSpace(x.DealerCode) && !string.IsNullOrWhiteSpace(x.Vin) && x.Plate.Contains(x.Vin, StringComparison.OrdinalIgnoreCase)) ? "0" : "1");
        return new
        {
            carID = x.Id, cusID = x.CustomerId, dealerCode = x.DealerCode, note = x.Note,
            modelID = x.ModelID, modelCode = x.ModelCode, modelName = x.Model,
            plateNo = x.Plate, frameNo = x.Vin, engineNo = x.EngineNo,
            productYear = x.Year, colorCode = x.Color, currentKm = x.CurrentKm,
            tradeMarkCode = x.TradeMarkCode, tradeMarkName = x.TradeMarkName,
            warrantyRegistrationDate = x.WarrantyRegistrationDate, warrantyExpiresDate = x.WarrantyExpiresDate,
            cusConfirmedWarrantyDate = x.CusConfirmedWarrantyDate, warrantyKM = x.WarrantyKM,
            dateBuyCar = x.DateBuyCar, salesCarID = x.SalesCarID,
            insNo = x.InsNo, insName = x.InsName, insAddress = x.InsAddress, insPhone = x.InsPhone,
            insTaxCode = x.InsTaxCode, insStartDate = x.InsStartDate, insFinishedDate = x.InsFinishedDate,
            insContractNo = x.InsContractNo, isActive = x.IsActive, memberCarID = x.MemberCarID,
            batteryNo = x.BatteryNo, serialNo = x.SerialNo, currentServiceDate = x.CurrentServiceDate,
            plateColorCode = x.PlateColorCode, flagPlateNo,
            createdDate = x.CreatedDate, createdBy = x.CreatedBy, logLUDateTime = x.LogLUDateTime, logLUBy = x.LogLUBy
        };
    }

    public async Task<SerPagedData<object>> SearchCustomerCarAsync(
        string? cusId, string? cusName, string? dealerCode, string? address, string? phone,
        string? plateNo, string? frameNo, string? engineNo, string? tradeMarkCode, string? modelId,
        string? idCardNo, string? taxCode, string? isActive, bool includeInactive, int pageIndex, int pageSize)
    {
        pageIndex = Math.Max(0, pageIndex);
        pageSize = pageSize <= 0 ? 10 : Math.Min(pageSize, 500);

        var q = db.Customers.AsNoTracking().Include(c => c.Cars).AsQueryable();
        if (!includeInactive && string.IsNullOrWhiteSpace(isActive))
            q = q.Where(c => c.IsActive == "1");
        else if (!string.IsNullOrWhiteSpace(isActive))
            q = q.Where(c => c.IsActive == isActive.Trim());

        if (!string.IsNullOrWhiteSpace(cusId) && int.TryParse(cusId.Trim(), out var cid))
            q = q.Where(c => c.Id == cid);
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = LikePat(cusName);
            q = q.Where(c => EF.Functions.Like(c.Name, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(dealerCode))
            q = q.Where(c => c.DealerCode == dealerCode.Trim());
        if (!string.IsNullOrWhiteSpace(address))
        {
            var pat = LikePat(address);
            q = q.Where(c => EF.Functions.Like(c.Address ?? "", pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(phone))
        {
            var pat = LikePat(phone);
            q = q.Where(c => EF.Functions.Like(c.Phone ?? "", pat, "\\")
                || EF.Functions.Like(c.Mobile ?? "", pat, "\\")
                || EF.Functions.Like(c.Tel ?? "", pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(idCardNo))
        {
            var exactId = idCardNo.Trim();
            q = q.Where(c => c.IDCardNo == exactId);
        }
        if (!string.IsNullOrWhiteSpace(taxCode))
        {
            var exactTax = taxCode.Trim();
            q = q.Where(c => c.TaxCode == exactTax);
        }

        var list = await q.OrderByDescending(c => c.Id).AsNoTracking().ToListAsync();
        var normPlate = NormPlate(plateNo);
        var rows = new List<object>();

        foreach (var c in list)
        {
            var cars = c.Cars.Where(x => includeInactive || x.IsActive == "1").ToList();
            if (!string.IsNullOrWhiteSpace(normPlate))
                cars = cars.Where(x => NormPlate(x.Plate).Contains(normPlate, StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrWhiteSpace(frameNo))
                cars = cars.Where(x => (x.Vin ?? "").Contains(frameNo.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrWhiteSpace(engineNo))
                cars = cars.Where(x => (x.EngineNo ?? "").Contains(engineNo.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrWhiteSpace(tradeMarkCode))
                cars = cars.Where(x => string.Equals(x.TradeMarkCode, tradeMarkCode.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrWhiteSpace(modelId))
                cars = cars.Where(x => string.Equals(x.ModelID, modelId.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

            bool hasCarFilter = !string.IsNullOrWhiteSpace(normPlate) || !string.IsNullOrWhiteSpace(frameNo)
                || !string.IsNullOrWhiteSpace(engineNo) || !string.IsNullOrWhiteSpace(tradeMarkCode)
                || !string.IsNullOrWhiteSpace(modelId);

            if (cars.Count == 0 && !hasCarFilter)
            {
                rows.Add(new
                {
                    cusID = c.Id, code = c.Code, dealerCode = c.DealerCode, cusName = c.Name,
                    sex = c.Sex, sexText = c.Sex == "1" ? "Nam" : c.Sex == "0" ? "Nữ" : "",
                    cusAddress = c.Address, address = c.Address, cusTel = c.Tel, tel = c.Tel,
                    cusMobile = c.Mobile ?? c.Phone, mobile = c.Mobile ?? c.Phone, email = c.Email,
                    taxCode = c.TaxCode, idCardNo = c.IDCardNo, isActive = c.IsActive, isContact = c.IsContact,
                    contName = c.ContName, contMobile = c.ContMobile,
                    provinceCode = c.ProvinceCode, provinceName = c.ProvinceName,
                    districtCode = c.DistrictCode, districtName = c.DistrictName,
                    cusPersonType = c.CusPersonType, dob = c.DOB,
                    carID = (int?)null, plateNo = (string?)null, frameNo = (string?)null, engineNo = (string?)null,
                    tradeMarkCode = (string?)null, tradeMarkName = (string?)null, modelID = (string?)null,
                    modelName = (string?)null, productYear = (int?)null, colorCode = (string?)null,
                    currentKm = (int?)null, flagPlateNo = (string?)null
                });
            }
            else
            {
                foreach (var car in cars)
                {
                    rows.Add(new
                    {
                        cusID = c.Id, code = c.Code, dealerCode = c.DealerCode, cusName = c.Name,
                        sex = c.Sex, sexText = c.Sex == "1" ? "Nam" : c.Sex == "0" ? "Nữ" : "",
                        cusAddress = c.Address, address = c.Address, cusTel = c.Tel, tel = c.Tel,
                        cusMobile = c.Mobile ?? c.Phone, mobile = c.Mobile ?? c.Phone, email = c.Email,
                        taxCode = c.TaxCode, idCardNo = c.IDCardNo, isActive = c.IsActive, isContact = c.IsContact,
                        contName = c.ContName, contMobile = c.ContMobile,
                        provinceCode = c.ProvinceCode, provinceName = c.ProvinceName,
                        districtCode = c.DistrictCode, districtName = c.DistrictName,
                        cusPersonType = c.CusPersonType, dob = c.DOB,
                        carID = car.Id, plateNo = car.Plate, frameNo = car.Vin, engineNo = car.EngineNo,
                        tradeMarkCode = car.TradeMarkCode, tradeMarkName = car.TradeMarkName, modelID = car.ModelID,
                        modelName = car.Model, productYear = car.Year, colorCode = car.Color,
                        currentKm = car.CurrentKm, flagPlateNo = car.FlagPlateNo,
                        warrantyRegistrationDate = car.WarrantyRegistrationDate, warrantyExpiresDate = car.WarrantyExpiresDate,
                        insNo = car.InsNo, insName = car.InsName
                    });
                }
            }
        }

        var total = rows.Count;
        var pageCount = (int)Math.Ceiling(total / (double)pageSize);
        var paged = rows.Skip(pageIndex * pageSize).Take(pageSize).ToList();
        return new SerPagedData<object>(paged, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerPagedData<object>> SearchCustomerAsync(
        string? cusId, string? cusName, string? dealerCode, string? address, string? phone,
        bool includeInactive, int pageIndex, int pageSize)
    {
        pageIndex = Math.Max(0, pageIndex);
        pageSize = pageSize <= 0 ? 10 : Math.Min(pageSize, 500);

        var q = db.Customers.Include(c => c.Cars).AsQueryable();
        if (!includeInactive) q = q.Where(c => c.IsActive == "1");
        if (!string.IsNullOrWhiteSpace(cusId) && int.TryParse(cusId.Trim(), out var cid)) q = q.Where(c => c.Id == cid);
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = LikePat(cusName);
            q = q.Where(c => EF.Functions.Like(c.Name, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(dealerCode)) q = q.Where(c => c.DealerCode == dealerCode.Trim());
        if (!string.IsNullOrWhiteSpace(address))
        {
            var pat = LikePat(address);
            q = q.Where(c => EF.Functions.Like(c.Address ?? "", pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(phone))
        {
            var pat = LikePat(phone);
            q = q.Where(c => EF.Functions.Like(c.Phone ?? "", pat, "\\")
                || EF.Functions.Like(c.Mobile ?? "", pat, "\\")
                || EF.Functions.Like(c.Tel ?? "", pat, "\\"));
        }

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(c => c.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = (int)Math.Ceiling(total / (double)pageSize);
        return new SerPagedData<object>(items.Select(ProjectCustomer).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerPagedData<object>> SearchCarAsync(
        string? carId, string? cusId, string? plateNo, string? frameNo, string? engineNo,
        string? modelId, string? tradeMarkCode, string? dealerCode, string? salesCarId,
        string? insNo, string? isActive, int pageIndex, int pageSize)
    {
        pageIndex = Math.Max(0, pageIndex);
        pageSize = pageSize <= 0 ? 10 : Math.Min(pageSize, 500);

        var q = db.Cars.AsNoTracking().Include(x => x.Customer).AsQueryable();
        if (!string.IsNullOrWhiteSpace(carId) && int.TryParse(carId.Trim(), out var id)) q = q.Where(x => x.Id == id);
        if (!string.IsNullOrWhiteSpace(cusId) && int.TryParse(cusId.Trim(), out var cid)) q = q.Where(x => x.CustomerId == cid);
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = LikePat(frameNo);
            q = q.Where(x => EF.Functions.Like(x.Vin ?? "", pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(engineNo))
        {
            var pat = LikePat(engineNo);
            q = q.Where(x => EF.Functions.Like(x.EngineNo ?? "", pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(modelId)) q = q.Where(x => x.ModelID == modelId.Trim());
        if (!string.IsNullOrWhiteSpace(tradeMarkCode)) q = q.Where(x => x.TradeMarkCode == tradeMarkCode.Trim());
        if (!string.IsNullOrWhiteSpace(dealerCode)) q = q.Where(x => x.DealerCode == dealerCode.Trim());
        if (!string.IsNullOrWhiteSpace(salesCarId)) q = q.Where(x => x.SalesCarID == salesCarId.Trim());
        if (!string.IsNullOrWhiteSpace(insNo)) q = q.Where(x => x.InsNo == insNo.Trim());
        if (!string.IsNullOrWhiteSpace(isActive)) q = q.Where(x => x.IsActive == isActive.Trim());

        var list = await q.OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();
        var normPlate = NormPlate(plateNo);
        if (!string.IsNullOrWhiteSpace(normPlate))
            list = list.Where(x => NormPlate(x.Plate).Contains(normPlate, StringComparison.OrdinalIgnoreCase)).ToList();

        var total = list.Count;
        var pageCount = (int)Math.Ceiling(total / (double)pageSize);
        var paged = list.Skip(pageIndex * pageSize).Take(pageSize).Select(x => new
        {
            car = ProjectCar(x),
            cusName = x.Customer?.Name,
            cusPhone = x.Customer?.Mobile ?? x.Customer?.Phone,
            cusAddress = x.Customer?.Address
        }).Cast<object>().ToList();

        return new SerPagedData<object>(paged, pageIndex, pageSize, total, pageCount);
    }

    private static readonly Regex SpecialCharRegex = new(@"[<>{}\[\]$^~|;`\\]", RegexOptions.Compiled);
    private static readonly Regex PlateNoRegex = new(@"^[A-Za-z0-9\-\.\s]{4,20}$", RegexOptions.Compiled);
    private static readonly Regex NumericOnlyRegex = new(@"^[0-9]+$", RegexOptions.Compiled);

    private static SerApiResult<object>? ValidateCustomerInput(SerCustomerDto? dto, bool isUpdate)
    {
        string pfx = isUpdate ? "Ser_Customer_Update" : "Ser_Customer_Create";
        if (dto == null) return Fail(400, $"{pfx}_InvalidInput", "Dữ liệu đầu vào rỗng.");
        if (isUpdate && (dto.CusID is null or <= 0)) return Fail(400, $"{pfx}_CusIDEmpty", "Thiếu mã khách hàng.");
        if (string.IsNullOrWhiteSpace(dto.CusName)) return Fail(400, $"{pfx}_CusNameEmpty", "Cần tên khách hàng.");
        if (SpecialCharRegex.IsMatch(dto.CusName)) return Fail(400, $"{pfx}_InvalidSpecialCharacter", "Tên khách hàng chứa ký tự đặc biệt không hợp lệ.");
        if (string.IsNullOrWhiteSpace(dto.Sex)) return Fail(400, $"{pfx}_SexEmpty", "Cần giới tính (Sex).");
        if (string.IsNullOrWhiteSpace(dto.Address)) return Fail(400, $"{pfx}_AddressEmpty", "Cần địa chỉ (Address).");
        if (SpecialCharRegex.IsMatch(dto.Address)) return Fail(400, $"{pfx}_InvalidSpecialCharacter", "Địa chỉ chứa ký tự đặc biệt không hợp lệ.");
        if (string.IsNullOrWhiteSpace(dto.Mobile)) return Fail(400, $"{pfx}_MobileEmpty", "Cần số di động (Mobile).");
        if (string.IsNullOrWhiteSpace(dto.ProvinceCode)) return Fail(400, $"{pfx}_ProvinceCodeEmpty", "Cần mã Tỉnh/TP.");
        if (string.IsNullOrWhiteSpace(dto.DistrictCode)) return Fail(400, $"{pfx}_DistrictCodeEmpty", "Cần mã Quận/Huyện.");
        if (dto.DOB.HasValue && (dto.DOB.Value < new DateTime(1900, 1, 1) || dto.DOB.Value.Date > DateTime.Today))
            return Fail(400, $"{pfx}_DOB_IsOutOfRange", "Ngày sinh (DOB) không nằm trong khoảng hợp lệ (1900 đến hôm nay).");
        return null;
    }

    private static SerApiResult<object>? ValidateCarInput(SerCarDto? dto, bool isUpdate, out string flagPlate)
    {
        flagPlate = string.IsNullOrWhiteSpace(dto?.FlagPlateNo) ? "1" : dto!.FlagPlateNo!.Trim();
        string pfx = isUpdate ? "Ser_Car_Update" : "Ser_Car_Create";
        if (dto == null) return Fail(400, $"{pfx}_InvalidInput", "Dữ liệu xe rỗng.");
        if (isUpdate && (dto.CarID is null or <= 0)) return Fail(400, $"{pfx}_CarIDEmpty", "Thiếu mã xe.");
        if (dto.CusID is null or <= 0) return Fail(400, $"{pfx}_CusIDEmpty", "Thiếu mã khách hàng.");
        if (string.IsNullOrWhiteSpace(dto.TradeMarkCode)) return Fail(400, $"{pfx}_TradeMarkCodeEmpty", "Thiếu mã hiệu xe.");
        if (string.IsNullOrWhiteSpace(dto.ModelID)) return Fail(400, $"{pfx}_ModelIDEmpty", "Thiếu mã model.");
        if (string.IsNullOrWhiteSpace(dto.FrameNo)) return Fail(400, $"{pfx}_FrameNoEmpty", "Thiếu số khung VIN.");
        if (!string.IsNullOrWhiteSpace(dto.ColorCode) && dto.ColorCode.Trim().Length > 50)
            return Fail(400, $"{pfx}_ColorCodeMaxLength", "Mã màu vượt quá 50 ký tự.");
        if (!string.IsNullOrWhiteSpace(dto.EngineNo) && dto.EngineNo.Trim().Length > 50)
            return Fail(400, $"{pfx}_EngineNoMaxLength", "Số máy vượt quá 50 ký tự.");
        if (dto.ProductYear is < 0)
            return Fail(400, $"{pfx}_InvalidProductYear", "Năm sản xuất phải >= 0.");
        if (dto.CurrentKm is < 0)
            return Fail(400, $"{pfx}_InvalidCurrentKm", "Số Km hiện tại phải >= 0.");
        if (dto.DateBuyCar.HasValue && dto.WarrantyRegistrationDate.HasValue && dto.WarrantyRegistrationDate.Value.Date < dto.DateBuyCar.Value.Date)
            return Fail(400, $"{pfx}_InvalidWarrantyRegistrationDate", "Ngày đăng ký bảo hành phải >= ngày mua xe.");
        if (dto.InsStartDate.HasValue && dto.InsFinishedDate.HasValue && dto.InsFinishedDate.Value.Date < dto.InsStartDate.Value.Date)
            return Fail(400, $"{pfx}_InvalidInsFinishedDate", "Ngày hết hạn bảo hiểm phải >= ngày bắt đầu bảo hiểm.");
        if (!string.IsNullOrWhiteSpace(dto.InsContractNo) && !NumericOnlyRegex.IsMatch(dto.InsContractNo.Trim()))
            return Fail(400, $"{pfx}_InvalidInsContractNo", "Số hợp đồng bảo hiểm chỉ được chứa ký tự số.");
        if (flagPlate == "1")
        {
            if (string.IsNullOrWhiteSpace(dto.PlateNo))
                return Fail(400, $"{pfx}_PlateNoEmpty", "Xe có biển số (FlagPlateNo=1) bắt buộc nhập biển số.");
            if (!PlateNoRegex.IsMatch(dto.PlateNo.Trim()))
                return Fail(400, $"{pfx}_PlateNoInvalidCharacters", "Biển số xe chứa ký tự không hợp lệ.");
        }
        return null;
    }

    public async Task<SerApiResult<object>> GetByCusIdAsync(string? dealerCode, int cusId)
    {
        if (cusId <= 0) return Fail(400, "Ser_Customer_GetByCusIDDL_InvalidCusID", "Thiếu mã khách hàng.");
        var q = db.Customers.Include(c => c.Cars).Where(c => c.Id == cusId);
        if (!string.IsNullOrWhiteSpace(dealerCode)) q = q.Where(c => c.DealerCode == dealerCode.Trim());
        var c = await q.FirstOrDefaultAsync();
        if (c == null) return Fail(404, "Ser_Customer_GetByCusIDDL_NotFound", "Không tìm thấy khách hàng.");
        return Ok(ProjectCustomer(c));
    }

    public async Task<SerApiResult<object>> SaveForCusNormalAsync(SerCustomerDto dto, string actor)
    {
        if (dto == null) return Fail(400, "Ser_Customer_SaveForCusNormal_InvalidInput", "Dữ liệu đầu vào rỗng.");
        if (string.IsNullOrWhiteSpace(dto.CusName)) return Fail(400, "Ser_Customer_SaveForCusNormal_CusNameEmpty", "Cần tên khách hàng.");
        if (SpecialCharRegex.IsMatch(dto.CusName)) return Fail(400, "Ser_Customer_SaveForCusNormal_InvalidSpecialCharacter", "Tên khách hàng chứa ký tự đặc biệt.");
        if (string.IsNullOrWhiteSpace(dto.Sex)) return Fail(400, "Ser_Customer_SaveForCusNormal_SexEmpty", "Cần giới tính (Sex).");
        if (string.IsNullOrWhiteSpace(dto.Address)) return Fail(400, "Ser_Customer_SaveForCusNormal_AddressEmpty", "Cần địa chỉ (Address).");
        if (SpecialCharRegex.IsMatch(dto.Address)) return Fail(400, "Ser_Customer_SaveForCusNormal_InvalidSpecialCharacter", "Địa chỉ chứa ký tự đặc biệt.");
        if (string.IsNullOrWhiteSpace(dto.Mobile)) return Fail(400, "Ser_Customer_SaveForCusNormal_MobileEmpty", "Cần số di động (Mobile).");
        if (string.IsNullOrWhiteSpace(dto.IDCardNo)) return Fail(400, "Ser_Customer_SaveForCusNormal_IDCardNoEmpty", "Cần số CMND/CCCD.");

        dto.IsContact = "1";
        dto.IsActive = "1";
        dto.IsNormal = "1";

        if (dto.CusID is > 0)
        {
            var existing = await db.Customers.Include(x => x.Cars).FirstOrDefaultAsync(x => x.Id == dto.CusID.Value);
            if (existing == null) return Fail(404, "Ser_Customer_SaveForCusNormal_NotFound", "Không tìm thấy khách hàng.");
            ApplyCustomerFields(existing, dto, actor, isUpdate: true);
            await db.SaveChangesAsync();
            return Ok(ProjectCustomer(existing), "Đã cập nhật khách hàng vãng lai.");
        }
        else
        {
            var c = new Customer { Code = await OrgUnique.NextCustomerCodeAsync(db) };
            ApplyCustomerFields(c, dto, actor, isUpdate: false);
            db.Customers.Add(c);
            await db.SaveChangesAsync();
            return Ok(ProjectCustomer(c), "Đã tạo khách hàng vãng lai.");
        }
    }

    public async Task<SerApiResult<object>> CreateCustomerAsync(SerCustomerDto dto, string actor)
    {
        var err = ValidateCustomerInput(dto, isUpdate: false);
        if (err != null) return err;

        var c = new Customer { Code = await OrgUnique.NextCustomerCodeAsync(db) };
        ApplyCustomerFields(c, dto, actor, isUpdate: false);
        db.Customers.Add(c);
        await db.SaveChangesAsync();
        return Ok(ProjectCustomer(c), "Đã tạo khách hàng.");
    }

    public async Task<SerApiResult<object>> UpdateCustomerAsync(SerCustomerDto dto, string actor)
    {
        var err = ValidateCustomerInput(dto, isUpdate: true);
        if (err != null) return err;

        var c = await db.Customers.Include(x => x.Cars).FirstOrDefaultAsync(x => x.Id == dto.CusID!.Value);
        if (c == null) return Fail(404, "Ser_Customer_Update_NotFound", "Không tìm thấy khách hàng.");
        ApplyCustomerFields(c, dto, actor, isUpdate: true);
        await db.SaveChangesAsync();
        return Ok(ProjectCustomer(c), "Đã cập nhật khách hàng.");
    }

    public async Task<SerApiResult<object>> SetCustomerActiveAsync(int cusId, string isActive, string actor)
    {
        if (cusId <= 0) return Fail(400, "Ser_Customer_InvalidCusID", "Thiếu mã khách hàng.");
        var c = await db.Customers.FirstOrDefaultAsync(x => x.Id == cusId);
        if (c == null) return Fail(404, "Ser_Customer_NotFound", "Không tìm thấy khách hàng.");
        if (isActive != "1" && await db.ROs.AnyAsync(r => r.CustomerId == cusId && r.Status != ROStatus.Finished && r.Status != ROStatus.Rejected && r.Status != ROStatus.NotResponding))
            return Fail(400, "Ser_Customer_Inactive_ExistOpenRO", "Khách còn lệnh sửa chữa chưa kết thúc, không khóa được.");
        c.IsActive = isActive == "1" ? "1" : "0";
        c.LogLUDateTime = DateTime.Now;
        c.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { cusID = c.Id, isActive = c.IsActive }, c.IsActive == "1" ? "Đã kích hoạt khách hàng." : "Đã ngừng hoạt động khách hàng.");
    }

    public async Task<SerApiResult<object>> CreateCarAsync(SerCarDto dto, string actor)
    {
        var err = ValidateCarInput(dto, isUpdate: false, out var flagPlate);
        if (err != null) return err;

        var cus = await db.Customers.FirstOrDefaultAsync(x => x.Id == dto.CusID!.Value);
        if (cus == null) return Fail(404, "Ser_Car_Create_CusNotFound", "Không tìm thấy khách hàng.");

        var dealer = dto.DealerCode?.Trim() ?? cus.DealerCode ?? "VNN054";
        // Canonical SerCustomerController.cs:5619: FlagPlateNo='0' => DealerCode + FrameNo (KHÔNG có dấu '-')
        string plate = flagPlate == "0"
            ? $"{dealer}{dto.FrameNo!.Trim().ToUpperInvariant()}"
            : dto.PlateNo!.Trim();

        if (dealer != cus.DealerCode && cus.DealerCode != null)
            return Fail(400, "Ser_Car_Create_DealerNotMatch", "Xe phải thuộc cùng đại lý với khách hàng.");
        if (await OrgUnique.PlateTakenAsync(db, plate))
            return Fail(400, "Ser_Car_Create_DuplicatePlateNo", $"Biển số {plate} đã tồn tại.");
        if (await OrgUnique.VinTakenAsync(db, dto.FrameNo!))
            return Fail(400, "Ser_Car_Create_DuplicateFrameNo", $"Số khung {dto.FrameNo!.Trim()} đã thuộc xe khác.");

        var car = new Car
        {
            CustomerId = cus.Id,
            Plate = plate,
            FlagPlateNo = flagPlate,
            DealerCode = dealer
        };
        ApplyCarFields(car, dto, actor, isUpdate: false);
        db.Cars.Add(car);
        await db.SaveChangesAsync();
        return Ok(ProjectCar(car), "Đã thêm xe.");
    }

    public async Task<SerApiResult<object>> UpdateCarAsync(SerCarDto dto, string actor)
    {
        if (dto == null || dto.CarID is null or <= 0)
            return Fail(400, "Ser_Car_Update_InvalidCarID", "Thiếu mã xe.");

        var car = await db.Cars.FirstOrDefaultAsync(x => x.Id == dto.CarID.Value);
        if (car == null) return Fail(404, "Ser_Car_Update_NotFound", "Không tìm thấy xe.");

        if (string.IsNullOrWhiteSpace(dto.FlagPlateNo)) dto.FlagPlateNo = car.FlagPlateNo;
        var err = ValidateCarInput(dto, isUpdate: true, out var flagPlate);
        if (err != null) return err;
        var dealer = dto.DealerCode?.Trim() ?? car.DealerCode ?? "VNN054";
        // Canonical SerCustomerController.cs:6221: FlagPlateNo='0' => DealerCode + FrameNo (KHÔNG có dấu '-')
        string plate = flagPlate == "0"
            ? $"{dealer}{dto.FrameNo!.Trim().ToUpperInvariant()}"
            : dto.PlateNo!.Trim();

        // Chỉ chuyển xe sang khách có thật, cùng tổ chức (bộ lọc sẵn) và cùng đại lý.
        var owner = await db.Customers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == dto.CusID!.Value);
        if (owner == null) return Fail(404, "Ser_Car_Update_CusNotFound", "Không tìm thấy khách hàng.");
        if (owner.DealerCode != null && owner.DealerCode != dealer)
            return Fail(400, "Ser_Car_Update_DealerNotMatch", "Xe phải thuộc cùng đại lý với khách hàng.");
        if (await OrgUnique.PlateTakenAsync(db, plate, car.Id))
            return Fail(400, "Ser_Car_Update_DuplicatePlateNo", $"Biển số {plate} đã thuộc xe khác.");
        if (!string.Equals(car.Vin, dto.FrameNo!.Trim(), StringComparison.OrdinalIgnoreCase) && await OrgUnique.VinTakenAsync(db, dto.FrameNo, car.Id))
            return Fail(400, "Ser_Car_Update_DuplicateFrameNo", $"Số khung {dto.FrameNo.Trim()} đã thuộc xe khác.");

        if (dto.CurrentKm < car.CurrentKm)
            return Fail(400, "Ser_Car_Update_InvalidCurrentKm", $"Số km không được nhỏ hơn số đang ghi nhận ({car.CurrentKm:N0}).");
        car.CustomerId = dto.CusID!.Value;
        car.Plate = plate;
        car.FlagPlateNo = flagPlate;
        car.DealerCode = dealer;
        ApplyCarFields(car, dto, actor, isUpdate: true);
        await db.SaveChangesAsync();
        return Ok(ProjectCar(car), "Đã cập nhật xe.");
    }

    public async Task<SerApiResult<object>> DeleteCarAsync(int carId, int? cusId, string actor)
    {
        if (carId <= 0) return Fail(400, "Ser_Car_Delete_InvalidCarID", "Thiếu mã xe.");
        var car = await db.Cars.FirstOrDefaultAsync(x => x.Id == carId);
        if (car == null) return Fail(404, "Ser_Car_Delete_NotFound", "Không tìm thấy xe.");
        if (cusId is > 0 && car.CustomerId != cusId.Value)
            return Fail(400, "Ser_Car_Delete_CusIDNotMatch", "Xe không thuộc khách hàng này.");

        if (await db.ROs.AnyAsync(r => r.CarId == carId && r.Status != ROStatus.Finished && r.Status != ROStatus.Rejected && r.Status != ROStatus.NotResponding))
            return Fail(400, "Ser_Car_Delete_ExistOpenRO", "Xe còn lệnh sửa chữa chưa kết thúc, không xóa được.");
        var hasRo = await db.ROs.AnyAsync(r => r.CarId == carId);
        if (hasRo)
        {
            car.IsActive = "0";
            car.LogLUDateTime = DateTime.Now;
            car.LogLUBy = actor;
            await db.SaveChangesAsync();
            return Ok(new { carID = car.Id, isActive = car.IsActive, softDeleted = true }, "Xe đã phát sinh RO — đã chuyển sang ngừng hoạt động (IsActive=0).");
        }
        db.Cars.Remove(car);
        await db.SaveChangesAsync();
        return Ok(new { carID = carId, deleted = true }, "Đã xóa xe.");
    }

    public async Task<string> ExportCustomerCarCsvAsync(
        string? cusId, string? cusName, string? dealerCode, string? address, string? phone,
        string? plateNo, string? frameNo, string? engineNo, string? tradeMarkCode, string? modelId)
    {
        var sb = new StringBuilder();
        sb.AppendLine("CusID,DealerCode,CusName,Sex,Address,Mobile,Email,TaxCode,IDCardNo,ProvinceCode,DistrictCode,PlateNo,FrameNo,EngineNo,TradeMarkCode,ModelID,ModelName,ProductYear,ColorCode,CurrentKm,IsActive");
        for (var page = 0; ; page++)
        {
            var data = await SearchCustomerCarAsync(cusId, cusName, dealerCode, address, phone, plateNo, frameNo, engineNo, tradeMarkCode, modelId, null, null, null, false, page, 500);
            foreach (dynamic r in data.Items)
            sb.AppendLine(string.Join(",", new[]
            {
                Csv(r.cusID), Csv(r.dealerCode), Csv(r.cusName), Csv(r.sex), Csv(r.address), Csv(r.mobile),
                Csv(r.email), Csv(r.taxCode), Csv(r.idCardNo), Csv(r.provinceCode), Csv(r.districtCode),
                Csv(r.plateNo), Csv(r.frameNo), Csv(r.engineNo), Csv(r.tradeMarkCode), Csv(r.modelID),
                Csv(r.modelName), Csv(r.productYear), Csv(r.colorCode), Csv(r.currentKm), Csv(r.isActive)
            }));
            if (data.Items.Count < 500) break;
        }
        return sb.ToString();
    }

    public string ExportTemplateCsv()
        => "CusName,Sex,IsContact,ContName,ContSex,Address,Tel,Mobile,Email,TaxCode,IDCardNo,ProvinceCode,DistrictCode,CusTypeName,TradeMarkCode,ModelName,PlateNo,FrameNo,EngineNo,ProductYear,ColorCode\r\n"
         + "\"Nguyễn Văn Mẫu\",1,1,\"Nguyễn Văn Mẫu\",1,\"12 Láng Hạ, Hà Nội\",0243123456,0909123456,mau@demo.vn,0101234567,001090009999,01,006,\"Cá nhân\",HYUNDAI,\"Hyundai Accent 2024\",30K-999.99,RLHXXDEMO999,G4LC999999,2024,WHT\r\n";

    public async Task<SerApiResult<object>> ImportCustomersAsync(List<SerCustomerImportRowDto> rows, string actor)
    {
        if (rows == null || rows.Count == 0)
            return Fail(400, "Ser_Customer_Import_Empty", "Danh sách import rỗng.");

        int addedCus = 0, addedCar = 0;
        var errors = new List<object>();

        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            int rowNo = i + 1;
            var isContact = string.IsNullOrWhiteSpace(r.IsContact) ? "0" : r.IsContact.Trim();
            if (isContact is not ("0" or "1"))
            {
                errors.Add(new { row = rowNo, errorCode = "Ser_Customer_Import_InvalidIsContact", error = "IsContact chỉ nhận 0 hoặc 1." });
                continue;
            }
            if (string.IsNullOrWhiteSpace(r.CusName) || string.IsNullOrWhiteSpace(r.Sex)
                || string.IsNullOrWhiteSpace(r.Address) || string.IsNullOrWhiteSpace(r.Mobile)
                || string.IsNullOrWhiteSpace(r.PlateNo) || string.IsNullOrWhiteSpace(r.FrameNo)
                || string.IsNullOrWhiteSpace(r.TradeMarkCode) || string.IsNullOrWhiteSpace(r.ModelName))
            {
                errors.Add(new { row = rowNo, errorCode = "Ser_Customer_Import_MissingRequired", error = "Thiếu trường bắt buộc (CusName/Sex/Address/Mobile/TradeMarkCode/ModelName/PlateNo/FrameNo)." });
                continue;
            }

            var cus = await db.Customers.FirstOrDefaultAsync(c => c.Mobile == r.Mobile.Trim() || c.Phone == r.Mobile.Trim());
            if (cus == null)
            {
                cus = new Customer
                {
                    Code = await OrgUnique.NextCustomerCodeAsync(db),
                    Name = r.CusName.Trim(),
                    Sex = r.Sex.Trim(),
                    IsContact = isContact,
                    ContName = r.ContName,
                    ContSex = r.ContSex,
                    ContAddress = r.ContAddress,
                    ContTel = r.ContTel,
                    ContMobile = r.ContMobile,
                    Address = r.Address.Trim(),
                    Tel = r.Tel,
                    Mobile = r.Mobile.Trim(),
                    Phone = r.Mobile.Trim(),
                    Email = r.Email,
                    TaxCode = r.TaxCode,
                    IDCardNo = r.IDCardNo,
                    ProvinceCode = r.ProvinceCode ?? "01",
                    DistrictCode = r.DistrictCode ?? "001",
                    CusTypeName = r.CusTypeName ?? "Cá nhân",
                    DealerCode = r.DealerCode ?? "VNN054",
                    IsActive = "1",
                    CreatedBy = actor
                };
                db.Customers.Add(cus);
                await db.SaveChangesAsync();
                addedCus++;
            }

            if (await OrgUnique.PlateTakenAsync(db, r.PlateNo))
                errors.Add(new { row = rowNo, errorCode = "Ser_Customer_Import_DuplicatePlateNo", error = $"Biển số {r.PlateNo.Trim()} đã có, không thêm xe." });
            else if (await OrgUnique.VinTakenAsync(db, r.FrameNo))
                errors.Add(new { row = rowNo, errorCode = "Ser_Customer_Import_DuplicateFrameNo", error = $"Số khung {r.FrameNo.Trim()} đã có, không thêm xe." });
            else
            {
                db.Cars.Add(new Car
                {
                    CustomerId = cus.Id,
                    Plate = r.PlateNo.Trim(),
                    Vin = r.FrameNo.Trim(),
                    EngineNo = r.EngineNo,
                    TradeMarkCode = r.TradeMarkCode.Trim(),
                    Model = r.ModelName.Trim(),
                    ModelID = r.ModelID ?? r.ModelName.Trim(),
                    Year = r.ProductYear ?? DateTime.Now.Year,
                    Color = r.ColorCode,
                    DealerCode = cus.DealerCode,
                    FlagPlateNo = "1",
                    IsActive = "1",
                    CreatedBy = actor
                });
                await db.SaveChangesAsync();
                addedCar++;
            }
        }

        return Ok(new { total = rows.Count, addedCustomers = addedCus, addedCars = addedCar, errors });
    }

    public async Task<SerPagedData<object>> GetRoClaimHistoryAsync(
        string? callerDealerCode, string? checkInDate, string? dealerCode, string? status,
        string? frameNo, string? plateNo, string? quotationNo, string? cusName,
        bool includeParts, bool includeServices, int pageIndex, int pageSize)
    {
        pageIndex = Math.Max(0, pageIndex);
        pageSize = pageSize <= 0 ? 10 : Math.Min(pageSize, 500);

        var q = db.ROs.AsNoTracking().Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines.OrderBy(l => l.Id)).AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode)) q = q.Where(r => r.DealerCode == dealerCode.Trim());
        if (!string.IsNullOrWhiteSpace(checkInDate) && DateTime.TryParse(checkInDate, out var dt))
        {
            var d0 = dt.Date;
            var d1 = d0.AddDays(1);
            q = q.Where(r => (r.IntakeAt ?? r.CreatedAt) >= d0 && (r.IntakeAt ?? r.CreatedAt) < d1);
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = LikePat(frameNo);
            q = q.Where(r => EF.Functions.Like(r.FrameNo ?? r.Car.Vin ?? "", pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(cusName))
        {
            var pat = LikePat(cusName);
            q = q.Where(r => EF.Functions.Like(r.CusName ?? r.Customer.Name, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(quotationNo))
        {
            var clean = quotationNo.Trim();
            if (clean.StartsWith("BG-", StringComparison.OrdinalIgnoreCase)) clean = clean[3..];
            if (clean.StartsWith("LS-", StringComparison.OrdinalIgnoreCase)) clean = clean[3..];
            q = q.Where(r => r.Code == clean);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var codes = status.Split([',', '|', ';'], StringSplitOptions.RemoveEmptyEntries)
                .Select(SerRoStageCode.FromCode).Where(s => s.HasValue).Select(s => s!.Value).ToList();
            q = q.Where(r => codes.Contains(r.Status));
        }
        var normPlate = NormPlate(plateNo);
        var (list, total) = await q.OrderByDescending(r => r.IntakeAt ?? r.CreatedAt).ThenBy(r => r.Id)
            .PageAsync(pageIndex, pageSize, normPlate == "" ? null : p => p.Contains(normPlate, StringComparison.OrdinalIgnoreCase));
        var pageCount = (int)Math.Ceiling(total / (double)pageSize);
        var paged = list.Select(r =>
        {
            bool sameDealer = string.IsNullOrWhiteSpace(callerDealerCode) || string.Equals(r.DealerCode, callerDealerCode.Trim(), StringComparison.OrdinalIgnoreCase);
            return (object)new
            {
                roID = r.Id, roNo = r.Code, roRoNo = "BG-" + r.Code,
                normalizedRONo = sameDealer ? "LS-" + r.Code : "******",
                normalizedCreator = sameDealer ? r.CreatedBy : "******",
                dealerCode = r.DealerCode,
                plateNo = r.PlateNo ?? r.Car.Plate,
                frameNo = r.FrameNo ?? r.Car.Vin,
                cusName = r.CusName ?? r.Customer.Name,
                checkInDate = r.IntakeAt ?? r.CreatedAt,
                actualDeliveryDate = r.FinishedAt,
                status = SerRoStageCode.ToCode(r.Status),
                statusName = SerRoStageCode.StatusNameVi(r.Status),
                cusRequest = r.CustomerRequest,
                total = r.Total,
                totalAfterVat = r.TotalAfterVat,
                serviceItems = includeServices ? r.Lines.Where(l => l.Type == LineType.Labor).Select(l => new { l.Id, l.ItemCode, l.Name, l.UnitPrice, l.Factor, l.VAT, l.ExpenseType, l.Status, l.AfterVatAmount }).ToList() : null,
                partItems = includeParts ? r.Lines.Where(l => l.Type == LineType.Part).Select(l => new { l.Id, l.PartId, l.ItemCode, l.Name, l.Quantity, l.UnitPrice, l.Factor, l.VAT, l.ExpenseType, l.AfterVatAmount }).ToList() : null
            };
        }).ToList();

        return new SerPagedData<object>(paged, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetCusDebitDetailAsync(string? dealerCode, int cusId, int pageIndex, int pageSize)
    {
        if (cusId <= 0) return Fail(400, "SerCusDebitDetailGet_InvalidCusID", "Thiếu mã khách hàng.");
        var cus = await db.Customers.Include(c => c.Cars).FirstOrDefaultAsync(c => c.Id == cusId);
        if (cus == null) return Fail(404, "SerCusDebitDetailGet_CusNotFound", "Không tìm thấy khách hàng.");

        var dq = db.SerCusDebits.Where(d => d.CusId == cusId && d.DebitType == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode)) dq = dq.Where(d => d.DealerCode == dealerCode.Trim());
        var debits = await dq.OrderByDescending(d => d.DebitDate).AsNoTracking().ToListAsync();

        // Cùng phép tính với màn thu nợ (SerCusDebitPaymentService): nợ khách trừ phiếu thu nợ. Tiền thu tại quầy khi quyết toán không phải trả nợ.
        var pq = db.SerPayments.AsNoTracking().Include(p => p.Details).Where(p => p.CusID == cusId && p.PaymentType == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode)) pq = pq.Where(p => p.DealerCode == dealerCode.Trim());
        var payments = await pq.OrderByDescending(p => p.PayDate).ToListAsync();
        var paidByDebit = payments.SelectMany(p => p.Details).GroupBy(d => d.CusDebitID).ToDictionary(g => g.Key, g => g.Sum(d => d.PaymentDetailAmount));

        pageIndex = Math.Max(0, pageIndex);
        pageSize = pageSize <= 0 ? 10 : Math.Min(pageSize, 500);
        var pagedDebits = debits.Skip(pageIndex * pageSize).Take(pageSize).Select(d => new
        {
            cusDebitID = d.Id, dealerCode = d.DealerCode, cusID = d.CusId, roID = d.ROId,
            debitAmount = d.DebitAmount, paidAmount = paidByDebit.GetValueOrDefault(d.Id), debitDate = d.DebitDate, note = d.Note,
            insNo = d.InsNo, stockInID = d.StockInID, supplierID = d.SupplierID,
            debitType = d.DebitType, roNo = d.RONo, plateNo = d.PlateNo, stockInNo = d.StockInNo,
            createdDate = d.CreatedDate, createdBy = d.CreatedBy
        }).ToList();

        var sumDebit = debits.Sum(d => d.DebitAmount);
        var sumPaid = payments.Sum(p => p.PaymentAmount);
        return Ok(new
        {
            customer = new { cusID = cus.Id, cusName = cus.Name, address = cus.Address, contName = cus.ContName, plateNo = cus.Cars.FirstOrDefault()?.Plate },
            summary = new { debitAmount = sumDebit, paymentAmount = sumPaid, balance = sumDebit - sumPaid },
            debits = pagedDebits,
            payments = payments.Select(p => new { paymentID = p.Id, paymentNo = p.PaymentNo, paymentAmount = p.PaymentAmount, payDate = p.PayDate, note = p.Note }).ToList(),
            pageIndex, pageSize, itemCount = debits.Count, pageCount = (int)Math.Ceiling(debits.Count / (double)pageSize)
        });
    }

    private static void ApplyCustomerFields(Customer c, SerCustomerDto d, string actor, bool isUpdate)
    {
        // Partial-safe: khi isUpdate=true, mọi trường null trên DTO sẽ giữ nguyên giá trị cũ trong DB (chống wipe cột)
        c.Name = d.CusName!.Trim();
        if (!isUpdate && !string.IsNullOrWhiteSpace(d.DealerCode)) c.DealerCode = d.DealerCode.Trim();
        else c.DealerCode ??= "VNN054";
        if (d.Sex != null) c.Sex = d.Sex.Trim();
        if (d.Address != null) c.Address = d.Address.Trim();
        if (d.Tel != null) c.Tel = d.Tel.Trim();
        if (d.Mobile != null) c.Mobile = d.Mobile.Trim();
        c.Phone = d.Mobile?.Trim() ?? d.Tel?.Trim() ?? c.Phone;
        if (d.Fax != null) c.Fax = d.Fax.Trim();
        if (d.Email != null) c.Email = d.Email.Trim();
        if (d.Website != null) c.Website = d.Website.Trim();
        if (d.Bank != null) c.Bank = d.Bank.Trim();
        if (d.BankAccountNo != null) c.BankAccountNo = d.BankAccountNo.Trim();
        if (d.TaxCode != null) c.TaxCode = d.TaxCode.Trim();
        c.IsContact = string.IsNullOrWhiteSpace(d.IsContact) ? (c.IsContact ?? "0") : d.IsContact.Trim();
        if (d.Note != null) c.Note = d.Note.Trim();
        if (d.ContName != null) c.ContName = d.ContName.Trim();
        if (d.ContSex != null) c.ContSex = d.ContSex.Trim();
        if (d.ContAddress != null) c.ContAddress = d.ContAddress.Trim();
        if (d.ContTel != null) c.ContTel = d.ContTel.Trim();
        if (d.ContMobile != null) c.ContMobile = d.ContMobile.Trim();
        if (d.ContFax != null) c.ContFax = d.ContFax.Trim();
        if (d.ContEmail != null) c.ContEmail = d.ContEmail.Trim();
        if (d.CusTypeID != null) c.CusTypeID = d.CusTypeID.Trim();
        if (d.CusTypeName != null) c.CusTypeName = d.CusTypeName.Trim();
        if (d.OrgTypeID != null) c.OrgTypeID = d.OrgTypeID.Trim();
        if (d.CusPersonType != null) c.CusPersonType = d.CusPersonType.Trim();
        if (!string.IsNullOrWhiteSpace(d.IsActive)) c.IsActive = d.IsActive.Trim();
        if (d.DOB.HasValue) c.DOB = d.DOB;
        if (d.SalesCusID != null) c.SalesCusID = d.SalesCusID.Trim();
        if (d.ProvinceCode != null) c.ProvinceCode = d.ProvinceCode.Trim();
        if (d.ProvinceName != null) c.ProvinceName = d.ProvinceName.Trim();
        if (d.DistrictCode != null) c.DistrictCode = d.DistrictCode.Trim();
        if (d.DistrictName != null) c.DistrictName = d.DistrictName.Trim();
        if (d.IDCardNo != null) c.IDCardNo = d.IDCardNo.Trim();
        if (!string.IsNullOrWhiteSpace(d.IsNormal)) c.IsNormal = d.IsNormal.Trim();
        if (!isUpdate) { c.CreatedDate = DateTime.Now; c.CreatedBy = d.CreatedBy ?? actor; }
        c.LogLUDateTime = DateTime.Now;
        c.LogLUBy = actor;
    }

    private static void ApplyCarFields(Car car, SerCarDto d, string actor, bool isUpdate)
    {
        // Partial-safe: giữ nguyên cụm Bảo hành/Bảo hiểm/Ghi chú khi Update không truyền
        if (d.FrameNo != null) car.Vin = d.FrameNo.Trim();
        if (d.EngineNo != null) car.EngineNo = d.EngineNo.Trim();
        if (d.ModelID != null) car.ModelID = d.ModelID.Trim();
        if (d.ModelCode != null) car.ModelCode = d.ModelCode.Trim();
        if (!string.IsNullOrWhiteSpace(d.ModelName)) car.Model = d.ModelName.Trim();
        else if (!isUpdate && !string.IsNullOrWhiteSpace(d.ModelID)) car.Model = d.ModelID.Trim();
        car.Year = d.ProductYear ?? (car.Year == 0 ? DateTime.Now.Year : car.Year);
        if (d.ColorCode != null) car.Color = d.ColorCode.Trim();
        car.CurrentKm = d.CurrentKm ?? car.CurrentKm;
        if (d.TradeMarkCode != null) car.TradeMarkCode = d.TradeMarkCode.Trim();
        if (d.TradeMarkName != null) car.TradeMarkName = d.TradeMarkName.Trim();
        if (d.Note != null) car.Note = d.Note.Trim();
        if (d.WarrantyRegistrationDate.HasValue) car.WarrantyRegistrationDate = d.WarrantyRegistrationDate;
        if (d.WarrantyExpiresDate.HasValue) car.WarrantyExpiresDate = d.WarrantyExpiresDate;
        if (d.CusConfirmedWarrantyDate.HasValue) car.CusConfirmedWarrantyDate = d.CusConfirmedWarrantyDate;
        if (d.WarrantyKM.HasValue) car.WarrantyKM = d.WarrantyKM;
        if (d.DateBuyCar.HasValue) car.DateBuyCar = d.DateBuyCar;
        if (d.SalesCarID != null) car.SalesCarID = d.SalesCarID.Trim();
        if (d.InsNo != null) car.InsNo = d.InsNo.Trim();
        if (d.InsName != null) car.InsName = d.InsName.Trim();
        if (d.InsAddress != null) car.InsAddress = d.InsAddress.Trim();
        if (d.InsPhone != null) car.InsPhone = d.InsPhone.Trim();
        if (d.InsTaxCode != null) car.InsTaxCode = d.InsTaxCode.Trim();
        if (d.InsStartDate.HasValue) car.InsStartDate = d.InsStartDate;
        if (d.InsFinishedDate.HasValue) car.InsFinishedDate = d.InsFinishedDate;
        if (d.InsContractNo != null) car.InsContractNo = d.InsContractNo.Trim();
        if (!string.IsNullOrWhiteSpace(d.IsActive)) car.IsActive = d.IsActive.Trim();
        if (d.MemberCarID != null) car.MemberCarID = d.MemberCarID.Trim();
        if (d.BatteryNo != null) car.BatteryNo = d.BatteryNo.Trim();
        if (d.SerialNo != null) car.SerialNo = d.SerialNo.Trim();
        if (d.CurrentServiceDate.HasValue) car.CurrentServiceDate = d.CurrentServiceDate;
        if (d.PlateColorCode != null) car.PlateColorCode = d.PlateColorCode.Trim();
        if (!isUpdate) { car.CreatedDate = DateTime.Now; car.CreatedBy = d.CreatedBy ?? actor; }
        car.LogLUDateTime = DateTime.Now;
        car.LogLUBy = actor;
    }

    private static string Csv(object? v)
    {
        var s = v?.ToString() ?? "";
        if (s.Contains(',') || s.Contains('"') || s.Contains('\n'))
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }
}
