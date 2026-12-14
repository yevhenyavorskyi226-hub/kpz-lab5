using System.Net;

namespace Kpz.Lab5.Desktop.Services;

/// <summary>Помилка, яку повернуло API (ProblemDetails), з уже зрозумілим для користувача текстом.</summary>
public sealed class ApiException(HttpStatusCode statusCode, string message) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}

/// <summary>Маркер доступу відсутній або його не вдалося оновити — потрібен повторний вхід.</summary>
public sealed class AuthenticationRequiredException(string message) : Exception(message);

public static class ErrorText
{
    /// <summary>Перетворює виняток сервісу на повідомлення для рядка помилки екрана.</summary>
    public static string From(Exception ex) => ex switch
    {
        ApiException api => api.Message,
        AuthenticationRequiredException auth => auth.Message,
        HttpRequestException => "Немає з'єднання з API. Перевірте, чи запущено бекенд лабораторної №3.",
        TaskCanceledException or TimeoutException => "Сервер не відповів вчасно. Спробуйте ще раз.",
        _ => ex.Message,
    };
}
