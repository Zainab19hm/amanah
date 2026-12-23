using System.Diagnostics;
using System.Windows;
using Microsoft.Win32;

namespace Amanah
{
    public partial class SettingsWindow : Window
    {
        public SettingsWindow()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                Settings settings = DatabaseHelper.LoadSettings();

                txtShopName.Text = settings.ShopName;
                txtCurrency.Text = settings.Currency;
                txtReminder.Text = settings.ReminderText;
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في تحميل الإعدادات: " + ex.Message);
            }
        }

        // Save Button
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtShopName.Text) ||
                string.IsNullOrWhiteSpace(txtCurrency.Text) ||
                string.IsNullOrWhiteSpace(txtReminder.Text))
            {
                MessageHelper.Warning("اكتب اسم المحل والعملة ونص التذكير.");
                return;
            }

            try
            {
                DatabaseHelper.SaveSettings(new Settings
                {
                    ShopName = txtShopName.Text.Trim(),
                    Currency = txtCurrency.Text.Trim(),
                    ReminderText = txtReminder.Text.Trim()
                });

                MessageHelper.Info("حُفظت الإعدادات.");
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في حفظ الإعدادات: " + ex.Message);
            }
        }

        private void ResetReminder_Click(object sender, RoutedEventArgs e)
        {
            txtReminder.Text = Settings.DefaultReminderText;
        }

        // Backup Button
        private void Backup_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "حفظ نسخة احتياطية",
                Filter = "نسخة أمانة (*.db)|*.db",
                FileName = $"أمانة - نسخة احتياطية - {DateTime.Now:yyyy-MM-dd_HH-mm}.db"
            };

            if (dialog.ShowDialog(this) != true) return;

            try
            {
                DatabaseHelper.BackupDatabase(dialog.FileName);
                MessageHelper.Info("حُفظت النسخة الاحتياطية في:\n" + dialog.FileName);
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في النسخ الاحتياطي: " + ex.Message);
            }
        }

        // Restore Button
        private void Restore_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "اختر نسخة احتياطية",
                Filter = "نسخة أمانة (*.db)|*.db|كل الملفات|*.*"
            };

            if (dialog.ShowDialog(this) != true) return;

            if (!MessageHelper.Confirm("ستُستبدل كل البيانات الحالية بالنسخة المختارة.\nهل تريد المتابعة؟"))
            {
                return;
            }

            try
            {
                string safetyCopy = DatabaseHelper.RestoreDatabase(dialog.FileName);
                LoadData();
                MessageHelper.Info("استُعيدت البيانات.\nالبيانات السابقة محفوظة في:\n" + safetyCopy);
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في الاستعادة: " + ex.Message);
            }
        }

        private void OpenFolder_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo(DatabaseHelper.DataFolder) { UseShellExecute = true });
        }
    }
}
