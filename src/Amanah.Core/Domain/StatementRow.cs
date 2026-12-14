using Amanah.Core.Models;

namespace Amanah.Core.Domain;

/// <summary>
/// سطر في كشف الحساب مع الرصيد المتراكم. الشاشة وملف PDF يبنيان الكشف من هنا،
/// فيتطابقان دائماً (معيار القبول 1.6).
/// </summary>
public sealed record StatementRow(
    int TransactionId,
    DateTime Date,
    TransactionType Type,
    long Amount,
    DateTime? DueDate,
    string? Note,
    long RunningBalance,
    bool IsOverdue,
    long Remaining)
{
    public bool IsDebt => Type == TransactionType.Debt;
    public string TypeText => IsDebt ? "دين" : "دفعة";
    public string DateText => Date.ToString("dd/MM/yyyy");
    public string DueDateText => DueDate?.ToString("dd/MM/yyyy") ?? "";
    public string DebtText => IsDebt ? Money.Format(Amount) : "";
    public string PaymentText => IsDebt ? "" : Money.Format(Amount);
    public string AmountText => Money.Format(Amount);

    /// <summary>الملاحظة إن وُجدت، وإلا نوع الحركة.</summary>
    public string Description => string.IsNullOrWhiteSpace(Note) ? TypeText : Note;
    public string RunningBalanceText => Money.Format(RunningBalance);

    /// <summary>حالة الدين: مسدَّد، متبقٍّ منه، أو متأخر.</summary>
    public string StatusText => !IsDebt ? ""
        : Remaining == 0 ? "مسدَّد"
        : IsOverdue ? $"متأخر، باقٍ {Money.Format(Remaining)}"
        : Remaining < Amount ? $"باقٍ {Money.Format(Remaining)}"
        : "غير مسدَّد";

    public static List<StatementRow> Build(IEnumerable<Transaction> transactions, Ledger ledger)
    {
        var debtStatus = ledger.Debts.ToDictionary(d => d.Debt.Id);
        var overdueIds = ledger.OverdueDebts.Select(d => d.Debt.Id).ToHashSet();

        long running = 0;
        var rows = new List<StatementRow>();
        foreach (var t in transactions.OrderBy(t => t.Date).ThenBy(t => t.Id))
        {
            running += t.Type == TransactionType.Debt ? t.Amount : -t.Amount;
            var remaining = debtStatus.TryGetValue(t.Id, out var s) ? s.Remaining : 0;
            rows.Add(new StatementRow(t.Id, t.Date, t.Type, t.Amount, t.DueDate, t.Note,
                running, overdueIds.Contains(t.Id), remaining));
        }
        return rows;
    }
}
