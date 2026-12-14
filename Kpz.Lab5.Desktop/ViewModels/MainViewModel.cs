using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Kpz.Lab5.Desktop.Services;

namespace Kpz.Lab5.Desktop.ViewModels;

/// <summary>
/// Головне вікно: вхід, навігація між сторінками (SelectedPage + DataTemplate) і вихід.
/// Сторінки створюються заново після кожного входу, бо їхній вміст залежить від ролі.
/// </summary>
public sealed partial class MainViewModel : ViewModelBase, IRecipient<OpenRequestMessage>
{
    private readonly IAuthService _auth;
    private readonly Func<ClientsViewModel> _clientsFactory;
    private readonly Func<RequestsViewModel> _requestsFactory;

    public MainViewModel(
        UserSession session, IAuthService auth, LoginViewModel login,
        Func<ClientsViewModel> clientsFactory, Func<RequestsViewModel> requestsFactory, IMessenger messenger)
    {
        Session = session;
        _auth = auth;
        Login = login;
        _clientsFactory = clientsFactory;
        _requestsFactory = requestsFactory;

        login.LoggedIn += BuildPages;
        session.PropertyChanged += OnSessionChanged;
        messenger.Register(this);
        CurrentContent = login;
    }

    public UserSession Session { get; }
    public LoginViewModel Login { get; }
    public ObservableCollection<PageViewModel> Pages { get; } = [];

    /// <summary>Екран входу або активна сторінка.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLoginVisible))]
    public partial object CurrentContent { get; private set; }

    public bool IsLoginVisible => CurrentContent == Login;

    [ObservableProperty]
    public partial PageViewModel? SelectedPage { get; set; }

    /// <summary>Завантаження щойно відкритої сторінки (для тестів).</summary>
    public Task ActivationTask { get; private set; } = Task.CompletedTask;

    private void BuildPages()
    {
        Pages.Clear();
        var requests = _requestsFactory();
        Pages.Add(requests);
        if (Session.CanDispatch)
            Pages.Add(_clientsFactory()); // API дозволяє клієнтів лише диспетчеру й адміністратору
        SelectedPage = requests;
    }

    partial void OnSelectedPageChanged(PageViewModel? oldValue, PageViewModel? newValue)
    {
        // null приходить під час виходу (сторінки очищено) — показ входу робить ShowLogin.
        if (newValue is null)
            return;
        if (oldValue is not null)
            oldValue.IsActive = false;
        newValue.IsActive = true;
        CurrentContent = newValue;
        ActivationTask = newValue.ActivateAsync();
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        await _auth.LogoutAsync();
        ShowLogin();
    }

    // Сесію могло бути завершено й без кнопки (не вдалося оновити маркер).
    private void OnSessionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(UserSession.IsAuthenticated) && !Session.IsAuthenticated && CurrentContent != Login)
            ShowLogin();
    }

    private void ShowLogin()
    {
        foreach (var page in Pages)
            page.IsActive = false;
        SelectedPage = null;
        Pages.Clear();
        CurrentContent = Login;
    }

    public void Receive(OpenRequestMessage message)
    {
        if (Pages.OfType<RequestsViewModel>().FirstOrDefault() is not { } requests)
            return;
        SelectedPage = requests;
        ActivationTask = requests.OpenAsync(message.RequestId);
    }
}
