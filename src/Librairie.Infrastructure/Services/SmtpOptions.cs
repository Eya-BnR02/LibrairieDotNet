namespace Librairie.Infrastructure.Services;

public class SmtpOptions
{
    /// <summary>false = les e-mails sont seulement écrits dans la console (mode dev).</summary>
    public bool Enabled { get; set; }
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string From { get; set; } = "no-reply@librairie.local";
    public string FromName { get; set; } = "Librairie";
}
