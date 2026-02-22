using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Input;
using TeleCity.WPF.ViewModels;

namespace TeleCity.WPF.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _vm;

    public LoginWindow(LoginViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        vm.LoginSucceeded += OnLoginSucceeded;
        Loaded += (_, _) => UsernameBox.Focus();
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) PerformLogin();
    }

    private void OnLoginClick(object sender, RoutedEventArgs e) => PerformLogin();

    private void PerformLogin()
    {
        _vm.PasswordInput = PwBox.Password;
        if (_vm.LoginCommand.CanExecute(null))
            _vm.LoginCommand.Execute(null);
    }

    private void OnLoginSucceeded()
    {
        // Hide this window instead of closing it - allows re-showing if needed
        Hide();
        // Create a new MainWindow instance (not from DI, to avoid reuse issues)
        var mainWin = new MainWindow();
        mainWin.Closed += (_, _) => 
        {
            // When MainWindow is closed, show login again
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                // Clear user session
                App.Session.CurrentUser = null;
                
                // Show a new login window
                var newLogin = new LoginWindow(App.Services.GetRequiredService<LoginViewModel>());
                newLogin.Show();
            });
        };
        mainWin.Show();
    }
}
