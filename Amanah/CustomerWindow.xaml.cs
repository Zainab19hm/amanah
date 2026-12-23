using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace Amanah
{
    public partial class CustomerWindow : Window
    {
        private readonly int customerId;

        private Customer customer = new Customer();

        public CustomerWindow(int customerId)
        {
            this.customerId = customerId;
            InitializeComponent();

            dpDate.SelectedDate = DateTime.Today;
            Loaded += (sender, e) => txtAmount.Focus();

            try
            {
                LoadData();
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في تحميل كشف الزبون: " + ex.Message);
            }
        }

        // Load the customer and his transactions
        private void LoadData()
        {
            customer = DatabaseHelper.GetCustomer(customerId)!;

            List<Transaction> transactions = DatabaseHelper.LoadTransactions(customerId);
            LedgerHelper.Calculate(customer, transactions, DateTime.Today);

            // Newest first on screen
            transactions.Reverse();
            dgTransactions.ItemsSource = transactions;

            string currency = DatabaseHelper.LoadSettings().Currency;

            txtName.Text = customer.Name;
            txtPhone.Text = "كشف حساب  " + customer.PhoneText;
            txtBalance.Text = $"{customer.BalanceText} {currency}";
            txtBalance.Foreground = customer.Balance > 0 ? Brushes.Firebrick : Brushes.DarkGreen;
            txtTotalDebts.Text = MoneyHelper.Format(customer.TotalDebts);
            txtTotalPayments.Text = MoneyHelper.Format(customer.TotalPayments);
            txtRating.Text = customer.RatingText;
            txtRating.Foreground = customer.OverdueDays == 0 ? Brushes.DarkGreen
                : customer.OverdueDays <= 30 ? Brushes.DarkOrange
                : Brushes.Firebrick;
            txtOverdue.Text = customer.IsOverdue
                ? $"متأخر {customer.OverdueText} منذ {customer.OverdueDays} يوماً"
                : "";
        }

        // The due date is only for debts
        private void Kind_Changed(object sender, RoutedEventArgs e)
        {
            if (pnlDueDate == null) return;

            pnlDueDate.Visibility = rbDebt.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }

        // Save Button
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            // Validate input
            if (!MoneyHelper.TryParse(txtAmount.Text, out long amount, out string error))
            {
                MessageHelper.Warning(error);
                return;
            }

            if (dpDate.SelectedDate == null)
            {
                MessageHelper.Warning("اختر التاريخ.");
                return;
            }

            bool isDebt = rbDebt.IsChecked == true;
            DateTime date = dpDate.SelectedDate.Value;
            DateTime? dueDate = isDebt ? dpDueDate.SelectedDate : null;

            if (dueDate != null && dueDate.Value.Date < date.Date)
            {
                MessageHelper.Warning("تاريخ الاستحقاق لا يمكن أن يسبق تاريخ الدين.");
                return;
            }

            try
            {
                DatabaseHelper.AddTransaction(new Transaction
                {
                    CustomerId = customerId,
                    IsDebt = isDebt,
                    Amount = amount,
                    Date = date,
                    DueDate = dueDate,
                    Note = txtNote.Text
                });

                ClearFields();
                LoadData();
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في حفظ الحركة: " + ex.Message);
            }
        }

        // Delete Button
        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (dgTransactions.SelectedItem is not Transaction selected)
            {
                MessageHelper.Warning("اختر حركة من الجدول أولاً.");
                return;
            }

            string amount = MoneyHelper.Format(selected.Amount);

            if (!MessageHelper.Confirm($"هل تريد حذف {selected.TypeText} بمبلغ {amount} بتاريخ {selected.DateText}؟"))
            {
                return;
            }

            try
            {
                DatabaseHelper.DeleteTransaction(selected.Id);
                LoadData();
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في حذف الحركة: " + ex.Message);
            }
        }

        // Export PDF Button
        private void ExportPdf_Click(object sender, RoutedEventArgs e)
        {
            string safeName = string.Concat(customer.Name.Split(Path.GetInvalidFileNameChars()));

            SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "حفظ كشف الحساب",
                Filter = "ملف PDF (*.pdf)|*.pdf",
                FileName = $"كشف حساب - {safeName} - {DateTime.Today:yyyy-MM-dd}.pdf"
            };

            if (dialog.ShowDialog(this) != true) return;

            try
            {
                PdfHelper.ExportStatement(customerId, dialog.FileName);
                Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في تصدير PDF: " + ex.Message);
            }
        }

        // WhatsApp reminder Button
        private void WhatsApp_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string message = WhatsAppHelper.BuildMessage(
                    customer.Name, customer.Balance, DatabaseHelper.LoadSettings());

                string? link = WhatsAppHelper.BuildLink(customer.Phone, message);

                if (link == null)
                {
                    MessageHelper.Warning(
                        "رقم الهاتف يجب أن يكون بالصيغة الدولية مع رمز البلد، مثل \u200E+963912345678");
                    return;
                }

                Process.Start(new ProcessStartInfo(link) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في فتح واتساب: " + ex.Message);
            }
        }

        // Clear input fields
        private void ClearFields()
        {
            txtAmount.Clear();
            txtNote.Clear();
            dpDueDate.SelectedDate = null;
            dpDate.SelectedDate = DateTime.Today;
        }
    }
}
