using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ValidadeCerta.Application.Email;

namespace ValidadeCerta.Infrastructure.Email;

public sealed class LogEmailService(IOptions<EmailOptions> options, ILogger<LogEmailService> logger) : IEmailService
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (options.Value.LogBodyWhenUnconfigured)
        {
            logger.LogWarning(
                "SMTP não configurado: e-mail \"{Subject}\" não foi enviado. Conteúdo:{NewLine}{Body}",
                message.Subject,
                Environment.NewLine,
                message.TextBody);
        }
        else
        {
            logger.LogError("SMTP não configurado: e-mail \"{Subject}\" não foi enviado.", message.Subject);
        }

        return Task.CompletedTask;
    }
}
