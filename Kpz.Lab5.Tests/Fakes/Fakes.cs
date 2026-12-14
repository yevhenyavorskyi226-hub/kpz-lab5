using Kpz.Lab5.Desktop.Models;
using Kpz.Lab5.Desktop.Services;
using Kpz.Lab5.Desktop.ViewModels.Dialogs;

namespace Kpz.Lab5.Tests.Fakes;

// Фіктивні реалізації сервісів: повертають задані дані або виняток і запам'ятовують виклики.
// ViewModel перевіряються без API, Keycloak і без вікон.

public sealed class FakeClientService : IClientService
{
    public List<ClientListItemDto> Items { get; } = [];
    public Dictionary<int, ClientDto> Details { get; } = [];
    public Exception? Error { get; set; }

    public List<ClientQuery> Queries { get; } = [];
    public List<(int Id, UpdateClientDto Dto)> Updates { get; } = [];
    public List<CreateClientDto> Creates { get; } = [];
    public List<int> Deletes { get; } = [];
    public List<(int ClientId, CreateAddressDto Dto)> AddedAddresses { get; } = [];

    public Task<PagedResult<ClientListItemDto>> GetPageAsync(ClientQuery query, CancellationToken ct = default)
    {
        Queries.Add(query);
        return Error is null
            ? Task.FromResult(new PagedResult<ClientListItemDto>([.. Items], query.Page, query.PageSize, Items.Count))
            : Task.FromException<PagedResult<ClientListItemDto>>(Error);
    }

    public Task<ClientDto> GetAsync(int id, CancellationToken ct = default)
        => Error is null ? Task.FromResult(Details[id]) : Task.FromException<ClientDto>(Error);

    public Task<ClientDto> CreateAsync(CreateClientDto dto, CancellationToken ct = default)
    {
        if (Error is not null)
            return Task.FromException<ClientDto>(Error);
        Creates.Add(dto);
        var created = new ClientDto(100 + Creates.Count, dto.FullName, dto.Phone, dto.Email, []);
        Details[created.Id] = created;
        return Task.FromResult(created);
    }

    public Task UpdateAsync(int id, UpdateClientDto dto, CancellationToken ct = default)
    {
        if (Error is not null)
            return Task.FromException(Error);
        Updates.Add((id, dto));
        return Task.CompletedTask;
    }

    public Task DeleteAsync(int id, CancellationToken ct = default)
    {
        if (Error is not null)
            return Task.FromException(Error);
        Deletes.Add(id);
        return Task.CompletedTask;
    }

    public Task<AddressDto> AddAddressAsync(int clientId, CreateAddressDto dto, CancellationToken ct = default)
    {
        if (Error is not null)
            return Task.FromException<AddressDto>(Error);
        AddedAddresses.Add((clientId, dto));
        return Task.FromResult(new AddressDto(500 + AddedAddresses.Count, dto.City, dto.Street, dto.Building, dto.Apartment));
    }
}

public sealed class FakeRequestService : IRequestService
{
    public List<RequestListItemDto> Items { get; } = [];
    public Dictionary<int, RequestDto> Details { get; } = [];
    public Exception? Error { get; set; }

    public List<RequestQuery> Queries { get; } = [];
    public List<(int Id, RequestStatus Status)> StatusChanges { get; } = [];
    public List<(int Id, UpdateRequestDto Dto)> Updates { get; } = [];
    public List<int> Deletes { get; } = [];
    public List<CreateRequestDto> Creates { get; } = [];

    public Task<PagedResult<RequestListItemDto>> GetPageAsync(RequestQuery query, CancellationToken ct = default)
    {
        Queries.Add(query);
        var items = Items.Where(i => query.ClientId is null || Details.GetValueOrDefault(i.Id)?.ClientId == query.ClientId).ToList();
        return Error is null
            ? Task.FromResult(new PagedResult<RequestListItemDto>(items, query.Page, query.PageSize, items.Count))
            : Task.FromException<PagedResult<RequestListItemDto>>(Error);
    }

    public Task<RequestDto> GetAsync(int id, CancellationToken ct = default)
        => Error is null ? Task.FromResult(Details[id]) : Task.FromException<RequestDto>(Error);

    public Task<RequestDto> CreateAsync(CreateRequestDto dto, CancellationToken ct = default)
    {
        Creates.Add(dto);
        var created = TestData.Request(900, RequestStatus.New) with { ClientId = dto.ClientId, Description = dto.Description };
        Details[created.Id] = created;
        return Task.FromResult(created);
    }

    public Task UpdateAsync(int id, UpdateRequestDto dto, CancellationToken ct = default)
    {
        if (Error is not null)
            return Task.FromException(Error);
        Updates.Add((id, dto));
        Details[id] = Details[id] with { Description = dto.Description, ScheduledDate = dto.ScheduledDate, SlotStart = dto.SlotStart, SlotEnd = dto.SlotEnd, Priority = dto.Priority };
        return Task.CompletedTask;
    }

