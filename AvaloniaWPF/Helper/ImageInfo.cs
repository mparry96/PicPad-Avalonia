using Avalonia.Media.Imaging;

namespace AvaloniaWPF.Helper;

public class ImageInfo
{
    public required Bitmap Image { get; set; }
    public required string ImageName { get; set; } = string.Empty;
    public required string FilePath { get; set; } = string.Empty;
}