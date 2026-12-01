namespace ValidadeCerta.Application.Images;

public sealed record ProcessedImage(byte[] Content, int Width, int Height)
{
    public const string ContentType = "image/webp";
    public const string Extension = ".webp";
    public const int MaxBytes = 200 * 1024;
}
