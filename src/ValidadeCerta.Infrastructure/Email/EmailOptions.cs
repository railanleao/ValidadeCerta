namespace ValidadeCerta.Infrastructure.Email;

public sealed class EmailOptions
{
    public string FromAddress { get; set; } = string.Empty;

    public string FromName { get; set; } = "Validade Certa";

    public SmtpOptions Smtp { get; set; } = new();

    public bool LogBodyWhenUnconfigured { get; set; }

    public bool IsSmtpConfigured
        => !string.IsNullOrWhiteSpace(Smtp.Host) && !string.IsNullOrWhiteSpace(FromAddress);
}

public sealed class SmtpOptions
{
    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 587;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
