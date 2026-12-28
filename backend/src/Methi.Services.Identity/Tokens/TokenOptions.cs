namespace Methi.Services.Identity.Tokens;

/// <summary>The <c>Tokens</c> section of the settings.</summary>
public class TokenOptions
{
    public const string Section = "Tokens";

    /// <summary>Who the tokens say they are from. The services expect exactly this.</summary>
    public string Issuer { get; set; } = "";

    /// <summary>A PEM file with a private RSA key. Without one, development uses a key that ends with the program.</summary>
    public string SigningKeyPath { get; set; } = "";

    public string EncryptionKeyPath { get; set; } = "";

    public bool IsComplete =>
        Uri.IsWellFormedUriString(Issuer, UriKind.Absolute) && File.Exists(SigningKeyPath) && File.Exists(EncryptionKeyPath);
}
