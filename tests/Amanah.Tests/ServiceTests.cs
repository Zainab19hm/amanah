using Amanah.Core.Models;
using Amanah.Core.Services;

namespace Amanah.Tests;

/// <summary>الخدمات مع قاعدة SQLite حقيقية، ومعايير القبول (1.6).</summary>
public class ServiceTests : IDisposable
{
    private readonly TestDb _db = new();
    private static DateTime Today => TestDb.Today;

    public void Dispose() => _db.Dispose();

    [Fact]
    public void Acceptance_debt_100_then_payment_40_gives_balance_60()
    {
        var c = _db.Customers.Add("أحمد", "963912345678", null);
        _db.Transactions.AddDebt(c.Id, 10000, Today, null, null);
        _db.Transactions.AddPayment(c.Id, 4000, Today, null);

        Assert.Equal(6000, _db.Customers.GetBalance(c.Id));
    }

    [Fact]
    public void Acceptance_unpaid_debt_past_due_appears_in_overdue_list()
    {
        var late = _db.Customers.Add("سامر", null, null);
        var onTime = _db.Customers.Add("ليلى", null, null);
        _db.Transactions.AddDebt(late.Id, 5000, Today.AddDays(-20), Today.AddDays(-5), null);
        _db.Transactions.AddDebt(onTime.Id, 5000, Today, Today.AddDays(10), null);

        var overdue = _db.Transactions.GetOverdue();

        var only = Assert.Single(overdue);
        Assert.Equal(late.Id, only.Id);
        Assert.Equal(Rating.Average, only.Rating);
    }

    [Fact]
    public void Overdue_list_drops_customer_after_full_payment()
    {
        var c = _db.Customers.Add("سامر", null, null);
        _db.Transactions.AddDebt(c.Id, 5000, Today.AddDays(-20), Today.AddDays(-5), null);
        _db.Transactions.AddPayment(c.Id, 5000, Today, null);

        Assert.Empty(_db.Transactions.GetOverdue());
    }

    [Fact]
    public void Cannot_delete_customer_with_non_zero_balance()
    {
        var c = _db.Customers.Add("أحمد", null, null);
        _db.Transactions.AddDebt(c.Id, 100, Today, null, null);

        var ex = Assert.Throws<AmanahException>(() => _db.Customers.Delete(c.Id));
        Assert.Contains("رصيده", ex.Message);
        Assert.NotNull(_db.Customers.Get(c.Id));
    }

    [Fact]
    public void Can_delete_customer_with_zero_balance_and_its_transactions()
    {
        var c = _db.Customers.Add("أحمد", null, null);
        _db.Transactions.AddDebt(c.Id, 100, Today, null, null);
        _db.Transactions.AddPayment(c.Id, 100, Today, null);

        _db.Customers.Delete(c.Id);

        Assert.Null(_db.Customers.Get(c.Id));
        Assert.Empty(_db.Transactions.GetTransactions(c.Id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Amount_must_be_greater_than_zero(long amount)
    {
        var c = _db.Customers.Add("أحمد", null, null);

        Assert.Throws<AmanahException>(() => _db.Transactions.AddDebt(c.Id, amount, Today, null, null));
        Assert.Throws<AmanahException>(() => _db.Transactions.AddPayment(c.Id, amount, Today, null));
        Assert.Empty(_db.Transactions.GetTransactions(c.Id));
    }

    [Fact]
    public void Due_date_before_debt_date_is_rejected()
    {
        var c = _db.Customers.Add("أحمد", null, null);
        Assert.Throws<AmanahException>(() =>
            _db.Transactions.AddDebt(c.Id, 100, Today, Today.AddDays(-1), null));
    }

    [Fact]
    public void Customer_name_is_required()
    {
        Assert.Throws<AmanahException>(() => _db.Customers.Add("   ", null, null));
    }

    [Theory]
    [InlineData("اسامة")]     // بدون همزة
    [InlineData("أسامه")]     // هاء بدل تاء مربوطة
    [InlineData("0912")]      // جزء من الهاتف
    [InlineData("٠٩١٢")]      // أرقام عربية
    public void Search_by_name_or_phone_ignores_arabic_spelling_variants(string query)
    {
        _db.Customers.Add("أسامة الحمصي", "0912 345 678", null);
        _db.Customers.Add("محمد", "0933 000 000", null);

        var result = _db.Customers.Search(query);

        Assert.Equal("أسامة الحمصي", Assert.Single(result).Name);
    }

    [Fact]
    public void Search_returns_balance_and_rating()
    {
        var c = _db.Customers.Add("أحمد", null, null);
        _db.Transactions.AddDebt(c.Id, 10000, Today.AddDays(-60), Today.AddDays(-40), null);

        var s = Assert.Single(_db.Customers.Search(""));
        Assert.Equal(10000, s.Balance);
        Assert.Equal(Rating.Poor, s.Rating);
        Assert.Equal(Rating.Poor, _db.Customers.GetRating(c.Id));
    }

    [Fact]
    public void Dashboard_totals()
    {
        var a = _db.Customers.Add("أ", null, null);
        var b = _db.Customers.Add("ب", null, null);
        _db.Customers.Add("ج", null, null);
        _db.Transactions.AddDebt(a.Id, 10000, Today.AddDays(-10), Today.AddDays(-1), null);
        _db.Transactions.AddDebt(b.Id, 3000, Today, null, null);

        var d = _db.Transactions.GetDashboard();

        Assert.Equal(3, d.CustomerCount);
        Assert.Equal(13000, d.TotalOutstanding);
        Assert.Equal(1, d.OverdueCount);
        Assert.Equal(10000, d.TotalOverdue);
    }

    [Fact]
    public void Settings_are_seeded_and_saved()
    {
        Assert.False(string.IsNullOrWhiteSpace(_db.Settings.Get().ReminderText));

        _db.Settings.Save("بقالة الأمانة", "ل.س", "مرحباً {name}");
        var s = _db.Settings.Get();

        Assert.Equal("بقالة الأمانة", s.ShopName);
        Assert.Equal("مرحباً {name}", s.ReminderText);
    }

    [Fact]
    public void Statement_for_10000_transactions_loads_fast()
    {
        // NFR-01: فتح كشف زبون أقل من ثانيتين مع 10,000 حركة.
        var c = _db.Customers.Add("زبون كبير", null, null);
        using (var ctx = _db.Database.CreateContext())
        {
            for (var i = 0; i < 10_000; i++)
                ctx.Transactions.Add(new Transaction
                {
                    CustomerId = c.Id,
                    Type = i % 3 == 0 ? TransactionType.Payment : TransactionType.Debt,
                    Amount = 1000 + i,
                    Date = Today.AddDays(-i / 10),
                    DueDate = i % 3 == 0 ? null : Today.AddDays(-i / 10 + 15),
                });
            ctx.SaveChanges();
        }

        var watch = System.Diagnostics.Stopwatch.StartNew();
        var list = _db.Transactions.GetTransactions(c.Id);
        var ledger = new Amanah.Core.Domain.Ledger(list, Today);
        var rows = Amanah.Core.Domain.StatementRow.Build(list, ledger);
        watch.Stop();

        Assert.Equal(10_000, rows.Count);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), $"took {watch.Elapsed}");
    }
}
