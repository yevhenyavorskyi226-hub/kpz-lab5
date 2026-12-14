namespace Kpz.Lab5.Desktop.Models;

/// <summary>Українські назви статусів і пріоритетів (ті самі, що в клієнті лабораторної №4).</summary>
public static class RequestLabels
{
    public static string Of(RequestStatus status) => status switch
    {
        RequestStatus.New => "Нова",
        RequestStatus.Assigned => "Призначена",
        RequestStatus.InProgress => "У роботі",
        RequestStatus.Completed => "Виконана",
        RequestStatus.Cancelled => "Скасована",
        _ => status.ToString(),
    };

    public static string Of(RequestPriority priority) => priority switch
    {
        RequestPriority.Low => "Низький",
        RequestPriority.Normal => "Звичайний",
        RequestPriority.High => "Високий",
        RequestPriority.Urgent => "Терміновий",
        _ => priority.ToString(),
    };
}

/// <summary>Пункт випадного списку: значення та підпис. Value = null означає «усі».</summary>
public sealed record Option<T>(T Value, string Label)
{
    public override string ToString() => Label;
}

/// <summary>Набори пунктів для випадних списків екранів заявок.</summary>
public static class RequestOptions
{
    public static IReadOnlyList<RequestPriority> Priorities { get; } = Enum.GetValues<RequestPriority>();

    public static IReadOnlyList<Option<RequestStatus?>> StatusFilters { get; } =
        [new(null, "Усі статуси"), .. Enum.GetValues<RequestStatus>().Select(s => new Option<RequestStatus?>(s, RequestLabels.Of(s)))];

    /// <summary>Поля сортування, які дозволяє API (RequestQuery.SortFields).</summary>
    public static IReadOnlyList<Option<string>> SortFields { get; } =
    [
        new("scheduledDate", "За датою виїзду"),
        new("priority", "За пріоритетом"),
        new("totalAmount", "За сумою"),
        new("createdAt", "За датою створення"),
        new("id", "За номером"),
    ];
}
