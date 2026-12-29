using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace Amanah.Tests;

// These tests never use the internet: a fake Gemini answers instead
public class AiTests : TestDb
{
    private const string GoodText = "مرحباً {name}، رصيدك لدى {shop} هو {balance} {currency}. شكراً لك.";

    private class FakeGemini : HttpMessageHandler
    {
        public HttpStatusCode Code = HttpStatusCode.OK;
        public string Reply = "";
        public string SentBody = "";
        public string SentKey = "";
        public int Calls;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            SentBody = await request.Content!.ReadAsStringAsync(token);
            SentKey = request.Headers.GetValues("x-goog-api-key").Single();
            return new HttpResponseMessage(Code) { Content = new StringContent(Reply, Encoding.UTF8) };
        }
    }

    private readonly FakeGemini gemini = new();

    public AiTests() => AiHelper.Client = new HttpClient(gemini);

    // Same shape as the example in Google's documentation, with a thinking step first
    private static string ReplyWith(string text, string status = "completed") =>
        JsonSerializer.Serialize(new
        {
            status,
            steps = new object[]
            {
                new { type = "thought", signature = "abc" },
                new { type = "model_output", content = new[] { new { type = "text", text } } }
            }
        });

    private async Task<string> ErrorFor(string key = "test-key") =>
        (await Assert.ThrowsAsync<InvalidOperationException>(() => AiHelper.WriteReminder(key, "ودّية"))).Message;

    [Fact]
    public async Task Good_reply_is_returned_and_can_be_filled()
    {
        gemini.Reply = ReplyWith("\n" + GoodText + "\n");

        string text = await AiHelper.WriteReminder(" test-key ", "ودّية");

        Assert.Equal(GoodText, text);
        Assert.Equal("test-key", gemini.SentKey);

        string message = WhatsAppHelper.BuildMessage("أحمد", 150000,
            new Settings { ShopName = "محل النور", ReminderText = text });
        Assert.Contains("أحمد", message);
        Assert.DoesNotContain("{", message);
    }

    [Fact]
    public async Task No_customer_or_shop_data_is_sent()
    {
        AddDebt(AddCustomer("Samer Test", "+963912345678"), 777700, Today);
        DatabaseHelper.SaveSettings(new Settings { ShopName = "Secret Shop" });
        gemini.Reply = ReplyWith(GoodText);

        await AiHelper.WriteReminder("test-key", "ودّية");

        Assert.DoesNotContain("Samer", gemini.SentBody);
        Assert.DoesNotContain("963912345678", gemini.SentBody);
        Assert.DoesNotContain("7777", gemini.SentBody);
        Assert.DoesNotContain("Secret Shop", gemini.SentBody);
        Assert.DoesNotContain("test-key", gemini.SentBody);
        Assert.Contains("\"store\":false", gemini.SentBody);
    }

    [Theory]
    [InlineData("")]
    [InlineData("مرحباً {name}، رصيدك {balance} {currency}.")]                                   // {shop} is missing
    [InlineData("مرحباً {name}، رصيدك لدى {shop} هو {balance} {currency} قبل {date}.")]          // unknown blank
    [InlineData("مرحباً {name}، رصيدك لدى {shop} هو {balance} {currency}. ادفع خلال 3 أيام.")]   // invented number
    [InlineData("مرحباً {name}، رصيدك لدى {shop} هو {balance} {currency}. ادفع خلال ٣ أيام.")]
    public async Task Bad_text_is_refused(string text)
    {
        gemini.Reply = ReplyWith(text);
        Assert.Contains("حاول مرة أخرى", await ErrorFor());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"status\":5}")]
    public async Task Strange_reply_gives_a_clear_message(string reply)
    {
        gemini.Reply = reply;
        Assert.Contains("حاول مرة أخرى", await ErrorFor());
    }

    [Fact]
    public async Task Unfinished_reply_is_refused()
    {
        gemini.Reply = ReplyWith(GoodText, "incomplete");
        Assert.Contains("حاول مرة أخرى", await ErrorFor());
    }

    [Theory]
    [InlineData(400, "[{\"error\":{\"details\":[{\"reason\":\"API_KEY_INVALID\"}]}}]", "غير صحيح")]
    [InlineData(400, "User location is not supported for the API use.", "بلدك")]
    [InlineData(403, "", "رفض")]
    [InlineData(429, "", "المجاني")]
    [InlineData(503, "", "مشغولة")]
    public async Task Gemini_errors_are_explained_in_Arabic(int code, string reply, string expected)
    {
        gemini.Code = (HttpStatusCode)code;
        gemini.Reply = reply;
        Assert.Contains(expected, await ErrorFor());
    }

    [Theory]
    [InlineData("")]
    [InlineData("مفتاح")]
    [InlineData("abc\ndef")]
    public async Task Missing_or_wrong_key_is_not_sent_or_repeated(string key)
    {
        string message = await ErrorFor(key);

        Assert.Equal(0, gemini.Calls);
        Assert.DoesNotContain("abc", message);
    }

    [Fact]
    public void Key_is_encrypted_kept_out_of_backups_and_can_be_removed()
    {
        Assert.Equal("", AiHelper.LoadKey());

        AiHelper.SaveKey(" my-secret-key ");
        Assert.Equal("my-secret-key", AiHelper.LoadKey());

        string backup = DatabaseHelper.AutomaticBackup("test");
        string keyFile = Path.Combine(DatabaseHelper.DataFolder, "ai-key.dat");
        Assert.DoesNotContain("my-secret-key", Encoding.UTF8.GetString(File.ReadAllBytes(backup)));
        Assert.DoesNotContain("my-secret-key", Encoding.UTF8.GetString(File.ReadAllBytes(keyFile)));

        // A key file from another computer is ignored
        File.WriteAllText(keyFile, "damaged");
        Assert.Equal("", AiHelper.LoadKey());

        AiHelper.SaveKey("");
        Assert.False(File.Exists(keyFile));
    }
}
