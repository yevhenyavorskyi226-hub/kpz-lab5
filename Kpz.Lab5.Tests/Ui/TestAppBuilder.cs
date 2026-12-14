using Avalonia;
using Avalonia.Headless;
using Kpz.Lab5.Desktop;

[assembly: AvaloniaTestApplication(typeof(Kpz.Lab5.Tests.Ui.TestAppBuilder))]

namespace Kpz.Lab5.Tests.Ui;

/// <summary>
/// Справжній App (теми, стилі, DataTemplates) на headless-платформі: вікна створюються в пам'яті,
/// без дисплея. Корінь композиції не запускається — для headless немає desktop lifetime,
/// тож ViewModel у UI-тестах отримують fake-сервіси.
/// </summary>
public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
