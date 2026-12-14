using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Kpz.Lab5.Desktop.Models;

/// <summary>
/// Модель редагування форми: правила DataAnnotations, INotifyDataErrorInfo (через ObservableValidator)
/// і ознака незбережених змін.
/// </summary>
public abstract class EditModelBase : ObservableValidator
{
    private bool _isDirty;

    /// <summary>Чи змінював користувач поля після завантаження або останнього збереження.</summary>
    public bool IsDirty
    {
        get => _isDirty;
        private set => SetProperty(ref _isDirty, value);
    }

    public void MarkClean() => IsDirty = false;

    /// <summary>Прибирає показані помилки (наприклад, для форми лише для читання).</summary>
    public void ClearValidation() => ClearErrors();

    /// <summary>Перевіряє всі правила й показує помилки біля полів (перед збереженням).</summary>
    public bool Validate()
    {
        ValidateAllProperties();
        return !HasErrors;
    }

    /// <summary>
    /// Тиха перевірка без показу помилок: для CanExecute, коли користувач ще не торкався
    /// обов'язкових полів нової форми. Працює лише з пам'яттю, без вводу-виводу.
    /// </summary>
    public bool CheckIsValid()
        => !HasErrors && Validator.TryValidateObject(this, new ValidationContext(this), null, validateAllProperties: true);

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is not (nameof(IsDirty) or nameof(HasErrors)))
            IsDirty = true;
    }
}
