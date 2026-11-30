using Microsoft.Extensions.Options;
using ValidadeCerta.Application.Images;

namespace ValidadeCerta.Infrastructure.Images;

public sealed class LocalImageStorageOptions
{
    public string RootPath { get; set; } = string.Empty;

    public string PublicPath { get; set; } = "/uploads";
}

public sealed class LocalImageStorage(IOptions<LocalImageStorageOptions> options) : IImageStorage
{
    private readonly LocalImageStorageOptions settings = options.Value;

    public async Task<string> SaveAsync(string folder, ProcessedImage image, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(folder) || folder.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            throw new ArgumentException("Pasta inválida.", nameof(folder));

        var directory = Path.Combine(RootPath, folder);
        Directory.CreateDirectory(directory);

        var fileName = $"{Guid.NewGuid():N}{ProcessedImage.Extension}";
        await File.WriteAllBytesAsync(Path.Combine(directory, fileName), image.Content, cancellationToken);

        return $"{settings.PublicPath.TrimEnd('/')}/{folder}/{fileName}";
    }

    public Task DeleteAsync(string url, CancellationToken cancellationToken = default)
    {
        var prefix = settings.PublicPath.TrimEnd('/') + "/";
        if (string.IsNullOrEmpty(url) || !url.StartsWith(prefix, StringComparison.Ordinal))
            return Task.CompletedTask;

        var fullPath = Path.GetFullPath(Path.Combine(RootPath, url[prefix.Length..]));
        if (fullPath.StartsWith(RootPath + Path.DirectorySeparatorChar, StringComparison.Ordinal) && File.Exists(fullPath))
            File.Delete(fullPath);

        return Task.CompletedTask;
    }

    private string RootPath => Path.GetFullPath(settings.RootPath);
}
