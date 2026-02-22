using System.Windows;
using TeleCity.WPF.ViewModels;

namespace TeleCity.WPF.Views;

public partial class FirstRunWindow : Window
{
    private readonly FirstRunViewModel _vm;

    /// <summary>Username entered in the wizard. Read by App.xaml.cs after ShowDialog() == true.</summary>
    public string CapturedUsername { get; private set; } = string.Empty;

    /// <summary>Plain-text password entered in the wizard. Read once by App.xaml.cs then discarded.</summary>
    public string CapturedPassword { get; private set; } = string.Empty;

    public FirstRunWindow(FirstRunViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        vm.SetupCompleted += () =>
        {
            // Capture credentials into window properties before closing so
            // App.xaml.cs can create the owner account in the production DB.
            CapturedUsername = _vm.OwnerUsername.Trim();
            CapturedPassword = _vm.OwnerPasswordInput;
            DialogResult = true;
            Close();
        };
    }

    private async void OnFinishClick(object sender, RoutedEventArgs e)
    {
        _vm.OwnerPasswordInput   = PwBox.Password;
        _vm.OwnerPasswordConfirm = PwConfirmBox.Password;
        await _vm.FinishAsync();
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
