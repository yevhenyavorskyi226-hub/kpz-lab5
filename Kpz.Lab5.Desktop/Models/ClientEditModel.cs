using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Kpz.Lab5.Desktop.Models;

/// <summary>Форма клієнта. Правила збігаються з CreateClientDto/UpdateClientDto на сервері.</summary>
public sealed partial class ClientEditModel : EditModelBase
{
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Вкажіть ПІБ клієнта.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "ПІБ має містити від 2 до 150 символів.")]
    public partial string FullName { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Вкажіть телефон.")]
    [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон має бути у форматі +380XXXXXXXXX.")]
    public partial string Phone { get; set; } = string.Empty;

    // RegularExpressionAttribute пропускає порожній рядок, тож e-mail лишається необов'язковим.
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Некоректна адреса e-mail.")]
    [StringLength(256, ErrorMessage = "E-mail не може бути довшим за 256 символів.")]
    public partial string? Email { get; set; }
}
