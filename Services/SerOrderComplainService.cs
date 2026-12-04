using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerOrderComplainDto
{
    public string? OrderComplainNo { get; set; }
    public string? DealerCode { get; set; }
    public string? DealerName { get; set; }
    public string? OrderComplainType { get; set; }
    public string? PartCode { get; set; }
    public string? VieName { get; set; }
    public decimal? Quantity { get; set; }
    public string? VINCode { get; set; }
    public string? Description { get; set; }
    public string? RequestOrderNo { get; set; }
    public string? OrderNo { get; set; }
    public string? TransportUnit { get; set; }
    public DateTime? DeliveryDateTime { get; set; }
    public string? DeliveryBy { get; set; }
    public string? DeliveryLocation { get; set; }
    public string? ReceiveBy { get; set; }
    public DateTime? AssembleDateTime { get; set; }
    public string? AssembleBy { get; set; }
}

public class SerOrderComplainAttachDto
{
    public string? OrderComplainImageType { get; set; }
    public string? ImageName { get; set; }
    public string? ImagePath { get; set; }
}

public class SerOrderComplainRqDto
{
    public SerOrderComplainDto? Ser_OrderComplain { get; set; }
    public List<SerOrderComplainAttachDto>? Lst_Ser_OrderComplainAttachFile { get; set; }
}

public interface ISerOrderComplainService
{
    Task<string> GetOrderComplainNoAsync(string? dealerCode);
    Task<object> GetMetaAsync();
    Task<SerApiResult<object>> GetPartCodeAsync(string? partCode);
    Task<SerPagedData<object>> SearchAsync(
        string? orderComplainNo, string? orderComplainType, string? dmsStatus, string? tstStatus,
        string? partCode, string? requestOrderNo, string? dealerCode,
        DateTime? createFrom, DateTime? createTo, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByNoAsync(string orderComplainNo);
    Task<SerApiResult<object>> CreateDLAsync(SerOrderComplainRqDto? rq, string actor);
    Task<SerApiResult<object>> UpdateDLAsync(SerOrderComplainRqDto? rq, string actor);
    Task<SerApiResult<object>> DeleteDLAsync(string orderComplainNo);
    Task<SerApiResult<object>> SendTstDLAsync(string orderComplainNo, string actor);
    Task<string> BuildExportCsvAsync(string? orderComplainNo, string? orderComplainType, string? dmsStatus, string? partCode, string? dealerCode);
}

/// <summary>
/// Port 1:1 SerOrderComplainController.cs (18 actions) — Ser_OrderComplain &amp; Ser_OrderComplainAttachFile.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerOrderComplainController.cs
/// </summary>
public class SerOrderComplainService(AppDbContext db) : ISerOrderComplainService
{
    private static SerApiResult<object> Fail(int status, string errCode, string msg)
        => new(false, status, errCode, msg, null);

    private static SerApiResult<object> Ok(object data, string? msg = null)
        => new(true, 200, "0", msg, data);

    public async Task<string> GetOrderComplainNoAsync(string? dealerCode)
    {
        var dlr = string.IsNullOrWhiteSpace(dealerCode) ? "VNN054" : dealerCode.Trim().ToUpperInvariant();
        var day = DateTime.Now.ToString("yyMMdd", CultureInfo.InvariantCulture);
        var prefix = $"KN-{dlr}-{day}-";
        var existing = await db.SerOrderComplains.Where(x => x.OrderComplainNo.StartsWith(prefix)).Select(x => x.OrderComplainNo).ToListAsync();
        int maxIdx = 0;
        foreach (var no in existing)
        {
            if (no.Length >= prefix.Length + 3 && int.TryParse(no[^3..], out var idx) && idx > maxIdx)
                maxIdx = idx;
        }
        return $"{prefix}{(maxIdx + 1):D3}";
    }

