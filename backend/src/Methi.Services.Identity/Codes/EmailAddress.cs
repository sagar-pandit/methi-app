using System.Diagnostics.CodeAnalysis;
using Methi.Messaging.Contracts;

namespace Methi.Services.Identity.Codes;

/// <summary>One way to write each address: without spaces around it and in lower case (research.md, R1).</summary>
public static class EmailAddress
{
    public static bool TryRead(string? text, [NotNullWhen(true)] out string? email)
    {
        var trimmed = text?.Trim();
        // Checked before changing the case, which would turn some other characters into ordinary letters.
        email = EmailRule.IsValid(trimmed) ? trimmed!.ToLowerInvariant() : null;
        return email is not null;
    }
}
