using SkiaSharp;

namespace Catalog.Api.Features.Materials.Helpers;

public static class ImageNearWhiteAnalyzer
{
    private const int SampleSize = 16;
    private const int NearWhiteChannel = 235;
    private const long MaxPixelCount = 16 * 1024 * 1024;

    public static bool IsNearWhite(byte[] data)
    {
        using var stream = new SKMemoryStream(data);
        using var codec = SKCodec.Create(stream)
                          ?? throw new BadHttpRequestException("Не удалось прочитать изображение.");
        var source = codec.Info;
        if (source.Width <= 0 || source.Height <= 0 || (long)source.Width * source.Height > MaxPixelCount)
            throw new BadHttpRequestException("Изображение должно содержать не более 16 мегапикселей.");

        using var colorSpace = SKColorSpace.CreateSrgb();
        var info = new SKImageInfo(source.Width, source.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul, colorSpace);
        using var bitmap = new SKBitmap(info);
        if (codec.GetPixels(info, bitmap.GetPixels()) != SKCodecResult.Success)
            throw new BadHttpRequestException("Не удалось прочитать изображение.");

        var width = Math.Min(SampleSize, source.Width);
        var height = Math.Min(SampleSize, source.Height);
        var left = (source.Width - width) / 2;
        var top = (source.Height - height) / 2;
        long red = 0, green = 0, blue = 0;
        for (var y = top; y < top + height; y++)
        {
            for (var x = left; x < left + width; x++)
            {
                var pixel = bitmap.GetPixel(x, y);
                var white = 255 * (255 - pixel.Alpha);
                red += (pixel.Red * pixel.Alpha) + white;
                green += (pixel.Green * pixel.Alpha) + white;
                blue += (pixel.Blue * pixel.Alpha) + white;
            }
        }

        var threshold = (long)width * height * 255 * NearWhiteChannel;
        return red >= threshold && green >= threshold && blue >= threshold;
    }
}