using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using TeleCity.WPF.ViewModels;

namespace TeleCity.WPF.Views;

public partial class QuickEntryView : UserControl
{
    public QuickEntryView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Subscribe to SaveSucceeded event to navigate back to Dashboard after saving
        if (DataContext is QuickEntryViewModel vm)
        {
            vm.SaveSucceeded += OnSaveSucceeded;
        }
    }

    private void OnSaveSucceeded()
    {
        // Navigate back to Dashboard after successful save
        Dispatcher.BeginInvoke(() =>
        {
            NavigateToPage("Dashboard");
        });
    }

    private void NavigateToPage(string page)
    {
        // Use App.Services to get the MainWindow directly
        var mainWindow = App.Services.GetRequiredService<MainWindow>();
        mainWindow.NavigateToPage(page);
    }
}
