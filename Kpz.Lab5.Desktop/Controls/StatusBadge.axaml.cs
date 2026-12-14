using Avalonia;
using Avalonia.Controls;
using Kpz.Lab5.Desktop.Models;

namespace Kpz.Lab5.Desktop.Controls;

/// <summary>
/// Позначка статусу заявки. Колір не задається в коді: контрол лише вмикає псевдоклас
/// (:new, :assigned, :inprogress, :completed, :cancelled), а вигляд описують стилі (Resources/Styles.axaml).
/// </summary>
public partial class StatusBadge : UserControl
{
    public static readonly StyledProperty<RequestStatus?> StatusProperty =
        AvaloniaProperty.Register<StatusBadge, RequestStatus?>(nameof(Status));

    public StatusBadge()
    {
        InitializeComponent();
    }

    public RequestStatus? Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != StatusProperty)
            return;

        var status = change.GetNewValue<RequestStatus?>();
        PseudoClasses.Set(":new", status == RequestStatus.New);
        PseudoClasses.Set(":assigned", status == RequestStatus.Assigned);
        PseudoClasses.Set(":inprogress", status == RequestStatus.InProgress);
        PseudoClasses.Set(":completed", status == RequestStatus.Completed);
        PseudoClasses.Set(":cancelled", status == RequestStatus.Cancelled);
    }
}
