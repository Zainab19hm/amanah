using Amanah.Core.Domain;
using Amanah.Core.Models;

namespace Amanah.Tests;

/// <summary>قواعد العمل 1.4 بدون قاعدة بيانات.</summary>
public class LedgerTests
{
    private static readonly DateTime Today = new(2026, 6, 15);
    private int _id;

    private Transaction Debt(long amount, DateTime date, DateTime? due = null) =>
        new() { Id = ++_id, Type = TransactionType.Debt, Amount = amount, Date = date, DueDate = due };

    private Transaction Payment(long amount, DateTime date) =>
        new() { Id = ++_id, Type = TransactionType.Payment, Amount = amount, Date = date };

    [Fact]
    public void Balance_is_debts_minus_payments()
    {
        var ledger = new Ledger([Debt(10000, Today), Payment(4000, Today)], Today);

        Assert.Equal(10000, ledger.TotalDebts);
        Assert.Equal(4000, ledger.TotalPayments);
        Assert.Equal(6000, ledger.Balance);
    }

    [Fact]
    public void Payments_settle_oldest_debts_first()
    {
        var older = Debt(5000, Today.AddDays(-20));
        var newer = Debt(5000, Today.AddDays(-5));
        // الدفعة مسجلة قبل الدين الأقدم في القائمة، لكن التوزيع حسب تاريخ الدين.
        var ledger = new Ledger([newer, Payment(6000, Today), older], Today);

        Assert.Equal(older.Id, ledger.Debts[0].Debt.Id);
        Assert.Equal(0, ledger.Debts[0].Remaining);
        Assert.Equal(4000, ledger.Debts[1].Remaining);
    }

    [Fact]
    public void Unpaid_debt_past_due_is_overdue()
    {
        var ledger = new Ledger([Debt(10000, Today.AddDays(-40), due: Today.AddDays(-10))], Today);

        Assert.True(ledger.IsOverdue);
        Assert.Equal(10, ledger.OldestOverdueDays);
        Assert.Equal(10000, ledger.OverdueAmount);
    }

    [Fact]
    public void Paid_debt_past_due_is_not_overdue()
    {
        var ledger = new Ledger(
            [Debt(10000, Today.AddDays(-40), due: Today.AddDays(-10)), Payment(10000, Today.AddDays(-1))],
            Today);

        Assert.False(ledger.IsOverdue);
        Assert.Equal(Rating.Excellent, ledger.Rating);
    }

    [Fact]
    public void Partly_paid_overdue_debt_counts_only_the_remainder()
    {
        var ledger = new Ledger(
            [Debt(10000, Today.AddDays(-40), due: Today.AddDays(-3)), Payment(2500, Today)],
            Today);

        Assert.Equal(7500, ledger.OverdueAmount);
    }

    [Fact]
    public void Debt_due_today_or_without_due_date_is_not_overdue()
    {
        var ledger = new Ledger(
            [Debt(1000, Today.AddDays(-90)), Debt(1000, Today.AddDays(-1), due: Today)],
            Today);

        Assert.False(ledger.IsOverdue);
    }

    [Theory]
    [InlineData(0, Rating.Excellent)]
    [InlineData(1, Rating.Average)]
    [InlineData(30, Rating.Average)]
    [InlineData(31, Rating.Poor)]
    [InlineData(400, Rating.Poor)]
    public void Rating_follows_oldest_overdue_days(int days, Rating expected) =>
        Assert.Equal(expected, Ledger.RatingFor(days));

    [Fact]
    public void Rating_uses_the_oldest_overdue_debt()
    {
        var ledger = new Ledger(
        [
            Debt(1000, Today.AddDays(-60), due: Today.AddDays(-45)),
            Debt(1000, Today.AddDays(-10), due: Today.AddDays(-2)),
        ], Today);

        Assert.Equal(45, ledger.OldestOverdueDays);
        Assert.Equal(Rating.Poor, ledger.Rating);
    }

    [Fact]
    public void Statement_running_balance_matches_ledger()
    {
        var list = new List<Transaction>
        {
            Debt(10000, Today.AddDays(-10)),
            Payment(4000, Today.AddDays(-5)),
            Debt(2000, Today),
        };
        var ledger = new Ledger(list, Today);
        var rows = StatementRow.Build(list, ledger);

        Assert.Equal(new long[] { 10000, 6000, 8000 }, rows.Select(r => r.RunningBalance));
        Assert.Equal(ledger.Balance, rows[^1].RunningBalance);
    }
}
