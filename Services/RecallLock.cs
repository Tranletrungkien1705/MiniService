using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;
using VinaCore.Core.Data;

namespace MiniService.Services;

/// <summary>Khóa an toàn triệu hồi: xe còn chiến dịch bắt buộc chưa khắc phục thì không quyết toán, không giao xe.</summary>
public static class RecallLock
{
    /// <summary>null = không bị khóa. Khóa theo số khung trong cả tổ chức, xe sang đại lý khác vẫn bị khóa.</summary>
    public static async Task<string?> BlockReasonAsync(AppDbContext db, RepairOrder ro, CancellationToken ct = default)
    {
        var vin = (string.IsNullOrWhiteSpace(ro.FrameNo)
            ? await db.Cars.Where(c => c.Id == ro.CarId).Select(c => c.Vin).FirstOrDefaultAsync(ct)
            : ro.FrameNo)?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(vin)) return null;

        var conn = db.Database.GetDbConnection();
        var opened = conn.State != ConnectionState.Open;
        if (opened) await db.Database.OpenConnectionAsync(ct);
        try
        {
            // Bảng chỉ có khi màn triệu hồi đã chạy; hỏi catalog trước để không làm hỏng giao dịch PostgreSQL đang mở.
            var isPg = db.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var cat = Command(db, conn, isPg
                ? "SELECT column_name FROM information_schema.columns WHERE table_schema = current_schema() AND table_name = 'svcrecallvinalerts'"
                : "SELECT name FROM pragma_table_info('SvcRecallVinAlerts')"))
            await using (var rc = await cat.ExecuteReaderAsync(ct))
                while (await rc.ReadAsync(ct)) columns.Add(rc.GetString(0));
            if (columns.Count == 0) return null;
            var byOrg = columns.Contains("OrgId") ? "AND v.OrgId = @org" : "";   // CSDL cũ chưa mở màn triệu hồi sau khi nâng cấp

            await using var cmd = Command(db, conn, $@"
                SELECT v.CampaignCode FROM SvcRecallVinAlerts v JOIN SvcRecallCampaigns c ON c.Id = v.CampaignId
                WHERE UPPER(v.Vin) = @vin {byOrg}
                  AND v.Status IN ('PendingAlert', 'LockedOnRo', 'InProgress')
                  AND (c.MandatorySafetyLock = 1 OR c.Severity = 'Critical')
                ORDER BY v.CampaignCode");
            VinaDbUtil.AddParameter(cmd, "@vin", vin);
            if (byOrg.Length > 0) VinaDbUtil.AddParameter(cmd, "@org", ro.OrgId.ToString());
            var codes = new List<string>();
            await using var rd = await cmd.ExecuteReaderAsync(ct);
            while (await rd.ReadAsync(ct)) codes.Add(rd.GetString(0));
            return codes.Count == 0 ? null
                : $"Xe {vin} còn triệu hồi an toàn bắt buộc chưa khắc phục ({string.Join(", ", codes)}). Hoàn thành triệu hồi rồi mới quyết toán, giao xe.";
        }
        finally { if (opened) await db.Database.CloseConnectionAsync(); }
    }

    private static DbCommand Command(AppDbContext db, DbConnection conn, string sql)
    {
        var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Transaction = (db.Database.CurrentTransaction as Microsoft.EntityFrameworkCore.Infrastructure.IInfrastructure<DbTransaction>)?.Instance;
        return cmd;
    }
}
