using Microsoft.Extensions.Options;
using ValidadeCerta.Application.Images;
using ValidadeCerta.Infrastructure.Images;

namespace ValidadeCerta.Infrastructure.Tests.Images;

public sealed class LocalImageStorageTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "vc-storage-" + Guid.NewGuid().ToString("N"));
    private readonly LocalImageStorage storage;

    public LocalImageStorageTests()
    {
        storage = new LocalImageStorage(Options.Create(new LocalImageStorageOptions { RootPath = root, PublicPath = "/uploads" }));
    }

    [Fact]
    public async Task Saves_file_and_returns_public_url()
    {
        var url = await storage.SaveAsync("produtos", new ProcessedImage([1, 2, 3], 1, 1));

        Assert.StartsWith("/uploads/produtos/", url);
        Assert.EndsWith(".webp", url);
        Assert.True(File.Exists(Path.Combine(root, url["/uploads/".Length..])));
    }

    [Fact]
    public async Task Deletes_saved_file()
    {
        var url = await storage.SaveAsync("produtos", new ProcessedImage([1, 2, 3], 1, 1));

        await storage.DeleteAsync(url);

        Assert.False(File.Exists(Path.Combine(root, url["/uploads/".Length..])));
    }

    [Fact]
    public async Task Delete_ignores_paths_outside_the_storage_root()
    {
        var outside = Path.Combine(Path.GetTempPath(), "vc-outside-" + Guid.NewGuid().ToString("N") + ".txt");
        await File.WriteAllTextAsync(outside, "não apagar");

        await storage.DeleteAsync("/uploads/../" + Path.GetFileName(outside));

        Assert.True(File.Exists(outside));
        File.Delete(outside);
    }

    [Theory]
    [InlineData("../fora")]
    [InlineData("pasta/sub")]
    [InlineData("")]
    public async Task Rejects_invalid_folder_names(string folder)
        => await Assert.ThrowsAsync<ArgumentException>(() => storage.SaveAsync(folder, new ProcessedImage([1], 1, 1)));

    public void Dispose()
    {
        if (Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }
}
