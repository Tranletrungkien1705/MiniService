using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

public class MstCalendarResetYearRqDto
{
    public string? CalendarType { get; set; }
    public string? Year { get; set; }
    public string? StatusValue_Monday { get; set; }
    public string? StatusValue_Tuesday { get; set; }
    public string? StatusValue_Wednesday { get; set; }
    public string? StatusValue_Thursday { get; set; }
    public string? StatusValue_Friday { get; set; }
    public string? StatusValue_Saturday { get; set; }
    public string? StatusValue_Sunday { get; set; }
}

public class MstCalendarUpdateStatusRqDto
{
    public string? CalendarType { get; set; }
    public string? Date { get; set; }
    public string? StatusValue { get; set; }
}

public interface IMstCalendarService
{
    Task<SerPagedData<object>> SearchAsync(string? year, string? calendarType, int pageIndex, int pageSize);
    Task<SerApiResult<object>> ResetYearAsync(MstCalendarResetYearRqDto? rq, string actor);
    Task<SerApiResult<object>> UpdateStatusValueAsync(string? calendarType, string? date, string? statusValue, string actor);
}

/// <summary>
/// Port 1:1 MstCalendarController.cs (3 actions) &amp; BizCarSv.Master.cs — Mst_Calendar.
/// Nguồn canonical: D:\idocNet\2023.H.CarServices\13.ClientGate\V10\idn.CarSv\idn.CarService.WebAPI\Controllers\MstCalendarController.cs
/// </summary>
public class MstCalendarService(AppDbContext db) : IMstCalendarService
{
    public async Task<SerPagedData<object>> SearchAsync(string? year, string? calendarType, int pageIndex, int pageSize)
    {
        if (pageSize <= 0) pageSize = 10;
        if (pageIndex < 0) pageIndex = 0;

        var q = db.MstCalendars.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(calendarType))
        {
            var ct = calendarType.Trim().ToUpperInvariant();
            q = q.Where(x => x.CalendarType == ct);
        }
        if (!string.IsNullOrWhiteSpace(year) && int.TryParse(year.Trim(), out var yr))
        {
            var prefix = $"{yr:D4}-%";
            q = q.Where(x => EF.Functions.Like(x.Date, prefix));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderBy(x => x.Date).ThenBy(x => x.CalendarType)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync();

        var items = rows.Select(c => (object)new
        {
            c.Id,
            c.CalendarType,
            c.Date,
            c.StatusValue,
            c.LogLUDateTime,
            c.LogLUBy
        }).ToList();

        var pageCount = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
        return new SerPagedData<object>(items, pageIndex, pageSize, total, pageCount);
    }

