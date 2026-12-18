using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class DlrMstDealerContractFormPrintSaveDto
{
    public string? TempPrint { get; set; }
    public string? DealerCode { get; set; }
    public string? TempPrintType { get; set; }
    public string? TempPrintName { get; set; }
    public string? TempPrintBody { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? FileName { get; set; }
}

public class MstTempPrintGroupSaveDto
{
    public string? TempPrintType { get; set; }
    public string? DealerCode { get; set; }
    public string? TempGrpPrintBody { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? LinkPDF { get; set; }
    public string? TempPrint { get; set; }
    public string? FileName { get; set; }
}

public interface IDlrMstDealerContractFormPrintService
{
    Task<SerPagedData<object>> GetAllPrintTypeAsync();
    Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? tempPrintType, string? flagActive, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetTempPrintAsync(string? tempPrintType, string? dealerCode);
    Task<SerApiResult<object>> SaveAsync(DlrMstDealerContractFormPrintSaveDto? rq, string actor);
    Task<SerApiResult<object>> CreateTempPrintGroupAsync(MstTempPrintGroupSaveDto? rq, string actor);
}

/// <summary>
/// Port 1:1 DlrMstDealerContractFormPrintController.cs (4 actions) — Mst_TempPrintType, Mst_TempPrintGroup, Dlr_Mst_DealerContractFormPrint.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\DlrMstDealerContractFormPrintController.cs
/// </summary>
public class DlrMstDealerContractFormPrintService(AppDbContext db) : IDlrMstDealerContractFormPrintService
{
    public async Task<SerPagedData<object>> GetAllPrintTypeAsync()
    {
        var rows = await db.MstTempPrintTypes.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.TempPrintType)
            .ToListAsync();

        var items = rows.Select(x => (object)new
        {
            x.Id,
            x.TempPrintType,
            x.DealerCode,
            x.TempPrintName,
            x.Remark,
            x.FlagActive,
            x.LogLUDTimeUTC,
            x.LogLUBy
        }).ToList();

        return new SerPagedData<object>(items, 0, items.Count, items.Count, items.Count > 0 ? 1 : 0);
    }

    public async Task<SerPagedData<object>> SearchAsync(string? dealerCode, string? tempPrintType, string? flagActive, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.DlrMstDealerContractFormPrints.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(tempPrintType))
        {
            var tpt = tempPrintType.Trim();
            q = q.Where(x => x.TempPrintType == tpt);
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.LogLUDTimeUTC ?? x.CreateDTimeUTC)
            .ThenBy(x => x.TempPrint)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var items = rows.Select(x => (object)new
        {
            x.Id,
            x.TempPrint,
            x.DealerCode,
            x.TempPrintType,
            x.TempPrintName,
            x.TempPrintBody,
            x.CreateDTimeUTC,
            x.CreateBy,
            x.Remark,
            x.FlagActive,
            x.LogLUDTimeUTC,
            x.LogLUBy
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetTempPrintAsync(string? tempPrintType, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(tempPrintType))
        {
            return new(true, 200, "0", "OK", new
            {
                LinkPDF = "",
                TempGrpPrintBody = "",
                TempPrint = ""
            });
        }

        var tpt = tempPrintType.Trim();
        var q = db.DlrMstDealerContractFormPrints.AsNoTracking()
            .Where(x => x.TempPrintType == tpt && x.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }

        var dlrForm = await q.OrderByDescending(x => x.LogLUDTimeUTC ?? x.CreateDTimeUTC).FirstOrDefaultAsync();
        if (dlrForm != null)
        {
            return new(true, 200, "0", "OK", new
            {
                LinkPDF = $"/api/v1/dlr-mst-dealer-contract-form-print/preview/{Uri.EscapeDataString(dlrForm.TempPrint)}#toolbar=0",
                TempGrpPrintBody = dlrForm.TempPrintBody ?? "",
                dlrForm.TempPrint,
                dlrForm.DealerCode,
                dlrForm.TempPrintType,
                dlrForm.TempPrintName,
                dlrForm.Remark,
                dlrForm.FlagActive
            });
        }

        var seqTempPrint = $"TP-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}";
        var grp = await db.MstTempPrintGroups.AsNoTracking()
            .Where(x => x.TempPrintType == tpt && x.FlagActive == "1")
            .OrderByDescending(x => x.LogLUDTimeUTC)
            .FirstOrDefaultAsync();

        return new(true, 200, "0", "OK", new
        {
            LinkPDF = grp?.LinkPDF != null ? $"{grp.LinkPDF}#toolbar=0" : "",
            TempGrpPrintBody = grp?.TempGrpPrintBody ?? "",
            TempPrint = seqTempPrint,
            DealerCode = dealerCode ?? grp?.DealerCode ?? "",
            TempPrintType = tpt,
            TempPrintName = "",
            Remark = grp?.Remark ?? "",
            FlagActive = grp?.FlagActive ?? "1"
        });
    }

    public async Task<SerApiResult<object>> SaveAsync(DlrMstDealerContractFormPrintSaveDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErridNDMSSales.Dlr_Mst_DealerContractFormPrint_Save_InvalidInput", "Dữ liệu lưu mẫu in không hợp lệ.", null);

        if (!string.IsNullOrWhiteSpace(rq.FileName))
        {
            var ext = Path.GetExtension(rq.FileName.Trim()).ToLowerInvariant();
            if (ext != ".rtmpl")
                return new(false, 400, "ErridNDMSSales.Mst_TempPrintGroup_Import_InvalidFile", "File mẫu in phải có định dạng .rtmpl.", null);
        }

        if (string.IsNullOrWhiteSpace(rq.TempPrint))
            return new(false, 400, "ErridNDMSSales.Dlr_Mst_DealerContractFormPrint_Save_InvalidTempPrint", "Mã mẫu in (TempPrint) không được trống.", null);

        if (string.IsNullOrWhiteSpace(rq.TempPrintType))
            return new(false, 400, "ErridNDMSSales.Mst_TempPrintType_CheckDB_TempPrintTypeNotFound", "Loại mẫu in (TempPrintType) không được trống.", null);

        var tpt = rq.TempPrintType.Trim();
        var printType = await db.MstTempPrintTypes.AsNoTracking().FirstOrDefaultAsync(x => x.TempPrintType == tpt);
        if (printType == null)
            return new(false, 404, "ErridNDMSSales.Mst_TempPrintType_CheckDB_TempPrintTypeNotFound", $"Không tìm thấy loại mẫu in '{tpt}'.", null);

        if (printType.FlagActive != "1")
            return new(false, 400, "ErridNDMSSales.Mst_TempPrintType_CheckDB_FlagActiveNotMatched", $"Loại mẫu in '{tpt}' đang ngừng hoạt động.", null);

        var tpCode = rq.TempPrint.Trim();
        var dealerCode = string.IsNullOrWhiteSpace(rq.DealerCode) ? "VNN054" : rq.DealerCode.Trim();
        var now = DateTime.UtcNow;

        var entity = await db.DlrMstDealerContractFormPrints.FirstOrDefaultAsync(x => x.TempPrint == tpCode);
        if (entity == null)
        {
            entity = new DlrMstDealerContractFormPrint
            {
                TempPrint = tpCode,
                DealerCode = dealerCode,
                TempPrintType = tpt,
                TempPrintName = rq.TempPrintName?.Trim(),
                TempPrintBody = rq.TempPrintBody ?? "{}",
                CreateDTimeUTC = now,
                CreateBy = actor,
                Remark = rq.Remark,
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.DlrMstDealerContractFormPrints.Add(entity);
        }
        else
        {
            // Partial PUT anti-wipe: trường null giữ nguyên giá trị cũ
            entity.DealerCode = dealerCode;
            entity.TempPrintType = tpt;
            if (rq.TempPrintName != null) entity.TempPrintName = rq.TempPrintName.Trim();
            if (rq.TempPrintBody != null) entity.TempPrintBody = rq.TempPrintBody;
            if (rq.Remark != null) entity.Remark = rq.Remark;
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
            entity.LogLUDTimeUTC = now;
            entity.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new
        {
            entity.Id,
            entity.TempPrint,
            entity.DealerCode,
            entity.TempPrintType,
            entity.TempPrintName,
            entity.TempPrintBody,
            entity.CreateDTimeUTC,
            entity.CreateBy,
            entity.Remark,
            entity.FlagActive,
            entity.LogLUDTimeUTC,
            entity.LogLUBy
        });
    }

    public async Task<SerApiResult<object>> CreateTempPrintGroupAsync(MstTempPrintGroupSaveDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErridNDMSSales.Mst_TempPrintGroup_Save_InvalidInput", "Dữ liệu lưu mẫu in nhóm không hợp lệ.", null);

        if (!string.IsNullOrWhiteSpace(rq.FileName))
        {
            var ext = Path.GetExtension(rq.FileName.Trim()).ToLowerInvariant();
            if (ext != ".rtmpl")
                return new(false, 400, "ErridNDMSSales.Mst_TempPrintGroup_Import_InvalidFile", "File mẫu in nhóm phải có định dạng .rtmpl.", null);
        }

        if (string.IsNullOrWhiteSpace(rq.TempPrintType))
            return new(false, 400, "ErridNDMSSales.Mst_TempPrintGroup_Save_InvalidTempPrint", "Loại mẫu in (TempPrintType) không được trống.", null);

        var tpt = rq.TempPrintType.Trim();
        var printType = await db.MstTempPrintTypes.AsNoTracking().FirstOrDefaultAsync(x => x.TempPrintType == tpt);
        if (printType == null)
            return new(false, 404, "ErridNDMSSales.Mst_TempPrintType_CheckDB_TempPrintTypeNotFound", $"Không tìm thấy loại mẫu in '{tpt}'.", null);

        if (printType.FlagActive != "1")
            return new(false, 400, "ErridNDMSSales.Mst_TempPrintType_CheckDB_FlagActiveNotMatched", $"Loại mẫu in '{tpt}' đang ngừng hoạt động.", null);

        var dealerCode = string.IsNullOrWhiteSpace(rq.DealerCode) ? null : rq.DealerCode.Trim();
        var now = DateTime.UtcNow;

        var entity = await db.MstTempPrintGroups.FirstOrDefaultAsync(x => x.TempPrintType == tpt && x.DealerCode == dealerCode);
        if (entity == null)
        {
            entity = new MstTempPrintGroup
            {
                TempPrintType = tpt,
                DealerCode = dealerCode,
                TempGrpPrintBody = rq.TempGrpPrintBody ?? "{}",
                Remark = rq.Remark,
                FlagActive = string.IsNullOrWhiteSpace(rq.FlagActive) ? "1" : rq.FlagActive.Trim(),
                LinkPDF = rq.LinkPDF,
                TempPrint = rq.TempPrint,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.MstTempPrintGroups.Add(entity);
        }
        else
        {
            if (rq.TempGrpPrintBody != null) entity.TempGrpPrintBody = rq.TempGrpPrintBody;
            if (rq.Remark != null) entity.Remark = rq.Remark;
            if (!string.IsNullOrWhiteSpace(rq.FlagActive)) entity.FlagActive = rq.FlagActive.Trim();
            if (rq.LinkPDF != null) entity.LinkPDF = rq.LinkPDF;
            if (rq.TempPrint != null) entity.TempPrint = rq.TempPrint;
            entity.LogLUDTimeUTC = now;
            entity.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return new(true, 200, "0", "OK", new
        {
            entity.Id,
            entity.TempPrintType,
            entity.DealerCode,
            entity.TempGrpPrintBody,
            entity.Remark,
            entity.FlagActive,
            entity.LinkPDF,
            entity.TempPrint,
            entity.LogLUDTimeUTC,
            entity.LogLUBy
        });
    }
}
