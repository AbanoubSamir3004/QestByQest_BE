namespace QestByQest.Infrastructure.Options;

public class JwtOptions
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "QestByQest";
    public string Audience { get; set; } = "QestByQest.Mobile";
    public string Key { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 30;
}

public class GoogleOptions
{
    public const string Section = "Google";

    /// <summary>OAuth client ids whose id tokens are accepted (the "Web application" client).</summary>
    public string[] ClientIds { get; set; } = [];
}

public class SmtpOptions
{
    public const string Section = "Smtp";
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
}

public class AppTimeOptions
{
    public const string Section = "App";
    public string TimeZone { get; set; } = "Africa/Cairo";
}
