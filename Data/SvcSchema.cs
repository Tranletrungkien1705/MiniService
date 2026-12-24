using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using MiniService.Models;
using MiniService.Services;
using VinaCore.Core.Data;

namespace MiniService.Data;

/// <summary>Phạm vi cho SQL viết tay trên bảng Svc*. Dealer null = Hãng, thấy mọi đại lý trong tổ chức.</summary>
internal readonly record struct SvcScope(string Org, string? Dealer)
{
    public const string Filter = "OrgId = @org AND (@dealer = '' OR DealerCode = @dealer)";

    public static SvcScope Of(HttpContext http) =>
        new(http.RequestServices.GetRequiredService<ITenantContext>().OrgId.ToString(), DealerClaim.Scope(http.User));

    public bool Sees(string? dealerCode) => Dealer is null || string.Equals(Dealer, dealerCode, StringComparison.OrdinalIgnoreCase);

    public void Bind(DbCommand cmd)
    {
        VinaDbUtil.AddParameter(cmd, "@org", Org);
        VinaDbUtil.AddParameter(cmd, "@dealer", Dealer ?? "");
    }

    /// <summary>Lệnh sửa chữa phải có thật, thuộc phạm vi người dùng và đúng số khung.</summary>
    public static async Task<(RepairOrder? ro, string? error)> FindRoAsync(AppDbContext db, string? roNo, string vin, CancellationToken ct)
    {
        var code = roNo?.Trim();
        if (string.IsNullOrEmpty(code)) return (null, "Nhập số lệnh sửa chữa (RO) của xe này.");
        var ro = await db.ROs.AsNoTracking().Include(r => r.Car).Include(r => r.Customer).Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Code.ToUpper() == code.ToUpper(), ct);
        if (ro is null) return (null, $"Không tìm thấy lệnh sửa chữa {code}.");
        var roVin = string.IsNullOrWhiteSpace(ro.FrameNo) ? ro.Car?.Vin : ro.FrameNo;
        if (!string.Equals(roVin?.Trim(), vin.Trim(), StringComparison.OrdinalIgnoreCase))
            return (null, $"Lệnh {ro.Code} không phải của xe {vin}.");
        return ro.Status is ROStatus.Rejected or ROStatus.NotResponding ? (null, $"Lệnh {ro.Code} đã hủy.") : (ro, null);
    }
}

/// <summary>Thêm cột còn thiếu cho các bảng Svc* tạo bằng SQL viết tay. Chỉ thêm, không sửa không xóa.</summary>
internal static class SvcSchema
{
    public static readonly string OrgDefault = $"TEXT NOT NULL DEFAULT '{TenantContext.DefaultOrgId}'";

    /// <returns>true = cột vừa được thêm.</returns>
    public static async Task<bool> AddColumnAsync(DbConnection conn, bool isPg, string table, string column, string definition, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = isPg
            ? $"SELECT COUNT(1) FROM information_schema.columns WHERE table_schema = current_schema() AND table_name = '{table.ToLowerInvariant()}' AND column_name = '{column.ToLowerInvariant()}'"
            : $"SELECT COUNT(1) FROM pragma_table_info('{table}') WHERE name = '{column}'";
        if (Convert.ToInt64(await cmd.ExecuteScalarAsync(ct)) > 0) return false;
        cmd.CommandText = $"ALTER TABLE {table} ADD COLUMN {(isPg ? "IF NOT EXISTS " : "")}{column} {definition}";
        await cmd.ExecuteNonQueryAsync(ct);
        return true;
    }
}
