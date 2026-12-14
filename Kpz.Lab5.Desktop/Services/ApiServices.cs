using Kpz.Lab5.Desktop.Models;

namespace Kpz.Lab5.Desktop.Services;

// HTTP-реалізації сервісів. HttpClient налаштовує контейнер (BaseAddress, BearerTokenHandler).

public sealed class ClientApiService(HttpClient http) : ApiClientBase(http), IClientService
{
    public Task<PagedResult<ClientListItemDto>> GetPageAsync(ClientQuery q, CancellationToken ct = default)
        => GetAsync<PagedResult<ClientListItemDto>>(
            "api/v1/clients" + Query.Build(
                ("search", q.Search), ("sortBy", q.SortBy), ("sortDir", q.SortDir.ToString()),
                ("page", q.Page.ToString()), ("pageSize", q.PageSize.ToString())), ct);

    public Task<ClientDto> GetAsync(int id, CancellationToken ct = default)
        => GetAsync<ClientDto>($"api/v1/clients/{id}", ct);

    public Task<ClientDto> CreateAsync(CreateClientDto dto, CancellationToken ct = default)
        => PostAsync<ClientDto>("api/v1/clients", dto, ct);

    public Task UpdateAsync(int id, UpdateClientDto dto, CancellationToken ct = default)
        => PutAsync($"api/v1/clients/{id}", dto, ct);

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => DeleteAsync($"api/v1/clients/{id}", ct);

    public Task<AddressDto> AddAddressAsync(int clientId, CreateAddressDto dto, CancellationToken ct = default)
        => PostAsync<AddressDto>($"api/v1/clients/{clientId}/addresses", dto, ct);
}

public sealed class RequestApiService(HttpClient http) : ApiClientBase(http), IRequestService
{
    public Task<PagedResult<RequestListItemDto>> GetPageAsync(RequestQuery q, CancellationToken ct = default)
        => GetAsync<PagedResult<RequestListItemDto>>(
            "api/v1/requests" + Query.Build(
                ("status", q.Status?.ToString()), ("clientId", q.ClientId?.ToString()), ("search", q.Search),
                ("sortBy", q.SortBy), ("sortDir", q.SortDir.ToString()),
                ("page", q.Page.ToString()), ("pageSize", q.PageSize.ToString())), ct);

    public Task<RequestDto> GetAsync(int id, CancellationToken ct = default)
        => GetAsync<RequestDto>($"api/v1/requests/{id}", ct);

    public Task<RequestDto> CreateAsync(CreateRequestDto dto, CancellationToken ct = default)
        => PostAsync<RequestDto>("api/v1/requests", dto, ct);

    public Task UpdateAsync(int id, UpdateRequestDto dto, CancellationToken ct = default)
        => PutAsync($"api/v1/requests/{id}", dto, ct);

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => DeleteAsync($"api/v1/requests/{id}", ct);

    public Task AssignAsync(int id, int? technicianId, CancellationToken ct = default)
        => PutAsync($"api/v1/requests/{id}/technician", new { technicianId }, ct);

    public Task ChangeStatusAsync(int id, RequestStatus status, CancellationToken ct = default)
        => PutAsync($"api/v1/requests/{id}/status", new { status }, ct);

    public Task<WorkItemDto> AddWorkItemAsync(int id, CreateWorkItemDto dto, CancellationToken ct = default)
        => PostAsync<WorkItemDto>($"api/v1/requests/{id}/work-items", dto, ct);

    public Task SetMaterialAsync(int id, int materialId, int quantity, CancellationToken ct = default)
        => PutAsync($"api/v1/requests/{id}/materials/{materialId}", new { quantity }, ct);
}

/// <summary>
/// Список майстрів змінюється рідко й кешується до кінця сесії. Матеріали щоразу читаються
/// заново: залишок на складі змінюється після кожного списання.
/// </summary>
public sealed class ReferenceApiService(HttpClient http) : ApiClientBase(http), IReferenceService
{
    private IReadOnlyList<TechnicianDto>? _technicians;

    public async Task<IReadOnlyList<TechnicianDto>> GetActiveTechniciansAsync(CancellationToken ct = default)
        => _technicians ??= (await GetAsync<PagedResult<TechnicianDto>>(
            "api/v1/technicians?isActive=true&sortBy=fullName&pageSize=100", ct)).Items;

    public async Task<IReadOnlyList<MaterialDto>> GetMaterialsAsync(CancellationToken ct = default)
        => (await GetAsync<PagedResult<MaterialDto>>("api/v1/materials?sortBy=name&pageSize=100", ct)).Items;
}

internal static class Query
{
    /// <summary>Рядок запиту лише з непорожніх параметрів, значення екрануються.</summary>
    public static string Build(params (string Name, string? Value)[] parameters)
    {
        var parts = parameters
            .Where(p => !string.IsNullOrWhiteSpace(p.Value))
            .Select(p => $"{p.Name}={Uri.EscapeDataString(p.Value!.Trim())}")
            .ToList();
        return parts.Count == 0 ? string.Empty : "?" + string.Join("&", parts);
    }
}
