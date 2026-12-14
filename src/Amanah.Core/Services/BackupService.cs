using Amanah.Core.Data;
using Microsoft.Data.Sqlite;

namespace Amanah.Core.Services;

/// <summary>
/// نسخ احتياطي واستعادة لملف قاعدة البيانات (NFR-04).
/// قبل أي استعادة تُنسخ القاعدة الحالية تلقائياً إلى مجلد Backups (التصميم 2.7).
/// </summary>
public sealed class BackupService(Database database, string backupsFolder)
{
    private const int KeepAutomaticBackups = 30;

    public string BackupsFolder => backupsFolder;

    /// <summary>ينسخ القاعدة إلى ملف. يستخدم VACUUM INTO فتكون النسخة متّسقة وكاملة.</summary>
    public void Backup(string destinationFile)
    {
        destinationFile = Path.GetFullPath(destinationFile);
        if (string.Equals(destinationFile, database.FilePath, StringComparison.OrdinalIgnoreCase))
            throw new AmanahException("اختر ملفاً غير ملف قاعدة البيانات نفسه.");

        Directory.CreateDirectory(Path.GetDirectoryName(destinationFile)!);
        var temp = destinationFile + ".tmp";
        if (File.Exists(temp)) File.Delete(temp);

        using (var connection = Open(database.FilePath, SqliteOpenMode.ReadWriteCreate))
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "VACUUM INTO $path";
            cmd.Parameters.AddWithValue("$path", temp);
            cmd.ExecuteNonQuery();
        }

        File.Move(temp, destinationFile, overwrite: true);
    }

    /// <summary>نسخة تلقائية مؤرَّخة في مجلد Backups، ويُحتفظ بآخر 30 نسخة.</summary>
    public string BackupAutomatic(string reason)
    {
        Directory.CreateDirectory(backupsFolder);
        var file = Path.Combine(backupsFolder, $"amanah-{reason}-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.db");
        Backup(file);
        PruneAutomatic();
        return file;
    }

    /// <summary>نسخة يومية واحدة عند فتح التطبيق، إن لم تُؤخذ نسخة اليوم.</summary>
    public void DailyBackupIfNeeded()
    {
        if (!File.Exists(database.FilePath)) return;
        Directory.CreateDirectory(backupsFolder);
        var today = $"amanah-daily-{DateTime.Now:yyyy-MM-dd}";
        if (Directory.EnumerateFiles(backupsFolder, today + "*.db").Any()) return;
        BackupAutomatic("daily");
    }

    /// <summary>
    /// يستبدل القاعدة الحالية بنسخة احتياطية بعد التحقق منها.
    /// يعيد مسار النسخة التلقائية التي أُخذت من القاعدة الحالية قبل الاستبدال.
    /// </summary>
    public string Restore(string sourceFile)
    {
        sourceFile = Path.GetFullPath(sourceFile);
        if (!File.Exists(sourceFile)) throw new AmanahException("ملف النسخة الاحتياطية غير موجود.");
        if (string.Equals(sourceFile, database.FilePath, StringComparison.OrdinalIgnoreCase))
            throw new AmanahException("هذا هو ملف قاعدة البيانات الحالي نفسه.");

        Validate(sourceFile);

        // نسخة أمان من الوضع الحالي قبل أي استعادة.
        var safety = BackupAutomatic("before-restore");

        SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "-wal", "-shm", "-journal" })
        {
            var extra = database.FilePath + suffix;
            if (File.Exists(extra)) File.Delete(extra);
        }
        File.Copy(sourceFile, database.FilePath, overwrite: true);

        // نتأكد أن الجداول الناقصة (إن وُجدت) تُنشأ.
        database.EnsureCreated();
        return safety;
    }

    /// <summary>يتأكد أن الملف قاعدة بيانات «أمانة» سليمة.</summary>
    public static void Validate(string file)
    {
        try
        {
            using var connection = Open(file, SqliteOpenMode.ReadOnly);

            using (var check = connection.CreateCommand())
            {
                check.CommandText = "PRAGMA quick_check";
                if (!string.Equals(check.ExecuteScalar() as string, "ok", StringComparison.OrdinalIgnoreCase))
                    throw new AmanahException("ملف النسخة الاحتياطية تالف.");
            }

            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name IN ('Customers', 'Transactions', 'Settings')";
            if (Convert.ToInt32(cmd.ExecuteScalar()) != 3)
                throw new AmanahException("هذا الملف ليس نسخة احتياطية من «أمانة».");
        }
        catch (SqliteException)
        {
            throw new AmanahException("هذا الملف ليس قاعدة بيانات صالحة.");
        }
    }

    private void PruneAutomatic()
    {
        var old = new DirectoryInfo(backupsFolder)
            .GetFiles("amanah-*.db")
            .OrderByDescending(f => f.CreationTimeUtc)
            .Skip(KeepAutomaticBackups);
        foreach (var f in old)
        {
            try { f.Delete(); } catch (IOException) { }
        }
    }

    private static SqliteConnection Open(string file, SqliteOpenMode mode)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = file,
            Mode = mode,
            Pooling = false,
        }.ToString());
        connection.Open();
        return connection;
    }
}
