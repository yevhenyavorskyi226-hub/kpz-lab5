namespace Kpz.Lab5.Desktop.Models;

// Клієнтська копія контрактів REST API лабораторної №3 (Kpz.Lab3.Api/Contracts).
// Записи незмінні й не реалізують INotifyPropertyChanged: у представлення вони потрапляють
// лише через моделі елементів або моделі редагування (див. Mapping).

public enum RequestStatus { New, Assigned, InProgress, Completed, Cancelled }

public enum RequestPriority { Low, Normal, High, Urgent }

public enum SortDirection { Asc, Desc }

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => Math.Max(1, (TotalCount + PageSize - 1) / PageSize);
}

// ---- Клієнти ----

public sealed record ClientListItemDto(int Id, string FullName, string Phone, string? Email, int AddressCount, int RequestCount);

public sealed record ClientDto(int Id, string FullName, string Phone, string? Email, IReadOnlyList<AddressDto> Addresses);

public sealed record AddressDto(int Id, string City, string Street, string Building, string? Apartment)
{
    public string Display => Apartment is { Length: > 0 }
        ? $"{City}, {Street}, {Building}, кв. {Apartment}"
        : $"{City}, {Street}, {Building}";
}

public sealed record CreateClientDto(string FullName, string Phone, string? Email);

public sealed record UpdateClientDto(string FullName, string Phone, string? Email);

public sealed record CreateAddressDto(string City, string Street, string Building, string? Apartment);

/// <summary>Параметри сторінки клієнтів (GET /api/clients).</summary>
public sealed record ClientQuery(
    string? Search = null, string SortBy = "fullName", SortDirection SortDir = SortDirection.Asc,
    int Page = 1, int PageSize = 50);

// ---- Заявки ----

public sealed record RequestListItemDto(
    int Id, DateOnly ScheduledDate, TimeOnly SlotStart, TimeOnly SlotEnd,
    RequestStatus Status, RequestPriority Priority,
    string ClientName, string Address, string? TechnicianName, decimal TotalAmount);

public sealed record RequestDto(
    int Id, int ClientId, string ClientName, string ClientPhone,
    int AddressId, string Address, int? TechnicianId, string? TechnicianName,
    string Description, DateTime CreatedAt, DateOnly ScheduledDate, TimeOnly SlotStart, TimeOnly SlotEnd,
    RequestStatus Status, RequestPriority Priority, decimal TotalAmount,
    IReadOnlyList<WorkItemDto> WorkItems, IReadOnlyList<RequestMaterialDto> Materials);

public sealed record WorkItemDto(int Id, string Description, decimal Price);

public sealed record RequestMaterialDto(int MaterialId, string Code, string Name, int Quantity, decimal UnitPrice)
{
    public decimal Total => Quantity * UnitPrice;
}

public sealed record CreateRequestDto(
    int ClientId, int AddressId, int? TechnicianId, string Description,
    DateOnly ScheduledDate, TimeOnly SlotStart, TimeOnly SlotEnd, RequestPriority Priority);

public sealed record UpdateRequestDto(
    string Description, DateOnly ScheduledDate, TimeOnly SlotStart, TimeOnly SlotEnd, RequestPriority Priority);

public sealed record CreateWorkItemDto(string Description, decimal Price);

/// <summary>Параметри сторінки заявок (GET /api/requests).</summary>
public sealed record RequestQuery(
    RequestStatus? Status = null, int? ClientId = null, string? Search = null,
    string SortBy = "scheduledDate", SortDirection SortDir = SortDirection.Desc,
    int Page = 1, int PageSize = 50);

// ---- Довідники ----

public sealed record TechnicianDto(int Id, string FullName, string Phone, string Specialization, bool IsActive, bool HasAccount);

public sealed record MaterialDto(int Id, string Code, string Name, string Unit, decimal UnitPrice, int StockQuantity)
{
    public string Display => $"{Code} — {Name} ({UnitPrice:N2} ₴/{Unit}, залишок {StockQuantity})";
}
