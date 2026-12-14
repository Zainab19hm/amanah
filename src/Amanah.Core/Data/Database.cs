using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Amanah.Core.Data;

/// <summary>
/// يعرف مكان ملف قاعدة البيانات وينشئ منه سياقات EF Core قصيرة العمر.
/// كل عملية في الخدمات تفتح سياقاً وتغلقه، فلا تبقى الملفات مقفلة (مهم للنسخ الاحتياطي).
/// </summary>
public sealed class Database
{
    public string FilePath { get; }

    private readonly DbContextOptions<AmanahDbContext> _options;

    public Database(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = FilePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
        }.ToString();

        _options = new DbContextOptionsBuilder<AmanahDbContext>()
            .UseSqlite(connectionString)
            .Options;
    }

    public AmanahDbContext CreateContext() => new(_options);

    /// <summary>ينشئ الجداول إن لم تكن موجودة.</summary>
    public void EnsureCreated()
    {
        using var db = CreateContext();
        db.Database.EnsureCreated();
    }
}
