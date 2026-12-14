using Amanah.Core.Data;
using Amanah.Core.Domain;
using Amanah.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Amanah.Core.Services;

/// <summary>إدارة الزبائن: Add, Update, Delete, Search, GetBalance, GetRating (التصميم 2.4).</summary>
public sealed class CustomerService(Database database, Func<DateTime>? clock = null)
{
    private readonly Func<DateTime> _today = clock ?? (() => DateTime.Today);

    public Customer Add(string name, string? phone, string? notes)
    {
        var customer = new Customer
        {
            Name = CleanName(name),
            Phone = Clean(phone),
            Notes = Clean(notes),
            CreatedAt = DateTime.Now,
        };

        using var db = database.CreateContext();
        db.Customers.Add(customer);
        db.SaveChanges();
        return customer;
    }

    public void Update(int id, string name, string? phone, string? notes)
    {
        using var db = database.CreateContext();
        var customer = db.Customers.Find(id) ?? throw new AmanahException("الزبون غير موجود.");
        customer.Name = CleanName(name);
        customer.Phone = Clean(phone);
        customer.Notes = Clean(notes);
        db.SaveChanges();
    }

    /// <summary>يحذف زبوناً وحركاته. ممنوع إذا كان رصيده غير صفري (FR-02).</summary>
    public void Delete(int id)
    {
        using var db = database.CreateContext();
        var customer = db.Customers.Find(id) ?? throw new AmanahException("الزبون غير موجود.");

        var balance = GetBalance(db, id);
        if (balance != 0)
            throw new AmanahException(
                $"لا يمكن حذف «{customer.Name}» لأن رصيده {Money.Format(balance)} وليس صفراً.");

        db.Customers.Remove(customer);
        db.SaveChanges();
    }

    public Customer? Get(int id)
    {
        using var db = database.CreateContext();
        return db.Customers.AsNoTracking().FirstOrDefault(c => c.Id == id);
    }

    /// <summary>البحث بالاسم أو الهاتف (FR-01). نص فارغ يعيد كل الزبائن.</summary>
    public List<CustomerSummary> Search(string? query = null)
    {
        using var db = database.CreateContext();
        var customers = db.Customers.AsNoTracking().ToList();

        var q = ArabicText.NormalizeForSearch(query);
        if (q.Length > 0)
        {
            var digits = new string(q.Where(char.IsDigit).ToArray());
            customers = customers.Where(c =>
                    ArabicText.NormalizeForSearch(c.Name).Contains(q) ||
                    (digits.Length > 0 && c.Phone != null &&
                     new string(c.Phone.Where(char.IsDigit).ToArray()).Contains(digits)))
                .ToList();
        }

        var ledgers = LoadLedgers(db, customers.Select(c => c.Id).ToHashSet());
        return customers
            .Select(c => CustomerSummary.From(c, ledgers.GetValueOrDefault(c.Id) ?? EmptyLedger()))
            .OrderBy(c => c.Name)
            .ToList();
    }

    /// <summary>الرصيد = مجموع الديون − مجموع الدفعات (FR-05).</summary>
    public long GetBalance(int customerId)
    {
        using var db = database.CreateContext();
        return GetBalance(db, customerId);
    }

    /// <summary>مؤشر الالتزام (FR-07).</summary>
    public Rating GetRating(int customerId) => GetLedger(customerId).Rating;

    public Ledger GetLedger(int customerId)
    {
        using var db = database.CreateContext();
        var transactions = db.Transactions.AsNoTracking()
            .Where(t => t.CustomerId == customerId)
            .ToList();
        return new Ledger(transactions, _today());
    }

    internal Dictionary<int, Ledger> LoadLedgers(AmanahDbContext db, IReadOnlySet<int>? customerIds = null)
    {
        // نحمّل الحقول اللازمة فقط، دفعة واحدة، ثم نحسب لكل زبون في الذاكرة.
        var rows = db.Transactions.AsNoTracking()
            .Select(t => new Transaction
            {
                Id = t.Id,
                CustomerId = t.CustomerId,
                Type = t.Type,
                Amount = t.Amount,
                Date = t.Date,
                DueDate = t.DueDate,
            })
            .ToList();

        var today = _today();
        return rows
            .Where(t => customerIds == null || customerIds.Contains(t.CustomerId))
            .GroupBy(t => t.CustomerId)
            .ToDictionary(g => g.Key, g => new Ledger(g, today));
    }

    private Ledger EmptyLedger() => new([], _today());

    private static long GetBalance(AmanahDbContext db, int customerId)
    {
        var sums = db.Transactions
            .Where(t => t.CustomerId == customerId)
            .GroupBy(t => t.Type)
            .Select(g => new { Type = g.Key, Total = g.Sum(t => t.Amount) })
            .ToList();

        long debts = sums.Where(s => s.Type == TransactionType.Debt).Sum(s => s.Total);
        long payments = sums.Where(s => s.Type == TransactionType.Payment).Sum(s => s.Total);
        return debts - payments;
    }

    private static string CleanName(string? name)
    {
        var clean = Clean(name);
        if (clean == null) throw new AmanahException("اسم الزبون مطلوب.");
        if (clean.Length > 200) throw new AmanahException("اسم الزبون طويل جداً.");
        return clean;
    }

    private static string? Clean(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
