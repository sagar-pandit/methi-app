using System.Security.Cryptography;

namespace Methi.Services.Identity.Tests;

/// <summary>Two key files as scripts/setup-sign-in.ps1 makes them, gone after the test.</summary>
public sealed class TestKeys : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("methi-keys-");

    public TestKeys() => Settings = new()
    {
        ["Tokens:Issuer"] = "http://methi-identity:8080/",
        ["Tokens:SigningKeyPath"] = NewKey("signing.pem"),
        ["Tokens:EncryptionKeyPath"] = NewKey("encryption.pem"),
    };

    public Dictionary<string, string> Settings { get; }

    public void Dispose() => _folder.Delete(recursive: true);

    private string NewKey(string name)
    {
        using var key = RSA.Create(2048);
        var path = Path.Combine(_folder.FullName, name);
        File.WriteAllText(path, key.ExportPkcs8PrivateKeyPem());
        return path;
    }
}
