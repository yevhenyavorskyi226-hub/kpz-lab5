using CommunityToolkit.Mvvm.ComponentModel;
using Kpz.Lab5.Desktop.Models;

namespace Kpz.Lab5.Desktop.ViewModels;

// Моделі рядків таблиць. На відміну від DTO-записів, сповіщають про зміну окремих полів,
// тож після збереження чи зміни статусу рядок оновлюється без перезавантаження списку.

public sealed partial class ClientItemViewModel : ObservableObject
{
    public int Id { get; init; }

    [ObservableProperty]
    public partial string FullName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Phone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? Email { get; set; }

    [ObservableProperty]
    public partial int AddressCount { get; set; }

    [ObservableProperty]
    public partial int RequestCount { get; set; }
}

public sealed partial class RequestItemViewModel : ObservableObject
{
    public int Id { get; init; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOverdue))]
    public partial DateOnly ScheduledDate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SlotText))]
    public partial TimeOnly SlotStart { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SlotText))]
    public partial TimeOnly SlotEnd { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOverdue))]
    public partial RequestStatus Status { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUrgent), nameof(IsHigh))]
    public partial RequestPriority Priority { get; set; }

    [ObservableProperty]
    public partial string ClientName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Address { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? TechnicianName { get; set; }

    [ObservableProperty]
    public partial decimal TotalAmount { get; set; }

    // Обчислювані властивості замість IValueConverter: поєднують кілька полів і містять
    // предметне правило (прострочена = дата минула, а заявку не закрито).
    public string SlotText => $"{SlotStart:HH\\:mm}–{SlotEnd:HH\\:mm}";

    public bool IsUrgent => Priority == RequestPriority.Urgent;
    public bool IsHigh => Priority == RequestPriority.High;

    public bool IsOverdue => ScheduledDate < DateOnly.FromDateTime(DateTime.Today)
                             && Status is not (RequestStatus.Completed or RequestStatus.Cancelled);
}
