namespace Methi.Services.Identity.Codes;

/// <summary>The <c>Codes</c> section of the settings.</summary>
public class CodeOptions
{
    public const string Section = "Codes";
    public const int HashKeyMinLength = 20;

    /// <summary>Without it, the 6 digits could be worked out from a stolen hash. Secret.</summary>
    public string HashKey { get; set; } = "";
}
