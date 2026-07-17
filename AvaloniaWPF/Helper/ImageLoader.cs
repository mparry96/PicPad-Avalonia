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

        var supportedExtensions = new HashSet<string>(
            new[] { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".tiff" },
            StringComparer.OrdinalIgnoreCase
        );

        foreach (var file in Directory.EnumerateFiles(rootFolder, "*.*", SearchOption.AllDirectories))
        {
            if (!supportedExtensions.Contains(Path.GetExtension(file)))
                continue;

            var fileName = Path.GetFileName(file);
            
            using var stream = File.OpenRead(file);

            images[fileName] = new ImageInfo
            {
                //Content = File.ReadAllBytes(file),
                Image = new Bitmap(stream),
                FolderName = new DirectoryInfo(Path.GetDirectoryName(file)!).Name
            };
        }

        return images;
    }
}

