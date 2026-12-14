using System.Net;
using Kpz.Lab5.Desktop.Mapping;
using Kpz.Lab5.Desktop.Models;
using Kpz.Lab5.Desktop.Services;
using Kpz.Lab5.Desktop.ViewModels;
using Kpz.Lab5.Desktop.ViewModels.Dialogs;
using Kpz.Lab5.Tests.Fakes;

namespace Kpz.Lab5.Tests.ViewModels;

public class RequestsViewModelTests
{
    private readonly FakeRequestService _requests = new();
    private readonly FakeDialogService _dialogs = new();

    private RequestsViewModel Create(IUserSession? session = null)
    {
        session ??= FakeUserSession.Dispatcher();
        var mapper = new RequestMapper();
        var details = new RequestDetailsViewModel(_requests, new FakeReferenceService(), mapper, _dialogs, session);
        return new RequestsViewModel(_requests, mapper, details, session);
    }

    private async Task<RequestsViewModel> CreateWithSelectedAsync(RequestDto request, IUserSession? session = null)
    {
        _requests.Items.Add(TestData.RequestRow(request.Id, request.Status));
        _requests.Details[request.Id] = request;
        var vm = Create(session);
        await vm.LoadCommand.ExecuteAsync(null);
        vm.SelectedRequest = vm.Requests.Single(r => r.Id == request.Id);
        await vm.DetailsTask;
        return vm;
    }

    // ---- Фільтрація, сортування, вибір ----

    [Fact]
    public async Task StatusFilter_ChangeReloadsFirstPageWithStatus()
    {
        var vm = Create();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.Page = 2;

        vm.StatusFilter = vm.StatusFilters.Single(f => f.Value == RequestStatus.InProgress);

        var query = _requests.Queries.Last();
        Assert.Equal(RequestStatus.InProgress, query.Status);
        Assert.Equal(1, query.Page);
    }

    [Fact]
    public async Task ResetFilters_RestoresDefaultsWithSingleReload()
    {
        var vm = Create();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.SearchText = "бойлер";
        vm.StatusFilter = vm.StatusFilters[2];
        vm.SortDescending = false;
        var before = _requests.Queries.Count;

        await vm.ResetFiltersCommand.ExecuteAsync(null);

        Assert.Equal(before + 1, _requests.Queries.Count);
        var query = _requests.Queries.Last();
        Assert.Null(query.Status);
        Assert.Null(query.Search);
        Assert.Equal(("scheduledDate", SortDirection.Desc), (query.SortBy, query.SortDir));
    }

    [Fact]
    public async Task SelectRequest_LoadsCardWithEditorAndWorkItems()
    {
        var vm = await CreateWithSelectedAsync(TestData.Request(5, RequestStatus.InProgress, new WorkItemDto(1, "Заміна ТЕНа", 800m)));

        Assert.Equal(5, vm.Details.Request?.Id);
        Assert.Equal("Не працює бойлер", vm.Details.Editor?.Description);
        Assert.Single(vm.Details.WorkItems);
        Assert.False(vm.Details.IsBusy);
    }

    [Fact]
    public async Task Reload_SelectedRequestFilteredOut_CardIsCleared()
    {
        var vm = await CreateWithSelectedAsync(TestData.Request(5, RequestStatus.New));
        _requests.Items.Clear();

        await vm.SearchCommand.ExecuteAsync(null);

        Assert.Null(vm.SelectedRequest);
        Assert.False(vm.Details.HasRequest);
        Assert.True(vm.IsEmpty);
    }

    // ---- CanExecute дій за статусом і роллю ----

    [Theory]
    [InlineData(RequestStatus.New, true, false, false, true)]
    [InlineData(RequestStatus.Assigned, true, true, false, false)]
    [InlineData(RequestStatus.InProgress, false, false, false, false)]
    [InlineData(RequestStatus.Completed, false, false, false, false)]
    [InlineData(RequestStatus.Cancelled, false, false, false, true)]
    public async Task DispatcherActions_DependOnStatus(RequestStatus status, bool canCancel, bool canStart, bool canComplete, bool canDelete)
    {
        var vm = await CreateWithSelectedAsync(TestData.Request(5, status));
        var d = vm.Details;

        Assert.Equal(canCancel, d.CancelRequestCommand.CanExecute(null));
        Assert.Equal(canStart, d.StartCommand.CanExecute(null));
        Assert.Equal(canComplete, d.CompleteCommand.CanExecute(null));
        Assert.Equal(canDelete, d.DeleteCommand.CanExecute(null));
        Assert.False(d.AddWorkItemCommand.CanExecute(null)); // диспетчер робіт не фіксує
    }

    [Fact]
    public async Task Technician_CannotDispatch_ButRecordsWorkForRequestInProgress()
    {
        var vm = await CreateWithSelectedAsync(TestData.Request(5, RequestStatus.InProgress), FakeUserSession.Technician());
        var d = vm.Details;

        Assert.False(d.CanEditFields);
        Assert.False(d.SaveCommand.CanExecute(null));
        Assert.False(d.DeleteCommand.CanExecute(null));
        Assert.True(d.AddWorkItemCommand.CanExecute(null));
        Assert.False(d.CompleteCommand.CanExecute(null)); // ще немає жодної роботи
    }

