using System.Windows.Controls;
using System.Windows.Input;
using Amanah.App.ViewModels;
using Amanah.Core.Services;

namespace Amanah.App.Views;

public partial class DashboardView : UserControl
{
    public DashboardView() => InitializeComponent();

    private void OverdueGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is DashboardViewModel vm && OverdueGrid.SelectedItem is CustomerSummary c)
            vm.OpenCustomerCommand.Execute(c);
    }
}
