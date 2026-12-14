using System.Windows;
using System.Windows.Controls;

namespace Amanah.App.Views;

public partial class CustomerStatementView : UserControl
{
    public CustomerStatementView()
    {
        InitializeComponent();
        // المؤشر في حقل المبلغ مباشرة، لتسجيل حركة بسرعة.
        Loaded += (_, _) => AmountBox.Focus();
    }
}
