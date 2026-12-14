using Amanah.Core.Data;
using Amanah.Core.Services;
using Microsoft.Data.Sqlite;

namespace Amanah.Tests;

/// <summary>قاعدة بيانات SQLite مؤقتة لكل اختبار، تُحذف بعده.</summary>
public sealed class TestDb : IDisposable
{
    public static readonly DateTime Today = new(2026, 6, 15);

    public string Folder { get; } = Path.Combine(Path.GetTempPath(), "amanah-tests", Guid.NewGuid().ToString("N"));
    public Database Database { get; }
    public CustomerService Customers { get; }
    public TransactionService Transactions { get; }
    public SettingsService Settings { get; }

    public TestDb()
    {
        Directory.CreateDirectory(Folder);
        Database = new Database(Path.Combine(Folder, "amanah.db"));
        Database.EnsureCreated();
        Customers = new CustomerService(Database, () => Today);
        Transactions = new TransactionService(Database, () => Today);
        Settings = new SettingsService(Database);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(Folder, recursive: true); } catch (IOException) { }
    }
}
