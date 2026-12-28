using System.Text.RegularExpressions;

namespace Methi.Messaging.Contracts;

/// <summary>Which email addresses Methi accepts, for the service that takes them in and the one that writes to them.</summary>
public static partial class EmailRule
{
    public const int MaxLength = 254;

    public static bool IsValid(string? email) =>
        email is { Length: <= MaxLength } && Address().IsMatch(email);

    // As browsers check email fields, but without empty parts between dots. ASCII only: SQL Server and
    // lower-casing would treat some other characters as equal to these. No option to ignore case, which has
    // the same problem.
    [GeneratedRegex(
        @"^(?=.{1,64}@)[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+(\.[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+)*"
        + @"@[A-Za-z0-9]([A-Za-z0-9-]{0,61}[A-Za-z0-9])?(\.[A-Za-z0-9]([A-Za-z0-9-]{0,61}[A-Za-z0-9])?)*\z")]
    private static partial Regex Address();
}
