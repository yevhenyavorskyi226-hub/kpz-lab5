using CommunityToolkit.Mvvm.ComponentModel;

namespace Kpz.Lab5.Desktop.Services;

/// <summary>Поточний користувач і його ролі (з маркера доступу Keycloak).</summary>
public interface IUserSession
{
    bool IsAuthenticated { get; }
    string UserName { get; }
    string DisplayName { get; }

    /// <summary>Диспетчер або адміністратор: клієнти, створення й планування заявок.</summary>
    bool CanDispatch { get; }

    /// <summary>Лише адміністратор видаляє клієнтів.</summary>
    bool IsAdmin { get; }

    /// <summary>Майстер (або адміністратор) фіксує роботи й матеріали.</summary>
    bool CanRecordWork { get; }

    string RoleTitle { get; }
}

public sealed class UserSession : ObservableObject, IUserSession
{
    public const string Admin = "admin";
    public const string Dispatcher = "dispatcher";
    public const string Technician = "technician";

    private IReadOnlyCollection<string> _roles = [];

    public string UserName { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;

    public bool IsAuthenticated => UserName.Length > 0;
    public bool IsAdmin => _roles.Contains(Admin);
    public bool CanDispatch => IsAdmin || _roles.Contains(Dispatcher);
    public bool CanRecordWork => IsAdmin || _roles.Contains(Technician);

    public string RoleTitle => IsAdmin ? "адміністратор" : CanDispatch ? "диспетчер" : CanRecordWork ? "майстер" : "без ролі";

    public void SignIn(string userName, string? displayName, IReadOnlyCollection<string> roles)
    {
        UserName = userName;
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? userName : displayName;
        _roles = roles;
        NotifyAll();
    }

    public void SignOut()
    {
        UserName = DisplayName = string.Empty;
        _roles = [];
        NotifyAll();
    }

    private void NotifyAll()
    {
        foreach (var name in new[] { nameof(UserName), nameof(DisplayName), nameof(IsAuthenticated),
                     nameof(IsAdmin), nameof(CanDispatch), nameof(CanRecordWork), nameof(RoleTitle) })
            OnPropertyChanged(name);
    }
}
