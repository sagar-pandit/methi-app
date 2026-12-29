using Methi.Messaging.Contracts;
using Methi.Services.Payment.Payments;
using Methi.Services.Payment.Provider;
using Methi.Tests;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Methi.Services.Payment.IntegrationTests;

/// <summary>Taken money goes back once, or someone is told that it did not.</summary>
public class RefundTests(ContainerStack stack)
{
    private static readonly TimeSpan AMinute = TimeSpan.FromMinutes(1);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Taken_money_is_refunded_once_whichever_way_it_is_asked_back(bool asRefund)
    {
        await using var app = await PaymentApp.StartAsync(stack);
        var order = await TakenAsync(app, MockPaymentProvider.Approves);

        await AskBackAsync(app, order, asRefund);
        await app.WaitForStatusAsync(order, PaymentStatus.Refunded);
        await AskBackAsync(app, order, asRefund);
        await ContainerStack.EventuallyAsync(
            async () => (await app.PublishedAsync(order)).Count == 4, "the refund is reported again");

        Assert.Equal(
            [
                nameof(PaymentAuthorised), nameof(PaymentCaptured), nameof(PaymentRefunded), nameof(PaymentRefunded),
            ],
            await app.PublishedAsync(order));
        Assert.Equal(ProviderStatus.Refunded, await ProviderStatusAsync(app, order));
    }

    [Fact]
    public async Task Held_money_is_released_when_a_refund_is_asked_for()
    {
        await using var app = await PaymentApp.StartAsync(stack);
        var order = await HeldAsync(app, MockPaymentProvider.Approves);

        await app.PublishAsync(new RefundPayment(order));

        await app.WaitForMessageAsync(order, nameof(PaymentVoided));
        Assert.Equal(ProviderStatus.Voided, await ProviderStatusAsync(app, order));
    }

    [Theory]
    [InlineData(MockPaymentProvider.CaptureAnswersLate, PaymentStatus.Refunded, ProviderStatus.Refunded)]
    [InlineData(MockPaymentProvider.CaptureNeverAnswers, PaymentStatus.Voided, ProviderStatus.Voided)]
    public async Task Money_asked_back_while_it_is_being_taken_is_returned_either_way(
        string token, PaymentStatus status, ProviderStatus atProvider)
    {
        await using var app = await PaymentApp.StartAsync(stack);
        var order = await HeldAsync(app, token);
        await app.WithShortProviderTimeoutAsync(async () =>
        {
            await app.PublishAsync(new CapturePayment(order));
            await WaitForNextTryAsync(app, order);
        });

        await app.PublishAsync(new VoidPayment(order));
        await ContainerStack.EventuallyAsync(
            async () => (await app.FindAsync(order))!.VoidRequested, "the request is noted");
        // Nothing is done before the provider can be asked what became of the capture.
        Assert.Equal(PaymentStatus.Authorised, (await app.FindAsync(order))!.Status);
        app.Clock.Advance(AMinute);

        await app.WaitForStatusAsync(order, status);
        Assert.Equal(atProvider, await ProviderStatusAsync(app, order));
    }

    [Fact]
    public async Task A_refund_answered_late_is_found_and_not_made_again()
    {
        await using var app = await PaymentApp.StartAsync(stack);
        var order = await TakenAsync(app, MockPaymentProvider.RefundAnswersLate);
        await app.WithShortProviderTimeoutAsync(async () =>
        {
            await app.PublishAsync(new RefundPayment(order));
            await WaitForAttemptAsync(app, order, 1);
        });
        Assert.DoesNotContain(nameof(PaymentRefunded), await app.PublishedAsync(order));

        // Asked once more, for example after a restart: that starts nothing by itself.
        await app.PublishAsync(new RefundPayment(order));
        app.Clock.Advance(AMinute);

        await app.WaitForStatusAsync(order, PaymentStatus.Refunded);
        var payment = (await app.FindAsync(order))!;
        // A second call would have been answered late again, and counted.
        Assert.Equal((true, 1), (payment.RefundAttempted, payment.VoidAttempts));
        Assert.Single(await app.PublishedAsync(order), name => name == nameof(PaymentRefunded));
    }

    [Theory]
    [InlineData(MockPaymentProvider.RefundFails)]
    [InlineData(MockPaymentProvider.RefundNeverAnswers)]
    public async Task A_refund_that_keeps_failing_is_left_to_a_person(string token)
    {
        await using var app = await PaymentApp.StartAsync(stack);
        var order = await TakenAsync(app, token);
        // Every call here is to fail, so one that is only slow does no harm and the limit can be shorter still.
        await app.WithShortProviderTimeoutAsync(
            async () =>
            {
                await app.PublishAsync(new RefundPayment(order));
                for (var attempt = 1; attempt <= Payments.Payment.MaxVoidAttempts; attempt++)
                {
                    await WaitForAttemptAsync(app, order, attempt);
                    app.Clock.Advance(AMinute);
                }
            },
            milliseconds: 500);

        var payment = (await app.FindAsync(order))!;
        Assert.Equal((PaymentStatus.Captured, true, null), (payment.Status, payment.NeedsAttention, payment.NextAttemptAt));
        Assert.Single(app.Logs.Entries, entry =>
            entry.Level == LogLevel.Error && entry.Text.Contains("Refund failed 10 times", StringComparison.Ordinal));
        Assert.Equal(ProviderStatus.Captured, await ProviderStatusAsync(app, order));
        Assert.DoesNotContain(nameof(PaymentRefunded), await app.PublishedAsync(order));
    }

    private static Task AskBackAsync(PaymentApp app, Guid order, bool asRefund) =>
        asRefund ? app.PublishAsync(new RefundPayment(order)) : app.PublishAsync(new VoidPayment(order));

    private static async Task<Guid> HeldAsync(PaymentApp app, string token)
    {
        var order = Guid.NewGuid();
        await app.PublishAsync(new AuthorisePayment(order, 250m, token, PaymentApp.Now.AddMinutes(5)));
        await app.WaitForStatusAsync(order, PaymentStatus.Authorised);
        return order;
    }

    private static async Task<Guid> TakenAsync(PaymentApp app, string token)
    {
        var order = await HeldAsync(app, token);
        await app.PublishAsync(new CapturePayment(order));
        await app.WaitForStatusAsync(order, PaymentStatus.Captured);
        return order;
    }

    private static Task WaitForAttemptAsync(PaymentApp app, Guid order, int attempt) => ContainerStack.EventuallyAsync(
        async () => (await app.FindAsync(order))!.VoidAttempts == attempt, $"attempt {attempt} failed");

    private static Task WaitForNextTryAsync(PaymentApp app, Guid order) => ContainerStack.EventuallyAsync(
        async () => (await app.FindAsync(order))?.NextAttemptAt > PaymentApp.Now.AddSeconds(30),
        "the next try is saved");

    private static Task<ProviderStatus?> ProviderStatusAsync(PaymentApp app, Guid order) =>
        app.Services.GetRequiredService<IPaymentProvider>()
            .FindAsync(order, TestContext.Current.CancellationToken);
}
