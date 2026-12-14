using CommunityToolkit.Mvvm.ComponentModel;
using Kpz.Lab5.Desktop.Models;
using Kpz.Lab5.Desktop.ViewModels;
using Riok.Mapperly.Abstractions;

namespace Kpz.Lab5.Desktop.Mapping;

/// <summary>
/// Контракт перетворень клієнта (код генерує Mapperly під час компіляції):
/// DTO → модель рядка, DTO → модель редагування, модель редагування → запит створення/оновлення.
/// Ідентифікатор і адреси в модель редагування не копіюються: Id передається сервісу окремо,
/// адреси мають власну колекцію й окрему операцію API.
/// </summary>
[Mapper]
public partial class ClientMapper
{
    public partial ClientItemViewModel ToItem(ClientListItemDto dto);

    /// <summary>Новий клієнт ще не має заявок; кількість адрес береться з колекції.</summary>
    [MapProperty(nameof(ClientDto.Addresses) + ".Count", nameof(ClientItemViewModel.AddressCount))]
    [MapperIgnoreTarget(nameof(ClientItemViewModel.RequestCount))]
    public partial ClientItemViewModel ToItem(ClientDto dto);

    /// <summary>Завантажені значення не вважаються змінами користувача.</summary>
    public ClientEditModel ToEditModel(ClientDto dto)
    {
        var model = MapToEditModel(dto);
        model.MarkClean();
        return model;
    }

    [MapperIgnoreSource(nameof(ClientDto.Id))]
    [MapperIgnoreSource(nameof(ClientDto.Addresses))]
    private partial ClientEditModel MapToEditModel(ClientDto dto);

    [MapperIgnoreSource(nameof(EditModelBase.IsDirty))]
    [MapperIgnoreSource(nameof(ObservableValidator.HasErrors))]
    [MapProperty(nameof(ClientEditModel.FullName), nameof(CreateClientDto.FullName), Use = nameof(Trim))]
    [MapProperty(nameof(ClientEditModel.Email), nameof(CreateClientDto.Email), Use = nameof(EmptyToNull))]
    public partial CreateClientDto ToCreateRequest(ClientEditModel model);

    [MapperIgnoreSource(nameof(EditModelBase.IsDirty))]
    [MapperIgnoreSource(nameof(ObservableValidator.HasErrors))]
    [MapProperty(nameof(ClientEditModel.FullName), nameof(UpdateClientDto.FullName), Use = nameof(Trim))]
    [MapProperty(nameof(ClientEditModel.Email), nameof(UpdateClientDto.Email), Use = nameof(EmptyToNull))]
    public partial UpdateClientDto ToUpdateRequest(ClientEditModel model);

    /// <summary>Переносить збережені значення в наявний рядок таблиці (той самий екземпляр, вибір не губиться).</summary>
    [MapperIgnoreTarget(nameof(ClientItemViewModel.Id))]
    [MapperIgnoreTarget(nameof(ClientItemViewModel.AddressCount))]
    [MapperIgnoreTarget(nameof(ClientItemViewModel.RequestCount))]
    public partial void ApplyTo(UpdateClientDto source, ClientItemViewModel target);

    [MapperIgnoreSource(nameof(EditModelBase.IsDirty))]
    [MapperIgnoreSource(nameof(ObservableValidator.HasErrors))]
    [MapProperty(nameof(AddressEditModel.Apartment), nameof(CreateAddressDto.Apartment), Use = nameof(EmptyToNull))]
    public partial CreateAddressDto ToCreateRequest(AddressEditModel model);

    // Сервер перевіряє e-mail атрибутом [EmailAddress], який не пропускає порожній рядок,
    // тому незаповнене необов'язкове поле передається як null.
    [UserMapping(Default = false)]
    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    [UserMapping(Default = false)]
    private static string Trim(string value) => value.Trim();
}
