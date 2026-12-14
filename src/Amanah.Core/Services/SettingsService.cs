using Amanah.Core.Data;
using Amanah.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Amanah.Core.Services;

/// <summary>ضبط اسم المحل والعملة ونص التذكير (FR-10).</summary>
public sealed class SettingsService(Database database)
{
    public Settings Get()
    {
        using var db = database.CreateContext();
        return db.Settings.AsNoTracking().FirstOrDefault() ?? new Settings();
    }

    public void Save(string shopName, string currency, string reminderText)
    {
        if (string.IsNullOrWhiteSpace(shopName)) throw new AmanahException("اسم المحل مطلوب.");
        if (string.IsNullOrWhiteSpace(currency)) throw new AmanahException("العملة مطلوبة.");
        if (string.IsNullOrWhiteSpace(reminderText)) throw new AmanahException("نص التذكير مطلوب.");

        using var db = database.CreateContext();
        var s = db.Settings.FirstOrDefault();
        if (s == null)
        {
            s = new Settings();
            db.Settings.Add(s);
        }
        s.ShopName = shopName.Trim();
        s.Currency = currency.Trim();
        s.ReminderText = reminderText.Trim();
        db.SaveChanges();
    }
}
