using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;

namespace Kpz.Lab5.Desktop.Controls;

/// <summary>
/// Поле пошуку з кнопками «Знайти» й «Очистити». Дані й дія приходять ззовні через
/// StyledProperty (Text, PlaceholderText, Command); власний DataContext контрол не задає.
/// </summary>
public partial class SearchBox : UserControl
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<SearchBox, string?>(nameof(Text), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<SearchBox, string?>(nameof(PlaceholderText), "Пошук…");

    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<SearchBox, ICommand?>(nameof(Command));

    public SearchBox()
    {
        InitializeComponent();
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string? PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    // Суто візуальна поведінка контрола: очистити поле й повторити пошук тією ж командою.
    private void OnClearClick(object? sender, RoutedEventArgs e)
    {
        Text = string.Empty;
        if (Command?.CanExecute(null) == true)
            Command.Execute(null);
        Input.Focus();
    }
}
