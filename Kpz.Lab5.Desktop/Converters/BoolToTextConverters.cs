using Avalonia.Data.Converters;

namespace Kpz.Lab5.Desktop.Converters;

/// <summary>Підписи для перемикачів, стан яких зберігається у ViewModel як bool.</summary>
public static class BoolToTextConverters
{
    public static readonly IValueConverter SortDirection =
        new FuncValueConverter<bool, string>(descending => descending ? "↓ Спадно" : "↑ Зростання");
}
