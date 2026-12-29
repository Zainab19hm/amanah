using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Amanah
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        // All customers loaded from the database
        List<Customer> customers = new List<Customer>();

        public MainWindow(string username)
        {
            InitializeComponent();

            txtUser.Text = "المستخدم: " + username;

            try
            {
                LoadData();
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في تحميل البيانات: " + (ex.InnerException ?? ex).Message);
                return;
            }

            try
            {
                DatabaseHelper.DailyBackup();
            }
            catch (Exception ex)
            {
                App.LogError(ex);
            }
        }

        // Load customers and totals from the database
        private void LoadData()
        {
            customers = DatabaseHelper.LoadCustomers(DateTime.Today);

            Settings settings = DatabaseHelper.LoadSettings();

            txtShopName.Text = "أهلاً، " + settings.ShopName;

            long outstanding = customers.Where(c => c.Balance > 0).Sum(c => c.Balance);
            long overdue = customers.Sum(c => c.OverdueAmount);

            txtTotalOutstanding.Text = $"{MoneyHelper.Format(outstanding)} {settings.Currency}";
            txtOverdue.Text = $"{customers.Count(c => c.IsOverdue)} بمبلغ {MoneyHelper.Format(overdue)} {settings.Currency}";
            txtCustomerCount.Text = customers.Count.ToString();

            ShowCustomers();
        }

        // Apply the search and the overdue filter
        private void ShowCustomers()
        {
            int? selectedId = (dgCustomers.SelectedItem as Customer)?.Id;

            IEnumerable<Customer> list = customers.Where(c => TextHelper.Matches(c, txtSearch.Text));

            if (chkOverdueOnly.IsChecked == true)
            {
                list = list.Where(c => c.IsOverdue)
                           .OrderByDescending(c => c.OverdueDays)
                           .ThenByDescending(c => c.OverdueAmount);
            }

            List<Customer> shown = list.ToList();

            dgCustomers.ItemsSource = shown;
            dgCustomers.SelectedItem = shown.FirstOrDefault(c => c.Id == selectedId);
        }

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            ShowCustomers();
        }

        // Fill the fields with the selected customer
        private void Customers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgCustomers.SelectedItem is Customer customer)
            {
                txtName.Text = customer.Name;
                txtPhone.Text = customer.Phone;
                txtNotes.Text = customer.Notes;
            }
        }

        // Add Button
        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageHelper.Warning("اكتب اسم الزبون.");
                return;
            }

            Customer customer = new Customer
            {
                Name = txtName.Text.Trim(),
                Phone = txtPhone.Text,
                Notes = txtNotes.Text
            };

            try
            {
                int id = DatabaseHelper.AddCustomer(customer);

                ClearFields();
                txtSearch.Clear();
                chkOverdueOnly.IsChecked = false;
                LoadData();

                // Select the new customer
                dgCustomers.SelectedItem = customers.FirstOrDefault(c => c.Id == id);
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في حفظ الزبون: " + ex.Message);
            }
        }

        // Update Button
        private void Update_Click(object sender, RoutedEventArgs e)
        {
            if (dgCustomers.SelectedItem is not Customer selected)
            {
                MessageHelper.Warning("اختر زبوناً أولاً.");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageHelper.Warning("اكتب اسم الزبون.");
                return;
            }

            try
            {
                DatabaseHelper.UpdateCustomer(new Customer
                {
                    Id = selected.Id,
                    Name = txtName.Text.Trim(),
                    Phone = txtPhone.Text,
                    Notes = txtNotes.Text
                });

                LoadData();
                MessageHelper.Info("حُفظ التعديل.");
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في تعديل الزبون: " + ex.Message);
            }
        }

        // Delete Button
        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (dgCustomers.SelectedItem is not Customer selected)
            {
                MessageHelper.Warning("اختر زبوناً أولاً.");
                return;
            }

            // A customer with a balance cannot be deleted
            if (selected.Balance != 0)
            {
                MessageHelper.Warning($"لا يمكن حذف «{selected.Name}» لأن رصيده {selected.BalanceText} وليس صفراً.");
                return;
            }

            if (!MessageHelper.Confirm($"هل تريد حذف «{selected.Name}» وكل حركاته؟ لا يمكن التراجع عن ذلك."))
            {
                return;
            }

            try
            {
                DatabaseHelper.DeleteCustomer(selected.Id);
                ClearFields();
                LoadData();
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في حذف الزبون: " + ex.Message);
            }
        }

        private void OpenStatement_Click(object sender, RoutedEventArgs e)
        {
            OpenStatement();
        }

        private void Customers_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            OpenStatement();
        }

        // Open the statement window of the selected customer
        private void OpenStatement()
        {
            if (dgCustomers.SelectedItem is not Customer selected)
            {
                MessageHelper.Warning("اختر زبوناً أولاً.");
                return;
            }

            CustomerWindow customerWindow = new CustomerWindow(selected.Id)
            {
                Owner = this
            };

            customerWindow.ShowDialog();
            LoadData();
        }

        // Settings Button
        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            SettingsWindow settingsWindow = new SettingsWindow
            {
                Owner = this
            };

            settingsWindow.ShowDialog();
            ClearFields();
            LoadData();
        }

        // Logout Button: back to the login window
        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();

            Close();
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            ClearFields();
        }

        // Clear input fields
        private void ClearFields()
        {
            dgCustomers.SelectedItem = null;
            txtName.Clear();
            txtPhone.Clear();
            txtNotes.Clear();
        }
    }

    // Customer Class
    public class Customer
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Notes { get; set; } = "";

        // Calculated by LedgerHelper
        public long TotalDebts { get; set; }
        public long TotalPayments { get; set; }
        public long OverdueAmount { get; set; }
        public int OverdueDays { get; set; }

        public long Balance => TotalDebts - TotalPayments;
        public bool IsOverdue => OverdueAmount > 0;
        public string RatingText => LedgerHelper.GetRating(OverdueDays);
        public string BalanceText => MoneyHelper.Format(Balance);
        public string OverdueText => MoneyHelper.Format(OverdueAmount);

        // LRM mark keeps the phone number in the right order
        public string PhoneText => Phone == "" ? "" : "\u200E" + Phone;
    }

    // Transaction Class (debt or payment)
    public class Transaction
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public bool IsDebt { get; set; }
        public long Amount { get; set; }
        public DateTime Date { get; set; }
        public DateTime? DueDate { get; set; }
        public string Note { get; set; } = "";

        // Calculated by LedgerHelper
        public long RunningBalance { get; set; }
        public long Remaining { get; set; }
        public bool IsOverdue { get; set; }

        public string TypeText => IsDebt ? "دين" : "دفعة";
        public string Description => Note == "" ? TypeText : Note;
        public string DateText => Date.ToString("dd/MM/yyyy");
        public string DueDateText => DueDate?.ToString("dd/MM/yyyy") ?? "";
        public string DebtText => IsDebt ? MoneyHelper.Format(Amount) : "";
        public string PaymentText => IsDebt ? "" : MoneyHelper.Format(Amount);
        public string RunningBalanceText => MoneyHelper.Format(RunningBalance);

        public string StatusText =>
            !IsDebt ? ""
            : Remaining == 0 ? "مسدَّد"
            : IsOverdue ? $"متأخر، باقٍ {MoneyHelper.Format(Remaining)}"
            : Remaining < Amount ? $"باقٍ {MoneyHelper.Format(Remaining)}"
            : "غير مسدَّد";
    }

    // Settings Class
    public class Settings
    {
        public const string DefaultReminderText =
            "مرحباً {name}، نذكّرك بأن رصيدك المستحق لدى {shop} هو {balance} {currency}. شكراً لك.";

        public string ShopName { get; set; } = "محلي";
        public string Currency { get; set; } = "ل.س";
        public string ReminderText { get; set; } = DefaultReminderText;
    }
}
