using System.IO;
using Avalonia.Media.Imaging;

namespace AvaloniaWPF.Helper;

public class ImageInfo
{
    public const string PicPadEditedImagesFolderName = ".PicPad Edited Images";
    
    public required Bitmap Image { get; set; }
    public required string FilePath { get; set; } = string.Empty;
    
    public string ContainingFolder =>
        Path.GetFileName(Path.GetDirectoryName(FilePath) ?? string.Empty);
    public string Extension =>
        Path.GetExtension(FilePath);
    
    public string ImageNameWithoutExtension =>
        Path.GetFileNameWithoutExtension(FilePath);
    
    public string ImageName =>
        Path.GetFileName(FilePath);
    
    public string EditedImagesLocation => Path.Combine(ContainingFolderPath, PicPadEditedImagesFolderName);
    
    public string ContainingFolderPath =>
        Path.GetDirectoryName(FilePath) ?? string.Empty;
    
}