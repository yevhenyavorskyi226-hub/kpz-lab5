using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Kpz.Lab5.Desktop.ViewModels.Dialogs;
using Kpz.Lab5.Desktop.Views.Dialogs;

namespace Kpz.Lab5.Desktop.Services;

/// <summary>Діалоги як намір ViewModel: модель не знає про Window, а в тестах діалог підміняє fake.</summary>
public interface IDialogService
{
    Task<bool> ConfirmAsync(string title, string message, string confirmText = "Так", bool isDanger = false);

    /// <summary>Показує модальну форму; повертає результат або null, якщо користувач скасував.</summary>
    Task<TResult?> ShowAsync<TModel, TResult>(FormDialogViewModel<TModel, TResult> dialog)
        where TModel : Models.EditModelBase
        where TResult : class;
}

/// <summary>Реалізація для настільного застосунку: одне вікно DialogWindow, вміст — за DataTemplate.</summary>
public sealed class DialogService : IDialogService
{
    public async Task<bool> ConfirmAsync(string title, string message, string confirmText = "Так", bool isDanger = false)
        => await ShowCoreAsync(new ConfirmDialogViewModel(title, message, confirmText, isDanger)) is true;

    public async Task<TResult?> ShowAsync<TModel, TResult>(FormDialogViewModel<TModel, TResult> dialog)
        where TModel : Models.EditModelBase
        where TResult : class
        => await ShowCoreAsync(dialog) as TResult;

    private static async Task<object?> ShowCoreAsync(DialogViewModel dialog)
    {
        var owner = FindOwner() ?? throw new InvalidOperationException("Немає вікна-власника для діалогу.");
        var window = new DialogWindow { DataContext = dialog };
        void OnClose(object? result) => window.Close(result);

        dialog.CloseRequested += OnClose;
        try
        {
            return await window.ShowDialog<object?>(owner);
        }
        finally
        {
            dialog.CloseRequested -= OnClose;
        }
    }

    // Власник — активне вікно, щоб діалог, відкритий з іншого діалогу, з'являвся над ним.
    private static Window? FindOwner()
        => Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
            ? desktop.Windows.LastOrDefault(w => w.IsActive) ?? desktop.MainWindow
            : null;
}
