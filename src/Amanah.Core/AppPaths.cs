namespace Amanah.Core;

/// <summary>
/// مسارات ملفات التطبيق. قاعدة البيانات تُحفظ في مجلد AppData (التصميم 2.7).
/// يمكن توجيهها لمجلد آخر بمتغير البيئة AMANAH_DATA (مفيد للتجربة).
/// </summary>
public static class AppPaths
{
    public static string DataFolder { get; } = ResolveDataFolder();

    public static string DatabaseFile => Path.Combine(DataFolder, "amanah.db");
    public static string BackupsFolder => Path.Combine(DataFolder, "Backups");
    public static string LogsFolder => Path.Combine(DataFolder, "Logs");

    private static string ResolveDataFolder()
    {
        var custom = Environment.GetEnvironmentVariable("AMANAH_DATA");
        var folder = !string.IsNullOrWhiteSpace(custom)
            ? custom
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Amanah");
        Directory.CreateDirectory(folder);
        return folder;
    }
}
