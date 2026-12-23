using System.Text;

namespace Amanah
{
    public class TextHelper
    {
        // Convert Arabic digits (٠-٩ and ۰-۹) to 0-9
        public static string ToLatinDigits(string text)
        {
            StringBuilder result = new StringBuilder();

            foreach (char c in text)
            {
                if (c >= '٠' && c <= '٩') result.Append((char)('0' + (c - '٠')));
                else if (c >= '۰' && c <= '۹') result.Append((char)('0' + (c - '۰')));
                else result.Append(c);
            }

            return result.ToString();
        }

        // Keep only the digits of a phone number
        public static string OnlyDigits(string text)
        {
            return new string(ToLatinDigits(text).Where(char.IsAsciiDigit).ToArray());
        }

        // Make Arabic spelling variants equal for searching (أ = ا , ة = ه , ى = ي)
        public static string Normalize(string text)
        {
            StringBuilder result = new StringBuilder();

            foreach (char c in ToLatinDigits(text.Trim()))
            {
                if (c == 'أ' || c == 'إ' || c == 'آ' || c == 'ٱ') result.Append('ا');
                else if (c == 'ة') result.Append('ه');
                else if (c == 'ى' || c == 'ئ') result.Append('ي');
                else if (c == 'ؤ') result.Append('و');
                else if (c == 'ـ' || (c >= '\u064B' && c <= '\u0652')) continue; // tatweel and tashkeel
                else result.Append(char.ToLowerInvariant(c));
            }

            return result.ToString();
        }

        // Search by name or phone
        public static bool Matches(Customer customer, string search)
        {
            string query = Normalize(search);
            if (query.Length == 0) return true;

            string digits = OnlyDigits(query);

            return Normalize(customer.Name).Contains(query) ||
                   (digits.Length > 0 && OnlyDigits(customer.Phone).Contains(digits));
        }
    }
}
