using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Media.Imaging;

namespace AvaloniaWPF.Helper;

public static class ImageLoader
{
    public static Dictionary<string, ImageInfo> GetImages(string rootFolder)
    {
        var images = new Dictionary<string, ImageInfo>(StringComparer.OrdinalIgnoreCase);

        var supportedExtensions = new HashSet<string>([".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".tiff"],
            StringComparer.OrdinalIgnoreCase);

        Directory.CreateDirectory(rootFolder);

        foreach (var file in Directory.EnumerateFiles(rootFolder, "*.*", SearchOption.TopDirectoryOnly))
        {
            if (!File.Exists(file)) continue;
            
            if (!supportedExtensions.Contains(Path.GetExtension(file)))
                continue;

            string fileName = Path.GetFileName(file);

            images[fileName] = new ImageInfo
            {
                Image = new Bitmap(file),
                FilePath = file
            };
        }

        return images;
    }

    public static ImageInfo GetSingleImage(string exactImagePath, Bitmap bitmap)
    {
        string fileName = Path.GetFileName(exactImagePath);
        
        string directoryPath = Path.GetDirectoryName(fileName)!;
        string folderName = Path.GetFileName(directoryPath);

        var imgInfo = new ImageInfo
        {
            Image = bitmap,
            FilePath = exactImagePath
        };

        return imgInfo;
    }
    

}