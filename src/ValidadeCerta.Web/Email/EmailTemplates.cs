using System.Net;
using ValidadeCerta.Application.Email;

namespace ValidadeCerta.Web.Email;

public static class EmailTemplates
{
    public static EmailMessage EmailConfirmation(string toAddress, string name, string link)
        => Build(
            toAddress,
            name,
            subject: "Confirme seu e-mail · Validade Certa",
            title: "Confirme seu e-mail",
            paragraphs:
            [
                $"Olá, {FirstName(name)}!",
                "Falta pouco: confirme seu e-mail para poder reservar ofertas no Validade Certa.",
            ],
            buttonText: "Confirmar e-mail",
            link: link,
            footer: "O link vale por 24 horas. Se você não criou uma conta, ignore este e-mail.");

    public static EmailMessage PasswordReset(string toAddress, string name, string link)
        => Build(
            toAddress,
            name,
            subject: "Redefinir senha · Validade Certa",
            title: "Redefinir sua senha",
            paragraphs:
            [
                $"Olá, {FirstName(name)}!",
                "Recebemos um pedido para redefinir a senha da sua conta. Clique no botão abaixo para criar uma nova senha.",
            ],
            buttonText: "Criar nova senha",
            link: link,
            footer: "O link vale por 24 horas. Se você não pediu para redefinir a senha, ignore este e-mail: sua senha continua a mesma.");

    public static EmailMessage ReservationReminder(
        string toAddress,
        string name,
        string productName,
        int quantity,
        string storeName,
        string storeAddress,
        DateTimeOffset expiresAtLocal,
        string code,
        string link)
        => Build(
            toAddress,
            name,
            subject: $"Sua reserva vence às {expiresAtLocal:HH:mm} · Validade Certa",
            title: "Sua reserva está perto do fim do prazo",
            paragraphs:
            [
                $"Olá, {FirstName(name)}!",
                $"Sua reserva de {quantity} × {productName} em {storeName} vale até as {expiresAtLocal:HH:mm}.",
                $"Endereço: {storeAddress}.",
                $"Na loja, escaneie o QR Code do balcão para confirmar a retirada. Sem internet? Mostre o código {code} no caixa.",
            ],
            buttonText: "Ver minhas reservas",
            link: link,
            footer: "Não vai conseguir ir? Cancele a reserva para liberar o produto para outra pessoa.");

    public static EmailMessage ReservationCancelledByStore(
        string toAddress,
        string name,
        string productName,
        string storeName,
        string reason,
        string link)
        => Build(
            toAddress,
            name,
            subject: "Sua reserva foi cancelada pela loja · Validade Certa",
            title: "Reserva cancelada pela loja",
            paragraphs:
            [
                $"Olá, {FirstName(name)}!",
                $"{storeName} cancelou sua reserva de {productName}.",
                $"Motivo informado pela loja: {reason}",
                "Este cancelamento não conta contra você. Que tal ver outras ofertas perto de você?",
            ],
            buttonText: "Ver ofertas",
            link: link,
            footer: "Você recebeu este e-mail porque tinha uma reserva ativa no Validade Certa.");

    private static EmailMessage Build(
        string toAddress,
        string name,
        string subject,
        string title,
        string[] paragraphs,
        string buttonText,
        string link,
        string footer)
    {
        var encodedLink = WebUtility.HtmlEncode(link);
        var body = string.Concat(paragraphs.Select(p =>
            $"<p style=\"margin:0 0 16px;font-size:16px;line-height:24px;color:#1C1917\">{WebUtility.HtmlEncode(p)}</p>"));

        var html = $"""
            <!DOCTYPE html>
            <html lang="pt-BR">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>{WebUtility.HtmlEncode(subject)}</title></head>
            <body style="margin:0;padding:0;background:#FAF7F2;font-family:Arial,Helvetica,sans-serif">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#FAF7F2;padding:24px 12px">
                <tr><td align="center">
                  <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:520px;background:#FFFFFF;border:1px solid #E7E5E4;border-radius:12px">
                    <tr><td style="background:#15803D;border-radius:12px 12px 0 0;padding:16px 24px;color:#FFFFFF;font-size:20px;font-weight:bold">Validade Certa</td></tr>
                    <tr><td style="padding:24px">
                      <h1 style="margin:0 0 16px;font-size:22px;color:#1C1917">{WebUtility.HtmlEncode(title)}</h1>
                      {body}
                      <p style="margin:24px 0"><a href="{encodedLink}" style="display:inline-block;background:#15803D;color:#FFFFFF;text-decoration:none;font-weight:bold;padding:12px 24px;border-radius:8px">{WebUtility.HtmlEncode(buttonText)}</a></p>
                      <p style="margin:0 0 16px;font-size:13px;line-height:20px;color:#57534E">Se o botão não funcionar, copie e cole este endereço no navegador:<br><a href="{encodedLink}" style="color:#15803D;word-break:break-all">{encodedLink}</a></p>
                      <p style="margin:0;font-size:13px;line-height:20px;color:#57534E">{WebUtility.HtmlEncode(footer)}</p>
                    </td></tr>
                  </table>
                </td></tr>
              </table>
            </body>
            </html>
            """;

        var text = string.Join(Environment.NewLine + Environment.NewLine, [.. paragraphs, $"{buttonText}: {link}", footer, "Validade Certa"]);

        return new EmailMessage(toAddress, name, subject, html, text);
    }

    private static string FirstName(string name)
        => name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? name;
}
