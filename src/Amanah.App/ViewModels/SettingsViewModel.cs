using Amanah.App.Services;
using Amanah.Core;
using Amanah.Core.Models;
using Amanah.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Amanah.App.ViewModels;

/// <summary>الإعدادات: بيانات المحل ونص التذكير والنسخ الاحتياطي (FR-10، NFR-04).</summary>
public sealed partial class SettingsViewModel(
    SettingsService settings,
    BackupService backups,
    IDialogService dialogs) : PageViewModel(dialogs)
{
    public override string Title => "الإعدادات";

    [ObservableProperty] private string _shopName = "";
    [ObservableProperty] private string _currency = "";
    [ObservableProperty] private string _reminderText = "";
    [ObservableProperty] private string _savedText = "";

    public string DataFolder => AppPaths.DataFolder;
    public string BackupsFolder => backups.BackupsFolder;

    public override async void Load()
    {
        await TryAsync(() =>
        {
            var s = settings.Get();
            ShopName = s.ShopName;
            Currency = s.Currency;
            ReminderText = s.ReminderText;
            SavedText = "";
        }, "تحميل الإعدادات");
    }

    [RelayCommand]
    private async Task Save()
    {
        if (await TryAsync(() => settings.Save(ShopName, Currency, ReminderText), "حفظ الإعدادات"))
            SavedText = "حُفظت الإعدادات.";
    }

    [RelayCommand]
    private void ResetReminder() => ReminderText = Settings.DefaultReminderText;

    [RelayCommand]
    private async Task Backup()
    {
        var file = Dialogs.SaveFile("حفظ نسخة احتياطية", "نسخة أمانة (*.db)|*.db",
            $"أمانة - نسخة احتياطية - {DateTime.Now:yyyy-MM-dd_HH-mm}.db");
        if (file == null) return;

        if (await TryAsync(() => backups.Backup(file), "النسخ الاحتياطي"))
            await Dialogs.InfoAsync("تم النسخ", $"حُفظت النسخة الاحتياطية في:\n{file}");
    }

    [RelayCommand]
    private async Task Restore()
    {
        var file = Dialogs.OpenFile("اختر نسخة احتياطية", "نسخة أمانة (*.db)|*.db|كل الملفات|*.*");
        if (file == null) return;

        if (!await Dialogs.ConfirmAsync("استعادة نسخة احتياطية",
                "ستُستبدل كل البيانات الحالية بالنسخة المختارة.\nستُحفظ نسخة من البيانات الحالية تلقائياً قبل الاستعادة.",
                "استعادة"))
            return;

        string safety = "";
        if (await TryAsync(() => safety = backups.Restore(file), "استعادة النسخة الاحتياطية"))
        {
            Load();
            await Dialogs.InfoAsync("تمت الاستعادة",
                $"استُعيدت البيانات من النسخة المختارة.\nالبيانات السابقة محفوظة في:\n{safety}");
        }
    }

    [RelayCommand]
    private void OpenDataFolder() => Dialogs.Open(DataFolder);
}
