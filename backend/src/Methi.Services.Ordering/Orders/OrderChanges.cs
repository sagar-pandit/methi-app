using Methi.Services.Ordering.Data;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Ordering.Orders;

/// <summary>
/// Applies what someone wants to happen to an order. Of changes at the same moment, the row version lets
/// one through.
/// </summary>
public class OrderChanges(OrderingDbContext database)
{
    /// <summary>The order as it is afterwards, or null if it is not among <paramref name="orders"/>.</summary>
    public async Task<(Order? Order, AnswerOutcome Outcome)> ApplyAsync(
        IQueryable<Order> orders,
        Guid orderId,
        Func<Order, CancellationToken, Task<AnswerOutcome>> apply,
        CancellationToken cancellationToken)
    {
        Order? order = null;
        // A second look, after losing a race, finds what the winner did.
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            order = await orders
                .Include(candidate => candidate.Lines)
                .SingleOrDefaultAsync(candidate => candidate.Id == orderId, cancellationToken);
            if (order is null)
            {
                break;
            }

            var outcome = await apply(order, cancellationToken);
            if (outcome != AnswerOutcome.Applied || await TrySaveAsync(cancellationToken))
            {
                return (order, outcome);
            }
        }

        return (order, AnswerOutcome.Refused);
    }

    private async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            database.ChangeTracker.Clear();
            return false;
        }
    }
}
