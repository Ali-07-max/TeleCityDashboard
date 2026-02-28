using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Enums;
using TeleCity.WPF.Services;

namespace TeleCity.WPF.ViewModels;

public partial class UsersViewModel : ObservableObject, IAsyncLoadable
{
    private readonly IUserService  _userService;
    private readonly IAuditService _audit;
    private readonly SessionContext _session;

    [ObservableProperty] private ObservableCollection<TeleCity.Domain.Entities.User> _users = new();
    [ObservableProperty] private string _newUsername   = string.Empty;
    [ObservableProperty] private string _newRole       = "Staff";
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool   _isBusy;

    /// <summary>Set from code-behind (PasswordBox).</summary>
    public string NewPasswordInput { get; set; } = string.Empty;
    public List<string> Roles => new() { "Staff", "Owner" };

    public UsersViewModel(IUserService userService, IAuditService audit, SessionContext session)
    {
        _userService = userService;
        _audit       = audit;
        _session     = session;
    }

    public async Task LoadAsync() => await LoadUsersAsync();

    [RelayCommand]
    private async Task LoadUsersAsync()
    {
        IsBusy = true;
        try
        {
            var all = await _userService.GetAllUsersAsync();
            Users = new ObservableCollection<TeleCity.Domain.Entities.User>(all);
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task CreateUserAsync()
    {
        if (string.IsNullOrWhiteSpace(NewUsername))    { StatusMessage = "Benutzername erforderlich."; return; }
        if (string.IsNullOrWhiteSpace(NewPasswordInput)) { StatusMessage = "Passwort erforderlich."; return; }

        IsBusy = true;
        try
        {
            var role = NewRole == "Owner" ? UserRole.Owner : UserRole.Staff;
            var user = await _userService.CreateUserAsync(NewUsername.Trim(), NewPasswordInput, role, _session.CurrentUserId);
            await _audit.LogAsync(_session.CurrentUserId, _session.CurrentRole,
                AuditActionType.UserCreated, "User", user.UserId.ToString(), null, null,
                new { Username = NewUsername, Role = NewRole });

            NewUsername       = string.Empty;
            NewPasswordInput  = string.Empty;
            await LoadUsersAsync();
            StatusMessage = $"✅ Benutzer '{user.Username}' angelegt.";

            // Record local change to prevent self-triggered refresh (multi-PC sync)
            App.MainWindowInstance?.RecordLocalChange();
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ToggleActiveAsync(TeleCity.Domain.Entities.User? user)
    {
        if (user == null) return;
        if (user.UserId == _session.CurrentUserId)
        {
            StatusMessage = "❌ Sie können sich nicht selbst deaktivieren.";
            return;
        }
        IsBusy = true;
        try
        {
            await _userService.UpdateUserAsync(user.UserId, null, null, !user.IsActive, _session.CurrentUserId);
            await _audit.LogAsync(_session.CurrentUserId, _session.CurrentRole,
                AuditActionType.UserUpdated, "User", user.UserId.ToString());
            await LoadUsersAsync();
            StatusMessage = $"✅ Benutzer '{user.Username}' {(!user.IsActive ? "aktiviert" : "deaktiviert")}.";

            // Record local change to prevent self-triggered refresh (multi-PC sync)
            App.MainWindowInstance?.RecordLocalChange();
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ResetPasswordAsync(TeleCity.Domain.Entities.User? user)
    {
        if (user == null || string.IsNullOrWhiteSpace(NewPasswordInput)) return;
        IsBusy = true;
        try
        {
            await _userService.UpdateUserAsync(user.UserId, null, NewPasswordInput, null, _session.CurrentUserId);
            await _audit.LogAsync(_session.CurrentUserId, _session.CurrentRole,
                AuditActionType.UserUpdated, "User", user.UserId.ToString(), null, null,
                new { Action = "PasswordReset", UserId = user.UserId });
            NewPasswordInput = string.Empty;
            StatusMessage = $"✅ Passwort für '{user.Username}' geändert.";

            // Record local change to prevent self-triggered refresh (multi-PC sync)
            App.MainWindowInstance?.RecordLocalChange();
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }
}