    public Task DeleteAsync(int id, CancellationToken ct = default)
    {
        if (Error is not null)
            return Task.FromException(Error);
        Deletes.Add(id);
        return Task.CompletedTask;
    }

    public Task AssignAsync(int id, int? technicianId, CancellationToken ct = default)
    {
        Details[id] = Details[id] with { TechnicianId = technicianId, TechnicianName = $"Майстер {technicianId}", Status = RequestStatus.Assigned };
        return Task.CompletedTask;
    }

    public Task ChangeStatusAsync(int id, RequestStatus status, CancellationToken ct = default)
    {
        if (Error is not null)
            return Task.FromException(Error);
        StatusChanges.Add((id, status));
        Details[id] = Details[id] with { Status = status };
        return Task.CompletedTask;
    }

    public Task<WorkItemDto> AddWorkItemAsync(int id, CreateWorkItemDto dto, CancellationToken ct = default)
    {
        var work = new WorkItemDto(Details[id].WorkItems.Count + 1, dto.Description, dto.Price);
        Details[id] = Details[id] with { WorkItems = [.. Details[id].WorkItems, work] };
        return Task.FromResult(work);
    }

    public Task SetMaterialAsync(int id, int materialId, int quantity, CancellationToken ct = default) => Task.CompletedTask;
}

public sealed class FakeReferenceService : IReferenceService
{
    public List<TechnicianDto> Technicians { get; } =
    [
        new(1, "Олег Майстренко", "+380501112233", "Сантехніка", true, true),
        new(2, "Ірина Коваль", "+380502223344", "Електрика", true, true),
    ];

    public Task<IReadOnlyList<TechnicianDto>> GetActiveTechniciansAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<TechnicianDto>>(Technicians);

    public Task<IReadOnlyList<MaterialDto>> GetMaterialsAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<MaterialDto>>([new(1, "PIPE-20", "Труба ПП 20 мм", "м", 45m, 100)]);
}

/// <summary>Діалоги без вікон: відповідь задається наперед, показані діалоги запам'ятовуються.</summary>
public sealed class FakeDialogService : IDialogService
{
    public bool ConfirmResult { get; set; } = true;
    public object? NextResult { get; set; }
    public List<string> Confirmations { get; } = [];
    public List<DialogViewModel> Shown { get; } = [];

    public Task<bool> ConfirmAsync(string title, string message, string confirmText = "Так", bool isDanger = false)
    {
        Confirmations.Add(title);
        return Task.FromResult(ConfirmResult);
    }

    public Task<TResult?> ShowAsync<TModel, TResult>(FormDialogViewModel<TModel, TResult> dialog)
        where TModel : EditModelBase
        where TResult : class
    {
        Shown.Add(dialog);
        return Task.FromResult(NextResult as TResult);
    }
}

public sealed class FakeUserSession(params string[] roles) : IUserSession
{
    public bool IsAuthenticated => true;
    public string UserName => "test";
    public string DisplayName => "Тестовий користувач";
    public bool IsAdmin => roles.Contains(UserSession.Admin);
    public bool CanDispatch => IsAdmin || roles.Contains(UserSession.Dispatcher);
    public bool CanRecordWork => IsAdmin || roles.Contains(UserSession.Technician);
    public string RoleTitle => string.Join(", ", roles);

    public static FakeUserSession Dispatcher() => new(UserSession.Dispatcher);
    public static FakeUserSession Admin() => new(UserSession.Admin);
    public static FakeUserSession Technician() => new(UserSession.Technician);
}

public static class TestData
{
    public static DateOnly Tomorrow => DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    public static ClientListItemDto ClientRow(int id, string name = "Іван Петренко")
        => new(id, name, $"+38050000{id:D4}", null, 1, 2);

    public static ClientDto Client(int id, string name = "Іван Петренко")
        => new(id, name, $"+38050000{id:D4}", "ivan@example.com", [new AddressDto(id * 10, "Львів", "вул. Наукова", "7", "12")]);

    public static RequestListItemDto RequestRow(int id, RequestStatus status = RequestStatus.New)
        => new(id, Tomorrow, new TimeOnly(9, 0), new TimeOnly(11, 0), status, RequestPriority.Normal,
            "Іван Петренко", "Львів, вул. Наукова, 7", null, 0m);

    public static RequestDto Request(int id, RequestStatus status, params WorkItemDto[] work)
        => new(id, 1, "Іван Петренко", "+380500000001", 10, "Львів, вул. Наукова, 7",
            status == RequestStatus.New ? null : 1, status == RequestStatus.New ? null : "Олег Майстренко",
            "Не працює бойлер", DateTime.Today, Tomorrow, new TimeOnly(9, 0), new TimeOnly(11, 0),
            status, RequestPriority.Normal, 0m, work, []);
}
