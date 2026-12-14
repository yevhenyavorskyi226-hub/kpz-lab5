using Kpz.Lab5.Desktop.Mapping;
using Kpz.Lab5.Desktop.Models;
using Kpz.Lab5.Desktop.ViewModels;
using Kpz.Lab5.Tests.Fakes;

namespace Kpz.Lab5.Tests.Mapping;

/// <summary>Контракт перетворювачів Mapperly: перейменування, ігноровані поля, граничні значення.</summary>
public class MapperTests
{
    private readonly ClientMapper _clients = new();
    private readonly RequestMapper _requests = new();

    [Fact]
    public void Client_ToEditModel_CopiesEditableFields_AndIsClean()
    {
        var model = _clients.ToEditModel(TestData.Client(3, "Ольга Бондар"));

        Assert.Equal("Ольга Бондар", model.FullName);
        Assert.Equal("+380500000003", model.Phone);
        Assert.Equal("ivan@example.com", model.Email);
        Assert.False(model.IsDirty);
        Assert.False(model.HasErrors);
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(" olga@example.com ", "olga@example.com")]
    public void Client_ToUpdateRequest_NormalizesOptionalEmail(string email, string? expected)
    {
        var model = new ClientEditModel { FullName = "  Ольга  ", Phone = "+380501112233", Email = email };

        var dto = _clients.ToUpdateRequest(model);

        Assert.Equal(new UpdateClientDto("Ольга", "+380501112233", expected), dto);
    }

    [Fact]
    public void Client_ApplyTo_UpdatesExistingRow_KeepsIdAndCounters()
    {
        var row = _clients.ToItem(TestData.ClientRow(8));

        _clients.ApplyTo(new UpdateClientDto("Нове ім'я", "+380509998877", null), row);

        Assert.Equal((8, "Нове ім'я", "+380509998877", 1, 2), (row.Id, row.FullName, row.Phone, row.AddressCount, row.RequestCount));
    }

    [Fact]
    public void Client_ToItem_FromCreatedDto_CountsAddresses()
    {
        var row = _clients.ToItem(TestData.Client(4));

        Assert.Equal((4, 1, 0), (row.Id, row.AddressCount, row.RequestCount));
    }

    [Fact]
    public void Request_ToEditModel_MapsRenamedFieldsAndTypes()
    {
        var dto = TestData.Request(5, RequestStatus.Assigned) with { SlotStart = new TimeOnly(13, 30), SlotEnd = new TimeOnly(15, 0) };

        var model = _requests.ToEditModel(dto);

        Assert.Equal(dto.ScheduledDate.ToDateTime(TimeOnly.MinValue), model.VisitDate);
        Assert.Equal(new TimeSpan(13, 30, 0), model.WindowStart);
        Assert.Equal(new TimeSpan(15, 0, 0), model.WindowEnd);
        Assert.Equal(dto.Description, model.Description);
        Assert.False(model.IsDirty);
    }

    [Fact]
    public void Request_ToUpdateRequest_RoundTripsWithoutServerFields()
    {
        var dto = TestData.Request(5, RequestStatus.Assigned);
        var model = _requests.ToEditModel(dto);
        model.Description = "  Протікає змішувач  ";

        var update = _requests.ToUpdateRequest(model);

        Assert.Equal(new UpdateRequestDto("Протікає змішувач", dto.ScheduledDate, dto.SlotStart, dto.SlotEnd, dto.Priority), update);
    }

    [Fact]
    public void Request_ToUpdateRequest_MissingDate_Throws()
    {
        var model = new RequestEditModel { Description = "Опис", WindowStart = TimeSpan.FromHours(9), WindowEnd = TimeSpan.FromHours(10) };

        Assert.Throws<InvalidOperationException>(() => _requests.ToUpdateRequest(model));
    }

    [Fact]
    public void Request_ToCreateRequest_TakesClientIdParameterAndSelectedIds()
    {
        var address = new AddressDto(31, "Львів", "вул. Зелена", "5", null);
        var model = new CreateRequestEditModel
        {
            Address = address,
            Technician = null,
            Description = "Не гріє батарея",
            VisitDate = DateTime.Today.AddDays(2),
            WindowStart = TimeSpan.FromHours(10),
            WindowEnd = TimeSpan.FromHours(12),
            Priority = RequestPriority.High,
        };

        var dto = _requests.ToCreateRequest(model, clientId: 9);

        Assert.Equal((9, 31, (int?)null), (dto.ClientId, dto.AddressId, dto.TechnicianId));
        Assert.Equal(RequestPriority.High, dto.Priority);
    }

    [Fact]
    public void Request_ApplyTo_RaisesChangeNotificationsOnExistingRow()
    {
        var row = _requests.ToItem(TestData.RequestRow(5, RequestStatus.Assigned));
        var changed = new List<string?>();
        row.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _requests.ApplyTo(TestData.Request(5, RequestStatus.Completed) with { TotalAmount = 1200m }, row);

        Assert.Equal((5, RequestStatus.Completed, 1200m), (row.Id, row.Status, row.TotalAmount));
        Assert.Contains(nameof(RequestItemViewModel.Status), changed);
        Assert.Contains(nameof(RequestItemViewModel.IsOverdue), changed);
    }
}
