using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kpz.Lab5.Desktop.Mapping;
using Kpz.Lab5.Desktop.Models;
using Kpz.Lab5.Desktop.Services;

namespace Kpz.Lab5.Desktop.ViewModels;

/// <summary>
/// Екран «Заявки»: сторінка заявок із серверними фільтром за статусом, пошуком в описі,
/// сортуванням і пагінацією (у базі десятки тисяч заявок) та картка вибраної заявки.
/// Майстер отримує від API лише власні заявки.
/// </summary>
public sealed partial class RequestsViewModel : PageViewModel
{
    public const int PageSize = 50;

    private readonly IRequestService _requests;
    private readonly RequestMapper _mapper;
    private readonly IUserSession _session;
    private CancellationTokenSource? _detailsCts;
    private bool _suppressDetails;

    public RequestsViewModel(IRequestService requests, RequestMapper mapper, RequestDetailsViewModel details, IUserSession session)
    {
        _requests = requests;
        _mapper = mapper;
        _session = session;
        Details = details;
        Details.RequestChanged += OnRequestChanged;
        Details.RequestDeleted += OnRequestDeleted;
        StatusFilter = StatusFilters[0];
        SortField = SortFields[0];
    }

    public override string Title => _session.CanDispatch ? "Заявки" : "Мої заявки";

    public RequestDetailsViewModel Details { get; }

    public ObservableCollection<RequestItemViewModel> Requests { get; } = [];

    public IReadOnlyList<Option<RequestStatus?>> StatusFilters => RequestOptions.StatusFilters;
    public IReadOnlyList<Option<string>> SortFields => RequestOptions.SortFields;

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Option<RequestStatus?> StatusFilter { get; set; }

    [ObservableProperty]
    public partial Option<string> SortField { get; set; }

    [ObservableProperty]
    public partial bool SortDescending { get; set; } = true;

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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial bool HasLoaded { get; set; }

    public string PageText => $"Сторінка {Page} з {TotalPages} · знайдено {TotalCount}";
    public bool IsEmpty => HasLoaded && TotalCount == 0;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoadCommand), nameof(SearchCommand), nameof(NextPageCommand),
        nameof(PreviousPageCommand), nameof(ResetFiltersCommand))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    [ObservableProperty]
    public partial RequestItemViewModel? SelectedRequest { get; set; }

    /// <summary>Завдання завантаження картки (для тестів).</summary>
    public Task DetailsTask { get; private set; } = Task.CompletedTask;

    public override Task ActivateAsync() => HasLoaded ? Task.CompletedTask : LoadCommand.ExecuteAsync(null);

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var page = await _requests.GetPageAsync(BuildQuery());

            // Якщо вибрана заявка лишилась у результаті — вибір зберігається без повторного
            // завантаження картки; якщо зникла (фільтр, інша сторінка) — картка закривається.
            // Поки колекція перезаповнюється, DataGrid тимчасово скидає SelectedItem у null —
            // ці проміжні зміни не повинні закривати картку.
            var selectedId = SelectedRequest?.Id;
            WithoutDetailsReload(() =>
            {
                Requests.Clear();
                foreach (var dto in page.Items)
                    Requests.Add(_mapper.ToItem(dto));
                SelectedRequest = Requests.FirstOrDefault(r => r.Id == selectedId);
            });
            if (SelectedRequest is null && selectedId is not null)
            {
                _detailsCts?.Cancel();
                Details.Clear();
            }

            TotalCount = page.TotalCount;
            TotalPages = page.TotalPages;
            HasLoaded = true;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не вдалося завантажити заявки. {ErrorText.From(ex)}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    public RequestQuery BuildQuery() => new(
        Status: StatusFilter.Value,
        Search: string.IsNullOrWhiteSpace(SearchText) ? null : SearchText.Trim(),
        SortBy: SortField.Value,
        SortDir: SortDescending ? SortDirection.Desc : SortDirection.Asc,
        Page: Page,
        PageSize: PageSize);

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task SearchAsync()
    {
        Page = 1;
        return LoadAsync();
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task ResetFiltersAsync()
    {
        _suppressRequery = true;
        try
        {
            SearchText = string.Empty;
            StatusFilter = StatusFilters[0];
            SortField = SortFields[0];
            SortDescending = true;
        }
        finally
        {
            _suppressRequery = false;
        }
        return SearchAsync();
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

    // Фільтр за статусом і сортування застосовуються одразу; текстовий пошук — за Enter/кнопкою.
    private bool _suppressRequery;
    partial void OnStatusFilterChanged(Option<RequestStatus?> value) => Requery();
    partial void OnSortFieldChanged(Option<string> value) => Requery();
    partial void OnSortDescendingChanged(bool value) => Requery();

    private void Requery()
    {
        if (!_suppressRequery && HasLoaded && SearchCommand.CanExecute(null))
            SearchCommand.Execute(null);
    }

    /// <summary>Відкриває заявку за номером (перехід з картки клієнта).</summary>
    public async Task OpenAsync(int requestId)
    {
        // Сторінка могла саме почати перше завантаження під час активації — чекаємо його, а не дублюємо.
        if (LoadCommand.ExecutionTask is { IsCompleted: false } running)
            await running;
        if (!HasLoaded)
            await LoadCommand.ExecuteAsync(null);

        var item = Requests.FirstOrDefault(r => r.Id == requestId);
        if (item is not null)
        {
            SelectedRequest = item;
            await DetailsTask;
            return;
        }

        // Заявки немає на поточній сторінці — показуємо картку без рядка в таблиці.
        SelectedRequest = null;
        _detailsCts = new CancellationTokenSource();
        DetailsTask = Details.LoadAsync(requestId, _detailsCts.Token);
        await DetailsTask;
    }

    partial void OnSelectedRequestChanged(RequestItemViewModel? value)
    {
        if (_suppressDetails)
            return;

        _detailsCts?.Cancel();
        if (value is null)
        {
            Details.Clear();
            return;
        }

        _detailsCts = new CancellationTokenSource();
        DetailsTask = Details.LoadAsync(value.Id, _detailsCts.Token);
    }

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

    private void OnRequestChanged(RequestDto dto)
    {
        if (Requests.FirstOrDefault(r => r.Id == dto.Id) is { } item)
            _mapper.ApplyTo(dto, item);
    }

    private void OnRequestDeleted(int id)
    {
        if (Requests.FirstOrDefault(r => r.Id == id) is { } item)
        {
            WithoutDetailsReload(() =>
            {
                Requests.Remove(item);
                SelectedRequest = null;
            });
        }
        TotalCount = Math.Max(0, TotalCount - 1);
    }
}
