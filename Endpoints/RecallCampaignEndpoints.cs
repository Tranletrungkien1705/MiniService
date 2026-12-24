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
using VinaCore.Core.Data;

namespace MiniService.Endpoints;

public static class RecallCampaignEndpoints
{
    private const string RegulationRef = "Thông tư 25/2019/TT-BGTVT";
    private static readonly SemaphoreSlim InitLock = new(1, 1);
    private static readonly ConcurrentDictionary<string, byte> InitializedDbs = new(StringComparer.Ordinal);
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public static IEndpointRouteBuilder MapRecallCampaignEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/recalls")
            .WithTags("OEM Recall & TT25/2019")
            .RequireAuthorization();

        group.MapGet("/summary", async (HttpContext http, AppDbContext db, CancellationToken ct) =>
        {
            var conn = await EnsureReadyAsync(db, ct);
            var scope = SvcScope.Of(http);
            var campaigns = await QueryCampaignsInternalAsync(conn, scope, null, null, null, ct);
            var vins = await QueryVinsInternalAsync(conn, scope, null, null, null, ct);

            var openCampaigns = campaigns.Count(c => string.Equals(c.Status, "Open", StringComparison.OrdinalIgnoreCase));
            var totalAffectedVins = vins.Count;
            var completedOnlyVins = vins.Count(v => string.Equals(v.Status, "Completed", StringComparison.OrdinalIgnoreCase));
            var reportedToVrVins = vins.Count(v => string.Equals(v.Status, "ReportedToVr", StringComparison.OrdinalIgnoreCase));
            var completedTotalVins = completedOnlyVins + reportedToVrVins;
            var lockedOnRoVins = vins.Count(v => string.Equals(v.Status, "LockedOnRo", StringComparison.OrdinalIgnoreCase));
            var inProgressVins = vins.Count(v => string.Equals(v.Status, "InProgress", StringComparison.OrdinalIgnoreCase));
            var pendingAlertVins = vins.Count(v => string.Equals(v.Status, "PendingAlert", StringComparison.OrdinalIgnoreCase));
            var completionRatePct = totalAffectedVins == 0
                ? 0.0
                : Math.Round((double)completedTotalVins * 100.0 / totalAffectedVins, 1);

            return Results.Ok(new
            {
                ok = true,
                canManageCampaigns = scope.Dealer is null,
                openCampaigns,
                totalCampaigns = campaigns.Count,
                totalAffectedVins,
                completedVins = completedTotalVins,
                completionRatePct,
                lockedOnRoVins,
                inProgressVins,
                pendingAlertVins,
                readyForVrReportVins = completedOnlyVins,
                reportedToVrVins,
                regulationRef = RegulationRef
            });
        });

        group.MapGet("/campaigns", async (
            string? q,
            string? status,
            string? severity,
            HttpContext http,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var conn = await EnsureReadyAsync(db, ct);
            var items = await QueryCampaignsInternalAsync(conn, SvcScope.Of(http), q, status, severity, ct);
            return Results.Ok(new { ok = true, items, total = items.Count });
        });

