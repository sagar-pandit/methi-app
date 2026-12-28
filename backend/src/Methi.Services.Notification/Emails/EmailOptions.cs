namespace Methi.Services.Notification.Emails;

/// <summary>The <c>Email</c> section of the settings. The server is a test inbox on this machine.</summary>
public class EmailOptions
{
    public const string Section = "Email";

    public string Host { get; set; } = "";
    public int Port { get; set; } = 1025;
    public string From { get; set; } = "";
}
