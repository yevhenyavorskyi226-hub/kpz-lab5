using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kpz.Lab5.Desktop.Mapping;
using Kpz.Lab5.Desktop.Models;
using Kpz.Lab5.Desktop.Services;
using Kpz.Lab5.Desktop.ViewModels.Dialogs;

namespace Kpz.Lab5.Desktop.ViewModels;

/// <summary>
/// Картка заявки: форма планування (диспетчер), призначення майстра, переходи статусу,
/// залежні сутності — виконані роботи й матеріали (майстер).
/// Правила доступності дій повторюють політики API, щоб кнопки не пропонували заборонене.
/// </summary>
public sealed partial class RequestDetailsViewModel : ViewModelBase
{
    private readonly IRequestService _requests;
    private readonly IReferenceService _reference;
    private readonly RequestMapper _mapper;
    private readonly IDialogService _dialogs;
    private readonly IUserSession _session;

    public RequestDetailsViewModel(
        IRequestService requests, IReferenceService reference, RequestMapper mapper,
        IDialogService dialogs, IUserSession session)
    {
        _requests = requests;
        _reference = reference;
        _mapper = mapper;
        _dialogs = dialogs;
        _session = session;
    }

    /// <summary>Заявку змінено на сервері — список оновлює відповідний рядок.</summary>
    public event Action<RequestDto>? RequestChanged;

    public event Action<int>? RequestDeleted;

    public ObservableCollection<WorkItemDto> WorkItems { get; } = [];
    public ObservableCollection<RequestMaterialDto> Materials { get; } = [];
    public IReadOnlyList<RequestPriority> Priorities => RequestOptions.Priorities;

