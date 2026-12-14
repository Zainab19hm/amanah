using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using Wpf.Ui.Controls;
using MessageBox = Wpf.Ui.Controls.MessageBox;
using MessageBoxResult = Wpf.Ui.Controls.MessageBoxResult;

namespace Amanah.App.Services;

/// <summary>
/// رسائل بأزرار عربية (رسائل Windows العادية تُظهر "OK" بالإنجليزية).
/// </summary>
public sealed class DialogService : IDialogService
{
    public Task InfoAsync(string title, string message) =>
        Show(title, message, closeText: "حسناً");

    public Task ErrorAsync(string message) =>
        Show("تنبيه", message, closeText: "حسناً");

    public async Task<bool> ConfirmAsync(string title, string message, string confirmText)
    {
        var box = Create(title, message);
        box.PrimaryButtonText = confirmText;
        box.PrimaryButtonAppearance = ControlAppearance.Danger;
        box.IsPrimaryButtonEnabled = true;
        box.CloseButtonText = "إلغاء";
        return await box.ShowDialogAsync() == MessageBoxResult.Primary;
    }

    public string? SaveFile(string title, string filter, string defaultFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = filter,
            FileName = defaultFileName,
            AddExtension = true,
            OverwritePrompt = true,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }

    public string? OpenFile(string title, string filter)
    {
        var dialog = new OpenFileDialog { Title = title, Filter = filter, CheckFileExists = true };
        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }

    public void Open(string pathOrUrl)
    {
        if (!pathOrUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase) &&
            !File.Exists(pathOrUrl) && !Directory.Exists(pathOrUrl))
            return;
        Process.Start(new ProcessStartInfo(pathOrUrl) { UseShellExecute = true });
    }

    private static Window? Owner => Application.Current?.MainWindow;

    private static async Task Show(string title, string message, string closeText)
    {
        var box = Create(title, message);
        box.CloseButtonText = closeText;
        await box.ShowDialogAsync();
    }

    private static MessageBox Create(string title, string message) => new()
    {
        Title = title,
        Content = new System.Windows.Controls.TextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 14,
            MaxWidth = 420,
        },
        FlowDirection = FlowDirection.RightToLeft,
        IsPrimaryButtonEnabled = false,
        IsSecondaryButtonEnabled = false,
        Owner = Owner,
        MinWidth = 380,
    };
}
