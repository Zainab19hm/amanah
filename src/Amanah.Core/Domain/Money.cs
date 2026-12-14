using System.Globalization;
using System.Text;

namespace Amanah.Core.Domain;

/// <summary>
/// تحويل المبالغ بين النص والعدد الصحيح المخزَّن (أصغر وحدة = جزء من مئة).
/// </summary>
public static class Money
{
    public const int Scale = 100;

    /// <summary>أكبر مبلغ مقبول لحركة واحدة (تريليون) لتجنّب الأخطاء الكتابية.</summary>
    public const long MaxAmount = 1_000_000_000_000L * Scale;

    /// <summary>
    /// يقرأ مبلغاً كتبه المستخدم. يقبل الأرقام العربية (٠-٩) والفاصلة العشرية العربية.
    /// يعيد رسالة خطأ بالعربية إذا لم يكن المبلغ صالحاً (قاعدة: المبلغ أكبر من صفر).
    /// </summary>
    public static bool TryParse(string? text, out long amount, out string error)
    {
        amount = 0;
        error = "";

        var normalized = Normalize(text);
        if (normalized.Length == 0)
        {
            error = "أدخل المبلغ.";
            return false;
        }

        if (!decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out var value))
        {
            error = "المبلغ غير صحيح. اكتب رقماً فقط، مثل 1500 أو 12.50";
            return false;
        }

        if (value <= 0)
        {
            error = "المبلغ يجب أن يكون أكبر من صفر.";
            return false;
        }

        if (decimal.Round(value, 2) != value)
        {
            error = "المبلغ يقبل خانتين عشريتين على الأكثر.";
            return false;
        }

        if (value * Scale > MaxAmount)
        {
            error = "المبلغ كبير جداً.";
            return false;
        }

        amount = (long)(value * Scale);
        return true;
    }

    /// <summary>يعرض المبلغ المخزَّن: 150050 ← "1,500.5".</summary>
    /// <remarks>
    /// السالب يُحاط بعلامتي اتجاه (LRE … PDF) حتى تبقى إشارة الناقص على يسار الرقم
    /// داخل واجهة من اليمين لليسار، وإلا ظهر "50-" بدل "-50".
    /// </remarks>
    public static string Format(long amount)
    {
        var text = ((decimal)amount / Scale).ToString("#,##0.##", CultureInfo.InvariantCulture);
        return amount < 0 ? "\u202A" + text + "\u202C" : text;
    }

    /// <summary>يعرض المبلغ للتعديل بدون فواصل الآلاف: 150050 ← "1500.5".</summary>
    public static string FormatPlain(long amount) =>
        ((decimal)amount / Scale).ToString("0.##", CultureInfo.InvariantCulture);

    private static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";

        var sb = new StringBuilder(text.Length);
        foreach (var c in text.Trim())
        {
            if (c >= '٠' && c <= '٩') sb.Append((char)('0' + (c - '٠')));      // ٠-٩
            else if (c >= '۰' && c <= '۹') sb.Append((char)('0' + (c - '۰'))); // ۰-۹
            else if (c == '٫') sb.Append('.');                                          // ٫
            else if (c == ',' || c == '٬' || c == ' ' || c == ' ') continue;       // فواصل الآلاف
            else sb.Append(c);
        }
        return sb.ToString();
    }
}
