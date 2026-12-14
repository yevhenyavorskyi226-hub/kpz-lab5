using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kpz.Lab5.Desktop.Services;

/// <summary>Спільна частина HTTP-сервісів: серіалізація та перетворення ProblemDetails на ApiException.</summary>
public abstract class ApiClientBase(HttpClient http)
{
    // API серіалізує enum-и рядками (JsonStringEnumConverter у Program.cs лабораторної №3).
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    protected async Task<T> GetAsync<T>(string url, CancellationToken ct)
    {
        using var response = await http.GetAsync(url, ct);
        return await ReadAsync<T>(response, ct);
    }

    protected async Task<T> PostAsync<T>(string url, object body, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(url, body, Json, ct);
        return await ReadAsync<T>(response, ct);
    }

    protected async Task PutAsync(string url, object body, CancellationToken ct)
    {
        using var response = await http.PutAsJsonAsync(url, body, Json, ct);
        await EnsureSuccessAsync(response, ct);
    }

    protected async Task DeleteAsync(string url, CancellationToken ct)
    {
        using var response = await http.DeleteAsync(url, ct);
        await EnsureSuccessAsync(response, ct);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<T>(Json, ct)
               ?? throw new ApiException(response.StatusCode, "API повернуло порожню відповідь.");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        var problem = await TryReadProblemAsync(response, ct);
        throw new ApiException(response.StatusCode, Describe(response.StatusCode, problem));
    }

    private static async Task<ProblemBody?> TryReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemBody>(Json, ct);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return null; // тіло не ProblemDetails (наприклад, порожня відповідь 401)
        }
    }

    private static string Describe(HttpStatusCode status, ProblemBody? problem)
    {
        // Помилки валідації (400) містять перелік полів — показуємо перше повідомлення кожного.
        if (problem?.Errors is { Count: > 0 } errors)
            return string.Join(" ", errors.Values.Select(v => v.FirstOrDefault()).OfType<string>());

        var text = problem?.Detail ?? problem?.Title;
        return status switch
        {
            HttpStatusCode.Unauthorized => "Сесія завершилась. Увійдіть знову.",
            HttpStatusCode.Forbidden => "Недостатньо прав для цієї дії.",
            _ when text is not null => text,
            HttpStatusCode.NotFound => "Запис не знайдено — можливо, його вже видалено.",
            _ => $"Помилка API: {(int)status} {status}.",
        };
    }

    private sealed record ProblemBody(string? Title, string? Detail, Dictionary<string, string[]>? Errors);
}
