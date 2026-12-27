using System.Security.Claims;
using Methi.Messaging.Contracts;
using Methi.Messaging.Store;
using Methi.Services.Ordering.Customers;
using Methi.Services.Ordering.Data;
using Methi.Services.Ordering.Orders;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Methi.Services.Ordering.StaffOrders;

/// <summary>Accepting, rejecting, marking ready and giving up: everything staff say about an order.</summary>
public class AnswerOrder(
    OrderingDbContext database,
    OrderChanges changes,
    TimeProvider clock,
    IOptions<OrderingOptions> options,
    ILogger<AnswerOrder> logger)
{
    public Task<Results<Ok<StaffOrder>, ProblemHttpResult>> AcceptAsync(
        Guid orderId, ClaimsPrincipal user, CancellationToken cancellationToken) =>
        AnswerAsync(orderId, user, "accept", Accept, cancellationToken);

    public Task<Results<Ok<StaffOrder>, ProblemHttpResult>> RejectAsync(
        Guid orderId, ClaimsPrincipal user, CancellationToken cancellationToken) =>
        AnswerAsync(orderId, user, "reject", RejectOrderAsync, cancellationToken);

    public Task<Results<Ok<StaffOrder>, ProblemHttpResult>> ReadyAsync(
        Guid orderId, ClaimsPrincipal user, CancellationToken cancellationToken) =>
        AnswerAsync(orderId, user, "ready", Ready, cancellationToken);

    public Task<Results<Ok<StaffOrder>, ProblemHttpResult>> CannotCompleteAsync(
        Guid orderId, ClaimsPrincipal user, CancellationToken cancellationToken) =>
        AnswerAsync(orderId, user, "cannot-complete", CannotCompleteOrderAsync, cancellationToken);

    private Task<AnswerOutcome> Accept(Order order, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var outcome = order.Accept(now, now + options.Value.CaptureTimeLimit);
        if (outcome == AnswerOutcome.Applied)
        {
            database.AddToOutbox(new CapturePayment(order.Id));
            OrderMetrics.Count(order.Status);
        }

        return Task.FromResult(outcome);
    }

    private async Task<AnswerOutcome> RejectOrderAsync(Order order, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var outcome = order.Reject(now);
        if (outcome == AnswerOutcome.Applied)
        {
            database.AddToOutbox(new VoidPayment(order.Id));
            await database.AfterCancellationAsync(order, now, cancellationToken);
        }

        return outcome;
    }

    private async Task<AnswerOutcome> CannotCompleteOrderAsync(Order order, CancellationToken cancellationToken)
    {
        var outcome = order.CannotComplete();
        if (outcome == AnswerOutcome.Applied)
        {
            database.AddToOutbox(new RefundPayment(order.Id));
            await database.AfterCancellationAsync(order, clock.GetUtcNow(), cancellationToken);
        }

        return outcome;
    }

    private Task<AnswerOutcome> Ready(Order order, CancellationToken cancellationToken)
    {
        var outcome = order.MarkReady(clock.GetUtcNow());
        if (outcome == AnswerOutcome.Applied)
        {
            database.AddToOutbox(new OrderReady(order.Id, order.RestaurantId));
            OrderMetrics.Count(order.Status);
        }

        return Task.FromResult(outcome);
    }

    private async Task<Results<Ok<StaffOrder>, ProblemHttpResult>> AnswerAsync(
        Guid orderId,
        ClaimsPrincipal user,
        string answer,
        Func<Order, CancellationToken, Task<AnswerOutcome>> apply,
        CancellationToken cancellationToken)
    {
        if (await database.RestaurantOfAsync(user, cancellationToken) is not { } restaurantId)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status403Forbidden);
        }

        var (order, outcome) = await changes.ApplyAsync(
            database.ReachedRestaurant(restaurantId), orderId, apply, cancellationToken);
        if (order is null)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status404NotFound);
        }

        OrderMetrics.Answered(answer, outcome);
        logger.LogInformation(
            "Order {OrderId}: staff {UserId} {Answer}, {Outcome}", orderId, user.Id(), answer, outcome);
        return outcome == AnswerOutcome.Refused
            ? Refusal.Because("order-changed", "The order has changed. Read it again.")
            : TypedResults.Ok(StaffOrder.From(order));
    }
}
