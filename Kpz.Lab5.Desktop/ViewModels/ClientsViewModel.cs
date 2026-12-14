using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Kpz.Lab5.Desktop.Mapping;
using Kpz.Lab5.Desktop.Models;
using Kpz.Lab5.Desktop.Services;
using Kpz.Lab5.Desktop.ViewModels.Dialogs;

namespace Kpz.Lab5.Desktop.ViewModels;

/// <summary>
/// Екран «Клієнти»: сторінка клієнтів із сервера (пошук, сортування, пагінація), картка клієнта
/// з формою редагування та залежні сутності — адреси й заявки клієнта.
/// </summary>
public sealed partial class ClientsViewModel : PageViewModel
{
    public const int PageSize = 50;

    private readonly IClientService _clients;
    private readonly IRequestService _requests;
    private readonly IReferenceService _reference;
    private readonly ClientMapper _mapper;
    private readonly RequestMapper _requestMapper;
    private readonly IDialogService _dialogs;
    private readonly IUserSession _session;
    private readonly IMessenger _messenger;

    private ClientDto? _current;
    private CancellationTokenSource? _detailsCts;

    public ClientsViewModel(
        IClientService clients, IRequestService requests, IReferenceService reference,
        ClientMapper mapper, RequestMapper requestMapper,
        IDialogService dialogs, IUserSession session, IMessenger messenger)
    {
        _clients = clients;
        _requests = requests;
        _reference = reference;
        _mapper = mapper;
        _requestMapper = requestMapper;
        _dialogs = dialogs;
        _session = session;
        _messenger = messenger;
        SortField = SortFields[0];
    }

    public override string Title => "Клієнти";

    public ObservableCollection<ClientItemViewModel> Clients { get; } = [];
    public ObservableCollection<AddressDto> Addresses { get; } = [];
    public ObservableCollection<RequestItemViewModel> ClientRequests { get; } = [];

    public IReadOnlyList<Option<string>> SortFields { get; } =
    [
        new("fullName", "За ПІБ"),
        new("phone", "За телефоном"),
        new("id", "За датою реєстрації"),
    ];

    /// <summary>Видаляти клієнтів може лише адміністратор (політика AdminOnly в API).</summary>
    public bool CanDeleteClients => _session.IsAdmin;

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Option<string> SortField { get; set; }

