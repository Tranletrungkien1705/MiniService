using System.Collections.Concurrent;
using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;
using MiniService.Services;
using Serilog;
using VinaCore.Core.Data;

namespace MiniService.Endpoints;

public static class BayGanttWarrantyEndpoints
{
    private const int TotalShiftHoursPerBay = 9; // 08:00 - 17:00
    private static readonly SemaphoreSlim InitLock = new(1, 1);
    private static readonly ConcurrentDictionary<string, byte> InitializedDbs = new(StringComparer.Ordinal);
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private static readonly (string Code, string Name)[] WorkshopBays =
    [
        ("BAY-01", "Khoang 01 — Bảo dưỡng nhanh"),
        ("BAY-02", "Khoang 02 — Máy Gầm"),
        ("BAY-03", "Khoang 03 — Điện & Chẩn đoán"),
        ("BAY-04", "Khoang 04 — Đồng Sơn"),
        ("BAY-05", "Khoang 05 — Căn chỉnh góc đặt bánh xe"),
        ("BAY-06", "Khoang 06 — Kiểm định & Giao xe")
    ];

    public static IEndpointRouteBuilder MapBayGanttWarrantyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/bay-warranty")
            .WithTags("Bay Gantt FRT & OEM Warranty")
            .RequireAuthorization();

        group.MapGet("/summary", async (HttpContext http, AppDbContext db, CancellationToken ct) =>
        {
            var (conn, scope) = await EnsureReadyAsync(http, db, ct);
            var jobs = await QueryBayJobsInternalAsync(conn, scope, null, null, null, ct);
            var claims = await QueryWarrantyClaimsInternalAsync(conn, scope, null, null, null, ct);

            var bayList = await LoadBaysAsync(db, scope, ct);
            var totalSlotCapacity = bayList.Count * TotalShiftHoursPerBay;
            var occupiedSlots = jobs.Sum(j => Math.Max(0, j.DurationSlots));
            var bayCapacityPct = totalSlotCapacity == 0
                ? 0.0
                : Math.Min(100.0, Math.Round((double)occupiedSlots * 100.0 / totalSlotCapacity, 1));

            var activeBays = jobs
                .Where(j => string.Equals(j.Status, "ClockedIn", StringComparison.OrdinalIgnoreCase)
                         || string.Equals(j.Status, "Paused", StringComparison.OrdinalIgnoreCase))
                .Select(j => j.BayCode)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();

            var clockedJobs = jobs.Where(j => j.ActualHours > 0).ToList();
            var totalFrtHours = Math.Round(clockedJobs.Sum(j => j.FrtHours), 2);
            var totalActualHours = Math.Round(clockedJobs.Sum(j => j.ActualHours), 2);
            var avgFrtEfficiencyPct = totalActualHours > 0
                ? Math.Round(totalFrtHours * 100.0 / totalActualHours, 1)
                : 0.0;

            var draftClaims = claims.Count(c => string.Equals(c.OemStatus, "Draft", StringComparison.OrdinalIgnoreCase));
            var submittedClaims = claims.Count(c => string.Equals(c.OemStatus, "SubmittedToOem", StringComparison.OrdinalIgnoreCase));
            var underReviewClaims = claims.Count(c => string.Equals(c.OemStatus, "UnderReview", StringComparison.OrdinalIgnoreCase));
            var approvedClaims = claims.Count(c => string.Equals(c.OemStatus, "ApprovedReimbursed", StringComparison.OrdinalIgnoreCase));
            var rejectedClaims = claims.Count(c => string.Equals(c.OemStatus, "RejectedNeedsEvidence", StringComparison.OrdinalIgnoreCase));
            var pendingOemClaimsCount = submittedClaims + underReviewClaims;
            var decidedCount = approvedClaims + rejectedClaims;
            var oemApprovalRatePct = decidedCount == 0
                ? 0.0
                : Math.Round((double)approvedClaims * 100.0 / decidedCount, 1);

            var totalApprovedVnd = claims
                .Where(c => string.Equals(c.OemStatus, "ApprovedReimbursed", StringComparison.OrdinalIgnoreCase))
                .Sum(c => c.ApprovedAmountVnd);
            var totalClaimedVnd = claims.Sum(c => c.TotalClaimedVnd);
            var missingReturnPartCount = claims.Count(c => !c.FailedPartReturned);

            return Results.Ok(new
            {
                ok = true,
                canDecideClaims = scope.Dealer is null,
                bayCapacityPct,
                occupiedSlots,
                totalSlotCapacity,
                activeBays,
                totalBays = bayList.Count,
                totalBayJobs = jobs.Count,
                scheduledJobs = jobs.Count(j => string.Equals(j.Status, "Scheduled", StringComparison.OrdinalIgnoreCase)),
                clockedInJobs = jobs.Count(j => string.Equals(j.Status, "ClockedIn", StringComparison.OrdinalIgnoreCase)),
                pausedJobs = jobs.Count(j => string.Equals(j.Status, "Paused", StringComparison.OrdinalIgnoreCase)),
                completedJobs = jobs.Count(j => string.Equals(j.Status, "Completed", StringComparison.OrdinalIgnoreCase)),
                avgFrtEfficiencyPct,
                totalFrtHours,
                totalActualHours,
                totalWarrantyClaims = claims.Count,
                draftClaimsCount = draftClaims,
                submittedClaimsCount = submittedClaims,
                underReviewClaimsCount = underReviewClaims,
                pendingOemClaimsCount,
                approvedClaimsCount = approvedClaims,
                rejectedClaimsCount = rejectedClaims,
                missingReturnPartCount,
                oemApprovalRatePct,
                totalApprovedVnd,
                totalClaimedVnd
            });
        });

        group.MapGet("/bays", async (
            string? q,
            string? bayCode,
            string? status,
            HttpContext http,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var (conn, scope) = await EnsureReadyAsync(http, db, ct);
            var items = await QueryBayJobsInternalAsync(conn, scope, q, bayCode, status, ct);
            var bays = (await LoadBaysAsync(db, scope, ct)).Select(b => new { bayCode = b.Code, bayName = b.Name }).ToList();
            return Results.Ok(new { ok = true, items, total = items.Count, bays });
        });

