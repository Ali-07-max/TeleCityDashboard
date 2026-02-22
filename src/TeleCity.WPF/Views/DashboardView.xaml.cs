using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using TeleCity.WPF.Views;

namespace TeleCity.WPF.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
    }

    private void OnQuickEntry(object sender, RoutedEventArgs e) =>
        NavigateToPage("QuickEntry");

    private void OnDebts(object sender, RoutedEventArgs e) =>
        NavigateToPage("Debts");

    private void OnFunds(object sender, RoutedEventArgs e) =>
        NavigateToPage("Funds");

    private void NavigateToPage(string page)
    {
        // Use the stored MainWindow instance instead of resolving from DI
        // (resolving from DI creates a new transient instance, not the visible window)
        App.MainWindowInstance?.NavigateToPage(page);
    }
}
