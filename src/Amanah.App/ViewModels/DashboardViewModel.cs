using System.Collections.ObjectModel;
using Amanah.App.Services;
using Amanah.Core.Domain;
using Amanah.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Amanah.App.ViewModels;

/// <summary>لوحة الملخّص: إجمالي الديون وقائمة المتأخرين (الواجهات 2.5، FR-06).</summary>
public sealed partial class DashboardViewModel(
    TransactionService transactions,
    SettingsService settings,
    INavigator navigator,
    IDialogService dialogs) : PageViewModel(dialogs)
{
    public override string Title => "لوحة الملخّص";

    public ObservableCollection<CustomerSummary> Overdue { get; } = new();

    [ObservableProperty] private string _shopName = "";
    [ObservableProperty] private string _currency = "";
    [ObservableProperty] private int _customerCount;
    [ObservableProperty] private string _totalOutstanding = "0";
    [ObservableProperty] private int _overdueCount;
    [ObservableProperty] private string _totalOverdue = "0";
    [ObservableProperty] private bool _hasOverdue;

    public override async void Load()
    {
        await TryAsync(() =>
        {
            var s = settings.Get();
            ShopName = s.ShopName;
            Currency = s.Currency;

            var d = transactions.GetDashboard();
            CustomerCount = d.CustomerCount;
            TotalOutstanding = Money.Format(d.TotalOutstanding);
            OverdueCount = d.OverdueCount;
            TotalOverdue = Money.Format(d.TotalOverdue);
            HasOverdue = d.OverdueCount > 0;

            Overdue.Clear();
            foreach (var c in d.Overdue) Overdue.Add(c);
        }, "تحميل لوحة الملخّص");
    }

    [RelayCommand]
    private void OpenCustomer(CustomerSummary? customer)
    {
        if (customer != null) navigator.ShowStatement(customer.Id);
    }

    [RelayCommand]
    private void GoToCustomers() => navigator.ShowCustomers();
}
