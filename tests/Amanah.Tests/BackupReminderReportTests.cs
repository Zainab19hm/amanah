using Amanah.Core.Models;
using Amanah.Core.Services;

namespace Amanah.Tests;

public class BackupReminderReportTests : IDisposable
{
    private readonly TestDb _db = new();
    private static DateTime Today => TestDb.Today;

    public void Dispose() => _db.Dispose();

    [Fact]
    public void Backup_then_restore_brings_back_old_data_and_keeps_safety_copy()
    {
        var backups = new BackupService(_db.Database, Path.Combine(_db.Folder, "Backups"));
        var a = _db.Customers.Add("قبل النسخ", null, null);
        _db.Transactions.AddDebt(a.Id, 5000, Today, null, null);

        var backupFile = Path.Combine(_db.Folder, "my-backup.db");
        backups.Backup(backupFile);

        _db.Customers.Add("بعد النسخ", null, null);
        Assert.Equal(2, _db.Customers.Search().Count);

        var safety = backups.Restore(backupFile);

        var names = _db.Customers.Search().Select(c => c.Name).ToList();
        Assert.Equal(new[] { "قبل النسخ" }, names);
        Assert.Equal(5000, _db.Customers.GetBalance(a.Id));
        Assert.True(File.Exists(safety));
    }

    [Fact]
    public void Restore_rejects_a_file_that_is_not_a_backup()
    {
        var backups = new BackupService(_db.Database, Path.Combine(_db.Folder, "Backups"));
        var junk = Path.Combine(_db.Folder, "junk.db");
        File.WriteAllText(junk, "not a database at all, just text");
        _db.Customers.Add("باقٍ", null, null);

        Assert.Throws<AmanahException>(() => backups.Restore(junk));
        Assert.Single(_db.Customers.Search());
    }

    [Fact]
    public void Daily_backup_is_taken_once_per_day()
    {
        var folder = Path.Combine(_db.Folder, "Backups");
        var backups = new BackupService(_db.Database, folder);

        backups.DailyBackupIfNeeded();
        backups.DailyBackupIfNeeded();

        Assert.Single(Directory.GetFiles(folder, "amanah-daily-*.db"));
    }

    [Fact]
    public void Reminder_message_fills_placeholders()
    {
        var settings = new Settings { ShopName = "بقالة النور", Currency = "ل.س", ReminderText = "{name}: {balance} {currency} لدى {shop}" };
        var text = new ReminderService().BuildMessage("أحمد", 150050, settings);
        Assert.Equal("أحمد: 1,500.5 ل.س لدى بقالة النور", text);
    }

    [Theory]
    [InlineData("+963 912 345 678", "963912345678")]
    [InlineData("00963912345678", "963912345678")]
    [InlineData("٩٦٣٩١٢٣٤٥٦٧٨", "963912345678")]
    public void WhatsApp_link_uses_international_digits(string phone, string digits)
    {
        var link = new ReminderService().BuildWhatsAppLink(phone, "مرحبا");
        Assert.StartsWith($"https://wa.me/{digits}?text=", link);
        Assert.Contains(Uri.EscapeDataString("مرحبا"), link);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0912345678")]
    [InlineData("123")]
    public void WhatsApp_link_rejects_missing_or_local_numbers(string? phone) =>
        Assert.Throws<AmanahException>(() => new ReminderService().BuildWhatsAppLink(phone, "x"));

    [Fact]
    public void Pdf_statement_is_created()
    {
        var c = _db.Customers.Add("أحمد الحمصي", "+963912345678", null);
        _db.Transactions.AddDebt(c.Id, 10000, Today.AddDays(-40), Today.AddDays(-35), "سكر وأرز");
        _db.Transactions.AddPayment(c.Id, 4000, Today.AddDays(-2), null);

        var reports = new ReportService(_db.Customers, _db.Transactions, _db.Settings, () => Today);
        var file = Path.Combine(_db.Folder, "statement.pdf");
        reports.ExportStatementPdf(c.Id, file);

        var bytes = File.ReadAllBytes(file);
        Assert.True(bytes.Length > 1000);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
    }
}
