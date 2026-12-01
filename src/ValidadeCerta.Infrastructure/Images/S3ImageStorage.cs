using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using ValidadeCerta.Application.Images;

namespace ValidadeCerta.Infrastructure.Images;

public sealed class S3ImageStorageOptions
{
    public string ServiceUrl { get; set; } = string.Empty;

    public string Region { get; set; } = "auto";

    public string Bucket { get; set; } = string.Empty;

    public string AccessKeyId { get; set; } = string.Empty;

    public string SecretAccessKey { get; set; } = string.Empty;

    public string PublicBaseUrl { get; set; } = string.Empty;

    public bool ForcePathStyle { get; set; } = true;
}

public sealed class S3ImageStorage : IImageStorage, IDisposable
{
    private readonly S3ImageStorageOptions settings;
    private readonly IAmazonS3 client;

    public S3ImageStorage(IOptions<S3ImageStorageOptions> options)
    {
        settings = options.Value;

        if (string.IsNullOrWhiteSpace(settings.Bucket) || string.IsNullOrWhiteSpace(settings.PublicBaseUrl))
            throw new InvalidOperationException("Configure Storage:S3:Bucket e Storage:S3:PublicBaseUrl.");

        var config = new AmazonS3Config
        {
            ForcePathStyle = settings.ForcePathStyle,
            AuthenticationRegion = settings.Region,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
        };

        if (!string.IsNullOrWhiteSpace(settings.ServiceUrl))
            config.ServiceURL = settings.ServiceUrl;
        else
            config.RegionEndpoint = Amazon.RegionEndpoint.GetBySystemName(settings.Region);

        client = new AmazonS3Client(new BasicAWSCredentials(settings.AccessKeyId, settings.SecretAccessKey), config);
    }

    public async Task<string> SaveAsync(string folder, ProcessedImage image, CancellationToken cancellationToken = default)
    {
        var key = ObjectKeys.New(folder);

        using var content = new MemoryStream(image.Content);
        try
        {
            await client.PutObjectAsync(new PutObjectRequest
            {
                BucketName = settings.Bucket,
                Key = key,
                InputStream = content,
                ContentType = ProcessedImage.ContentType,
                UseChunkEncoding = false,
                Headers = { CacheControl = "public, max-age=31536000, immutable" },
            }, cancellationToken);
        }
        catch (AmazonServiceException ex)
        {
            throw new ImageStorageException($"Falha ao enviar a imagem para o bucket '{settings.Bucket}': {ex.ErrorCode} {ex.Message}", ex);
        }

        return ObjectKeys.ToUrl(settings.PublicBaseUrl, key);
    }

    public async Task DeleteAsync(string url, CancellationToken cancellationToken = default)
    {
        var key = ObjectKeys.FromUrl(settings.PublicBaseUrl, url);
        if (key is null)
            return;

        try
        {
            await client.DeleteObjectAsync(settings.Bucket, key, cancellationToken);
        }
        catch (AmazonServiceException ex)
        {
            throw new ImageStorageException($"Falha ao apagar a imagem '{key}': {ex.ErrorCode} {ex.Message}", ex);
        }
    }

    public void Dispose() => client.Dispose();
}

public static class ObjectKeys
{
    public static string New(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder) || folder.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            throw new ArgumentException("Pasta inválida.", nameof(folder));

        return $"{folder}/{Guid.NewGuid():N}{ProcessedImage.Extension}";
    }

    public static string ToUrl(string publicBaseUrl, string key) => $"{publicBaseUrl.TrimEnd('/')}/{key}";

    public static string? FromUrl(string publicBaseUrl, string? url)
    {
        var prefix = publicBaseUrl.TrimEnd('/') + "/";
        if (string.IsNullOrEmpty(url) || !url.StartsWith(prefix, StringComparison.Ordinal))
            return null;

        var key = url[prefix.Length..];
        return key.Length == 0 || key.Contains("..", StringComparison.Ordinal) || key.StartsWith('/') ? null : key;
    }
}
