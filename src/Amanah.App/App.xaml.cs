using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using Amanah.App.Services;
using Amanah.App.ViewModels;
using Amanah.Core;
using Amanah.Core.Data;
using Amanah.Core.Services;

namespace Amanah.App;

/// <summary>
/// نقطة البداية: تجهيز قاعدة البيانات والخدمات ثم فتح النافذة.
/// الطبقات (التصميم 2.1): Views ← ViewModels ← Services ← EF Core / SQLite.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // تنسيق التواريخ dd/MM/yyyy والأرقام بالأرقام اللاتينية. لا نستخدم وسم لغة عربي
        // لأنه يقلب نصوصاً مثل "2%" في WPF؛ الاتجاه العربي يأتي من FlowDirection.
        var culture = CultureInfo.GetCultureInfo("en-GB");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));

        DispatcherUnhandledException += OnUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            ErrorLog.Write((Exception)args.ExceptionObject, "خطأ غير معالج");
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            ErrorLog.Write(args.Exception, "مهمة غير مراقبة");
            args.SetObserved();
        };

        var dialogs = new DialogService();
        Database database;
        BackupService backups;
        try
        {
            database = new Database(AppPaths.DatabaseFile);
            database.EnsureCreated();
            backups = new BackupService(database, AppPaths.BackupsFolder);
        }
        catch (Exception ex)
        {
            ErrorLog.Write(ex, "فتح قاعدة البيانات");
            System.Windows.MessageBox.Show(
                $"تعذّر فتح قاعدة البيانات:\n{AppPaths.DatabaseFile}\n\n{ex.Message}",
                "أمانة", MessageBoxButton.OK, MessageBoxImage.Error,
                MessageBoxResult.OK, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
            Shutdown(1);
            return;
        }

        try
        {
            backups.DailyBackupIfNeeded();
        }
        catch (Exception ex)
        {
            ErrorLog.Write(ex, "النسخة اليومية التلقائية");
        }

        var customers = new CustomerService(database);
        var transactions = new TransactionService(database);
        var settings = new SettingsService(database);
        var reports = new ReportService(customers, transactions, settings);
        var reminders = new ReminderService();

        var main = new MainViewModel(customers, transactions, reports, reminders, settings, backups, dialogs);
        var window = new MainWindow(main);
        MainWindow = window;
        window.Show();
        main.ShowDashboard();
    }

    private async void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        ErrorLog.Write(e.Exception, "خطأ في الواجهة");
        e.Handled = true;
        try
        {
            await new DialogService().ErrorAsync(
                $"حدث خطأ غير متوقع. سُجّل في مجلد السجلات:\n{AppPaths.LogsFolder}\n\n{e.Exception.Message}");
        }
        catch
        {
            // إن فشل عرض الرسالة نفسها، يكفي أن الخطأ سُجّل.
        }
    }
}
