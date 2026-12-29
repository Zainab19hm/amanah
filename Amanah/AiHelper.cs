using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Amanah
{
    // Asks Google Gemini to write the WhatsApp reminder text.
    // We send the tone only. Customer names and debts never leave this computer:
    // Gemini returns a text with {name} {balance}... and WhatsAppHelper fills it here.
    public class AiHelper
    {
        private const string Model = "gemini-3.8-flash";

        private const string Url = "https://generativelanguage.googleapis.com/v1beta/interactions";

        private static readonly string[] Blanks = { "{name}", "{balance}", "{currency}", "{shop}" };

        // Public so the tests can use a fake one instead of the internet
        public static HttpClient Client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

        // The key has its own file, so it is not copied into the database backups
        private static string KeyFile => Path.Combine(DatabaseHelper.DataFolder, "ai-key.dat");

        // Send the request to Gemini and return the new reminder text
        public static async Task<string> WriteReminder(string key, string tone)
        {
            key = key.Trim();

            if (key == "")
            {
                throw new InvalidOperationException("اكتب مفتاح Gemini أولاً.");
            }

            // A real key has only English letters, digits and symbols
            if (key.Any(c => c <= ' ' || c > '~'))
            {
                throw new InvalidOperationException("مفتاح Gemini غير صحيح. انسخه مرة أخرى.");
            }

            string body = JsonSerializer.Serialize(new
            {
                model = Model,
                input = BuildPrompt(tone),
                store = false,
                generation_config = new { thinking_level = "low" }
            });

            using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, Url))
            {
                request.Headers.Add("x-goog-api-key", key);
                request.Headers.Add("Api-Revision", "2026-05-20");
                request.Content = new StringContent(body, Encoding.UTF8, "application/json");

                try
                {
                    using (HttpResponseMessage response = await Client.SendAsync(request))
                    {
                        string reply = await response.Content.ReadAsStringAsync();

                        if (!response.IsSuccessStatusCode)
                        {
                            throw new InvalidOperationException(ErrorMessage((int)response.StatusCode, reply));
                        }

                        return CheckText(ReadText(reply));
                    }
                }
                catch (HttpRequestException ex)
                {
                    throw new InvalidOperationException("تعذّر الاتصال بـ Gemini. تأكد من الإنترنت.", ex);
                }
                catch (TaskCanceledException ex)
                {
                    throw new InvalidOperationException("تأخر رد Gemini. حاول مرة أخرى.", ex);
                }
            }
        }

        private static string BuildPrompt(string tone)
        {
            return $@"Write one WhatsApp message in simple, correct Arabic.
A shop sends it to a customer to remind them of money they owe.
Tone: {tone}. Always be polite. Never threaten or shame the customer.
Length: 2 or 3 short sentences.
Use each of these blanks exactly once, exactly as written, and do not translate them:
{{name}} = customer name
{{shop}} = shop name
{{balance}} = amount owed
{{currency}} = currency, write it directly after {{balance}}
Do not invent any number, date, phone or other detail.
Return the message only, without quotes, titles or explanation.";
        }

        // Take the text out of Gemini's JSON reply
        private static string ReadText(string json)
        {
            string text = "";

            try
            {
                JsonNode? reply = JsonNode.Parse(json);

                if ((string?)reply?["status"] == "completed" && reply["steps"] is JsonArray steps)
                {
                    foreach (JsonNode? step in steps)
                    {
                        if ((string?)step?["type"] != "model_output") continue;
                        if (step["content"] is not JsonArray parts) continue;

                        foreach (JsonNode? part in parts)
                        {
                            if ((string?)part?["type"] == "text") text += (string?)part["text"];
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException)
            {
                throw new InvalidOperationException("وصل رد غير مفهوم من Gemini. حاول مرة أخرى.", ex);
            }

            return text.Trim();
        }

        // AI can make mistakes, so check the text before showing it
        private static string CheckText(string text)
        {
            if (text == "" || text.Length > 1000)
            {
                throw new InvalidOperationException("لم يكتب Gemini نصاً مناسباً. حاول مرة أخرى.");
            }

            // Every blank must be there, and no unknown blank like {date}
            bool allThere = Blanks.All(blank => text.Contains(blank));
            string withoutBlanks = Blanks.Aggregate(text, (result, blank) => result.Replace(blank, ""));

            // A number here would be invented: the real balance is filled in later
            if (!allThere || Regex.IsMatch(withoutBlanks, @"[{}\d]"))
            {
                throw new InvalidOperationException("النص الذي كتبه Gemini ناقص أو فيه خطأ. حاول مرة أخرى.");
            }

            return text;
        }

        private static string ErrorMessage(int code, string reply)
        {
            if (reply.Contains("API_KEY_INVALID") || code == 401)
                return "مفتاح Gemini غير صحيح. انسخه مرة أخرى.";

            if (reply.Contains("location is not supported"))
                return "خدمة Gemini غير متاحة في بلدك.";

            if (code == 403)
                return "رفض Gemini هذا المفتاح. تأكد من حسابك في Google AI Studio.";

            if (code == 429)
                return "وصلت إلى حد الاستخدام المجاني. حاول لاحقاً.";

            if (code >= 500)
                return "خدمة Gemini مشغولة الآن. حاول بعد قليل.";

            return $"رفض Gemini الطلب (رمز الخطأ {code}).";
        }

        // Save the key encrypted: only this Windows user can read it
        public static void SaveKey(string key)
        {
            key = key.Trim();

            if (key == "")
            {
                File.Delete(KeyFile);
                return;
            }

            Directory.CreateDirectory(DatabaseHelper.DataFolder);

            File.WriteAllBytes(KeyFile, ProtectedData.Protect(
                Encoding.UTF8.GetBytes(key), null, DataProtectionScope.CurrentUser));
        }

        // Returns "" when there is no key
        public static string LoadKey()
        {
            if (!File.Exists(KeyFile)) return "";

            try
            {
                return Encoding.UTF8.GetString(ProtectedData.Unprotect(
                    File.ReadAllBytes(KeyFile), null, DataProtectionScope.CurrentUser));
            }
            catch (CryptographicException)
            {
                // The file came from another computer or Windows user
                return "";
            }
        }
    }
}
