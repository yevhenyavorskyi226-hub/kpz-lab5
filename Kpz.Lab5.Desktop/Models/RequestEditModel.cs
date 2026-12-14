using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Kpz.Lab5.Desktop.Models;

/// <summary>
/// Поля заявки, які редагує диспетчер. Типи відповідають елементам керування:
/// CalendarDatePicker працює з DateTime?, TimePicker — з TimeSpan?; у DTO це DateOnly і TimeOnly.
/// </summary>
public partial class RequestEditModel : EditModelBase
{
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Опишіть проблему.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "Опис має містити від 5 до 1000 символів.")]
    public partial string Description { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Оберіть дату виїзду.")]
    [CustomValidation(typeof(RequestEditModel), nameof(ValidateVisitDate))]
    public partial DateTime? VisitDate { get; set; }

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Вкажіть початок вікна.")]
    public partial TimeSpan? WindowStart { get; set; }

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Вкажіть кінець вікна.")]
    [CustomValidation(typeof(RequestEditModel), nameof(ValidateWindowEnd))]
    public partial TimeSpan? WindowEnd { get; set; }

    [ObservableProperty]
    public partial RequestPriority Priority { get; set; } = RequestPriority.Normal;

    // Правило «кінець пізніше за початок» залежить від двох полів, тому зміна початку
    // повторно перевіряє кінець — інакше помилка лишилася б на екрані після виправлення.
    partial void OnWindowStartChanged(TimeSpan? value)
    {
        if (WindowEnd is not null)
            ValidateProperty(WindowEnd, nameof(WindowEnd));
    }

    public static ValidationResult? ValidateVisitDate(DateTime? value, ValidationContext _)
        => value is { } date && date.Date < DateTime.Today
            ? new ValidationResult("Дата виїзду не може бути в минулому.")
            : ValidationResult.Success;

    public static ValidationResult? ValidateWindowEnd(TimeSpan? value, ValidationContext context)
    {
        var model = (RequestEditModel)context.ObjectInstance;
        return value is { } end && model.WindowStart is { } start && end <= start
            ? new ValidationResult("Кінець вікна має бути пізніше за початок.")
            : ValidationResult.Success;
    }
}

/// <summary>Нова заявка: поля редагування плюс адреса клієнта й (необов'язково) майстер.</summary>
public sealed partial class CreateRequestEditModel : RequestEditModel
{
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Оберіть адресу виїзду.")]
    public partial AddressDto? Address { get; set; }

    [ObservableProperty]
    public partial TechnicianDto? Technician { get; set; }
}