    [Fact]
    public async Task AddWorkItem_ThenComplete_BecomesAvailableAndRowStatusUpdates()
    {
        var vm = await CreateWithSelectedAsync(TestData.Request(5, RequestStatus.InProgress), FakeUserSession.Technician());
        var row = vm.SelectedRequest!;
        _dialogs.NextResult = new CreateWorkItemDto("Заміна ТЕНа", 850m);

        await vm.Details.AddWorkItemCommand.ExecuteAsync(null);

        Assert.IsType<WorkItemDialogViewModel>(Assert.Single(_dialogs.Shown));
        Assert.Single(vm.Details.WorkItems);
        Assert.True(vm.Details.CompleteCommand.CanExecute(null));

        await vm.Details.CompleteCommand.ExecuteAsync(null);

        Assert.Equal((5, RequestStatus.Completed), _requests.StatusChanges.Single());
        Assert.Equal(RequestStatus.Completed, row.Status); // рядок таблиці оновився через ApplyTo
        Assert.False(vm.Details.AddWorkItemCommand.CanExecute(null));
    }

    // ---- Валідація форми планування ----

    [Fact]
    public async Task Save_WindowEndBeforeStart_BlockedUntilFixed()
    {
        var vm = await CreateWithSelectedAsync(TestData.Request(5, RequestStatus.New));
        var editor = vm.Details.Editor!;

        editor.WindowEnd = new TimeSpan(8, 0, 0);

        Assert.True(editor.HasErrors);
        Assert.False(vm.Details.SaveCommand.CanExecute(null));

        // Виправляємо інше поле: правило перевіряється повторно, помилка кінця вікна зникає.
        editor.WindowStart = new TimeSpan(7, 0, 0);

        Assert.False(editor.HasErrors);
        Assert.True(vm.Details.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task Save_DateInPastAndShortDescription_ShowsBothErrors()
    {
        var vm = await CreateWithSelectedAsync(TestData.Request(5, RequestStatus.Assigned));
        var editor = vm.Details.Editor!;

        editor.VisitDate = DateTime.Today.AddDays(-1);
        editor.Description = "abc";

        Assert.NotEmpty(editor.GetErrors(nameof(RequestEditModel.VisitDate)));
        Assert.NotEmpty(editor.GetErrors(nameof(RequestEditModel.Description)));
        Assert.False(vm.Details.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task Save_ValidChanges_SendsRenamedFieldsAndRefreshesRow()
    {
        var vm = await CreateWithSelectedAsync(TestData.Request(5, RequestStatus.New));
        var newDate = DateTime.Today.AddDays(3);
        vm.Details.Editor!.VisitDate = newDate;
        vm.Details.Editor.Priority = RequestPriority.Urgent;

        await vm.Details.SaveCommand.ExecuteAsync(null);

        var (id, dto) = Assert.Single(_requests.Updates);
        Assert.Equal(5, id);
        Assert.Equal(DateOnly.FromDateTime(newDate), dto.ScheduledDate);
        Assert.Equal(RequestPriority.Urgent, dto.Priority);
        Assert.Equal(DateOnly.FromDateTime(newDate), vm.SelectedRequest!.ScheduledDate);
        Assert.Equal("Зміни збережено.", vm.Details.StatusMessage);
    }

    // ---- Помилка сервісу ----

    [Fact]
    public async Task ChangeStatus_ServiceFails_ErrorShown_BusyReset_StateUnchanged()
    {
        var vm = await CreateWithSelectedAsync(TestData.Request(5, RequestStatus.Assigned));
        _requests.Error = new ApiException(HttpStatusCode.Conflict, "Недопустимий перехід статусу.");

        await vm.Details.StartCommand.ExecuteAsync(null);

        Assert.False(vm.Details.IsBusy);
        Assert.Equal("Не вдалося розпочати роботу. Недопустимий перехід статусу.", vm.Details.ErrorMessage);
        Assert.Equal(RequestStatus.Assigned, vm.Details.Status);
        Assert.Equal(RequestStatus.Assigned, vm.SelectedRequest!.Status);
        Assert.True(vm.Details.StartCommand.CanExecute(null)); // дію можна повторити
    }

    [Fact]
    public async Task Load_ServiceFails_KeepsRowsAndReportsError()
    {
        _requests.Items.Add(TestData.RequestRow(1));
        var vm = Create();
        await vm.LoadCommand.ExecuteAsync(null);
        _requests.Error = new TaskCanceledException();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.False(vm.IsBusy);
        Assert.Equal("Не вдалося завантажити заявки. Сервер не відповів вчасно. Спробуйте ще раз.", vm.ErrorMessage);
        Assert.Single(vm.Requests);
    }

    [Fact]
    public async Task Delete_Confirmed_RemovesRowAndClearsCard()
    {
        var vm = await CreateWithSelectedAsync(TestData.Request(5, RequestStatus.New));

        await vm.Details.DeleteCommand.ExecuteAsync(null);

        Assert.Equal([5], _requests.Deletes);
        Assert.Empty(vm.Requests);
        Assert.Null(vm.SelectedRequest);
        Assert.False(vm.Details.HasRequest);
    }

    [Fact]
    public async Task OpenAsync_RequestNotOnPage_LoadsCardDirectly()
    {
        _requests.Details[77] = TestData.Request(77, RequestStatus.Assigned);
        var vm = Create();

        await vm.OpenAsync(77);

        Assert.Null(vm.SelectedRequest);
        Assert.Equal(77, vm.Details.Request?.Id);
    }
}
