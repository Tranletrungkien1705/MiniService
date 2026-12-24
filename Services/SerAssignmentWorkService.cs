using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerAssignmentWorkEngineerDto
{
    public int EngineerID { get; set; }
    public string? WorkType { get; set; }
}

public class SerAssignmentWorkDto
{
    public int? ROID { get; set; }
    public string? DealerCode { get; set; }
    public DateTime? SCCPlanStartDTime { get; set; }
    public DateTime? SCCActualStartDTime { get; set; }
    public DateTime? SCCPlanFinishDTime { get; set; }
    public DateTime? SCCActualFinishDTime { get; set; }
    public int? SCCCavityID { get; set; }
    public DateTime? SCDPlanStartDTime { get; set; }
    public DateTime? SCDActualStartDTime { get; set; }
    public DateTime? SCDPlanFinishDTime { get; set; }
    public DateTime? SCDActualFinishDTime { get; set; }
    public int? SCDCavityID { get; set; }
    public DateTime? SCNPlanStartDTime { get; set; }
    public DateTime? SCNActualStartDTime { get; set; }
    public DateTime? SCNPlanFinishDTime { get; set; }
    public DateTime? SCNActualFinishDTime { get; set; }
    public int? SCNCavityID { get; set; }
    public DateTime? SCSPlanStartDTime { get; set; }
    public DateTime? SCSActualStartDTime { get; set; }
    public DateTime? SCSPlanFinishDTime { get; set; }
    public DateTime? SCSActualFinishDTime { get; set; }
    public int? SCSCavityID { get; set; }
    public DateTime? SCDBPlanStartDTime { get; set; }
    public DateTime? SCDBActualStartDTime { get; set; }
    public DateTime? SCDBPlanFinishDTime { get; set; }
    public DateTime? SCDBActualFinishDTime { get; set; }
    public int? SCDBCavityID { get; set; }
    public DateTime? SCLRPlanStartDTime { get; set; }
    public DateTime? SCLRActualStartDTime { get; set; }
    public DateTime? SCLRPlanFinishDTime { get; set; }
    public DateTime? SCLRActualFinishDTime { get; set; }
    public int? SCLRCavityID { get; set; }
    public DateTime? SCKSCPlanStartDTime { get; set; }
    public DateTime? SCKSCActualStartDTime { get; set; }
    public DateTime? SCKSCPlanFinishDTime { get; set; }
    public DateTime? SCKSCActualFinishDTime { get; set; }
    public int? SCKSCCavityID { get; set; }
    public string? WorkTypeStart { get; set; }
    public string? WorkTypePause { get; set; }
    public string? WorkTypeFinish { get; set; }
    public string? FlagArise { get; set; }
    public string? WorkTypeArise { get; set; }
    public List<SerAssignmentWorkEngineerDto>? Engineers { get; set; }
}

