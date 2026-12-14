using System.Text;

namespace Amanah.Core;

/// <summary>تسجيل الأخطاء في ملف محلي (التصميم 2.7): Logs\errors-yyyy-MM.log.</summary>
public static class ErrorLog
{
    private static readonly object Gate = new();

    public static void Write(Exception ex, string? context = null)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.LogsFolder);
            var file = Path.Combine(AppPaths.LogsFolder, $"errors-{DateTime.Now:yyyy-MM}.log");
            var text = new StringBuilder()
                .Append('[').Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append("] ")
                .AppendLine(context ?? "")
                .AppendLine(ex.ToString())
                .AppendLine(new string('-', 60))
                .ToString();
            lock (Gate) File.AppendAllText(file, text, Encoding.UTF8);
        }
        catch
        {
            // لا نريد أن يسبّب تسجيل الخطأ خطأً آخر.
        }
    }
}
