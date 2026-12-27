using System.Security.Claims;
using Methi.Messaging.Contracts;
using Methi.Messaging.Store;
using Methi.Services.Ordering.Customers;
using Methi.Services.Ordering.Data;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Methi.Services.Ordering.Orders;

/// <summary><c>POST /api/v1/orders/{orderId}/cancel</c>: a customer changes their mind.</summary>
public static class CancelOrder
{
    public static async Task<Results<Ok<OrderDetails>, ProblemHttpResult>> HandleAsync(
        Guid orderId,
        ClaimsPrincipal user,
        OrderingDbContext database,
        OrderChanges changes,
        TimeProvider clock,
        ILogger<Order> logger,
        CancellationToken cancellationToken)
    {
        var customerId = user.Id();
        var (order, outcome) = await changes.ApplyAsync(
            database.Orders.Where(candidate => candidate.CustomerId == customerId),
            orderId,
            CancelAsync,
            cancellationToken);
        if (order is null)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status404NotFound);
        }

        logger.LogInformation(
            "Order {OrderId}: customer {UserId} cancels, {Outcome}", orderId, customerId, outcome);
        return outcome == AnswerOutcome.Refused
            ? Refusal.Because("too-late", "It is too late to cancel this order.")
            : TypedResults.Ok(order.ToDetails());

        async Task<AnswerOutcome> CancelAsync(Order found, CancellationToken token)
        {
            var result = found.CancelByCustomer();
            if (result == AnswerOutcome.Applied)
            {
                database.AddToOutbox(new VoidPayment(found.Id));
                await database.AfterCancellationAsync(found, clock.GetUtcNow(), token);
            }

            return result;
        }
    }
}
