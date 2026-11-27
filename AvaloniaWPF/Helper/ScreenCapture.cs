using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;

namespace AvaloniaWPF.Helper;

public static class ScreenCapture
{
    public static async Task<Bitmap> FullyScrenShotCapture(string? debugPath = null)
    {
        Bitmap fullScreenBitmap = await ScreenshotPortal.TakeScreenshotBitmapAsync()
                                  ?? throw new InvalidOperationException();

        if (string.IsNullOrEmpty(debugPath)) return fullScreenBitmap;

        await using var stream = File.Create(debugPath);
        fullScreenBitmap.Save(stream, PngBitmapEncoderOptions.Default);

        return fullScreenBitmap;
    }
}