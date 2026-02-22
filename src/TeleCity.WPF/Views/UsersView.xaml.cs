using System.Windows;
using System.Windows.Controls;
using TeleCity.WPF.ViewModels;

namespace TeleCity.WPF.Views;

public partial class UsersView : UserControl
{
    public UsersView()
    {
        InitializeComponent();
    }

    private void OnCreateUserClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is UsersViewModel vm)
        {
            vm.NewPasswordInput = NewPwBox.Password;
            if (vm.CreateUserCommand.CanExecute(null))
                vm.CreateUserCommand.Execute(null);
            NewPwBox.Clear();
        }
    }

    private void OnResetPasswordClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is TeleCity.Domain.Entities.User user
            && DataContext is UsersViewModel vm)
        {
            var dialog = new InputDialog($"Passwort zurücksetzen für '{user.Username}'");
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.Result))
            {
                vm.NewPasswordInput = dialog.Result;
                if (vm.ResetPasswordCommand.CanExecute(user))
                    vm.ResetPasswordCommand.Execute(user);
            }
        }
    }
}

/// <summary>Simple password input dialog used for resetting user passwords.</summary>
public class InputDialog : Window
{
    private readonly PasswordBox _pwBox = new()
    {
        FontSize  = 13,
        Padding   = new Thickness(8, 6, 8, 6),
        Margin    = new Thickness(0, 0, 0, 12)
    };

    public string Result { get; private set; } = string.Empty;

    public InputDialog(string label)
    {
        Title  = "Passwort eingeben";
        Width  = 360;
        SizeToContent = SizeToContent.Height;
        ResizeMode    = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var sp = new StackPanel { Margin = new Thickness(16) };
        sp.Children.Add(new TextBlock
        {
            Text     = label,
            FontSize = 13,
            Margin   = new Thickness(0, 0, 0, 8)
        });
        sp.Children.Add(_pwBox);

        var btnPanel = new StackPanel
        {
            Orientation         = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var ok = new Button { Content = "OK", Width = 80, Height = 30, Margin = new Thickness(0, 0, 8, 0) };
        ok.Click += (_, _) => { Result = _pwBox.Password; DialogResult = true; };

        var cancel = new Button { Content = "Abbrechen", Width = 100, Height = 30 };
        cancel.Click += (_, _) => DialogResult = false;

        btnPanel.Children.Add(ok);
        btnPanel.Children.Add(cancel);
        sp.Children.Add(btnPanel);

        Content = sp;
        Loaded  += (_, _) => _pwBox.Focus();
    }
}
