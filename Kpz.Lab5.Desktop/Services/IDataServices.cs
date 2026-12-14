using Kpz.Lab5.Desktop.Models;

namespace Kpz.Lab5.Desktop.Services;

// Контракти сервісів, від яких залежать ViewModel. Реалізації працюють з REST API лабораторної №3,
// у тестах їх замінюють фіктивними класами.

public interface IClientService
{
    Task<PagedResult<ClientListItemDto>> GetPageAsync(ClientQuery query, CancellationToken ct = default);
    Task<ClientDto> GetAsync(int id, CancellationToken ct = default);
    Task<ClientDto> CreateAsync(CreateClientDto dto, CancellationToken ct = default);
    Task UpdateAsync(int id, UpdateClientDto dto, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<AddressDto> AddAddressAsync(int clientId, CreateAddressDto dto, CancellationToken ct = default);
}

public interface IRequestService
{
    Task<PagedResult<RequestListItemDto>> GetPageAsync(RequestQuery query, CancellationToken ct = default);
    Task<RequestDto> GetAsync(int id, CancellationToken ct = default);
    Task<RequestDto> CreateAsync(CreateRequestDto dto, CancellationToken ct = default);
    Task UpdateAsync(int id, UpdateRequestDto dto, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task AssignAsync(int id, int? technicianId, CancellationToken ct = default);
    Task ChangeStatusAsync(int id, RequestStatus status, CancellationToken ct = default);
    Task<WorkItemDto> AddWorkItemAsync(int id, CreateWorkItemDto dto, CancellationToken ct = default);
    Task SetMaterialAsync(int id, int materialId, int quantity, CancellationToken ct = default);
}

/// <summary>Довідники для випадних списків (майстри, матеріали).</summary>
public interface IReferenceService
{
    Task<IReadOnlyList<TechnicianDto>> GetActiveTechniciansAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MaterialDto>> GetMaterialsAsync(CancellationToken ct = default);
}
