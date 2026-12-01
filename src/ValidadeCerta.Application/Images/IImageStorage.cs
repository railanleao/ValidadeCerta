namespace ValidadeCerta.Application.Images;

public interface IImageStorage
{
    Task<string> SaveAsync(string folder, ProcessedImage image, CancellationToken cancellationToken = default);

    Task DeleteAsync(string url, CancellationToken cancellationToken = default);
}
