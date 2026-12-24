using System.Globalization;
using System.Text;

namespace MiniService.Services;

/// <summary>
/// Chặn công thức Excel trong tệp CSV, CsvFileFilter gọi cho mọi tệp trả ra: ô bắt đầu bằng = + - @ (trừ số) được thêm dấu nháy đơn.
/// </summary>
public static class CsvSafeFilter
{
    public static string Clean(string csv)
    {
        var sb = new StringBuilder(csv.Length + 16);
        bool quoted = false, start = true;
        for (var i = 0; i < csv.Length; i++)
        {
            var c = csv[i];
            if (start && c == '\uFEFF') { sb.Append(c); continue; }
            if (start && c == '"') { sb.Append(c); quoted = true; continue; }
            if (start && (c is '=' or '+' or '-' or '@' or '\t') && !IsNumber(csv, i)) sb.Append('\'');
            start = false;
            sb.Append(c);
            if (c == '"') quoted = !quoted;
            else if (!quoted && c is (',' or ';' or '\n' or '\r')) start = true;
        }
        return sb.ToString();
    }

    private static bool IsNumber(string csv, int at)
    {
        if (csv[at] is not ('-' or '+')) return false;
        var end = csv.AsSpan(at).IndexOfAny(",;\"\r\n");
        var cell = end < 0 ? csv.AsSpan(at) : csv.AsSpan(at, end);
        return decimal.TryParse(cell, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
    }
}
