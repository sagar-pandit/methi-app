namespace Methi.Services.Identity.Codes;

/// <summary>That an address was sent an email, for the limits.</summary>
public class SentEmail
{
    public long Id { get; init; }
    public required string Email { get; init; }
    public DateTimeOffset SentAt { get; init; }
}
