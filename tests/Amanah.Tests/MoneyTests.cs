using Amanah.Core.Domain;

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
        Assert.True(Money.TryParse(text, out var amount, out _));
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
        Assert.False(Money.TryParse(text, out _, out var error));
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void Zero_is_rejected_with_rule_message()
    {
        Money.TryParse("0", out _, out var error);
        Assert.Equal("المبلغ يجب أن يكون أكبر من صفر.", error);
    }

    [Theory]
    [InlineData(10000, "100")]
    [InlineData(150050, "1,500.5")]
    [InlineData(1, "0.01")]
    [InlineData(0, "0")]
    public void Formats_amounts(long amount, string expected) =>
        Assert.Equal(expected, Money.Format(amount));

    [Fact]
    public void Negative_amount_keeps_minus_on_the_left_in_rtl() =>
        Assert.Equal("\u200E-50", Money.Format(-5000));
}
