using TeleCity.Domain.Enums;

namespace TeleCity.WPF.Services;

/// <summary>In-memory session state for the currently logged-in user.</summary>
public class SessionContext
{
    public TeleCity.Domain.Entities.User? CurrentUser { get; set; }
    public bool DatabaseCorrupted { get; set; }
    public string DbPath { get; set; } = string.Empty;
    public string BackupFolder { get; set; } = string.Empty;
    public bool IsOwner => CurrentUser?.Role == UserRole.Owner;

    public int CurrentUserId => CurrentUser?.UserId ?? 0;
    public string CurrentRole => CurrentUser?.Role.ToString() ?? string.Empty;

    /// <summary>
    /// Timestamp of the last data refresh (to avoid self-triggered refreshes).
    /// </summary>
    public DateTime LastRefresh { get; set; } = DateTime.MinValue;

    /// <summary>
    /// Folder containing the database file.
    /// </summary>
    public string DatabaseFolder => string.IsNullOrEmpty(DbPath) 
        ? string.Empty 
        : System.IO.Path.GetDirectoryName(DbPath) ?? string.Empty;
}

/// <summary>ViewModels that need async loading on navigation implement this.</summary>
public interface IAsyncLoadable
{
    Task LoadAsync();
}
