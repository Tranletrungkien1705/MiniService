using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MiniService.Services;

/// <summary>Mọi tệp CSV trả ra: có BOM để Excel đọc đúng tiếng Việt, và ô bắt đầu bằng = + - @ không chạy thành công thức.</summary>
public sealed class CsvFileFilter : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext ctx)
    {
        if (ctx.Result is FileContentResult f && f.ContentType.StartsWith("text/csv", StringComparison.OrdinalIgnoreCase)) f.FileContents = Clean(f.FileContents);
    }

    public void OnResultExecuted(ResultExecutedContext ctx) { }

    public static byte[] Clean(byte[] csv)
    {
        return Encoding.UTF8.GetBytes('\uFEFF' + CsvSafeFilter.Clean(Encoding.UTF8.GetString(csv).TrimStart('\uFEFF')));
    }
}