    [ObservableProperty]
    public partial bool SortDescending { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageText))]
    [NotifyCanExecuteChangedFor(nameof(NextPageCommand), nameof(PreviousPageCommand))]
    public partial int Page { get; set; } = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageText))]
    [NotifyCanExecuteChangedFor(nameof(NextPageCommand))]
    public partial int TotalPages { get; set; } = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageText), nameof(IsEmpty))]
    public partial int TotalCount { get; set; }

    public string PageText => $"Сторінка {Page} з {TotalPages} · знайдено {TotalCount}";

    /// <summary>Порожній результат після завантаження (а не до нього).</summary>
    public bool IsEmpty => TotalCount == 0 && HasLoaded;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial bool HasLoaded { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoadCommand), nameof(SearchCommand), nameof(NextPageCommand),
        nameof(PreviousPageCommand), nameof(SaveCommand), nameof(DeleteCommand),
        nameof(AddAddressCommand), nameof(CreateRequestCommand))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial bool IsLoadingDetails { get; set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    [ObservableProperty]
    public partial string? StatusMessage { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditorTitle))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    public partial ClientItemViewModel? SelectedClient { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEditor), nameof(EditorTitle))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(AddAddressCommand), nameof(CreateRequestCommand))]
    public partial ClientEditModel? Editor { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditorTitle))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand), nameof(AddAddressCommand), nameof(CreateRequestCommand))]
    public partial bool IsNew { get; set; }

    public bool HasEditor => Editor is not null;

    public string EditorTitle => IsNew ? "Новий клієнт" : SelectedClient?.FullName ?? "Клієнта не вибрано";

    /// <summary>Завдання завантаження картки (для тестів і очікування в UI-тестах).</summary>
    public Task DetailsTask { get; private set; } = Task.CompletedTask;

    public override Task ActivateAsync() => HasLoaded ? Task.CompletedTask : LoadCommand.ExecuteAsync(null);

    // ---- Список ----

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var page = await _clients.GetPageAsync(new ClientQuery(
                Search: string.IsNullOrWhiteSpace(SearchText) ? null : SearchText.Trim(),
                SortBy: SortField.Value,
                SortDir: SortDescending ? SortDirection.Desc : SortDirection.Asc,
                Page: Page, PageSize: PageSize));

            // Колекцію змінюємо лише після успішної відповіді: у разі помилки лишаються попередні дані.
            // Вибір зберігається, якщо запис є на новій сторінці (картка не перечитується); інакше
            // картку закриваємо. Проміжні null від DataGrid під час перезаповнення ігноруються.
            var selectedId = SelectedClient?.Id;
            WithoutDetailsReload(() =>
            {
                Clients.Clear();
                foreach (var dto in page.Items)
                    Clients.Add(_mapper.ToItem(dto));
                SelectedClient = Clients.FirstOrDefault(c => c.Id == selectedId);
            });
            if (SelectedClient is null && selectedId is not null && !IsNew)
            {
                _detailsCts?.Cancel();
                ClearDetails();
            }

            TotalCount = page.TotalCount;
            TotalPages = page.TotalPages;
            HasLoaded = true;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не вдалося завантажити клієнтів. {ErrorText.From(ex)}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task SearchAsync()
    {
        Page = 1;
        return LoadAsync();
    }

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private Task NextPageAsync()
    {
        Page++;
        return LoadAsync();
    }

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private Task PreviousPageAsync()
    {
        Page--;
        return LoadAsync();
    }

    private bool IsIdle() => !IsBusy;
    private bool CanGoNext() => !IsBusy && Page < TotalPages;
    private bool CanGoBack() => !IsBusy && Page > 1;

    // Зміна сортування одразу перезавантажує першу сторінку (якщо інша операція не триває).
    partial void OnSortFieldChanged(Option<string> value) => RequerySorted();
    partial void OnSortDescendingChanged(bool value) => RequerySorted();

    private void RequerySorted()
    {
        if (HasLoaded && SearchCommand.CanExecute(null))
            SearchCommand.Execute(null);
    }

    // ---- Картка клієнта ----

    partial void OnSelectedClientChanged(ClientItemViewModel? value)
    {
        if (_suppressDetails)
            return;

        _detailsCts?.Cancel();
        StatusMessage = null;
        if (value is null)
        {
            if (!IsNew)
                ClearDetails();
            return;
        }

        IsNew = false;
        _detailsCts = new CancellationTokenSource();
        DetailsTask = LoadDetailsAsync(value.Id, _detailsCts.Token);
    }

    private async Task LoadDetailsAsync(int clientId, CancellationToken ct)
    {
        IsLoadingDetails = true;
        ErrorMessage = null;
        try
        {
            // Клієнт і його заявки незалежні — запити йдуть паралельно.
            var clientTask = _clients.GetAsync(clientId, ct);
            var requestsTask = _requests.GetPageAsync(new RequestQuery(ClientId: clientId, PageSize: 20), ct);
            await Task.WhenAll(clientTask, requestsTask);
            ct.ThrowIfCancellationRequested();

            var client = clientTask.Result;
            _current = client;
            Editor = _mapper.ToEditModel(client);
            Replace(Addresses, client.Addresses);
            Replace(ClientRequests, requestsTask.Result.Items.Select(_requestMapper.ToItem));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Користувач уже вибрав інший рядок — результат застарів.
        }
        catch (Exception ex)
        {
            ClearDetails();
            ErrorMessage = $"Не вдалося відкрити картку клієнта. {ErrorText.From(ex)}";
        }
        finally
        {
            if (!ct.IsCancellationRequested)
                IsLoadingDetails = false;
        }
    }

    [RelayCommand]
    private void NewClient()
    {
        IsNew = true;
        SelectedClient = null;
        ClearDetails();
        Editor = new ClientEditModel();
        StatusMessage = null;
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (Editor is not { } editor || !editor.Validate())
            return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            if (IsNew)
            {
                var created = await _clients.CreateAsync(_mapper.ToCreateRequest(editor));
                var item = _mapper.ToItem(created);
                Clients.Insert(0, item);
                TotalCount++;
                IsNew = false;
                SelectedClient = item; // відкриває картку щойно створеного клієнта
                StatusMessage = $"Клієнта «{created.FullName}» створено.";
            }
            else if (SelectedClient is { } selected)
            {
                var request = _mapper.ToUpdateRequest(editor);
                await _clients.UpdateAsync(selected.Id, request);
                _mapper.ApplyTo(request, selected); // рядок таблиці оновлюється через PropertyChanged
                editor.MarkClean();
                OnPropertyChanged(nameof(EditorTitle));
                StatusMessage = "Зміни збережено.";
            }
        }
        catch (Exception ex)
        {
            // Введені значення лишаються у формі — користувач може виправити й повторити.
            ErrorMessage = $"Не вдалося зберегти клієнта. {ErrorText.From(ex)}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanSave() => !IsBusy && Editor is { IsDirty: true } editor && editor.CheckIsValid();

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        if (SelectedClient is not { } client)
            return;

        var confirmed = await _dialogs.ConfirmAsync(
            "Видалення клієнта",
            $"Видалити клієнта «{client.FullName}» разом з адресами? Дію не можна скасувати.",
            "Видалити", isDanger: true);
        if (!confirmed)
            return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await _clients.DeleteAsync(client.Id);
            Clients.Remove(client);
            TotalCount--;
            SelectedClient = null;
            ClearDetails();
            StatusMessage = $"Клієнта «{client.FullName}» видалено.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не вдалося видалити клієнта. {ErrorText.From(ex)}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanDelete() => !IsBusy && !IsNew && SelectedClient is not null && CanDeleteClients;

    // ---- Залежні сутності ----

    [RelayCommand(CanExecute = nameof(HasSavedClient))]
    private async Task AddAddressAsync()
    {
        if (_current is not { } client || SelectedClient is not { } item)
            return;

        var dto = await _dialogs.ShowAsync(new AddressDialogViewModel(client.FullName, _mapper));
        if (dto is null)
            return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var address = await _clients.AddAddressAsync(client.Id, dto);
            Addresses.Add(address);
            _current = client with { Addresses = [.. client.Addresses, address] };
            item.AddressCount++;
            StatusMessage = "Адресу додано.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не вдалося додати адресу. {ErrorText.From(ex)}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(HasSavedClient))]
    private async Task CreateRequestAsync()
    {
        if (_current is not { } client || SelectedClient is not { } item)
            return;
        if (client.Addresses.Count == 0)
        {
            ErrorMessage = "Спершу додайте клієнту адресу виїзду.";
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var technicians = await _reference.GetActiveTechniciansAsync();
            var dto = await _dialogs.ShowAsync(new CreateRequestDialogViewModel(client, technicians, _requestMapper));
            if (dto is null)
                return;

            var created = await _requests.CreateAsync(dto);
            ClientRequests.Insert(0, _requestMapper.ToItem(created));
            item.RequestCount++;
            StatusMessage = $"Заявку №{created.Id} створено.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не вдалося створити заявку. {ErrorText.From(ex)}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool HasSavedClient() => !IsBusy && !IsNew && Editor is not null;

    [RelayCommand]
    private void OpenRequest(RequestItemViewModel? request)
    {
        if (request is not null)
            _messenger.Send(new OpenRequestMessage(request.Id));
    }

    // ---- Допоміжне ----

    private void ClearDetails()
    {
        _current = null;
        Editor = null;
        Addresses.Clear();
        ClientRequests.Clear();
        IsLoadingDetails = false;
    }

    /// <summary>Змінює колекцію чи вибір, не перечитуючи й не закриваючи картку.</summary>
    private void WithoutDetailsReload(Action action)
    {
        _suppressDetails = true;
        try
        {
            action();
        }
        finally
        {
            _suppressDetails = false;
        }
    }

    private bool _suppressDetails;

    partial void OnEditorChanged(ClientEditModel? oldValue, ClientEditModel? newValue)
    {
        if (oldValue is not null)
        {
            oldValue.PropertyChanged -= OnEditorPropertyChanged;
            oldValue.ErrorsChanged -= OnEditorErrorsChanged;
        }
        if (newValue is not null)
        {
            newValue.PropertyChanged += OnEditorPropertyChanged;
            newValue.ErrorsChanged += OnEditorErrorsChanged;
        }
    }

    private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e) => SaveCommand.NotifyCanExecuteChanged();
    private void OnEditorErrorsChanged(object? sender, DataErrorsChangedEventArgs e) => SaveCommand.NotifyCanExecuteChanged();

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
            target.Add(item);
    }
}