    public async Task<SerApiResult<object>> ResetYearAsync(MstCalendarResetYearRqDto? rq, string actor)
    {
        if (rq == null)
            return new(false, 400, "ErrCarSv.MstCalendar_ResetYear_InvalidInput", "Dữ liệu thiết lập lịch năm không hợp lệ.", null);

        if (string.IsNullOrWhiteSpace(rq.CalendarType))
            return new(false, 400, "ErrCarSv.MstCalendar_ResetYear_CalendarTypeIsEmpty", "Loại lịch (CalendarType) không được trống.", null);

        if (string.IsNullOrWhiteSpace(rq.Year))
            return new(false, 400, "ErrCarSv.MstCalendar_ResetYear_YearIsEmpty", "Năm (Year) không được trống.", null);

        if (!int.TryParse(rq.Year.Trim(), out var nYear) || nYear < 1900 || nYear > 2100)
            return new(false, 400, "ErrCarSv.Mst_Calendar_ResetYear_InvalidYear", $"Năm '{rq.Year}' phải nằm trong khoảng 1900..2100.", null);

        var calType = rq.CalendarType.Trim().ToUpperInvariant();
        var prefix = $"{nYear:D4}-%";

        var existing = await db.MstCalendars
            .Where(x => x.CalendarType == calType && EF.Functions.Like(x.Date, prefix))
            .ToListAsync();
        if (existing.Count > 0)
            db.MstCalendars.RemoveRange(existing);

        var map = new Dictionary<DayOfWeek, string>
        {
            [DayOfWeek.Monday] = string.IsNullOrWhiteSpace(rq.StatusValue_Monday) ? "1" : rq.StatusValue_Monday.Trim(),
            [DayOfWeek.Tuesday] = string.IsNullOrWhiteSpace(rq.StatusValue_Tuesday) ? "1" : rq.StatusValue_Tuesday.Trim(),
            [DayOfWeek.Wednesday] = string.IsNullOrWhiteSpace(rq.StatusValue_Wednesday) ? "1" : rq.StatusValue_Wednesday.Trim(),
            [DayOfWeek.Thursday] = string.IsNullOrWhiteSpace(rq.StatusValue_Thursday) ? "1" : rq.StatusValue_Thursday.Trim(),
            [DayOfWeek.Friday] = string.IsNullOrWhiteSpace(rq.StatusValue_Friday) ? "1" : rq.StatusValue_Friday.Trim(),
            [DayOfWeek.Saturday] = string.IsNullOrWhiteSpace(rq.StatusValue_Saturday) ? "1" : rq.StatusValue_Saturday.Trim(),
            [DayOfWeek.Sunday] = string.IsNullOrWhiteSpace(rq.StatusValue_Sunday) ? "0" : rq.StatusValue_Sunday.Trim()
        };

        var now = DateTime.Now;
        var first = new DateTime(nYear, 1, 1);
        var next = new DateTime(nYear + 1, 1, 1);
        var created = new List<MstCalendar>();
        for (var d = first; d < next; d = d.AddDays(1))
        {
            created.Add(new MstCalendar
            {
                CalendarType = calType,
                Date = d.ToString("yyyy-MM-dd"),
                StatusValue = map[d.DayOfWeek],
                LogLUDateTime = now,
                LogLUBy = actor
            });
        }

        db.MstCalendars.AddRange(created);
        await db.SaveChangesAsync();

        return new(true, 200, "0", $"Đã khởi tạo {created.Count} ngày cho lịch {calType} năm {nYear}.", new
        {
            calendarType = calType,
            year = nYear,
            daysCreated = created.Count
        });
    }

    public async Task<SerApiResult<object>> UpdateStatusValueAsync(string? calendarType, string? date, string? statusValue, string actor)
    {
        if (string.IsNullOrWhiteSpace(calendarType))
            return new(false, 400, "ErrCarSv.MstCalendar_UpdateStatusValue_CalendarTypeIsEmpty", "Loại lịch (CalendarType) không được trống.", null);

        if (string.IsNullOrWhiteSpace(date))
            return new(false, 400, "ErrCarSv.MstCalendar_UpdateStatusValue_DateIsEmpty", "Ngày (Date) không được trống.", null);

        if (!DateTime.TryParseExact(date.Trim(), ["yyyy-MM-dd", "dd/MM/yyyy", "yyyy/MM/dd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate)
            && !DateTime.TryParse(date.Trim(), out parsedDate))
            return new(false, 400, "ErrCarSv.Mst_Calendar_UpdateStatusValue_InvalidDate", $"Ngày '{date}' không hợp lệ.", null);

        if (string.IsNullOrWhiteSpace(statusValue))
            return new(false, 400, "ErrCarSv.MstCalendar_UpdateStatusValue_StatusValueIsEmpty", "Trạng thái (StatusValue) không được trống.", null);

        var calType = calendarType.Trim().ToUpperInvariant();
        var stdDate = parsedDate.ToString("yyyy-MM-dd");
        var sv = statusValue.Trim();

        var item = await db.MstCalendars.FirstOrDefaultAsync(x => x.CalendarType == calType && x.Date == stdDate);
        if (item == null)
            return new(false, 404, "ErrCarSv.Mst_Calendar_CheckDB_CalendarNotFound", $"Không tìm thấy lịch {calType} ngày {stdDate}.", null);

        item.StatusValue = sv;
        item.LogLUDateTime = DateTime.Now;
        item.LogLUBy = actor;
        await db.SaveChangesAsync();

        return new(true, 200, "0", "OK", new
        {
            item.Id,
            item.CalendarType,
            item.Date,
            item.StatusValue,
            item.LogLUDateTime,
            item.LogLUBy
        });
    }
}
