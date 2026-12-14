using System.Collections.ObjectModel;
using Amanah.App.Services;
using Amanah.Core.Domain;
using Amanah.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Amanah.App.ViewModels;

/// <summary>الزبائن: بحث وإضافة وتعديل وحذف (FR-01، FR-02).</summary>
public sealed partial class CustomersViewModel(
    CustomerService customers,
    INavigator navigator,
    IDialogService dialogs) : PageViewModel(dialogs)
{
    public override string Title => "الزبائن";

    public ObservableCollection<CustomerSummary> Customers { get; } = new();

    [ObservableProperty] private string _searchText = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCommand), nameof(DeleteCommand), nameof(OpenStatementCommand))]
    private CustomerSummary? _selectedCustomer;

    [ObservableProperty] private string _resultText = "";

    // نموذج الإضافة / التعديل
    [ObservableProperty] private bool _isFormOpen;
    [ObservableProperty] private string _formTitle = "";
    [ObservableProperty] private int? _editingId;
    [ObservableProperty] private string _formName = "";
    [ObservableProperty] private string _formPhone = "";
    [ObservableProperty] private string _formNotes = "";
    [ObservableProperty] private string _formError = "";

    public override void Load() => Search();

    partial void OnSearchTextChanged(string value) => Search();

    private async void Search()
    {
        await TryAsync(() =>
        {
            var selectedId = SelectedCustomer?.Id;
            var list = customers.Search(SearchText);
            Customers.Clear();
            foreach (var c in list) Customers.Add(c);
            SelectedCustomer = Customers.FirstOrDefault(c => c.Id == selectedId);

            var total = list.Where(c => c.Balance > 0).Sum(c => c.Balance);
            ResultText = list.Count == 0
                ? (string.IsNullOrWhiteSpace(SearchText) ? "لا يوجد زبائن بعد. أضف أول زبون." : "لا نتائج مطابقة.")
                : $"{list.Count} زبون · مجموع المستحق {Money.Format(total)}";
        }, "البحث عن الزبائن");
    }

    [RelayCommand]
    private void New()
    {
        EditingId = null;
        FormTitle = "زبون جديد";
        FormName = FormPhone = FormNotes = FormError = "";
        IsFormOpen = true;
    }

    private bool HasSelection => SelectedCustomer != null;

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Edit()
    {
        if (SelectedCustomer is not { } c) return;
        EditingId = c.Id;
        FormTitle = "تعديل زبون";
        FormName = c.Name;
        FormPhone = c.Phone ?? "";
        FormNotes = c.Notes ?? "";
        FormError = "";
        IsFormOpen = true;
    }

    [RelayCommand]
    private async Task Save()
    {
        FormError = "";
        if (string.IsNullOrWhiteSpace(FormName))
        {
            FormError = "اكتب اسم الزبون.";
            return;
        }

        int? savedId = EditingId;
        var ok = await TryAsync(() =>
        {
            if (EditingId is { } id)
                customers.Update(id, FormName, FormPhone, FormNotes);
            else
                savedId = customers.Add(FormName, FormPhone, FormNotes).Id;
        }, "حفظ الزبون");

        if (!ok) return;
        IsFormOpen = false;
        Search();
        SelectedCustomer = Customers.FirstOrDefault(c => c.Id == savedId);
    }

    [RelayCommand]
    private void Cancel()
    {
        IsFormOpen = false;
        FormError = "";
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task Delete()
    {
        if (SelectedCustomer is not { } c) return;

        // FR-02: لا نسأل أصلاً إن كان عليه رصيد؛ الخدمة ترفض وتشرح السبب.
        if (c.Balance != 0)
        {
            await Dialogs.ErrorAsync($"لا يمكن حذف «{c.Name}» لأن رصيده {c.BalanceText} وليس صفراً.");
            return;
        }

        if (!await Dialogs.ConfirmAsync("حذف زبون",
                $"هل تريد حذف «{c.Name}» وكل حركاته؟ لا يمكن التراجع عن ذلك.", "حذف"))
            return;

        if (await TryAsync(() => customers.Delete(c.Id), "حذف الزبون"))
        {
            IsFormOpen = false;
            Search();
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void OpenStatement()
    {
        if (SelectedCustomer is { } c) navigator.ShowStatement(c.Id);
    }

    [RelayCommand]
    private void OpenCustomer(CustomerSummary? customer)
    {
        if (customer != null) navigator.ShowStatement(customer.Id);
    }
}
