using System.Text;
using SkiaSharp;
using ValidadeCerta.Application.Images;
using ValidadeCerta.Infrastructure.Images;

namespace ValidadeCerta.Infrastructure.Tests.Images;

public class SkiaImageProcessorTests
{
    private readonly SkiaImageProcessor processor = new();

    [Fact]
    public void Large_noisy_photo_ends_up_under_200_kb_as_webp()
    {
        using var source = CreateImage(4000, 3000, SKEncodedImageFormat.Jpeg, noisy: true);

        var result = processor.ToWebp(source);

        Assert.True(result.Content.Length <= ProcessedImage.MaxBytes, $"Imagem com {result.Content.Length / 1024} KB");
        Assert.True(Math.Max(result.Width, result.Height) <= SkiaImageProcessor.MaxDimension);
        Assert.Equal(4.0 / 3.0, (double)result.Width / result.Height, precision: 2);
        AssertIsWebp(result.Content);
    }

    [Fact]
    public void Small_image_is_not_upscaled()
    {
        using var source = CreateImage(400, 300, SKEncodedImageFormat.Png, noisy: false);

        var result = processor.ToWebp(source);

        Assert.Equal(400, result.Width);
        Assert.Equal(300, result.Height);
        AssertIsWebp(result.Content);
    }

    [Fact]
    public void Portrait_photo_keeps_orientation()
    {
        using var source = CreateImage(1500, 3000, SKEncodedImageFormat.Jpeg, noisy: false);

        var result = processor.ToWebp(source);

        Assert.Equal(600, result.Width);
        Assert.Equal(1200, result.Height);
    }

    [Fact]
    public void Non_image_file_is_rejected()
    {
        using var source = new MemoryStream(Encoding.UTF8.GetBytes("isto não é uma imagem"));

        Assert.Throws<InvalidImageException>(() => processor.ToWebp(source));
    }

    private static MemoryStream CreateImage(int width, int height, SKEncodedImageFormat format, bool noisy)
    {
        using var bitmap = new SKBitmap(width, height);
        var random = new Random(42);
        var pixels = new SKColor[width * height];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = noisy
                ? new SKColor((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256))
                : new SKColor((byte)(i % width * 255 / width), 120, 60);
        }

        bitmap.Pixels = pixels;

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 95);
        return new MemoryStream(data.ToArray());
    }

    private static void AssertIsWebp(byte[] content)
    {
        Assert.Equal("RIFF", Encoding.ASCII.GetString(content, 0, 4));
        Assert.Equal("WEBP", Encoding.ASCII.GetString(content, 8, 4));
    }
}
