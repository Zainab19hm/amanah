namespace Amanah.App.Services;

/// <summary>رسائل ونوافذ الملفات، خلف واجهة حتى لا تعرف الـ ViewModels شيئاً عن WPF.</summary>
public interface IDialogService
{
    Task InfoAsync(string title, string message);
    Task ErrorAsync(string message);
    Task<bool> ConfirmAsync(string title, string message, string confirmText);

    string? SaveFile(string title, string filter, string defaultFileName);
    string? OpenFile(string title, string filter);

    /// <summary>يفتح ملفاً أو مجلداً أو رابطاً بالبرنامج الافتراضي.</summary>
    void Open(string pathOrUrl);
}