    public bool CanDispatch => _session.CanDispatch;
    public bool CanRecordWork => _session.CanRecordWork;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRequest), nameof(Status), nameof(CanEditFields), nameof(IsWorkStage),
        nameof(Header), nameof(TechnicianText))]
    [NotifyCanExecuteChangedFor(nameof(AssignCommand), nameof(StartCommand), nameof(CompleteCommand),
        nameof(CancelRequestCommand), nameof(DeleteCommand), nameof(AddWorkItemCommand), nameof(SetMaterialCommand),
        nameof(SaveCommand), nameof(ReloadCommand))]
    public partial RequestDto? Request { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial RequestEditModel? Editor { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<TechnicianDto> Technicians { get; private set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AssignCommand))]
    public partial TechnicianDto? SelectedTechnician { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AssignCommand), nameof(StartCommand), nameof(CompleteCommand),
        nameof(CancelRequestCommand), nameof(DeleteCommand), nameof(AddWorkItemCommand), nameof(SetMaterialCommand),
        nameof(SaveCommand), nameof(ReloadCommand))]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    [ObservableProperty]
    public partial string? StatusMessage { get; set; }

    public bool HasRequest => Request is not null;
    public RequestStatus? Status => Request?.Status;
    public string Header => Request is { } r ? $"Заявка №{r.Id}" : string.Empty;
    public string TechnicianText => Request?.TechnicianName ?? "не призначено";

    /// <summary>Опис, дату й вікно змінює диспетчер, доки заявку не взято в роботу.</summary>
    public bool CanEditFields => CanDispatch && Status is RequestStatus.New or RequestStatus.Assigned;

    /// <summary>Роботи й матеріали фіксуються лише для заявки в роботі.</summary>
    public bool IsWorkStage => Status == RequestStatus.InProgress;

    // ---- Завантаження ----

    public async Task LoadAsync(int id, CancellationToken ct)
    {
        IsBusy = true;
        ErrorMessage = null;
        StatusMessage = null;
        try
        {
            var request = await _requests.GetAsync(id, ct);
            // Довідник майстрів потрібен лише диспетчеру й кешується сервісом.
            if (CanDispatch && Technicians.Count == 0)
                Technicians = await _reference.GetActiveTechniciansAsync(ct);
            ct.ThrowIfCancellationRequested();
            Show(request);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Вибрано іншу заявку.
        }
        catch (Exception ex)
        {
            Clear();
            ErrorMessage = $"Не вдалося відкрити заявку. {ErrorText.From(ex)}";
        }
        finally
        {
            if (!ct.IsCancellationRequested)
                IsBusy = false;
        }
    }

    public void Clear()
    {
        Request = null;
        Editor = null;
        WorkItems.Clear();
        Materials.Clear();
        SelectedTechnician = null;
    }

    private void Show(RequestDto request)
    {
        Request = request;
        var editor = _mapper.ToEditModel(request);
        // Виконану чи прострочену закриту заявку не редагують — правило «дата не в минулому»
        // для неї не є помилкою користувача. Для редагованої форми помилки лишаються видимими.
        if (!CanEditFields)
            editor.ClearValidation();
        Editor = editor;
        Replace(WorkItems, request.WorkItems);
        Replace(Materials, request.Materials);
        SelectedTechnician = Technicians.FirstOrDefault(t => t.Id == request.TechnicianId);
    }

    [RelayCommand(CanExecute = nameof(CanReload))]
    private Task ReloadAsync() => Request is { } r ? LoadAsync(r.Id, CancellationToken.None) : Task.CompletedTask;

    private bool CanReload() => !IsBusy && HasRequest;

    // ---- Дії диспетчера ----

    [RelayCommand(CanExecute = nameof(CanSave))]
    private Task SaveAsync() => RunAsync("Не вдалося зберегти заявку.", "Зміни збережено.", async r =>
    {
        if (Editor is not { } editor || !editor.Validate())
            return false;
        await _requests.UpdateAsync(r.Id, _mapper.ToUpdateRequest(editor));
        return true;
    });

    private bool CanSave() => !IsBusy && CanEditFields && Editor is { IsDirty: true } editor && editor.CheckIsValid();

    [RelayCommand(CanExecute = nameof(CanAssign))]
    private Task AssignAsync() => RunAsync("Не вдалося призначити майстра.", "Майстра призначено.", async r =>
    {
        await _requests.AssignAsync(r.Id, SelectedTechnician?.Id);
        return true;
    });

    private bool CanAssign()
        => !IsBusy && CanEditFields && SelectedTechnician is { } t && t.Id != Request?.TechnicianId;

    [RelayCommand(CanExecute = nameof(CanCancelRequest))]
    private Task CancelRequestAsync() => RunAsync("Не вдалося скасувати заявку.", "Заявку скасовано.", async r =>
    {
        if (!await _dialogs.ConfirmAsync("Скасування заявки", $"Скасувати заявку №{r.Id}?", "Скасувати заявку", isDanger: true))
            return false;
        await _requests.ChangeStatusAsync(r.Id, RequestStatus.Cancelled);
        return true;
    });

    private bool CanCancelRequest() => !IsBusy && CanEditFields;

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        if (Request is not { } r)
            return;
        if (!await _dialogs.ConfirmAsync("Видалення заявки",
                $"Видалити заявку №{r.Id} клієнта «{r.ClientName}»? Дію не можна скасувати.", "Видалити", isDanger: true))
            return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await _requests.DeleteAsync(r.Id);
            Clear();
            RequestDeleted?.Invoke(r.Id);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не вдалося видалити заявку. {ErrorText.From(ex)}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>API дозволяє видаляти лише нові або скасовані заявки.</summary>
    private bool CanDelete() => !IsBusy && CanDispatch && Status is RequestStatus.New or RequestStatus.Cancelled;

    // ---- Робота майстра ----

    [RelayCommand(CanExecute = nameof(CanStart))]
    private Task StartAsync() => RunAsync("Не вдалося розпочати роботу.", "Роботу розпочато.", async r =>
    {
        await _requests.ChangeStatusAsync(r.Id, RequestStatus.InProgress);
        return true;
    });

    private bool CanStart() => !IsBusy && Status == RequestStatus.Assigned;

    [RelayCommand(CanExecute = nameof(CanComplete))]
    private Task CompleteAsync() => RunAsync("Не вдалося закрити заявку.", "Заявку виконано, суму розраховано.", async r =>
    {
        await _requests.ChangeStatusAsync(r.Id, RequestStatus.Completed);
        return true;
    });

    /// <summary>Закрити заявку можна лише з хоча б однією виконаною роботою (інакше API поверне 422).</summary>
    private bool CanComplete() => !IsBusy && IsWorkStage && WorkItems.Count > 0;

    [RelayCommand(CanExecute = nameof(CanRecord))]
    private Task AddWorkItemAsync() => RunAsync("Не вдалося додати роботу.", "Роботу додано.", async r =>
    {
        var dto = await _dialogs.ShowAsync(new WorkItemDialogViewModel(r.Id, _mapper));
        if (dto is null)
            return false;
        await _requests.AddWorkItemAsync(r.Id, dto);
        return true;
    });

    [RelayCommand(CanExecute = nameof(CanRecord))]
    private Task SetMaterialAsync() => RunAsync("Не вдалося зберегти матеріал.", "Матеріал збережено.", async r =>
    {
        var materials = await _reference.GetMaterialsAsync();
        var usage = await _dialogs.ShowAsync(new MaterialDialogViewModel(r.Id, materials));
        if (usage is null)
            return false;
        await _requests.SetMaterialAsync(r.Id, usage.MaterialId, usage.Quantity);
        return true;
    });

    private bool CanRecord() => !IsBusy && CanRecordWork && IsWorkStage;

    // ---- Спільний сценарій дії ----

    /// <summary>
    /// Виконує дію над поточною заявкою: IsBusy на весь час, помилка — у ErrorMessage,
    /// після успіху заявка перечитується з сервера (статус, сума, майстер) і список оновлює рядок.
    /// </summary>
    private async Task RunAsync(string errorPrefix, string successText, Func<RequestDto, Task<bool>> action)
    {
        if (Request is not { } request)
            return;

        IsBusy = true;
        ErrorMessage = null;
        StatusMessage = null;
        try
        {
            if (!await action(request))
                return; // користувач скасував діалог або форма невалідна

            var fresh = await _requests.GetAsync(request.Id);
            Show(fresh);
            RequestChanged?.Invoke(fresh);
            StatusMessage = successText;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"{errorPrefix} {ErrorText.From(ex)}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnEditorChanged(RequestEditModel? oldValue, RequestEditModel? newValue)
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

    private void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
            target.Add(item);
        CompleteCommand.NotifyCanExecuteChanged();
    }
}
