using Amanah.App.Services;
using Amanah.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Amanah.App.ViewModels;

/// <summary>عنصر في القائمة الجانبية.</summary>
public sealed record NavItem(string Key, string Title, Wpf.Ui.Controls.SymbolRegular Icon);

/// <summary>النافذة الرئيسية: القائمة الجانبية والصفحة الحالية.</summary>
public sealed partial class MainViewModel : ObservableObject, INavigator
{
    private readonly CustomerService _customers;
    private readonly TransactionService _transactions;
    private readonly ReportService _reports;
    private readonly ReminderService _reminders;
    private readonly SettingsService _settings;
    private readonly BackupService _backups;
    private readonly IDialogService _dialogs;
    private bool _navigating;

    public IReadOnlyList<NavItem> NavItems { get; } =
    [
        new("dashboard", "الملخّص", Wpf.Ui.Controls.SymbolRegular.Home24),
        new("customers", "الزبائن", Wpf.Ui.Controls.SymbolRegular.People24),
        new("settings", "الإعدادات", Wpf.Ui.Controls.SymbolRegular.Settings24),
    ];

    [ObservableProperty] private NavItem? _selectedNav;
    [ObservableProperty] private PageViewModel? _currentPage;

    public MainViewModel(CustomerService customers, TransactionService transactions, ReportService reports,
        ReminderService reminders, SettingsService settings, BackupService backups, IDialogService dialogs)
    {
        _customers = customers;
        _transactions = transactions;
        _reports = reports;
        _reminders = reminders;
        _settings = settings;
        _backups = backups;
        _dialogs = dialogs;
    }

    partial void OnSelectedNavChanged(NavItem? value)
    {
        if (_navigating || value == null) return;
        switch (value.Key)
        {
            case "dashboard": ShowDashboard(); break;
            case "customers": ShowCustomers(); break;
            case "settings": ShowSettings(); break;
        }
    }

    public void ShowDashboard() =>
        Go("dashboard", new DashboardViewModel(_transactions, _settings, this, _dialogs));

    public void ShowCustomers() =>
        Go("customers", new CustomersViewModel(_customers, this, _dialogs));

    public void ShowStatement(int customerId) =>
        Go("customers", new CustomerStatementViewModel(customerId, _customers, _transactions, _reports,
            _reminders, _settings, this, _dialogs));

    public void ShowSettings() =>
        Go("settings", new SettingsViewModel(_settings, _backups, _dialogs));

    private void Go(string navKey, PageViewModel page)
    {
        _navigating = true;
        SelectedNav = NavItems.First(n => n.Key == navKey);
        _navigating = false;

        CurrentPage = page;
        page.Load();
    }
}
