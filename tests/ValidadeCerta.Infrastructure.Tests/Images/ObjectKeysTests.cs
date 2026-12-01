using ValidadeCerta.Infrastructure.Images;

namespace ValidadeCerta.Infrastructure.Tests.Images;

public class ObjectKeysTests
{
    private const string BaseUrl = "https://imagens.validadecerta.example/";

    [Fact]
    public void New_key_lives_in_the_folder_with_webp_extension()
    {
        var key = ObjectKeys.New("produtos");

        Assert.StartsWith("produtos/", key);
        Assert.EndsWith(".webp", key);
    }

    [Fact]
    public void Url_and_key_round_trip()
    {
        var key = ObjectKeys.New("produtos");
        var url = ObjectKeys.ToUrl(BaseUrl, key);

        Assert.Equal($"https://imagens.validadecerta.example/{key}", url);
        Assert.Equal(key, ObjectKeys.FromUrl(BaseUrl, url));
    }

    [Theory]
    [InlineData("/uploads/produtos/foto.webp")]
    [InlineData("https://outro-dominio.example/produtos/foto.webp")]
    [InlineData("https://imagens.validadecerta.example/../segredo")]
    [InlineData("https://imagens.validadecerta.example/")]
    [InlineData("")]
    [InlineData(null)]
    public void Urls_outside_the_bucket_are_ignored(string? url)
        => Assert.Null(ObjectKeys.FromUrl(BaseUrl, url));

    [Theory]
    [InlineData("../fora")]
    [InlineData("pasta/sub")]
    [InlineData("")]
    public void Invalid_folders_are_rejected(string folder)
        => Assert.Throws<ArgumentException>(() => ObjectKeys.New(folder));
}
