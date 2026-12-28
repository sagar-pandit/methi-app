namespace Methi.Services.Identity.Codes;

/// <summary>What sending codes needs.</summary>
public static class CodeSetup
{
    public static void AddCodes(this WebApplicationBuilder builder)
    {
        var isDevelopment = builder.Environment.IsDevelopment();
        builder.Services.AddOptions<CodeOptions>()
            .Bind(builder.Configuration.GetSection(CodeOptions.Section))
            .Validate(
                options => options.HashKey.Length >= CodeOptions.HashKeyMinLength
                    || (isDevelopment && options.HashKey.Length == 0),
                $"Codes:HashKey needs at least {CodeOptions.HashKeyMinLength} characters. Run scripts/setup-sign-in.ps1.")
            .ValidateOnStart();
        builder.Services.AddSingleton<CodeMaker>();
        builder.Services.AddScoped<CodeSender>();
    }
}
