using CommunityToolkit.Mvvm.ComponentModel;

namespace Kpz.Lab5.Desktop.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
}

/// <summary>Сторінка головного вікна (пункт навігації).</summary>
public abstract partial class PageViewModel : ViewModelBase
{
    public abstract string Title { get; }

    /// <summary>Сторінка показана. Представлення всіх сторінок живуть увесь сеанс, тому вибір,
    /// прокрутка й незбережені зміни зберігаються при переході між розділами.</summary>
    [ObservableProperty]
    public partial bool IsActive { get; set; }

    /// <summary>Викликається, коли сторінку вперше показують; завантажує дані.</summary>
    public abstract Task ActivateAsync();
}
