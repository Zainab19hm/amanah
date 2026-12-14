using Amanah.Core.Domain;
using Amanah.Core.Models;

namespace Amanah.Core.Services;

/// <summary>تجهيز رسالة تذكير على واتساب (FR-09). لا يحتاج إنترنت إلا لفتح الرابط.</summary>
public sealed class ReminderService
{
    /// <summary>يملأ نص التذكير: {name} {balance} {currency} {shop}.</summary>
    public string BuildMessage(string customerName, long balance, Settings settings) =>
        settings.ReminderText
            .Replace("{name}", customerName)
            .Replace("{balance}", Money.Format(balance))
            .Replace("{currency}", settings.Currency)
            .Replace("{shop}", settings.ShopName);

    /// <summary>
    /// رابط https://wa.me/رقم?text=... يفتح واتساب برسالة جاهزة.
    /// الرقم يجب أن يكون دولياً (مثل 963912345678 أو ‎+963 912 345 678).
    /// </summary>
    public string BuildWhatsAppLink(string? phone, string message)
    {
        var digits = NormalizePhone(phone);
        return $"https://wa.me/{digits}?text={Uri.EscapeDataString(message)}";
    }

    /// <summary>يحوّل الرقم إلى أرقام فقط بصيغة دولية، أو يرمي خطأً واضحاً.</summary>
    public static string NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            throw new AmanahException("لا يوجد رقم هاتف لهذا الزبون.");

        var digits = new string(phone
            .Select(c => c is >= '٠' and <= '٩' ? (char)('0' + (c - '٠')) : c)
            .Where(char.IsAsciiDigit)
            .ToArray());

        if (digits.StartsWith("00")) digits = digits[2..];

        if (digits.StartsWith('0') || digits.Length < 8 || digits.Length > 15)
            throw new AmanahException(
                "رقم الهاتف يجب أن يكون بالصيغة الدولية مع رمز البلد، مثل ‎+963912345678 وليس 0912345678.");

        return digits;
    }
}
