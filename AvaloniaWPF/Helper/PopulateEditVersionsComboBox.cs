using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace AvaloniaWPF.Helper;

public static class PopulateEditVersionsComboBox
{
    public static ObservableCollection<string> PopulateFromFile(ImageInfo imageInfo)
    {
        ObservableCollection<string> toAddToCombobox = ["Original"];
        
        var supportedExtensions = new HashSet<string>([".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".tiff"],
            StringComparer.OrdinalIgnoreCase);

        if (Directory.Exists(imageInfo.EditedImagesLocation))
        {
            foreach (var file in Directory.EnumerateFiles(imageInfo.EditedImagesLocation, $"{imageInfo.ImageNameWithoutExtension}_Edit*.*",
                         SearchOption.TopDirectoryOnly).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                if (!File.Exists(file)) continue;

                if (!supportedExtensions.Contains(Path.GetExtension(file)))
                    continue;

                string[] arrayOfFilename = Path.GetFileNameWithoutExtension(file).Split('_');

                string lastPart = arrayOfFilename.Last();

                if (!string.IsNullOrEmpty(lastPart))
                {
                    toAddToCombobox.Add(lastPart);
                 
                }
            }
            
        }
        
        return toAddToCombobox;
    }
    
}