namespace Amanah.Tests;

public class MoneyTests
{
    [Theory]
    [InlineData("100", 10000)]
    [InlineData("12.5", 1250)]
    [InlineData("12.50", 1250)]
    [InlineData("1,500", 150000)]
    [InlineData(" 40 ", 4000)]
    [InlineData("١٥٠٠", 150000)]     // أرقام عربية
    [InlineData("١٢٫٥", 1250)]       // فاصلة عشرية عربية
    public void Parses_valid_amounts(string text, long expected)
    {
        Assert.True(MoneyHelper.TryParse(text, out var amount, out _));
        Assert.Equal(expected, amount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("abc")]
    [InlineData("1.234")]
    public void Rejects_invalid_amounts(string text)
    {
        Assert.False(MoneyHelper.TryParse(text, out _, out var error));
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void Zero_is_rejected_with_rule_message()
    {
        MoneyHelper.TryParse("0", out _, out var error);
        Assert.Equal("المبلغ يجب أن يكون أكبر من صفر.", error);
    }

    [Theory]
    [InlineData(10000, "100")]
    [InlineData(150050, "1,500.5")]
    [InlineData(1, "0.01")]
    [InlineData(0, "0")]
    public void Formats_amounts(long amount, string expected) =>
        Assert.Equal(expected, MoneyHelper.Format(amount));

    [Fact]
    public void Negative_amount_keeps_minus_on_the_left_in_rtl() =>
        Assert.Equal("\u200E-50", MoneyHelper.Format(-5000));

    [Fact]
    public void Reminder_message_fills_placeholders()
    {
        var settings = new Settings { ShopName = "بقالة النور", Currency = "ل.س", ReminderText = "{name}: {balance} {currency} لدى {shop}" };
        Assert.Equal("أحمد: 1,500.5 ل.س لدى بقالة النور", WhatsAppHelper.BuildMessage("أحمد", 150050, settings));
    }

    [Theory]
    [InlineData("+963 912 345 678")]
    [InlineData("00963912345678")]
    [InlineData("٩٦٣٩١٢٣٤٥٦٧٨")]
    public void WhatsApp_link_uses_international_digits(string phone) =>
        Assert.StartsWith("https://wa.me/963912345678?text=", WhatsAppHelper.BuildLink(phone, "x"));

    [Theory]
    [InlineData("")]
    [InlineData("0912345678")]
    [InlineData("123")]
    public void WhatsApp_link_rejects_missing_or_local_numbers(string phone) =>
        Assert.Null(WhatsAppHelper.BuildLink(phone, "x"));

    [Theory]
    [InlineData("اسامة")]
    [InlineData("أسامه")]
    [InlineData("0912")]
    [InlineData("٠٩١٢")]
    public void Search_ignores_arabic_spelling_variants(string query)
    {
        Assert.True(TextHelper.Matches(new Customer { Name = "أسامة الحمصي", Phone = "0912 345 678" }, query));
        Assert.False(TextHelper.Matches(new Customer { Name = "محمد", Phone = "0933 000 000" }, query));
    }
}
