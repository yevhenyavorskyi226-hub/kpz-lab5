using System.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kpz.Lab5.Desktop.Mapping;
using Kpz.Lab5.Desktop.Models;

namespace Kpz.Lab5.Desktop.ViewModels.Dialogs;

/// <summary>
/// Модель модального вікна. Вікно не знає, що саме редагується: воно показує вміст через
/// DataTemplate і закривається, коли модель повідомляє результат (null — скасування).
/// </summary>
public abstract partial class DialogViewModel : ViewModelBase
{
    public abstract string Title { get; }

    public event Action<object?>? CloseRequested;

    protected void Close(object? result) => CloseRequested?.Invoke(result);

    [RelayCommand]
    private void Cancel() => Close(null);
}

/// <summary>Модальна форма, що повертає запит до API, побудований з моделі редагування.</summary>
public abstract partial class FormDialogViewModel<TModel, TResult> : DialogViewModel
    where TModel : EditModelBase
    where TResult : class
{
    protected FormDialogViewModel(TModel model)
    {
        Model = model;
        // CanExecute залежить від стану форми, тому кожна зміна поля чи помилки його оновлює.
        model.PropertyChanged += OnModelChanged;
        model.ErrorsChanged += (_, _) => SubmitCommand.NotifyCanExecuteChanged();
    }

    public TModel Model { get; }

    public abstract string SubmitText { get; }

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private void Submit()
    {
        if (!Model.Validate())
            return;
        Close(BuildResult(Model));
    }

    private bool CanSubmit() => Model.CheckIsValid();

    protected abstract TResult BuildResult(TModel model);

    private void OnModelChanged(object? sender, PropertyChangedEventArgs e) => SubmitCommand.NotifyCanExecuteChanged();
}

public sealed class ConfirmDialogViewModel(string title, string message, string confirmText, bool isDanger) : DialogViewModel
{
    public override string Title => title;
    public string Message => message;
    public string ConfirmText => confirmText;
    public bool IsDanger => isDanger;

    public IRelayCommand ConfirmCommand => field ??= new RelayCommand(() => Close(true));
}

public sealed class AddressDialogViewModel(string clientName, ClientMapper mapper)
    : FormDialogViewModel<AddressEditModel, CreateAddressDto>(new AddressEditModel())
{
    public override string Title => "Нова адреса";
    public override string SubmitText => "Додати адресу";
    public string ClientName => clientName;

    protected override CreateAddressDto BuildResult(AddressEditModel model) => mapper.ToCreateRequest(model);
}

public sealed class CreateRequestDialogViewModel : FormDialogViewModel<CreateRequestEditModel, CreateRequestDto>
{
    private readonly int _clientId;
    private readonly RequestMapper _mapper;

    public CreateRequestDialogViewModel(
        ClientDto client, IReadOnlyList<TechnicianDto> technicians, RequestMapper mapper)
        : base(new CreateRequestEditModel
        {
            VisitDate = DateTime.Today.AddDays(1),
            WindowStart = new TimeSpan(9, 0, 0),
            WindowEnd = new TimeSpan(11, 0, 0),
            Address = client.Addresses.Count == 1 ? client.Addresses[0] : null,
        })
    {
        _clientId = client.Id;
        _mapper = mapper;
        ClientName = client.FullName;
        Addresses = client.Addresses;
        Technicians = technicians;
    }

    public override string Title => "Нова заявка";
    public override string SubmitText => "Створити заявку";
    public string ClientName { get; }
    public IReadOnlyList<AddressDto> Addresses { get; }
    public IReadOnlyList<TechnicianDto> Technicians { get; }
    public IReadOnlyList<RequestPriority> Priorities => RequestOptions.Priorities;

    protected override CreateRequestDto BuildResult(CreateRequestEditModel model) => _mapper.ToCreateRequest(model, _clientId);
}

public sealed class WorkItemDialogViewModel(int requestId, RequestMapper mapper)
    : FormDialogViewModel<WorkItemEditModel, CreateWorkItemDto>(new WorkItemEditModel())
{
    public override string Title => "Виконана робота";
    public override string SubmitText => "Додати роботу";
    public string Subtitle => $"Заявка №{requestId}";

    protected override CreateWorkItemDto BuildResult(WorkItemEditModel model) => mapper.ToCreateRequest(model);
}

/// <summary>Результат вікна матеріалів: позиція й підсумкова кількість у заявці.</summary>
public sealed record MaterialUsage(int MaterialId, int Quantity);

public sealed class MaterialDialogViewModel(int requestId, IReadOnlyList<MaterialDto> materials)
    : FormDialogViewModel<MaterialUsageEditModel, MaterialUsage>(new MaterialUsageEditModel())
{
    public override string Title => "Використаний матеріал";
    public override string SubmitText => "Зберегти кількість";
    public string Subtitle => $"Заявка №{requestId}. Кількість підсумкова: повторне збереження не списує склад вдруге.";
    public IReadOnlyList<MaterialDto> Materials => materials;

    // Два поля без спільної назви з DTO — простіше й прозоріше зібрати запис вручну, ніж описувати mapping.
    protected override MaterialUsage BuildResult(MaterialUsageEditModel model)
        => new(model.Material!.Id, model.Quantity!.Value);
}
