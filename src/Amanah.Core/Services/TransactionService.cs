using Amanah.Core.Data;
using Amanah.Core.Domain;
using Amanah.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Amanah.Core.Services;

/// <summary>ملخّص لوحة التحكم.</summary>
public sealed record DashboardSummary(
    int CustomerCount,
    long TotalOutstanding,
    int OverdueCount,
    long TotalOverdue,
    IReadOnlyList<CustomerSummary> Overdue);

/// <summary>تسجيل الديون والدفعات: AddDebt, AddPayment, GetOverdue (التصميم 2.4).</summary>
public sealed class TransactionService(Database database, Func<DateTime>? clock = null)
{
    private readonly Func<DateTime> _today = clock ?? (() => DateTime.Today);

    /// <summary>تسجيل دين بمبلغ وتاريخ استحقاق اختياري (FR-03).</summary>
    public Transaction AddDebt(int customerId, long amount, DateTime date, DateTime? dueDate, string? note)
    {
        if (dueDate is { } due && due.Date < date.Date)
            throw new AmanahException("تاريخ الاستحقاق لا يمكن أن يسبق تاريخ الدين.");

        return Add(customerId, TransactionType.Debt, amount, date, dueDate?.Date, note);
    }

    /// <summary>تسجيل دفعة كاملة أو جزئية (FR-04). الدفعات تسدّد أقدم الديون أولاً.</summary>
    public Transaction AddPayment(int customerId, long amount, DateTime date, string? note) =>
        Add(customerId, TransactionType.Payment, amount, date, null, note);

    /// <summary>حذف حركة سُجّلت بالخطأ.</summary>
    public void Delete(int transactionId)
    {
        using var db = database.CreateContext();
        var t = db.Transactions.Find(transactionId) ?? throw new AmanahException("الحركة غير موجودة.");
        db.Transactions.Remove(t);
        db.SaveChanges();
    }

    /// <summary>حركات زبون مرتبة من الأقدم إلى الأحدث.</summary>
    public List<Transaction> GetTransactions(int customerId)
    {
        using var db = database.CreateContext();
        return db.Transactions.AsNoTracking()
            .Where(t => t.CustomerId == customerId)
            .OrderBy(t => t.Date).ThenBy(t => t.Id)
            .ToList();
    }

    /// <summary>
    /// الزبائن المتأخرون: لهم دين تجاوز استحقاقه ولم يُسدَّد (FR-06)،
    /// مرتبون من الأكثر تأخراً.
    /// </summary>
    public List<CustomerSummary> GetOverdue() =>
        GetDashboard().Overdue.ToList();

    public DashboardSummary GetDashboard()
    {
        using var db = database.CreateContext();
        var customers = db.Customers.AsNoTracking().ToList();
        var ledgers = new CustomerService(database, _today).LoadLedgers(db);

        var summaries = customers
            .Select(c => ledgers.TryGetValue(c.Id, out var l) ? CustomerSummary.From(c, l) : null)
            .Where(s => s != null)
            .Select(s => s!)
            .ToList();

        var overdue = summaries
            .Where(s => s.IsOverdue)
            .OrderByDescending(s => s.OldestOverdueDays)
            .ThenByDescending(s => s.OverdueAmount)
            .ToList();

        return new DashboardSummary(
            CustomerCount: customers.Count,
            TotalOutstanding: summaries.Where(s => s.Balance > 0).Sum(s => s.Balance),
            OverdueCount: overdue.Count,
            TotalOverdue: overdue.Sum(s => s.OverdueAmount),
            Overdue: overdue);
    }

    private Transaction Add(int customerId, TransactionType type, long amount, DateTime date,
        DateTime? dueDate, string? note)
    {
        // قاعدة العمل: المبلغ أكبر من صفر. نتحقق هنا أيضاً حتى لو تحقق الـ ViewModel.
        if (amount <= 0) throw new AmanahException("المبلغ يجب أن يكون أكبر من صفر.");
        if (amount > Money.MaxAmount) throw new AmanahException("المبلغ كبير جداً.");

        using var db = database.CreateContext();
        if (!db.Customers.Any(c => c.Id == customerId))
            throw new AmanahException("الزبون غير موجود.");

        var t = new Transaction
        {
            CustomerId = customerId,
            Type = type,
            Amount = amount,
            Date = date.Date,
            DueDate = dueDate,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
        };
        db.Transactions.Add(t);
        db.SaveChanges();
        return t;
    }
}
