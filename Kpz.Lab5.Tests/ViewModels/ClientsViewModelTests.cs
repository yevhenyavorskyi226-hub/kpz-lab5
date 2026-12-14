using System.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Kpz.Lab5.Desktop.Mapping;
using Kpz.Lab5.Desktop.Models;
using Kpz.Lab5.Desktop.Services;
using Kpz.Lab5.Desktop.ViewModels;
using Kpz.Lab5.Tests.Fakes;

namespace Kpz.Lab5.Tests.ViewModels;

public class ClientsViewModelTests
{
    private readonly FakeClientService _clients = new();
    private readonly FakeRequestService _requests = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly StrongReferenceMessenger _messenger = new();

    private ClientsViewModel Create(IUserSession? session = null) => new(
        _clients, _requests, new FakeReferenceService(), new ClientMapper(), new RequestMapper(),
        _dialogs, session ?? FakeUserSession.Dispatcher(), _messenger);

    private async Task<ClientsViewModel> CreateWithSelectedClientAsync(IUserSession? session = null)
    {
        _clients.Items.Add(TestData.ClientRow(1));
        _clients.Details[1] = TestData.Client(1);
        var vm = Create(session);
        await vm.LoadCommand.ExecuteAsync(null);
        vm.SelectedClient = vm.Clients[0];
        await vm.DetailsTask;
        return vm;
    }

    // ---- Успішний сценарій ----

