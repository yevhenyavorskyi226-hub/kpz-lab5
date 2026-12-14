using System.Globalization;
using Avalonia;

namespace Kpz.Lab5.Desktop;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        // Дати, числа й суми — в українському форматі незалежно від мови системи.
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("uk-UA");
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            // Помилки форм повідомляє ObservableValidator (INotifyDataErrorInfo), тому перевірку
            // DataAnnotations з боку Avalonia (WithDataAnnotationsValidation) свідомо не вмикаємо — інакше
            // ті самі атрибути перевірялися б двічі й повідомлення дублювалися.
            .LogToTrace();
}
