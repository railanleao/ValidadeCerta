using SkiaSharp;
using ValidadeCerta.Application.Images;

namespace ValidadeCerta.Infrastructure.Images;

public sealed class SkiaImageProcessor : IImageProcessor
{
    public const int MaxDimension = 1200;
    private const int MinDimension = 320;
    private const int StartQuality = 80;
    private const int MinQuality = 45;

    private static readonly SKSamplingOptions Sampling = new(SKCubicResampler.Mitchell);

    public ProcessedImage ToWebp(Stream source)
    {
        using var data = SKData.Create(source) ?? throw new InvalidImageException("Não foi possível ler a imagem.");
        using var codec = SKCodec.Create(data) ?? throw new InvalidImageException("Formato de imagem não suportado. Envie JPG, PNG ou WebP.");

        using var decoded = SKBitmap.Decode(codec) ?? throw new InvalidImageException("Não foi possível ler a imagem.");
        using var oriented = ApplyOrientation(decoded, codec.EncodedOrigin);

        var longestSide = Math.Min(MaxDimension, Math.Max(oriented.Width, oriented.Height));
        while (true)
        {
            using var resized = ResizeToFit(oriented, longestSide);
            using var image = SKImage.FromBitmap(resized);

            for (var quality = StartQuality; quality >= MinQuality; quality -= 10)
            {
                using var encoded = image.Encode(SKEncodedImageFormat.Webp, quality);
                if (encoded.Size <= ProcessedImage.MaxBytes)
                    return new ProcessedImage(encoded.ToArray(), resized.Width, resized.Height);
            }

            if (longestSide <= MinDimension)
                throw new InvalidImageException("Não foi possível reduzir a imagem para menos de 200 KB.");

            longestSide = Math.Max(MinDimension, (int)(longestSide * 0.8));
        }
    }

    private static SKBitmap ResizeToFit(SKBitmap source, int longestSide)
    {
        var scale = Math.Min(1.0, (double)longestSide / Math.Max(source.Width, source.Height));
        var width = Math.Max(1, (int)Math.Round(source.Width * scale));
        var height = Math.Max(1, (int)Math.Round(source.Height * scale));

        return scale >= 1.0
            ? source.Copy()
            : source.Resize(new SKImageInfo(width, height, source.ColorType, source.AlphaType), Sampling)
                ?? throw new InvalidImageException("Não foi possível redimensionar a imagem.");
    }

    private static SKBitmap ApplyOrientation(SKBitmap source, SKEncodedOrigin origin)
    {
        var (degrees, swap) = origin switch
        {
            SKEncodedOrigin.BottomRight => (180, false),
            SKEncodedOrigin.RightTop => (90, true),
            SKEncodedOrigin.LeftBottom => (270, true),
            _ => (0, false),
        };

        if (degrees == 0)
            return source.Copy();

        var width = swap ? source.Height : source.Width;
        var height = swap ? source.Width : source.Height;
        var rotated = new SKBitmap(width, height, source.ColorType, source.AlphaType);

        using var canvas = new SKCanvas(rotated);
        canvas.Translate(width / 2f, height / 2f);
        canvas.RotateDegrees(degrees);
        canvas.Translate(-source.Width / 2f, -source.Height / 2f);
        canvas.DrawBitmap(source, 0, 0);

        return rotated;
    }
}
