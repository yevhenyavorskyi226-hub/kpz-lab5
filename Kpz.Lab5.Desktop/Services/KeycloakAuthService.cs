using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kpz.Lab5.Desktop.Services;

public interface IAuthService
{
    /// <summary>Вхід через системний браузер (Authorization Code + PKCE, RFC 8252).</summary>
    Task LoginAsync(CancellationToken ct);

    /// <summary>Чинний маркер доступу; за потреби оновлює його через refresh_token.</summary>
    Task<string> GetAccessTokenAsync(CancellationToken ct);

    Task LogoutAsync();
}

/// <summary>Відкриття адреси в системному браузері — окремо, щоб службу входу можна було перевірити без браузера.</summary>
public interface IBrowserLauncher
{
    void Open(Uri uri);
}

public sealed class SystemBrowserLauncher : IBrowserLauncher
{
    // UseShellExecute відкриває адресу браузером за замовчуванням (на macOS — через open).
    public void Open(Uri uri) => Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
}

public sealed class KeycloakAuthService(
    IHttpClientFactory httpFactory, IBrowserLauncher browser, UserSession session, AppSettings settings) : IAuthService
{
    public const string HttpClientName = "keycloak";
    private static readonly TimeSpan LoginTimeout = TimeSpan.FromMinutes(3);

    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private TokenSet? _tokens;

    public async Task LoginAsync(CancellationToken ct)
    {
        var verifier = Base64Url(RandomNumberGenerator.GetBytes(32));
        var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var state = Base64Url(RandomNumberGenerator.GetBytes(16));

        using var listener = new HttpListener();
        listener.Prefixes.Add($"{settings.RedirectUri.GetLeftPart(UriPartial.Authority)}/");
        try
        {
            listener.Start();
        }
        catch (HttpListenerException ex)
        {
            throw new AuthenticationRequiredException($"Не вдалося відкрити порт {settings.RedirectUri.Port} для входу: {ex.Message}");
        }

        browser.Open(new Uri(settings.Authority, "protocol/openid-connect/auth" + Query.Build(
            ("client_id", settings.ClientId), ("response_type", "code"), ("scope", "openid profile"),
            ("redirect_uri", settings.RedirectUri.AbsoluteUri), ("state", state),
            ("code_challenge", challenge), ("code_challenge_method", "S256"),
            // Завжди показувати форму входу, щоб можна було змінити користувача (диспетчер/майстер).
            ("prompt", "login"))));

        var code = await WaitForCodeAsync(listener, state, ct);
        var tokens = await RequestTokensAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = settings.RedirectUri.AbsoluteUri,
            ["client_id"] = settings.ClientId,
            ["code_verifier"] = verifier,
        }, ct);
        Apply(tokens);
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken ct)
    {
        var current = _tokens ?? throw new AuthenticationRequiredException("Потрібно увійти в систему.");
        if (current.ExpiresAt > DateTimeOffset.UtcNow.AddSeconds(30))
            return current.AccessToken;

        await _refreshLock.WaitAsync(ct);
        try
        {
            // Поки чекали на блокування, маркер міг оновити інший запит.
            current = _tokens ?? throw new AuthenticationRequiredException("Потрібно увійти в систему.");
            if (current.ExpiresAt > DateTimeOffset.UtcNow.AddSeconds(30))
                return current.AccessToken;

            try
            {
                Apply(await RequestTokensAsync(new Dictionary<string, string>
                {
                    ["grant_type"] = "refresh_token",
                    ["refresh_token"] = current.RefreshToken,
                    ["client_id"] = settings.ClientId,
                }, ct));
                return _tokens!.AccessToken;
            }
            catch (ApiException)
            {
                _tokens = null;
                session.SignOut();
                throw new AuthenticationRequiredException("Сесія завершилась. Увійдіть знову.");
            }
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public async Task LogoutAsync()
    {
        var tokens = _tokens;
        _tokens = null;
        session.SignOut();
        if (tokens is null)
            return;

        try
        {
            // Публічний клієнт завершує сесію Keycloak, передаючи refresh_token.
            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = settings.ClientId,
                ["refresh_token"] = tokens.RefreshToken,
            });
            using var response = await httpFactory.CreateClient(HttpClientName)
                .PostAsync(new Uri(settings.Authority, "protocol/openid-connect/logout"), content);
        }
        catch (HttpRequestException)
        {
            // Локальну сесію вже очищено; недоступний Keycloak не повинен блокувати вихід.
        }
    }

    private static async Task<string> WaitForCodeAsync(HttpListener listener, string expectedState, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(LoginTimeout);
        // GetContextAsync не приймає токен скасування — зупинка слухача перериває очікування.
        await using var _ = timeout.Token.Register(listener.Stop);

        while (true)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
            {
                ct.ThrowIfCancellationRequested();
                throw new AuthenticationRequiredException("Час очікування входу минув. Спробуйте ще раз.");
            }

            if (context.Request.Url?.AbsolutePath != "/callback")
            {
                context.Response.StatusCode = 404;
                context.Response.Close();
                continue; // наприклад, запит браузера на /favicon.ico
            }

            var query = context.Request.QueryString;
            var error = query["error_description"] ?? query["error"];
            var code = query["code"];
            var valid = error is null && code is not null && query["state"] == expectedState;
            await RespondAsync(context.Response, valid
                ? "Вхід виконано. Поверніться до застосунку «Виїзний сервіс»."
                : "Вхід не вдався. Поверніться до застосунку й спробуйте ще раз.");

            if (!valid)
                throw new AuthenticationRequiredException(error is null
                    ? "Відповідь Keycloak не пройшла перевірку (state)."
                    : $"Keycloak відхилив вхід: {error}");
            return code!;
        }
    }

    private static async Task RespondAsync(HttpListenerResponse response, string message)
    {
        var html = $"<!doctype html><html lang=\"uk\"><meta charset=\"utf-8\"><title>Виїзний сервіс</title>"
                   + $"<body style=\"font-family:sans-serif;padding:3rem\"><h2>{WebUtility.HtmlEncode(message)}</h2></body></html>";
        var bytes = Encoding.UTF8.GetBytes(html);
        response.ContentType = "text/html; charset=utf-8";
        response.ContentLength64 = bytes.Length;
        await response.OutputStream.WriteAsync(bytes);
        response.Close();
    }

    private async Task<TokenResponse> RequestTokensAsync(Dictionary<string, string> form, CancellationToken ct)
    {
        using var content = new FormUrlEncodedContent(form);
        using var response = await httpFactory.CreateClient(HttpClientName)
            .PostAsync(new Uri(settings.Authority, "protocol/openid-connect/token"), content, ct);
        if (!response.IsSuccessStatusCode)
            throw new ApiException(response.StatusCode, "Keycloak не видав маркер доступу.");

        return await response.Content.ReadFromJsonAsync<TokenResponse>(ct)
               ?? throw new ApiException(response.StatusCode, "Порожня відповідь Keycloak.");
    }

    private void Apply(TokenResponse response)
    {
        _tokens = new TokenSet(response.AccessToken, response.RefreshToken,
            DateTimeOffset.UtcNow.AddSeconds(response.ExpiresIn));

        var claims = ReadPayload(response.AccessToken);
        session.SignIn(
            claims.PreferredUsername ?? "?",
            claims.Name,
            claims.Roles ?? []);
    }

    /// <summary>
    /// Читає корисне навантаження JWT лише для відображення імені й ролей в інтерфейсі.
    /// Підпис перевіряє API — клієнт маркеру не довіряє для рішень безпеки.
    /// </summary>
    internal static AccessTokenClaims ReadPayload(string jwt)
    {
        var parts = jwt.Split('.');
        if (parts.Length != 3)
            throw new AuthenticationRequiredException("Keycloak повернув некоректний маркер.");

        var payload = parts[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        return JsonSerializer.Deserialize<AccessTokenClaims>(Convert.FromBase64String(payload))
               ?? throw new AuthenticationRequiredException("Keycloak повернув некоректний маркер.");
    }

    private static string Base64Url(byte[] bytes)
        => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private sealed record TokenSet(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt);

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);

    internal sealed record AccessTokenClaims(
        [property: JsonPropertyName("preferred_username")] string? PreferredUsername,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("roles")] string[]? Roles);
}

/// <summary>Додає маркер доступу до кожного запиту API.</summary>
public sealed class BearerTokenHandler(IAuthService auth) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        request.Headers.Authorization = new("Bearer", await auth.GetAccessTokenAsync(ct));
        return await base.SendAsync(request, ct);
    }
}
