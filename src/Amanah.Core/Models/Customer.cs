namespace Amanah.Core.Models;

/// <summary>زبون المحل (جدول Customers).</summary>
public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Phone { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<Transaction> Transactions { get; set; } = new();
}
