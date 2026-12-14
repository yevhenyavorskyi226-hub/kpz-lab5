using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kpz.Lab5.Desktop.Services;

namespace Kpz.Lab5.Desktop.ViewModels;

/// <summary>Екран входу: відкриває сторінку Keycloak у системному браузері й чекає на повернення.</summary>
public sealed partial class LoginViewModel(IAuthService auth, AppSettings settings) : ViewModelBase
{
    public string ApiAddress => settings.ApiBaseUrl.ToString();
    public string AuthorityAddress => settings.Authority.ToString();

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    /// <summary>Вхід виконано — головне вікно будує сторінки відповідно до ролей.</summary>
    public event Action? LoggedIn;

    // IncludeCancelCommand генерує LoginCancelCommand: очікування браузера можна перервати.
    [RelayCommand(IncludeCancelCommand = true)]
    private async Task LoginAsync(CancellationToken ct)
    {
        ErrorMessage = null;
        try
        {
            await auth.LoginAsync(ct);
            LoggedIn?.Invoke();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            ErrorMessage = "Вхід скасовано.";
        }
        catch (Exception ex)
        {
            ErrorMessage = ErrorText.From(ex);
        }
    }
}
