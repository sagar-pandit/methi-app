using Prometheus;

namespace Methi.Services.Identity.Codes;

/// <summary>Counts requests for a code by what became of them.</summary>
public static class CodeMetrics
{
    private static readonly Counter Requests = Metrics.CreateCounter(
        "methi_code_requests_total", "Valid requests for a code by what became of them.", "kind", "outcome");

    public static void Count(AttemptKind kind, string outcome) =>
        Requests.WithLabels(kind == AttemptKind.SignUp ? "sign-up" : "log-in", outcome).Inc();

    public static void CountUnknownAttempt() => Requests.WithLabels("unknown", "start-again").Inc();
}
