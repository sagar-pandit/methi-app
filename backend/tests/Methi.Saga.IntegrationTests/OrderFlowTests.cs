extern alias PaymentApp;

using System.Net;
using Methi.Tests;
using Microsoft.EntityFrameworkCore;
using PaymentStatus = PaymentApp::Methi.Services.Payment.Payments.PaymentStatus;

namespace Methi.Saga.IntegrationTests;

public class OrderFlowTests(ContainerStack stack)
{
    [Fact]
    public async Task A_paid_order_waits_for_the_restaurant()
    {
        await using var shop = await Shop.OpenAsync(stack);

        var order = await shop.PlaceOrderAsync();

        await shop.WaitForOrderAsync(order, "AwaitingRestaurant");
        var payment = await shop.PaymentAsync(database =>
            database.Payments.SingleAsync(row => row.OrderId == order));
        Assert.Equal((PaymentStatus.Authorised, 120m), (payment.Status, payment.Amount));
    }

    [Fact]
    public async Task An_accepted_order_is_paid_for_prepared_and_marked_ready()
    {
        await using var shop = await Shop.OpenAsync(stack);
        await shop.AnnounceStaffAsync();
        var order = await shop.PlaceOrderAsync();
        await shop.WaitForOrderAsync(order, "AwaitingRestaurant");

        Assert.Equal(HttpStatusCode.OK, await shop.AnswerAsync(order, "accept"));
        await shop.WaitForOrderAsync(order, "Preparing");
        Assert.Equal(HttpStatusCode.OK, await shop.AnswerAsync(order, "ready"));

        await shop.WaitForOrderAsync(order, "Ready");
        var payment = await shop.PaymentAsync(database =>
            database.Payments.SingleAsync(row => row.OrderId == order));
        Assert.Equal(PaymentStatus.Captured, payment.Status);
    }

    [Fact]
    public async Task A_rejected_order_is_not_charged()
    {
        await using var shop = await Shop.OpenAsync(stack);
        await shop.AnnounceStaffAsync();
        var order = await shop.PlaceOrderAsync();
        await shop.WaitForOrderAsync(order, "AwaitingRestaurant");

        Assert.Equal(HttpStatusCode.OK, await shop.AnswerAsync(order, "reject"));

        await ContainerStack.EventuallyAsync(
            async () => (await shop.GetOrderAsync(order)).PaymentReleased, "the money is released");
        var payment = await shop.PaymentAsync(database =>
            database.Payments.SingleAsync(row => row.OrderId == order));
        Assert.Equal(PaymentStatus.Voided, payment.Status);
    }

    [Fact]
    public async Task An_order_the_customer_cancels_is_not_charged()
    {
        await using var shop = await Shop.OpenAsync(stack);
        var order = await shop.PlaceOrderAsync();
        await shop.WaitForOrderAsync(order, "AwaitingRestaurant");

        Assert.Equal(HttpStatusCode.OK, await shop.CancelAsync(order));

        await ContainerStack.EventuallyAsync(
            async () => (await shop.GetOrderAsync(order)).PaymentReleased, "the money is released");
        Assert.Equal(PaymentStatus.Voided, await PaymentOfAsync(shop, order));
    }

    [Fact]
    public async Task An_accepted_order_that_cannot_be_completed_is_refunded()
    {
        await using var shop = await Shop.OpenAsync(stack);
        await shop.AnnounceStaffAsync();
        var order = await shop.PlaceOrderAsync();
        await shop.WaitForOrderAsync(order, "AwaitingRestaurant");
        await shop.AnswerAsync(order, "accept");
        await shop.WaitForOrderAsync(order, "Preparing");

        Assert.Equal(HttpStatusCode.Conflict, await shop.CancelAsync(order));
        Assert.Equal(HttpStatusCode.OK, await shop.AnswerAsync(order, "cannot-complete"));

        await ContainerStack.EventuallyAsync(
            async () => (await shop.GetOrderAsync(order)).PaymentRefunded, "the money is refunded");
        Assert.Equal(PaymentStatus.Refunded, await PaymentOfAsync(shop, order));
    }

    private static Task<PaymentStatus> PaymentOfAsync(Shop shop, Guid order) => shop.PaymentAsync(database =>
        database.Payments.Where(row => row.OrderId == order).Select(row => row.Status).SingleAsync());
}
