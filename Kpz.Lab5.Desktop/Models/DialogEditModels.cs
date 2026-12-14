using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Kpz.Lab5.Desktop.Models;

/// <summary>Нова адреса клієнта (модальне вікно на екрані «Клієнти»).</summary>
public sealed partial class AddressEditModel : EditModelBase
{
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Вкажіть місто.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Місто: від 2 до 100 символів.")]
    public partial string City { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Вкажіть вулицю.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Вулиця: від 2 до 150 символів.")]
    public partial string Street { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Вкажіть номер будинку.")]
    [StringLength(20, ErrorMessage = "Номер будинку не довший за 20 символів.")]
    public partial string Building { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [StringLength(20, ErrorMessage = "Номер квартири не довший за 20 символів.")]
    public partial string? Apartment { get; set; }
}

/// <summary>Виконана робота (модальне вікно на екрані «Заявки», лише для майстра).</summary>
public sealed partial class WorkItemEditModel : EditModelBase
{
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Опишіть роботу.")]
    [StringLength(300, MinimumLength = 3, ErrorMessage = "Опис роботи: від 3 до 300 символів.")]
    public partial string Description { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Вкажіть вартість.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Вартість має бути від 0 до 1 000 000.")]
    public partial decimal? Price { get; set; }
}

/// <summary>Використаний матеріал: позиція складу й підсумкова кількість.</summary>
public sealed partial class MaterialUsageEditModel : EditModelBase
{
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Оберіть матеріал.")]
    public partial MaterialDto? Material { get; set; }

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Вкажіть кількість.")]
    [Range(1, 10_000, ErrorMessage = "Кількість має бути від 1 до 10 000.")]
    public partial int? Quantity { get; set; } = 1;
}
