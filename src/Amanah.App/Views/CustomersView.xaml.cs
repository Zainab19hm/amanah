using System.Windows.Controls;
using System.Windows.Input;
using Amanah.App.ViewModels;
using Amanah.Core.Services;

namespace Amanah.App.Views;

public partial class CustomersView : UserControl
{
    public CustomersView() => InitializeComponent();

    private void CustomersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is CustomersViewModel vm && CustomersGrid.SelectedItem is CustomerSummary c)
            vm.OpenCustomerCommand.Execute(c);
    }
}
