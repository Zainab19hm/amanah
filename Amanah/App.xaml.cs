using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;

namespace Amanah
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // Show dates as dd/MM/yyyy with Latin digits
            CultureInfo culture = CultureInfo.GetCultureInfo("en-GB");
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            Thread.CurrentThread.CurrentCulture = culture;
            FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
                new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("en-GB")));

            // Save unexpected errors to a log file
            DispatcherUnhandledException += (sender, args) =>
            {
                LogError(args.Exception);
                MessageHelper.Error("حدث خطأ غير متوقع: " + args.Exception.Message);
                args.Handled = true;
            };

            base.OnStartup(e);
        }

        public static void LogError(Exception ex)
        {
            try
            {
                string folder = Path.Combine(DatabaseHelper.DataFolder, "Logs");
                Directory.CreateDirectory(folder);

                File.AppendAllText(
                    Path.Combine(folder, $"errors-{DateTime.Now:yyyy-MM}.log"),
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}{Environment.NewLine}");
            }
            catch
            {
                // Logging must never cause another error
            }
        }
    }
}
