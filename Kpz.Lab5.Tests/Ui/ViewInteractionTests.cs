using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Messaging;
using Kpz.Lab5.Desktop.Controls;
using Kpz.Lab5.Desktop.Mapping;
using Kpz.Lab5.Desktop.Models;
using Kpz.Lab5.Desktop.ViewModels;
using Kpz.Lab5.Desktop.ViewModels.Dialogs;
using Kpz.Lab5.Desktop.Views;
using Kpz.Lab5.Desktop.Views.Dialogs;
using Kpz.Lab5.Tests.Fakes;

namespace Kpz.Lab5.Tests.Ui;

/// <summary>
/// Перевірки представлень у headless-режимі: клавіатура, фокус, зміна розміру, візуальний стан.
/// Окремо від тестів ViewModel — тут створюються справжні вікна й AXAML.
/// </summary>
public class ViewInteractionTests
{
    private readonly FakeClientService _clients = new();
    private readonly FakeRequestService _requests = new();

    private async Task<(Window Window, ClientsViewModel Vm)> ShowClientsAsync(string clientName = "Іван Петренко")
    {
        _clients.Items.Add(TestData.ClientRow(1, clientName));
        _clients.Details[1] = TestData.Client(1, clientName);
        var vm = new ClientsViewModel(_clients, _requests, new FakeReferenceService(), new ClientMapper(),
            new RequestMapper(), new FakeDialogService(), FakeUserSession.Admin(), new StrongReferenceMessenger());
        var window = new Window { Width = 1200, Height = 800, Content = new ClientsView { DataContext = vm } };
        window.Show();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.SelectedClient = vm.Clients[0]; // як клік по рядку: представлення вже створене
        await vm.DetailsTask;
        Dispatcher.UIThread.RunJobs();
        return (window, vm);
    }

    private static T Find<T>(Visual root, string name) where T : Control
        => root.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    private static void Press(Window window, Key key, PhysicalKey physical, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPress(key, modifiers, physical, null);
        window.KeyRelease(key, modifiers, physical, null);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public async Task ClientForm_TabMovesFocusThroughFieldsInOrder()
    {
        var (window, _) = await ShowClientsAsync();
        var fullName = Find<TextBox>(window, "FullNameBox");
        fullName.Focus();

        Press(window, Key.Tab, PhysicalKey.Tab);
        Assert.Same(Find<TextBox>(window, "PhoneBox"), window.FocusManager?.GetFocusedElement());

        Press(window, Key.Tab, PhysicalKey.Tab);
        Assert.Same(Find<TextBox>(window, "EmailBox"), window.FocusManager?.GetFocusedElement());
    }

    [AvaloniaFact]
    public async Task ClientForm_TypingInvalidPhoneDisablesSave_CtrlSSavesAfterFix()
    {
        var (window, vm) = await ShowClientsAsync();
        var phone = Find<TextBox>(window, "PhoneBox");
        phone.Focus();
        phone.SelectAll();
        window.KeyTextInput("123");
        Dispatcher.UIThread.RunJobs();

        Assert.True(vm.Editor!.HasErrors);
        Assert.True(DataValidationErrors.GetHasErrors(phone)); // помилка показана біля поля
        Press(window, Key.S, PhysicalKey.S, RawInputModifiers.Control);
        Assert.Empty(_clients.Updates); // Ctrl+S не зберігає некоректні дані

        phone.SelectAll();
        window.KeyTextInput("+380671234567");
        Dispatcher.UIThread.RunJobs();
        Press(window, Key.S, PhysicalKey.S, RawInputModifiers.Control);

        Assert.False(DataValidationErrors.GetHasErrors(phone));
        Assert.Equal("+380671234567", Assert.Single(_clients.Updates).Dto.Phone);
    }

    [AvaloniaFact]
    public async Task SearchBox_EnterRunsSearchCommand()
    {
        var (window, _) = await ShowClientsAsync();
        var search = window.GetVisualDescendants().OfType<SearchBox>().Single();
        var input = Find<TextBox>(search, "Input");
        input.Focus();
        window.KeyTextInput("Бондар");
        var before = _clients.Queries.Count;

        Press(window, Key.Enter, PhysicalKey.Enter);

        Assert.Equal(before + 1, _clients.Queries.Count);
        Assert.Equal("Бондар", _clients.Queries.Last().Search);
    }

    [AvaloniaFact]
    public async Task Resize_TableAndCardShareWidth_LongNameDoesNotOverflow()
    {
        var (window, _) = await ShowClientsAsync(new string('Д', 40) + " " + new string('Ж', 60));
        var grid = Find<DataGrid>(window, "ClientsGrid");

        window.Width = 1000;
        Dispatcher.UIThread.RunJobs();
        var narrow = grid.Bounds.Width;

        window.Width = 1600;
        Dispatcher.UIThread.RunJobs();
        var wide = grid.Bounds.Width;

        Assert.True(wide > narrow, $"таблиця має розширюватися: {narrow} → {wide}");
        Assert.True(narrow >= 420, "мінімальна ширина таблиці зберігається");
        var form = Find<TextBox>(window, "FullNameBox");
        var formRight = form.TranslatePoint(new Point(form.Bounds.Width, 0), window)!.Value.X;
        Assert.True(formRight <= window.Bounds.Width, "довге ПІБ не виштовхує форму за межі вікна");
    }

    [AvaloniaFact]
    public async Task Reload_WithRealDataGrid_KeepsSelectedRowAndCard()
    {
        var (window, vm) = await ShowClientsAsync();
        var grid = Find<DataGrid>(window, "ClientsGrid");

        await vm.LoadCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1, vm.SelectedClient?.Id);
        Assert.Same(vm.SelectedClient, grid.SelectedItem);
        Assert.NotNull(vm.Editor);
    }

