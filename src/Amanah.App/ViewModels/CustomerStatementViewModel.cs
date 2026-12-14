using System.Collections.ObjectModel;
using System.IO;
using Amanah.App.Services;
using Amanah.Core.Domain;
using Amanah.Core.Models;
using Amanah.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Amanah.App.ViewModels;

/// <summary>
/// كشف الزبون: الحركات والرصيد والمؤشر، وتسجيل دين أو دفعة، وأزرار PDF وواتساب.
/// تسجيل دفعة يتبع التصميم 2.6: الـ ViewModel يتحقق أن المبلغ أكبر من صفر،
/// ثم تحفظ TransactionService الحركة، ثم يُعاد حساب الرصيد والمؤشر وتُحدَّث الشاشة.
/// </summary>
public sealed partial class CustomerStatementViewModel(
    int customerId,
    CustomerService customers,
    TransactionService transactions,
    ReportService reports,
    ReminderService reminders,
    SettingsService settings,
    INavigator navigator,
    IDialogService dialogs) : PageViewModel(dialogs)
{
    public override string Title => "كشف الزبون";

    public int CustomerId { get; } = customerId;

    public ObservableCollection<StatementRow> Rows { get; } = new();

    [ObservableProperty] private string _name = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PhoneText))]
    private string _phone = "";

    public string PhoneText => Core.Domain.Phone.Display(Phone);
    [ObservableProperty] private string _notes = "";
    [ObservableProperty] private string _currency = "";

    [ObservableProperty] private string _totalDebts = "0";
    [ObservableProperty] private string _totalPayments = "0";
    [ObservableProperty] private string _balance = "0";
    [ObservableProperty] private bool _owes;
    [ObservableProperty] private string _ratingText = "";
    [ObservableProperty] private Rating _rating;
    [ObservableProperty] private string _overdueText = "";
    [ObservableProperty] private bool _hasRows;

    // نموذج تسجيل حركة
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPayment), nameof(SaveButtonText))]
    private bool _isDebt = true;

    [ObservableProperty] private string _amountText = "";
    [ObservableProperty] private DateTime? _date = DateTime.Today;
    [ObservableProperty] private DateTime? _dueDate;
    [ObservableProperty] private string _note = "";
    [ObservableProperty] private string _formError = "";

    public bool IsPayment
    {
        get => !IsDebt;
        set => IsDebt = !value;
    }

    public string SaveButtonText => IsDebt ? "تسجيل الدين" : "تسجيل الدفعة";

    public override async void Load()
    {
        await TryAsync(Refresh, "تحميل كشف الزبون");
    }

    private void Refresh()
    {
        var customer = customers.Get(CustomerId) ?? throw new AmanahException("الزبون غير موجود. ربما حُذف.");
        Name = customer.Name;
        Phone = customer.Phone ?? "";
        Notes = customer.Notes ?? "";
        Currency = settings.Get().Currency;

        var list = transactions.GetTransactions(CustomerId);
        var ledger = new Ledger(list, DateTime.Today);

        Rows.Clear();
        // الأحدث في الأعلى على الشاشة؛ الرصيد المتراكم محسوب من الأقدم.
        foreach (var row in StatementRow.Build(list, ledger).AsEnumerable().Reverse()) Rows.Add(row);
        HasRows = Rows.Count > 0;

        TotalDebts = Money.Format(ledger.TotalDebts);
        TotalPayments = Money.Format(ledger.TotalPayments);
        Balance = Money.Format(ledger.Balance);
        Owes = ledger.Balance > 0;
        Rating = ledger.Rating;
        RatingText = ledger.Rating.ToArabic();
        OverdueText = ledger.IsOverdue
            ? $"متأخر {Money.Format(ledger.OverdueAmount)} منذ {ledger.OldestOverdueDays} يوماً"
            : "";
    }

    [RelayCommand]
    private async Task SaveTransaction()
    {
        FormError = "";

        // الخطوة 2: التحقق أن المبلغ أكبر من صفر. لا تُحفظ حركة بمبلغ غير صحيح.
        if (!Money.TryParse(AmountText, out var amount, out var error))
        {
            FormError = error;
            return;
        }
        if (Date is not { } date)
        {
            FormError = "اختر التاريخ.";
            return;
        }
        if (IsDebt && DueDate is { } due && due.Date < date.Date)
        {
            FormError = "تاريخ الاستحقاق لا يمكن أن يسبق تاريخ الدين.";
            return;
        }

        // الخطوة 3: الخدمة تحفظ الحركة. الخطوة 4: إعادة الحساب وتحديث الشاشة.
        var ok = await TryAsync(() =>
        {
            if (IsDebt) transactions.AddDebt(CustomerId, amount, date, DueDate, Note);
            else transactions.AddPayment(CustomerId, amount, date, Note);
            Refresh();
        }, "حفظ الحركة");

        if (ok)
        {
            AmountText = "";
            Note = "";
            DueDate = null;
            Date = DateTime.Today;
        }
    }

    [RelayCommand]
    private async Task DeleteTransaction(StatementRow? row)
    {
        if (row == null) return;
        var what = $"{row.TypeText} بمبلغ {row.AmountText} بتاريخ {row.DateText}";
        if (!await Dialogs.ConfirmAsync("حذف حركة", $"هل تريد حذف {what}؟", "حذف"))
            return;
        await TryAsync(() =>
        {
            transactions.Delete(row.TransactionId);
            Refresh();
        }, "حذف الحركة");
    }

    [RelayCommand]
    private async Task ExportPdf()
    {
        var safeName = string.Concat(Name.Split(Path.GetInvalidFileNameChars()));
        var file = Dialogs.SaveFile("حفظ كشف الحساب", "ملف PDF (*.pdf)|*.pdf",
            $"كشف حساب - {safeName} - {DateTime.Today:yyyy-MM-dd}.pdf");
        if (file == null) return;

        if (await TryAsync(() => reports.ExportStatementPdf(CustomerId, file), "تصدير كشف PDF"))
            Dialogs.Open(file);
    }

    [RelayCommand]
    private async Task SendWhatsApp()
    {
        await TryAsync(() =>
        {
            var s = settings.Get();
            var balance = customers.GetBalance(CustomerId);
            var message = reminders.BuildMessage(Name, balance, s);
            Dialogs.Open(reminders.BuildWhatsAppLink(Phone, message));
        }, "فتح واتساب");
    }

    [RelayCommand]
    private void Back() => navigator.ShowCustomers();
}