    public async Task<object> GetMetaAsync()
    {
        var complainTypes = await db.MstOrderComplainTypes.AsNoTracking().Where(x => x.FlagActive == "1").OrderBy(x => x.OrderComplainType).ToListAsync();
        var imageTypes = await db.MstOrderComplainImageTypes.AsNoTracking().Where(x => x.FlagActive == "1").OrderBy(x => x.OrderComplainImageType).ToListAsync();
        return new { complainTypes, imageTypes };
    }

    public async Task<SerApiResult<object>> GetPartCodeAsync(string? partCode)
    {
        if (string.IsNullOrWhiteSpace(partCode))
            return Fail(400, "ErrCarSv.Ser_OrderComplain_Save_InvalidPartCode", "Mã vật tư không hợp lệ.");
        var code = partCode.Trim().ToUpperInvariant();
        var part = await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Code == code);
        if (part == null) return Fail(404, "ErrCarSv.Ser_PartCode_NotFound", $"Không tìm thấy phụ tùng '{code}'.");
        return Ok(new { partID = part.Id, partCode = part.Code, vieName = part.Name, unit = part.Unit });
    }

    public async Task<SerPagedData<object>> SearchAsync(
        string? orderComplainNo, string? orderComplainType, string? dmsStatus, string? tstStatus,
        string? partCode, string? requestOrderNo, string? dealerCode,
        DateTime? createFrom, DateTime? createTo, int pageIndex, int pageSize)
    {
        if (pageIndex < 0) pageIndex = 0;
        if (pageSize <= 0) pageSize = 10;

        var q = db.SerOrderComplains.AsNoTracking().Include(x => x.AttachFiles).AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var d = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == d);
        }
        if (!string.IsNullOrWhiteSpace(orderComplainNo))
        {
            var no = orderComplainNo.Trim();
            q = q.Where(x => x.OrderComplainNo == no || EF.Functions.Like(x.OrderComplainNo, $"%{no}%"));
        }
        if (!string.IsNullOrWhiteSpace(orderComplainType))
        {
            var tp = orderComplainType.Trim();
            q = q.Where(x => x.OrderComplainType == tp);
        }
        if (!string.IsNullOrWhiteSpace(dmsStatus))
        {
            var st = dmsStatus.Trim();
            q = q.Where(x => x.DMSOrderComplainStatus == st);
        }
        if (!string.IsNullOrWhiteSpace(tstStatus))
        {
            var tst = tstStatus.Trim();
            q = q.Where(x => x.TSTOrderComplainStatus == tst);
        }
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pc = partCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.PartCode == pc || EF.Functions.Like(x.PartCode, $"%{pc}%"));
        }
        if (!string.IsNullOrWhiteSpace(requestOrderNo))
        {
            var ro = requestOrderNo.Trim();
            q = q.Where(x => x.RequestOrderNo == ro || (x.RequestOrderNo != null && EF.Functions.Like(x.RequestOrderNo, $"%{ro}%")));
        }
        if (createFrom.HasValue) q = q.Where(x => x.CreateDTime >= createFrom.Value.Date);
        if (createTo.HasValue) q = q.Where(x => x.CreateDTime <= createTo.Value.Date.AddDays(1).AddSeconds(-1));

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items.Select(x => ProjectComplain(x, false)).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByNoAsync(string orderComplainNo)
    {
        var no = (orderComplainNo ?? "").Trim();
        var item = await db.SerOrderComplains.AsNoTracking().Include(x => x.AttachFiles).FirstOrDefaultAsync(x => x.OrderComplainNo == no);
        if (item == null) return Fail(404, "ErrCarSv.Ser_OrderComplain_CheckDB_OrderComplainNotFound", "Không tìm thấy khiếu nại đơn hàng.");
        return Ok(new { ser_OrderComplain = ProjectComplain(item, true), lst_Ser_OrderComplainAttachFile = item.AttachFiles.Select(ProjectAttach).ToList() });
    }

    public async Task<SerApiResult<object>> CreateDLAsync(SerOrderComplainRqDto? rq, string actor)
    {
        var dto = rq?.Ser_OrderComplain;
        if (dto == null) return Fail(400, "ErrCarSv.Ser_OrderComplain_Save_DL", "Dữ liệu khiếu nại đơn hàng không hợp lệ.");

        var err = ValidateStringLengths(dto);
        if (err != null) return err;

        var dlr = string.IsNullOrWhiteSpace(dto.DealerCode) ? "VNN054" : dto.DealerCode.Trim();
        var no = string.IsNullOrWhiteSpace(dto.OrderComplainNo) ? await GetOrderComplainNoAsync(dlr) : dto.OrderComplainNo.Trim().ToUpperInvariant();
        if (await db.SerOrderComplains.AnyAsync(x => x.OrderComplainNo == no))
            return Fail(400, "ErrCarSv.Ser_OrderComplain_CheckDB_OrderComplainExist", $"Số khiếu nại '{no}' đã tồn tại.");

        var partCode = (dto.PartCode ?? "").Trim().ToUpperInvariant();
        var part = await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Code == partCode);
        if (part == null) return Fail(400, "ErrCarSv.Ser_OrderComplain_Save_InvalidPartCode", $"Mã vật tư '{dto.PartCode}' không tồn tại.");
        if (!dto.Quantity.HasValue || dto.Quantity.Value <= 0)
            return Fail(400, "ErrCarSv.Ser_OrderComplain_Save_InvalidQuantity", "Số lượng khiếu nại phải > 0.");

        var type = await db.MstOrderComplainTypes.AsNoTracking().FirstOrDefaultAsync(t => t.OrderComplainType == (dto.OrderComplainType ?? "THIEU").Trim());
        var attaches = await BuildAttachmentsAsync(rq?.Lst_Ser_OrderComplainAttachFile, no);

        var entity = new SerOrderComplain
        {
            OrderComplainNo = no,
            DealerCode = dlr,
            DealerName = dto.DealerName ?? $"Đại lý {dlr}",
            OrderComplainType = type?.OrderComplainType ?? (dto.OrderComplainType ?? "THIEU").Trim(),
            OrderComplainTypeName = type?.OrderComplainTypeName ?? dto.OrderComplainType,
            PartCode = part.Code,
            VieName = dto.VieName ?? part.Name,
            Quantity = dto.Quantity.Value,
            VINCode = dto.VINCode,
            Description = dto.Description,
            RequestOrderNo = dto.RequestOrderNo,
            OrderNo = dto.OrderNo,
            TransportUnit = dto.TransportUnit,
            DeliveryDateTime = dto.DeliveryDateTime,
            DeliveryBy = dto.DeliveryBy,
            DeliveryLocation = dto.DeliveryLocation,
            ReceiveBy = dto.ReceiveBy,
            AssembleDateTime = dto.AssembleDateTime,
            AssembleBy = dto.AssembleBy,
            CreateDTime = DateTime.Now,
            CreateBy = actor,
            DMSOrderComplainStatus = SerOrderComplainDmsStatusCode.Pending,
            LogLUDTime = DateTime.Now,
            LogLUBy = actor,
            AttachFiles = attaches
        };

        db.SerOrderComplains.Add(entity);
        await db.SaveChangesAsync();
        return Ok(ProjectComplain(entity, true), "Tạo khiếu nại đơn hàng thành công.");
    }

    public async Task<SerApiResult<object>> UpdateDLAsync(SerOrderComplainRqDto? rq, string actor)
    {
        var dto = rq?.Ser_OrderComplain;
        if (dto == null || string.IsNullOrWhiteSpace(dto.OrderComplainNo))
            return Fail(400, "ErrCarSv.Ser_OrderComplain_Save_DL", "Thiếu OrderComplainNo.");

        var err = ValidateStringLengths(dto);
        if (err != null) return err;

        var no = dto.OrderComplainNo.Trim();
        var entity = await db.SerOrderComplains.Include(x => x.AttachFiles).FirstOrDefaultAsync(x => x.OrderComplainNo == no);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_OrderComplain_CheckDB_OrderComplainNotFound", "Không tìm thấy khiếu nại đơn hàng.");
        if (entity.DMSOrderComplainStatus != SerOrderComplainDmsStatusCode.Pending)
            return Fail(400, "ErrCarSv.Ser_OrderComplain_Save_InvalidDMSOrderComplainStatus", "Chỉ được sửa khiếu nại ở trạng thái Mới tạo (P).");

        if (!string.IsNullOrWhiteSpace(dto.OrderComplainType))
        {
            var type = await db.MstOrderComplainTypes.AsNoTracking().FirstOrDefaultAsync(t => t.OrderComplainType == dto.OrderComplainType.Trim());
            entity.OrderComplainType = dto.OrderComplainType.Trim();
            if (type != null) entity.OrderComplainTypeName = type.OrderComplainTypeName;
        }
        if (!string.IsNullOrWhiteSpace(dto.PartCode))
        {
            var pc = dto.PartCode.Trim().ToUpperInvariant();
            var part = await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Code == pc);
            if (part == null) return Fail(400, "ErrCarSv.Ser_OrderComplain_Save_InvalidPartCode", $"Mã vật tư '{pc}' không tồn tại.");
            entity.PartCode = part.Code;
            entity.VieName = dto.VieName ?? part.Name;
        }
        if (dto.Quantity.HasValue)
        {
            if (dto.Quantity.Value <= 0) return Fail(400, "ErrCarSv.Ser_OrderComplain_Save_InvalidQuantity", "Số lượng khiếu nại phải > 0.");
            entity.Quantity = dto.Quantity.Value;
        }
        if (dto.VINCode != null) entity.VINCode = dto.VINCode;
        if (dto.Description != null) entity.Description = dto.Description;
        if (dto.RequestOrderNo != null) entity.RequestOrderNo = dto.RequestOrderNo;
        if (dto.OrderNo != null) entity.OrderNo = dto.OrderNo;
        if (dto.TransportUnit != null) entity.TransportUnit = dto.TransportUnit;
        if (dto.DeliveryDateTime.HasValue) entity.DeliveryDateTime = dto.DeliveryDateTime;
        if (dto.DeliveryBy != null) entity.DeliveryBy = dto.DeliveryBy;
        if (dto.DeliveryLocation != null) entity.DeliveryLocation = dto.DeliveryLocation;
        if (dto.ReceiveBy != null) entity.ReceiveBy = dto.ReceiveBy;
        if (dto.AssembleDateTime.HasValue) entity.AssembleDateTime = dto.AssembleDateTime;
        if (dto.AssembleBy != null) entity.AssembleBy = dto.AssembleBy;

        if (rq?.Lst_Ser_OrderComplainAttachFile != null)
        {
            db.SerOrderComplainAttachFiles.RemoveRange(entity.AttachFiles);
            entity.AttachFiles = await BuildAttachmentsAsync(rq.Lst_Ser_OrderComplainAttachFile, entity.OrderComplainNo);
        }

        entity.LogLUDTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectComplain(entity, true), "Cập nhật khiếu nại đơn hàng thành công.");
    }

    public async Task<SerApiResult<object>> DeleteDLAsync(string orderComplainNo)
    {
        var no = (orderComplainNo ?? "").Trim();
        var entity = await db.SerOrderComplains.Include(x => x.AttachFiles).FirstOrDefaultAsync(x => x.OrderComplainNo == no);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_OrderComplain_CheckDB_OrderComplainNotFound", "Không tìm thấy khiếu nại đơn hàng.");
        if (entity.DMSOrderComplainStatus != SerOrderComplainDmsStatusCode.Pending)
            return Fail(400, "ErrCarSv.Ser_OrderComplain_CheckDB_DMSOrderComplainStatusNotMatch", "Chỉ được xóa khiếu nại ở trạng thái Mới tạo (P).");

        db.SerOrderComplains.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { orderComplainNo = no }, "Đã xóa khiếu nại đơn hàng.");
    }

    public async Task<SerApiResult<object>> SendTstDLAsync(string orderComplainNo, string actor)
    {
        var no = (orderComplainNo ?? "").Trim();
        var entity = await db.SerOrderComplains.Include(x => x.AttachFiles).FirstOrDefaultAsync(x => x.OrderComplainNo == no);
        if (entity == null) return Fail(404, "ErrCarSv.Ser_OrderComplain_CheckDB_OrderComplainNotFound", "Không tìm thấy khiếu nại đơn hàng.");
        if (entity.DMSOrderComplainStatus != SerOrderComplainDmsStatusCode.Pending)
            return Fail(400, "ErrCarSv.Ser_OrderComplain_CheckDB_DMSOrderComplainStatusNotMatch", "Khiếu nại đã được gửi trước đó.");
        if (string.IsNullOrWhiteSpace(entity.RequestOrderNo))
            return Fail(400, "ErrCarSv.Ser_OrderComplain_SentTST_InvalidRequestOrderNo", "Số yêu cầu giao hàng (RequestOrderNo) không được trống khi gửi TST.");

        entity.DMSOrderComplainStatus = SerOrderComplainDmsStatusCode.Approved;
        entity.TSTOrderComplainStatus = SerOrderComplainTstStatusCode.Processing;
        entity.TSTOrderComplainNo = $"TST-{entity.OrderComplainNo}";
        entity.TSTLUDTime = DateTime.Now;
        entity.LogLUDTime = DateTime.Now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(ProjectComplain(entity, true), "Đã gửi khiếu nại đơn hàng lên TST.");
    }

    public async Task<string> BuildExportCsvAsync(string? orderComplainNo, string? orderComplainType, string? dmsStatus, string? partCode, string? dealerCode)
    {
        var paged = await SearchAsync(orderComplainNo, orderComplainType, dmsStatus, null, partCode, null, dealerCode, null, null, 0, 5000);
        var sb = new StringBuilder();
        sb.AppendLine("OrderComplainNo,TSTOrderComplainNo,OrderComplainTypeName,PartCode,VieName,Quantity,VINCode,RequestOrderNo,DMSOrderComplainStatusName,TSTOrderComplainStatusName,CreateDTime");
        foreach (dynamic item in paged.Items)
            sb.AppendLine($"\"{item.orderComplainNo}\",\"{item.tstOrderComplainNo}\",\"{item.orderComplainTypeName}\",\"{item.partCode}\",\"{item.vieName}\",{item.quantity},\"{item.vinCode}\",\"{item.requestOrderNo}\",\"{item.dmsOrderComplainStatusName}\",\"{item.tstOrderComplainStatusName}\",{item.createDTime:yyyy-MM-dd HH:mm:ss}");
        return sb.ToString();
    }

    private static SerApiResult<object>? ValidateStringLengths(SerOrderComplainDto dto)
    {
        if (!string.IsNullOrEmpty(dto.TransportUnit) && dto.TransportUnit.Length > 50)
            return Fail(400, "ErridNCarService.Ser_OrderComplain_CreateDL_InvalidTransportUnit", "Đơn vị vận tải vượt quá 50 ký tự.");
        if (!string.IsNullOrEmpty(dto.DeliveryBy) && dto.DeliveryBy.Length > 50)
            return Fail(400, "ErridNCarService.Ser_OrderComplain_CreateDL_InvalidDeliveryBy", "Người giao nhận vượt quá 50 ký tự.");
        if (!string.IsNullOrEmpty(dto.DeliveryLocation) && dto.DeliveryLocation.Length > 200)
            return Fail(400, "ErridNCarService.Ser_OrderComplain_CreateDL_InvalidDeliveryLocation", "Địa chỉ giao hàng vượt quá 200 ký tự.");
        if (!string.IsNullOrEmpty(dto.ReceiveBy) && dto.ReceiveBy.Length > 50)
            return Fail(400, "ErridNCarService.Ser_OrderComplain_CreateDL_InvalidReceiveBy", "Người nhận hàng vượt quá 50 ký tự.");
        return null;
    }

    private async Task<List<SerOrderComplainAttachFile>> BuildAttachmentsAsync(List<SerOrderComplainAttachDto>? list, string complainNo)
    {
        var result = new List<SerOrderComplainAttachFile>();
        if (list == null || list.Count == 0) return result;
        var imgTypes = await db.MstOrderComplainImageTypes.AsNoTracking().ToDictionaryAsync(x => x.OrderComplainImageType, x => x.OrderComplainImageName);
        foreach (var f in list)
        {
            if (string.IsNullOrWhiteSpace(f.ImageName)) continue;
            var tp = (f.OrderComplainImageType ?? "IMG_BOX").Trim();
            imgTypes.TryGetValue(tp, out var tpName);
            result.Add(new SerOrderComplainAttachFile
            {
                OrderComplainNo = complainNo,
                OrderComplainImageType = tp,
                OrderComplainImageName = tpName ?? tp,
                ImageName = f.ImageName.Trim(),
                ImagePath = string.IsNullOrWhiteSpace(f.ImagePath) ? $"/uploads/ordercomplain/{f.ImageName.Trim()}" : f.ImagePath.Trim()
            });
        }
        return result;
    }

    private static object ProjectComplain(SerOrderComplain x, bool includeFiles) => new
    {
        id = x.Id,
        orderComplainNo = x.OrderComplainNo,
        dealerCode = x.DealerCode,
        dealerName = x.DealerName,
        orderComplainType = x.OrderComplainType,
        orderComplainTypeName = x.OrderComplainTypeName,
        partCode = x.PartCode,
        vieName = x.VieName,
        quantity = x.Quantity,
        vinCode = x.VINCode,
        description = x.Description,
        requestOrderNo = x.RequestOrderNo,
        orderNo = x.OrderNo,
        tstOrderComplainNo = x.TSTOrderComplainNo,
        tstEmployeeCode = x.TSTEmployeeCode,
        tstSolution = x.TSTSolution,
        tstId = x.TSTID,
        tstLUDTime = x.TSTLUDTime,
        transportUnit = x.TransportUnit,
        deliveryDateTime = x.DeliveryDateTime,
        deliveryBy = x.DeliveryBy,
        deliveryLocation = x.DeliveryLocation,
        receiveBy = x.ReceiveBy,
        assembleDateTime = x.AssembleDateTime,
        assembleBy = x.AssembleBy,
        createDTime = x.CreateDTime,
        createBy = x.CreateBy,
        dmsOrderComplainStatus = x.DMSOrderComplainStatus,
        dmsOrderComplainStatusName = x.DMSOrderComplainStatusName,
        tstOrderComplainStatus = x.TSTOrderComplainStatus,
        tstOrderComplainStatusName = x.TSTOrderComplainStatusName,
        logLUDTime = x.LogLUDTime,
        logLUBy = x.LogLUBy,
        attachCount = x.AttachFiles.Count,
        attachFiles = includeFiles ? x.AttachFiles.Select(ProjectAttach).ToList() : null
    };

    private static object ProjectAttach(SerOrderComplainAttachFile f) => new
    {
        id = f.Id,
        orderComplainNo = f.OrderComplainNo,
        orderComplainImageType = f.OrderComplainImageType,
        orderComplainImageName = f.OrderComplainImageName,
        imageName = f.ImageName,
        imagePath = f.ImagePath
    };
}
