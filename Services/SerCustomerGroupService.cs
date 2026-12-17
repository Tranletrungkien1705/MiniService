using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class SerCustomerGroupCustomerDto
{
    public int CusID { get; set; }
    public string? Description { get; set; }
}

public class SerCustomerGroupDto
{
    public string? DealerCode { get; set; }
    public string? GroupNo { get; set; }
    public string? GroupName { get; set; }
    public string? Address { get; set; }
    public string? TelePhone { get; set; }
    public string? Fax { get; set; }
    public string? Email { get; set; }
    public string? TaxCode { get; set; }
    public string? Description { get; set; }
    public string? IsActive { get; set; }
    public List<SerCustomerGroupCustomerDto>? Customers { get; set; }
}

public interface ISerCustomerGroupService
{
    Task<SerPagedData<object>> SearchHQAsync(string? groupNo, string? groupName, string? address, string? dealerCode, int pageIndex, int pageSize);
    Task<SerPagedData<object>> SearchDLAsync(string? groupNo, string? groupName, string? address, string? dealerCode, int pageIndex, int pageSize);
    Task<SerApiResult<object>> GetByCustomerGroupNoAsync(string? groupNo, string? dealerCode);
    Task<SerApiResult<object>> CreateAsync(SerCustomerGroupDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> UpdateAsync(SerCustomerGroupDto? rq, string? scopedDealer, string actor);
    Task<SerApiResult<object>> DeleteAsync(string? groupNo, string? scopedDealer, string actor);
    Task<byte[]> ExportCsvAsync(string? groupNo, string? groupName, string? address, string? dealerCode, bool dealerExact);
}

/// <summary>
/// Port 1:1 SerCustomerGroupController.cs (8 actions) &amp; BizCarSv.Master.cs — Ser_CustomerGroup &amp; Ser_CustomerGroupCustomer.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\SerCustomerGroupController.cs
/// </summary>
public class SerCustomerGroupService(AppDbContext db) : ISerCustomerGroupService
{
    private static object ProjectHeader(SerCustomerGroup x) => new
    {
        x.Id,
        x.DealerCode,
        x.GroupNo,
        x.GroupName,
        x.Address,
        x.TelePhone,
        x.Fax,
        x.Email,
        x.TaxCode,
        x.Description,
        x.IsActive,
        x.CreatedDate,
        x.CreatedBy,
        x.LogLUDateTime,
        x.LogLUBy
    };

    private static object ProjectMember(SerCustomerGroupCustomer c) => new
    {
        c.Id,
        c.CustomerGroupId,
        c.GroupNo,
        c.CusID,
        c.DealerCode,
        c.CusName,
        c.Address,
        c.Mobile,
        c.Description,
        c.LogLUDateTime,
        c.LogLUBy
    };

