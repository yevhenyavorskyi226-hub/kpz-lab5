using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CommunityToolkit.Mvvm.Messaging;
using Kpz.Lab5.Desktop.Mapping;
using Kpz.Lab5.Desktop.Services;
using Kpz.Lab5.Desktop.ViewModels;
using Kpz.Lab5.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Kpz.Lab5.Desktop;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = ConfigureServices(AppSettings.FromEnvironment()).BuildServiceProvider();
            desktop.MainWindow = new MainWindow
            {
                DataContext = services.GetRequiredService<MainViewModel>(),
            };
            desktop.Exit += (_, _) => services.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Корінь композиції: єдине місце, де інтерфейси зіставляються з реалізаціями.</summary>
    public static ServiceCollection ConfigureServices(AppSettings settings)
    {
        var services = new ServiceCollection();

        services.AddSingleton(settings);
        services.AddSingleton<UserSession>();
        services.AddSingleton<IUserSession>(sp => sp.GetRequiredService<UserSession>());
        services.AddSingleton<IBrowserLauncher, SystemBrowserLauncher>();
        services.AddSingleton<IAuthService, KeycloakAuthService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);

        // Перетворювачі Mapperly не мають стану — достатньо одного екземпляра.
        services.AddSingleton<ClientMapper>();
        services.AddSingleton<RequestMapper>();

        // HTTP: Keycloak — без маркера; API — з BearerTokenHandler і спільною базовою адресою.
        services.AddHttpClient(KeycloakAuthService.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(15));
        services.AddTransient<BearerTokenHandler>();
        services.AddHttpClient<IClientService, ClientApiService>(c => ConfigureApi(c, settings))
            .AddHttpMessageHandler<BearerTokenHandler>();
        services.AddHttpClient<IRequestService, RequestApiService>(c => ConfigureApi(c, settings))
            .AddHttpMessageHandler<BearerTokenHandler>();
        // Типізований клієнт за замовчуванням тимчасовий; довідник кешує майстрів, тому —
        // один екземпляр на сесію застосунку поверх HttpClient із фабрики.
        services.AddHttpClient(nameof(ReferenceApiService), c => ConfigureApi(c, settings))
            .AddHttpMessageHandler<BearerTokenHandler>();
        services.AddSingleton<IReferenceService>(sp => new ReferenceApiService(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(ReferenceApiService))));

        services.AddTransient<LoginViewModel>();
        services.AddTransient<RequestDetailsViewModel>();
        services.AddTransient<RequestsViewModel>();
        services.AddTransient<ClientsViewModel>();
        services.AddSingleton<Func<RequestsViewModel>>(sp => sp.GetRequiredService<RequestsViewModel>);
        services.AddSingleton<Func<ClientsViewModel>>(sp => sp.GetRequiredService<ClientsViewModel>);
        services.AddSingleton<MainViewModel>();

        return services;
    }

    private static void ConfigureApi(HttpClient client, AppSettings settings)
    {
        client.BaseAddress = settings.ApiBaseUrl;
        client.Timeout = TimeSpan.FromSeconds(30);
    }
}
