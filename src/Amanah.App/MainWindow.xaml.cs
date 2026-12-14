using Amanah.App.ViewModels;
using Wpf.Ui.Controls;

namespace Amanah.App;

public partial class MainWindow : FluentWindow
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