public interface ISerAssignmentWorkService
{
    Task<SerPagedData<object>> SearchDLAsync(string? roNo, string? plateNo, string? frameNo, string? dealerCode, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByROIDDLAsync(int roId, string? dealerCode);
    Task<SerApiResult<object>> CreateDLAsync(SerAssignmentWorkDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> UpdateDLAsync(SerAssignmentWorkDto? rq, string? scopedDealer, string actor);
}

/// <summary>
/// Port 1:1 SerAssignmentWorkController.cs (3 actions + SearchDL) &amp; BizCarSv.AssignmentOfWork.cs — Ser_AssignmentWork &amp; Ser_AssignmentWorkEngineer.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerAssignmentWorkController.cs
/// </summary>
public class SerAssignmentWorkService(AppDbContext db) : ISerAssignmentWorkService
{
    private static readonly HashSet<string> ValidWorkTypes = ["SCC", "SCD", "SCN", "SCS", "SCDB", "SCLR", "SCKSC"];

    private static object ProjectWork(SerAssignmentWork x) => new
    {
        x.Id,
        x.ROID,
        x.DealerCode,
        x.RONo,
        x.PlateNo,
        x.FrameNo,
        x.ModelCode,
        x.ModelName,
        x.SCCPlanStartDTime,
        x.SCCActualStartDTime,
        x.SCCPlanFinishDTime,
        x.SCCActualFinishDTime,
        x.SCCCavityID,
        x.SCDPlanStartDTime,
        x.SCDActualStartDTime,
        x.SCDPlanFinishDTime,
        x.SCDActualFinishDTime,
        x.SCDCavityID,
        x.SCNPlanStartDTime,
        x.SCNActualStartDTime,
        x.SCNPlanFinishDTime,
        x.SCNActualFinishDTime,
        x.SCNCavityID,
        x.SCSPlanStartDTime,
        x.SCSActualStartDTime,
        x.SCSPlanFinishDTime,
        x.SCSActualFinishDTime,
        x.SCSCavityID,
        x.SCDBPlanStartDTime,
        x.SCDBActualStartDTime,
        x.SCDBPlanFinishDTime,
        x.SCDBActualFinishDTime,
        x.SCDBCavityID,
        x.SCLRPlanStartDTime,
        x.SCLRActualStartDTime,
        x.SCLRPlanFinishDTime,
        x.SCLRActualFinishDTime,
        x.SCLRCavityID,
        x.SCKSCPlanStartDTime,
        x.SCKSCActualStartDTime,
        x.SCKSCPlanFinishDTime,
        x.SCKSCActualFinishDTime,
        x.SCKSCCavityID,
        x.WorkTypeStart,
        x.WorkTypePause,
        x.WorkTypeFinish,
        x.FlagArise,
        x.WorkTypeArise,
        x.CreateDTime,
        x.CreateBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private static object ProjectEng(SerAssignmentWorkEngineer e) => new
    {
        e.Id,
        e.AssignmentWorkId,
        e.ROID,
        e.DealerCode,
        e.EngineerID,
        e.EngineerNo,
        e.EngineerName,
        e.GroupRID,
        e.GroupRName,
        e.WorkType,
        e.LogLUDateTime,
        e.LogLUBy
    };

    public async Task<SerPagedData<object>> SearchDLAsync(string? roNo, string? plateNo, string? frameNo, string? dealerCode, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.SerAssignmentWorks.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(roNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(roNo);
            q = q.Where(x => x.RONo != null && EF.Functions.Like(x.RONo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(plateNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(plateNo);
            q = q.Where(x => x.PlateNo != null && EF.Functions.Like(x.PlateNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(frameNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(frameNo);
            q = q.Where(x => x.FrameNo != null && EF.Functions.Like(x.FrameNo, pat, "\\"));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(ProjectWork).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> GetByROIDDLAsync(int roId, string? dealerCode)
    {
        if (roId <= 0)
            return new(false, 400, "ErrCarSv.SerAssignmentWork_CreateDL_InvalidROID", "ROID không hợp lệ.", null);

        var q = db.SerAssignmentWorks.AsNoTracking().Include(x => x.Engineers).Where(x => x.ROID == roId);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.SerAssignmentWork_UpdateDL_SerAssignmentWorkNotFound", $"Không tìm thấy phiếu phân công cho ROID {roId}.", null);

        return new(true, 200, "0", "OK", new
        {
            Lst_Ser_AssignmentWork = new[] { ProjectWork(entity) },
            Lst_Ser_AssignmentWorkEngineer = entity.Engineers.Select(ProjectEng).ToList()
        });
    }

    private static SerApiResult<object>? ValidateSchedules(SerAssignmentWorkDto rq, bool isUpdate)
    {
        if (rq.SCCPlanStartDTime.HasValue && rq.SCCPlanFinishDTime.HasValue && rq.SCCPlanStartDTime > rq.SCCPlanFinishDTime)
            return new(false, 400, isUpdate ? "ErrCarSv.SerAssignmentWork_UpdateDL_SCCPlanStartDTimeAfterSCCPlanFinishDTime" : "ErrCarSv.SerAssignmentWork_CreateDL_SCCPlanStartDTimeAfterSCCPlanFinishDTime", "Thời gian dự kiến bắt đầu SCC phải <= kết thúc SCC.", null);
        if (rq.SCDPlanStartDTime.HasValue && rq.SCDPlanFinishDTime.HasValue && rq.SCDPlanStartDTime > rq.SCDPlanFinishDTime)
            return new(false, 400, isUpdate ? "ErrCarSv.SerAssignmentWork_UpdateDL_SCDPlanStartDTimeAfterSCDPlanFinishDTime" : "ErrCarSv.SerAssignmentWork_CreateDL_SCDPlanStartDTimeAfterSCDPlanFinishDTime", "Thời gian dự kiến bắt đầu SCD phải <= kết thúc SCD.", null);
        if (rq.SCSPlanStartDTime.HasValue && rq.SCSPlanFinishDTime.HasValue && rq.SCSPlanStartDTime > rq.SCSPlanFinishDTime)
            return new(false, 400, isUpdate ? "ErrCarSv.SerAssignmentWork_UpdateDL_SCSPlanStartDTimeAfterSCSPlanFinishDTime" : "ErrCarSv.SerAssignmentWork_CreateDL_SCSPlanStartDTimeAfterSCSPlanFinishDTime", "Thời gian dự kiến bắt đầu SCS phải <= kết thúc SCS.", null);
        foreach (var (code, s, f) in new[] { ("SCN", rq.SCNPlanStartDTime, rq.SCNPlanFinishDTime), ("SCDB", rq.SCDBPlanStartDTime, rq.SCDBPlanFinishDTime),
                     ("SCLR", rq.SCLRPlanStartDTime, rq.SCLRPlanFinishDTime), ("SCKSC", rq.SCKSCPlanStartDTime, rq.SCKSCPlanFinishDTime) })
            if (s > f)
                return new(false, 400, $"ErrCarSv.SerAssignmentWork_{(isUpdate ? "Update" : "Create")}DL_{code}PlanStartDTimeAfter{code}PlanFinishDTime", $"Thời gian dự kiến bắt đầu {code} phải <= kết thúc {code}.", null);
        return null;
    }

    private async Task<(SerApiResult<object>? Err, List<SerAssignmentWorkEngineer> Built)> BuildEngineersAsync(
        List<SerAssignmentWorkEngineerDto>? rows, int roId, string dealer, string actor, bool isUpdate)
    {
        var list = new List<SerAssignmentWorkEngineer>();
        if (rows == null || rows.Count == 0) return (null, list);

        foreach (var r in rows)
        {
            if (r.EngineerID <= 0)
                return (new(false, 400, isUpdate ? "ErrCarSv.SerAssignmentWork_UpdateDL_InvalidSer_AssignmentWorkEngineer" : "ErrCarSv.SerAssignmentWork_CreateDL_InvalidSer_AssignmentWorkEngineer", "EngineerID không hợp lệ.", null), []);
            var wt = string.IsNullOrWhiteSpace(r.WorkType) ? "SCC" : r.WorkType.Trim().ToUpperInvariant();
            if (!ValidWorkTypes.Contains(wt))
                return (new(false, 400, isUpdate ? "ErrCarSv.SerAssignmentWork_UpdateDL_InvalidWorkType" : "ErrCarSv.SerAssignmentWork_CreateDL_InvalidWorkType", $"WorkType {wt} không hợp lệ.", null), []);

            var eng = await db.SerEngineers.AsNoTracking().FirstOrDefaultAsync(e => e.Id == r.EngineerID && e.DealerCode == dealer);
            if (eng == null)
                return (new(false, 404, isUpdate ? "ErrCarSv.SerAssignmentWork_UpdateDL_EngineerIDNotFound" : "ErrCarSv.SerAssignmentWork_CreateDL_EngineerIDNotFound", $"Không tìm thấy KTV ID {r.EngineerID} thuộc đại lý {dealer}.", null), []);

            list.Add(new SerAssignmentWorkEngineer
            {
                ROID = roId,
                DealerCode = dealer,
                EngineerID = eng.Id,
                EngineerNo = eng.EngineerNo,
                EngineerName = eng.EngineerName,
                GroupRID = eng.GroupRID?.ToString(),
                GroupRName = eng.GroupRName,
                WorkType = wt,
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            });
        }
        return (null, list);
    }

    private static void ApplyFields(SerAssignmentWork e, SerAssignmentWorkDto rq)
    {
        if (rq.SCCPlanStartDTime.HasValue) e.SCCPlanStartDTime = rq.SCCPlanStartDTime;
        if (rq.SCCActualStartDTime.HasValue) e.SCCActualStartDTime = rq.SCCActualStartDTime;
        if (rq.SCCPlanFinishDTime.HasValue) e.SCCPlanFinishDTime = rq.SCCPlanFinishDTime;
        if (rq.SCCActualFinishDTime.HasValue) e.SCCActualFinishDTime = rq.SCCActualFinishDTime;
        if (rq.SCCCavityID.HasValue) e.SCCCavityID = rq.SCCCavityID;
        if (rq.SCDPlanStartDTime.HasValue) e.SCDPlanStartDTime = rq.SCDPlanStartDTime;
        if (rq.SCDActualStartDTime.HasValue) e.SCDActualStartDTime = rq.SCDActualStartDTime;
        if (rq.SCDPlanFinishDTime.HasValue) e.SCDPlanFinishDTime = rq.SCDPlanFinishDTime;
        if (rq.SCDActualFinishDTime.HasValue) e.SCDActualFinishDTime = rq.SCDActualFinishDTime;
        if (rq.SCDCavityID.HasValue) e.SCDCavityID = rq.SCDCavityID;
        if (rq.SCNPlanStartDTime.HasValue) e.SCNPlanStartDTime = rq.SCNPlanStartDTime;
        if (rq.SCNActualStartDTime.HasValue) e.SCNActualStartDTime = rq.SCNActualStartDTime;
        if (rq.SCNPlanFinishDTime.HasValue) e.SCNPlanFinishDTime = rq.SCNPlanFinishDTime;
        if (rq.SCNActualFinishDTime.HasValue) e.SCNActualFinishDTime = rq.SCNActualFinishDTime;
        if (rq.SCNCavityID.HasValue) e.SCNCavityID = rq.SCNCavityID;
        if (rq.SCSPlanStartDTime.HasValue) e.SCSPlanStartDTime = rq.SCSPlanStartDTime;
        if (rq.SCSActualStartDTime.HasValue) e.SCSActualStartDTime = rq.SCSActualStartDTime;
        if (rq.SCSPlanFinishDTime.HasValue) e.SCSPlanFinishDTime = rq.SCSPlanFinishDTime;
        if (rq.SCSActualFinishDTime.HasValue) e.SCSActualFinishDTime = rq.SCSActualFinishDTime;
        if (rq.SCSCavityID.HasValue) e.SCSCavityID = rq.SCSCavityID;
        if (rq.SCDBPlanStartDTime.HasValue) e.SCDBPlanStartDTime = rq.SCDBPlanStartDTime;
        if (rq.SCDBActualStartDTime.HasValue) e.SCDBActualStartDTime = rq.SCDBActualStartDTime;
        if (rq.SCDBPlanFinishDTime.HasValue) e.SCDBPlanFinishDTime = rq.SCDBPlanFinishDTime;
        if (rq.SCDBActualFinishDTime.HasValue) e.SCDBActualFinishDTime = rq.SCDBActualFinishDTime;
        if (rq.SCDBCavityID.HasValue) e.SCDBCavityID = rq.SCDBCavityID;
        if (rq.SCLRPlanStartDTime.HasValue) e.SCLRPlanStartDTime = rq.SCLRPlanStartDTime;
        if (rq.SCLRActualStartDTime.HasValue) e.SCLRActualStartDTime = rq.SCLRActualStartDTime;
        if (rq.SCLRPlanFinishDTime.HasValue) e.SCLRPlanFinishDTime = rq.SCLRPlanFinishDTime;
        if (rq.SCLRActualFinishDTime.HasValue) e.SCLRActualFinishDTime = rq.SCLRActualFinishDTime;
        if (rq.SCLRCavityID.HasValue) e.SCLRCavityID = rq.SCLRCavityID;
        if (rq.SCKSCPlanStartDTime.HasValue) e.SCKSCPlanStartDTime = rq.SCKSCPlanStartDTime;
        if (rq.SCKSCActualStartDTime.HasValue) e.SCKSCActualStartDTime = rq.SCKSCActualStartDTime;
        if (rq.SCKSCPlanFinishDTime.HasValue) e.SCKSCPlanFinishDTime = rq.SCKSCPlanFinishDTime;
        if (rq.SCKSCActualFinishDTime.HasValue) e.SCKSCActualFinishDTime = rq.SCKSCActualFinishDTime;
        if (rq.SCKSCCavityID.HasValue) e.SCKSCCavityID = rq.SCKSCCavityID;
        if (rq.WorkTypeStart != null) e.WorkTypeStart = rq.WorkTypeStart.Trim();
        if (rq.WorkTypePause != null) e.WorkTypePause = rq.WorkTypePause.Trim();
        if (rq.WorkTypeFinish != null) e.WorkTypeFinish = rq.WorkTypeFinish.Trim();
        if (rq.FlagArise != null) e.FlagArise = rq.FlagArise.Trim();
        if (rq.WorkTypeArise != null) e.WorkTypeArise = rq.WorkTypeArise.Trim();
    }

    /// <summary>Mở giao dịch và giữ khóa xếp khoang của đại lý tới khi xong, để hai người không cùng qua bước kiểm trùng.</summary>
    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginScheduleAsync(string dealer)
    {
        // SQLite: BeginTransaction là BEGIN IMMEDIATE nên đã giữ quyền ghi duy nhất.
        var tx = await db.Database.BeginTransactionAsync();
        if (db.Database.IsNpgsql())
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({"cavity:" + db.CurrentOrgId + ":" + dealer}))");
        return tx;
    }

    private async Task<SerApiResult<object>?> CheckAllCavityOverlapsAsync(SerAssignmentWork e, int excludeRoId, string dealer)
    {
        var slots = new (int? CavId, DateTime? Start, DateTime? End)[]
        {
            (e.SCCCavityID, e.SCCPlanStartDTime, e.SCCPlanFinishDTime),
            (e.SCDCavityID, e.SCDPlanStartDTime, e.SCDPlanFinishDTime),
            (e.SCNCavityID, e.SCNPlanStartDTime, e.SCNPlanFinishDTime),
            (e.SCSCavityID, e.SCSPlanStartDTime, e.SCSPlanFinishDTime),
            (e.SCDBCavityID, e.SCDBPlanStartDTime, e.SCDBPlanFinishDTime),
            (e.SCLRCavityID, e.SCLRPlanStartDTime, e.SCLRPlanFinishDTime),
            (e.SCKSCCavityID, e.SCKSCPlanStartDTime, e.SCKSCPlanFinishDTime)
        };
        var activeSlots = slots.Where(s => s.CavId.HasValue && s.CavId.Value > 0 && s.Start.HasValue && s.End.HasValue).ToList();
        if (activeSlots.Count == 0) return null;

        var cavIds = activeSlots.Select(s => s.CavId!.Value).Distinct().ToList();
        var usable = await db.SerCavities.AsNoTracking().Where(c => cavIds.Contains(c.Id) && c.IsActive == "1" && c.DealerCode == dealer).ToDictionaryAsync(c => c.Id, c => c.CavityName ?? c.CavityNo);
        if (cavIds.Except(usable.Keys).Any())
            return new(false, 400, "ErrCarSv.Ser_AssignmentWork_CavityNotFound", $"Khoang đã chọn không có hoặc đã ngừng dùng ở đại lý {dealer}.", null);
        for (var i = 0; i < activeSlots.Count; i++)
            for (var k = i + 1; k < activeSlots.Count; k++)
                if (activeSlots[i].CavId == activeSlots[k].CavId && activeSlots[i].Start < activeSlots[k].End && activeSlots[i].End > activeSlots[k].Start)
                    return new(false, 400, "ErrCarSv.Ser_AssignmentWork_Create_InvalidPlanStartDTimeOrPlanFinishDTime", $"Hai công đoạn của lệnh này trùng giờ trong khoang {usable[activeSlots[i].CavId!.Value]}.", null);

        // Lệnh đã hủy hoặc đã sửa xong (kể cả đang chờ QC, thu tiền, giao xe) thì trả khoang; QC không đạt thì lệnh về "đang sửa" và giữ khoang lại.
        var closed = db.ROs.Where(r => r.Status == ROStatus.Rejected || r.Status == ROStatus.NotResponding || r.Status == ROStatus.Repaired || r.Status == ROStatus.CheckEnd || r.Status == ROStatus.Paid || r.Status == ROStatus.Finished).Select(r => r.Id);
        var others = await db.SerAssignmentWorks.AsNoTracking()
            .Where(x => x.DealerCode == dealer && x.ROID != excludeRoId && !closed.Contains(x.ROID))
            .ToListAsync();

        foreach (var (cavId, start, end) in activeSlots)
        {
            foreach (var o in others)
            {
                var otherSlots = new (int? CavId, DateTime? Start, DateTime? End)[]
                {
                    (o.SCCCavityID, o.SCCPlanStartDTime, o.SCCPlanFinishDTime),
                    (o.SCDCavityID, o.SCDPlanStartDTime, o.SCDPlanFinishDTime),
                    (o.SCNCavityID, o.SCNPlanStartDTime, o.SCNPlanFinishDTime),
                    (o.SCSCavityID, o.SCSPlanStartDTime, o.SCSPlanFinishDTime),
                    (o.SCDBCavityID, o.SCDBPlanStartDTime, o.SCDBPlanFinishDTime),
                    (o.SCLRCavityID, o.SCLRPlanStartDTime, o.SCLRPlanFinishDTime),
                    (o.SCKSCCavityID, o.SCKSCPlanStartDTime, o.SCKSCPlanFinishDTime)
                };
                if (otherSlots.Any(os => os.CavId == cavId && os.Start.HasValue && os.End.HasValue && os.Start < end && os.End > start))
                    return new(false, 400, "ErrCarSv.Ser_AssignmentWork_Create_InvalidPlanStartDTimeOrPlanFinishDTime", $"Khoang {usable[cavId!.Value]} đã có lệnh {o.RONo} trong khung giờ này. Chọn khoang hoặc giờ khác.", null);
            }
        }
        return null;
    }

    private async Task SyncRoServiceEngineersAsync(int roId, string dealer, List<SerAssignmentWorkEngineer> engList, string actor)
    {
        var oldItems = await db.SerROServiceItemEngineers.Where(x => x.ROId == roId && x.DealerCode == dealer).ToListAsync();
        if (oldItems.Count > 0) db.SerROServiceItemEngineers.RemoveRange(oldItems);
        var firstLaborLine = await db.Lines.AsNoTracking().FirstOrDefaultAsync(l => l.ROId == roId && l.Type == LineType.Labor);
        if (firstLaborLine == null) return;
        foreach (var e in engList)
        {
            db.SerROServiceItemEngineers.Add(new SerROServiceItemEngineer
            {
                ROId = roId,
                ItemId = firstLaborLine.Id,
                DealerCode = dealer,
                EngineerId = e.EngineerID.ToString(),
                EngineerName = e.EngineerName,
                GroupRId = e.GroupRID,
                GroupRName = e.GroupRName,
                ActManHour = firstLaborLine.ActManHour,
                Status = "0",
                CreatedDate = DateTime.Now,
                CreatedBy = actor
            });
        }
    }

    public async Task<SerApiResult<object>> CreateDLAsync(SerAssignmentWorkDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.SerAssignmentWork_CreateDL_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (!rq.ROID.HasValue || rq.ROID.Value <= 0)
            return new(false, 400, "ErrCarSv.SerAssignmentWork_CreateDL_InvalidROID", "ROID không hợp lệ.", null);

        var schedErr = ValidateSchedules(rq, isUpdate: false);
        if (schedErr != null) return schedErr;

        var roQ = db.ROs.AsNoTracking().Where(r => r.Id == rq.ROID.Value);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var dc = scopedDealer.Trim().ToUpperInvariant();
            roQ = roQ.Where(r => r.DealerCode == dc || r.DealerCode == null || r.DealerCode == "");
        }
        var ro = await roQ.FirstOrDefaultAsync();
        if (ro == null)
            return new(false, 404, "ErrCarSv.SerAssignmentWork_CreateDL_ROIDNotFound", $"Không tìm thấy RO ID {rq.ROID.Value}.", null);
        if (ro.Status != ROStatus.HasRO)
            return new(false, 400, "ErrCarSv.SerAssignmentWork_CreateDL_ROStatusNotMatched", "RO phải ở trạng thái HasRO ('HRO') mới được phân công.", null);
        if (!ro.ExpectedDelivery.HasValue)
            return new(false, 400, "ErrCarSv.SerAssignmentWork_CreateDL_ROPlanedDeliveryDate_Empty", "RO chưa có ngày giao xe dự kiến.", null);
        if (rq.SCCPlanFinishDTime.HasValue && rq.SCCPlanFinishDTime.Value > ro.ExpectedDelivery.Value)
            return new(false, 400, "ErrCarSv.SerAssignmentWork_CreateDL_SCCPlanFinishDTimeAfterPlanedDeliveryDate", "Thời gian dự kiến hoàn thành SCC vượt quá ngày giao xe dự kiến.", null);
        if (!await db.Lines.AsNoTracking().AnyAsync(l => l.ROId == ro.Id && l.Type == LineType.Labor))
            return new(false, 400, "ErrCarSv.SerAssignmentWork_CreateDL_Ser_ROServiceItemsNotFound", "RO chưa có hạng mục công việc dịch vụ.", null);

        var dealer = !string.IsNullOrWhiteSpace(scopedDealer) ? scopedDealer.Trim().ToUpperInvariant() : (ro.DealerCode ?? rq.DealerCode?.Trim().ToUpperInvariant() ?? "VNN054");
        if (await db.SerAssignmentWorks.AnyAsync(x => x.ROID == ro.Id && x.DealerCode == dealer))
            return new(false, 409, "ErrCarSv.SerAssignmentWork_CreateDL_ROIDNotFound", $"Lệnh {ro.Code} đã có phiếu phân công.", null);

        var (engErr, engList) = await BuildEngineersAsync(rq.Engineers, ro.Id, dealer, actor, isUpdate: false);
        if (engErr != null) return engErr;

        var now = DateTime.Now;
        var entity = new SerAssignmentWork
        {
            ROID = ro.Id,
            DealerCode = dealer,
            RONo = ro.Code,
            PlateNo = ro.PlateNo,
            FrameNo = ro.FrameNo,
            ModelCode = ro.ModelCode,
            ModelName = ro.ModelName,
            CreateDTime = now,
            CreateBy = actor,
            LogLUDateTime = now,
            LogLUBy = actor,
            Engineers = engList
        };
        ApplyFields(entity, rq);
        await using var tx = await BeginScheduleAsync(dealer);
        var overlapErr = await CheckAllCavityOverlapsAsync(entity, ro.Id, dealer);
        if (overlapErr != null) return overlapErr;
        if (await db.SerAssignmentWorks.AnyAsync(x => x.ROID == ro.Id && x.DealerCode == dealer))
            return new(false, 409, "ErrCarSv.SerAssignmentWork_CreateDL_ROIDNotFound", $"Lệnh {ro.Code} đã có phiếu phân công.", null);

        try
        {
            db.SerAssignmentWorks.Add(entity);
            await SyncRoServiceEngineersAsync(ro.Id, dealer, engList, actor);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "Created", new
            {
                Lst_Ser_AssignmentWork = new[] { ProjectWork(entity) },
                Lst_Ser_AssignmentWorkEngineer = entity.Engineers.Select(ProjectEng).ToList()
            });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> UpdateDLAsync(SerAssignmentWorkDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.SerAssignmentWork_UpdateDL_InvalidInput", "Dữ liệu đầu vào không hợp lệ.", null);
        if (!rq.ROID.HasValue || rq.ROID.Value <= 0)
            return new(false, 400, "ErrCarSv.SerAssignmentWork_UpdateDL_InvalidROID", "ROID không hợp lệ.", null);

        var schedErr = ValidateSchedules(rq, isUpdate: true);
        if (schedErr != null) return schedErr;

        var q = db.SerAssignmentWorks.Include(x => x.Engineers).Where(x => x.ROID == rq.ROID.Value);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var dc = scopedDealer.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.SerAssignmentWork_UpdateDL_SerAssignmentWorkNotFound", $"Không tìm thấy phiếu phân công cho ROID {rq.ROID.Value}.", null);

        var roStatus = await db.ROs.AsNoTracking().Where(r => r.Id == entity.ROID).Select(r => (ROStatus?)r.Status).FirstOrDefaultAsync();
        if (roStatus is ROStatus.Rejected or ROStatus.Finished or ROStatus.Paid)
            return new(false, 400, "ErrCarSv.SerAssignmentWork_UpdateDL_ROStatusNotMatched", $"Lệnh đã {SerRoStageCode.StatusNameVi(roStatus.Value).ToLowerInvariant()}, không sửa phân công được.", null);

        List<SerAssignmentWorkEngineer>? engList = null;
        if (rq.Engineers != null)
        {
            var (engErr, built) = await BuildEngineersAsync(rq.Engineers, entity.ROID, entity.DealerCode, actor, isUpdate: true);
            if (engErr != null) return engErr;
            engList = built;
        }

        await using var tx = await BeginScheduleAsync(entity.DealerCode);
        try
        {
            ApplyFields(entity, rq);
            var overlapErr = await CheckAllCavityOverlapsAsync(entity, entity.ROID, entity.DealerCode);
            if (overlapErr != null)
            {
                await tx.RollbackAsync();
                db.ChangeTracker.Clear();
                return overlapErr;
            }
            if (engList != null)
            {
                db.SerAssignmentWorkEngineers.RemoveRange(entity.Engineers);
                entity.Engineers.Clear();
                foreach (var e in engList) entity.Engineers.Add(e);
                await SyncRoServiceEngineersAsync(entity.ROID, entity.DealerCode, engList, actor);
            }
            entity.LogLUDateTime = DateTime.Now;
            entity.LogLUBy = actor;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "Updated", new
            {
                Lst_Ser_AssignmentWork = new[] { ProjectWork(entity) },
                Lst_Ser_AssignmentWorkEngineer = entity.Engineers.Select(ProjectEng).ToList()
            });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }
}
