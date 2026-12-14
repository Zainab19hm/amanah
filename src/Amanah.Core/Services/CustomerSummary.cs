using Amanah.Core.Domain;
using Amanah.Core.Models;

namespace Amanah.Core.Services;

/// <summary>زبون مع رصيده ومؤشره، للعرض في القوائم.</summary>
public sealed class CustomerSummary
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public string? Phone { get; init; }
    public string? Notes { get; init; }
    public DateTime CreatedAt { get; init; }

    public long Balance { get; init; }
    public long OverdueAmount { get; init; }
    public int OldestOverdueDays { get; init; }
    public Rating Rating { get; init; }

    public bool IsOverdue => OverdueAmount > 0;
    public string PhoneText => Domain.Phone.Display(Phone);
    public string BalanceText => Money.Format(Balance);
    public string OverdueAmountText => Money.Format(OverdueAmount);
    public string RatingText => Rating.ToArabic();

    internal static CustomerSummary From(Customer c, Ledger ledger) => new()
    {
        Id = c.Id,
        Name = c.Name,
        Phone = c.Phone,
        Notes = c.Notes,
        CreatedAt = c.CreatedAt,
        Balance = ledger.Balance,
        OverdueAmount = ledger.OverdueAmount,
        OldestOverdueDays = ledger.OldestOverdueDays,
        Rating = ledger.Rating,
    };
}
