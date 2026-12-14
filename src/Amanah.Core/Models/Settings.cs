namespace Amanah.Core.Models;

/// <summary>إعدادات المحل (جدول Settings، سطر واحد Id = 1).</summary>
public class Settings
{
    public const string DefaultReminderText =
        "مرحباً {name}، نذكّرك بأن رصيدك المستحق لدى {shop} هو {balance} {currency}. شكراً لك.";

    public int Id { get; set; } = 1;
    public string ShopName { get; set; } = "محلي";
    public string Currency { get; set; } = "ل.س";

    /// <summary>نص التذكير. المتغيرات: {name} {balance} {currency} {shop}.</summary>
    public string ReminderText { get; set; } = DefaultReminderText;
}
