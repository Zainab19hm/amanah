using System.Globalization;

namespace Amanah
{
    public class MoneyHelper
    {
        // Money is stored as a whole number: 100 = 1.00
        private const long MaxAmount = 100_000_000_000_000;

        // Read the amount typed by the user (accepts Arabic digits)
        public static bool TryParse(string text, out long amount, out string error)
        {
            amount = 0;
            error = "";

            string clean = TextHelper.ToLatinDigits(text.Trim())
                .Replace("٫", ".")
                .Replace("٬", "")
                .Replace(",", "")
                .Replace(" ", "");

            if (clean.Length == 0)
            {
                error = "أدخل المبلغ.";
            }
            else if (!decimal.TryParse(clean, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                         CultureInfo.InvariantCulture, out decimal value))
            {
                error = "المبلغ غير صحيح. اكتب رقماً فقط، مثل 1500 أو 12.50";
            }
            else if (value <= 0)
            {
                error = "المبلغ يجب أن يكون أكبر من صفر.";
            }
            else if (decimal.Round(value, 2) != value)
            {
                error = "المبلغ يقبل خانتين عشريتين على الأكثر.";
            }
            else if (value > MaxAmount / 100)
            {
                error = "المبلغ كبير جداً.";
            }
            else
            {
                amount = (long)(value * 100);
            }

            return error == "";
        }

        // 150050 => "1,500.5"
        public static string Format(long amount)
        {
            string text = (amount / 100m).ToString("#,##0.##", CultureInfo.InvariantCulture);

            // Keep the minus sign on the left inside right-to-left text
            return amount < 0 ? "\u200E" + text : text;
        }
    }
}
