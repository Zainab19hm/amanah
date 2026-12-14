namespace Amanah.Core.Models;

/// <summary>نوع الحركة كما في التصميم: 0 = دفعة، 1 = دين.</summary>
public enum TransactionType
{
    Payment = 0,
    Debt = 1,
}

/// <summary>
/// حركة على حساب زبون (جدول Transactions).
/// المبلغ يُخزَّن كعدد صحيح بأصغر وحدة (جزء من مئة) لأن SQLite لا يدعم decimal أصلياً.
/// </summary>
public class Transaction
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public TransactionType Type { get; set; }

    /// <summary>المبلغ بأصغر وحدة: 100 = 1.00.</summary>
    public long Amount { get; set; }

    public DateTime Date { get; set; } = DateTime.Today;

    /// <summary>تاريخ الاستحقاق، للديون فقط، اختياري.</summary>
    public DateTime? DueDate { get; set; }

    public string? Note { get; set; }
}
