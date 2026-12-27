using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Methi.Messaging.Contracts;
using Methi.Messaging.Store;
using Methi.Services.Ordering.Customers;
using Methi.Services.Ordering.Data;
using Methi.Services.Ordering.Orders;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Ordering.AdminOrders;

public record AdminCancellation([property: Required, StringLength(500)] string? Reason);

/// <summary>What an administrator needs to decide about an order. No address, phone or payment details.</summary>
public record AdminOrder(
    Guid Id,
    Guid RestaurantId,
    string RestaurantName,
    string Status,
    decimal Total,
    DateTimeOffset PlacedAt,
    IReadOnlyList<OrderItemDetails> Items,
    string? CancellationReason,
    string? AdminReason,
    string? CancelledByAdminId,
    bool PaymentReleased,
    bool PaymentRefunded)
{
    public static AdminOrder From(Order order) => new(
        order.Id,
        order.RestaurantId,
        order.RestaurantName,
        order.Status.ToString(),
        order.Total,
        order.PlacedAt,
        order.ToItems(),
        order.CancellationReason?.ToString(),
        order.AdminReason,
        order.CancelledByAdminId,
        order.PaymentReleasedAt is not null,
        order.PaymentRefundedAt is not null);
}

/// <summary><c>/api/v1/admin/orders</c>: looking into any order, and cancelling an accepted one.</summary>
public static class AdminOrders
{
    /// <summary>The policy and the role have the same name.</summary>
    public const string Policy = "admin";

    public static void AddAdminOrders(this IServiceCollection services) =>
        services.AddAuthorizationBuilder().AddPolicy(Policy, policy => policy.RequireRole(Policy));

    public static void MapAdminOrders(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/api/v1/admin/orders").RequireAuthorization(Policy);
        orders.MapGet("/{orderId:guid}", GetAsync);
        orders.MapPost("/{orderId:guid}/cancel", CancelAsync);
    }

    private static async Task<Results<Ok<AdminOrder>, ProblemHttpResult>> GetAsync(
        Guid orderId, OrderingDbContext database, CancellationToken cancellationToken)
    {
        var order = await database.Orders
            .AsNoTracking()
            .Include(candidate => candidate.Lines)
            .SingleOrDefaultAsync(candidate => candidate.Id == orderId, cancellationToken);
        return order is null
            ? TypedResults.Problem(statusCode: StatusCodes.Status404NotFound)
            : TypedResults.Ok(AdminOrder.From(order));
    }

    private static async Task<Results<Ok<AdminOrder>, ProblemHttpResult>> CancelAsync(
        Guid orderId,
        AdminCancellation request,
        ClaimsPrincipal user,
        OrderingDbContext database,
        OrderChanges changes,
        TimeProvider clock,
        ILogger<AdminOrder> logger,
        CancellationToken cancellationToken)
    {
        var (order, outcome) = await changes.ApplyAsync(database.Orders, orderId, ApplyAsync, cancellationToken);
        if (order is null)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status404NotFound);
        }

        // The reason is left out, because it may name people.
        logger.LogInformation(
            "Order {OrderId}: administrator {UserId} cancels, {Outcome}", orderId, user.Id(), outcome);
        return outcome == AnswerOutcome.Refused
            ? Refusal.Because("order-changed", $"An order in the state {order.Status} cannot be cancelled here.")
            : TypedResults.Ok(AdminOrder.From(order));

        async Task<AnswerOutcome> ApplyAsync(Order found, CancellationToken token)
        {
            var result = found.CancelByAdmin(request.Reason!.Trim(), user.Id());
            if (result == AnswerOutcome.Applied)
            {
                database.AddToOutbox(new RefundPayment(found.Id));
                await database.AfterCancellationAsync(found, clock.GetUtcNow(), token);
            }

            return result;
        }
    }
}
