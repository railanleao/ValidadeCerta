using ValidadeCerta.Domain.ValueObjects;

namespace ValidadeCerta.Domain.Tests.ValueObjects;

public class BrazilianDocumentTests
{
    [Theory]
    [InlineData("529.982.247-25")]
    [InlineData("52998224725")]
    [InlineData("11.222.333/0001-81")]
    [InlineData("11222333000181")]
    public void Valid_cpf_and_cnpj_are_accepted(string document)
        => Assert.True(BrazilianDocument.IsValid(document));

    [Theory]
    [InlineData("529.982.247-24")]
    [InlineData("11.222.333/0001-82")]
    [InlineData("111.111.111-11")]
    [InlineData("00000000000000")]
    [InlineData("1234")]
    [InlineData("")]
    [InlineData(null)]
    public void Invalid_documents_are_rejected(string? document)
        => Assert.False(BrazilianDocument.IsValid(document));

    [Theory]
    [InlineData("(94) 99999-8888", "94999998888")]
    [InlineData("+55 94 99999-8888", "94999998888")]
    [InlineData("94 3346-1234", "9433461234")]
    public void WhatsApp_is_normalized_to_ddd_and_number(string input, string expected)
        => Assert.Equal(expected, BrazilianDocument.NormalizeWhatsApp(input));

    [Theory]
    [InlineData("99999-8888")]
    [InlineData("(09) 99999-8888")]
    [InlineData("")]
    public void WhatsApp_without_ddd_is_rejected(string input)
        => Assert.False(BrazilianDocument.IsValidWhatsApp(input));
}
