using Amanah.Core.Models;

namespace Amanah.Core.Domain;

/// <summary>دين واحد بعد توزيع الدفعات عليه.</summary>
public sealed record DebtStatus(Transaction Debt, long Paid)
{
    public long Remaining => Debt.Amount - Paid;
}

/// <summary>
/// حساب زبون واحد محسوب من حركاته، وفق قواعد العمل (1.4):
/// <list type="bullet">
/// <item>الرصيد = مجموع الديون − مجموع الدفعات.</item>
/// <item>الدفعات تسدّد أقدم الديون أولاً.</item>
/// <item>مؤشر الالتزام حسب أقدم دين متأخر: ممتاز (لا تأخير)، وسط (1–30 يوماً)، متعثر (أكثر من 30 يوماً).</item>
/// </list>
/// هذا الصنف لا يعرف شيئاً عن قاعدة البيانات، لذلك يسهل اختباره.
/// </summary>
public sealed class Ledger
{
    public const int AverageMaxDays = 30;

    public long TotalDebts { get; }
    public long TotalPayments { get; }
    public long Balance => TotalDebts - TotalPayments;

    /// <summary>الديون مرتبة من الأقدم، مع ما سُدِّد من كل منها.</summary>
    public IReadOnlyList<DebtStatus> Debts { get; }

    /// <summary>الديون التي تجاوزت تاريخ استحقاقها ولم تُسدَّد بالكامل.</summary>
    public IReadOnlyList<DebtStatus> OverdueDebts { get; }

    /// <summary>عدد أيام تأخر أقدم دين متأخر، أو 0 إن لم يوجد تأخير.</summary>
    public int OldestOverdueDays { get; }

    public long OverdueAmount => OverdueDebts.Sum(d => d.Remaining);
    public bool IsOverdue => OverdueDebts.Count > 0;
    public Rating Rating => RatingFor(OldestOverdueDays);

    public Ledger(IEnumerable<Transaction> transactions, DateTime today)
    {
        var list = transactions.ToList();
        today = today.Date;

        TotalDebts = list.Where(t => t.Type == TransactionType.Debt).Sum(t => t.Amount);
        TotalPayments = list.Where(t => t.Type == TransactionType.Payment).Sum(t => t.Amount);

        // الدفعات تسدّد أقدم الديون أولاً.
        var unallocated = TotalPayments;
        var debts = new List<DebtStatus>();
        foreach (var debt in list.Where(t => t.Type == TransactionType.Debt)
                                 .OrderBy(t => t.Date).ThenBy(t => t.Id))
        {
            var paid = Math.Min(debt.Amount, unallocated);
            unallocated -= paid;
            debts.Add(new DebtStatus(debt, paid));
        }
        Debts = debts;

        OverdueDebts = debts
            .Where(d => d.Remaining > 0 && d.Debt.DueDate is { } due && due.Date < today)
            .ToList();

        OldestOverdueDays = OverdueDebts.Count == 0
            ? 0
            : OverdueDebts.Max(d => (today - d.Debt.DueDate!.Value.Date).Days);
    }

    public static Rating RatingFor(int oldestOverdueDays) => oldestOverdueDays switch
    {
        <= 0 => Rating.Excellent,
        <= AverageMaxDays => Rating.Average,
        _ => Rating.Poor,
    };
}
