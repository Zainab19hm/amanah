namespace Amanah.Tests;

public class DatabaseTests : TestDb
{
    [Fact]
    public void Debt_100_then_payment_40_gives_balance_60()
    {
        var id = AddCustomer("أحمد");
        AddDebt(id, 10000, Today);
        AddPayment(id, 4000, Today);

        Assert.Equal(6000, DatabaseHelper.LoadCustomers(Today).Single().Balance);
    }

    [Fact]
    public void Update_and_delete_customer_with_its_transactions()
    {
        var id = AddCustomer("أحمد");
        AddDebt(id, 100, Today);

        DatabaseHelper.UpdateCustomer(new Customer { Id = id, Name = "سامر", Phone = " 0912 " });
        Assert.Equal("سامر", DatabaseHelper.GetCustomer(id)!.Name);
        Assert.Equal("0912", DatabaseHelper.GetCustomer(id)!.Phone);

        DatabaseHelper.DeleteCustomer(id);
        Assert.Null(DatabaseHelper.GetCustomer(id));
        Assert.Empty(DatabaseHelper.LoadTransactions(id));
    }

    [Fact]
    public void Transaction_is_saved_and_deleted()
    {
        var id = AddCustomer("أحمد");
        AddDebt(id, 100, Today, Today.AddDays(5));

        var saved = DatabaseHelper.LoadTransactions(id).Single();
        Assert.True(saved.IsDebt);
        Assert.Equal(Today, saved.Date);
        Assert.Equal(Today.AddDays(5), saved.DueDate);

        DatabaseHelper.DeleteTransaction(saved.Id);
        Assert.Empty(DatabaseHelper.LoadTransactions(id));
    }

    [Fact]
    public void Settings_are_seeded_and_saved()
    {
        Assert.Equal(Settings.DefaultReminderText, DatabaseHelper.LoadSettings().ReminderText);

        DatabaseHelper.SaveSettings(new Settings { ShopName = "بقالة", Currency = "ل.س", ReminderText = "{name}" });

        Assert.Equal("بقالة", DatabaseHelper.LoadSettings().ShopName);
    }

    [Fact]
    public void Backup_then_restore_brings_back_old_data_and_keeps_safety_copy()
    {
        AddCustomer("قبل النسخ");
        var backup = Path.Combine(DatabaseHelper.DataFolder, "my-backup.db");
        DatabaseHelper.BackupDatabase(backup);
        AddCustomer("بعد النسخ");

        var safety = DatabaseHelper.RestoreDatabase(backup);

        Assert.Equal("قبل النسخ", DatabaseHelper.LoadCustomers(Today).Single().Name);
        Assert.True(File.Exists(safety));
    }

    [Fact]
    public void Restore_rejects_a_file_that_is_not_a_backup()
    {
        var junk = Path.Combine(DatabaseHelper.DataFolder, "junk.db");
        File.WriteAllText(junk, "not a database at all, just text");
        AddCustomer("باقٍ");

        Assert.Throws<InvalidOperationException>(() => DatabaseHelper.RestoreDatabase(junk));
        Assert.Single(DatabaseHelper.LoadCustomers(Today));
    }

    [Fact]
    public void Daily_backup_is_taken_once_per_day()
    {
        DatabaseHelper.DailyBackup();
        DatabaseHelper.DailyBackup();

        Assert.Single(Directory.GetFiles(DatabaseHelper.BackupsFolder, "amanah-daily-*.db"));
    }

    [Fact]
    public void Pdf_statement_is_created()
    {
        var id = AddCustomer("أحمد الحمصي", "+963912345678");
        AddDebt(id, 10000, Today.AddDays(-40), Today.AddDays(-35));
        AddPayment(id, 4000, Today.AddDays(-2));

        var file = Path.Combine(DatabaseHelper.DataFolder, "statement.pdf");
        PdfHelper.ExportStatement(id, file);

        var bytes = File.ReadAllBytes(file);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
    }
}
