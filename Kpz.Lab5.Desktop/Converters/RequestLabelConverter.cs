using System.Globalization;
using Avalonia.Data.Converters;
using Kpz.Lab5.Desktop.Models;

namespace Kpz.Lab5.Desktop.Converters;

/// <summary>
/// Перетворює статус або пріоритет заявки на український підпис. Суто презентаційне
/// перетворення в один бік: значення enum лишається у ViewModel, текст — лише у представленні.
/// </summary>
public sealed class RequestLabelConverter : IValueConverter
{
    public static readonly RequestLabelConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        RequestStatus status => RequestLabels.Of(status),
        RequestPriority priority => RequestLabels.Of(priority),
        null => string.Empty,
        _ => value.ToString(),
    };

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException("Підпис статусу не перетворюється назад у значення.");
}
