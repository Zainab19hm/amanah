namespace Amanah.Tests;

/// <summary>قواعد العمل بدون قاعدة بيانات.</summary>
public class LedgerTests
{
    private static readonly DateTime Today = new(2026, 6, 15);

    private static Transaction Debt(long amount, DateTime date, DateTime? due = null) =>
        new() { IsDebt = true, Amount = amount, Date = date, DueDate = due };

    private static Transaction Payment(long amount, DateTime date) =>
        new() { Amount = amount, Date = date };

    private static Customer Calculate(params Transaction[] list)
    {
        var customer = new Customer();
        LedgerHelper.Calculate(customer, list.ToList(), Today);
        return customer;
    }

    [Fact]
    public void Balance_is_debts_minus_payments()
    {
        var c = Calculate(Debt(10000, Today), Payment(4000, Today));

        Assert.Equal(10000, c.TotalDebts);
        Assert.Equal(4000, c.TotalPayments);
        Assert.Equal(6000, c.Balance);
    }

    [Fact]
    public void Payments_settle_oldest_debts_first()
    {
        var older = Debt(5000, Today.AddDays(-20));
        var newer = Debt(5000, Today.AddDays(-5));

        Calculate(older, newer, Payment(6000, Today));

        Assert.Equal(0, older.Remaining);
        Assert.Equal(4000, newer.Remaining);
    }

    [Fact]
    public void Unpaid_debt_past_due_is_overdue()
    {
        var c = Calculate(Debt(10000, Today.AddDays(-40), Today.AddDays(-10)));

        Assert.True(c.IsOverdue);
        Assert.Equal(10, c.OverdueDays);
        Assert.Equal(10000, c.OverdueAmount);
    }

    [Fact]
    public void Partly_paid_overdue_debt_counts_only_the_remainder()
    {
        var c = Calculate(Debt(10000, Today.AddDays(-40), Today.AddDays(-3)), Payment(2500, Today));

        Assert.Equal(7500, c.OverdueAmount);
    }

    [Fact]
    public void Paid_or_not_yet_due_debts_are_not_overdue()
    {
        var c = Calculate(
            Debt(1000, Today.AddDays(-90), Today.AddDays(-80)),
            Debt(1000, Today.AddDays(-1), Today),
            Payment(1000, Today));

        Assert.False(c.IsOverdue);
    }

    [Theory]
    [InlineData(0, "ممتاز")]
    [InlineData(1, "وسط")]
    [InlineData(30, "وسط")]
    [InlineData(31, "متعثر")]
    public void Rating_follows_oldest_overdue_days(int days, string expected) =>
        Assert.Equal(expected, LedgerHelper.GetRating(days));

    [Fact]
    public void Running_balance_ends_at_the_balance()
    {
        var list = new[] { Debt(10000, Today.AddDays(-10)), Payment(4000, Today.AddDays(-5)), Debt(2000, Today) };

        var c = Calculate(list);

        Assert.Equal(new long[] { 10000, 6000, 8000 }, list.Select(t => t.RunningBalance));
        Assert.Equal(8000, c.Balance);
    }
}
