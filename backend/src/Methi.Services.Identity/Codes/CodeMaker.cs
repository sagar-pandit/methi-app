using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Methi.Services.Identity.Codes;

/// <summary>Makes codes, and the hashes that are kept instead of them.</summary>
public class CodeMaker(IOptions<CodeOptions> options)
{
    // Only development starts without a key. Its codes then stop working at a restart.
    private readonly byte[] _key = options.Value.HashKey.Length > 0
        ? Encoding.UTF8.GetBytes(options.Value.HashKey)
        : RandomNumberGenerator.GetBytes(HMACSHA256.HashSizeInBytes);

    public static string NewCode() =>
        RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);

    /// <summary>The attempt is part of it, so equal codes have different hashes.</summary>
    public byte[] Hash(Guid attemptId, string code) =>
        HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes($"{attemptId}:{code}"));

    /// <summary>For an attempt that no code should fit.</summary>
    public static byte[] HashOfNothing() => RandomNumberGenerator.GetBytes(HMACSHA256.HashSizeInBytes);
}
