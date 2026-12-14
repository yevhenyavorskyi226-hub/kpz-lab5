namespace Kpz.Lab5.Desktop.ViewModels;

/// <summary>Запит відкрити заявку на екрані «Заявки» (надсилає екран клієнта, обробляє головне вікно).</summary>
public sealed record OpenRequestMessage(int RequestId);