    [AvaloniaFact]
    public async Task RequestCard_WithMaterials_RendersWithoutWritingFormattedTextBack()
    {
        // Регресія: Run.Text в Avalonia 12 прив'язується TwoWay за замовчуванням, і StringFormat
        // записував відформатований рядок назад у DTO — цикл оновлень до переповнення стека.
        var material = new RequestMaterialDto(1, "PIPE-20", "Труба", 2, 45m);
        _requests.Details[5] = TestData.Request(5, RequestStatus.InProgress) with { Materials = [material] };
        var details = new RequestDetailsViewModel(_requests, new FakeReferenceService(), new RequestMapper(),
            new FakeDialogService(), FakeUserSession.Technician());
        var window = new Window { Width = 600, Height = 900, Content = new RequestDetailsView { DataContext = details } };
        window.Show();

        await details.LoadAsync(5, CancellationToken.None);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("PIPE-20", Assert.Single(details.Materials).Code);
    }

    [AvaloniaFact]
    public void MainWindow_DeclaresMinimumSize()
    {
        var window = new MainWindow();

        Assert.Equal(1000, window.MinWidth);
        Assert.Equal(640, window.MinHeight);
    }

    [AvaloniaFact]
    public void StatusBadge_SetsPseudoClassForStatus()
    {
        var badge = new StatusBadge { Status = RequestStatus.InProgress };
        var window = new Window { Content = badge };
        window.Show();

        Assert.Contains(":inprogress", badge.Classes);
        badge.Status = RequestStatus.Completed;

        Assert.Contains(":completed", badge.Classes);
        Assert.DoesNotContain(":inprogress", badge.Classes);
    }

    [AvaloniaFact]
    public void DialogWindow_EscapeCancels_AndFocusStartsOnSafeButton()
    {
        var dialog = new ConfirmDialogViewModel("Видалення", "Видалити?", "Видалити", isDanger: true);
        object? result = "не закрито";
        dialog.CloseRequested += r => result = r;
        var window = new DialogWindow { DataContext = dialog };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Скасувати", (window.FocusManager?.GetFocusedElement() as Button)?.Content);

        Press(window, Key.Escape, PhysicalKey.Escape);

        Assert.Null(result);
    }
}
