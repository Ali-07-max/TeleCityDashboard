using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Enums;
using TeleCity.WPF.Services;
using TeleCity.WPF.Views;

namespace TeleCity.WPF.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly IUserService _userService;
    private readonly IAuditService _auditService;
    private readonly SessionContext _session;

    [ObservableProperty] private string _username = string.Empty;
    [ObservableProperty] private string _errorMessage = string.Empty;
    [ObservableProperty] private bool _isBusy;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    // PasswordBox can't bind (security) — set from code-behind
    public string PasswordInput { private get; set; } = string.Empty;

    public event Action? LoginSucceeded;

    public LoginViewModel(IUserService userService, IAuditService auditService, SessionContext session)
    {
        _userService  = userService;
        _auditService = auditService;
        _session      = session;
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(Username))
        {
            ErrorMessage = "Bitte Benutzernamen eingeben.";
            OnPropertyChanged(nameof(HasError));
            return;
        }
        if (string.IsNullOrWhiteSpace(PasswordInput))
        {
            ErrorMessage = "Bitte Passwort eingeben.";
            OnPropertyChanged(nameof(HasError));
            return;
        }

        IsBusy = true;
        try
        {
            var user = await _userService.AuthenticateAsync(Username.Trim(), PasswordInput);
            if (user == null)
            {
                ErrorMessage = "Ungültiger Benutzername oder Passwort.";
                OnPropertyChanged(nameof(HasError));
                return;
            }

            _session.CurrentUser = user;

            await _auditService.LogAsync(user.UserId, user.Role.ToString(),
                AuditActionType.Login, "Session", null, null, null,
                new { Machine = Environment.MachineName, Time = DateTime.UtcNow });

            LoginSucceeded?.Invoke();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Fehler bei der Anmeldung: {ex.Message}";
            OnPropertyChanged(nameof(HasError));
        }
        finally
        {
            IsBusy = false;
        }
    }
}
