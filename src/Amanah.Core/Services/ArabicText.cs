using System.Text;

namespace Amanah.Core.Services;

/// <summary>
/// توحيد النص العربي للبحث: أ إ آ ← ا، ة ← ه، ى ← ي، وإزالة التشكيل والتطويل.
/// فيجد البحث عن «اسامة» الاسم «أسامة».
/// </summary>
public static class ArabicText
{
    public static string NormalizeForSearch(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";

        var sb = new StringBuilder(text.Length);
        foreach (var c in text.Trim())
        {
            switch (c)
            {
                case 'أ' or 'إ' or 'آ' or 'ٱ': sb.Append('ا'); break;
                case 'ة': sb.Append('ه'); break;
                case 'ى': sb.Append('ي'); break;
                case 'ؤ': sb.Append('و'); break;
                case 'ئ': sb.Append('ي'); break;
                case 'ـ': break;                                  // تطويل
                case >= 'ً' and <= 'ْ': break;          // تشكيل
                case >= '٠' and <= '٩': sb.Append((char)('0' + (c - '٠'))); break;
                default: sb.Append(char.ToLowerInvariant(c)); break;
            }
        }
        return sb.ToString();
    }
}
