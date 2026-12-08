using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public record WorkshopStageMetricDto(string Code, string StageName, int Count, double SharePct);

public record WorkshopBayMetricDto(
    int CavityId,
    string CavityNo,
    string CavityName,
    string CavityType,
    string DealerCode,
    string Status,
    int AssignedJobs,
    bool InUseNow);

public record WorkshopTechnicianMetricDto(
    string EngineerKey,
    string EngineerName,
    string JobTitle,
    string DealerCode,
    int RoCount,
    int CompletedTasks,
    decimal StdManHours,
    decimal ActManHours,
    double EfficiencyPct,
    decimal LaborRevenue);

public record WorkshopWarrantyMetricDto(
    int TotalClaims,
    int PendingCount,
    int SentNppCount,
    int ConfirmedCount,
    int ApprovedCount,
    int RevertedCount,
    int RejectedCount,
    double OemApprovalRatePct,
    decimal TotalClaimedAmount,
    decimal ApprovedRecoveryAmount);

public record WorkshopBiReportDto(
    DateTime GeneratedAt,
    string DealerScope,
    int TotalROs,
    int ActiveWorkshopROs,
    int FinishedROs,
    int RejectedROs,
    double FirstTimeFixRatePct,
    double OnTimeDeliveryPct,
    double AvgCycleHours,
    decimal TotalRevenueVnd,
    List<WorkshopStageMetricDto> StageFunnel,
    List<WorkshopBayMetricDto> Bays,
    List<WorkshopTechnicianMetricDto> Technicians,
    WorkshopWarrantyMetricDto Warranty);

public interface IWorkshopBiService
{
    Task<WorkshopBiReportDto> GetBiReportAsync(string? dealerCode = null, CancellationToken ct = default);
    Task<object?> GetRoWorkflowTimelineAsync(int roId, CancellationToken ct = default);
}

public sealed class WorkshopBiService(AppDbContext db) : IWorkshopBiService
{
    public Task<WorkshopBiReportDto> GetBiReportAsync(string? dealerCode = null, CancellationToken ct = default)
        => ComputeAsync(db, dealerCode, ct);

    public async Task<object?> GetRoWorkflowTimelineAsync(int roId, CancellationToken ct = default)
    {
        var ro = await db.ROs.AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == roId, ct);
        if (ro == null) return null;

        var assign = await db.SerAssignmentWorks.AsNoTracking()
            .Include(a => a.Engineers)
            .FirstOrDefaultAsync(a => a.ROID == roId, ct);
        var histories = await db.SerROHistories.AsNoTracking()
            .Where(h => h.ROID == roId)
            .OrderByDescending(h => h.HistoryDate)
            .Take(20)
            .ToListAsync(ct);
        var warranty = await db.SerROWarrantyReports.AsNoTracking()
            .Where(w => w.ROId == roId)
            .Select(w => new { w.Id, w.ROWNo, w.WarrantyStatus, w.TotalAmount, w.ApprovedDate, w.SyncHMCDateTime })
            .FirstOrDefaultAsync(ct);

        var st = SerRoStageCode.ToCode(ro.Status);
        var steps = new[]
        {
            new { Key = "RECEPTION", Label = "1. Tiếp nhận & Báo giá", Done = true, Timestamp = (DateTime?)ro.CreatedAt },
            new { Key = "APPROVED", Label = "2. Duyệt & Lập Lệnh SC (HRO)", Done = ro.Status is >= ROStatus.HasRO and not ROStatus.Rejected, Timestamp = ro.ROCreateDate },
            new { Key = "BAY_WIP", Label = "3. Khoang / Đang sửa (INGA)", Done = ro.Status is >= ROStatus.InGarage and not ROStatus.Rejected, Timestamp = ro.StartDate ?? ro.IntakeAt },
            new { Key = "PARTS", Label = "4. Cấp phát Phụ tùng", Done = !string.IsNullOrEmpty(ro.StockOutOrderID) || ro.Lines.All(l => l.Type != LineType.Part), Timestamp = ro.ModifyDate },
            new { Key = "WORK_DONE", Label = "5. Hoàn thành Công việc (RPRD)", Done = ro.Status is >= ROStatus.Repaired and not ROStatus.Rejected, Timestamp = ro.FinishedDate },
            new { Key = "QC", Label = "6. Kiểm tra Chất lượng (CEND)", Done = ro.Status is >= ROStatus.CheckEnd and not ROStatus.Rejected, Timestamp = ro.CheckEndDate },
            new { Key = "INVOICED_PAID", Label = "7. Quyết toán & HĐĐT (PAID)", Done = ro.Status is ROStatus.Paid or ROStatus.Finished, Timestamp = ro.PaidCreatedDate },
            new { Key = "DELIVERED", Label = "8. Bàn giao Xe (FNS)", Done = ro.Status == ROStatus.Finished, Timestamp = ro.FinishedAt }
        };

