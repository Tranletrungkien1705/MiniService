using System.Linq.Expressions;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniService.Models;

namespace MiniService.Data;

public sealed class DealerScopeException(string message) : Exception(message);

/// <summary>
/// Phạm vi đại lý áp một chỗ cho mọi truy vấn và mọi lần ghi qua EF. Phiên đại lý chỉ thấy và sửa dòng của mình;
/// danh mục của Hãng (mã trống, HTC, ALL) đọc được nhưng không sửa được. SQL viết tay phải tự lọc.
/// </summary>
public partial class AppDbContext
{
    public string? ScopeDealer => _tenant.DealerCode;
    public Guid CurrentOrgId => _orgId;

    // Danh mục dùng chung: dòng của Hãng hiện cho mọi đại lý.
    private static readonly Regex Catalog = new("^(Mst|SerMst|TSTMst|Sys|MapSG|SerCampaign|BtlBulletin|SerTechnicalLibrary|SerServicePackage|SerInsurance|DlrMst|SerCustomerGroup$|Jdp)", RegexOptions.Compiled);
    // Đại lý được đọc của nhau: danh sách đại lý và phụ tùng đang chào chia sẻ.
    private static readonly HashSet<Type> OpenToAll = [typeof(MstDealer), typeof(SPSharePartDetail)];

    private void ApplyDealerScope(ModelBuilder b)
    {
        foreach (var t in b.Model.GetEntityTypes().ToList())
        {
            if (t.FindProperty("DealerCode")?.ClrType != typeof(string) || OpenToAll.Contains(t.ClrType)) continue;
            var x = Expression.Parameter(t.ClrType, "x");
            var code = Expression.Property(x, "DealerCode");
            var mine = Expression.Property(Expression.Constant(this), nameof(ScopeDealer));
            Expression ok = Expression.OrElse(Expression.Equal(mine, Expression.Constant(null, typeof(string))), Expression.Equal(code, mine));
            if (Catalog.IsMatch(t.ClrType.Name))
                foreach (var shared in new[] { null, "", "HTC", "ALL" })
                    ok = Expression.OrElse(ok, Expression.Equal(code, Expression.Constant(shared, typeof(string))));
            And(b, t.ClrType, x, ok);
        }

        // Bảng con không có mã đại lý: đi theo bảng cha.
        Child<RepairLine>(b, x => ScopeDealer == null || ROs.Any(p => p.Id == x.ROId));
        Child<StockOut>(b, x => ScopeDealer == null || ROs.Any(p => p.Id == x.ROId));
        Child<Payment>(b, x => ScopeDealer == null || ROs.Any(p => p.Id == x.ROId));
        Child<SerROAttachment>(b, x => ScopeDealer == null || ROs.Any(p => p.Id == x.ROId));
        Child<SerROMemberVoucher>(b, x => ScopeDealer == null || ROs.Any(p => p.Id == x.ROId));
        Child<SerInvQuotePartItem>(b, x => ScopeDealer == null || SerInvQuotes.Any(p => p.Id == x.QuoteId));
        Child<SerOrderPartDtl>(b, x => ScopeDealer == null || Set<SerOrderPart>().Any(p => p.Id == x.OrderPartId));
        Child<SerROWarrantyReportServiceItem>(b, x => ScopeDealer == null || Set<SerROWarrantyReport>().Any(p => p.Id == x.ROWId));
        Child<SerROWarrantyReportPartItem>(b, x => ScopeDealer == null || Set<SerROWarrantyReport>().Any(p => p.Id == x.ROWId));
        Child<SerROWarrantyReportTransaction>(b, x => ScopeDealer == null || Set<SerROWarrantyReport>().Any(p => p.Id == x.ROWId));
        Child<SerInvStockAdjDetail>(b, x => ScopeDealer == null || Set<SerInvStockAdj>().Any(p => p.Id == x.StockAdjId));
        Child<SerInvStockOutOrderDetail>(b, x => ScopeDealer == null || Set<SerInvStockOutOrder>().Any(p => p.Id == x.StockOutOrderID));
    }

    private static void Child<T>(ModelBuilder b, Expression<Func<T, bool>> f) where T : class => And(b, typeof(T), f.Parameters[0], f.Body);

    private static void And(ModelBuilder b, Type type, ParameterExpression x, Expression extra)
    {
        var old = b.Model.FindEntityType(type)!.GetQueryFilter();
        var body = old is null ? extra : Expression.AndAlso(new Swap(old.Parameters[0], x).Visit(old.Body), extra);
        b.Entity(type).HasQueryFilter(Expression.Lambda(body, x));
    }

    private sealed class Swap(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
    }

    private void GuardDealerWrites()
    {
        if (ScopeDealer is not { } mine) return;
        foreach (var e in ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
        {
            if (e.Metadata.FindProperty("DealerCode")?.ClrType != typeof(string))
            {
                if (Catalog.IsMatch(e.Metadata.ClrType.Name) && !e.Metadata.GetForeignKeys().Any(k => k.PrincipalEntityType.FindProperty("DealerCode") != null))
                    throw new DealerScopeException("Danh mục này do Hãng quản lý, đại lý không được thay đổi.");
                continue;
            }
            var p = e.Property("DealerCode");
            if (e.State != EntityState.Added && !string.Equals((string?)p.OriginalValue, mine, StringComparison.Ordinal))
                throw new DealerScopeException("Không có quyền thay đổi dữ liệu của đại lý khác hoặc của Hãng.");
            // Dòng mới và dòng sửa luôn thuộc đại lý của phiên, bất kể client gửi gì.
            if (e.State != EntityState.Deleted && !string.Equals((string?)p.CurrentValue, mine, StringComparison.Ordinal)) p.CurrentValue = mine;
        }
    }
}