        group.MapPost("/bays/{id:int}/clock-action", async (
            int id,
            BayClockActionRequest req,
            HttpContext http,
            AppDbContext db,
            CancellationToken ct) =>
        {
            if (req is null || string.IsNullOrWhiteSpace(req.Action))
            {
                return Results.BadRequest(new
                {
                    ok = false,
                    errorCode = "INVALID_CLOCK_ACTION",
                    error = "Vui lòng truyền thao tác chấm công hợp lệ: clock_in, pause hoặc complete."
                });
            }

            var action = req.Action.Trim().ToLowerInvariant().Replace('-', '_');
            if (action is not ("clock_in" or "pause" or "complete"))
            {
                return Results.BadRequest(new
                {
                    ok = false,
                    errorCode = "INVALID_CLOCK_ACTION",
                    error = $"Thao tác '{req.Action}' không hợp lệ. Chỉ chấp nhận: clock_in, pause, complete."
                });
            }

            var (conn, scope) = await EnsureReadyAsync(http, db, ct);
            var isPg = IsPostgres(db, conn);
            var existing = await GetBayJobByIdAsync(conn, scope, id, ct);
            if (existing is null)
                return Results.NotFound(new { ok = false, error = $"Không tìm thấy phiếu công việc khoang #{id}." });

            var nowUtc = DateTime.UtcNow.ToString("O");
            var actor = ResolveActor(http);
            var role = ResolveActorRole(http);

            if (existing.Status == "Completed")
                return Results.BadRequest(new { ok = false, errorCode = "JOB_COMPLETED", error = "Công việc đã hoàn thành, không bấm giờ lại được." });
            // Đang chạy mới dừng được, đang chạy thì không vào khoang lần nữa.
            var running = existing.Status == "ClockedIn";
            if (action == "clock_in" ? running : action == "pause" ? !running : existing.Status is not ("ClockedIn" or "Paused"))
                return Results.Conflict(new { ok = false, errorCode = "INVALID_BAY_TRANSITION", error = $"Việc {existing.JobCode} đang ở trạng thái {BayStatusVi(existing.Status)}, không thực hiện được thao tác này." });
            if (req.ActualHours is < 0 or > 200 || req.DeltaHours is < 0 or > 200)
                return Results.BadRequest(new { ok = false, errorCode = "INVALID_HOURS", error = "Giờ công phải từ 0 đến 200." });
            if (running && req.ActualHours is not > 0 && RunningHours(existing) is null)
                return Results.BadRequest(new { ok = false, errorCode = "HOURS_REQUIRED", error = "Việc này đã bấm giờ quá 24 tiếng, có thể quên bấm dừng. Nhập số giờ thực tế." });

            if (scope.Live && !await StampAssignmentAsync(db, existing.JobCode, action, actor, ct))
                return Results.NotFound(new { ok = false, error = "Phiếu phân công của công việc này không còn." });

            string nextStatus;
            string actionLabel;
            // ActualHours trả ra đã gồm lượt đang chạy, tính từ lúc bấm vào khoang.
            double nextActualHours = existing.ActualHours;
            string? nextClockedIn = existing.ClockedInAtUtc;
            string? nextCompleted = existing.CompletedAtUtc;

            switch (action)
            {
                case "clock_in":
                    nextStatus = "ClockedIn";
                    actionLabel = "Bấm giờ Vào khoang (FRT Clock-In)";
                    nextClockedIn = nowUtc;   // mốc của lượt này; giờ các lượt trước đã cộng trong ActualHours
                    nextCompleted = null;
                    if (req.ActualHours is > 0)
                        nextActualHours = Math.Round(req.ActualHours.Value, 2);
                    else if (req.DeltaHours is > 0)
                        nextActualHours = Math.Round(existing.ActualHours + req.DeltaHours.Value, 2);
                    break;

                case "pause":
                    nextStatus = "Paused";
                    actionLabel = "Tạm dừng bấm giờ khoang (FRT Pause)";
                    if (req.ActualHours is > 0)
                        nextActualHours = Math.Round(req.ActualHours.Value, 2);
                    else if (req.DeltaHours is > 0)
                        nextActualHours = Math.Round(existing.ActualHours + req.DeltaHours.Value, 2);
                    break;

                default: // complete
                    nextStatus = "Completed";
                    actionLabel = "Hoàn thành bấm giờ & chốt hiệu suất FRT";
                    nextClockedIn ??= nowUtc;
                    nextCompleted = nowUtc;
                    if (req.ActualHours is > 0)
                        nextActualHours = Math.Round(req.ActualHours.Value, 2);
                    else if (req.DeltaHours is > 0)
                        nextActualHours = Math.Round(existing.ActualHours + req.DeltaHours.Value, 2);
                    break;
            }

            var nextEfficiency = nextActualHours > 0
                ? Math.Round(existing.FrtHours * 100.0 / nextActualHours, 1)
                : 0.0;
            var nextTech = string.IsNullOrWhiteSpace(req.TechnicianName)
                ? existing.TechnicianName
                : req.TechnicianName.Trim();
            var nextNotes = string.IsNullOrWhiteSpace(req.Notes)
                ? existing.Notes
                : req.Notes.Trim();

            var beforeSnapshot = BuildBayAuditSnapshot(existing);
            var afterSnapshot = new Dictionary<string, object?>
            {
                ["status"] = nextStatus,
                ["technicianName"] = nextTech,
                ["frtHours"] = existing.FrtHours,
                ["actualHours"] = nextActualHours,
                ["efficiencyPct"] = nextEfficiency,
                ["clockedInAtUtc"] = nextClockedIn,
                ["completedAtUtc"] = nextCompleted,
                ["notes"] = nextNotes
            };

            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    UPDATE SvcBayJobs
                    SET Status = @status,
                        TechnicianName = @tech,
                        ActualHours = @actual,
                        EfficiencyPct = @eff,
                        ClockedInAtUtc = @clockIn,
                        CompletedAtUtc = @completedAt,
                        Notes = @notes,
                        UpdatedAtUtc = @updatedAt
                    WHERE Id = @id";
                VinaDbUtil.AddParameter(cmd, "@status", nextStatus);
                VinaDbUtil.AddParameter(cmd, "@tech", nextTech);
                VinaDbUtil.AddParameter(cmd, "@actual", nextActualHours);
                VinaDbUtil.AddParameter(cmd, "@eff", nextEfficiency);
                VinaDbUtil.AddParameter(cmd, "@clockIn", (object?)nextClockedIn ?? DBNull.Value);
                VinaDbUtil.AddParameter(cmd, "@completedAt", (object?)nextCompleted ?? DBNull.Value);
                VinaDbUtil.AddParameter(cmd, "@notes", nextNotes);
                VinaDbUtil.AddParameter(cmd, "@updatedAt", nowUtc);
                VinaDbUtil.AddParameter(cmd, "@id", id);
                await cmd.ExecuteNonQueryAsync(ct);
            }

            if (action == "clock_in") nextEfficiency = 0;
            var diffNote = string.IsNullOrWhiteSpace(req.Notes)
                ? $"{existing.BayCode} ({existing.RoCode}) · FRT {existing.FrtHours:0.##}h / Thực tế {nextActualHours:0.##}h = {nextEfficiency:0.#}%"
                : req.Notes.Trim();

            var diff = await AppendAuditLogAsync(
                conn, isPg, "BayJob", id, existing.JobCode,
                actionLabel, actor, role, nowUtc, diffNote, beforeSnapshot, afterSnapshot, ct);

            var updated = await GetBayJobByIdAsync(conn, scope, id, ct);
            return Results.Ok(new
            {
                ok = true,
                item = updated,
                diff,
                message = $"Đã cập nhật chấm công '{actionLabel}' cho {existing.RoCode} — Hiệu suất FRT: {nextEfficiency:0.#}%."
            });
        });

        group.MapGet("/warranty-claims", async (
            string? q,
            string? oemStatus,
            bool? missingReturnPart,
            HttpContext http,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var (conn, scope) = await EnsureReadyAsync(http, db, ct);
            var items = await QueryWarrantyClaimsInternalAsync(conn, scope, q, oemStatus, missingReturnPart, ct);
            return Results.Ok(new { ok = true, items, total = items.Count, canDecide = scope.Dealer is null });
        });

        group.MapPost("/warranty-claims", async (
            CreateWarrantyClaimRequest req,
            HttpContext http,
            AppDbContext db,
            CancellationToken ct) =>
        {
            if (req is null
                || string.IsNullOrWhiteSpace(req.RoCode)
                || string.IsNullOrWhiteSpace(req.Vin)
                || string.IsNullOrWhiteSpace(req.DefectCode))
            {
                return Results.BadRequest(new
                {
                    ok = false,
                    errorCode = "MISSING_REQUIRED_FIELDS",
                    error = "Vui lòng nhập đầy đủ Số RO (roCode), Số khung (vin) và Mã lỗi hư hỏng (defectCode)."
                });
            }

            if (req.LaborFrtClaimedVnd < 0 || req.PartsClaimedVnd < 0 || req.LaborFrtHours is < 0 or > 200)
                return Results.BadRequest(new { ok = false, errorCode = "INVALID_AMOUNT", error = "Tiền công, tiền phụ tùng và giờ công không được âm." });
            var laborVnd = Math.Round(req.LaborFrtClaimedVnd, 0, MidpointRounding.AwayFromZero);
            var partsVnd = Math.Round(req.PartsClaimedVnd, 0, MidpointRounding.AwayFromZero);
            if (laborVnd + partsVnd <= 0)
                return Results.BadRequest(new { ok = false, errorCode = "INVALID_AMOUNT", error = "Nhập số tiền đề nghị bồi hoàn lớn hơn 0." });

            var (ro, roError) = await SvcScope.FindRoAsync(db, req.RoCode, req.Vin, ct);
            if (ro is null) return Results.BadRequest(new { ok = false, errorCode = "INVALID_RO", error = roError });

            var (conn, scope) = await EnsureReadyAsync(http, db, ct);
            var isPg = IsPostgres(db, conn);

            // Khóa lệnh từ lúc tính phần còn lại tới lúc ghi: hai người lập cùng lúc không đòi vượt phần bảo hành.
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await RoService.LockRoAsync(db, ro.Id);

            // Chỉ đòi phần bảo hành ghi trên lệnh, trừ phần đã đòi ở các yêu cầu khác của cùng lệnh.
            var others = (await QueryWarrantyClaimsInternalAsync(conn, scope with { Dealer = null }, ro.Code, null, null, ct))
                .Where(c => c.RoCode.Equals(ro.Code, StringComparison.OrdinalIgnoreCase)).ToList();
            var dup = others.FirstOrDefault(c => c.DefectCode.Equals(req.DefectCode.Trim(), StringComparison.OrdinalIgnoreCase)
                && c.FailedPartCode.Equals((req.FailedPartCode ?? "").Trim(), StringComparison.OrdinalIgnoreCase)
                && c.FailedPartSerial.Equals((req.FailedPartSerial ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
            if (dup is not null)
                return Results.Conflict(new { ok = false, errorCode = "DUPLICATE_CLAIM", error = $"Lệnh {ro.Code} đã có yêu cầu {dup.ClaimCode} cho cùng mã lỗi và phụ tùng." });
            decimal Warranty(LineType type) => ro.Lines.Where(l => l.Type == type && string.Equals(l.ExpenseType, "ROWARRANTY", StringComparison.OrdinalIgnoreCase)).Sum(l => l.AfterVatAmount);
            foreach (var (label, asked, limit) in new[]
            {
                ("tiền công", laborVnd, Warranty(LineType.Labor) - others.Sum(c => c.LaborFrtClaimedVnd)),
                ("tiền phụ tùng", partsVnd, Warranty(LineType.Part) - others.Sum(c => c.PartsClaimedVnd))
            })
                if (asked > Math.Round(Math.Max(0, limit), 0, MidpointRounding.AwayFromZero))
                    return Results.BadRequest(new { ok = false, errorCode = "CLAIM_OVER_RO", error = $"Đề nghị {label} {asked:N0} đ vượt phần bảo hành còn lại trên lệnh {ro.Code} ({Math.Max(0, limit):N0} đ)." });

            var nowUtc = DateTime.UtcNow.ToString("O");
            var actor = ResolveActor(http);
            var role = ResolveActorRole(http);

            string claimCode;
            var autoCode = string.IsNullOrWhiteSpace(req.ClaimCode);
            var codePrefix = $"WC-{DateTime.UtcNow.AddHours(7):yyyy}-";
            if (!string.IsNullOrWhiteSpace(req.ClaimCode))
            {
                claimCode = req.ClaimCode.Trim().ToUpperInvariant();
                await using var chk = conn.CreateCommand();
                chk.CommandText = "SELECT COUNT(1) FROM SvcWarrantyClaims WHERE UPPER(ClaimCode) = UPPER(@code)";
                VinaDbUtil.AddParameter(chk, "@code", claimCode);
                if (Convert.ToInt64(await chk.ExecuteScalarAsync(ct)) > 0)
                {
                    return Results.Conflict(new
                    {
                        ok = false,
                        errorCode = "DUPLICATE_CLAIM_CODE",
                        error = $"Mã hồ sơ bảo hành '{claimCode}' đã tồn tại."
                    });
                }
            }
            else
            {
                await using var cnt = conn.CreateCommand();
                cnt.CommandText = $"SELECT COUNT(1) FROM SvcWarrantyClaims WHERE ClaimCode LIKE '{codePrefix}%'";
                claimCode = await NextClaimCodeAsync(conn, codePrefix, Convert.ToInt32(await cnt.ExecuteScalarAsync(ct)) + 1, ct);
            }

            var totalVnd = laborVnd + partsVnd;
            var returned = req.FailedPartReturned;
            var returnedAt = returned ? nowUtc : null;

            int newId;
            await using (var ins = conn.CreateCommand())
            {
                ins.CommandText = isPg
                    ? @"INSERT INTO SvcWarrantyClaims
                        (ClaimCode, RoCode, PlateNo, Vin, ModelName, CustomerName,
                         DefectCode, DefectDescription, FailedPartCode, FailedPartName, FailedPartSerial,
                         LaborFrtHours, LaborFrtClaimedVnd, PartsClaimedVnd, TotalClaimedVnd,
                         FailedPartReturned, PartReturnedAtUtc, PartReturnTrackingNo,
                         OemStatus, ApprovedAmountVnd, OemDecisionNote, WaiverReason,
                         SubmittedAtUtc, DecidedAtUtc, UpdatedAtUtc, OrgId, DealerCode)
                        VALUES
                        (@code, @ro, @plate, @vin, @model, @cus,
                         @defCode, @defDesc, @partCode, @partName, @partSerial,
                         @laborHrs, @laborVnd, @partsVnd, @totalVnd,
                         @returned, @returnedAt, @tracking,
                         'Draft', 0, '', '',
                         NULL, NULL, @updatedAt, @org, @dealer)
                        RETURNING Id;"
                    : @"INSERT INTO SvcWarrantyClaims
                        (ClaimCode, RoCode, PlateNo, Vin, ModelName, CustomerName,
                         DefectCode, DefectDescription, FailedPartCode, FailedPartName, FailedPartSerial,
                         LaborFrtHours, LaborFrtClaimedVnd, PartsClaimedVnd, TotalClaimedVnd,
                         FailedPartReturned, PartReturnedAtUtc, PartReturnTrackingNo,
                         OemStatus, ApprovedAmountVnd, OemDecisionNote, WaiverReason,
                         SubmittedAtUtc, DecidedAtUtc, UpdatedAtUtc, OrgId, DealerCode)
                        VALUES
                        (@code, @ro, @plate, @vin, @model, @cus,
                         @defCode, @defDesc, @partCode, @partName, @partSerial,
                         @laborHrs, @laborVnd, @partsVnd, @totalVnd,
                         @returned, @returnedAt, @tracking,
                         'Draft', 0, '', '',
                         NULL, NULL, @updatedAt, @org, @dealer);
                        SELECT last_insert_rowid();";

                VinaDbUtil.AddParameter(ins, "@code", claimCode);
                VinaDbUtil.AddParameter(ins, "@org", scope.Org);
                VinaDbUtil.AddParameter(ins, "@dealer", ro.DealerCode ?? scope.Dealer ?? "");
                VinaDbUtil.AddParameter(ins, "@ro", ro.Code);
                VinaDbUtil.AddParameter(ins, "@plate", ro.PlateNo ?? ro.Car?.Plate ?? "");
                VinaDbUtil.AddParameter(ins, "@vin", req.Vin.Trim().ToUpperInvariant());
                VinaDbUtil.AddParameter(ins, "@model", ro.ModelName ?? ro.Car?.Model ?? "");
                VinaDbUtil.AddParameter(ins, "@cus", ro.CusName ?? ro.Customer?.Name ?? "");
                VinaDbUtil.AddParameter(ins, "@defCode", req.DefectCode.Trim().ToUpperInvariant());
                VinaDbUtil.AddParameter(ins, "@defDesc", (req.DefectDescription ?? "").Trim());
                VinaDbUtil.AddParameter(ins, "@partCode", (req.FailedPartCode ?? string.Empty).Trim().ToUpperInvariant());
                VinaDbUtil.AddParameter(ins, "@partName", (req.FailedPartName ?? "").Trim());
                VinaDbUtil.AddParameter(ins, "@partSerial", (req.FailedPartSerial ?? "").Trim().ToUpperInvariant());
                VinaDbUtil.AddParameter(ins, "@laborHrs", Math.Round(req.LaborFrtHours, 2));
                VinaDbUtil.AddParameter(ins, "@laborVnd", (double)laborVnd);
                VinaDbUtil.AddParameter(ins, "@partsVnd", (double)partsVnd);
                VinaDbUtil.AddParameter(ins, "@totalVnd", (double)totalVnd);
                VinaDbUtil.AddParameter(ins, "@returned", returned ? 1 : 0);
                VinaDbUtil.AddParameter(ins, "@returnedAt", (object?)returnedAt ?? DBNull.Value);
                VinaDbUtil.AddParameter(ins, "@tracking", (req.PartReturnTrackingNo ?? string.Empty).Trim());
                VinaDbUtil.AddParameter(ins, "@updatedAt", nowUtc);

                // Hai người lập cùng lúc lấy trùng số: thử số kế tiếp thay vì trả lỗi 500.
                for (var attempt = 0; ; attempt++)
                {
                    await tx.CreateSavepointAsync("claim", ct);
                    try { newId = Convert.ToInt32(await ins.ExecuteScalarAsync(ct)); break; }
                    catch (DbException) when (attempt < 10)
                    {
                        await tx.RollbackToSavepointAsync("claim", ct);   // PostgreSQL bỏ cả giao dịch nếu không lùi về đây
                        if (!await ClaimCodeExistsAsync(conn, claimCode, ct)) throw;
                        if (!autoCode)
                            return Results.Conflict(new { ok = false, errorCode = "DUPLICATE_CLAIM_CODE", error = $"Mã hồ sơ bảo hành '{claimCode}' đã tồn tại." });
                        claimCode = await NextClaimCodeAsync(conn, codePrefix, int.Parse(claimCode[codePrefix.Length..]) + 1, ct);
                        ins.Parameters["@code"].Value = claimCode;
                    }
                }
            }

            var created = await GetWarrantyClaimByIdAsync(conn, scope, newId, ct);
            var diff = await AppendAuditLogAsync(
                conn, isPg, "WarrantyClaim", newId, claimCode,
                "Khởi tạo hồ sơ Yêu cầu Bảo hành Hãng (OEM)",
                actor, role, nowUtc,
                $"Liên kết RO {req.RoCode.Trim().ToUpperInvariant()} · Mã lỗi {req.DefectCode.Trim().ToUpperInvariant()}",
                new Dictionary<string, object?> { ["oemStatus"] = null, ["failedPartReturned"] = false, ["approvedAmountVnd"] = 0m },
                created is not null ? BuildWarrantyAuditSnapshot(created) : new Dictionary<string, object?> { ["oemStatus"] = "Draft" },
                ct);

            await tx.CommitAsync(ct);
            return Results.Created($"/api/v1/bay-warranty/warranty-claims/{newId}", new
            {
                ok = true,
                item = created,
                diff,
                message = $"Đã lập hồ sơ bảo hành Hãng {claimCode} cho RO {req.RoCode.Trim().ToUpperInvariant()}."
            });
        });

        group.MapPost("/warranty-claims/{id:int}/transition", async (
            int id,
            WarrantyTransitionRequest req,
            HttpContext http,
            AppDbContext db,
            CancellationToken ct) =>
        {
            if (req is null)
                return Results.BadRequest(new { ok = false, error = "Thiếu dữ liệu cập nhật trạng thái hồ sơ bảo hành." });

            var (conn, scope) = await EnsureReadyAsync(http, db, ct);
            var isPg = IsPostgres(db, conn);
            var existing = await GetWarrantyClaimByIdAsync(conn, scope, id, ct);
            if (existing is null)
                return Results.NotFound(new { ok = false, error = $"Không tìm thấy hồ sơ bảo hành Hãng #{id}." });

            var targetStatus = string.IsNullOrWhiteSpace(req.TargetStatus)
                ? existing.OemStatus
                : NormalizeWarrantyStatus(req.TargetStatus);
            if (targetStatus is null)
            {
                return Results.BadRequest(new
                {
                    ok = false,
                    errorCode = "INVALID_WARRANTY_STATUS",
                    error = $"Trạng thái '{req.TargetStatus}' không hợp lệ. Chấp nhận: Draft, SubmittedToOem, UnderReview, ApprovedReimbursed, RejectedNeedsEvidence."
                });
            }

            var isHq = scope.Dealer is null;
            if (targetStatus is "UnderReview" or "ApprovedReimbursed" or "RejectedNeedsEvidence" && targetStatus != existing.OemStatus && !isHq)
                return Results.Json(new { ok = false, errorCode = "HQ_ONLY", error = "Chỉ Hãng được thẩm định, duyệt tiền hoặc từ chối yêu cầu bồi hoàn." }, statusCode: StatusCodes.Status403Forbidden);
            if (!CanMoveClaim(existing.OemStatus, targetStatus))
                return Results.Conflict(new { ok = false, errorCode = "INVALID_TRANSITION", error = $"Yêu cầu {existing.ClaimCode} không chuyển được từ {existing.OemStatus} sang {targetStatus}." });
            var editable = existing.OemStatus is "Draft" or "RejectedNeedsEvidence";
            if (!editable && !isHq && (req.FailedPartReturned.HasValue || req.PartReturnTrackingNo is not null || !string.IsNullOrWhiteSpace(req.WaiverReason)))
                return Results.Conflict(new { ok = false, errorCode = "CLAIM_LOCKED", error = $"Yêu cầu {existing.ClaimCode} đã gửi Hãng, không sửa được phần trả phụ tùng." });
            if (targetStatus == "RejectedNeedsEvidence" && targetStatus != existing.OemStatus && string.IsNullOrWhiteSpace(req.Note))
                return Results.BadRequest(new { ok = false, errorCode = "REASON_REQUIRED", error = "Nhập lý do từ chối để đại lý biết cần bổ sung gì." });
            if (targetStatus == "ApprovedReimbursed" && targetStatus != existing.OemStatus)
            {
                if (req.ApprovedAmountVnd is not { } approved)
                    return Results.BadRequest(new { ok = false, errorCode = "INVALID_APPROVED_AMOUNT", error = "Nhập số tiền duyệt (ghi 0 nếu không bồi hoàn)." });
                if (approved < 0 || approved > existing.TotalClaimedVnd)
                    return Results.BadRequest(new { ok = false, errorCode = "INVALID_APPROVED_AMOUNT", error = $"Số tiền duyệt phải từ 0 đến {existing.TotalClaimedVnd:N0} đ (số đại lý đề nghị)." });
            }

            var nextReturned = req.FailedPartReturned ?? existing.FailedPartReturned;
            var waiverReason = string.IsNullOrWhiteSpace(req.WaiverReason)
                ? existing.WaiverReason
                : req.WaiverReason.Trim();

            // Hard business guard: Cannot submit to OEM unless failed part is physically returned OR explicit waiverReason supplied
            if (string.Equals(targetStatus, "SubmittedToOem", StringComparison.OrdinalIgnoreCase)
                && !nextReturned
                && string.IsNullOrWhiteSpace(waiverReason))
            {
                return Results.BadRequest(new
                {
                    ok = false,
                    errorCode = "FAILED_PART_NOT_RETURNED",
                    error = $"Chặn gửi Hãng ({existing.ClaimCode}): Bắt buộc xác nhận đã hoàn trả phụ tùng hỏng ({existing.FailedPartSerial}) về kho Hãng trước khi nộp hồ sơ, hoặc nhập lý do miễn trả (waiverReason)."
                });
            }

            var nowUtc = DateTime.UtcNow.ToString("O");
            var actor = ResolveActor(http);
            var role = ResolveActorRole(http);

            var nextTracking = req.PartReturnTrackingNo is not null
                ? req.PartReturnTrackingNo.Trim()
                : existing.PartReturnTrackingNo;

            var nextReturnedAt = nextReturned
                ? (existing.PartReturnedAtUtc ?? nowUtc)
                : null;

            var changed = targetStatus != existing.OemStatus;
            var nextSubmittedAt = changed && targetStatus == "SubmittedToOem"
                ? nowUtc
                : existing.SubmittedAtUtc;

            var nextDecidedAt = changed && targetStatus is "ApprovedReimbursed" or "RejectedNeedsEvidence"
                ? nowUtc
                : existing.DecidedAtUtc;

            var nextApprovedVnd = existing.ApprovedAmountVnd;
            if (changed && targetStatus == "ApprovedReimbursed")
            {
                nextApprovedVnd = req.ApprovedAmountVnd!.Value;
            }
            else if (string.Equals(targetStatus, "RejectedNeedsEvidence", StringComparison.OrdinalIgnoreCase))
            {
                nextApprovedVnd = 0m;
            }

            var nextNote = string.IsNullOrWhiteSpace(req.Note)
                ? existing.OemDecisionNote
                : req.Note.Trim();

            var beforeSnapshot = BuildWarrantyAuditSnapshot(existing);
            var afterSnapshot = new Dictionary<string, object?>
            {
                ["oemStatus"] = targetStatus,
                ["failedPartReturned"] = nextReturned,
                ["partReturnTrackingNo"] = nextTracking,
                ["approvedAmountVnd"] = nextApprovedVnd,
                ["waiverReason"] = waiverReason,
                ["oemDecisionNote"] = nextNote,
                ["submittedAtUtc"] = nextSubmittedAt,
                ["decidedAtUtc"] = nextDecidedAt
            };

            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    UPDATE SvcWarrantyClaims
                    SET FailedPartReturned = @returned,
                        PartReturnedAtUtc = @returnedAt,
                        PartReturnTrackingNo = @tracking,
                        OemStatus = @status,
                        ApprovedAmountVnd = @approved,
                        OemDecisionNote = @note,
                        WaiverReason = @waiver,
                        SubmittedAtUtc = @submittedAt,
                        DecidedAtUtc = @decidedAt,
                        UpdatedAtUtc = @updatedAt
                    WHERE Id = @id AND OemStatus = @old";
                VinaDbUtil.AddParameter(cmd, "@old", existing.OemStatus);
                VinaDbUtil.AddParameter(cmd, "@returned", nextReturned ? 1 : 0);
                VinaDbUtil.AddParameter(cmd, "@returnedAt", (object?)nextReturnedAt ?? DBNull.Value);
                VinaDbUtil.AddParameter(cmd, "@tracking", nextTracking);
                VinaDbUtil.AddParameter(cmd, "@status", targetStatus);
                VinaDbUtil.AddParameter(cmd, "@approved", (double)nextApprovedVnd);
                VinaDbUtil.AddParameter(cmd, "@note", nextNote);
                VinaDbUtil.AddParameter(cmd, "@waiver", waiverReason);
                VinaDbUtil.AddParameter(cmd, "@submittedAt", (object?)nextSubmittedAt ?? DBNull.Value);
                VinaDbUtil.AddParameter(cmd, "@decidedAt", (object?)nextDecidedAt ?? DBNull.Value);
                VinaDbUtil.AddParameter(cmd, "@updatedAt", nowUtc);
                VinaDbUtil.AddParameter(cmd, "@id", id);
                if (await cmd.ExecuteNonQueryAsync(ct) == 0)
                    return Results.Conflict(new { ok = false, errorCode = "CLAIM_CHANGED", error = $"Yêu cầu {existing.ClaimCode} vừa được người khác xử lý, vui lòng tải lại." });
            }

            var actionLabel = ResolveWarrantyActionLabel(existing.OemStatus, targetStatus, existing.FailedPartReturned, nextReturned);
            var diffNote = !string.IsNullOrWhiteSpace(req.Note)
                ? req.Note.Trim()
                : !string.IsNullOrWhiteSpace(req.WaiverReason)
                    ? $"Miễn trả phụ tùng hỏng: {req.WaiverReason.Trim()}"
                    : $"{existing.ClaimCode} ({existing.RoCode}) → {targetStatus}";

            var diff = await AppendAuditLogAsync(
                conn, isPg, "WarrantyClaim", id, existing.ClaimCode,
                actionLabel, actor, role, nowUtc, diffNote, beforeSnapshot, afterSnapshot, ct);

            var updated = await GetWarrantyClaimByIdAsync(conn, scope, id, ct);
            return Results.Ok(new
            {
                ok = true,
                item = updated,
                diff,
                message = $"Đã cập nhật hồ sơ {existing.ClaimCode}: {actionLabel}."
            });
        });

        group.MapPost("/warranty-claims/batch-submit", async (
            BatchSubmitWarrantyRequest req,
            HttpContext http,
            AppDbContext db,
            CancellationToken ct) =>
        {
            if (req?.Ids is null || req.Ids.Count == 0)
            {
                return Results.BadRequest(new
                {
                    ok = false,
                    errorCode = "EMPTY_SELECTION",
                    error = "Vui lòng chọn ít nhất 1 hồ sơ bảo hành để gửi lên Hãng."
                });
            }

            var (conn, scope) = await EnsureReadyAsync(http, db, ct);
            var isPg = IsPostgres(db, conn);
            var actor = ResolveActor(http);
            var role = ResolveActorRole(http);
            var nowUtc = DateTime.UtcNow.ToString("O");
            var batchNote = string.IsNullOrWhiteSpace(req.Note)
                ? "Gửi hồ sơ Yêu cầu Bảo hành hàng loạt lên Cổng OEM Hãng."
                : req.Note.Trim();

            var submittedIds = new List<int>();
            var skippedIds = new List<int>();
            var skippedReasons = new List<object>();
            var updatedItems = new List<WarrantyClaimDto>();

            foreach (var id in req.Ids.Distinct())
            {
                var existing = await GetWarrantyClaimByIdAsync(conn, scope, id, ct);
                if (existing is null)
                {
                    skippedIds.Add(id);
                    skippedReasons.Add(new { id, reason = "Không tồn tại hồ sơ." });
                    continue;
                }

                var eligibleStatus = string.Equals(existing.OemStatus, "Draft", StringComparison.OrdinalIgnoreCase)
                                  || string.Equals(existing.OemStatus, "RejectedNeedsEvidence", StringComparison.OrdinalIgnoreCase);
                if (!eligibleStatus)
                {
                    skippedIds.Add(id);
                    skippedReasons.Add(new { id, claimCode = existing.ClaimCode, reason = $"Trạng thái hiện tại ({existing.OemStatus}) không thuộc diện gửi mới." });
                    continue;
                }

                if (!existing.FailedPartReturned && string.IsNullOrWhiteSpace(existing.WaiverReason))
                {
                    skippedIds.Add(id);
                    skippedReasons.Add(new { id, claimCode = existing.ClaimCode, errorCode = "FAILED_PART_NOT_RETURNED", reason = "Chưa xác nhận trả phụ tùng hỏng về Hãng." });
                    continue;
                }

                var beforeSnapshot = BuildWarrantyAuditSnapshot(existing);
                var afterSnapshot = new Dictionary<string, object?>
                {
                    ["oemStatus"] = "SubmittedToOem",
                    ["failedPartReturned"] = existing.FailedPartReturned,
                    ["partReturnTrackingNo"] = existing.PartReturnTrackingNo,
                    ["approvedAmountVnd"] = existing.ApprovedAmountVnd,
                    ["waiverReason"] = existing.WaiverReason,
                    ["oemDecisionNote"] = batchNote,
                    ["submittedAtUtc"] = nowUtc,
                    ["decidedAtUtc"] = existing.DecidedAtUtc
                };

                await using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        UPDATE SvcWarrantyClaims
                        SET OemStatus = 'SubmittedToOem',
                            OemDecisionNote = @note,
                            SubmittedAtUtc = @submittedAt,
                            UpdatedAtUtc = @updatedAt
                        WHERE Id = @id AND OemStatus IN ('Draft', 'RejectedNeedsEvidence')";
                    VinaDbUtil.AddParameter(cmd, "@note", batchNote);
                    VinaDbUtil.AddParameter(cmd, "@submittedAt", nowUtc);
                    VinaDbUtil.AddParameter(cmd, "@updatedAt", nowUtc);
                    VinaDbUtil.AddParameter(cmd, "@id", id);
                    if (await cmd.ExecuteNonQueryAsync(ct) == 0)
                    {
                        skippedIds.Add(id);
                        skippedReasons.Add(new { id, claimCode = existing.ClaimCode, reason = "Vừa được người khác xử lý." });
                        continue;
                    }
                }

                await AppendAuditLogAsync(
                    conn, isPg, "WarrantyClaim", id, existing.ClaimCode,
                    "Gửi hồ sơ Bảo hành lên Hãng (Hàng loạt)",
                    actor, role, nowUtc, batchNote, beforeSnapshot, afterSnapshot, ct);

                submittedIds.Add(id);
                var fresh = await GetWarrantyClaimByIdAsync(conn, scope, id, ct);
                if (fresh is not null) updatedItems.Add(fresh);
            }

            if (submittedIds.Count == 0)
            {
                return Results.BadRequest(new
                {
                    ok = false,
                    errorCode = "FAILED_PART_NOT_RETURNED",
                    error = "Không có hồ sơ hợp lệ để gửi Hãng (yêu cầu ở trạng thái Nháp/Cần bổ sung và đã hoàn trả phụ tùng hỏng).",
                    skippedIds,
                    skippedReasons
                });
            }

            return Results.Ok(new
            {
                ok = true,
                submittedCount = submittedIds.Count,
                skippedCount = skippedIds.Count,
                submittedIds,
                skippedIds,
                skippedReasons,
                items = updatedItems,
                message = $"Đã gửi thành công {submittedIds.Count} hồ sơ bảo hành lên Hãng" +
                          (skippedIds.Count > 0 ? $" (bỏ qua {skippedIds.Count} hồ sơ chưa đủ điều kiện)." : ".")
            });
        });

        group.MapGet("/audit", async (
            string? entityType,
            int? entityId,
            int? limit,
            HttpContext http,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var (conn, scope) = await EnsureReadyAsync(http, db, ct);
            var take = Math.Clamp(limit ?? 50, 1, 200);
            var items = await QueryAuditLogsInternalAsync(conn, scope, entityType, entityId, take, ct);
            return Results.Ok(new { ok = true, items, total = items.Count });
        });

        return app;
    }

    private static string? NormalizeWarrantyStatus(string raw) => raw.Trim().ToLowerInvariant() switch
    {
        "draft" => "Draft",
        "submittedtooem" or "submitted_to_oem" => "SubmittedToOem",
        "underreview" or "under_review" => "UnderReview",
        "approvedreimbursed" or "approved_reimbursed" => "ApprovedReimbursed",
        "rejectedneedsevidence" or "rejected_needs_evidence" => "RejectedNeedsEvidence",
        _ => null
    };

    private static bool CanMoveClaim(string from, string to) => from == to ? from != "ApprovedReimbursed" : (from, to) switch
    {
        ("Draft" or "RejectedNeedsEvidence", "SubmittedToOem") => true,
        ("SubmittedToOem", "UnderReview" or "ApprovedReimbursed" or "RejectedNeedsEvidence") => true,
        ("UnderReview", "ApprovedReimbursed" or "RejectedNeedsEvidence") => true,
        _ => false
    };

    private static string ResolveWarrantyActionLabel(string oldStatus, string newStatus, bool oldReturned, bool newReturned)
    {
        if (string.Equals(oldStatus, newStatus, StringComparison.OrdinalIgnoreCase) && oldReturned != newReturned)
            return newReturned ? "Xác nhận đã trả phụ tùng hỏng về Hãng" : "Hủy xác nhận trả phụ tùng hỏng";

        return newStatus switch
        {
            "SubmittedToOem" => "Gửi hồ sơ Bảo hành lên Hãng (OEM)",
            "UnderReview" => "Hãng tiếp nhận thẩm định kỹ thuật",
            "ApprovedReimbursed" => "Hãng duyệt quyết toán bồi hoàn bảo hành",
            "RejectedNeedsEvidence" => "Hãng từ chối / Yêu cầu bổ sung chứng cứ",
            _ => "Cập nhật hồ sơ Bảo hành Hãng"
        };
    }

    private static Dictionary<string, object?> BuildBayAuditSnapshot(BayJobDto row) => new()
    {
        ["status"] = row.Status,
        ["technicianName"] = row.TechnicianName,
        ["frtHours"] = row.FrtHours,
        ["actualHours"] = row.ActualHours,
        ["efficiencyPct"] = row.EfficiencyPct,
        ["clockedInAtUtc"] = row.ClockedInAtUtc,
        ["completedAtUtc"] = row.CompletedAtUtc,
        ["notes"] = row.Notes
    };

    private static Dictionary<string, object?> BuildWarrantyAuditSnapshot(WarrantyClaimDto row) => new()
    {
        ["oemStatus"] = row.OemStatus,
        ["failedPartReturned"] = row.FailedPartReturned,
        ["partReturnTrackingNo"] = row.PartReturnTrackingNo,
        ["approvedAmountVnd"] = row.ApprovedAmountVnd,
        ["waiverReason"] = row.WaiverReason,
        ["oemDecisionNote"] = row.OemDecisionNote,
        ["submittedAtUtc"] = row.SubmittedAtUtc,
        ["decidedAtUtc"] = row.DecidedAtUtc
    };

    private static string ResolveActor(HttpContext http) =>
        http.User.FindFirst("name")?.Value
        ?? http.User.Identity?.Name
        ?? http.User.FindFirst(ClaimTypes.Name)?.Value
        ?? http.User.FindFirst("email")?.Value
        ?? "Quản đốc xưởng 3S";

    private static string ResolveActorRole(HttpContext http) =>
        http.User.FindFirst("role")?.Value
        ?? http.User.FindFirst(ClaimTypes.Role)?.Value
        ?? "WorkshopForeman";

    private static bool IsPostgres(AppDbContext db, DbConnection conn) =>
        db.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true
        || conn.GetType().Name.Contains("Npgsql", StringComparison.OrdinalIgnoreCase);

    private static async Task<(DbConnection Conn, Scope Scope)> EnsureReadyAsync(HttpContext http, AppDbContext db, CancellationToken ct)
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        var isPg = IsPostgres(db, conn);
        var isMem = !isPg && VinaDbUtil.IsSqliteInMemory(conn.ConnectionString);
        var key = isMem
            ? $"mem:{RuntimeHelpers.GetHashCode(conn)}"
            : $"{(isPg ? "pg" : "sq")}:{conn.ConnectionString}";

        var of = SvcScope.Of(http);
        var scope = new Scope(of.Org, of.Dealer, await HasRosAsync(db, ct));
        if (!InitializedDbs.ContainsKey(key))
        {
            await InitLock.WaitAsync(ct);
            try
            {
                if (!InitializedDbs.ContainsKey(key))
                {
                    await CreateTablesAsync(conn, isPg, ct);
                    await SvcSchema.AddColumnAsync(conn, isPg, "SvcBayJobs", "WorkDate", "TEXT NOT NULL DEFAULT ''", ct);
                    var oldClaims = false;
                    foreach (var table in new[] { "SvcBayJobs", "SvcWarrantyClaims" })
                    {
                        await SvcSchema.AddColumnAsync(conn, isPg, table, "OrgId", SvcSchema.OrgDefault, ct);
                        oldClaims = await SvcSchema.AddColumnAsync(conn, isPg, table, "DealerCode", "TEXT NOT NULL DEFAULT 'VNN054'", ct);
                    }
                    if (scope.Live && oldClaims) await FillOldClaimsAsync(conn, isPg, ct);
                    if (!scope.Live) await SeedInitialDataAsync(conn, isPg, ct);
                    InitializedDbs[key] = 1;
                }
            }
            finally
            {
                InitLock.Release();
            }
        }

        if (scope.Live) await SyncAssignmentsAsync(conn, db, scope, ct);
        return (conn, scope);
    }

    /// <summary>Phạm vi của phiên. Live = hệ thống đã có lệnh sửa chữa thật, khi đó không hiện dữ liệu mẫu.</summary>
    private readonly record struct Scope(string Org, string? Dealer, bool Live)
    {
        public void Bind(DbCommand cmd) => new SvcScope(Org, Dealer).Bind(cmd);
        public string Jobs => SvcScope.Filter + (Live ? $" AND JobCode LIKE 'PC-%' AND WorkDate = '{DateTime.Today:yyyy-MM-dd}'" : "");
        public string Claims => SvcScope.Filter + (Live ? " AND NOT (ClaimCode BETWEEN 'WC-2026-001' AND 'WC-2026-008' AND RoCode LIKE 'RO-2026-08__')" : "");
    }

    private static async Task<bool> HasRosAsync(AppDbContext db, CancellationToken ct)
    {
        try { return await db.ROs.IgnoreQueryFilters().AnyAsync(ct); }
        catch (DbException) { return false; } // cơ sở dữ liệu chưa có bảng lệnh sửa chữa
    }

    /// <summary>Hồ sơ có trước khi thêm cột: lấy tổ chức và đại lý theo lệnh cùng số. Không khớp lệnh nào thì chỉ Hãng thấy.</summary>
    private static async Task FillOldClaimsAsync(DbConnection conn, bool isPg, CancellationToken ct)
    {
        var org = isPg ? "r.\"OrgId\"::text" : "lower(r.\"OrgId\")";
        await using var fill = conn.CreateCommand();
        fill.CommandText = $"""
            UPDATE SvcWarrantyClaims SET
                DealerCode = COALESCE((SELECT r."DealerCode" FROM "ROs" r WHERE r."Code" = SvcWarrantyClaims.RoCode LIMIT 1), ''),
                OrgId = COALESCE((SELECT {org} FROM "ROs" r WHERE r."Code" = SvcWarrantyClaims.RoCode LIMIT 1), OrgId)
            """;
        await fill.ExecuteNonQueryAsync(ct);
    }

    private static async Task<List<(string Code, string Name)>> LoadBaysAsync(AppDbContext db, Scope scope, CancellationToken ct)
    {
        if (!scope.Live) return [.. WorkshopBays];
        var rows = await db.SerCavities.AsNoTracking().Where(x => x.IsActive == "1").OrderBy(x => x.DealerCode).ThenBy(x => x.CavityNo)
            .Select(x => new { x.DealerCode, x.CavityNo, x.CavityName }).ToListAsync(ct);
        return rows.Select(x => (BayCode(scope.Dealer, x.DealerCode, x.CavityNo), x.CavityName)).ToList();
    }

    // Hãng xem nhiều đại lý nên mã khoang phải kèm mã đại lý.
    private static string BayCode(string? viewer, string? dealer, string no) => viewer is null ? $"{dealer}/{no}" : no;

    private static string BayExpr(Scope s) => s.Live && s.Dealer is null ? "(DealerCode || '/' || BayCode)" : "BayCode";

    private static readonly string[] Stages = ["SCC", "SCD", "SCN", "SCS", "SCDB", "SCLR", "SCKSC"];

    /// <summary>Đưa phân công khoang trong ngày vào bảng bấm giờ. Trạng thái bấm giờ đã có được giữ nguyên.</summary>
    private static async Task SyncAssignmentsAsync(DbConnection conn, AppDbContext db, Scope scope, CancellationToken ct)
    {
        var day = DateTime.Today;
        var next = day.AddDays(1);
        var works = await db.SerAssignmentWorks.AsNoTracking().Include(x => x.Engineers)
            .Where(x => (x.SCCPlanStartDTime < next && x.SCCPlanFinishDTime > day) || (x.SCDPlanStartDTime < next && x.SCDPlanFinishDTime > day)
                || (x.SCNPlanStartDTime < next && x.SCNPlanFinishDTime > day) || (x.SCSPlanStartDTime < next && x.SCSPlanFinishDTime > day)
                || (x.SCDBPlanStartDTime < next && x.SCDBPlanFinishDTime > day) || (x.SCLRPlanStartDTime < next && x.SCLRPlanFinishDTime > day)
                || (x.SCKSCPlanStartDTime < next && x.SCKSCPlanFinishDTime > day)).ToListAsync(ct);
        if (works.Count == 0) return;

        var roIds = works.Select(x => x.ROID).Distinct().ToList();
        var ros = await db.ROs.AsNoTracking().Include(x => x.Lines).Where(x => roIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var cavities = await db.SerCavities.AsNoTracking().ToDictionaryAsync(x => x.Id, ct);
        foreach (var w in works)
        {
            var e = db.Entry(w);
            foreach (var stage in Stages)
            {
                if (e.Property(stage + "PlanStartDTime").CurrentValue is not DateTime start || e.Property(stage + "PlanFinishDTime").CurrentValue is not DateTime end
                    || start >= next || end <= day || e.Property(stage + "CavityID").CurrentValue is not int cavId || !cavities.TryGetValue(cavId, out var cav)
                    || !ros.TryGetValue(w.ROID, out var ro)) continue;
                var from = Math.Clamp(start < day ? 8 : start.Hour, 8, 16);
                var to = Math.Clamp(end >= next ? 17 : (int)Math.Ceiling((end - day).TotalHours), from + 1, 17);
                var labour = ro.Lines.Where(x => x.Type == Models.LineType.Labor).ToList();
                var done = e.Property(stage + "ActualFinishDTime").CurrentValue is DateTime;
                var begun = e.Property(stage + "ActualStartDTime").CurrentValue as DateTime?;
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = """
                    INSERT INTO SvcBayJobs (BayCode, BayName, JobCode, RoCode, PlateNo, Vin, ModelName, CustomerName, TechnicianName, ServiceSummary,
                        FrtHours, ActualHours, EfficiencyPct, Status, StartSlotHour, DurationSlots, ClockedInAtUtc, Notes, UpdatedAtUtc, OrgId, DealerCode, WorkDate)
                    VALUES (@bay, @bayName, @job, @ro, @plate, @vin, @model, @cus, @tech, @sum, @frt, 0, 0, @status, @from, @dur, @begun, '', @now, @org, @dealer, @date)
                    ON CONFLICT (JobCode) DO UPDATE SET BayCode = excluded.BayCode, BayName = excluded.BayName, TechnicianName = excluded.TechnicianName,
                        ServiceSummary = excluded.ServiceSummary, FrtHours = excluded.FrtHours, StartSlotHour = excluded.StartSlotHour,
                        DurationSlots = excluded.DurationSlots, WorkDate = excluded.WorkDate
                    """;
                foreach (var (k, v) in new (string, object)[]
                {
                    ("@bay", cav.CavityNo), ("@bayName", cav.CavityName), ("@job", $"PC-{w.Id}-{stage}"), ("@ro", w.RONo ?? ro.Code), ("@plate", w.PlateNo ?? ""),
                    ("@vin", w.FrameNo ?? ""), ("@model", w.ModelName ?? ""), ("@cus", ro.CusName ?? ""),
                    ("@tech", string.Join(", ", w.Engineers.Select(x => x.EngineerName).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct())),
                    ("@sum", string.Join(", ", labour.Select(x => x.Name))), ("@frt", (double)labour.Sum(x => x.ActManHour)),
                    ("@status", done ? "Completed" : begun != null ? "ClockedIn" : "Scheduled"), ("@from", from), ("@dur", to - from),
                    ("@begun", (object?)begun?.ToUniversalTime().ToString("O") ?? DBNull.Value), ("@now", DateTime.UtcNow.ToString("O")), ("@org", scope.Org), ("@dealer", w.DealerCode), ("@date", day.ToString("yyyy-MM-dd"))
                }) VinaDbUtil.AddParameter(cmd, k, v);
                await cmd.ExecuteNonQueryAsync(ct);
            }
        }
    }

    private static async Task<bool> StampAssignmentAsync(AppDbContext db, string jobCode, string action, string actor, CancellationToken ct)
    {
        var parts = jobCode.Split('-');
        if (parts.Length != 3 || !int.TryParse(parts[1], out var id) || !Stages.Contains(parts[2])) return false;
        var w = await db.SerAssignmentWorks.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (w is null) return false;
        var e = db.Entry(w);
        if (e.Property(parts[2] + "ActualStartDTime").CurrentValue is null) e.Property(parts[2] + "ActualStartDTime").CurrentValue = DateTime.Now;
        if (action == "complete") e.Property(parts[2] + "ActualFinishDTime").CurrentValue = DateTime.Now;
        w.LogLUBy = actor;
        w.LogLUDateTime = DateTime.Now;
        await db.SaveChangesAsync(ct);
        return true;
    }

    private static async Task CreateTablesAsync(DbConnection conn, bool isPg, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = isPg
            ? @"
            CREATE TABLE IF NOT EXISTS SvcBayJobs (
                Id SERIAL PRIMARY KEY,
                BayCode TEXT NOT NULL,
                BayName TEXT NOT NULL,
                JobCode TEXT NOT NULL UNIQUE,
                RoCode TEXT NOT NULL,
                PlateNo TEXT NOT NULL DEFAULT '',
                Vin TEXT NOT NULL DEFAULT '',
                ModelName TEXT NOT NULL DEFAULT '',
                CustomerName TEXT NOT NULL DEFAULT '',
                TechnicianName TEXT NOT NULL DEFAULT '',
                ServiceSummary TEXT NOT NULL DEFAULT '',
                FrtHours DOUBLE PRECISION NOT NULL DEFAULT 1.0,
                ActualHours DOUBLE PRECISION NOT NULL DEFAULT 0.0,
                EfficiencyPct DOUBLE PRECISION NOT NULL DEFAULT 0.0,
                Status TEXT NOT NULL DEFAULT 'Scheduled',
                StartSlotHour INTEGER NOT NULL DEFAULT 8,
                DurationSlots INTEGER NOT NULL DEFAULT 1,
                ClockedInAtUtc TEXT NULL,
                CompletedAtUtc TEXT NULL,
                Notes TEXT NOT NULL DEFAULT '',
                UpdatedAtUtc TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS SvcWarrantyClaims (
                Id SERIAL PRIMARY KEY,
                ClaimCode TEXT NOT NULL UNIQUE,
                RoCode TEXT NOT NULL,
                PlateNo TEXT NOT NULL DEFAULT '',
                Vin TEXT NOT NULL,
                ModelName TEXT NOT NULL DEFAULT '',
                CustomerName TEXT NOT NULL DEFAULT '',
                DefectCode TEXT NOT NULL,
                DefectDescription TEXT NOT NULL DEFAULT '',
                FailedPartCode TEXT NOT NULL DEFAULT '',
                FailedPartName TEXT NOT NULL DEFAULT '',
                FailedPartSerial TEXT NOT NULL DEFAULT '',
                LaborFrtHours DOUBLE PRECISION NOT NULL DEFAULT 1.0,
                LaborFrtClaimedVnd DOUBLE PRECISION NOT NULL DEFAULT 0,
                PartsClaimedVnd DOUBLE PRECISION NOT NULL DEFAULT 0,
                TotalClaimedVnd DOUBLE PRECISION NOT NULL DEFAULT 0,
                FailedPartReturned INTEGER NOT NULL DEFAULT 0,
                PartReturnedAtUtc TEXT NULL,
                PartReturnTrackingNo TEXT NOT NULL DEFAULT '',
                OemStatus TEXT NOT NULL DEFAULT 'Draft',
                ApprovedAmountVnd DOUBLE PRECISION NOT NULL DEFAULT 0,
                OemDecisionNote TEXT NOT NULL DEFAULT '',
                WaiverReason TEXT NOT NULL DEFAULT '',
                SubmittedAtUtc TEXT NULL,
                DecidedAtUtc TEXT NULL,
                UpdatedAtUtc TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS SvcBayWarrantyAuditLogs (
                Id SERIAL PRIMARY KEY,
                EntityType TEXT NOT NULL,
                EntityId INTEGER NOT NULL,
                EntityCode TEXT NOT NULL,
                ActionLabel TEXT NOT NULL,
                Actor TEXT NOT NULL,
                ActorRole TEXT NOT NULL DEFAULT '',
                TimestampUtc TEXT NOT NULL,
                Note TEXT NOT NULL DEFAULT '',
                BeforeJson TEXT NOT NULL DEFAULT '{}',
                AfterJson TEXT NOT NULL DEFAULT '{}'
            );

            CREATE INDEX IF NOT EXISTS IX_SvcBayJobs_BayCode ON SvcBayJobs (BayCode);
            CREATE INDEX IF NOT EXISTS IX_SvcBayJobs_Status ON SvcBayJobs (Status);
            CREATE INDEX IF NOT EXISTS IX_SvcWarrantyClaims_OemStatus ON SvcWarrantyClaims (OemStatus);
            CREATE INDEX IF NOT EXISTS IX_SvcWarrantyClaims_RoCode ON SvcWarrantyClaims (RoCode);
            CREATE INDEX IF NOT EXISTS IX_SvcBayWarrantyAuditLogs_Entity ON SvcBayWarrantyAuditLogs (EntityType, EntityId);"
            : @"
            CREATE TABLE IF NOT EXISTS SvcBayJobs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BayCode TEXT NOT NULL,
                BayName TEXT NOT NULL,
                JobCode TEXT NOT NULL UNIQUE,
                RoCode TEXT NOT NULL,
                PlateNo TEXT NOT NULL DEFAULT '',
                Vin TEXT NOT NULL DEFAULT '',
                ModelName TEXT NOT NULL DEFAULT '',
                CustomerName TEXT NOT NULL DEFAULT '',
                TechnicianName TEXT NOT NULL DEFAULT '',
                ServiceSummary TEXT NOT NULL DEFAULT '',
                FrtHours REAL NOT NULL DEFAULT 1.0,
                ActualHours REAL NOT NULL DEFAULT 0.0,
                EfficiencyPct REAL NOT NULL DEFAULT 0.0,
                Status TEXT NOT NULL DEFAULT 'Scheduled',
                StartSlotHour INTEGER NOT NULL DEFAULT 8,
                DurationSlots INTEGER NOT NULL DEFAULT 1,
                ClockedInAtUtc TEXT NULL,
                CompletedAtUtc TEXT NULL,
                Notes TEXT NOT NULL DEFAULT '',
                UpdatedAtUtc TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS SvcWarrantyClaims (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ClaimCode TEXT NOT NULL UNIQUE,
                RoCode TEXT NOT NULL,
                PlateNo TEXT NOT NULL DEFAULT '',
                Vin TEXT NOT NULL,
                ModelName TEXT NOT NULL DEFAULT '',
                CustomerName TEXT NOT NULL DEFAULT '',
                DefectCode TEXT NOT NULL,
                DefectDescription TEXT NOT NULL DEFAULT '',
                FailedPartCode TEXT NOT NULL DEFAULT '',
                FailedPartName TEXT NOT NULL DEFAULT '',
                FailedPartSerial TEXT NOT NULL DEFAULT '',
                LaborFrtHours REAL NOT NULL DEFAULT 1.0,
                LaborFrtClaimedVnd REAL NOT NULL DEFAULT 0,
                PartsClaimedVnd REAL NOT NULL DEFAULT 0,
                TotalClaimedVnd REAL NOT NULL DEFAULT 0,
                FailedPartReturned INTEGER NOT NULL DEFAULT 0,
                PartReturnedAtUtc TEXT NULL,
                PartReturnTrackingNo TEXT NOT NULL DEFAULT '',
                OemStatus TEXT NOT NULL DEFAULT 'Draft',
                ApprovedAmountVnd REAL NOT NULL DEFAULT 0,
                OemDecisionNote TEXT NOT NULL DEFAULT '',
                WaiverReason TEXT NOT NULL DEFAULT '',
                SubmittedAtUtc TEXT NULL,
                DecidedAtUtc TEXT NULL,
                UpdatedAtUtc TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS SvcBayWarrantyAuditLogs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                EntityType TEXT NOT NULL,
                EntityId INTEGER NOT NULL,
                EntityCode TEXT NOT NULL,
                ActionLabel TEXT NOT NULL,
                Actor TEXT NOT NULL,
                ActorRole TEXT NOT NULL DEFAULT '',
                TimestampUtc TEXT NOT NULL,
                Note TEXT NOT NULL DEFAULT '',
                BeforeJson TEXT NOT NULL DEFAULT '{}',
                AfterJson TEXT NOT NULL DEFAULT '{}'
            );

            CREATE INDEX IF NOT EXISTS IX_SvcBayJobs_BayCode ON SvcBayJobs (BayCode);
            CREATE INDEX IF NOT EXISTS IX_SvcBayJobs_Status ON SvcBayJobs (Status);
            CREATE INDEX IF NOT EXISTS IX_SvcWarrantyClaims_OemStatus ON SvcWarrantyClaims (OemStatus);
            CREATE INDEX IF NOT EXISTS IX_SvcWarrantyClaims_RoCode ON SvcWarrantyClaims (RoCode);
            CREATE INDEX IF NOT EXISTS IX_SvcBayWarrantyAuditLogs_Entity ON SvcBayWarrantyAuditLogs (EntityType, EntityId);";
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task SeedInitialDataAsync(DbConnection conn, bool isPg, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var nowIso = now.ToString("O");

        // 1. Seed 10 workshop bay jobs across 6 bays
        await using (var chk = conn.CreateCommand())
        {
            chk.CommandText = "SELECT COUNT(1) FROM SvcBayJobs";
            if (Convert.ToInt64(await chk.ExecuteScalarAsync(ct)) == 0)
            {
                var bayJobs = new[]
                {
                    ("BAY-01", "Khoang 01 — Bảo dưỡng nhanh", "BJ-2026-001", "RO-2026-0801", "30K-412.88", "RLUAB81C8RN001421", "Santa Fe 2024", "Nguyễn Minh Quân", "KTV Trần Văn Hải", "Bảo dưỡng định kỳ cấp 20.000km + thay dầu lọc", 1.2, 1.0, "Completed", 8, 2, now.AddHours(-3).ToString("O"), now.AddHours(-2).ToString("O"), "Hoàn tất sớm 12 phút so với định mức FRT"),
                    ("BAY-01", "Khoang 01 — Bảo dưỡng nhanh", "BJ-2026-002", "RO-2026-0802", "51K-902.11", "RLUHC41C4KN018902", "Accent 2023", "Lê Thị Thu Hà", "KTV Trần Văn Hải", "Bảo dưỡng cấp 10.000km + vệ sinh khoang máy", 1.0, 0.75, "ClockedIn", 10, 2, now.AddMinutes(-45).ToString("O"), (string?)null, "Đang thay lọc gió động cơ & kiểm tra phanh"),
                    ("BAY-01", "Khoang 01 — Bảo dưỡng nhanh", "BJ-2026-003", "RO-2026-0803", "30H-778.20", "RLUST81B9PN004511", "Stargazer 2024", "Phạm Gia Huy", "KTV Đỗ Quang Minh", "Thay má phanh trước + đảo lốp 4 bánh", 1.5, 0.0, "Scheduled", 14, 2, (string?)null, (string?)null, "Xe đã nhận phiếu hẹn 14:00"),

                    ("BAY-02", "Khoang 02 — Máy Gầm", "BJ-2026-004", "RO-2026-0804", "29A-665.43", "RLUTU81C2RN009310", "Tucson 2024", "Vũ Hoàng Long", "KTV Nguyễn Đức Thiện", "Thay cụm bơm cao áp GDI + vệ sinh kim phun (Bảo hành)", 2.8, 2.5, "Completed", 8, 3, now.AddHours(-4).ToString("O"), now.AddHours(-1.5).ToString("O"), "Đã lưu phụ tùng hỏng kèm số serial trả Hãng"),
                    ("BAY-02", "Khoang 02 — Máy Gầm", "BJ-2026-005", "RO-2026-0805", "30G-319.05", "RLUPA81D5RN002190", "Palisade 2024", "Trần Quốc Khánh", "KTV Nguyễn Đức Thiện", "Thay thước lái trợ lực điện MDPS kêu lục cục", 3.5, 2.2, "ClockedIn", 11, 4, now.AddHours(-2).ToString("O"), (string?)null, "Đang cân lực siết ốc gầm & hiệu chuẩn góc lái"),

                    ("BAY-03", "Khoang 03 — Điện & Chẩn đoán", "BJ-2026-006", "RO-2026-0806", "51H-881.90", "KMHKR81AFPU012345", "IONIQ 5 2024", "Đặng Ngọc Anh", "KTV Bùi Thế Vinh", "Chẩn đoán lỗi bộ sạc ICCU + cập nhật BMS cao áp", 2.2, 2.0, "Paused", 9, 3, now.AddHours(-2).ToString("O"), (string?)null, "Tạm dừng chờ kho xuất cầu chì cao áp OEM"),
                    ("BAY-03", "Khoang 03 — Điện & Chẩn đoán", "BJ-2026-007", "RO-2026-0807", "30E-554.19", "RLUCU81C1RN006712", "Custin 2024", "Hoàng Văn Nam", "KTV Bùi Thế Vinh", "Thay cụm cảm biến radar phanh khẩn cấp FCA", 1.8, 0.0, "Scheduled", 13, 2, (string?)null, (string?)null, "Chờ hoàn tất kiểm tra góc đặt trước khi calibrate"),

                    ("BAY-04", "Khoang 04 — Đồng Sơn", "BJ-2026-008", "RO-2026-0808", "29D-209.77", "RLUCR81B7RN003381", "Creta 2024", "Ngô Thanh Tùng", "KTV Phạm Xuân Tùng", "Gò phục hồi tai xe trước phải + sơn sấy 2 lớp", 4.5, 3.8, "ClockedIn", 8, 5, now.AddHours(-3.5).ToString("O"), (string?)null, "Đang trong buồng sấy hồng ngoại, dự kiến xong 13:00"),

                    ("BAY-05", "Khoang 05 — Căn chỉnh góc đặt bánh xe", "BJ-2026-009", "RO-2026-0809", "30L-118.64", "RLUEL81C3PN007821", "Elantra 2023", "Bùi Mai Phương", "KTV Lê Văn Dũng", "Cân bằng động 4 bánh + chỉnh độ chụm 3D Hunter", 1.2, 1.4, "Paused", 10, 2, now.AddHours(-1.5).ToString("O"), (string?)null, "Phát hiện rotuyn lái trong rơ, chờ CVDV báo giá bổ sung"),

                    ("BAY-06", "Khoang 06 — Kiểm định & Giao xe", "BJ-2026-010", "RO-2026-0810", "30F-992.31", "RLUAB81C9RN001422", "Santa Fe 2024", "Trịnh Bảo Châu", "KTV Võ Minh Tâm", "Kiểm tra KCS cuối xưởng + rửa xe hút bụi giao khách", 0.8, 0.7, "Completed", 14, 2, now.AddHours(-1).ToString("O"), now.AddMinutes(-15).ToString("O"), "Đạt 100% 24 hạng mục KCS, sẵn sàng bàn giao")
                };

                foreach (var j in bayJobs)
                {
                    var eff = j.Item12 > 0 ? Math.Round(j.Item11 * 100.0 / j.Item12, 1) : 0.0;
                    await using var ins = conn.CreateCommand();
                    ins.CommandText = @"
                        INSERT INTO SvcBayJobs
                        (BayCode, BayName, JobCode, RoCode, PlateNo, Vin, ModelName, CustomerName,
                         TechnicianName, ServiceSummary, FrtHours, ActualHours, EfficiencyPct,
                         Status, StartSlotHour, DurationSlots, ClockedInAtUtc, CompletedAtUtc, Notes, UpdatedAtUtc)
                        VALUES
                        (@bayCode, @bayName, @jobCode, @roCode, @plate, @vin, @model, @cus,
                         @tech, @summary, @frt, @actual, @eff,
                         @status, @startSlot, @durSlots, @clockIn, @completed, @notes, @updatedAt)";
                    VinaDbUtil.AddParameter(ins, "@bayCode", j.Item1);
                    VinaDbUtil.AddParameter(ins, "@bayName", j.Item2);
                    VinaDbUtil.AddParameter(ins, "@jobCode", j.Item3);
                    VinaDbUtil.AddParameter(ins, "@roCode", j.Item4);
                    VinaDbUtil.AddParameter(ins, "@plate", j.Item5);
                    VinaDbUtil.AddParameter(ins, "@vin", j.Item6);
                    VinaDbUtil.AddParameter(ins, "@model", j.Item7);
                    VinaDbUtil.AddParameter(ins, "@cus", j.Item8);
                    VinaDbUtil.AddParameter(ins, "@tech", j.Item9);
                    VinaDbUtil.AddParameter(ins, "@summary", j.Item10);
                    VinaDbUtil.AddParameter(ins, "@frt", j.Item11);
                    VinaDbUtil.AddParameter(ins, "@actual", j.Item12);
                    VinaDbUtil.AddParameter(ins, "@eff", eff);
                    VinaDbUtil.AddParameter(ins, "@status", j.Item13);
                    VinaDbUtil.AddParameter(ins, "@startSlot", j.Item14);
                    VinaDbUtil.AddParameter(ins, "@durSlots", j.Item15);
                    VinaDbUtil.AddParameter(ins, "@clockIn", (object?)j.Item16 ?? DBNull.Value);
                    VinaDbUtil.AddParameter(ins, "@completed", (object?)j.Item17 ?? DBNull.Value);
                    VinaDbUtil.AddParameter(ins, "@notes", j.Item18);
                    VinaDbUtil.AddParameter(ins, "@updatedAt", nowIso);
                    await ins.ExecuteNonQueryAsync(ct);
                }
            }
        }

        // 2. Seed 8 closed-loop OEM Warranty Claims (WC-2026-001..008)
        await using (var chk = conn.CreateCommand())
        {
            chk.CommandText = "SELECT COUNT(1) FROM SvcWarrantyClaims";
            if (Convert.ToInt64(await chk.ExecuteScalarAsync(ct)) == 0)
            {
                var claims = new[]
                {
                    ("WC-2026-001", "RO-2026-0804", "29A-665.43", "RLUTU81C2RN009310", "Tucson 2024", "Vũ Hoàng Long", "P0087-F1", "Áp suất rail nhiên liệu thấp bất thường ở tải cao", "35320-2GGA1", "Cụm bơm nhiên liệu cao áp GDI", "SN-GDI-2409-8812", 2.8, 1_960_000m, 11_450_000m, 1, now.AddHours(-2).ToString("O"), "RTN-OEM-20260401-001", "Draft", 0m, "Đã đủ biên bản chẩn đoán GDS & tem trả phụ tùng hỏng", "", (string?)null, (string?)null),
                    ("WC-2026-002", "RO-2026-0805", "30G-319.05", "RLUPA81D5RN002190", "Palisade 2024", "Trần Quốc Khánh", "C1259-S2", "Tiếng kêu bất thường cụm thước lái trợ lực điện MDPS", "56500-S8000", "Cụm thước lái điện MDPS", "SN-MDPS-2411-3304", 3.5, 2_450_000m, 18_900_000m, 0, (string?)null, "", "Draft", 0m, "Chưa bàn giao thước lái hỏng về kho phụ tùng bảo hành", "", (string?)null, (string?)null),
                    ("WC-2026-003", "RO-2026-0806", "51H-881.90", "KMHKR81AFPU012345", "IONIQ 5 2024", "Đặng Ngọc Anh", "P1A90-EV", "Ngắt sạc AC do lỗi mạch chuyển đổi ICCU", "36400-1XAA0", "Bộ điều khiển sạc tích hợp ICCU", "SN-ICCU-2407-0915", 2.2, 1_760_000m, 32_500_000m, 1, now.AddDays(-1).ToString("O"), "RTN-OEM-20260331-003", "SubmittedToOem", 0m, "Đã nộp hồ sơ cùng log GDS & mã vận đơn hoàn trả ICCU", "", now.AddHours(-18).ToString("O"), (string?)null),
                    ("WC-2026-004", "RO-2026-0791", "30K-412.88", "RLUAB81C8RN001421", "Santa Fe 2024", "Nguyễn Minh Quân", "C1611-BR", "Lỗi giao tiếp CAN trên bộ chấp hành ABS/ESC", "58920-S1500", "Bộ điều khiển thủy lực HECU ABS", "SN-HECU-2405-7741", 1.8, 1_260_000m, 14_800_000m, 1, now.AddDays(-2).ToString("O"), "RTN-OEM-20260330-004", "SubmittedToOem", 0m, "Chờ tổ thẩm định Hãng kiểm tra phụ tùng hoàn trả", "", now.AddDays(-1).ToString("O"), (string?)null),
                    ("WC-2026-005", "RO-2026-0784", "30E-554.19", "RLUCU81C1RN006712", "Custin 2024", "Hoàng Văn Nam", "C1687-AD", "Mất tín hiệu cảm biến radar phanh khẩn cấp FCA", "99110-P7000", "Cảm biến Radar phía trước FCA", "SN-FCA-2408-5520", 1.8, 1_260_000m, 9_650_000m, 1, now.AddDays(-3).ToString("O"), "RTN-OEM-20260329-005", "UnderReview", 0m, "Hãng đang thẩm định ảnh đo góc căn chỉnh radar", "", now.AddDays(-2).ToString("O"), (string?)null),
                    ("WC-2026-006", "RO-2026-0762", "51K-902.11", "RLUHC41C4KN018902", "Accent 2023", "Lê Thị Thu Hà", "P0420-EX", "Hiệu suất bộ chuyển đổi xúc tác dưới ngưỡng chuẩn", "28510-2BGG0", "Cụm cổ góp ống xả kèm xúc tác", "SN-CAT-2312-1940", 2.0, 1_400_000m, 8_200_000m, 1, now.AddDays(-7).ToString("O"), "RTN-OEM-20260325-006", "ApprovedReimbursed", 9_600_000m, "Hãng đã duyệt 100% công FRT & phụ tùng, chuyển khoản quyết toán kỳ T3", "", now.AddDays(-6).ToString("O"), now.AddDays(-2).ToString("O")),
                    ("WC-2026-007", "RO-2026-0755", "30F-992.31", "RLUAB81C9RN001422", "Santa Fe 2024", "Trịnh Bảo Châu", "B1650-AC", "Lốc điều hòa kẹt ly hợp từ, áp suất thấp", "97701-S1100", "Cụm máy nén điều hòa A/C", "SN-AC-2404-6188", 2.5, 1_750_000m, 12_400_000m, 1, now.AddDays(-9).ToString("O"), "RTN-OEM-20260323-007", "ApprovedReimbursed", 13_850_000m, "Hãng duyệt bồi hoàn 13.850.000đ (trừ vật tư tiêu hao gas lạnh)", "", now.AddDays(-8).ToString("O"), now.AddDays(-3).ToString("O")),
                    ("WC-2026-008", "RO-2026-0770", "30L-118.64", "RLUEL81C3PN007821", "Elantra 2023", "Bùi Mai Phương", "U0140-BD", "Màn hình giải trí AVN treo logo khi khởi động lạnh", "96560-AA500", "Cụm đầu giải trí trung tâm AVN 10.25\"", "SN-AVN-2310-4402", 1.2, 840_000m, 15_600_000m, 1, now.AddDays(-5).ToString("O"), "RTN-OEM-20260327-008", "RejectedNeedsEvidence", 0m, "Hãng yêu cầu bổ sung video quay rõ số VIN + lỗi treo màn hình trước khi tháo", "", now.AddDays(-4).ToString("O"), now.AddDays(-1).ToString("O"))
                };

                foreach (var c in claims)
                {
                    var totalVnd = c.Item13 + c.Item14;
                    await using var ins = conn.CreateCommand();
                    ins.CommandText = @"
                        INSERT INTO SvcWarrantyClaims
                        (ClaimCode, RoCode, PlateNo, Vin, ModelName, CustomerName,
                         DefectCode, DefectDescription, FailedPartCode, FailedPartName, FailedPartSerial,
                         LaborFrtHours, LaborFrtClaimedVnd, PartsClaimedVnd, TotalClaimedVnd,
                         FailedPartReturned, PartReturnedAtUtc, PartReturnTrackingNo,
                         OemStatus, ApprovedAmountVnd, OemDecisionNote, WaiverReason,
                         SubmittedAtUtc, DecidedAtUtc, UpdatedAtUtc)
                        VALUES
                        (@code, @ro, @plate, @vin, @model, @cus,
                         @defCode, @defDesc, @partCode, @partName, @partSerial,
                         @laborHrs, @laborVnd, @partsVnd, @totalVnd,
                         @returned, @returnedAt, @tracking,
                         @status, @approved, @note, @waiver,
                         @submittedAt, @decidedAt, @updatedAt)";
                    VinaDbUtil.AddParameter(ins, "@code", c.Item1);
                    VinaDbUtil.AddParameter(ins, "@ro", c.Item2);
                    VinaDbUtil.AddParameter(ins, "@plate", c.Item3);
                    VinaDbUtil.AddParameter(ins, "@vin", c.Item4);
                    VinaDbUtil.AddParameter(ins, "@model", c.Item5);
                    VinaDbUtil.AddParameter(ins, "@cus", c.Item6);
                    VinaDbUtil.AddParameter(ins, "@defCode", c.Item7);
                    VinaDbUtil.AddParameter(ins, "@defDesc", c.Item8);
                    VinaDbUtil.AddParameter(ins, "@partCode", c.Item9);
                    VinaDbUtil.AddParameter(ins, "@partName", c.Item10);
                    VinaDbUtil.AddParameter(ins, "@partSerial", c.Item11);
                    VinaDbUtil.AddParameter(ins, "@laborHrs", c.Item12);
                    VinaDbUtil.AddParameter(ins, "@laborVnd", (double)c.Item13);
                    VinaDbUtil.AddParameter(ins, "@partsVnd", (double)c.Item14);
                    VinaDbUtil.AddParameter(ins, "@totalVnd", (double)totalVnd);
                    VinaDbUtil.AddParameter(ins, "@returned", c.Item15);
                    VinaDbUtil.AddParameter(ins, "@returnedAt", (object?)c.Item16 ?? DBNull.Value);
                    VinaDbUtil.AddParameter(ins, "@tracking", c.Item17);
                    VinaDbUtil.AddParameter(ins, "@status", c.Item18);
                    VinaDbUtil.AddParameter(ins, "@approved", (double)c.Item19);
                    VinaDbUtil.AddParameter(ins, "@note", c.Item20);
                    VinaDbUtil.AddParameter(ins, "@waiver", c.Item21);
                    VinaDbUtil.AddParameter(ins, "@submittedAt", (object?)c.Item22 ?? DBNull.Value);
                    VinaDbUtil.AddParameter(ins, "@decidedAt", (object?)c.Item23 ?? DBNull.Value);
                    VinaDbUtil.AddParameter(ins, "@updatedAt", nowIso);
                    await ins.ExecuteNonQueryAsync(ct);
                }
            }
        }

        // 3. Seed initial audit trail logs
        await using (var chk = conn.CreateCommand())
        {
            chk.CommandText = "SELECT COUNT(1) FROM SvcBayWarrantyAuditLogs";
            if (Convert.ToInt64(await chk.ExecuteScalarAsync(ct)) == 0)
            {
                await AppendAuditLogAsync(
                    conn, isPg, "BayJob", 1, "BJ-2026-001",
                    "Hoàn thành bấm giờ & chốt hiệu suất FRT",
                    "KTV Trần Văn Hải", "Technician", now.AddHours(-2).ToString("O"),
                    "Khoang 01 · RO-2026-0801 hoàn tất sớm hơn định mức FRT (120%)",
                    new Dictionary<string, object?> { ["status"] = "ClockedIn", ["actualHours"] = 0.8, ["efficiencyPct"] = 150.0 },
                    new Dictionary<string, object?> { ["status"] = "Completed", ["actualHours"] = 1.0, ["efficiencyPct"] = 120.0 },
                    ct);

                await AppendAuditLogAsync(
                    conn, isPg, "WarrantyClaim", 6, "WC-2026-006",
                    "Hãng duyệt quyết toán bồi hoàn bảo hành",
                    "Phòng Bảo hành OEM", "OemWarrantyAuditor", now.AddDays(-2).ToString("O"),
                    "Duyệt 100% chi phí công FRT & phụ tùng xúc tác theo chứng từ hoàn trả RTN-OEM-20260325-006",
                    new Dictionary<string, object?> { ["oemStatus"] = "UnderReview", ["approvedAmountVnd"] = 0m },
                    new Dictionary<string, object?> { ["oemStatus"] = "ApprovedReimbursed", ["approvedAmountVnd"] = 9_600_000m },
                    ct);

                await AppendAuditLogAsync(
                    conn, isPg, "WarrantyClaim", 8, "WC-2026-008",
                    "Hãng từ chối / Yêu cầu bổ sung chứng cứ",
                    "Phòng Bảo hành OEM", "OemWarrantyAuditor", now.AddDays(-1).ToString("O"),
                    "Thiếu video quay rõ số VIN và hiện tượng treo màn hình AVN trước tháo lắp",
                    new Dictionary<string, object?> { ["oemStatus"] = "SubmittedToOem", ["approvedAmountVnd"] = 0m },
                    new Dictionary<string, object?> { ["oemStatus"] = "RejectedNeedsEvidence", ["approvedAmountVnd"] = 0m },
                    ct);
            }
        }
    }

    private static async Task<string> NextClaimCodeAsync(DbConnection conn, string prefix, int seq, CancellationToken ct)
    {
        while (await ClaimCodeExistsAsync(conn, $"{prefix}{seq:D3}", ct)) seq++;
        return $"{prefix}{seq:D3}";
    }

    private static async Task<bool> ClaimCodeExistsAsync(DbConnection conn, string claimCode, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM SvcWarrantyClaims WHERE UPPER(ClaimCode) = UPPER(@code)";
        VinaDbUtil.AddParameter(cmd, "@code", claimCode);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct)) > 0;
    }

    private static async Task<List<BayJobDto>> QueryBayJobsInternalAsync(
        DbConnection conn,
        Scope scope,
        string? q,
        string? bayCode,
        string? status,
        CancellationToken ct)
    {
        var where = new List<string> { scope.Jobs };
        await using var cmd = conn.CreateCommand();
        scope.Bind(cmd);

        if (!string.IsNullOrWhiteSpace(q))
        {
            where.Add(@"(UPPER(JobCode) LIKE UPPER(@q)
                      OR UPPER(RoCode) LIKE UPPER(@q)
                      OR UPPER(PlateNo) LIKE UPPER(@q)
                      OR UPPER(Vin) LIKE UPPER(@q)
                      OR UPPER(TechnicianName) LIKE UPPER(@q)
                      OR UPPER(CustomerName) LIKE UPPER(@q)
                      OR UPPER(ServiceSummary) LIKE UPPER(@q))");
            VinaDbUtil.AddParameter(cmd, "@q", $"%{q.Trim()}%");
        }
        if (!string.IsNullOrWhiteSpace(bayCode) && !bayCode.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            where.Add($"UPPER({BayExpr(scope)}) = UPPER(@bayCode)");
            VinaDbUtil.AddParameter(cmd, "@bayCode", bayCode.Trim());
        }
        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            where.Add("UPPER(Status) = UPPER(@status)");
            VinaDbUtil.AddParameter(cmd, "@status", status.Trim());
        }

        cmd.CommandText = @"
            SELECT Id, " + BayExpr(scope) + @", BayName, JobCode, RoCode, PlateNo, Vin, ModelName, CustomerName,
                   TechnicianName, ServiceSummary, FrtHours, ActualHours, EfficiencyPct,
                   Status, StartSlotHour, DurationSlots, ClockedInAtUtc, CompletedAtUtc, Notes, UpdatedAtUtc
            FROM SvcBayJobs"
            + (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "")
            + " ORDER BY BayCode ASC, StartSlotHour ASC, Id ASC";

        var list = new List<BayJobDto>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            list.Add(ReadBayJob(reader));
        return list;
    }

    private static async Task<BayJobDto?> GetBayJobByIdAsync(DbConnection conn, Scope scope, int id, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, " + BayExpr(scope) + @", BayName, JobCode, RoCode, PlateNo, Vin, ModelName, CustomerName,
                   TechnicianName, ServiceSummary, FrtHours, ActualHours, EfficiencyPct,
                   Status, StartSlotHour, DurationSlots, ClockedInAtUtc, CompletedAtUtc, Notes, UpdatedAtUtc
            FROM SvcBayJobs WHERE Id = @id AND " + scope.Jobs;
        scope.Bind(cmd);
        VinaDbUtil.AddParameter(cmd, "@id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? ReadBayJob(reader) : null;
    }

    private static string BayStatusVi(string s) => s switch { "Scheduled" => "chờ vào khoang", "ClockedIn" => "đang làm", "Paused" => "tạm dừng", "Completed" => "đã xong", _ => s };

    /// <summary>Số giờ của lượt đang chạy, làm tròn lên 0,01 giờ. null = quá 24 tiếng, coi như quên bấm dừng.</summary>
    private static double? RunningHours(BayJobDto job)
    {
        if (job.Status != "ClockedIn" || !DateTimeOffset.TryParse(job.ClockedInAtUtc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var from)) return 0;
        var hours = (DateTimeOffset.UtcNow - from).TotalHours;
        return hours > 24 ? null : Math.Ceiling(Math.Max(0, hours) * 100) / 100;
    }

    private static BayJobDto ReadBayJob(DbDataReader r)
    {
        var job = ReadStoredBayJob(r);
        var running = RunningHours(job) ?? 0;
        if (running <= 0) return job;
        var actual = Math.Round(job.ActualHours + running, 2);
        return job with { ActualHours = actual, EfficiencyPct = Math.Round(job.FrtHours * 100.0 / actual, 1) };
    }

    private static BayJobDto ReadStoredBayJob(DbDataReader r) => new(
        Id: Convert.ToInt32(r.GetValue(0)),
        BayCode: r.GetString(1),
        BayName: r.GetString(2),
        JobCode: r.GetString(3),
        RoCode: r.GetString(4),
        PlateNo: r.IsDBNull(5) ? "" : r.GetString(5),
        Vin: r.IsDBNull(6) ? "" : r.GetString(6),
        ModelName: r.IsDBNull(7) ? "" : r.GetString(7),
        CustomerName: r.IsDBNull(8) ? "" : r.GetString(8),
        TechnicianName: r.IsDBNull(9) ? "" : r.GetString(9),
        ServiceSummary: r.IsDBNull(10) ? "" : r.GetString(10),
        FrtHours: Math.Round(Convert.ToDouble(r.GetValue(11)), 2),
        ActualHours: Math.Round(Convert.ToDouble(r.GetValue(12)), 2),
        EfficiencyPct: Math.Round(Convert.ToDouble(r.GetValue(13)), 1),
        Status: r.GetString(14),
        StartSlotHour: Convert.ToInt32(r.GetValue(15)),
        DurationSlots: Convert.ToInt32(r.GetValue(16)),
        ClockedInAtUtc: r.IsDBNull(17) ? null : r.GetString(17),
        CompletedAtUtc: r.IsDBNull(18) ? null : r.GetString(18),
        Notes: r.IsDBNull(19) ? "" : r.GetString(19),
        UpdatedAtUtc: r.GetString(20)
    );

    private static async Task<List<WarrantyClaimDto>> QueryWarrantyClaimsInternalAsync(
        DbConnection conn,
        Scope scope,
        string? q,
        string? oemStatus,
        bool? missingReturnPart,
        CancellationToken ct)
    {
        var where = new List<string> { scope.Claims };
        await using var cmd = conn.CreateCommand();
        scope.Bind(cmd);

        if (!string.IsNullOrWhiteSpace(q))
        {
            where.Add(@"(UPPER(ClaimCode) LIKE UPPER(@q)
                      OR UPPER(RoCode) LIKE UPPER(@q)
                      OR UPPER(PlateNo) LIKE UPPER(@q)
                      OR UPPER(Vin) LIKE UPPER(@q)
                      OR UPPER(DefectCode) LIKE UPPER(@q)
                      OR UPPER(FailedPartName) LIKE UPPER(@q)
                      OR UPPER(FailedPartSerial) LIKE UPPER(@q)
                      OR UPPER(CustomerName) LIKE UPPER(@q))");
            VinaDbUtil.AddParameter(cmd, "@q", $"%{q.Trim()}%");
        }
        if (!string.IsNullOrWhiteSpace(oemStatus) && !oemStatus.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            where.Add("UPPER(OemStatus) = UPPER(@oemStatus)");
            VinaDbUtil.AddParameter(cmd, "@oemStatus", oemStatus.Trim());
        }
        if (missingReturnPart == true)
        {
            where.Add("FailedPartReturned = 0");
        }
        else if (missingReturnPart == false)
        {
            where.Add("FailedPartReturned = 1");
        }

        cmd.CommandText = @"
            SELECT Id, ClaimCode, RoCode, PlateNo, Vin, ModelName, CustomerName,
                   DefectCode, DefectDescription, FailedPartCode, FailedPartName, FailedPartSerial,
                   LaborFrtHours, LaborFrtClaimedVnd, PartsClaimedVnd, TotalClaimedVnd,
                   FailedPartReturned, PartReturnedAtUtc, PartReturnTrackingNo,
                   OemStatus, ApprovedAmountVnd, OemDecisionNote, WaiverReason,
                   SubmittedAtUtc, DecidedAtUtc, UpdatedAtUtc
            FROM SvcWarrantyClaims"
            + (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "")
            + " ORDER BY Id DESC";

        var list = new List<WarrantyClaimDto>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            list.Add(ReadWarrantyClaim(reader));
        return list;
    }

    private static async Task<WarrantyClaimDto?> GetWarrantyClaimByIdAsync(DbConnection conn, Scope scope, int id, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, ClaimCode, RoCode, PlateNo, Vin, ModelName, CustomerName,
                   DefectCode, DefectDescription, FailedPartCode, FailedPartName, FailedPartSerial,
                   LaborFrtHours, LaborFrtClaimedVnd, PartsClaimedVnd, TotalClaimedVnd,
                   FailedPartReturned, PartReturnedAtUtc, PartReturnTrackingNo,
                   OemStatus, ApprovedAmountVnd, OemDecisionNote, WaiverReason,
                   SubmittedAtUtc, DecidedAtUtc, UpdatedAtUtc
            FROM SvcWarrantyClaims WHERE Id = @id AND " + scope.Claims;
        scope.Bind(cmd);
        VinaDbUtil.AddParameter(cmd, "@id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? ReadWarrantyClaim(reader) : null;
    }

    private static WarrantyClaimDto ReadWarrantyClaim(DbDataReader r) => new(
        Id: Convert.ToInt32(r.GetValue(0)),
        ClaimCode: r.GetString(1),
        RoCode: r.GetString(2),
        PlateNo: r.IsDBNull(3) ? "" : r.GetString(3),
        Vin: r.GetString(4),
        ModelName: r.IsDBNull(5) ? "" : r.GetString(5),
        CustomerName: r.IsDBNull(6) ? "" : r.GetString(6),
        DefectCode: r.GetString(7),
        DefectDescription: r.IsDBNull(8) ? "" : r.GetString(8),
        FailedPartCode: r.IsDBNull(9) ? "" : r.GetString(9),
        FailedPartName: r.IsDBNull(10) ? "" : r.GetString(10),
        FailedPartSerial: r.IsDBNull(11) ? "" : r.GetString(11),
        LaborFrtHours: Math.Round(Convert.ToDouble(r.GetValue(12)), 2),
        LaborFrtClaimedVnd: Convert.ToDecimal(r.GetValue(13)),
        PartsClaimedVnd: Convert.ToDecimal(r.GetValue(14)),
        TotalClaimedVnd: Convert.ToDecimal(r.GetValue(15)),
        FailedPartReturned: Convert.ToInt32(r.GetValue(16)) != 0,
        PartReturnedAtUtc: r.IsDBNull(17) ? null : r.GetString(17),
        PartReturnTrackingNo: r.IsDBNull(18) ? "" : r.GetString(18),
        OemStatus: r.GetString(19),
        ApprovedAmountVnd: Convert.ToDecimal(r.GetValue(20)),
        OemDecisionNote: r.IsDBNull(21) ? "" : r.GetString(21),
        WaiverReason: r.IsDBNull(22) ? "" : r.GetString(22),
        SubmittedAtUtc: r.IsDBNull(23) ? null : r.GetString(23),
        DecidedAtUtc: r.IsDBNull(24) ? null : r.GetString(24),
        UpdatedAtUtc: r.GetString(25)
    );

    private static async Task<BayWarrantyAuditDto> AppendAuditLogAsync(
        DbConnection conn,
        bool isPg,
        string entityType,
        int entityId,
        string entityCode,
        string actionLabel,
        string actor,
        string actorRole,
        string timestampUtc,
        string note,
        Dictionary<string, object?> before,
        Dictionary<string, object?> after,
        CancellationToken ct)
    {
        var beforeJson = JsonSerializer.Serialize(before, JsonOpts);
        var afterJson = JsonSerializer.Serialize(after, JsonOpts);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = isPg
            ? @"INSERT INTO SvcBayWarrantyAuditLogs
                (EntityType, EntityId, EntityCode, ActionLabel, Actor, ActorRole, TimestampUtc, Note, BeforeJson, AfterJson)
                VALUES (@type, @eid, @code, @action, @actor, @role, @ts, @note, @before, @after)
                RETURNING Id;"
            : @"INSERT INTO SvcBayWarrantyAuditLogs
                (EntityType, EntityId, EntityCode, ActionLabel, Actor, ActorRole, TimestampUtc, Note, BeforeJson, AfterJson)
                VALUES (@type, @eid, @code, @action, @actor, @role, @ts, @note, @before, @after);
                SELECT last_insert_rowid();";

        VinaDbUtil.AddParameter(cmd, "@type", entityType);
        VinaDbUtil.AddParameter(cmd, "@eid", entityId);
        VinaDbUtil.AddParameter(cmd, "@code", entityCode);
        VinaDbUtil.AddParameter(cmd, "@action", actionLabel);
        VinaDbUtil.AddParameter(cmd, "@actor", actor);
        VinaDbUtil.AddParameter(cmd, "@role", actorRole);
        VinaDbUtil.AddParameter(cmd, "@ts", timestampUtc);
        VinaDbUtil.AddParameter(cmd, "@note", note);
        VinaDbUtil.AddParameter(cmd, "@before", beforeJson);
        VinaDbUtil.AddParameter(cmd, "@after", afterJson);

        var newId = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
        return new BayWarrantyAuditDto(
            Id: $"bwa-{newId}",
            LogId: newId,
            EntityType: entityType,
            EntityId: entityId,
            EntityCode: entityCode,
            ActionLabel: actionLabel,
            Actor: actor,
            ActorRole: actorRole,
            Timestamp: timestampUtc,
            Note: note,
            Before: before,
            After: after);
    }

    private static async Task<List<BayWarrantyAuditDto>> QueryAuditLogsInternalAsync(
        DbConnection conn,
        Scope scope,
        string? entityType,
        int? entityId,
        int limit,
        CancellationToken ct)
    {
        // Nhật ký không có cột đại lý: đi theo bản ghi gốc.
        var where = new List<string>
        {
            $"((EntityType = 'BayJob' AND EntityId IN (SELECT Id FROM SvcBayJobs WHERE {scope.Jobs})) OR (EntityType = 'WarrantyClaim' AND EntityId IN (SELECT Id FROM SvcWarrantyClaims WHERE {scope.Claims})))"
        };
        await using var cmd = conn.CreateCommand();
        scope.Bind(cmd);

        if (!string.IsNullOrWhiteSpace(entityType))
        {
            where.Add("UPPER(EntityType) = UPPER(@type)");
            VinaDbUtil.AddParameter(cmd, "@type", entityType.Trim());
        }
        if (entityId.HasValue)
        {
            where.Add("EntityId = @eid");
            VinaDbUtil.AddParameter(cmd, "@eid", entityId.Value);
        }

        cmd.CommandText = @"
            SELECT Id, EntityType, EntityId, EntityCode, ActionLabel, Actor, ActorRole, TimestampUtc, Note, BeforeJson, AfterJson
            FROM SvcBayWarrantyAuditLogs"
            + (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "")
            + $" ORDER BY Id DESC LIMIT {limit}";

        var list = new List<BayWarrantyAuditDto>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var id = Convert.ToInt32(r.GetValue(0));
            var before = ParseJsonDict(r.IsDBNull(9) ? "{}" : r.GetString(9));
            var after = ParseJsonDict(r.IsDBNull(10) ? "{}" : r.GetString(10));
            list.Add(new BayWarrantyAuditDto(
                Id: $"bwa-{id}",
                LogId: id,
                EntityType: r.GetString(1),
                EntityId: Convert.ToInt32(r.GetValue(2)),
                EntityCode: r.GetString(3),
                ActionLabel: r.GetString(4),
                Actor: r.GetString(5),
                ActorRole: r.IsDBNull(6) ? "" : r.GetString(6),
                Timestamp: r.GetString(7),
                Note: r.IsDBNull(8) ? "" : r.GetString(8),
                Before: before,
                After: after));
        }

        return list;
    }

    private static Dictionary<string, object?> ParseJsonDict(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return new();
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, object?>>(raw, JsonOpts) ?? new();
        }
        catch (JsonException ex)
        {
            Log.Warning(ex, "BayGanttWarrantyEndpoints: không thể giải mã JSON audit snapshot.");
            return new();
        }
    }

    public sealed record BayJobDto(
        int Id,
        string BayCode,
        string BayName,
        string JobCode,
        string RoCode,
        string PlateNo,
        string Vin,
        string ModelName,
        string CustomerName,
        string TechnicianName,
        string ServiceSummary,
        double FrtHours,
        double ActualHours,
        double EfficiencyPct,
        string Status,
        int StartSlotHour,
        int DurationSlots,
        string? ClockedInAtUtc,
        string? CompletedAtUtc,
        string Notes,
        string UpdatedAtUtc);

    public sealed record WarrantyClaimDto(
        int Id,
        string ClaimCode,
        string RoCode,
        string PlateNo,
        string Vin,
        string ModelName,
        string CustomerName,
        string DefectCode,
        string DefectDescription,
        string FailedPartCode,
        string FailedPartName,
        string FailedPartSerial,
        double LaborFrtHours,
        decimal LaborFrtClaimedVnd,
        decimal PartsClaimedVnd,
        decimal TotalClaimedVnd,
        bool FailedPartReturned,
        string? PartReturnedAtUtc,
        string PartReturnTrackingNo,
        string OemStatus,
        decimal ApprovedAmountVnd,
        string OemDecisionNote,
        string WaiverReason,
        string? SubmittedAtUtc,
        string? DecidedAtUtc,
        string UpdatedAtUtc);

    public sealed record BayWarrantyAuditDto(
        string Id,
        int LogId,
        string EntityType,
        int EntityId,
        string EntityCode,
        string ActionLabel,
        string Actor,
        string ActorRole,
        string Timestamp,
        string Note,
        Dictionary<string, object?> Before,
        Dictionary<string, object?> After);

    public sealed record BayClockActionRequest(
        string Action,
        double? ActualHours = null,
        double? DeltaHours = null,
        string? Notes = null,
        string? TechnicianName = null);

    public sealed record CreateWarrantyClaimRequest(
        string? ClaimCode,
        string RoCode,
        string? PlateNo,
        string Vin,
        string? ModelName,
        string? CustomerName,
        string DefectCode,
        string? DefectDescription,
        string? FailedPartCode,
        string? FailedPartName,
        string? FailedPartSerial,
        double LaborFrtHours = 1.0,
        decimal LaborFrtClaimedVnd = 0m,
        decimal PartsClaimedVnd = 0m,
        bool FailedPartReturned = false,
        string? PartReturnTrackingNo = null);

    public sealed record WarrantyTransitionRequest(
        string? TargetStatus = null,
        bool? FailedPartReturned = null,
        string? PartReturnTrackingNo = null,
        decimal? ApprovedAmountVnd = null,
        string? WaiverReason = null,
        string? Note = null);

    public sealed record BatchSubmitWarrantyRequest(
        List<int> Ids,
        string? Note = null);
}