        group.MapPost("/campaigns", async (
            CreateRecallCampaignRequest req,
            HttpContext http,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var scope = SvcScope.Of(http);
            if (scope.Dealer is not null)
                return Results.Json(new { ok = false, errorCode = "HQ_ONLY", error = "Chỉ Hãng được lập chiến dịch triệu hồi. Đại lý chỉ xem và thực hiện." }, statusCode: StatusCodes.Status403Forbidden);

            if (req is null || string.IsNullOrWhiteSpace(req.CampaignCode) || string.IsNullOrWhiteSpace(req.Title))
            {
                return Results.BadRequest(new
                {
                    ok = false,
                    error = "Vui lòng nhập đầy đủ Mã chiến dịch (campaignCode) và Tên chiến dịch (title)."
                });
            }

            var code = req.CampaignCode.Trim().ToUpperInvariant();
            if (code.Length > 48)
                return Results.BadRequest(new { ok = false, error = "Mã chiến dịch tối đa 48 ký tự." });

            var severity = NormalizeSeverity(req.Severity);
            if (severity is null)
                return Results.BadRequest(new { ok = false, error = "Mức độ phải là Critical, High hoặc Advisory." });
            var status = string.IsNullOrWhiteSpace(req.Status) ? "Open" : req.Status.Trim();
            if (status is not ("Open" or "Closed"))
                return Results.BadRequest(new { ok = false, error = "Trạng thái chiến dịch phải là Open hoặc Closed." });
            if (req.StandardLaborHours is <= 0 or > 100 || double.IsNaN(req.StandardLaborHours))
                return Results.BadRequest(new { ok = false, error = "Giờ công định mức phải lớn hơn 0 và không quá 100." });
            if (!string.IsNullOrWhiteSpace(req.IssuedDate)
                && (!DateTime.TryParseExact(req.IssuedDate.Trim(), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var issued)
                    || issued.Date > DateTime.UtcNow.AddHours(7).Date))
                return Results.BadRequest(new { ok = false, error = "Ngày ban hành phải theo dạng yyyy-MM-dd và không ở tương lai." });
            var vinList = (req.InitialVins ?? []).Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim().ToUpperInvariant()).Distinct().ToList();
            var badVins = vinList.Where(v => !VinRegex.IsMatch(v)).ToList();
            if (badVins.Count > 0)
                return Results.BadRequest(new { ok = false, error = $"Số khung phải đủ 17 ký tự chữ và số, không có I, O, Q. Kiểm lại: {string.Join(", ", badVins.Take(5))}{(badVins.Count > 5 ? "..." : "")}" });
            var mandatoryLock = req.MandatorySafetyLock ?? string.Equals(severity, "Critical", StringComparison.OrdinalIgnoreCase);
            var issuedDate = string.IsNullOrWhiteSpace(req.IssuedDate)
                ? DateTime.UtcNow.ToString("yyyy-MM-dd")
                : req.IssuedDate.Trim();
            var nowUtc = DateTime.UtcNow.ToString("O");
            var actor = ResolveActor(http);

            var conn = await EnsureReadyAsync(db, ct);
            var isPg = IsPostgres(db, conn);

            // Duplicate check
            await using (var chk = conn.CreateCommand())
            {
                chk.CommandText = "SELECT COUNT(1) FROM SvcRecallCampaigns WHERE UPPER(CampaignCode) = UPPER(@code)";
                VinaDbUtil.AddParameter(chk, "@code", code);
                var exists = Convert.ToInt64(await chk.ExecuteScalarAsync(ct)) > 0;
                if (exists)
                {
                    return Results.Conflict(new
                    {
                        ok = false,
                        error = $"Mã chiến dịch triệu hồi '{code}' đã tồn tại trong hệ thống."
                    });
                }
            }

            int campaignId;
            await using (var ins = conn.CreateCommand())
            {
                ins.CommandText = isPg
                    ? @"INSERT INTO SvcRecallCampaigns
                        (CampaignCode, Title, OemBulletinNo, Severity, MandatorySafetyLock, AffectedModels, RemedyAction,
                         StandardLaborHours, PartKitCode, Status, IssuedDate, VrNoticeRef, CreatedBy, CreatedAtUtc, OrgId)
                        VALUES
                        (@code, @title, @bulletin, @severity, @lock, @models, @remedy,
                         @hours, @partKit, @status, @issued, @vrRef, @createdBy, @createdAt, @org)
                        RETURNING Id;"
                    : @"INSERT INTO SvcRecallCampaigns
                        (CampaignCode, Title, OemBulletinNo, Severity, MandatorySafetyLock, AffectedModels, RemedyAction,
                         StandardLaborHours, PartKitCode, Status, IssuedDate, VrNoticeRef, CreatedBy, CreatedAtUtc, OrgId)
                        VALUES
                        (@code, @title, @bulletin, @severity, @lock, @models, @remedy,
                         @hours, @partKit, @status, @issued, @vrRef, @createdBy, @createdAt, @org);
                        SELECT last_insert_rowid();";

                VinaDbUtil.AddParameter(ins, "@code", code);
                VinaDbUtil.AddParameter(ins, "@title", req.Title.Trim());
                VinaDbUtil.AddParameter(ins, "@bulletin", string.IsNullOrWhiteSpace(req.OemBulletinNo) ? $"OEM-{code}" : req.OemBulletinNo.Trim());
                VinaDbUtil.AddParameter(ins, "@severity", severity);
                VinaDbUtil.AddParameter(ins, "@lock", mandatoryLock ? 1 : 0);
                VinaDbUtil.AddParameter(ins, "@models", (req.AffectedModels ?? "Đa dòng xe").Trim());
                VinaDbUtil.AddParameter(ins, "@remedy", (req.RemedyAction ?? "Kiểm tra và khắc phục theo hướng dẫn kỹ thuật của Hãng.").Trim());
                VinaDbUtil.AddParameter(ins, "@hours", req.StandardLaborHours);
                VinaDbUtil.AddParameter(ins, "@partKit", (req.PartKitCode ?? string.Empty).Trim());
                VinaDbUtil.AddParameter(ins, "@status", status);
                VinaDbUtil.AddParameter(ins, "@issued", issuedDate);
                VinaDbUtil.AddParameter(ins, "@vrRef", string.IsNullOrWhiteSpace(req.VrNoticeRef) ? $"VR-25/2019-{code}" : req.VrNoticeRef.Trim());
                VinaDbUtil.AddParameter(ins, "@createdBy", actor);
                VinaDbUtil.AddParameter(ins, "@createdAt", nowUtc);
                VinaDbUtil.AddParameter(ins, "@org", scope.Org);

                campaignId = Convert.ToInt32(await ins.ExecuteScalarAsync(ct));
            }

            // Optional initial VIN list attached at campaign creation
            var addedVins = 0;
            if (vinList.Count > 0)
            {
                // Lấy chủ xe, biển số, đại lý từ hồ sơ xe thật; xe chưa có hồ sơ thì để trống đại lý, Hãng phân sau.
                var known = (await db.Cars.AsNoTracking().Include(c => c.Customer).Where(c => c.Vin != null && vinList.Contains(c.Vin.ToUpper())).ToListAsync(ct))
                    .GroupBy(c => c.Vin!.Trim().ToUpperInvariant()).ToDictionary(g => g.Key, g => g.First());
                foreach (var normVin in vinList)
                {
                    var car = known.GetValueOrDefault(normVin);
                    var initAudit = new List<RecallAuditEntry>
                    {
                        new(
                            Id: $"aud-{Guid.NewGuid():N}"[..12],
                            ActionLabel: "Đưa VIN vào diện triệu hồi",
                            Actor: actor,
                            ActorRole: ResolveActorRole(http),
                            Timestamp: nowUtc,
                            Note: $"Khởi tạo cùng chiến dịch {code}",
                            Before: new Dictionary<string, object?> { ["status"] = null, ["isRoLocked"] = false },
                            After: new Dictionary<string, object?> { ["status"] = "PendingAlert", ["isRoLocked"] = false, ["campaignCode"] = code }
                        )
                    };

                    await using var vinCmd = conn.CreateCommand();
                    vinCmd.CommandText = @"
                        INSERT INTO SvcRecallVinAlerts
                        (CampaignId, CampaignCode, Vin, PlateNo, ModelName, CustomerName, CustomerPhone,
                         DealerCode, Status, RoNo, IsRoLocked, TechnicianName, RemedyNotes,
                         CompletedAtUtc, VrReportBatchNo, VrReportedAtUtc, AuditHistoryJson, UpdatedAtUtc, OrgId)
                        VALUES
                        (@cid, @code, @vin, @plate, @model, @cust, @phone,
                         @dealer, 'PendingAlert', '', 0, '', '',
                         NULL, '', NULL, @audit, @updated, @org)";
                    VinaDbUtil.AddParameter(vinCmd, "@plate", car?.Plate ?? "");
                    VinaDbUtil.AddParameter(vinCmd, "@cust", car?.Customer?.Name ?? "Chưa định danh chủ xe");
                    VinaDbUtil.AddParameter(vinCmd, "@phone", car?.Customer?.Phone ?? "");
                    VinaDbUtil.AddParameter(vinCmd, "@org", scope.Org);
                    VinaDbUtil.AddParameter(vinCmd, "@cid", campaignId);
                    VinaDbUtil.AddParameter(vinCmd, "@code", code);
                    VinaDbUtil.AddParameter(vinCmd, "@vin", normVin);
                    VinaDbUtil.AddParameter(vinCmd, "@model", car?.Model ?? (req.AffectedModels ?? "").Split(',')[0].Trim());
                    VinaDbUtil.AddParameter(vinCmd, "@dealer", car?.DealerCode ?? "");
                    VinaDbUtil.AddParameter(vinCmd, "@audit", JsonSerializer.Serialize(initAudit, JsonOpts));
                    VinaDbUtil.AddParameter(vinCmd, "@updated", nowUtc);
                    try
                    {
                        await vinCmd.ExecuteNonQueryAsync(ct);
                        addedVins++;
                    }
                    catch (Exception ex)
                    {
                        Serilog.Log.Debug(ex, "RecallCampaignEndpoints: bỏ qua VIN trùng {Vin} trong chiến dịch {Code}.", normVin, code);
                    }
                }
            }

            var created = (await QueryCampaignsInternalAsync(conn, scope, code, null, null, ct))
                .FirstOrDefault(c => c.Id == campaignId);

            return Results.Created($"/api/v1/recalls/campaigns/{campaignId}", new
            {
                ok = true,
                item = created,
                addedVins,
                message = $"Đã tạo chiến dịch triệu hồi {code} thành công."
            });
        });

        // Tra cứu chỉ đọc. Khóa lệnh là thao tác ghi nên đi đường POST bên dưới.
        group.MapGet("/check-vin/{vin}", (string vin, HttpContext http, AppDbContext db, CancellationToken ct) => CheckVinAsync(vin, null, http, db, ct));

        group.MapPost("/check-vin/{vin}/lock", (string vin, LockRoRecallRequest? req, HttpContext http, AppDbContext db, CancellationToken ct) =>
            CheckVinAsync(vin, req?.RoNo ?? "", http, db, ct));

        static async Task<IResult> CheckVinAsync(string? vin, string? lockRoNo, HttpContext http, AppDbContext db, CancellationToken ct)
        {
            var normalized = (vin ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(normalized))
                return Results.BadRequest(new { ok = false, error = "Vui lòng nhập số khung (VIN) cần tra cứu." });

            var conn = await EnsureReadyAsync(db, ct);
            var scope = SvcScope.Of(http);
            var matched = await QueryVinsByVinOrPlateAsync(conn, scope, normalized, ct);

            if (lockRoNo is not null && matched.Count > 0)
            {
                var (ro, roError) = await FindRoAsync(db, lockRoNo, matched[0].Vin, forLock: true, ct);
                if (ro is null) return Results.BadRequest(new { ok = false, errorCode = "INVALID_RO", error = roError });
                var actor = ResolveActor(http);
                var role = ResolveActorRole(http);
                var nowUtc = DateTime.UtcNow.ToString("O");
                var targetRo = ro.Code;

                foreach (var alert in matched.Where(a =>
                    string.Equals(a.Status, "PendingAlert", StringComparison.OrdinalIgnoreCase) &&
                    (a.MandatorySafetyLock || string.Equals(a.Severity, "Critical", StringComparison.OrdinalIgnoreCase))))
                {
                    await LockAlertOnRoAsync(conn, alert, targetRo, actor, role, nowUtc, ct);
                }

                matched = await QueryVinsByVinOrPlateAsync(conn, scope, normalized, ct);
            }

            // Triệu hồi là thông tin an toàn nên mọi đại lý tra được, nhưng chủ xe của đại lý khác phải che.
            matched = matched.Select(a => scope.Sees(a.DealerCode) ? a
                : a with { CustomerName = "", CustomerPhone = "", PlateNo = "", RoNo = "", TechnicianName = "", RemedyNotes = "", AuditHistory = [] }).ToList();

            var openAlerts = matched.Where(a => IsOpenRecallStatus(a.Status)).ToList();
            var mustLockRo = openAlerts.Any(a =>
                a.MandatorySafetyLock ||
                string.Equals(a.Severity, "Critical", StringComparison.OrdinalIgnoreCase));

            var lockReason = mustLockRo
                ? $"Xe thuộc diện {openAlerts.Count} chiến dịch triệu hồi an toàn bắt buộc ({string.Join(", ", openAlerts.Select(a => a.CampaignCode))}). Hệ thống yêu cầu KHÓA LỆNH SỬA CHỮA (RO) cho đến khi hoàn tất khắc phục theo {RegulationRef}."
                : openAlerts.Count > 0
                    ? $"Xe có {openAlerts.Count} chiến dịch triệu hồi khuyến nghị kỹ thuật chưa hoàn thành."
                    : matched.Count > 0
                        ? "Tất cả chiến dịch triệu hồi của số khung này đã được hoàn tất xử lý."
                        : "Số khung (VIN) an toàn — không thuộc diện chiến dịch triệu hồi nào đang mở.";

            return Results.Ok(new
            {
                ok = true,
                vin = normalized,
                found = matched.Count > 0,
                hasOpenRecalls = openAlerts.Count > 0,
                mustLockRo,
                lockReason,
                openRecallCount = openAlerts.Count,
                totalRecallCount = matched.Count,
                regulationRef = RegulationRef,
                alerts = matched
            });
        }

        group.MapGet("/vins", async (
            string? q,
            string? campaignCode,
            string? status,
            HttpContext http,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var conn = await EnsureReadyAsync(db, ct);
            var items = await QueryVinsInternalAsync(conn, SvcScope.Of(http), q, campaignCode, status, ct);
            return Results.Ok(new { ok = true, items, total = items.Count });
        });

        group.MapPost("/vins/{id:int}/lock-ro", async (
            int id,
            LockRoRecallRequest? req,
            HttpContext http,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var conn = await EnsureReadyAsync(db, ct);
            var scope = SvcScope.Of(http);
            var existing = await GetVinByIdAsync(conn, scope, id, ct);
            if (existing is null)
                return Results.NotFound(new { ok = false, error = $"Không tìm thấy bản ghi VIN triệu hồi #{id}." });

            if (!IsOpenRecallStatus(existing.Status))
            {
                return Results.BadRequest(new
                {
                    ok = false,
                    error = $"Bản ghi VIN {existing.Vin} đang ở trạng thái '{existing.Status}', không thể khóa RO."
                });
            }

            var (ro, roError) = await FindRoAsync(db, string.IsNullOrWhiteSpace(req?.RoNo) ? existing.RoNo : req.RoNo, existing.Vin, forLock: true, ct);
            if (ro is null) return Results.BadRequest(new { ok = false, errorCode = "INVALID_RO", error = roError });
            var roNo = ro.Code;

            var nowUtc = DateTime.UtcNow.ToString("O");
            var diff = await LockAlertOnRoAsync(conn, existing, roNo, ResolveActor(http), ResolveActorRole(http), nowUtc, ct);
            var updated = await GetVinByIdAsync(conn, scope, id, ct);

            return Results.Ok(new
            {
                ok = true,
                item = updated,
                diff,
                message = $"Đã khóa lệnh {roNo}: xe {existing.Vin} không quyết toán, không giao được cho đến khi hoàn thành triệu hồi."
            });
        });

        group.MapPost("/vins/{id:int}/complete", async (
            int id,
            CompleteRecallVinRequest? req,
            HttpContext http,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var conn = await EnsureReadyAsync(db, ct);
            var scope = SvcScope.Of(http);
            var existing = await GetVinByIdAsync(conn, scope, id, ct);
            if (existing is null)
                return Results.NotFound(new { ok = false, error = $"Không tìm thấy bản ghi VIN triệu hồi #{id}." });

            if (string.Equals(existing.Status, "ReportedToVr", StringComparison.OrdinalIgnoreCase))
            {
                return Results.BadRequest(new
                {
                    ok = false,
                    error = $"VIN {existing.Vin} đã hoàn thành và đã gửi báo cáo Cục Đăng kiểm ({existing.VrReportBatchNo})."
                });
            }
            if (!IsOpenRecallStatus(existing.Status))
                return Results.Conflict(new { ok = false, error = $"VIN {existing.Vin} đã hoàn thành triệu hồi trước đó ở lệnh {existing.RoNo}, không ghi đè." });

            var (ro, roError) = await FindRoAsync(db, string.IsNullOrWhiteSpace(req?.RoNo) ? existing.RoNo : req.RoNo, existing.Vin, forLock: false, ct);
            if (ro is null) return Results.BadRequest(new { ok = false, errorCode = "INVALID_RO", error = roError });
            var nextTech = new[] { req?.TechnicianName, existing.TechnicianName, ro.Technician }.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim();
            if (nextTech is null)
                return Results.BadRequest(new { ok = false, errorCode = "MISSING_TECHNICIAN", error = "Nhập tên kỹ thuật viên đã thực hiện khắc phục." });

            var actor = ResolveActor(http);
            var role = ResolveActorRole(http);
            var nowUtc = DateTime.UtcNow.ToString("O");
            var nextRoNo = ro.Code;
            var nextNotes = string.IsNullOrWhiteSpace(req?.RemedyNotes)
                ? $"Hoàn thành khắc phục theo chiến dịch {existing.CampaignCode}."
                : req!.RemedyNotes!.Trim();

            var beforeSnapshot = BuildAuditSnapshot(existing);
            var afterSnapshot = new Dictionary<string, object?>
            {
                ["status"] = "Completed",
                ["isRoLocked"] = false,
                ["roNo"] = nextRoNo,
                ["technicianName"] = nextTech,
                ["remedyNotes"] = nextNotes,
                ["completedAtUtc"] = nowUtc,
                ["vrReportBatchNo"] = existing.VrReportBatchNo,
                ["vrReportedAtUtc"] = existing.VrReportedAtUtc
            };

            var entry = new RecallAuditEntry(
                Id: $"aud-{Guid.NewGuid():N}"[..12],
                ActionLabel: "Hoàn thành triệu hồi & Mở khóa RO",
                Actor: actor,
                ActorRole: role,
                Timestamp: nowUtc,
                Note: nextNotes,
                Before: beforeSnapshot,
                After: afterSnapshot
            );

            var history = new List<RecallAuditEntry> { entry };
            history.AddRange(existing.AuditHistory);

            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    UPDATE SvcRecallVinAlerts
                    SET Status = 'Completed',
                        IsRoLocked = 0,
                        RoNo = @roNo,
                        TechnicianName = @tech,
                        RemedyNotes = @notes,
                        CompletedAtUtc = @completedAt,
                        AuditHistoryJson = @audit,
                        UpdatedAtUtc = @updatedAt
                    WHERE Id = @id AND Status IN ('PendingAlert', 'LockedOnRo', 'InProgress')";
                VinaDbUtil.AddParameter(cmd, "@roNo", nextRoNo);
                VinaDbUtil.AddParameter(cmd, "@tech", nextTech);
                VinaDbUtil.AddParameter(cmd, "@notes", nextNotes);
                VinaDbUtil.AddParameter(cmd, "@completedAt", nowUtc);
                VinaDbUtil.AddParameter(cmd, "@audit", JsonSerializer.Serialize(history, JsonOpts));
                VinaDbUtil.AddParameter(cmd, "@updatedAt", nowUtc);
                VinaDbUtil.AddParameter(cmd, "@id", id);
                if (await cmd.ExecuteNonQueryAsync(ct) == 0)
                    return Results.Conflict(new { ok = false, error = $"VIN {existing.Vin} vừa được người khác xác nhận hoàn thành, vui lòng tải lại." });
            }

            var updated = await GetVinByIdAsync(conn, scope, id, ct);
            return Results.Ok(new
            {
                ok = true,
                item = updated,
                diff = entry,
                message = $"Đã xác nhận hoàn thành triệu hồi {existing.CampaignCode} cho VIN {existing.Vin} và mở khóa RO {nextRoNo}."
            });
        });

        group.MapPost("/vins/batch-report-vr", async (
            BatchReportVrRequest req,
            HttpContext http,
            AppDbContext db,
            CancellationToken ct) =>
        {
            if (req?.Ids is null || req.Ids.Count == 0)
            {
                return Results.BadRequest(new
                {
                    ok = false,
                    error = "Vui lòng chọn ít nhất 1 xe đã hoàn thành triệu hồi để gửi báo cáo Cục Đăng kiểm VN."
                });
            }

            if (string.IsNullOrWhiteSpace(req.ReportBatchNo))
                return Results.BadRequest(new { ok = false, errorCode = "MISSING_BATCH_NO", error = "Nhập số công văn hoặc mã hồ sơ đã nộp. Phần mềm chỉ ghi nhận, không tự gửi hồ sơ." });

            var conn = await EnsureReadyAsync(db, ct);
            var scope = SvcScope.Of(http);
            var distinctIds = req.Ids.Distinct().ToList();
            var actor = ResolveActor(http);
            var role = ResolveActorRole(http);
            var nowUtc = DateTime.UtcNow.ToString("O");
            var batchNo = req.ReportBatchNo.Trim().ToUpperInvariant();
            var note = string.IsNullOrWhiteSpace(req.Note)
                ? $"Nộp báo cáo kết quả thực hiện triệu hồi định kỳ lên Cục Đăng kiểm VN theo {RegulationRef}."
                : req.Note.Trim();

            var reportedIds = new List<int>();
            var skippedIds = new List<int>();
            var updatedItems = new List<RecallVinAlertDto>();

            foreach (var id in distinctIds)
            {
                var existing = await GetVinByIdAsync(conn, scope, id, ct);
                if (existing is null || !scope.Sees(existing.DealerCode) || !string.Equals(existing.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                {
                    skippedIds.Add(id);
                    continue;
                }

                var beforeSnapshot = BuildAuditSnapshot(existing);
                var afterSnapshot = new Dictionary<string, object?>
                {
                    ["status"] = "ReportedToVr",
                    ["isRoLocked"] = false,
                    ["roNo"] = existing.RoNo,
                    ["technicianName"] = existing.TechnicianName,
                    ["remedyNotes"] = existing.RemedyNotes,
                    ["completedAtUtc"] = existing.CompletedAtUtc,
                    ["vrReportBatchNo"] = batchNo,
                    ["vrReportedAtUtc"] = nowUtc
                };

                var entry = new RecallAuditEntry(
                    Id: $"aud-{Guid.NewGuid():N}"[..12],
                    ActionLabel: "Báo cáo Cục Đăng kiểm VN (TT 25/2019/TT-BGTVT)",
                    Actor: actor,
                    ActorRole: role,
                    Timestamp: nowUtc,
                    Note: $"{note} (Mã lô: {batchNo})",
                    Before: beforeSnapshot,
                    After: afterSnapshot
                );

                var history = new List<RecallAuditEntry> { entry };
                history.AddRange(existing.AuditHistory);

                await using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        UPDATE SvcRecallVinAlerts
                        SET Status = 'ReportedToVr',
                            IsRoLocked = 0,
                            VrReportBatchNo = @batchNo,
                            VrReportedAtUtc = @reportedAt,
                            AuditHistoryJson = @audit,
                            UpdatedAtUtc = @updatedAt
                        WHERE Id = @id";
                    VinaDbUtil.AddParameter(cmd, "@batchNo", batchNo);
                    VinaDbUtil.AddParameter(cmd, "@reportedAt", nowUtc);
                    VinaDbUtil.AddParameter(cmd, "@audit", JsonSerializer.Serialize(history, JsonOpts));
                    VinaDbUtil.AddParameter(cmd, "@updatedAt", nowUtc);
                    VinaDbUtil.AddParameter(cmd, "@id", id);
                    await cmd.ExecuteNonQueryAsync(ct);
                }

                reportedIds.Add(id);
                var fresh = await GetVinByIdAsync(conn, scope, id, ct);
                if (fresh is not null) updatedItems.Add(fresh);
            }

            if (reportedIds.Count == 0)
            {
                return Results.BadRequest(new
                {
                    ok = false,
                    error = "Không có xe nào ở trạng thái 'Đã hoàn thành (Completed)' trong danh sách đã chọn để gửi Cục Đăng kiểm VN.",
                    skippedIds
                });
            }

            return Results.Ok(new
            {
                ok = true,
                batchNo,
                regulationRef = RegulationRef,
                reportedCount = reportedIds.Count,
                skippedCount = skippedIds.Count,
                reportedIds,
                skippedIds,
                items = updatedItems,
                message = $"Đã ghi nhận {reportedIds.Count} xe thuộc hồ sơ {batchNo}. Phần mềm không tự gửi: hồ sơ phải được nộp Cục Đăng kiểm VN bên ngoài."
            });
        });

        return app;
    }

    private static readonly System.Text.RegularExpressions.Regex VinRegex = new("^[A-HJ-NPR-Z0-9]{17}$", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Lệnh sửa chữa phải có thật, thuộc phạm vi người dùng và đúng số khung của xe triệu hồi.</summary>
    private static async Task<(RepairOrder? ro, string? error)> FindRoAsync(AppDbContext db, string? roNo, string vin, bool forLock, CancellationToken ct)
    {
        var (ro, error) = await SvcScope.FindRoAsync(db, roNo, vin, ct);
        if (ro is null) return (null, error);
        if (forLock && ro.Status == ROStatus.Finished) return (null, $"Lệnh {ro.Code} đã giao xe.");
        if (!forLock && ro.Status is ROStatus.Created or ROStatus.Printed or ROStatus.Wait4Part or ROStatus.HasPart)
            return (null, $"Lệnh {ro.Code} mới ở bước báo giá, xe chưa vào sửa nên chưa thể hoàn thành triệu hồi.");
        return (ro, null);
    }

    private static async Task<RecallAuditEntry> LockAlertOnRoAsync(
        DbConnection conn,
        RecallVinAlertDto existing,
        string roNo,
        string actor,
        string role,
        string nowUtc,
        CancellationToken ct)
    {
        var beforeSnapshot = BuildAuditSnapshot(existing);
        var afterSnapshot = new Dictionary<string, object?>
        {
            ["status"] = "LockedOnRo",
            ["isRoLocked"] = true,
            ["roNo"] = roNo,
            ["technicianName"] = existing.TechnicianName,
            ["remedyNotes"] = existing.RemedyNotes,
            ["completedAtUtc"] = existing.CompletedAtUtc,
            ["vrReportBatchNo"] = existing.VrReportBatchNo,
            ["vrReportedAtUtc"] = existing.VrReportedAtUtc
        };

        var entry = new RecallAuditEntry(
            Id: $"aud-{Guid.NewGuid():N}"[..12],
            ActionLabel: "Kích hoạt Auto-Alert Khóa RO tại xưởng",
            Actor: actor,
            ActorRole: role,
            Timestamp: nowUtc,
            Note: $"Khóa Lệnh sửa chữa {roNo} do xe thuộc chiến dịch an toàn {existing.CampaignCode}.",
            Before: beforeSnapshot,
            After: afterSnapshot
        );

        var history = new List<RecallAuditEntry> { entry };
        history.AddRange(existing.AuditHistory);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            UPDATE SvcRecallVinAlerts
            SET Status = 'LockedOnRo',
                IsRoLocked = 1,
                RoNo = @roNo,
                AuditHistoryJson = @audit,
                UpdatedAtUtc = @updatedAt
            WHERE Id = @id AND Status IN ('PendingAlert', 'LockedOnRo', 'InProgress')";
        VinaDbUtil.AddParameter(cmd, "@roNo", roNo);
        VinaDbUtil.AddParameter(cmd, "@audit", JsonSerializer.Serialize(history, JsonOpts));
        VinaDbUtil.AddParameter(cmd, "@updatedAt", nowUtc);
        VinaDbUtil.AddParameter(cmd, "@id", existing.Id);
        await cmd.ExecuteNonQueryAsync(ct);

        return entry;
    }

    private static Dictionary<string, object?> BuildAuditSnapshot(RecallVinAlertDto row) => new()
    {
        ["status"] = row.Status,
        ["isRoLocked"] = row.IsRoLocked,
        ["roNo"] = row.RoNo,
        ["technicianName"] = row.TechnicianName,
        ["remedyNotes"] = row.RemedyNotes,
        ["completedAtUtc"] = row.CompletedAtUtc,
        ["vrReportBatchNo"] = row.VrReportBatchNo,
        ["vrReportedAtUtc"] = row.VrReportedAtUtc
    };

    private static bool IsOpenRecallStatus(string status) =>
        string.Equals(status, "PendingAlert", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(status, "LockedOnRo", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(status, "InProgress", StringComparison.OrdinalIgnoreCase);

    private static string? NormalizeSeverity(string? raw) => (raw ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "" or "critical" => "Critical",
        "high" => "High",
        "advisory" => "Advisory",
        _ => null
    };

    private static string ResolveActor(HttpContext http) =>
        http.User.FindFirst("name")?.Value
        ?? http.User.Identity?.Name
        ?? http.User.FindFirst(ClaimTypes.Name)?.Value
        ?? http.User.FindFirst("email")?.Value
        ?? "Cố vấn dịch vụ";

    private static string ResolveActorRole(HttpContext http) =>
        http.User.FindFirst("role")?.Value
        ?? http.User.FindFirst(ClaimTypes.Role)?.Value
        ?? "ServiceAdvisor";

    private static bool IsPostgres(AppDbContext db, DbConnection conn) =>
        db.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true
        || conn.GetType().Name.Contains("Npgsql", StringComparison.OrdinalIgnoreCase);

    private static async Task<DbConnection> EnsureReadyAsync(AppDbContext db, CancellationToken ct)
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        var isPg = IsPostgres(db, conn);
        var isMem = !isPg && VinaDbUtil.IsSqliteInMemory(conn.ConnectionString);
        var key = isMem
            ? $"mem:{RuntimeHelpers.GetHashCode(conn)}"
            : $"{(isPg ? "pg" : "sq")}:{conn.ConnectionString}";

        if (InitializedDbs.ContainsKey(key))
            return conn;

        await InitLock.WaitAsync(ct);
        try
        {
            if (InitializedDbs.ContainsKey(key))
                return conn;

            await CreateTablesAsync(conn, isPg, ct);
            await SvcSchema.AddColumnAsync(conn, isPg, "SvcRecallCampaigns", "OrgId", SvcSchema.OrgDefault, ct);
            await SvcSchema.AddColumnAsync(conn, isPg, "SvcRecallVinAlerts", "OrgId", SvcSchema.OrgDefault, ct);
            await SeedInitialDataAsync(conn, isPg, ct);
            InitializedDbs[key] = 1;
        }
        finally
        {
            InitLock.Release();
        }

        return conn;
    }

    private static async Task CreateTablesAsync(DbConnection conn, bool isPg, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = isPg
            ? @"
            CREATE TABLE IF NOT EXISTS SvcRecallCampaigns (
                Id SERIAL PRIMARY KEY,
                CampaignCode TEXT NOT NULL UNIQUE,
                Title TEXT NOT NULL,
                OemBulletinNo TEXT NOT NULL,
                Severity TEXT NOT NULL,
                MandatorySafetyLock INTEGER NOT NULL DEFAULT 1,
                AffectedModels TEXT NOT NULL,
                RemedyAction TEXT NOT NULL,
                StandardLaborHours DOUBLE PRECISION NOT NULL DEFAULT 1.0,
                PartKitCode TEXT NOT NULL DEFAULT '',
                Status TEXT NOT NULL DEFAULT 'Open',
                IssuedDate TEXT NOT NULL,
                VrNoticeRef TEXT NOT NULL DEFAULT '',
                CreatedBy TEXT NOT NULL DEFAULT 'system',
                CreatedAtUtc TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS SvcRecallVinAlerts (
                Id SERIAL PRIMARY KEY,
                CampaignId INTEGER NOT NULL,
                CampaignCode TEXT NOT NULL,
                Vin TEXT NOT NULL,
                PlateNo TEXT NOT NULL DEFAULT '',
                ModelName TEXT NOT NULL DEFAULT '',
                CustomerName TEXT NOT NULL DEFAULT '',
                CustomerPhone TEXT NOT NULL DEFAULT '',
                DealerCode TEXT NOT NULL DEFAULT 'VNN054',
                Status TEXT NOT NULL DEFAULT 'PendingAlert',
                RoNo TEXT NOT NULL DEFAULT '',
                IsRoLocked INTEGER NOT NULL DEFAULT 0,
                TechnicianName TEXT NOT NULL DEFAULT '',
                RemedyNotes TEXT NOT NULL DEFAULT '',
                CompletedAtUtc TEXT NULL,
                VrReportBatchNo TEXT NOT NULL DEFAULT '',
                VrReportedAtUtc TEXT NULL,
                AuditHistoryJson TEXT NOT NULL DEFAULT '[]',
                UpdatedAtUtc TEXT NOT NULL,
                UNIQUE (CampaignCode, Vin)
            );

            CREATE INDEX IF NOT EXISTS IX_SvcRecallVinAlerts_Vin ON SvcRecallVinAlerts (Vin);
            CREATE INDEX IF NOT EXISTS IX_SvcRecallVinAlerts_Status ON SvcRecallVinAlerts (Status);
            CREATE INDEX IF NOT EXISTS IX_SvcRecallVinAlerts_CampaignCode ON SvcRecallVinAlerts (CampaignCode);"
            : @"
            CREATE TABLE IF NOT EXISTS SvcRecallCampaigns (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CampaignCode TEXT NOT NULL UNIQUE,
                Title TEXT NOT NULL,
                OemBulletinNo TEXT NOT NULL,
                Severity TEXT NOT NULL,
                MandatorySafetyLock INTEGER NOT NULL DEFAULT 1,
                AffectedModels TEXT NOT NULL,
                RemedyAction TEXT NOT NULL,
                StandardLaborHours REAL NOT NULL DEFAULT 1.0,
                PartKitCode TEXT NOT NULL DEFAULT '',
                Status TEXT NOT NULL DEFAULT 'Open',
                IssuedDate TEXT NOT NULL,
                VrNoticeRef TEXT NOT NULL DEFAULT '',
                CreatedBy TEXT NOT NULL DEFAULT 'system',
                CreatedAtUtc TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS SvcRecallVinAlerts (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CampaignId INTEGER NOT NULL,
                CampaignCode TEXT NOT NULL,
                Vin TEXT NOT NULL,
                PlateNo TEXT NOT NULL DEFAULT '',
                ModelName TEXT NOT NULL DEFAULT '',
                CustomerName TEXT NOT NULL DEFAULT '',
                CustomerPhone TEXT NOT NULL DEFAULT '',
                DealerCode TEXT NOT NULL DEFAULT 'VNN054',
                Status TEXT NOT NULL DEFAULT 'PendingAlert',
                RoNo TEXT NOT NULL DEFAULT '',
                IsRoLocked INTEGER NOT NULL DEFAULT 0,
                TechnicianName TEXT NOT NULL DEFAULT '',
                RemedyNotes TEXT NOT NULL DEFAULT '',
                CompletedAtUtc TEXT NULL,
                VrReportBatchNo TEXT NOT NULL DEFAULT '',
                VrReportedAtUtc TEXT NULL,
                AuditHistoryJson TEXT NOT NULL DEFAULT '[]',
                UpdatedAtUtc TEXT NOT NULL,
                UNIQUE (CampaignCode, Vin)
            );

            CREATE INDEX IF NOT EXISTS IX_SvcRecallVinAlerts_Vin ON SvcRecallVinAlerts (Vin);
            CREATE INDEX IF NOT EXISTS IX_SvcRecallVinAlerts_Status ON SvcRecallVinAlerts (Status);
            CREATE INDEX IF NOT EXISTS IX_SvcRecallVinAlerts_CampaignCode ON SvcRecallVinAlerts (CampaignCode);";
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task SeedInitialDataAsync(DbConnection conn, bool isPg, CancellationToken ct)
    {
        await using (var chk = conn.CreateCommand())
        {
            chk.CommandText = "SELECT COUNT(1) FROM SvcRecallCampaigns";
            var count = Convert.ToInt64(await chk.ExecuteScalarAsync(ct));
            if (count > 0) return;
        }

        var now = DateTime.UtcNow;
        var createdIso = now.AddDays(-18).ToString("O");

        var campaigns = new[]
        {
            (
                Code: "RC-2026-ABS01",
                Title: "Cập nhật phần mềm bộ điều khiển phanh ABS/ESC chống bó cứng",
                Bulletin: "OEM-TB-2026-014",
                Severity: "Critical",
                Lock: 1,
                Models: "Santa Fe 2023-2025, Tucson 2024",
                Remedy: "Cập nhật phần mềm ECU phanh ABS/ESC phiên bản v4.12 bằng máy chẩn đoán GDS và kiểm tra mạch cầu chì HECU.",
                Hours: 0.8,
                PartKit: "KIT-HECU-ABS26",
                Status: "Open",
                Issued: "2026-01-15",
                VrRef: "VR-25/2019-TH-2026-014"
            ),
            (
                Code: "RC-2026-AIRBAG02",
                Title: "Thay cụm ngòi nổ túi khí hành khách phía trước (Takata)",
                Bulletin: "OEM-TB-2026-021",
                Severity: "Critical",
                Lock: 1,
                Models: "Accent 2019-2021, Elantra 2019-2020",
                Remedy: "Tháo taplo phụ, thay thế mới cụm ngòi nổ túi khí hành khách chính hãng, quét mã QR phụ tùng lưu hồ sơ Cục Đăng kiểm.",
                Hours: 1.5,
                PartKit: "84530-H6000-QQH",
                Status: "Open",
                Issued: "2026-02-02",
                VrRef: "VR-25/2019-TH-2026-021"
            ),
            (
                Code: "RC-2026-FUEL03",
                Title: "Kiểm tra & thay thế bơm nhiên liệu áp suất cao GDI",
                Bulletin: "OEM-TB-2026-033",
                Severity: "Critical",
                Lock: 1,
                Models: "Custin 2024, Palisade 2024, Stargazer 2023-2024",
                Remedy: "Đo áp suất đường ống rail, thay van điều áp hoặc cụm bơm cao áp GDI nếu áp suất tụt vượt ngưỡng 12%.",
                Hours: 2.0,
                PartKit: "35320-2GGA1-RC",
                Status: "Open",
                Issued: "2026-02-20",
                VrRef: "VR-25/2019-TH-2026-033"
            ),
            (
                Code: "RC-2026-EV04",
                Title: "Cập nhật phần mềm BMS quản lý pin cao áp & bộ sạc ICCU",
                Bulletin: "OEM-TB-2026-047",
                Severity: "Critical",
                Lock: 1,
                Models: "IONIQ 5 2023-2025, Kona Electric 2024",
                Remedy: "Kiểm tra mã lỗi DTC trên ICCU, cập nhật firmware BMS/ICCU mới nhất; thay cầu chì cao áp nếu có dấu hiệu quá nhiệt.",
                Hours: 1.2,
                PartKit: "36400-1XAA0-EV",
                Status: "Open",
                Issued: "2026-03-05",
                VrRef: "VR-25/2019-TH-2026-047"
            ),
            (
                Code: "RC-2026-STEER05",
                Title: "Kiểm tra mô-men siết khớp nối trục lái trợ lực điện MDPS",
                Bulletin: "OEM-TB-2026-052",
                Severity: "High",
                Lock: 1,
                Models: "Creta 2024-2025, Venue 2024",
                Remedy: "Kiểm tra khe hở khớp nối mềm MDPS, siết lại bu-lông đúng lực tiêu chuẩn 34 Nm và hiệu chuẩn cảm biến góc lái SAS.",
                Hours: 0.7,
                PartKit: "56315-2K000-FFF",
                Status: "Open",
                Issued: "2026-03-18",
                VrRef: "VR-25/2019-TH-2026-052"
            ),
            (
                Code: "RC-2026-SEAT06",
                Title: "Kiểm tra cơ cấu chốt khóa dây đai an toàn hàng ghế sau",
                Bulletin: "OEM-TB-2026-060",
                Severity: "Advisory",
                Lock: 0,
                Models: "Grand i10 2023-2025",
                Remedy: "Kiểm tra lực kéo nhả ngàm khóa dây đai an toàn hàng ghế thứ 2, thay cụm chốt nếu lực nhả không đạt tiêu chuẩn.",
                Hours: 0.5,
                PartKit: "89810-K7000-RC",
                Status: "Open",
                Issued: "2026-04-01",
                VrRef: "VR-25/2019-TH-2026-060"
            )
        };

        var campaignIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var c in campaigns)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = isPg
                ? @"INSERT INTO SvcRecallCampaigns
                    (CampaignCode, Title, OemBulletinNo, Severity, MandatorySafetyLock, AffectedModels, RemedyAction,
                     StandardLaborHours, PartKitCode, Status, IssuedDate, VrNoticeRef, CreatedBy, CreatedAtUtc)
                    VALUES
                    (@code, @title, @bulletin, @severity, @lock, @models, @remedy,
                     @hours, @partKit, @status, @issued, @vrRef, 'OEM-HQ', @createdAt)
                    RETURNING Id;"
                : @"INSERT INTO SvcRecallCampaigns
                    (CampaignCode, Title, OemBulletinNo, Severity, MandatorySafetyLock, AffectedModels, RemedyAction,
                     StandardLaborHours, PartKitCode, Status, IssuedDate, VrNoticeRef, CreatedBy, CreatedAtUtc)
                    VALUES
                    (@code, @title, @bulletin, @severity, @lock, @models, @remedy,
                     @hours, @partKit, @status, @issued, @vrRef, 'OEM-HQ', @createdAt);
                    SELECT last_insert_rowid();";

            VinaDbUtil.AddParameter(cmd, "@code", c.Code);
            VinaDbUtil.AddParameter(cmd, "@title", c.Title);
            VinaDbUtil.AddParameter(cmd, "@bulletin", c.Bulletin);
            VinaDbUtil.AddParameter(cmd, "@severity", c.Severity);
            VinaDbUtil.AddParameter(cmd, "@lock", c.Lock);
            VinaDbUtil.AddParameter(cmd, "@models", c.Models);
            VinaDbUtil.AddParameter(cmd, "@remedy", c.Remedy);
            VinaDbUtil.AddParameter(cmd, "@hours", c.Hours);
            VinaDbUtil.AddParameter(cmd, "@partKit", c.PartKit);
            VinaDbUtil.AddParameter(cmd, "@status", c.Status);
            VinaDbUtil.AddParameter(cmd, "@issued", c.Issued);
            VinaDbUtil.AddParameter(cmd, "@vrRef", c.VrRef);
            VinaDbUtil.AddParameter(cmd, "@createdAt", createdIso);

            campaignIds[c.Code] = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
        }

        // 16 seeded affected VINs across all 5 operational states
        var vinSeeds = new[]
        {
            ("RC-2026-ABS01", "RLUAB81C8RN001421", "30K-882.19", "Santa Fe 2.5 Turbo 2024", "Nguyễn Minh Quân", "0912345601", "LockedOnRo", "RO-2026-0412", 1, "KTV Trần Quốc Bảo", "Cảnh báo khóa RO tự động khi tiếp nhận bảo dưỡng 20.000km.", (string?)null, "", (string?)null),
            ("RC-2026-ABS01", "RLUAB81C9RN001422", "51L-451.08", "Tucson 1.6 Turbo 2024", "Trần Thị Lan Anh", "0988712302", "Completed", "RO-2026-0388", 0, "KTV Lê Văn Dũng", "Đã nạp firmware ABS v4.12 và kiểm tra cầu chì HECU đạt chuẩn.", now.AddDays(-3).ToString("O"), "", (string?)null),
            ("RC-2026-ABS01", "RLUAB81C0RN001423", "43A-619.45", "Santa Fe Hybrid 2025", "Phạm Hoàng Nam", "0905123803", "ReportedToVr", "RO-2026-0301", 0, "KTV Nguyễn Văn Hùng", "Hoàn tất cập nhật ECU phanh ABS/ESC, khách đã ký biên bản nghiệm thu.", now.AddDays(-9).ToString("O"), "VR-TT25-202604-001", now.AddDays(-6).ToString("O")),

            ("RC-2026-AIRBAG02", "RLUHC41C2KN018901", "30G-542.11", "Accent 1.4 AT 2020", "Lê Đức Thắng", "0913450014", "LockedOnRo", "RO-2026-0419", 1, "KTV Phạm Thành Công", "Khóa RO bắt buộc — chờ xuất kho cụm túi khí Takata 84530-H6000-QQH.", (string?)null, "", (string?)null),
            ("RC-2026-AIRBAG02", "RLUHC41C4KN018902", "29A-771.90", "Elantra 2.0 GLS 2020", "Vũ Thị Thu Hà", "0977234105", "PendingAlert", "", 0, "", "Đã gửi SMS & gọi nhắc lịch mời khách đưa xe vào xưởng thay túi khí.", (string?)null, "", (string?)null),
            ("RC-2026-AIRBAG02", "RLUHC41C6KN018903", "51H-204.66", "Accent 1.4 Đặc biệt 2021", "Đặng Quang Huy", "0903981206", "Completed", "RO-2026-0395", 0, "KTV Trần Quốc Bảo", "Đã thay mới cụm túi khí hành khách, quét mã QR serial TK-994821.", now.AddDays(-2).ToString("O"), "", (string?)null),
            ("RC-2026-AIRBAG02", "RLUHC41C8KN018904", "15A-883.24", "Elantra 1.6 AT 2019", "Hoàng Văn Tuấn", "0936112207", "ReportedToVr", "RO-2026-0289", 0, "KTV Lê Văn Dũng", "Thay cụm ngòi nổ túi khí Takata hoàn tất, lưu đủ ảnh chụp serial.", now.AddDays(-11).ToString("O"), "VR-TT25-202604-001", now.AddDays(-6).ToString("O")),

            ("RC-2026-FUEL03", "RLUCU81B1RN005112", "30L-119.88", "Custin 2.0T Cao cấp 2024", "Bùi Xuân Trường", "0918445508", "LockedOnRo", "RO-2026-0425", 1, "KTV Nguyễn Văn Hùng", "Xe vào bảo dưỡng định kỳ, tự động khóa RO kiểm tra bơm cao áp GDI.", (string?)null, "", (string?)null),
            ("RC-2026-FUEL03", "RLUCU81B3RN005113", "60K-332.17", "Palisade Calligraphy 2024", "Ngô Thị Mai Hương", "0908334409", "InProgress", "RO-2026-0421", 1, "KTV Phạm Thành Công", "Đang đo áp suất rail và thay cụm bơm nhiên liệu 35320-2GGA1-RC.", (string?)null, "", (string?)null),
            ("RC-2026-FUEL03", "RLUCU81B5RN005114", "30H-904.52", "Stargazer X 2024", "Đỗ Mạnh Cường", "0982556610", "Completed", "RO-2026-0399", 0, "KTV Trần Quốc Bảo", "Đã thay bơm nhiên liệu áp suất cao GDI, chạy thử 10km ổn định.", now.AddDays(-1).ToString("O"), "", (string?)null),

            ("RC-2026-EV04", "KMHKR81AFPU012345", "30K-999.05", "IONIQ 5 Prestige 2024", "Nguyễn Phương Thảo", "0919778811", "LockedOnRo", "RO-2026-0430", 1, "KTV Chuyên EV Đinh Văn Hải", "Cảnh báo pin cao áp BMS/ICCU — khóa RO chờ nạp bản vá ICCU v2.9.", (string?)null, "", (string?)null),
            ("RC-2026-EV04", "KMHKR81AFPU012346", "51K-678.95", "IONIQ 5 Exclusive 2024", "Lý Gia Bảo", "0909665512", "PendingAlert", "", 0, "", "Khách hẹn cuối tuần mang xe vào xưởng cập nhật BMS/ICCU.", (string?)null, "", (string?)null),
            ("RC-2026-EV04", "KMHKR81AFPU012347", "30L-505.79", "Kona Electric 2024", "Trịnh Quốc Khánh", "0975889913", "InProgress", "RO-2026-0428", 1, "KTV Chuyên EV Đinh Văn Hải", "Đang cập nhật phần mềm BMS và kiểm tra cầu chì ICCU.", (string?)null, "", (string?)null),

            ("RC-2026-STEER05", "RLUCR81C7RN007701", "36A-742.31", "Creta Đặc biệt 2024", "Phan Văn Lợi", "0945112214", "PendingAlert", "", 0, "", "Chưa phát sinh RO tại xưởng, đã đồng bộ danh sách cảnh báo từ Hãng.", (string?)null, "", (string?)null),
            ("RC-2026-STEER05", "RLUCR81C9RN007702", "51L-820.14", "Venue 1.0 Turbo 2024", "Võ Thị Ngọc Bích", "0938223315", "Completed", "RO-2026-0404", 0, "KTV Lê Văn Dũng", "Đã siết bu-lông trục lái MDPS đạt 34 Nm và hiệu chuẩn cảm biến SAS.", now.AddDays(-2).ToString("O"), "", (string?)null),

            ("RC-2026-SEAT06", "RLUI101B2RN009911", "30K-418.62", "Grand i10 1.2 AT 2024", "Chu Đình Sơn", "0966334416", "PendingAlert", "", 0, "", "Chiến dịch khuyến nghị kỹ thuật, kiểm tra kết hợp kỳ bảo dưỡng kế tiếp.", (string?)null, "", (string?)null)
        };

        foreach (var v in vinSeeds)
        {
            var (campCode, vin, plate, model, cust, phone, st, roNo, locked, tech, notes, compAt, vrBatch, vrAt) = v;
            var auditEntries = new List<RecallAuditEntry>();

            if (st == "ReportedToVr")
            {
                auditEntries.Add(new RecallAuditEntry(
                    Id: $"aud-vr-{vin[^4..]}",
                    ActionLabel: "Báo cáo Cục Đăng kiểm VN (TT 25/2019/TT-BGTVT)",
                    Actor: "Trưởng phòng Dịch vụ",
                    ActorRole: "ServiceManager",
                    Timestamp: vrAt ?? now.AddDays(-5).ToString("O"),
                    Note: $"Gửi báo cáo định kỳ theo {RegulationRef} (Lô {vrBatch})",
                    Before: new Dictionary<string, object?> { ["status"] = "Completed", ["vrReportBatchNo"] = "", ["vrReportedAtUtc"] = null },
                    After: new Dictionary<string, object?> { ["status"] = "ReportedToVr", ["vrReportBatchNo"] = vrBatch, ["vrReportedAtUtc"] = vrAt }
                ));
            }
            if (st is "Completed" or "ReportedToVr")
            {
                auditEntries.Add(new RecallAuditEntry(
                    Id: $"aud-cmp-{vin[^4..]}",
                    ActionLabel: "Hoàn thành triệu hồi & Mở khóa RO",
                    Actor: tech,
                    ActorRole: "Technician",
                    Timestamp: compAt ?? now.AddDays(-2).ToString("O"),
                    Note: notes,
                    Before: new Dictionary<string, object?> { ["status"] = "LockedOnRo", ["isRoLocked"] = true, ["roNo"] = roNo },
                    After: new Dictionary<string, object?> { ["status"] = "Completed", ["isRoLocked"] = false, ["roNo"] = roNo, ["technicianName"] = tech }
                ));
            }
            else if (st is "LockedOnRo" or "InProgress")
            {
                auditEntries.Add(new RecallAuditEntry(
                    Id: $"aud-lck-{vin[^4..]}",
                    ActionLabel: "Kích hoạt Auto-Alert Khóa RO tại xưởng",
                    Actor: "Hệ thống Auto-Alert Xưởng",
                    ActorRole: "System",
                    Timestamp: now.AddHours(-6).ToString("O"),
                    Note: notes,
                    Before: new Dictionary<string, object?> { ["status"] = "PendingAlert", ["isRoLocked"] = false, ["roNo"] = "" },
                    After: new Dictionary<string, object?> { ["status"] = st, ["isRoLocked"] = true, ["roNo"] = roNo }
                ));
            }
            else
            {
                auditEntries.Add(new RecallAuditEntry(
                    Id: $"aud-init-{vin[^4..]}",
                    ActionLabel: "Đồng bộ danh sách VIN triệu hồi từ Hãng",
                    Actor: "OEM Recall Sync",
                    ActorRole: "System",
                    Timestamp: createdIso,
                    Note: notes,
                    Before: new Dictionary<string, object?> { ["status"] = null, ["isRoLocked"] = false },
                    After: new Dictionary<string, object?> { ["status"] = "PendingAlert", ["isRoLocked"] = false }
                ));
            }

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO SvcRecallVinAlerts
                (CampaignId, CampaignCode, Vin, PlateNo, ModelName, CustomerName, CustomerPhone,
                 DealerCode, Status, RoNo, IsRoLocked, TechnicianName, RemedyNotes,
                 CompletedAtUtc, VrReportBatchNo, VrReportedAtUtc, AuditHistoryJson, UpdatedAtUtc)
                VALUES
                (@cid, @code, @vin, @plate, @model, @cust, @phone,
                 'VNN054', @status, @roNo, @locked, @tech, @notes,
                 @compAt, @vrBatch, @vrAt, @audit, @updated)";
            VinaDbUtil.AddParameter(cmd, "@cid", campaignIds[campCode]);
            VinaDbUtil.AddParameter(cmd, "@code", campCode);
            VinaDbUtil.AddParameter(cmd, "@vin", vin);
            VinaDbUtil.AddParameter(cmd, "@plate", plate);
            VinaDbUtil.AddParameter(cmd, "@model", model);
            VinaDbUtil.AddParameter(cmd, "@cust", cust);
            VinaDbUtil.AddParameter(cmd, "@phone", phone);
            VinaDbUtil.AddParameter(cmd, "@status", st);
            VinaDbUtil.AddParameter(cmd, "@roNo", roNo);
            VinaDbUtil.AddParameter(cmd, "@locked", locked);
            VinaDbUtil.AddParameter(cmd, "@tech", tech);
            VinaDbUtil.AddParameter(cmd, "@notes", notes);
            VinaDbUtil.AddParameter(cmd, "@compAt", compAt);
            VinaDbUtil.AddParameter(cmd, "@vrBatch", vrBatch);
            VinaDbUtil.AddParameter(cmd, "@vrAt", vrAt);
            VinaDbUtil.AddParameter(cmd, "@audit", JsonSerializer.Serialize(auditEntries, JsonOpts));
            VinaDbUtil.AddParameter(cmd, "@updated", compAt ?? now.AddHours(-2).ToString("O"));
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    private static async Task<List<RecallCampaignDto>> QueryCampaignsInternalAsync(
        DbConnection conn,
        SvcScope scope,
        string? q,
        string? status,
        string? severity,
        CancellationToken ct)
    {
        var list = new List<RecallCampaignDto>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT c.Id, c.CampaignCode, c.Title, c.OemBulletinNo, c.Severity, c.MandatorySafetyLock,
                   c.AffectedModels, c.RemedyAction, c.StandardLaborHours, c.PartKitCode, c.Status,
                   c.IssuedDate, c.VrNoticeRef, c.CreatedBy, c.CreatedAtUtc,
                   COUNT(v.Id) AS TotalVins,
                   SUM(CASE WHEN v.Status IN ('Completed', 'ReportedToVr') THEN 1 ELSE 0 END) AS CompletedVins,
                   SUM(CASE WHEN v.Status = 'LockedOnRo' THEN 1 ELSE 0 END) AS LockedVins,
                   SUM(CASE WHEN v.Status = 'ReportedToVr' THEN 1 ELSE 0 END) AS ReportedVins
            FROM SvcRecallCampaigns c
            LEFT JOIN SvcRecallVinAlerts v ON v.CampaignCode = c.CampaignCode AND v.OrgId = c.OrgId AND (@dealer = '' OR v.DealerCode = @dealer)
            WHERE c.OrgId = @org
            GROUP BY c.Id, c.CampaignCode, c.Title, c.OemBulletinNo, c.Severity, c.MandatorySafetyLock,
                     c.AffectedModels, c.RemedyAction, c.StandardLaborHours, c.PartKitCode, c.Status,
                     c.IssuedDate, c.VrNoticeRef, c.CreatedBy, c.CreatedAtUtc
            ORDER BY c.Id DESC";
        scope.Bind(cmd);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var totalVins = reader.IsDBNull(15) ? 0 : Convert.ToInt32(reader.GetValue(15));
            var completedVins = reader.IsDBNull(16) ? 0 : Convert.ToInt32(reader.GetValue(16));
            var lockedVins = reader.IsDBNull(17) ? 0 : Convert.ToInt32(reader.GetValue(17));
            var reportedVins = reader.IsDBNull(18) ? 0 : Convert.ToInt32(reader.GetValue(18));
            var rate = totalVins == 0 ? 0.0 : Math.Round((double)completedVins * 100.0 / totalVins, 1);

            list.Add(new RecallCampaignDto(
                Id: Convert.ToInt32(reader.GetValue(0)),
                CampaignCode: reader.GetString(1),
                Title: reader.GetString(2),
                OemBulletinNo: reader.GetString(3),
                Severity: reader.GetString(4),
                MandatorySafetyLock: Convert.ToInt32(reader.GetValue(5)) != 0,
                AffectedModels: reader.GetString(6),
                RemedyAction: reader.GetString(7),
                StandardLaborHours: Convert.ToDouble(reader.GetValue(8)),
                PartKitCode: reader.GetString(9),
                Status: reader.GetString(10),
                IssuedDate: reader.GetString(11),
                VrNoticeRef: reader.GetString(12),
                CreatedBy: reader.GetString(13),
                CreatedAtUtc: reader.GetString(14),
                TotalVins: totalVins,
                CompletedVins: completedVins,
                LockedVins: lockedVins,
                ReportedVins: reportedVins,
                CompletionRatePct: rate
            ));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            list = list.Where(c =>
                c.CampaignCode.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                c.Title.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                c.OemBulletinNo.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                c.AffectedModels.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                c.VrNoticeRef.Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
            list = list.Where(c => c.Status.Equals(status.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        if (!string.IsNullOrWhiteSpace(severity) && !severity.Equals("all", StringComparison.OrdinalIgnoreCase))
            list = list.Where(c => c.Severity.Equals(severity.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        return list;
    }

    private const string VinSelectSql = @"
        SELECT v.Id, v.CampaignId, v.CampaignCode, v.Vin, v.PlateNo, v.ModelName,
               v.CustomerName, v.CustomerPhone, v.DealerCode, v.Status, v.RoNo,
               v.IsRoLocked, v.TechnicianName, v.RemedyNotes, v.CompletedAtUtc,
               v.VrReportBatchNo, v.VrReportedAtUtc, v.AuditHistoryJson, v.UpdatedAtUtc,
               c.Title, c.OemBulletinNo, c.Severity, c.MandatorySafetyLock,
               c.RemedyAction, c.StandardLaborHours, c.PartKitCode, c.VrNoticeRef
        FROM SvcRecallVinAlerts v
        INNER JOIN SvcRecallCampaigns c ON c.CampaignCode = v.CampaignCode";

    private static async Task<List<RecallVinAlertDto>> QueryVinsInternalAsync(
        DbConnection conn,
        SvcScope scope,
        string? q,
        string? campaignCode,
        string? status,
        CancellationToken ct)
    {
        var list = new List<RecallVinAlertDto>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = VinSelectSql + " WHERE v.OrgId = @org AND (@dealer = '' OR v.DealerCode = @dealer) ORDER BY CASE v.Status WHEN 'LockedOnRo' THEN 0 WHEN 'InProgress' THEN 1 WHEN 'PendingAlert' THEN 2 WHEN 'Completed' THEN 3 ELSE 4 END, v.Id DESC";
        scope.Bind(cmd);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            list.Add(ReadVinAlert(reader));

        if (!string.IsNullOrWhiteSpace(campaignCode) && !campaignCode.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var cc = campaignCode.Trim();
            list = list.Where(x => x.CampaignCode.Equals(cc, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var st = status.Trim();
            list = list.Where(x => x.Status.Equals(st, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            list = list.Where(x =>
                x.Vin.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                x.PlateNo.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                x.CustomerName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                x.CustomerPhone.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                x.RoNo.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                x.CampaignCode.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                x.CampaignTitle.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                x.ModelName.Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return list;
    }

    private static async Task<List<RecallVinAlertDto>> QueryVinsByVinOrPlateAsync(
        DbConnection conn,
        SvcScope scope,
        string normalizedQuery,
        CancellationToken ct)
    {
        var list = new List<RecallVinAlertDto>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = VinSelectSql + " WHERE v.OrgId = @org AND (UPPER(v.Vin) = UPPER(@q) OR UPPER(v.PlateNo) = UPPER(@q)) ORDER BY v.Id DESC";
        VinaDbUtil.AddParameter(cmd, "@org", scope.Org);
        VinaDbUtil.AddParameter(cmd, "@q", normalizedQuery);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            list.Add(ReadVinAlert(reader));

        return list;
    }

    private static async Task<RecallVinAlertDto?> GetVinByIdAsync(DbConnection conn, SvcScope scope, int id, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = VinSelectSql + " WHERE v.Id = @id AND v.OrgId = @org";
        VinaDbUtil.AddParameter(cmd, "@org", scope.Org);
        VinaDbUtil.AddParameter(cmd, "@id", id);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? ReadVinAlert(reader) : null;
    }

    private static RecallVinAlertDto ReadVinAlert(DbDataReader r)
    {
        var auditJson = r.IsDBNull(17) ? "[]" : r.GetString(17);
        List<RecallAuditEntry> auditHistory;
        try
        {
            auditHistory = JsonSerializer.Deserialize<List<RecallAuditEntry>>(auditJson, JsonOpts) ?? new();
        }
        catch (Exception ex)
        {
            Serilog.Log.Warning(ex, "RecallCampaignEndpoints: không thể giải mã JSON lịch sử audit VIN.");
            auditHistory = new();
        }

        return new RecallVinAlertDto(
            Id: Convert.ToInt32(r.GetValue(0)),
            CampaignId: Convert.ToInt32(r.GetValue(1)),
            CampaignCode: r.GetString(2),
            Vin: r.GetString(3),
            PlateNo: r.IsDBNull(4) ? "" : r.GetString(4),
            ModelName: r.IsDBNull(5) ? "" : r.GetString(5),
            CustomerName: r.IsDBNull(6) ? "" : r.GetString(6),
            CustomerPhone: r.IsDBNull(7) ? "" : r.GetString(7),
            DealerCode: r.IsDBNull(8) ? "VNN054" : r.GetString(8),
            Status: r.GetString(9),
            RoNo: r.IsDBNull(10) ? "" : r.GetString(10),
            IsRoLocked: Convert.ToInt32(r.GetValue(11)) != 0,
            TechnicianName: r.IsDBNull(12) ? "" : r.GetString(12),
            RemedyNotes: r.IsDBNull(13) ? "" : r.GetString(13),
            CompletedAtUtc: r.IsDBNull(14) ? null : r.GetString(14),
            VrReportBatchNo: r.IsDBNull(15) ? "" : r.GetString(15),
            VrReportedAtUtc: r.IsDBNull(16) ? null : r.GetString(16),
            UpdatedAtUtc: r.IsDBNull(18) ? "" : r.GetString(18),
            CampaignTitle: r.GetString(19),
            OemBulletinNo: r.GetString(20),
            Severity: r.GetString(21),
            MandatorySafetyLock: Convert.ToInt32(r.GetValue(22)) != 0,
            RemedyAction: r.GetString(23),
            StandardLaborHours: Convert.ToDouble(r.GetValue(24)),
            PartKitCode: r.GetString(25),
            VrNoticeRef: r.GetString(26),
            AuditHistory: auditHistory
        );
    }
}

public record CreateRecallCampaignRequest(
    string CampaignCode,
    string Title,
    string? OemBulletinNo,
    string? Severity,
    bool? MandatorySafetyLock,
    string? AffectedModels,
    string? RemedyAction,
    double StandardLaborHours = 1.0,
    string? PartKitCode = null,
    string? Status = "Open",
    string? IssuedDate = null,
    string? VrNoticeRef = null,
    List<string>? InitialVins = null
);

public record LockRoRecallRequest(string? RoNo);

public record CompleteRecallVinRequest(
    string? RoNo,
    string? TechnicianName,
    string? RemedyNotes
);

public record BatchReportVrRequest(
    List<int> Ids,
    string? ReportBatchNo = null,
    string? Note = null
);

public record RecallAuditEntry(
    string Id,
    string ActionLabel,
    string Actor,
    string ActorRole,
    string Timestamp,
    string Note,
    Dictionary<string, object?>? Before,
    Dictionary<string, object?>? After
);

public record RecallCampaignDto(
    int Id,
    string CampaignCode,
    string Title,
    string OemBulletinNo,
    string Severity,
    bool MandatorySafetyLock,
    string AffectedModels,
    string RemedyAction,
    double StandardLaborHours,
    string PartKitCode,
    string Status,
    string IssuedDate,
    string VrNoticeRef,
    string CreatedBy,
    string CreatedAtUtc,
    int TotalVins,
    int CompletedVins,
    int LockedVins,
    int ReportedVins,
    double CompletionRatePct
);

public record RecallVinAlertDto(
    int Id,
    int CampaignId,
    string CampaignCode,
    string Vin,
    string PlateNo,
    string ModelName,
    string CustomerName,
    string CustomerPhone,
    string DealerCode,
    string Status,
    string RoNo,
    bool IsRoLocked,
    string TechnicianName,
    string RemedyNotes,
    string? CompletedAtUtc,
    string VrReportBatchNo,
    string? VrReportedAtUtc,
    string UpdatedAtUtc,
    string CampaignTitle,
    string OemBulletinNo,
    string Severity,
    bool MandatorySafetyLock,
    string RemedyAction,
    double StandardLaborHours,
    string PartKitCode,
    string VrNoticeRef,
    List<RecallAuditEntry> AuditHistory
);
