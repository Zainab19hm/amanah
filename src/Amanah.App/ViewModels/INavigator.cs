namespace Amanah.App.ViewModels;

/// <summary>التنقل بين الصفحات، تنفّذه MainViewModel.</summary>
public interface INavigator
{
    void ShowDashboard();
    void ShowCustomers();
    void ShowStatement(int customerId);
    void ShowSettings();
}
