namespace Kpz.Lab5.Desktop.Services;

/// <summary>
/// Адреси бекенду лабораторної №3. Тут лише публічні значення: клієнт kpz-desktop —
/// публічний (PKCE), секретів у застосунку немає. Змінні середовища дозволяють перенаправити
/// застосунок на інший стенд без перезбирання.
/// </summary>
public sealed record AppSettings(Uri ApiBaseUrl, Uri Authority, string ClientId, Uri RedirectUri)
{
    public static AppSettings FromEnvironment() => new(
        ApiBaseUrl: new Uri(Environment.GetEnvironmentVariable("KPZ_API_URL") ?? "http://localhost:5080/"),
        Authority: new Uri(Environment.GetEnvironmentVariable("KPZ_AUTHORITY") ?? "http://localhost:8080/realms/kpz/"),
        ClientId: "kpz-desktop",
        // RFC 8252: нативний застосунок приймає код авторизації на loopback-адресі.
        RedirectUri: new Uri("http://127.0.0.1:47821/callback"));
}
