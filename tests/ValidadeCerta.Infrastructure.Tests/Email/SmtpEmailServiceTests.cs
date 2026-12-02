using MimeKit;
using ValidadeCerta.Application.Email;
using ValidadeCerta.Infrastructure.Email;

namespace ValidadeCerta.Infrastructure.Tests.Email;

public class SmtpEmailServiceTests
{
    private static readonly EmailOptions Settings = new()
    {
        FromAddress = "contato@validadecerta.example",
        FromName = "Validade Certa",
        Smtp = new SmtpOptions { Host = "smtp.example", Port = 587 },
    };

    [Fact]
    public void Message_has_sender_recipient_subject_and_both_bodies()
    {
        var message = new EmailMessage("maria@example.com", "Maria Silva", "Assunto", "<p>Olá</p>", "Olá");

        var mime = SmtpEmailService.BuildMessage(Settings, message);

        var from = Assert.IsType<MailboxAddress>(Assert.Single(mime.From));
        Assert.Equal("contato@validadecerta.example", from.Address);
        Assert.Equal("Validade Certa", from.Name);
        var to = Assert.IsType<MailboxAddress>(Assert.Single(mime.To));
        Assert.Equal("maria@example.com", to.Address);
        Assert.Equal("Maria Silva", to.Name);
        Assert.Equal("Assunto", mime.Subject);
        Assert.Equal("<p>Olá</p>", mime.HtmlBody);
        Assert.Equal("Olá", mime.TextBody);
    }

    [Theory]
    [InlineData("smtp.example", "contato@validadecerta.example", true)]
    [InlineData("", "contato@validadecerta.example", false)]
    [InlineData("smtp.example", "", false)]
    public void Smtp_is_used_only_with_host_and_sender(string host, string from, bool expected)
    {
        var options = new EmailOptions { FromAddress = from, Smtp = new SmtpOptions { Host = host } };

        Assert.Equal(expected, options.IsSmtpConfigured);
    }
}