    private IQueryable<SerCustomerGroup> BuildQuery(string? groupNo, string? groupName, string? address, string? dealerCode, bool dealerExact)
    {
        var q = db.SerCustomerGroups.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(groupNo))
        {
            var pat = SerDebitPaymentCore.LikePattern(groupNo);
            q = q.Where(x => EF.Functions.Like(x.GroupNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(groupName))
        {
            var pat = SerDebitPaymentCore.LikePattern(groupName);
            q = q.Where(x => EF.Functions.Like(x.GroupName, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(address))
        {
            var pat = SerDebitPaymentCore.LikePattern(address);
            q = q.Where(x => EF.Functions.Like(x.Address, pat, "\\"));
        }
        return q;
    }

    private static async Task<SerPagedData<object>> PageAsync(IQueryable<SerCustomerGroup> q, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;
        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.GroupNo).ThenBy(x => x.DealerCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(rows.Select(ProjectHeader).ToList(), pageIndex, pageSize, total, pageCount);
    }

    public Task<SerPagedData<object>> SearchHQAsync(string? groupNo, string? groupName, string? address, string? dealerCode, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(groupNo, groupName, address, dealerCode, dealerExact: false), pageIndex, pageSize);

    public Task<SerPagedData<object>> SearchDLAsync(string? groupNo, string? groupName, string? address, string? dealerCode, int pageIndex, int pageSize)
        => PageAsync(BuildQuery(groupNo, groupName, address, dealerCode, dealerExact: true), pageIndex, pageSize);

    public async Task<SerApiResult<object>> GetByCustomerGroupNoAsync(string? groupNo, string? dealerCode)
    {
        if (string.IsNullOrWhiteSpace(groupNo))
            return new(false, 400, "ErrCarSv.SerCustomerGroup_CustomerGroupNoInvalid", "Mã khách đoàn (GroupNo) không được trống.", null);
        var code = groupNo.Trim().ToUpperInvariant();
        var q = db.SerCustomerGroups.AsNoTracking().Include(x => x.Customers).Where(x => x.GroupNo == code);
        if (!string.IsNullOrWhiteSpace(dealerCode))
        {
            var dc = dealerCode.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.SerCustomerGroup_NotExist", $"Không tìm thấy nhóm khách hàng {code}.", null);

        return new(true, 200, "0", "OK", new
        {
            Header = ProjectHeader(entity),
            Lst_Ser_CustomerGroupCustomer = entity.Customers.Select(ProjectMember).ToList()
        });
    }

    private async Task<(SerApiResult<object>? Err, List<SerCustomerGroupCustomer> List)> BuildMembersAsync(
        List<SerCustomerGroupCustomerDto>? rows, string groupNo, string dealer, string actor)
    {
        var list = new List<SerCustomerGroupCustomer>();
        if (rows == null || rows.Count == 0) return (null, list);

        var seen = new HashSet<int>();
        foreach (var r in rows)
        {
            if (r.CusID <= 0)
                return (new(false, 400, "ErrCarSv.Ser_Customer_Get_DL", "CusID không hợp lệ.", null), []);
            if (!seen.Add(r.CusID)) continue;
            // P1: Bắt buộc lọc c.DealerCode == dealer để chặn gắn khách hàng của đại lý khác
            var cus = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == r.CusID && c.DealerCode == dealer);
            if (cus == null)
                return (new(false, 404, "ErrCarSv.Ser_Customer_Get_DL", $"Không tìm thấy khách hàng ID {r.CusID} thuộc đại lý {dealer}.", null), []);
            list.Add(new SerCustomerGroupCustomer
            {
                GroupNo = groupNo,
                CusID = cus.Id,
                DealerCode = dealer,
                CusName = cus.Name,
                Address = cus.Address,
                Mobile = cus.Mobile ?? cus.Phone,
                Description = r.Description?.Trim(),
                LogLUDateTime = DateTime.Now,
                LogLUBy = actor
            });
        }
        return (null, list);
    }

    public async Task<SerApiResult<object>> CreateAsync(SerCustomerGroupDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.SerCustomerGroup_Create", "Dữ liệu đầu vào không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.GroupNo))
            return new(false, 400, "ErrCarSv.SerCustomerGroup_Create_InvalidGroupNo", "Mã khách đoàn (GroupNo) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.GroupName))
            return new(false, 400, "ErrCarSv.SerCustomerGroup_Create_InvalidGroupName", "Tên khách đoàn (GroupName) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.Address))
            return new(false, 400, "ErrCarSv.SerCustomerGroup_Create_InvalidAddress", "Địa chỉ không được trống.", null);

        var dealer = !string.IsNullOrWhiteSpace(scopedDealer) ? scopedDealer.Trim().ToUpperInvariant() : (rq.DealerCode?.Trim().ToUpperInvariant() ?? "VNN054");
        var groupNo = rq.GroupNo.Trim().ToUpperInvariant();
        if (await db.SerCustomerGroups.AnyAsync(x => x.DealerCode == dealer && x.GroupNo == groupNo))
            return new(false, 409, "ErrCarSv.SerCustomerGroup_Create_GroupNoExist", $"Mã khách đoàn {groupNo} đã tồn tại tại đại lý {dealer}.", null);

        var (memErr, members) = await BuildMembersAsync(rq.Customers, groupNo, dealer, actor);
        if (memErr != null) return memErr;

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var now = DateTime.Now;
            var entity = new SerCustomerGroup
            {
                DealerCode = dealer,
                GroupNo = groupNo,
                GroupName = rq.GroupName.Trim(),
                Address = rq.Address.Trim(),
                TelePhone = rq.TelePhone?.Trim(),
                Fax = rq.Fax?.Trim(),
                Email = rq.Email?.Trim(),
                TaxCode = rq.TaxCode?.Trim(),
                Description = rq.Description?.Trim(),
                IsActive = string.IsNullOrWhiteSpace(rq.IsActive) ? "1" : rq.IsActive.Trim(),
                CreatedDate = now,
                CreatedBy = actor,
                LogLUDateTime = now,
                LogLUBy = actor,
                Customers = members
            };
            db.SerCustomerGroups.Add(entity);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "Created", new { Header = ProjectHeader(entity), Lst_Ser_CustomerGroupCustomer = entity.Customers.Select(ProjectMember).ToList() });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> UpdateAsync(SerCustomerGroupDto? rq, string? scopedDealer, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.SerCustomerGroup_Update", "Dữ liệu đầu vào không hợp lệ.", null);
        if (string.IsNullOrWhiteSpace(rq.GroupNo))
            return new(false, 400, "ErrCarSv.SerCustomerGroup_Update_InvalidGroupNo", "Mã khách đoàn (GroupNo) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.GroupName))
            return new(false, 400, "ErrCarSv.SerCustomerGroup_Update_InvalidGroupName", "Tên khách đoàn (GroupName) không được trống.", null);
        if (string.IsNullOrWhiteSpace(rq.Address))
            return new(false, 400, "ErrCarSv.SerCustomerGroup_Update_InvalidAddress", "Địa chỉ không được trống.", null);

        var groupNo = rq.GroupNo.Trim().ToUpperInvariant();
        var dealer = !string.IsNullOrWhiteSpace(scopedDealer) ? scopedDealer.Trim().ToUpperInvariant() : (rq.DealerCode?.Trim().ToUpperInvariant() ?? "VNN054");

        // Bắt buộc lọc DealerCode ngay trong query
        var entity = await db.SerCustomerGroups.Include(x => x.Customers)
            .FirstOrDefaultAsync(x => x.GroupNo == groupNo && x.DealerCode == dealer);
        if (entity == null)
            return new(false, 404, "ErrCarSv.SerCustomerGroup_Update_GroupNoNotExist", $"Không tìm thấy nhóm khách hàng {groupNo} thuộc đại lý {dealer}.", null);

        List<SerCustomerGroupCustomer>? newMembers = null;
        if (rq.Customers != null)
        {
            var (memErr, built) = await BuildMembersAsync(rq.Customers, groupNo, dealer, actor);
            if (memErr != null) return memErr;
            newMembers = built;
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            entity.GroupName = rq.GroupName.Trim();
            entity.Address = rq.Address.Trim();
            if (rq.TelePhone != null) entity.TelePhone = rq.TelePhone.Trim();
            if (rq.Fax != null) entity.Fax = rq.Fax.Trim();
            if (rq.Email != null) entity.Email = rq.Email.Trim();
            if (rq.TaxCode != null) entity.TaxCode = rq.TaxCode.Trim();
            if (rq.Description != null) entity.Description = rq.Description.Trim();
            if (!string.IsNullOrWhiteSpace(rq.IsActive)) entity.IsActive = rq.IsActive.Trim();

            if (newMembers != null)
            {
                db.SerCustomerGroupCustomers.RemoveRange(entity.Customers);
                entity.Customers.Clear();
                foreach (var c in newMembers)
                    entity.Customers.Add(c);
            }

            entity.LogLUDateTime = DateTime.Now;
            entity.LogLUBy = actor;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, 200, "0", "Updated", new { Header = ProjectHeader(entity), Lst_Ser_CustomerGroupCustomer = entity.Customers.Select(ProjectMember).ToList() });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<SerApiResult<object>> DeleteAsync(string? groupNo, string? scopedDealer, string actor)
    {
        if (string.IsNullOrWhiteSpace(groupNo))
            return new(false, 400, "ErrCarSv.SerCustomerGroup_CustomerGroupNoInvalid", "Mã khách đoàn (GroupNo) không được trống.", null);
        var code = groupNo.Trim().ToUpperInvariant();
        var q = db.SerCustomerGroups.Include(x => x.Customers).Where(x => x.GroupNo == code);
        if (!string.IsNullOrWhiteSpace(scopedDealer))
        {
            var dc = scopedDealer.Trim();
            q = q.Where(x => x.DealerCode == dc);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return new(false, 404, "ErrCarSv.SerCustomerGroup_NotExist", $"Không tìm thấy nhóm khách hàng {code}.", null);

        db.SerCustomerGroups.Remove(entity);
        await db.SaveChangesAsync();
        return new(true, 200, "0", "Deleted", new { GroupNo = code, DealerCode = entity.DealerCode, DeletedBy = actor });
    }

    public async Task<byte[]> ExportCsvAsync(string? groupNo, string? groupName, string? address, string? dealerCode, bool dealerExact)
    {
        var list = await BuildQuery(groupNo, groupName, address, dealerCode, dealerExact)
            .OrderBy(x => x.GroupNo).ThenBy(x => x.DealerCode).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("GroupNo,DealerCode,GroupName,Address,TelePhone,Fax,Email,TaxCode,IsActive");
        foreach (var x in list)
            sb.AppendLine(string.Join(",", Csv(x.GroupNo), Csv(x.DealerCode), Csv(x.GroupName), Csv(x.Address), Csv(x.TelePhone), Csv(x.Fax), Csv(x.Email), Csv(x.TaxCode), Csv(x.IsActive)));
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private static string Csv(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
}