    [Fact]
    public async Task Load_ServiceReturnsPage_FillsCollectionAndPaging()
    {
        _clients.Items.AddRange([TestData.ClientRow(1, "Іван Петренко"), TestData.ClientRow(2, "Ольга Бондар")]);
        var vm = Create();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["Іван Петренко", "Ольга Бондар"], vm.Clients.Select(c => c.FullName));
        Assert.Equal(2, vm.TotalCount);
        Assert.False(vm.IsBusy);
        Assert.Null(vm.ErrorMessage);
        Assert.False(vm.IsEmpty);
    }

    [Fact]
    public async Task Load_EmptyResult_ShowsEmptyStateWithoutSelection()
    {
        var vm = Create();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Empty(vm.Clients);
        Assert.True(vm.IsEmpty);
        Assert.Null(vm.SelectedClient);
        Assert.False(vm.DeleteCommand.CanExecute(null));
    }

    [Fact]
    public async Task SelectClient_LoadsEditorAddressesAndRequests()
    {
        _requests.Items.Add(TestData.RequestRow(7));
        _requests.Details[7] = TestData.Request(7, RequestStatus.New) with { ClientId = 1 };

        var vm = await CreateWithSelectedClientAsync();

        Assert.NotNull(vm.Editor);
        Assert.Equal("Іван Петренко", vm.Editor!.FullName);
        Assert.False(vm.Editor.IsDirty); // завантажені значення — не зміни користувача
        Assert.Single(vm.Addresses);
        Assert.Equal(7, Assert.Single(vm.ClientRequests).Id);
        Assert.Equal(1, _requests.Queries.Last().ClientId);
    }

    [Fact]
    public async Task Save_ExistingClient_SendsTrimmedRequestAndUpdatesRowInPlace()
    {
        var vm = await CreateWithSelectedClientAsync();
        var row = vm.SelectedClient!;
        var changed = new List<string?>();
        row.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        vm.Editor!.FullName = "  Іван Петренко-Мельник ";
        vm.Editor.Email = "";
        await vm.SaveCommand.ExecuteAsync(null);

        var (id, dto) = Assert.Single(_clients.Updates);
        Assert.Equal(1, id);
        Assert.Equal("Іван Петренко-Мельник", dto.FullName);
        Assert.Null(dto.Email); // порожній необов'язковий e-mail іде як null
        Assert.Same(row, vm.SelectedClient); // той самий рядок, вибір не втрачено
        Assert.Equal("Іван Петренко-Мельник", row.FullName);
        Assert.Contains(nameof(ClientItemViewModel.FullName), changed); // рядок таблиці сповістив про зміну
        Assert.False(vm.Editor.IsDirty);
        Assert.False(vm.SaveCommand.CanExecute(null)); // збережено — зберігати нічого
    }

    // ---- Валідація і CanExecute ----

    [Fact]
    public async Task Save_InvalidPhone_CannotExecute_AndBecomesAvailableAfterFix()
    {
        var vm = await CreateWithSelectedClientAsync();
        var raised = 0;
        vm.SaveCommand.CanExecuteChanged += (_, _) => raised++;

        vm.Editor!.Phone = "0501234567";

        Assert.True(vm.Editor.HasErrors);
        Assert.Contains("+380XXXXXXXXX", vm.Editor.GetErrors(nameof(ClientEditModel.Phone)).Cast<object>().Single().ToString());
        Assert.False(vm.SaveCommand.CanExecute(null));

        vm.Editor.Phone = "+380501234567";

        Assert.False(vm.Editor.HasErrors);
        Assert.True(vm.SaveCommand.CanExecute(null));
        Assert.True(raised >= 2); // кнопка отримала сповіщення і про блокування, і про відновлення
    }

    [Theory]
    [InlineData("", "+380501234567", null)]                 // порожнє ПІБ
    [InlineData("Іван Петренко", "+38050", null)]           // телефон не за форматом
    [InlineData("Іван Петренко", "+380501234567", "ivan@")] // некоректний e-mail
    public void NewClient_InvalidForm_SaveIsBlocked(string name, string phone, string? email)
    {
        var vm = Create();
        vm.NewClientCommand.Execute(null);

        vm.Editor!.FullName = name;
        vm.Editor.Phone = phone;
        vm.Editor.Email = email;

        Assert.False(vm.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task NewClient_ValidForm_CreatesClientAndSelectsIt()
    {
        var vm = Create();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.NewClientCommand.Execute(null);
        Assert.False(vm.SaveCommand.CanExecute(null)); // порожня форма

        vm.Editor!.FullName = "Марія Гнатюк";
        vm.Editor.Phone = "+380671112233";
        Assert.True(vm.SaveCommand.CanExecute(null));
        await vm.SaveCommand.ExecuteAsync(null);
        await vm.DetailsTask;

        Assert.Equal("Марія Гнатюк", Assert.Single(_clients.Creates).FullName);
        Assert.Equal("Марія Гнатюк", vm.SelectedClient?.FullName);
        Assert.False(vm.IsNew);
        Assert.Equal(1, vm.TotalCount);
    }

    [Fact]
    public async Task Delete_IsAvailableOnlyForAdminWithSelection()
    {
        var dispatcherVm = await CreateWithSelectedClientAsync(FakeUserSession.Dispatcher());
        Assert.False(dispatcherVm.DeleteCommand.CanExecute(null));

        var adminVm = Create(FakeUserSession.Admin());
        await adminVm.LoadCommand.ExecuteAsync(null);
        Assert.False(adminVm.DeleteCommand.CanExecute(null)); // нічого не вибрано
        adminVm.SelectedClient = adminVm.Clients[0];
        Assert.True(adminVm.DeleteCommand.CanExecute(null));
    }

    [Fact]
    public async Task Delete_UserDeclinesConfirmation_ServiceIsNotCalled()
    {
        var vm = await CreateWithSelectedClientAsync(FakeUserSession.Admin());
        _dialogs.ConfirmResult = false;

        await vm.DeleteCommand.ExecuteAsync(null);

        Assert.Single(_dialogs.Confirmations);
        Assert.Empty(_clients.Deletes);
        Assert.Single(vm.Clients);
    }

    [Fact]
    public async Task Delete_Confirmed_RemovesRowAndClearsCard()
    {
        var vm = await CreateWithSelectedClientAsync(FakeUserSession.Admin());

        await vm.DeleteCommand.ExecuteAsync(null);

        Assert.Equal([1], _clients.Deletes);
        Assert.Empty(vm.Clients);
        Assert.Null(vm.SelectedClient);
        Assert.Null(vm.Editor);
    }

    // ---- Помилка сервісу ----

    [Fact]
    public async Task Load_ServiceFails_KeepsPreviousRows_SetsError_ResetsBusy()
    {
        _clients.Items.Add(TestData.ClientRow(1));
        var vm = Create();
        await vm.LoadCommand.ExecuteAsync(null);

        _clients.Error = new HttpRequestException("connection refused");
        await vm.LoadCommand.ExecuteAsync(null);

        Assert.False(vm.IsBusy);
        Assert.Contains("Немає з'єднання з API", vm.ErrorMessage);
        Assert.Single(vm.Clients); // попередні дані не зникли
        Assert.True(vm.LoadCommand.CanExecute(null)); // можна повторити
    }

    [Fact]
    public async Task Save_ServiceFails_KeepsEnteredValuesAndRow()
    {
        var vm = await CreateWithSelectedClientAsync();
        vm.Editor!.FullName = "Нове ім'я";
        _clients.Error = new ApiException(System.Net.HttpStatusCode.Conflict, "Телефон належить іншому клієнту.");

        await vm.SaveCommand.ExecuteAsync(null);

        Assert.False(vm.IsBusy);
        Assert.Equal("Не вдалося зберегти клієнта. Телефон належить іншому клієнту.", vm.ErrorMessage);
        Assert.Equal("Нове ім'я", vm.Editor.FullName); // введене не втрачено
        Assert.True(vm.Editor.IsDirty);
        Assert.Equal("Іван Петренко", vm.SelectedClient!.FullName); // рядок не змінився без збереження
        Assert.True(vm.SaveCommand.CanExecute(null));
    }

    // ---- Пошук, сортування, вибір після оновлення ----

    [Fact]
    public async Task Search_SendsTrimmedTextAndSort_FromFirstPage()
    {
        var vm = Create();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.Page = 3;
        vm.SearchText = "  петр ";

        await vm.SearchCommand.ExecuteAsync(null);

        var query = _clients.Queries.Last();
        Assert.Equal("петр", query.Search);
        Assert.Equal(1, query.Page);
        Assert.Equal("fullName", query.SortBy);
        Assert.Equal(SortDirection.Asc, query.SortDir);
    }

    [Fact]
    public async Task ChangingSort_ReloadsWithNewFieldAndDirection()
    {
        var vm = Create();
        await vm.LoadCommand.ExecuteAsync(null);

        vm.SortField = vm.SortFields.Single(f => f.Value == "phone");
        vm.SortDescending = true;

        var query = _clients.Queries.Last();
        Assert.Equal("phone", query.SortBy);
        Assert.Equal(SortDirection.Desc, query.SortDir);
    }

    [Fact]
    public async Task Reload_SelectedClientStillPresent_SelectionIsKept()
    {
        var vm = await CreateWithSelectedClientAsync();
        _clients.Items.Add(TestData.ClientRow(2, "Ольга Бондар"));

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(1, vm.SelectedClient?.Id);
        Assert.NotNull(vm.Editor);
    }

    [Fact]
    public async Task Reload_SelectedClientFilteredOut_SelectionAndCardAreReset()
    {
        var vm = await CreateWithSelectedClientAsync();
        _clients.Items.Clear();
        _clients.Items.Add(TestData.ClientRow(2, "Ольга Бондар"));

        await vm.SearchCommand.ExecuteAsync(null);

        Assert.Null(vm.SelectedClient);
        Assert.Null(vm.Editor);
        Assert.Empty(vm.Addresses);
    }

    // ---- Залежні сутності та діалоги ----

    [Fact]
    public async Task AddAddress_DialogConfirmed_AddsAddressAndUpdatesRowCounter()
    {
        var vm = await CreateWithSelectedClientAsync();
        var before = vm.SelectedClient!.AddressCount;
        _dialogs.NextResult = new CreateAddressDto("Київ", "вул. Хрещатик", "1", null);

        await vm.AddAddressCommand.ExecuteAsync(null);

        Assert.Equal(1, Assert.Single(_clients.AddedAddresses).ClientId);
        Assert.Equal(2, vm.Addresses.Count);
        Assert.Equal(before + 1, vm.SelectedClient.AddressCount);
    }

    [Fact]
    public async Task AddAddress_DialogCancelled_NothingIsSent()
    {
        var vm = await CreateWithSelectedClientAsync();
        _dialogs.NextResult = null;

        await vm.AddAddressCommand.ExecuteAsync(null);

        Assert.Empty(_clients.AddedAddresses);
        Assert.Single(vm.Addresses);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task OpenRequest_SendsNavigationMessage()
    {
        var vm = await CreateWithSelectedClientAsync();
        OpenRequestMessage? received = null;
        _messenger.Register<OpenRequestMessage>(this, (_, m) => received = m);

        vm.OpenRequestCommand.Execute(new RequestItemViewModel { Id = 42 });

        Assert.Equal(42, received?.RequestId);
    }
}
