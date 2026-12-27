using System.Net;
using System.Net.Http.Json;
using Methi.Messaging.Contracts;
using Methi.Services.Ordering.Baskets;
using Methi.Services.Ordering.Orders;
using Methi.Services.Ordering.StaffOrders;
using Methi.Tests;

namespace Methi.Services.Ordering.IntegrationTests;

/// <summary>A customer changes their mind.</summary>
public sealed class CancelOrderTests(ContainerStack stack) : IAsyncLifetime
{
    private OrderingApp _app = null!;
    private HttpClient _customer = null!;
    private HttpClient _staff = null!;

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
    }

    public async ValueTask DisposeAsync()
    {
        _customer.Dispose();
        _staff.Dispose();
        await _app.DisposeAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_waiting_order_is_cancelled_once_and_its_money_released(bool isPaid)
    {
        var id = isPaid ? await WaitingOrderAsync() : await _customer.PlaceOrderAsync();

        using var first = await CancelAsync(_customer, id);
        using var again = await CancelAsync(_customer, id);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var order = (await first.Content.ReadFromJsonAsync<OrderDetails>(Cancel))!;
        Assert.Equal(("Cancelled", "CustomerCancelled"), (order.Status, order.CancellationReason));
        Assert.Equal(new VoidPayment(id), Assert.Single(await _app.QueuedAsync<VoidPayment>()));
        Assert.Equal(
            new OrderCancelled(id, SampleMenu.SpiceRoute, "CustomerCancelled"),
            Assert.Single(await _app.QueuedAsync<OrderCancelled>()));
        Assert.Empty((await _customer.GetFromJsonAsync<BasketView>("/api/v1/basket", Cancel))!.Items);
        using var accept = await _staff.PostAsync($"/api/v1/staff/orders/{id}/accept", null, Cancel);
        Assert.False(accept.IsSuccessStatusCode);
    }

    [Fact]
    public async Task An_accepted_order_is_too_late_to_cancel()
    {
        var id = await WaitingOrderAsync();
        using var accept = await _staff.PostAsync($"/api/v1/staff/orders/{id}/accept", null, Cancel);

        using var response = await CancelAsync(_customer, id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("too-late", await response.CodeAsync());
        Assert.Equal("Capturing", (await OrderAsync(id)).Status);
    }

    [Fact]
    public async Task Another_customers_order_is_as_if_it_did_not_exist()
    {
        var id = await WaitingOrderAsync();
        using var other = _app.CreateClient(TestTokens.Create(subject: "someone-else", roles: ["customer"]));

        using var foreign = await CancelAsync(other, id);
        using var unknown = await CancelAsync(_customer, Guid.NewGuid());
        using var staff = await CancelAsync(_staff, id);

        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, staff.StatusCode);
        Assert.Equal("AwaitingRestaurant", (await OrderAsync(id)).Status);
    }

    [Fact]
    public async Task Of_cancel_and_accept_at_once_exactly_one_wins()
    {
        for (var round = 0; round < 5; round++)
        {
            var id = await WaitingOrderAsync();

            var responses = await Task.WhenAll(
                CancelAsync(_customer, id), _staff.PostAsync($"/api/v1/staff/orders/{id}/accept", null, Cancel));

            Assert.Equal(
                [HttpStatusCode.OK, HttpStatusCode.Conflict],
                responses.Select(response => response.StatusCode).Order());
            var captures = (await _app.QueuedAsync<CapturePayment>()).Count(message => message.OrderId == id);
            var voids = (await _app.QueuedAsync<VoidPayment>()).Count(message => message.OrderId == id);
            Assert.Equal(1, captures + voids);
        }
    }

    [Fact]
    public async Task A_cancel_as_the_time_limit_passes_cancels_once()
    {
        var id = await WaitingOrderAsync();

        _app.Clock.Advance(TimeSpan.FromMinutes(8));
        using var response = await CancelAsync(_customer, id);
        await WaitForAsync(id, "Cancelled");

        var reason = (await OrderAsync(id)).CancellationReason;
        Assert.Equal(
            response.IsSuccessStatusCode ? "CustomerCancelled" : "RestaurantDidNotRespond", reason);
        Assert.Single(await _app.QueuedAsync<VoidPayment>());
        Assert.Equal(reason, Assert.Single(await _app.QueuedAsync<OrderCancelled>()).Reason);
    }

    [Fact]
    public async Task Money_that_was_taken_for_a_cancelled_order_is_refunded()
    {
        var id = await WaitingOrderAsync();
        using var response = await CancelAsync(_customer, id);

        await _app.PublishAsync(new PaymentCaptured(id));

        await ContainerStack.EventuallyAsync(
            async () => (await _app.QueuedAsync<RefundPayment>()).Contains(new RefundPayment(id)),
            "a refund is asked for");
        Assert.Equal("Cancelled", (await OrderAsync(id)).Status);
    }

    private static Task<HttpResponseMessage> CancelAsync(HttpClient client, Guid id) =>
        client.PostAsync($"/api/v1/orders/{id}/cancel", null, Cancel);

    private async Task<OrderDetails> OrderAsync(Guid id) =>
        (await _customer.GetFromJsonAsync<OrderDetails>($"/api/v1/orders/{id}", Cancel))!;

    private async Task<Guid> WaitingOrderAsync()
    {
        var id = await _customer.PlaceOrderAsync();
        await _app.PublishAsync(new PaymentAuthorised(id));
        await WaitForAsync(id, "AwaitingRestaurant");
        return id;
    }

    private Task WaitForAsync(Guid id, string status) => ContainerStack.EventuallyAsync(
        async () => (await OrderAsync(id)).Status == status, $"the order is {status}");
}
