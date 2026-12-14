using CommunityToolkit.Mvvm.ComponentModel;
using Kpz.Lab5.Desktop.Models;
using Kpz.Lab5.Desktop.ViewModels;
using Riok.Mapperly.Abstractions;

namespace Kpz.Lab5.Desktop.Mapping;

/// <summary>
/// Контракт перетворень заявки. Поля з різними назвами: ScheduledDate ↔ VisitDate,
/// SlotStart ↔ WindowStart, SlotEnd ↔ WindowEnd (ще й різних типів: DateOnly/TimeOnly у DTO,
/// DateTime?/TimeSpan? в елементах керування). Поля, якими керує сервер (Id, статус, сума,
/// дата створення, роботи й матеріали), у модель редагування і назад не копіюються.
/// </summary>
[Mapper]
public partial class RequestMapper
{
    public partial RequestItemViewModel ToItem(RequestListItemDto dto);

    /// <summary>Рядок для щойно створеної заявки: повний DTO містить більше полів, ніж рядок.</summary>
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    public partial RequestItemViewModel ToItem(RequestDto dto);

    public RequestEditModel ToEditModel(RequestDto dto)
    {
        var model = MapToEditModel(dto);
        model.MarkClean();
        return model;
    }

    [MapProperty(nameof(RequestDto.ScheduledDate), nameof(RequestEditModel.VisitDate))]
    [MapProperty(nameof(RequestDto.SlotStart), nameof(RequestEditModel.WindowStart))]
    [MapProperty(nameof(RequestDto.SlotEnd), nameof(RequestEditModel.WindowEnd))]
    [MapperIgnoreSource(nameof(RequestDto.Id))]
    [MapperIgnoreSource(nameof(RequestDto.ClientId))]
    [MapperIgnoreSource(nameof(RequestDto.ClientName))]
    [MapperIgnoreSource(nameof(RequestDto.ClientPhone))]
    [MapperIgnoreSource(nameof(RequestDto.AddressId))]
    [MapperIgnoreSource(nameof(RequestDto.Address))]
    [MapperIgnoreSource(nameof(RequestDto.TechnicianId))]
    [MapperIgnoreSource(nameof(RequestDto.TechnicianName))]
    [MapperIgnoreSource(nameof(RequestDto.CreatedAt))]
    [MapperIgnoreSource(nameof(RequestDto.Status))]
    [MapperIgnoreSource(nameof(RequestDto.TotalAmount))]
    [MapperIgnoreSource(nameof(RequestDto.WorkItems))]
    [MapperIgnoreSource(nameof(RequestDto.Materials))]
    private partial RequestEditModel MapToEditModel(RequestDto dto);

    [MapProperty(nameof(RequestEditModel.VisitDate), nameof(UpdateRequestDto.ScheduledDate))]
    [MapProperty(nameof(RequestEditModel.WindowStart), nameof(UpdateRequestDto.SlotStart))]
    [MapProperty(nameof(RequestEditModel.WindowEnd), nameof(UpdateRequestDto.SlotEnd))]
    [MapProperty(nameof(RequestEditModel.Description), nameof(UpdateRequestDto.Description), Use = nameof(Trim))]
    [MapperIgnoreSource(nameof(EditModelBase.IsDirty))]
    [MapperIgnoreSource(nameof(ObservableValidator.HasErrors))]
    public partial UpdateRequestDto ToUpdateRequest(RequestEditModel model);

    /// <summary>ClientId не є полем форми — його передає екран клієнта як додатковий параметр.</summary>
    [MapProperty(nameof(CreateRequestEditModel.VisitDate), nameof(CreateRequestDto.ScheduledDate))]
    [MapProperty(nameof(CreateRequestEditModel.WindowStart), nameof(CreateRequestDto.SlotStart))]
    [MapProperty(nameof(CreateRequestEditModel.WindowEnd), nameof(CreateRequestDto.SlotEnd))]
    [MapProperty(nameof(CreateRequestEditModel.Description), nameof(CreateRequestDto.Description), Use = nameof(Trim))]
    [MapProperty(nameof(CreateRequestEditModel.Address), nameof(CreateRequestDto.AddressId), Use = nameof(ToAddressId))]
    [MapProperty(nameof(CreateRequestEditModel.Technician), nameof(CreateRequestDto.TechnicianId), Use = nameof(ToTechnicianId))]
    [MapperIgnoreSource(nameof(EditModelBase.IsDirty))]
    [MapperIgnoreSource(nameof(ObservableValidator.HasErrors))]
    public partial CreateRequestDto ToCreateRequest(CreateRequestEditModel model, int clientId);

    /// <summary>
    /// Оновлює наявний рядок таблиці після змін у картці заявки. Повний DTO має більше полів,
    /// ніж рядок, тому обов'язковими тут є лише члени цілі (решту джерела свідомо пропущено).
    /// </summary>
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    [MapperIgnoreTarget(nameof(RequestItemViewModel.Id))]
    public partial void ApplyTo(RequestDto source, RequestItemViewModel target);

    [MapperIgnoreSource(nameof(EditModelBase.IsDirty))]
    [MapperIgnoreSource(nameof(ObservableValidator.HasErrors))]
    [MapProperty(nameof(WorkItemEditModel.Description), nameof(CreateWorkItemDto.Description), Use = nameof(Trim))]
    public partial CreateWorkItemDto ToCreateRequest(WorkItemEditModel model);

    // ---- Перетворення типів (Mapperly підставляє їх автоматично за парою типів) ----

    private static DateTime? ToDateTime(DateOnly date) => date.ToDateTime(TimeOnly.MinValue);

    private static TimeSpan? ToTimeSpan(TimeOnly time) => time.ToTimeSpan();

    // Зворотний напрям викликається лише для валідної форми, де поля обов'язкові.
    private static DateOnly ToDateOnly(DateTime? date)
        => DateOnly.FromDateTime(date ?? throw new InvalidOperationException("Дату виїзду не задано."));

    private static TimeOnly ToTimeOnly(TimeSpan? time)
        => TimeOnly.FromTimeSpan(time ?? throw new InvalidOperationException("Часове вікно не задано."));

    private static decimal ToDecimal(decimal? value)
        => value ?? throw new InvalidOperationException("Вартість не задано.");

    [UserMapping(Default = false)]
    private static int ToAddressId(AddressDto? address)
        => address?.Id ?? throw new InvalidOperationException("Адресу не обрано.");

    [UserMapping(Default = false)]
    private static int? ToTechnicianId(TechnicianDto? technician) => technician?.Id;

    [UserMapping(Default = false)]
    private static string Trim(string value) => value.Trim();
}
