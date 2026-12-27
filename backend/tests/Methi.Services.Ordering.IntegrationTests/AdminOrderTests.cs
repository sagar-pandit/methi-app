using System.Net;
using System.Net.Http.Json;
using Methi.Messaging.Contracts;
using Methi.Services.Ordering.AdminOrders;
using Methi.Services.Ordering.StaffOrders;
using Methi.Tests;

namespace Methi.Services.Ordering.IntegrationTests;

/// <summary>An administrator steps in when an accepted order goes wrong.</summary>
public sealed class AdminOrderTests(ContainerStack stack) : IAsyncLifetime
{
    private const string Orders = "/api/v1/admin/orders";
    private const string Why = "Kitchen fire, called by Meera";

    private OrderingApp _app = null!;
    private HttpClient _customer = null!;
    private HttpClient _staff = null!;
    private HttpClient _admin = null!;

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _app = await OrderingApp.StartAsync(stack);
        await _app.SaveAsync(SampleMenu.Add);
        await _app.SaveAsync(database => database.Add(new StaffCopy
        {
            UserId = "vikram",
            RestaurantId = SampleMenu.SpiceRoute,
            IsActive = true,
            Version = 1,
        }));
        _customer = _app.CreateClient();
        _staff = _app.CreateClient(TestTokens.Create(subject: "vikram", roles: ["restaurant-staff"]));
        _admin = _app.CreateClient(TestTokens.Create(subject: "the-admin", roles: ["admin"]));
    }

    public async ValueTask DisposeAsync()
    {
        _customer.Dispose();
        _staff.Dispose();
        _admin.Dispose();
        await _app.DisposeAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_accepted_order_is_cancelled_with_a_reason_and_refunded_once(bool isReady)
    {
        var id = await PreparingOrderAsync();
        if (isReady)
        {
            await AnswerAsync(id, "ready");
        }

        using var first = await CancelAsync(id, $"  {Why} ");
        using var again = await CancelAsync(id, "Another reason");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var order = await ViewAsync(id);
        Assert.Equal(
            ("Cancelled", "AdminCancelled", Why, "the-admin"),
            (order.Status, order.CancellationReason, order.AdminReason, order.CancelledByAdminId));
        Assert.Equal(new RefundPayment(id), Assert.Single(await _app.QueuedAsync<RefundPayment>()));
        Assert.Equal("AdminCancelled", Assert.Single(await _app.QueuedAsync<OrderCancelled>()).Reason);

        // Neither the customer nor the restaurant learns why.
        var customers = await _customer.GetStringAsync($"/api/v1/orders/{id}", Cancel);
        var restaurants = await _staff.GetStringAsync($"/api/v1/staff/orders/{id}", Cancel);
        Assert.All([customers, restaurants], text =>
        {
            Assert.Contains("AdminCancelled", text);
            Assert.DoesNotContain("Meera", text);
        });
    }

    [Fact]
    public async Task An_order_is_shown_without_the_customers_contact_details()
    {
        var id = await _customer.PlaceOrderAsync();

        var text = await _admin.GetStringAsync($"{Orders}/{id}", Cancel);
        var order = await ViewAsync(id);

        Assert.Equal(("PendingPayment", 240m, "Spice Route"), (order.Status, order.Total, order.RestaurantName));
        Assert.Single(order.Items);
        Assert.DoesNotContain("FC Road", text);
        Assert.DoesNotContain("9876543210", text);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"reason":"  "}""")]
    [InlineData(null)]
    public async Task A_reason_of_a_sensible_length_is_needed(string? body)
    {
        var id = await PreparingOrderAsync();
        body ??= $$"""{"reason":"{{new string('a', 501)}}"}""";

        using var response = await _admin.PostAsync(
            $"{Orders}/{id}/cancel",
            new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
            Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Preparing", (await ViewAsync(id)).Status);
    }

    [Fact]
    public async Task An_order_in_another_state_is_refused_and_the_state_named()
    {
        var id = await WaitingOrderAsync();

        using var waiting = await CancelAsync(id, Why);
        await AnswerAsync(id, "accept");
        using var capturing = await CancelAsync(id, Why);

        Assert.Equal(HttpStatusCode.Conflict, waiting.StatusCode);
        Assert.Contains("AwaitingRestaurant", await waiting.Content.ReadAsStringAsync(Cancel));
        Assert.Contains("Capturing", await capturing.Content.ReadAsStringAsync(Cancel));
        Assert.Empty(await _app.QueuedAsync<RefundPayment>());
    }

    [Fact]
    public async Task Of_an_administrator_and_staff_cancelling_at_once_one_wins()
    {
        var id = await PreparingOrderAsync();

        var responses = await Task.WhenAll(
            CancelAsync(id, Why), _staff.PostAsync($"/api/v1/staff/orders/{id}/cannot-complete", null, Cancel));

        Assert.Equal(
            [HttpStatusCode.OK, HttpStatusCode.Conflict],
            responses.Select(response => response.StatusCode).Order());
        Assert.Single(await _app.QueuedAsync<RefundPayment>());
        Assert.Single(await _app.QueuedAsync<OrderCancelled>());
    }

    [Fact]
    public async Task Only_administrators_may_look_or_cancel_and_an_unknown_order_is_not_found()
    {
        var id = await PreparingOrderAsync();

        foreach (var client in new[] { _customer, _staff })
        {
            using var view = await client.GetAsync($"{Orders}/{id}", Cancel);
            using var cancel = await client.PostAsJsonAsync($"{Orders}/{id}/cancel", new { reason = Why }, Cancel);
            Assert.Equal(HttpStatusCode.Forbidden, view.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, cancel.StatusCode);
        }

        using var unknown = await _admin.GetAsync($"{Orders}/{Guid.NewGuid()}", Cancel);
        using var cancelled = await CancelAsync(Guid.NewGuid(), Why);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, cancelled.StatusCode);
    }

    private Task<HttpResponseMessage> CancelAsync(Guid id, string reason) =>
        _admin.PostAsJsonAsync($"{Orders}/{id}/cancel", new { reason }, Cancel);

    private async Task<AdminOrder> ViewAsync(Guid id) =>
        (await _admin.GetFromJsonAsync<AdminOrder>($"{Orders}/{id}", Cancel))!;

    private async Task AnswerAsync(Guid id, string answer)
    {
        using var response = await _staff.PostAsync($"/api/v1/staff/orders/{id}/{answer}", null, Cancel);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<Guid> WaitingOrderAsync()
    {
        var id = await _customer.PlaceOrderAsync();
        await _app.PublishAsync(new PaymentAuthorised(id));
        await WaitForAsync(id, "AwaitingRestaurant");
        return id;
    }

    private async Task<Guid> PreparingOrderAsync()
    {
        var id = await WaitingOrderAsync();
        await AnswerAsync(id, "accept");
        await _app.PublishAsync(new PaymentCaptured(id));
        await WaitForAsync(id, "Preparing");
        return id;
    }

    private Task WaitForAsync(Guid id, string status) => ContainerStack.EventuallyAsync(
        async () => (await ViewAsync(id)).Status == status, $"the order is {status}");
}
