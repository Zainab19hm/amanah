// DatabaseHelper is static, so tests share one temporary folder and run one at a time
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Amanah.Tests;

/// <summary>قاعدة بيانات فارغة في مجلد مؤقت لكل اختبار.</summary>
public abstract class TestDb
{
    protected static readonly DateTime Today = new(2026, 6, 15);

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void UseTemporaryFolder() =>
        Environment.SetEnvironmentVariable("AMANAH_DATA",
            Path.Combine(Path.GetTempPath(), "amanah-tests", Guid.NewGuid().ToString("N")));

    protected TestDb()
    {
        if (Directory.Exists(DatabaseHelper.DataFolder))
            Directory.Delete(DatabaseHelper.DataFolder, recursive: true);
        DatabaseHelper.InitializeDatabase();
    }

    protected static int AddCustomer(string name, string phone = "") =>
        DatabaseHelper.AddCustomer(new Customer { Name = name, Phone = phone });

    protected static void AddDebt(int customerId, long amount, DateTime date, DateTime? due = null) =>
        DatabaseHelper.AddTransaction(new Transaction
        { CustomerId = customerId, IsDebt = true, Amount = amount, Date = date, DueDate = due });

    protected static void AddPayment(int customerId, long amount, DateTime date) =>
        DatabaseHelper.AddTransaction(new Transaction
        { CustomerId = customerId, Amount = amount, Date = date });
}
