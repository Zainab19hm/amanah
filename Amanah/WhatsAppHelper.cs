namespace Amanah
{
    public class WhatsAppHelper
    {
        // Fill the reminder text: {name} {balance} {currency} {shop}
        public static string BuildMessage(string name, long balance, Settings settings)
        {
            return settings.ReminderText
                .Replace("{name}", name)
                .Replace("{balance}", MoneyHelper.Format(balance))
                .Replace("{currency}", settings.Currency)
                .Replace("{shop}", settings.ShopName);
        }

        // Link that opens WhatsApp with a ready message.
        // Returns null when the phone is not an international number.
        public static string? BuildLink(string phone, string message)
        {
            string digits = TextHelper.OnlyDigits(phone);

            if (digits.StartsWith("00")) digits = digits.Substring(2);

            if (digits.StartsWith('0') || digits.Length < 8 || digits.Length > 15)
            {
                return null;
            }

            return $"https://wa.me/{digits}?text={Uri.EscapeDataString(message)}";
        }
    }
}
