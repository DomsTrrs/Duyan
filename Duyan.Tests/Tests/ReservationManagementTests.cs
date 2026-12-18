using Duyan.Tests.Pages;
using Duyan.Tests.Utils;
using Microsoft.Playwright;

namespace Duyan.Tests.Tests;

[TestFixture]
[Order(6)]
[NonParallelizable]
public sealed class ReservationManagementTests : BaseTest
{
    private readonly List<string> _createdGuests = new();

    [SetUp]
    public void ResetCreatedGuests() => _createdGuests.Clear();

    [TearDown]
    public async Task CancelCreatedReservations()
    {
        if (_createdGuests.Count == 0) return;
        await LoginAsManagerAsync();
        var reservations = new ReservationManagementPage(Page);
        foreach (var guest in _createdGuests)
            await reservations.CancelReservationAsync(guest);
    }

    [Test]
public async Task TC_GM_02_UpdateGuestInformation()
{
    var runId = RunId;
    var beforeFirst = $"Before{runId}";
    var beforeName = $"{beforeFirst} Edit";
    var afterFirst = $"After{runId}";
    var afterName = $"{afterFirst} Edit";

    _createdGuests.Add(afterName);
    _createdGuests.Add(beforeName);

    await LoginAsManagerAsync();

    var reservations = new ReservationManagementPage(Page);
    await reservations.AddWalkInAsync(
        beforeFirst,
        "Edit",
        $"guestedit{runId}@example.test",
        TestSettings.RoomTypeId,
        CheckIn,
        CheckOut);

    var row = Page.Locator(".resv-row")
        .Filter(new() { HasText = beforeName });

    await row.WaitForAsync(new() { State = WaitForSelectorState.Visible });

    var editButton = row.Locator("button[title='Edit']");
    var modalTarget = await editButton.GetAttributeAsync("data-bs-target");
    Assert.That(modalTarget, Is.Not.Null, "The reservation row has no edit modal target.");

    await editButton.ClickAsync();

    var modal = Page.Locator(modalTarget!);
    await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible });
    await modal.Locator("[name='first_name']").FillAsync(afterFirst);
    await modal.Locator("[name='email']").FillAsync($"updated{runId}@example.test");

    // Wait for the edit POST and the reservation list's redirected GET.
    var editPost = Page.WaitForResponseAsync(response =>
        response.Request.Method == "POST"
        && response.Url.Contains("/Reservation/Edit", StringComparison.OrdinalIgnoreCase));

    var refreshedList = Page.WaitForResponseAsync(response =>
        response.Request.Method == "GET"
        && response.Url.Contains(
            "/HotelManager/ReservationManagement",
            StringComparison.OrdinalIgnoreCase));

    await modal.GetByRole(
        AriaRole.Button,
        new() { Name = "Save Changes" }).ClickAsync();

    var response = await editPost;
    Assert.That(response.Status, Is.LessThan(400), "The reservation edit request failed.");

    await refreshedList;

    var updatedName = Page.Locator(".resv-row .resv-name")
        .Filter(new() { HasText = afterName });

    await updatedName.WaitForAsync(new() { State = WaitForSelectorState.Visible });
    Assert.That(await updatedName.CountAsync(), Is.EqualTo(1));
}

    [Test]
    public async Task TC_RES_05_CalculateReservationCost()
    {
        await LoginAsManagerAsync();
        var guestName = $"CostGuest{RunId}";
        _createdGuests.Add($"{guestName} Test");
        var reservations = new ReservationManagementPage(Page);
        await reservations.AddWalkInAsync(guestName, "Test", $"cost{RunId}@example.test", TestSettings.RoomTypeId, CheckIn, CheckOut);
        var row = await reservations.ReadReservationRowAsync(guestName);
        var expected = (TestSettings.RoomRate * (CheckOut - CheckIn).Days).ToString("N2");
        Assert.That(row, Does.Contain(expected));
    }
}