        return new
        {
            roId = ro.Id,
            roNo = ro.Code,
            statusCode = st,
            technician = ro.Technician,
            serviceAdvisor = ro.ServiceAdvisor,
            qa = ro.QA,
            stockOutOrderId = ro.StockOutOrderID,
            eInvoice = new { code = ro.EInvoiceCode, status = ro.EInvoiceStatus, at = ro.EInvoiceAt, error = ro.EInvoiceError },
            warranty,
            assignment = assign == null ? null : new
            {
                assign.Id,
                assign.SCCCavityID,
                assign.SCDCavityID,
                assign.SCNCavityID,
                assign.SCSCavityID,
                assign.WorkTypeStart,
                assign.WorkTypeFinish,
                engineers = assign.Engineers.Select(e => new { e.EngineerID, e.EngineerNo, e.EngineerName, e.WorkType })
            },
            histories = histories.Select(h => new { h.Id, h.Status, h.Note, logLUDateTime = h.HistoryDate, logLUBy = h.CreatedBy }),
            steps
        };
    }

    public static async Task<WorkshopBiReportDto> ComputeAsync(AppDbContext db, string? dealerCode = null, CancellationToken ct = default)
    {
        var dc = string.IsNullOrWhiteSpace(dealerCode) || dealerCode.Equals("HTC", StringComparison.OrdinalIgnoreCase)
            ? null
            : dealerCode.Trim().ToUpperInvariant();

        var roQ = db.ROs.AsNoTracking().Include(r => r.Lines).AsQueryable();
        if (dc != null) roQ = roQ.Where(r => r.DealerCode == dc);
        var ros = await roQ.ToListAsync(ct);

        var totalROs = ros.Count;
        var finishedROs = ros.Count(r => r.Status == ROStatus.Finished);
        var paidOrFinished = ros.Count(r => r.Status is ROStatus.Paid or ROStatus.Finished);
        var rejectedROs = ros.Count(r => r.Status is ROStatus.Rejected or ROStatus.NotResponding);
        var activeROs = totalROs - paidOrFinished - rejectedROs;
        var reRepairs = ros.Count(r => r.IsReRepair == "1");

        var ftfrDenom = paidOrFinished + rejectedROs;
        var ftfr = ftfrDenom == 0 ? 100.0 : Math.Round(Math.Max(0, paidOrFinished - reRepairs) * 100.0 / ftfrDenom, 1);

        var withExp = ros.Where(r => r.FinishedAt.HasValue && r.ExpectedDelivery.HasValue).ToList();
        var onTime = withExp.Count == 0 ? 100.0 : Math.Round(withExp.Count(r => r.FinishedAt!.Value <= r.ExpectedDelivery!.Value) * 100.0 / withExp.Count, 1);

        var durations = ros
            .Where(r => (r.IntakeAt ?? r.StartDate).HasValue && (r.FinishedAt ?? r.FinishedDate).HasValue)
            .Select(r => Math.Max(0.2, ((r.FinishedAt ?? r.FinishedDate)!.Value - (r.IntakeAt ?? r.StartDate)!.Value).TotalHours))
            .ToList();
        var avgCycle = durations.Count == 0 ? 0.0 : Math.Round(durations.Average(), 1);
        var totalRev = ros.Where(r => r.Status is ROStatus.Paid or ROStatus.Finished).Sum(r => r.TotalAfterVat);

        var funnelSpecs = new (string Code, string Name, Func<ROStatus, bool> Match)[]
        {
            ("CRE_HRO", "Tiếp nhận / Lập Lệnh", s => s is ROStatus.Created or ROStatus.Printed or ROStatus.HasRO),
            ("W4P", "Chờ Phụ tùng", s => s is ROStatus.Wait4Part or ROStatus.HasPart),
            ("INGA", "Đang sửa chữa", s => s == ROStatus.InGarage),
            ("RPRD", "Hoàn thành Công việc", s => s == ROStatus.Repaired),
            ("CEND", "Kiểm tra Cuối (QC)", s => s == ROStatus.CheckEnd),
            ("PAID", "Đã Quyết toán", s => s == ROStatus.Paid),
            ("FNS", "Bàn giao Xe (FNS)", s => s == ROStatus.Finished),
            ("RJCT", "Hủy / Tạm dừng", s => s is ROStatus.Rejected or ROStatus.NotResponding)
        };
        var funnel = funnelSpecs.Select(f =>
        {
            var cnt = ros.Count(r => f.Match(r.Status));
            return new WorkshopStageMetricDto(f.Code, f.Name, cnt, totalROs == 0 ? 0.0 : Math.Round(cnt * 100.0 / totalROs, 1));
        }).ToList();

        var cavQ = db.SerCavities.AsNoTracking().AsQueryable();
        if (dc != null) cavQ = cavQ.Where(c => c.DealerCode == dc);
        var cavities = await cavQ.OrderBy(c => c.CavityNo).ToListAsync(ct);

        var roIds = ros.Select(r => r.Id).ToHashSet();
        var assigns = await db.SerAssignmentWorks.AsNoTracking()
            .Include(a => a.Engineers)
            .Where(a => roIds.Contains(a.ROID))
            .ToListAsync(ct);

        var bays = cavities.Select(c =>
        {
            var matchedAssigns = assigns.Where(a =>
                a.SCCCavityID == c.Id || a.SCDCavityID == c.Id || a.SCNCavityID == c.Id ||
                a.SCSCavityID == c.Id || a.SCDBCavityID == c.Id || a.SCLRCavityID == c.Id).ToList();
            return new WorkshopBayMetricDto(
                c.Id,
                c.CavityNo,
                c.CavityName,
                c.CavityType ?? "SCC",
                c.DealerCode ?? dc ?? "VNN054",
                c.Status == "2" ? "Đang sửa" : c.IsActive == "1" ? "Sẵn sàng" : "Ngừng",
                matchedAssigns.Count,
                c.Status == "2");
        }).ToList();

        var engQ = db.SerEngineers.AsNoTracking().AsQueryable();
        if (dc != null) engQ = engQ.Where(e => e.DealerCode == dc);
        var engineers = await engQ.OrderBy(e => e.EngineerNo).ToListAsync(ct);

        var techMetrics = new List<WorkshopTechnicianMetricDto>();
        foreach (var eng in engineers)
        {
            var laborLines = ros
                .SelectMany(r => r.Lines.Where(l => l.Type == LineType.Labor &&
                    (string.Equals(l.EngineerId, eng.Id.ToString(), StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(l.EngineerId, eng.EngineerNo, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(l.EngineerName, eng.EngineerName, StringComparison.OrdinalIgnoreCase))))
                .ToList();
            var workedRoIds = ros.Where(r =>
                string.Equals(r.Technician, eng.EngineerNo, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(r.Technician, eng.EngineerName, StringComparison.OrdinalIgnoreCase) ||
                assigns.Any(a => a.ROID == r.Id && a.Engineers.Any(ae => ae.EngineerID == eng.Id)))
                .Select(r => r.Id)
                .Concat(laborLines.Select(l => l.ROId))
                .Distinct()
                .ToList();

            var stdH = laborLines.Sum(l => l.StdManHour > 0 ? l.StdManHour : 1m);
            var actH = laborLines.Sum(l => l.ActManHour > 0 ? l.ActManHour : (l.StdManHour > 0 ? l.StdManHour : 1m));
            var eff = actH == 0m ? 100.0 : Math.Round((double)(stdH * 100m / actH), 1);
            var laborRev = laborLines.Sum(l => l.AfterVatAmount);

            var roleTitle = !string.IsNullOrWhiteSpace(eng.TypeEngineer)
                ? eng.TypeEngineer
                : eng.IsEngineer switch
                {
                    "1" => "Cố vấn dịch vụ",
                    "2" => "KTV Sửa chữa chung",
                    "3" => "KTV Đồng sơn",
                    _ => eng.GroupRName ?? "Kỹ thuật viên"
                };

            techMetrics.Add(new WorkshopTechnicianMetricDto(
                eng.EngineerNo,
                eng.EngineerName,
                roleTitle,
                eng.DealerCode ?? dc ?? "VNN054",
                workedRoIds.Count,
                laborLines.Count(l => l.Status == "1"),
                stdH,
                actH,
                eff,
                laborRev));
        }

        // Also include any ad-hoc technician names directly on ROs if not already in SerEngineer
        foreach (var r in ros.Where(x => !string.IsNullOrWhiteSpace(x.Technician)))
        {
            var tName = r.Technician!.Trim();
            if (techMetrics.Any(t => t.EngineerKey.Equals(tName, StringComparison.OrdinalIgnoreCase) || t.EngineerName.Equals(tName, StringComparison.OrdinalIgnoreCase)))
                continue;
            var lines = ros.Where(x => string.Equals(x.Technician?.Trim(), tName, StringComparison.OrdinalIgnoreCase))
                .SelectMany(x => x.Lines.Where(l => l.Type == LineType.Labor)).ToList();
            var stdH = lines.Sum(l => l.StdManHour > 0 ? l.StdManHour : 1m);
            var actH = lines.Sum(l => l.ActManHour > 0 ? l.ActManHour : (l.StdManHour > 0 ? l.StdManHour : 1m));
            techMetrics.Add(new WorkshopTechnicianMetricDto(
                tName,
                tName,
                "Kỹ thuật viên RO",
                r.DealerCode ?? dc ?? "VNN054",
                ros.Count(x => string.Equals(x.Technician?.Trim(), tName, StringComparison.OrdinalIgnoreCase)),
                lines.Count(l => l.Status == "1"),
                stdH,
                actH,
                actH == 0m ? 100.0 : Math.Round((double)(stdH * 100m / actH), 1),
                lines.Sum(l => l.AfterVatAmount)));
        }

        var warQ = db.SerROWarrantyReports.AsNoTracking().AsQueryable();
        if (dc != null) warQ = warQ.Where(w => w.DealerCode == dc);
        var claims = await warQ.ToListAsync(ct);

        var pend = claims.Count(c => c.WarrantyStatus == SerWarrantyStatusCode.Pending);
        var sent = claims.Count(c => c.WarrantyStatus == SerWarrantyStatusCode.Sent);
        var conf = claims.Count(c => c.WarrantyStatus == SerWarrantyStatusCode.Confirmed);
        var acce = claims.Count(c => c.WarrantyStatus == SerWarrantyStatusCode.Accepted);
        var rev = claims.Count(c => c.WarrantyStatus == SerWarrantyStatusCode.HTCRevert);
        var rej = claims.Count(c => c.WarrantyStatus == SerWarrantyStatusCode.Rejected);
        var warDenom = acce + rej;
        var approvalRate = warDenom == 0 ? (claims.Count > 0 ? Math.Round(acce * 100.0 / claims.Count, 1) : 0.0) : Math.Round(acce * 100.0 / warDenom, 1);

        var warSummary = new WorkshopWarrantyMetricDto(
            claims.Count, pend, sent, conf, acce, rev, rej, approvalRate,
            claims.Sum(c => c.TotalAmount),
            claims.Where(c => c.WarrantyStatus == SerWarrantyStatusCode.Accepted).Sum(c => c.TotalAmount));

        return new WorkshopBiReportDto(
            DateTime.Now,
            dc ?? "TẤT CẢ ĐẠI LÝ",
            totalROs,
            activeROs,
            finishedROs,
            rejectedROs,
            ftfr,
            onTime,
            avgCycle,
            totalRev,
            funnel,
            bays,
            techMetrics.OrderByDescending(t => t.RoCount).ThenByDescending(t => t.LaborRevenue).ToList(),
            warSummary);
    }
}
