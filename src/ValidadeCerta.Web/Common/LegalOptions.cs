using ValidadeCerta.Domain.ValueObjects;

namespace ValidadeCerta.Web.Common;

public sealed class LegalOptions
{
    public string ControllerName { get; set; } = "Validade Certa";

    public string ControllerDocument { get; set; } = string.Empty;

    public string ControllerDescription => string.IsNullOrWhiteSpace(ControllerDocument)
        ? ControllerName
        : $"{ControllerName}, CNPJ {ControllerDocument}";

    public string ContactEmail { get; set; } = string.Empty;

    public string ContactPhone { get; set; } = string.Empty;

    public string? ContactPhoneDigits => BrazilianDocument.NormalizeWhatsApp(ContactPhone);

    public string Forum { get; set; } = "Parauapebas/PA";

    public string EffectiveDate { get; set; } = "01/12/2026";
}
